using Microsoft.AspNetCore.Mvc;
using BookLending.Application.Books;
using BookLending.Application.Common;

namespace BookLending.Api.Controllers;

/// <summary>The catalogue.</summary>
[ApiController]
[Route("api/books")]
[Produces("application/json")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
public sealed class BooksController : ControllerBase
{
    private readonly IBookService _books;

    public BooksController(IBookService books) => _books = books;

    /// <summary>Searches the catalogue.</summary>
    /// <param name="query">Search term, author filter, availability filter and paging.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpGet]
    [ProducesResponseType<PagedResult<BookDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<BookDto>>> Search(
        [FromQuery] BookQuery query,
        CancellationToken cancellationToken)
    {
        return Ok(await _books.SearchAsync(query, cancellationToken));
    }

    /// <summary>Returns one book, along with the loan holding it if there is one.</summary>
    /// <param name="id">Book identifier.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpGet("{id:int}")]
    [ProducesResponseType<BookDetailDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BookDetailDto>> GetById(int id, CancellationToken cancellationToken)
    {
        return Ok(await _books.GetByIdAsync(id, cancellationToken));
    }

    /// <summary>Adds a book to the catalogue.</summary>
    /// <param name="request">The book to add.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpPost]
    [ProducesResponseType<BookDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BookDto>> Create(
        [FromBody] CreateBookRequest request,
        CancellationToken cancellationToken)
    {
        var book = await _books.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = book.Id }, book);
    }

    /// <summary>Updates a book.</summary>
    /// <param name="id">Book identifier.</param>
    /// <param name="request">The new details.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateBookRequest request,
        CancellationToken cancellationToken)
    {
        await _books.UpdateAsync(id, request, cancellationToken);
        return NoContent();
    }

    /// <summary>Removes a book that has never been lent out.</summary>
    /// <param name="id">Book identifier.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _books.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
