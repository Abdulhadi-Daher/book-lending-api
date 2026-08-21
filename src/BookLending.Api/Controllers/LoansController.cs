using Microsoft.AspNetCore.Mvc;
using BookLending.Application.Common;
using BookLending.Application.Loans;

namespace BookLending.Api.Controllers;

/// <summary>Lending: books going out and coming back.</summary>
[ApiController]
[Route("api/loans")]
[Produces("application/json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
public sealed class LoansController : ControllerBase
{
    private readonly ILoanService _loans;

    public LoansController(ILoanService loans) => _loans = loans;

    /// <summary>Searches loans by status, member or book.</summary>
    /// <param name="query">Status, member and book filters, and paging.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpGet]
    [ProducesResponseType<PagedResult<LoanDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<LoanDto>>> Search(
        [FromQuery] LoanQuery query,
        CancellationToken cancellationToken)
    {
        return Ok(await _loans.SearchAsync(query, cancellationToken));
    }

    /// <summary>Every book that is out and past its due date, soonest due first.</summary>
    /// <param name="page">1-based page number.</param>
    /// <param name="pageSize">Items per page.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpGet("overdue")]
    [ProducesResponseType<PagedResult<LoanDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<LoanDto>>> Overdue(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        return Ok(await _loans.GetOverdueAsync(page, pageSize, cancellationToken));
    }

    /// <summary>Returns one loan.</summary>
    /// <param name="id">Loan identifier.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpGet("{id:int}")]
    [ProducesResponseType<LoanDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LoanDto>> GetById(int id, CancellationToken cancellationToken)
    {
        return Ok(await _loans.GetByIdAsync(id, cancellationToken));
    }

    /// <summary>Lends a book to a member.</summary>
    /// <param name="request">Which book, which member.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpPost]
    [ProducesResponseType<LoanDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LoanDto>> Borrow(
        [FromBody] BorrowBookRequest request,
        CancellationToken cancellationToken)
    {
        var loan = await _loans.BorrowAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = loan.Id }, loan);
    }

    /// <summary>Takes a book back. The response says how late it was, if it was.</summary>
    /// <param name="id">Loan identifier.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpPost("{id:int}/return")]
    [ProducesResponseType<LoanDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LoanDto>> Return(int id, CancellationToken cancellationToken)
    {
        return Ok(await _loans.ReturnAsync(id, cancellationToken));
    }

    /// <summary>Extends a loan by another lending period.</summary>
    /// <param name="id">Loan identifier.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpPost("{id:int}/renew")]
    [ProducesResponseType<LoanDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LoanDto>> Renew(int id, CancellationToken cancellationToken)
    {
        return Ok(await _loans.RenewAsync(id, cancellationToken));
    }
}
