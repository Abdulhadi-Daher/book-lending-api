using FluentValidation;

namespace BookLending.Application.Common;

/// <summary>
/// Rules that more than one request shares. Create and update carry the same fields, and every
/// search pages the same way, so the rules are written once and reused rather than copied.
/// </summary>
public static class CommonRules
{
    public static IRuleBuilderOptions<T, string> BookTitle<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(200);

    public static IRuleBuilderOptions<T, string> BookAuthor<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(120);

    public static IRuleBuilderOptions<T, string> BookIsbn<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty()
            .Must(Isbn.IsValid)
            .WithMessage("'{PropertyName}' must be a valid ISBN-10 or ISBN-13, including its check digit.");

    public static IRuleBuilderOptions<T, string?> BookGenre<T>(this IRuleBuilder<T, string?> rule) =>
        rule.MaximumLength(60);

    /// <summary>
    /// Old enough to cover the printing press, generous enough to cover next year. A null year is
    /// simply unknown, and range validators pass on null.
    /// </summary>
    public static IRuleBuilderOptions<T, int?> PublicationYear<T>(this IRuleBuilder<T, int?> rule) =>
        rule.InclusiveBetween(1450, DateTime.UtcNow.Year + 1);

    public static IRuleBuilderOptions<T, string> PersonName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(150);

    public static IRuleBuilderOptions<T, string> MemberEmail<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().EmailAddress().MaximumLength(256);

    public static IRuleBuilderOptions<T, int> PageNumber<T>(this IRuleBuilder<T, int> rule) =>
        rule.GreaterThanOrEqualTo(1);

    public static IRuleBuilderOptions<T, int> PageSize<T>(this IRuleBuilder<T, int> rule) =>
        rule.InclusiveBetween(1, QueryNormalisation.MaxPageSize);

    public static IRuleBuilderOptions<T, int> EntityId<T>(this IRuleBuilder<T, int> rule) =>
        rule.GreaterThan(0);
}
