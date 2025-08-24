using FluentValidation;
using P1.Application.Common;

namespace P1.Application.Loans.Validators;

public sealed class LoanQueryValidator : AbstractValidator<LoanQuery>
{
    public LoanQueryValidator()
    {
        RuleFor(q => q.Page).PageNumber();
        RuleFor(q => q.PageSize).PageSize();
        RuleFor(q => q.Status).IsInEnum();
        RuleFor(q => q.MemberId!.Value).EntityId().When(q => q.MemberId.HasValue);
        RuleFor(q => q.BookId!.Value).EntityId().When(q => q.BookId.HasValue);
    }
}
