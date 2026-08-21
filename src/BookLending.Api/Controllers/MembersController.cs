using Microsoft.AspNetCore.Mvc;
using BookLending.Application.Common;
using BookLending.Application.Loans;
using BookLending.Application.Members;

namespace BookLending.Api.Controllers;

/// <summary>Library membership.</summary>
[ApiController]
[Route("api/members")]
[Produces("application/json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
public sealed class MembersController : ControllerBase
{
    private readonly IMemberService _members;
    private readonly ILoanService _loans;

    public MembersController(IMemberService members, ILoanService loans)
    {
        _members = members;
        _loans = loans;
    }

    /// <summary>Searches the membership list.</summary>
    /// <param name="query">Search term, active-only filter and paging.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpGet]
    [ProducesResponseType<PagedResult<MemberDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<MemberDto>>> Search(
        [FromQuery] MemberQuery query,
        CancellationToken cancellationToken)
    {
        return Ok(await _members.SearchAsync(query, cancellationToken));
    }

    /// <summary>Returns one member and a summary of their borrowing.</summary>
    /// <param name="id">Member identifier.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpGet("{id:int}")]
    [ProducesResponseType<MemberDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MemberDetailDto>> GetById(int id, CancellationToken cancellationToken)
    {
        return Ok(await _members.GetByIdAsync(id, cancellationToken));
    }

    /// <summary>Everything this member has borrowed, most pressing first.</summary>
    /// <param name="id">Member identifier.</param>
    /// <param name="query">Status filter and paging. The member filter is set from the route.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpGet("{id:int}/loans")]
    [ProducesResponseType<PagedResult<LoanDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagedResult<LoanDto>>> GetLoans(
        int id,
        [FromQuery] LoanQuery query,
        CancellationToken cancellationToken)
    {
        return Ok(await _loans.GetForMemberAsync(id, query, cancellationToken));
    }

    /// <summary>Issues a library card.</summary>
    /// <param name="request">The new member.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpPost]
    [ProducesResponseType<MemberDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MemberDto>> Create(
        [FromBody] CreateMemberRequest request,
        CancellationToken cancellationToken)
    {
        var member = await _members.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = member.Id }, member);
    }

    /// <summary>Updates a member's details.</summary>
    /// <param name="id">Member identifier.</param>
    /// <param name="request">The new details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateMemberRequest request,
        CancellationToken cancellationToken)
    {
        await _members.UpdateAsync(id, request, cancellationToken);
        return NoContent();
    }

    /// <summary>Suspends borrowing rights. Requires that the member has nothing out.</summary>
    /// <param name="id">Member identifier.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpPost("{id:int}/deactivate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
    {
        await _members.DeactivateAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Restores borrowing rights.</summary>
    /// <param name="id">Member identifier.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpPost("{id:int}/reactivate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Reactivate(int id, CancellationToken cancellationToken)
    {
        await _members.ReactivateAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Deletes a member who has never borrowed anything.</summary>
    /// <param name="id">Member identifier.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _members.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
