using Microsoft.Extensions.DependencyInjection;
using P1.Application.Books;

namespace P1.Application;

/// <summary>Registers the services that hold the lending rules.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IBookService, BookService>();

        return services;
    }
}
