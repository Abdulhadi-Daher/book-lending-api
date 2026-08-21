using BookLending.Application.Common;
using BookLending.Domain.Exceptions;

namespace BookLending.Application.Members;

/// <summary>Who is allowed to borrow, and what they are already holding.</summary>
public interface IMemberService
{
    Task<PagedResult<MemberDto>> SearchAsync(MemberQuery query, CancellationToken cancellationToken = default);

    /// <exception cref="NotFoundException">No member has this id.</exception>
    Task<MemberDetailDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <exception cref="BusinessRuleViolationException">Another member already uses this email.</exception>
    Task<MemberDto> CreateAsync(CreateMemberRequest request, CancellationToken cancellationToken = default);

    /// <exception cref="NotFoundException">No member has this id.</exception>
    /// <exception cref="BusinessRuleViolationException">Another member already uses this email.</exception>
    Task UpdateAsync(int id, UpdateMemberRequest request, CancellationToken cancellationToken = default);

    /// <summary>Suspends borrowing rights while leaving the member and their history in place.</summary>
    /// <exception cref="NotFoundException">No member has this id.</exception>
    /// <exception cref="BusinessRuleViolationException">They still have books out.</exception>
    Task DeactivateAsync(int id, CancellationToken cancellationToken = default);

    /// <exception cref="NotFoundException">No member has this id.</exception>
    Task ReactivateAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Erases a member who never borrowed anything. Anyone else has to be deactivated instead.</summary>
    /// <exception cref="NotFoundException">No member has this id.</exception>
    /// <exception cref="BusinessRuleViolationException">They have loans, open or historic.</exception>
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
