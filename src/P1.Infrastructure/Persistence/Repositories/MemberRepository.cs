using Microsoft.EntityFrameworkCore;
using P1.Application.Abstractions;
using P1.Domain.Entities;

namespace P1.Infrastructure.Persistence.Repositories;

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

    public void Add(Member member) => _context.Members.Add(member);

    public void Remove(Member member) => _context.Members.Remove(member);
}
