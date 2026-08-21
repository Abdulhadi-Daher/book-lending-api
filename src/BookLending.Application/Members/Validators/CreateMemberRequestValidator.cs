using FluentValidation;
using BookLending.Application.Common;

namespace BookLending.Application.Members.Validators;

public sealed class CreateMemberRequestValidator : AbstractValidator<CreateMemberRequest>
{
    public CreateMemberRequestValidator()
    {
        RuleFor(r => r.FullName).PersonName();
        RuleFor(r => r.Email).MemberEmail();
    }
}
