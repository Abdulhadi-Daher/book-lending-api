using FluentValidation;
using BookLending.Application.Common;

namespace BookLending.Application.Loans.Validators;

public sealed class BorrowBookRequestValidator : AbstractValidator<BorrowBookRequest>
{
    public BorrowBookRequestValidator()
    {
        RuleFor(r => r.BookId).EntityId();
        RuleFor(r => r.MemberId).EntityId();
    }
}
