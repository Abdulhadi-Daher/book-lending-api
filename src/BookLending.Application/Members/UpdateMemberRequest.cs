namespace BookLending.Application.Members;

/// <summary>The editable details of a member. Membership numbers are never reissued.</summary>
/// <param name="FullName">Name.</param>
/// <param name="Email">Email address.</param>
public sealed record UpdateMemberRequest(string FullName, string Email);
