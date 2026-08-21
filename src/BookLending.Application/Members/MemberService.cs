using Microsoft.Extensions.Options;
using BookLending.Application.Abstractions;
using BookLending.Application.Common;
using BookLending.Domain.Entities;
using BookLending.Domain.Exceptions;
using BookLending.Domain.Options;

namespace BookLending.Application.Members;

public sealed class MemberService : IMemberService
{
    private readonly IMemberRepository _members;
    private readonly ILoanRepository _loans;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;
    private readonly LendingOptions _lending;

    public MemberService(
        IMemberRepository members,
        ILoanRepository loans,
        IUnitOfWork unitOfWork,
        IClock clock,
        IOptions<LendingOptions> lending)
    {
        _members = members;
        _loans = loans;
        _unitOfWork = unitOfWork;
        _clock = clock;
        _lending = lending.Value;
    }

    public async Task<PagedResult<MemberDto>> SearchAsync(MemberQuery query, CancellationToken cancellationToken = default)
    {
        var page = await _members.SearchAsync(query.Normalise(), _clock.UtcNow, cancellationToken);
        return page.Map(MemberMappings.ToDto);
    }

    public async Task<MemberDetailDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var member = await _members.GetWithLoanCountsAsync(id, _clock.UtcNow, cancellationToken)
            ?? throw new NotFoundException(nameof(Member), id);

        return member.ToDetailDto(_lending.MaxActiveLoansPerMember);
    }

    public async Task<MemberDto> CreateAsync(CreateMemberRequest request, CancellationToken cancellationToken = default)
    {
        var email = Member.NormaliseEmail(request.Email);
        await GuardEmailIsFreeAsync(email, excludingMemberId: null, cancellationToken);

        var member = new Member(request.FullName, email, NextMembershipNumber(), _clock.UtcNow);

        _members.Add(member);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new MemberWithLoanCounts(member, ActiveLoanCount: 0, OverdueLoanCount: 0, TotalLoanCount: 0).ToDto();
    }

    public async Task UpdateAsync(int id, UpdateMemberRequest request, CancellationToken cancellationToken = default)
    {
        var member = await _members.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Member), id);

        var email = Member.NormaliseEmail(request.Email);
        await GuardEmailIsFreeAsync(email, excludingMemberId: id, cancellationToken);

        member.UpdateDetails(request.FullName, email);

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task DeactivateAsync(int id, CancellationToken cancellationToken = default)
    {
        var member = await _members.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Member), id);

        // Closing a card while books are still out would strand those loans: nobody could renew or
        // be chased for them. The books come back first.
        var activeLoans = await _loans.CountActiveLoansAsync(id, cancellationToken);
        if (activeLoans > 0)
        {
            throw new BusinessRuleViolationException(
                DomainErrorCodes.MemberHasActiveLoans,
                $"{member.FullName} still has {activeLoans} book(s) out and cannot be deactivated until they are returned.");
        }

        member.Deactivate();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task ReactivateAsync(int id, CancellationToken cancellationToken = default)
    {
        var member = await _members.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Member), id);

        member.Reactivate();
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var member = await _members.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Member), id);

        if (await _loans.HasAnyLoansForMemberAsync(id, cancellationToken))
        {
            throw new BusinessRuleViolationException(
                DomainErrorCodes.MemberHasLoanHistory,
                $"{member.FullName} has borrowing history, which the loan records depend on. Deactivate the membership instead.");
        }

        _members.Remove(member);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Card numbers only have to be unique and unguessable enough not to collide; deriving one
    /// from a GUID avoids a round trip to find the highest number issued so far.
    /// </summary>
    private static string NextMembershipNumber() =>
        $"MBR-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";

    private async Task GuardEmailIsFreeAsync(string email, int? excludingMemberId, CancellationToken cancellationToken)
    {
        if (await _members.EmailExistsAsync(email, excludingMemberId, cancellationToken))
        {
            throw new BusinessRuleViolationException(
                DomainErrorCodes.DuplicateEmail,
                $"A member is already registered with the email address {email}.");
        }
    }
}
