using Microsoft.EntityFrameworkCore;
using P1.Application;
using P1.Application.Abstractions;
using P1.Infrastructure;
using P1.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

builder.Services.AddControllers();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(connectionString);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    // Bring the local database up to date and give it something to look at.
    await using var scope = app.Services.CreateAsyncScope();
    var context = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
    var clock = scope.ServiceProvider.GetRequiredService<IClock>();

    await context.Database.MigrateAsync();
    await DbInitializer.SeedAsync(context, clock.UtcNow);
}

app.UseHttpsRedirection();
app.MapControllers();

await app.RunAsync();
