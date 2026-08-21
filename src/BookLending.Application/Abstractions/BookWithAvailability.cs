using BookLending.Domain.Entities;

namespace BookLending.Application.Abstractions;

/// <summary>
/// A book plus the one thing a caller always wants to know alongside it: whether it is on the
/// shelf right now. Kept as a repository result type so availability can be answered in the same
/// round trip as the search, instead of a follow-up query per book.
/// </summary>
/// <param name="Book">The book.</param>
/// <param name="ActiveLoanDueAtUtc">When the open loan is due back, or null if the book is available.</param>
public sealed record BookWithAvailability(Book Book, DateTime? ActiveLoanDueAtUtc);
