using FluentValidation;
using BookLending.Application.Common;

namespace BookLending.Application.Books.Validators;

public sealed class UpdateBookRequestValidator : AbstractValidator<UpdateBookRequest>
{
    public UpdateBookRequestValidator()
    {
        RuleFor(r => r.Title).BookTitle();
        RuleFor(r => r.Author).BookAuthor();
        RuleFor(r => r.Isbn).BookIsbn();
        RuleFor(r => r.PublishedYear).PublicationYear();
        RuleFor(r => r.Genre).BookGenre();
    }
}
