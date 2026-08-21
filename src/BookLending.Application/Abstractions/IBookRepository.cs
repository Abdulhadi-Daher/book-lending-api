using BookLending.Application.Books;
using BookLending.Application.Common;
using BookLending.Domain.Entities;

namespace BookLending.Application.Abstractions;

public interface IBookRepository
{
    /// <summary>Loads a book for modification. Returns null when there is no such book.</summary>
    Task<Book?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether another book already claims this ISBN.
    /// </summary>
    /// <param name="isbn">Normalised ISBN, as stored.</param>
    /// <param name="excludingBookId">
    /// The book being edited, so that saving it unchanged does not collide with itself.
    /// </param>
    /// <param name="cancellationToken">Cancels the query.</param>
    Task<bool> IsbnExistsAsync(string isbn, int? excludingBookId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// One page of the catalogue, each book carried together with its open loan
    /// due date so availability costs nothing extra.
    /// </summary>
    Task<PagedResult<BookWithAvailability>> SearchAsync(BookQuery query, CancellationToken cancellationToken = default);

    void Add(Book book);

    void Remove(Book book);
}
