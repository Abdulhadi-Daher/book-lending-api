namespace BookLending.Domain.Entities;

/// <summary>Somebody who may borrow books. Inactive members keep their history but cannot borrow.</summary>
public class Member
{
    private readonly List<Loan> _loans = [];

    public Member(string fullName, string email, string membershipNumber, DateTime joinedAtUtc)
    {
        FullName = Require(fullName, nameof(fullName));
        Email = NormaliseEmail(email);
        MembershipNumber = Require(membershipNumber, nameof(membershipNumber));
        JoinedAtUtc = joinedAtUtc;
        IsActive = true;
    }

    /// <summary>Required by EF Core to materialise instances read from the database.</summary>
    private Member()
    {
        FullName = null!;
        Email = null!;
        MembershipNumber = null!;
    }

    public int Id { get; private set; }

    public string FullName { get; private set; }

    /// <summary>Lower-cased on the way in so that the unique index is genuinely case insensitive.</summary>
    public string Email { get; private set; }

    /// <summary>Library card number, handed out when the member joins and never reused.</summary>
    public string MembershipNumber { get; private set; }

    public DateTime JoinedAtUtc { get; private set; }

    /// <summary>Whether the card is in good standing. Deactivated members cannot start new loans.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Every loan this member has ever taken out. Loaded on demand, never relied on for counting.</summary>
    public IReadOnlyCollection<Loan> Loans => _loans;

    public void UpdateDetails(string fullName, string email)
    {
        FullName = Require(fullName, nameof(fullName));
        Email = NormaliseEmail(email);
    }

    public void Deactivate() => IsActive = false;

    public void Reactivate() => IsActive = true;

    public static string NormaliseEmail(string email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        return email.Trim().ToLowerInvariant();
    }

    private static string Require(string value, string paramName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, paramName);
        return value.Trim();
    }
}
