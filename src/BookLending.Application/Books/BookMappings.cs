using BookLending.Application.Abstractions;
using BookLending.Domain.Entities;

namespace BookLending.Application.Books;

/// <summary>
/// Hand-written mapping. There is not enough of it to justify a mapping library, and being able
/// to read exactly what leaves the service is worth more than the saved keystrokes.
/// </summary>
public static class BookMappings
{
    public static BookDto ToDto(this BookWithAvailability source) => new(
        source.Book.Id,
        source.Book.Title,
        source.Book.Author,
        source.Book.Isbn,
        source.Book.PublishedYear,
        source.Book.Genre,
        source.Book.AddedAtUtc,
        source.ActiveLoanDueAtUtc is not null,
        source.ActiveLoanDueAtUtc);

    /// <summary>Shapes a book and its open loan, if any, into the detail response.</summary>
    /// <param name="book">The book.</param>
    /// <param name="activeLoan">The open loan holding it, with its member loaded, or null.</param>
    /// <param name="utcNow">Reference time for the overdue calculation.</param>
    public static BookDetailDto ToDetailDto(this Book book, Loan? activeLoan, DateTime utcNow) => new(
        book.Id,
        book.Title,
        book.Author,
        book.Isbn,
        book.PublishedYear,
        book.Genre,
        book.AddedAtUtc,
        activeLoan is null
            ? null
            : new ActiveLoanSummaryDto(
                activeLoan.Id,
                activeLoan.MemberId,
                activeLoan.Member.FullName,
                activeLoan.BorrowedAtUtc,
                activeLoan.DueAtUtc,
                activeLoan.IsOverdueAt(utcNow),
                activeLoan.DaysOverdueAt(utcNow)));
}
