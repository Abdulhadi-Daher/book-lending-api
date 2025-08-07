using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using P1.Infrastructure.Persistence;

namespace P1.Infrastructure;

/// <summary>Registration for everything this layer provides, so the API only has to make one call.</summary>
public static class DependencyInjection
{
    /// <summary>Registers the lending database and everything built on top of it.</summary>
    /// <param name="services">The container being built.</param>
    /// <param name="connectionString">
    /// Passed in rather than read from <c>IConfiguration</c>: the composition root decides where
    /// configuration comes from, and this layer stays out of that conversation.
    /// </param>
    /// <returns>The same collection, for chaining.</returns>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<LibraryDbContext>(options =>
            options.UseSqlServer(connectionString, sql => sql.MigrationsAssembly(typeof(DependencyInjection).Assembly.FullName)));

        return services;
    }
}
