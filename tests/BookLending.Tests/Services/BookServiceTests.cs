using NSubstitute;
using BookLending.Application.Abstractions;
using BookLending.Application.Books;
using BookLending.Domain.Entities;
using BookLending.Domain.Exceptions;
using BookLending.Tests.Support;

namespace BookLending.Tests.Services;

public class BookServiceTests
{
    private readonly IBookRepository _books = Substitute.For<IBookRepository>();
    private readonly ILoanRepository _loans = Substitute.For<ILoanRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly FakeClock _clock = new(TestData.Now);

    private BookService CreateService() => new(_books, _loans, _unitOfWork, _clock);

    private static CreateBookRequest Request(string isbn = "978-0-13-235088-4") =>
        new("Clean Code", "Robert C. Martin", isbn, 2008, "Software");

    [Fact]
    public async Task CreateAsync_StripsTheSeparatorsFromTheIsbn()
    {
        _books.IsbnExistsAsync(Arg.Any<string>(), null, Arg.Any<CancellationToken>()).Returns(false);

        var book = await CreateService().CreateAsync(Request(), Cancellation.Token);

        Assert.Equal("9780132350884", book.Isbn);
        Assert.False(book.IsOnLoan);
        _books.Received(1).Add(Arg.Any<Book>());
    }

    [Fact]
    public async Task CreateAsync_ChecksTheIsbnInItsStoredForm()
    {
        // A separator-free ISBN must collide with the same number typed with dashes, which only
        // works if normalisation happens before the lookup.
        _books.IsbnExistsAsync("9780132350884", null, Arg.Any<CancellationToken>()).Returns(true);

        var exception = await Assert.ThrowsAsync<BusinessRuleViolationException>(
            () => CreateService().CreateAsync(Request("978-0-13-235088-4"), Cancellation.Token));

        Assert.Equal(DomainErrorCodes.DuplicateIsbn, exception.Code);
        _books.DidNotReceive().Add(Arg.Any<Book>());
    }

    [Fact]
    public async Task GetByIdAsync_FailsWhenTheBookDoesNotExist()
    {
        _books.GetByIdAsync(4, Arg.Any<CancellationToken>()).Returns((Book?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => CreateService().GetByIdAsync(4, Cancellation.Token));
    }

    [Fact]
    public async Task GetByIdAsync_ReportsWhoIsHoldingTheBook()
    {
        var book = TestData.Book();
        var loan = TestData.Loan(daysAgo: 20, book: book);
        _books.GetByIdAsync(4, Arg.Any<CancellationToken>()).Returns(book);
        _loans.GetActiveLoanForBookAsync(4, Arg.Any<CancellationToken>()).Returns(loan);

        var detail = await CreateService().GetByIdAsync(4, Cancellation.Token);

        Assert.True(detail.IsOnLoan);
        Assert.NotNull(detail.ActiveLoan);
        Assert.Equal("Amina Haddad", detail.ActiveLoan.MemberName);
        Assert.True(detail.ActiveLoan.IsOverdue);
        Assert.Equal(6, detail.ActiveLoan.DaysOverdue);
    }

    [Fact]
    public async Task DeleteAsync_RefusesWhileTheBookIsOut()
    {
        _books.GetByIdAsync(4, Arg.Any<CancellationToken>()).Returns(TestData.Book());
        _loans.GetActiveLoanForBookAsync(4, Arg.Any<CancellationToken>()).Returns(TestData.Loan());

        var exception = await Assert.ThrowsAsync<BusinessRuleViolationException>(() => CreateService().DeleteAsync(4, Cancellation.Token));

        Assert.Equal(DomainErrorCodes.BookOnLoanCannotBeDeleted, exception.Code);
    }

    [Fact]
    public async Task DeleteAsync_RefusesWhenTheBookHasBeenLentBefore()
    {
        _books.GetByIdAsync(4, Arg.Any<CancellationToken>()).Returns(TestData.Book());
        _loans.GetActiveLoanForBookAsync(4, Arg.Any<CancellationToken>()).Returns((Loan?)null);
        _loans.HasAnyLoansForBookAsync(4, Arg.Any<CancellationToken>()).Returns(true);

        var exception = await Assert.ThrowsAsync<BusinessRuleViolationException>(() => CreateService().DeleteAsync(4, Cancellation.Token));

        Assert.Equal(DomainErrorCodes.BookHasLoanHistory, exception.Code);
        _books.DidNotReceive().Remove(Arg.Any<Book>());
    }

    [Fact]
    public async Task DeleteAsync_RemovesABookNobodyHasEverBorrowed()
    {
        var book = TestData.Book();
        _books.GetByIdAsync(4, Arg.Any<CancellationToken>()).Returns(book);
        _loans.GetActiveLoanForBookAsync(4, Arg.Any<CancellationToken>()).Returns((Loan?)null);
        _loans.HasAnyLoansForBookAsync(4, Arg.Any<CancellationToken>()).Returns(false);

        await CreateService().DeleteAsync(4, Cancellation.Token);

        _books.Received(1).Remove(book);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task UpdateAsync_LetsABookKeepItsOwnIsbn()
    {
        var book = TestData.Book();
        _books.GetByIdAsync(4, Arg.Any<CancellationToken>()).Returns(book);
        _books.IsbnExistsAsync("9780132350884", 4, Arg.Any<CancellationToken>()).Returns(false);

        await CreateService().UpdateAsync(4, new UpdateBookRequest("Clean Code", "Uncle Bob", "9780132350884", 2008, "Software"), Cancellation.Token);

        Assert.Equal("Uncle Bob", book.Author);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
