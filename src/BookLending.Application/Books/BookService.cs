using BookLending.Application.Abstractions;
using BookLending.Application.Common;
using BookLending.Domain.Entities;
using BookLending.Domain.Exceptions;

namespace BookLending.Application.Books;

public sealed class BookService : IBookService
{
    private readonly IBookRepository _books;
    private readonly ILoanRepository _loans;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    public BookService(IBookRepository books, ILoanRepository loans, IUnitOfWork unitOfWork, IClock clock)
    {
        _books = books;
        _loans = loans;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    public async Task<PagedResult<BookDto>> SearchAsync(BookQuery query, CancellationToken cancellationToken = default)
    {
        var page = await _books.SearchAsync(query.Normalise(), cancellationToken);
        return page.Map(BookMappings.ToDto);
    }

    public async Task<BookDetailDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var book = await _books.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Book), id);

        var activeLoan = await _loans.GetActiveLoanForBookAsync(id, cancellationToken);

        return book.ToDetailDto(activeLoan, _clock.UtcNow);
    }

    public async Task<BookDto> CreateAsync(CreateBookRequest request, CancellationToken cancellationToken = default)
    {
        var isbn = Book.NormaliseIsbn(request.Isbn);
        await GuardIsbnIsFreeAsync(isbn, excludingBookId: null, cancellationToken);

        var book = new Book(request.Title, request.Author, isbn, _clock.UtcNow, request.PublishedYear, request.Genre);

        _books.Add(book);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new BookWithAvailability(book, ActiveLoanDueAtUtc: null).ToDto();
    }

    public async Task UpdateAsync(int id, UpdateBookRequest request, CancellationToken cancellationToken = default)
    {
        var book = await _books.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Book), id);

        var isbn = Book.NormaliseIsbn(request.Isbn);
        await GuardIsbnIsFreeAsync(isbn, excludingBookId: id, cancellationToken);

        book.UpdateDetails(request.Title, request.Author, isbn, request.PublishedYear, request.Genre);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var book = await _books.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Book), id);

        // A book somebody is holding cannot vanish from under them, and one that has been lent
        // before is part of the loan history, which the foreign keys exist to protect.
        if (await _loans.GetActiveLoanForBookAsync(id, cancellationToken) is not null)
        {
            throw new BusinessRuleViolationException(
                DomainErrorCodes.BookOnLoanCannotBeDeleted,
                $"{book.Title} is currently on loan and cannot be deleted until it comes back.");
        }

        if (await _loans.HasAnyLoansForBookAsync(id, cancellationToken))
        {
            throw new BusinessRuleViolationException(
                DomainErrorCodes.BookHasLoanHistory,
                $"{book.Title} has been lent out before, so deleting it would take that history with it.");
        }

        _books.Remove(book);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task GuardIsbnIsFreeAsync(string isbn, int? excludingBookId, CancellationToken cancellationToken)
    {
        if (await _books.IsbnExistsAsync(isbn, excludingBookId, cancellationToken))
        {
            throw new BusinessRuleViolationException(
                DomainErrorCodes.DuplicateIsbn,
                $"Another book is already catalogued under ISBN {isbn}.");
        }
    }
}
