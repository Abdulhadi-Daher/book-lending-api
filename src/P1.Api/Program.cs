using System.Text.Json.Serialization;
using P1.Api.Filters;
using P1.Api.Middleware;
using P1.Api.OpenApi;
using Microsoft.EntityFrameworkCore;
using P1.Application;
using P1.Application.Abstractions;
using P1.Domain.Options;
using P1.Infrastructure;
using P1.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

// Loan status travels as "Overdue", not as 1.
builder.Services.AddControllers(options => options.Filters.Add<ValidationFilter>())
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Errors leave as problem details, with a trace id attached so a report can be tied to a log line.
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
    context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier);
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddLibrarySwagger();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);

// The lending policy is configuration, and a nonsensical policy should stop the app at startup
// rather than produce strange loans later.
builder.Services.AddOptions<LendingOptions>()
    .Bind(builder.Configuration.GetSection(LendingOptions.SectionName))
    .Validate(o => o.MaxActiveLoansPerMember > 0, "Lending:MaxActiveLoansPerMember must be greater than zero.")
    .Validate(o => o.LoanPeriodDays > 0, "Lending:LoanPeriodDays must be greater than zero.")
    .Validate(o => o.MaxRenewals >= 0, "Lending:MaxRenewals cannot be negative.")
    .ValidateOnStart();

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    // Bring the local database up to date and give it something to look at.
    await using var scope = app.Services.CreateAsyncScope();
    var context = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
    var clock = scope.ServiceProvider.GetRequiredService<IClock>();

    await context.Database.MigrateAsync();
    await DbInitializer.SeedAsync(context, clock.UtcNow);
}

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "Book Lending API v1");
    options.DocumentTitle = "Book Lending API";
});

// There is nothing at the root worth serving, and the docs are what a visitor came for.
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

app.UseHttpsRedirection();
app.MapControllers();

await app.RunAsync();

/// <summary>
/// Named so the integration tests can spin this application up in memory through
/// WebApplicationFactory. Top-level statements produce an internal Program class otherwise.
/// </summary>
public partial class Program;
