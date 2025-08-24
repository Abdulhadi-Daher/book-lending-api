using FluentValidation;
using P1.Application.Common;

namespace P1.Application.Books.Validators;

public sealed class CreateBookRequestValidator : AbstractValidator<CreateBookRequest>
{
    public CreateBookRequestValidator()
    {
        RuleFor(r => r.Title).BookTitle();
        RuleFor(r => r.Author).BookAuthor();
        RuleFor(r => r.Isbn).BookIsbn();
        RuleFor(r => r.PublishedYear).PublicationYear();
        RuleFor(r => r.Genre).BookGenre();
    }
}
