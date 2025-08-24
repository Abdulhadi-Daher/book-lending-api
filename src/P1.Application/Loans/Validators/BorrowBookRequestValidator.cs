using FluentValidation;
using P1.Application.Common;

namespace P1.Application.Loans.Validators;

public sealed class BorrowBookRequestValidator : AbstractValidator<BorrowBookRequest>
{
    public BorrowBookRequestValidator()
    {
        RuleFor(r => r.BookId).EntityId();
        RuleFor(r => r.MemberId).EntityId();
    }
}
