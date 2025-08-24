using FluentValidation;
using P1.Application.Common;

namespace P1.Application.Members.Validators;

public sealed class UpdateMemberRequestValidator : AbstractValidator<UpdateMemberRequest>
{
    public UpdateMemberRequestValidator()
    {
        RuleFor(r => r.FullName).PersonName();
        RuleFor(r => r.Email).MemberEmail();
    }
}
