using System.Reflection;
using Microsoft.OpenApi;

namespace BookLending.Api.OpenApi;

/// <summary>Swagger generation, kept out of Program.cs so the startup file stays readable.</summary>
public static class SwaggerRegistration
{
    public static IServiceCollection AddLibrarySwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();

        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Book Lending API",
                Version = "v1",
                Description =
                    "Lending books to members. Books are single copies, so one on loan cannot be " +
                    "borrowed again; members are capped at a fixed number of open loans; and every " +
                    "loan has a due date, after which it counts as overdue.\n\n" +
                    "Refusals come back as problem details with a stable `code` - for example " +
                    "`book_already_on_loan` or `loan_limit_reached` - which is what a client should " +
                    "branch on rather than the message."
            });

            // The XML comments in the source are the documentation; there is no second copy to
            // keep in step. Application and Domain contribute the DTO and enum descriptions.
            foreach (var assembly in new[]
                     {
                         Assembly.GetExecutingAssembly(),
                         typeof(Application.DependencyInjection).Assembly,
                         typeof(Domain.Entities.Book).Assembly
                     })
            {
                var xml = Path.Combine(AppContext.BaseDirectory, $"{assembly.GetName().Name}.xml");

                if (File.Exists(xml))
                {
                    options.IncludeXmlComments(xml);
                }
            }

            options.SupportNonNullableReferenceTypes();
        });

        return services;
    }
}
