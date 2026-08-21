namespace BookLending.Application.Abstractions;

/// <summary>
/// One transactional boundary over the repositories. Repositories stage changes; this commits
/// them, so a service can make several edits and have them land together or not at all.
/// </summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
