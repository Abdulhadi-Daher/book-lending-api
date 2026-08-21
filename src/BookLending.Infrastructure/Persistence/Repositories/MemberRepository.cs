using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using BookLending.Application.Abstractions;
using BookLending.Application.Common;
using BookLending.Application.Members;
using BookLending.Domain.Entities;

namespace BookLending.Infrastructure.Persistence.Repositories;

public sealed class MemberRepository : IMemberRepository
{
    private readonly LibraryDbContext _context;

    public MemberRepository(LibraryDbContext context) => _context = context;

    public Task<Member?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        _context.Members.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);

    public Task<bool> EmailExistsAsync(string email, int? excludingMemberId = null, CancellationToken cancellationToken = default) =>
        _context.Members.AnyAsync(
            m => m.Email == email && (excludingMemberId == null || m.Id != excludingMemberId),
            cancellationToken);

    public async Task<PagedResult<MemberWithLoanCounts>> SearchAsync(
        MemberQuery query,
        DateTime asOfUtc,
        CancellationToken cancellationToken = default)
    {
        var members = _context.Members.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            members = members.Where(m =>
                m.FullName.Contains(term) || m.Email.Contains(term) || m.MembershipNumber.Contains(term));
        }

        if (query.ActiveOnly)
        {
            members = members.Where(m => m.IsActive);
        }

        var totalCount = await members.CountAsync(cancellationToken);

        var items = await members
            .OrderBy(m => m.FullName)
            .ThenBy(m => m.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(ProjectCounts(asOfUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<MemberWithLoanCounts>(items, query.Page, query.PageSize, totalCount);
    }

    public Task<MemberWithLoanCounts?> GetWithLoanCountsAsync(
        int id,
        DateTime asOfUtc,
        CancellationToken cancellationToken = default) =>
        _context.Members
            .AsNoTracking()
            .Where(m => m.Id == id)
            .Select(ProjectCounts(asOfUtc))
            .FirstOrDefaultAsync(cancellationToken);

    public void Add(Member member) => _context.Members.Add(member);

    public void Remove(Member member) => _context.Members.Remove(member);

    /// <summary>
    /// Three counts over the member's loans, evaluated as subqueries in SQL. Handed back as an
    /// expression rather than a method call so EF Core can translate it, and shared between the
    /// list and the detail query so both report the same numbers the same way.
    /// </summary>
    private static Expression<Func<Member, MemberWithLoanCounts>> ProjectCounts(DateTime asOfUtc) =>
        member => new MemberWithLoanCounts(
            member,
            member.Loans.Count(l => l.ReturnedAtUtc == null),
            member.Loans.Count(l => l.ReturnedAtUtc == null && l.DueAtUtc < asOfUtc),
            member.Loans.Count());
}
