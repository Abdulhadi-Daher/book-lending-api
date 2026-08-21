using BookLending.Application.Common;

namespace BookLending.Tests.Domain;

public class IsbnTests
{
    [Theory]
    [InlineData("978-0-13-235088-4")]   // Clean Code, with separators
    [InlineData("9780132350884")]       // and without
    [InlineData("978 0 441 01359 3")]   // spaces count as separators too
    [InlineData("0-306-40615-2")]       // ISBN-10
    [InlineData("080442957X")]          // ISBN-10 whose check digit is ten
    public void IsValid_AcceptsRealIsbns(string isbn)
    {
        Assert.True(Isbn.IsValid(isbn));
    }

    [Theory]
    [InlineData("978-0-13-235088-5")]   // right shape, wrong check digit
    [InlineData("0-306-40615-3")]       // same, ISBN-10
    [InlineData("97801323508")]         // eleven digits: neither length
    [InlineData("97801323508845")]      // fourteen digits
    [InlineData("978013235088X")]       // X is only legal as an ISBN-10 check digit
    [InlineData("")]
    [InlineData(null)]
    public void IsValid_RejectsEverythingElse(string? isbn)
    {
        Assert.False(Isbn.IsValid(isbn));
    }
}
