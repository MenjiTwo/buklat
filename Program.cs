using Buklat.Data;
using Buklat.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(port))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(kvp => kvp.Value?.Errors.Count > 0)
                .ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value!.Errors.Select(e => e.ErrorMessage).ToArray()
                );

            var firstMessage = errors.Values.SelectMany(v => v).FirstOrDefault() ?? "Validation failed.";
            return new BadRequestObjectResult(new { error = firstMessage, errors });
        };
    });

var isContainer = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("VERCEL"))
                  || !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("BUKLAT_CONTAINER"));
var connectionString = isContainer
    ? "Data Source=/tmp/buklat.db;Foreign Keys=True"
    : (builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=buklat.db;Foreign Keys=True");
builder.Services.AddDbContext<BuklatDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddSingleton<RealtimeEventBus>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BuklatDbContext>();
    await DbSeeder.SeedAsync(db);
    await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode = WAL;");
    await db.Database.ExecuteSqlRawAsync("PRAGMA foreign_keys = ON;");
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();

app.Run();
