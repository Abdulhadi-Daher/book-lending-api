using FluentValidation;
using P1.Application.Common;

namespace P1.Application.Members.Validators;

public sealed class MemberQueryValidator : AbstractValidator<MemberQuery>
{
    public MemberQueryValidator()
    {
        RuleFor(q => q.Page).PageNumber();
        RuleFor(q => q.PageSize).PageSize();
        RuleFor(q => q.Search).MaximumLength(256);
    }
}
