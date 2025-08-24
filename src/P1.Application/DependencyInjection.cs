using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using P1.Application.Books;
using P1.Application.Loans;
using P1.Application.Members;

namespace P1.Application;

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
