using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using BookLending.Api.Filters;
using BookLending.Api.Middleware;
using BookLending.Api.OpenApi;
using BookLending.Application;
using BookLending.Application.Abstractions;
using BookLending.Domain.Options;
using BookLending.Infrastructure;
using BookLending.Infrastructure.Persistence;

// Local front-ends only. A deployed API would name its own origins here.
const string LocalDevelopmentCors = "local-development";

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

// --- The layers, each registered by its own extension --------------------------------------

builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);

// The lending policy is configuration, and a nonsensical policy should stop the app at startup
// rather than produce strange loans hours later.
builder.Services.AddOptions<LendingOptions>()
    .Bind(builder.Configuration.GetSection(LendingOptions.SectionName))
    .Validate(o => o.MaxActiveLoansPerMember > 0, "Lending:MaxActiveLoansPerMember must be greater than zero.")
    .Validate(o => o.LoanPeriodDays > 0, "Lending:LoanPeriodDays must be greater than zero.")
    .Validate(o => o.MaxRenewals >= 0, "Lending:MaxRenewals cannot be negative.")
    .ValidateOnStart();

// --- The web surface -----------------------------------------------------------------------

builder.Services.AddControllers(options => options.Filters.Add<ValidationFilter>())
    // Loan status travels as "Overdue", not as 1.
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Errors leave as problem details, with a trace id attached so a bug report ties to a log line.
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
    context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier);
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddLibrarySwagger();

// Readiness in one call: can the process answer, and can it reach its database.
builder.Services.AddHealthChecks()
    .AddDbContextCheck<LibraryDbContext>("database");

builder.Services.AddCors(options => options.AddPolicy(LocalDevelopmentCors, policy => policy
    .WithOrigins("http://localhost:3000", "http://localhost:5173")
    .AllowAnyHeader()
    .AllowAnyMethod()));

var app = builder.Build();

// --- The pipeline --------------------------------------------------------------------------

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    // Bring the local database up to date and give it a library worth clicking around in.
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

app.UseHttpsRedirection();
app.UseCors(LocalDevelopmentCors);

app.MapControllers();
app.MapHealthChecks("/health");

// There is nothing at the root worth serving, and the docs are what a visitor came for.
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

await app.RunAsync();

/// <summary>
/// Named so the integration tests can start this application in memory through
/// WebApplicationFactory. Top-level statements produce an internal Program class otherwise.
/// </summary>
public partial class Program;
