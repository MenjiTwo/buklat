using Buklat.Data;
using Buklat.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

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

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=buklat.db";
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
