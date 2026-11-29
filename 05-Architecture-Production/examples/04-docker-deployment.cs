// Example 04 — Docker and Deployment
// A small Program.cs that logs startup info and exposes a health check.
// Pair it with the multi-stage Dockerfile in notes/04-docker-deployment.md.
// Build: docker build -t shop-api:1.0.0 .
// Run:   docker run -d -p 8080:8080 --name shop shop-api:1.0.0
// Check: curl http://localhost:8080/health

using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

var builder = WebApplication.CreateBuilder(args);

// Log where the app is running, so a bad deploy is easy to spot.
var logger = LoggerFactory.Create(b => b.AddConsole()).CreateLogger("Startup");
logger.LogInformation(
    "Starting Shop API in {Environment} on {Urls}",
    builder.Environment.EnvironmentName,
    builder.Configuration["ASPNETCORE_URLS"] ?? "default URL");

var app = builder.Build();

// Health check: the platform calls this to know if the app is alive.
app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    environment = app.Environment.EnvironmentName,
    time = DateTimeOffset.UtcNow
}));

// A tiny read endpoint, so you can test the container end to end.
app.MapGet("/products", () => new[]
{
    new { id = 1, name = "Keyboard", price = 50 },
    new { id = 2, name = "Mouse", price = 25 }
});

app.Run();
