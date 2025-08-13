using P1.Domain.Entities;

namespace P1.Application.Abstractions;

public interface IMemberRepository
{
    Task<Member?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Whether another member already uses this email address.</summary>
    /// <param name="email">Normalised email, as stored.</param>
    /// <param name="excludingMemberId">The member being edited, so it does not collide with itself.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    Task<bool> EmailExistsAsync(string email, int? excludingMemberId = null, CancellationToken cancellationToken = default);

    void Add(Member member);

    void Remove(Member member);
}
