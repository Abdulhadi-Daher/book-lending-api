using P1.Domain.Entities;

namespace P1.Application.Abstractions;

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

    void Add(Book book);

    void Remove(Book book);
}
