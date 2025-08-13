using Microsoft.EntityFrameworkCore;
using P1.Application.Abstractions;
using P1.Domain.Entities;

namespace P1.Infrastructure.Persistence.Repositories;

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

    public void Add(Loan loan) => _context.Loans.Add(loan);
}
