using Microsoft.EntityFrameworkCore;
using BookLending.Application.Abstractions;
using BookLending.Application.Books;
using BookLending.Application.Common;
using BookLending.Domain.Entities;

namespace BookLending.Infrastructure.Persistence.Repositories;

public sealed class BookRepository : IBookRepository
{
    private readonly LibraryDbContext _context;

    public BookRepository(LibraryDbContext context) => _context = context;

    public Task<Book?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        _context.Books.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    public Task<bool> IsbnExistsAsync(string isbn, int? excludingBookId = null, CancellationToken cancellationToken = default) =>
        _context.Books.AnyAsync(
            b => b.Isbn == isbn && (excludingBookId == null || b.Id != excludingBookId),
            cancellationToken);

    public async Task<PagedResult<BookWithAvailability>> SearchAsync(BookQuery query, CancellationToken cancellationToken = default)
    {
        var books = _context.Books.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            books = books.Where(b => b.Title.Contains(term) || b.Author.Contains(term) || b.Isbn.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(query.Author))
        {
            var author = query.Author.Trim();
            books = books.Where(b => b.Author.Contains(author));
        }

        if (query.AvailableOnly)
        {
            books = books.Where(b => !_context.Loans.Any(l => l.BookId == b.Id && l.ReturnedAtUtc == null));
        }

        var totalCount = await books.CountAsync(cancellationToken);

        // Sort and page first, then attach availability: the due date of the open loan doubles as
        // the availability flag, so a correlated subquery answers "is it in" for the page in the
        // same round trip rather than one follow-up query per book.
        var items = await books
            .OrderBy(b => b.Title)
            .ThenBy(b => b.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(b => new BookWithAvailability(
                b,
                _context.Loans
                    .Where(l => l.BookId == b.Id && l.ReturnedAtUtc == null)
                    .Select(l => (DateTime?)l.DueAtUtc)
                    .FirstOrDefault()))
            .ToListAsync(cancellationToken);

        return new PagedResult<BookWithAvailability>(items, query.Page, query.PageSize, totalCount);
    }

    public void Add(Book book) => _context.Books.Add(book);

    public void Remove(Book book) => _context.Books.Remove(book);
}
