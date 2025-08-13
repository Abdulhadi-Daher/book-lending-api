using Microsoft.EntityFrameworkCore;
using P1.Application.Abstractions;
using P1.Domain.Entities;

namespace P1.Infrastructure.Persistence.Repositories;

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

    public void Add(Book book) => _context.Books.Add(book);

    public void Remove(Book book) => _context.Books.Remove(book);
}
