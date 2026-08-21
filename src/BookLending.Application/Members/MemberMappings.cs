using BookLending.Application.Abstractions;

namespace BookLending.Application.Members;

public static class MemberMappings
{
    public static MemberDto ToDto(this MemberWithLoanCounts source) => new(
        source.Member.Id,
        source.Member.FullName,
        source.Member.Email,
        source.Member.MembershipNumber,
        source.Member.JoinedAtUtc,
        source.Member.IsActive,
        source.ActiveLoanCount,
        source.OverdueLoanCount);

    /// <param name="source">The member and their loan tallies.</param>
    /// <param name="maxActiveLoans">The borrowing cap, used to work out what they have left.</param>
    public static MemberDetailDto ToDetailDto(this MemberWithLoanCounts source, int maxActiveLoans) => new(
        source.Member.Id,
        source.Member.FullName,
        source.Member.Email,
        source.Member.MembershipNumber,
        source.Member.JoinedAtUtc,
        source.Member.IsActive,
        source.ActiveLoanCount,
        source.OverdueLoanCount,
        source.TotalLoanCount,
        Math.Max(0, maxActiveLoans - source.ActiveLoanCount));
}
