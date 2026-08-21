using BookLending.Application.Common;
using BookLending.Domain.Exceptions;

namespace BookLending.Application.Books;

/// <summary>The catalogue: what the library owns, and whether it is on the shelf.</summary>
public interface IBookService
{
    Task<PagedResult<BookDto>> SearchAsync(BookQuery query, CancellationToken cancellationToken = default);

    /// <exception cref="NotFoundException">No book has this id.</exception>
    Task<BookDetailDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <exception cref="BusinessRuleViolationException">Another book already has this ISBN.</exception>
    Task<BookDto> CreateAsync(CreateBookRequest request, CancellationToken cancellationToken = default);

    /// <exception cref="NotFoundException">No book has this id.</exception>
    /// <exception cref="BusinessRuleViolationException">Another book already has this ISBN.</exception>
    Task UpdateAsync(int id, UpdateBookRequest request, CancellationToken cancellationToken = default);

    /// <exception cref="NotFoundException">No book has this id.</exception>
    /// <exception cref="BusinessRuleViolationException">The book is on loan, or has been lent before.</exception>
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
