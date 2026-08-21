using BookLending.Domain.Entities;

namespace BookLending.Application.Abstractions;

/// <summary>
/// A member together with the loan tallies that every member view needs. Counted in the database
/// rather than by loading their loans, because a long-standing member has a lot of history and
/// none of it is needed to say how many books they are holding today.
/// </summary>
/// <param name="Member">The member.</param>
/// <param name="ActiveLoanCount">Books currently out.</param>
/// <param name="OverdueLoanCount">Of those, how many are past due.</param>
/// <param name="TotalLoanCount">Every loan they have ever had.</param>
public sealed record MemberWithLoanCounts(Member Member, int ActiveLoanCount, int OverdueLoanCount, int TotalLoanCount);
