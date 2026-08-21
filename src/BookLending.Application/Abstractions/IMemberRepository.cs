using BookLending.Application.Common;
using BookLending.Application.Members;
using BookLending.Domain.Entities;

namespace BookLending.Application.Abstractions;

public interface IMemberRepository
{
    Task<Member?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Whether another member already uses this email address.</summary>
    /// <param name="email">Normalised email, as stored.</param>
    /// <param name="excludingMemberId">The member being edited, so it does not collide with itself.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    Task<bool> EmailExistsAsync(string email, int? excludingMemberId = null, CancellationToken cancellationToken = default);

    /// <summary>One page of members, each with their loan tallies counted in the database.</summary>
    /// <param name="query">Filters and paging.</param>
    /// <param name="asOfUtc">The moment overdue loans are measured against.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    Task<PagedResult<MemberWithLoanCounts>> SearchAsync(MemberQuery query, DateTime asOfUtc, CancellationToken cancellationToken = default);

    /// <summary>One member with their loan tallies, or null if there is no such member.</summary>
    /// <param name="id">Member identifier.</param>
    /// <param name="asOfUtc">The moment overdue loans are measured against.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    Task<MemberWithLoanCounts?> GetWithLoanCountsAsync(int id, DateTime asOfUtc, CancellationToken cancellationToken = default);

    void Add(Member member);

    void Remove(Member member);
}
