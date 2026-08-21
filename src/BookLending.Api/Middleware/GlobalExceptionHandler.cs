using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BookLending.Domain.Exceptions;

namespace BookLending.Api.Middleware;

/// <summary>
/// Turns exceptions into problem details, so the controllers can stay free of try/catch and the
/// services can signal a refusal by throwing rather than by returning a result object nobody reads.
///
/// <para>Every rule violation carries a stable <c>code</c>, which is what a client should branch
/// on. The human-readable detail is for the developer reading the response.</para>
/// </summary>
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetails;
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(IProblemDetailsService problemDetails, ILogger<GlobalExceptionHandler> logger)
    {
        _problemDetails = problemDetails;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var problem = Map(exception, httpContext);

        if (problem.Status >= StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception on {Method} {Path}.", httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            // Expected refusals are not failures of the system; they are the system working.
            _logger.LogInformation(
                "{Method} {Path} refused with {Status}: {Detail}",
                httpContext.Request.Method,
                httpContext.Request.Path,
                problem.Status,
                problem.Detail);
        }

        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;

        return await _problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problem
        });
    }

    private static ProblemDetails Map(Exception exception, HttpContext httpContext) => exception switch
    {
        NotFoundException notFound => Problem(
            StatusCodes.Status404NotFound,
            "Resource not found",
            notFound.Message,
            code: "not_found",
            httpContext),

        BusinessRuleViolationException violation => Problem(
            StatusCodes.Status409Conflict,
            "Lending rule violated",
            violation.Message,
            violation.Code,
            httpContext),

        // Somebody else changed this loan between it being read and being saved.
        DbUpdateConcurrencyException => Problem(
            StatusCodes.Status409Conflict,
            "Conflicting update",
            "This record was changed by somebody else while you were working on it. Reload it and try again.",
            code: "concurrent_update",
            httpContext),

        OperationCanceledException => Problem(
            StatusCodesExtra.ClientClosedRequest,
            "Request cancelled",
            "The request was cancelled before it finished.",
            code: "request_cancelled",
            httpContext),

        // Anything unrecognised is a bug. Say so, and say nothing else.
        _ => Problem(
            StatusCodes.Status500InternalServerError,
            "Unexpected error",
            "Something went wrong handling this request.",
            code: "internal_error",
            httpContext)
    };

    private static ProblemDetails Problem(int status, string title, string detail, string code, HttpContext httpContext) =>
        new()
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = $"{httpContext.Request.Method} {httpContext.Request.Path}",
            Extensions = { ["code"] = code }
        };
}

/// <summary>Status codes ASP.NET Core does not name.</summary>
internal static class StatusCodesExtra
{
    /// <summary>nginx's convention for "the client hung up", useful in logs and harmless to clients.</summary>
    public const int ClientClosedRequest = 499;
}
