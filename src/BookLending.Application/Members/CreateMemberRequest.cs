namespace BookLending.Application.Members;

/// <summary>Everything needed to issue a library card. The card number is assigned by the library.</summary>
/// <param name="FullName">Name.</param>
/// <param name="Email">Email address.</param>
public sealed record CreateMemberRequest(string FullName, string Email);
