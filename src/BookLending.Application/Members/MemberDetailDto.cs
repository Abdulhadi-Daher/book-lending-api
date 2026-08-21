namespace BookLending.Application.Members;

/// <summary>A single member, with their full borrowing history summarised.</summary>
/// <param name="Id">Identifier.</param>
/// <param name="FullName">Name.</param>
/// <param name="Email">Email address, stored lower-cased.</param>
/// <param name="MembershipNumber">Library card number.</param>
/// <param name="JoinedAtUtc">When they joined.</param>
/// <param name="IsActive">Whether the card is in good standing.</param>
/// <param name="ActiveLoanCount">Books they have out right now.</param>
/// <param name="OverdueLoanCount">How many of those are late.</param>
/// <param name="TotalLoanCount">Everything they have ever borrowed.</param>
/// <param name="RemainingLoanAllowance">How many more books they may take out.</param>
public sealed record MemberDetailDto(
    int Id,
    string FullName,
    string Email,
    string MembershipNumber,
    DateTime JoinedAtUtc,
    bool IsActive,
    int ActiveLoanCount,
    int OverdueLoanCount,
    int TotalLoanCount,
    int RemainingLoanAllowance);
