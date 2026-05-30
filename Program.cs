using Microsoft.EntityFrameworkCore;
using RestApi.Data;
using RestApi.Endpoints;
using RestApi.Middleware;
using RestApi.Services;

var builder = WebApplication.CreateBuilder(args);

// --- Configuration: connection string from env var (12-factor), fallback to appsettings ---
var connectionString =
    builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException(
        "No database connection string configured. Set ConnectionStrings__Default (env var) or ConnectionStrings:Default.");

// --- Services (Dependency Injection) ---
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddScoped<IProductService, ProductService>();

builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>("database");

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Product Catalog REST API", Version = "v1" });
});

var app = builder.Build();

// --- Middleware pipeline ---
app.UseGlobalExceptionHandling();

// Swagger always on — this is a demo/assessment API.
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Product Catalog REST API v1");
    c.RoutePrefix = "swagger";
});

// --- Endpoints ---
app.MapProductEndpoints();

// Health check that actually verifies the DB connection.
app.MapHealthChecks("/health", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        var result = System.Text.Json.JsonSerializer.Serialize(new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(e => new { name = e.Key, status = e.Value.Status.ToString() })
        });
        await context.Response.WriteAsync(result);
    }
});

app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

// --- Auto-migrate on startup (runs pending EF migrations, applies seed data) ---
await ApplyMigrationsAsync(app);

app.Run();

static async Task ApplyMigrationsAsync(WebApplication app)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    const int maxAttempts = 10;
    for (var attempt = 1; attempt <= maxAttempts; attempt++)
    {
        try
        {
            await db.Database.MigrateAsync();
            logger.LogInformation("Database migrations applied successfully.");
            return;
        }
        catch (Exception ex) when (attempt < maxAttempts)
        {
            logger.LogWarning(ex, "Database not ready (attempt {Attempt}/{Max}). Retrying in 3s...", attempt, maxAttempts);
            await Task.Delay(TimeSpan.FromSeconds(3));
        }
    }
}

// Exposed for potential integration testing.
public partial class Program { }
