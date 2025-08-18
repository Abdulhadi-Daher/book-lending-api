using Microsoft.AspNetCore.Mvc;
using P1.Application.Loans;

namespace P1.Api.Controllers;

/// <summary>Lending: books going out and coming back.</summary>
[ApiController]
[Route("api/loans")]
[Produces("application/json")]
public sealed class LoansController : ControllerBase
{
    private readonly ILoanService _loans;

    public LoansController(ILoanService loans) => _loans = loans;

    /// <summary>Returns one loan.</summary>
    /// <param name="id">Loan identifier.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<LoanDto>> GetById(int id, CancellationToken cancellationToken)
    {
        return Ok(await _loans.GetByIdAsync(id, cancellationToken));
    }

    /// <summary>Lends a book to a member.</summary>
    /// <param name="request">Which book, which member.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpPost]
    public async Task<ActionResult<LoanDto>> Borrow(
        [FromBody] BorrowBookRequest request,
        CancellationToken cancellationToken)
    {
        var loan = await _loans.BorrowAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = loan.Id }, loan);
    }
}
