namespace BookLending.Application.Loans;

/// <summary>A request to take a book off the shelf.</summary>
/// <param name="BookId">The book to borrow.</param>
/// <param name="MemberId">The member borrowing it.</param>
public sealed record BorrowBookRequest(int BookId, int MemberId);
