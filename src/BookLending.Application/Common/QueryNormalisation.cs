using BookLending.Application.Books;
using BookLending.Application.Loans;
using BookLending.Application.Members;

namespace BookLending.Application.Common;

/// <summary>
/// Paging defaults, applied in the service rather than trusted from the wire. Request validation
/// rejects nonsense paging with a 400, but clamping here means a missing value still behaves.
/// </summary>
public static class QueryNormalisation
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public static (int Page, int PageSize) Clamp(int page, int pageSize) =>
        (page < 1 ? 1 : page,
         pageSize switch
         {
             <= 0 => DefaultPageSize,
             > MaxPageSize => MaxPageSize,
             _ => pageSize
         });

    public static BookQuery Normalise(this BookQuery query)
    {
        var (page, pageSize) = Clamp(query.Page, query.PageSize);
        return query with { Page = page, PageSize = pageSize };
    }

    public static MemberQuery Normalise(this MemberQuery query)
    {
        var (page, pageSize) = Clamp(query.Page, query.PageSize);
        return query with { Page = page, PageSize = pageSize };
    }

    public static LoanQuery Normalise(this LoanQuery query)
    {
        var (page, pageSize) = Clamp(query.Page, query.PageSize);
        return query with { Page = page, PageSize = pageSize };
    }
}
