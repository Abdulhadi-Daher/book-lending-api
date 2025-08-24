using FluentValidation;
using P1.Application.Common;

namespace P1.Application.Members.Validators;

public sealed class CreateMemberRequestValidator : AbstractValidator<CreateMemberRequest>
{
    public CreateMemberRequestValidator()
    {
        RuleFor(r => r.FullName).PersonName();
        RuleFor(r => r.Email).MemberEmail();
    }
}
