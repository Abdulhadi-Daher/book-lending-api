using Microsoft.EntityFrameworkCore;
using BookLending.Application.Abstractions;
using BookLending.Application.Common;
using BookLending.Application.Loans;
using BookLending.Domain.Entities;
using BookLending.Domain.Enums;

namespace BookLending.Infrastructure.Persistence.Repositories;

public sealed class LoanRepository : ILoanRepository
{
    private readonly LibraryDbContext _context;

    public LoanRepository(LibraryDbContext context) => _context = context;

    public Task<Loan?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        _context.Loans
            .Include(l => l.Book)
            .Include(l => l.Member)
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

    public Task<Loan?> GetActiveLoanForBookAsync(int bookId, CancellationToken cancellationToken = default) =>
        _context.Loans
            .Include(l => l.Member)
            .FirstOrDefaultAsync(l => l.BookId == bookId && l.ReturnedAtUtc == null, cancellationToken);

    public Task<int> CountActiveLoansAsync(int memberId, CancellationToken cancellationToken = default) =>
        _context.Loans.CountAsync(l => l.MemberId == memberId && l.ReturnedAtUtc == null, cancellationToken);

    public Task<bool> HasOverdueLoansAsync(int memberId, DateTime asOfUtc, CancellationToken cancellationToken = default) =>
        _context.Loans.AnyAsync(
            l => l.MemberId == memberId && l.ReturnedAtUtc == null && l.DueAtUtc < asOfUtc,
            cancellationToken);

    public Task<bool> HasAnyLoansForBookAsync(int bookId, CancellationToken cancellationToken = default) =>
        _context.Loans.AnyAsync(l => l.BookId == bookId, cancellationToken);

    public Task<bool> HasAnyLoansForMemberAsync(int memberId, CancellationToken cancellationToken = default) =>
        _context.Loans.AnyAsync(l => l.MemberId == memberId, cancellationToken);

    public async Task<PagedResult<Loan>> SearchAsync(
        LoanQuery query,
        DateTime asOfUtc,
        CancellationToken cancellationToken = default)
    {
        var loans = _context.Loans.AsNoTracking();

        if (query.MemberId is { } memberId)
        {
            loans = loans.Where(l => l.MemberId == memberId);
        }

        if (query.BookId is { } bookId)
        {
            loans = loans.Where(l => l.BookId == bookId);
        }

        // Status is derived rather than stored, so filtering on it means spelling out the same
        // arithmetic the entity uses - in SQL, so paging stays in the database.
        loans = query.Status switch
        {
            LoanStatus.Active => loans.Where(l => l.ReturnedAtUtc == null && l.DueAtUtc >= asOfUtc),
            LoanStatus.Overdue => loans.Where(l => l.ReturnedAtUtc == null && l.DueAtUtc < asOfUtc),
            LoanStatus.Returned => loans.Where(l => l.ReturnedAtUtc != null),
            _ => loans
        };

        var totalCount = await loans.CountAsync(cancellationToken);

        // Open loans first and soonest due at the top, which is the order a librarian chases them
        // in. A returned-only list has nothing to chase, so it reads newest first instead.
        var ordered = query.Status == LoanStatus.Returned
            ? loans.OrderByDescending(l => l.ReturnedAtUtc).ThenByDescending(l => l.Id)
            : loans.OrderBy(l => l.ReturnedAtUtc != null).ThenBy(l => l.DueAtUtc).ThenBy(l => l.Id);

        var items = await ordered
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Include(l => l.Book)
            .Include(l => l.Member)
            .ToListAsync(cancellationToken);

        return new PagedResult<Loan>(items, query.Page, query.PageSize, totalCount);
    }

    public void Add(Loan loan) => _context.Loans.Add(loan);
}
