using Blogging_Platform_API;
using Blogging_Platform_API.Endpoints;
using Blogging_Platform_API.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=blogging.db";

builder.Services.AddDbContext<BloggingPlatformDb>(options =>
    options.UseSqlite(connectionString));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BloggingPlatformDb>();
    if (db.Database.IsRelational())
    {
        db.Database.Migrate();
    }
}

app.MapGet("/health", () => TypedResults.Ok(new { status = "Healthy" }))
    .WithTags("Health")
    .WithSummary("Health check endpoint");

app.MapCategoryEndpoints();
app.MapTagEndpoints();
app.MapPostEndpoints();
app.MapCommentEndpoints();

app.Run();

public partial class Program { }
