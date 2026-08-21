using FluentValidation;
using BookLending.Application.Common;

namespace BookLending.Application.Members.Validators;

public sealed class UpdateMemberRequestValidator : AbstractValidator<UpdateMemberRequest>
{
    public UpdateMemberRequestValidator()
    {
        RuleFor(r => r.FullName).PersonName();
        RuleFor(r => r.Email).MemberEmail();
    }
}
