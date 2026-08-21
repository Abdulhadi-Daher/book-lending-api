using FluentValidation;
using BookLending.Application.Common;

namespace BookLending.Application.Books.Validators;

public sealed class BookQueryValidator : AbstractValidator<BookQuery>
{
    public BookQueryValidator()
    {
        RuleFor(q => q.Page).PageNumber();
        RuleFor(q => q.PageSize).PageSize();
        RuleFor(q => q.Search).MaximumLength(200);
        RuleFor(q => q.Author).MaximumLength(120);
    }
}
