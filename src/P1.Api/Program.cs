using P1.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");

builder.Services.AddControllers();
builder.Services.AddInfrastructure(connectionString);

var app = builder.Build();

app.UseHttpsRedirection();
app.MapControllers();

app.Run();
