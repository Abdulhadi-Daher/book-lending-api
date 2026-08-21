namespace BookLending.Domain.Exceptions;

/// <summary>
/// Every lending rule that can reject a request. These strings are part of the API contract:
/// they travel to clients in the <c>code</c> member of the problem details response.
/// </summary>
public static class DomainErrorCodes
{
    public const string BookAlreadyOnLoan = "book_already_on_loan";
    public const string BookOnLoanCannotBeDeleted = "book_on_loan_cannot_be_deleted";
    public const string BookHasLoanHistory = "book_has_loan_history";
    public const string DuplicateIsbn = "duplicate_isbn";
    public const string DuplicateEmail = "duplicate_email";
    public const string MemberInactive = "member_inactive";
    public const string MemberHasOverdueLoan = "member_has_overdue_loan";
    public const string MemberHasActiveLoans = "member_has_active_loans";
    public const string MemberHasLoanHistory = "member_has_loan_history";
    public const string LoanLimitReached = "loan_limit_reached";
    public const string LoanAlreadyReturned = "loan_already_returned";
    public const string OverdueLoanCannotBeRenewed = "overdue_loan_cannot_be_renewed";
    public const string RenewalLimitReached = "renewal_limit_reached";
}
