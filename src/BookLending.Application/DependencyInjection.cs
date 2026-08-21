using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using BookLending.Application.Books;
using BookLending.Application.Loans;
using BookLending.Application.Members;

namespace BookLending.Application;

/// <summary>Registers the services that hold the lending rules.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IBookService, BookService>();
        services.AddScoped<IMemberService, MemberService>();
        services.AddScoped<ILoanService, LoanService>();

        // Every AbstractValidator in this assembly, so adding a request type is one file.
        services.AddValidatorsFromAssemblyContaining<IBookService>(ServiceLifetime.Singleton);

        return services;
    }
}
