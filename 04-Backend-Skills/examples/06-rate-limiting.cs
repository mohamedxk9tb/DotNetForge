// Example 06 - Rate Limiting
// SNIPPET, not a runnable project: copy RateLimitSetup into a Minimal
// API project to run it.
// .NET 10, C# 14, nullable enabled.
// Login: 5 requests per minute per IP. General API: 100 per minute per IP.
// Over the limit, the server returns 429 with a Retry-After header.

using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

public static class RateLimitSetup
{
    // Call this from Program.cs before building the app:
    // RateLimitSetup.AddRateLimiting(builder);
    // Then call app.UseRateLimiter() before your endpoints.
    public static void AddRateLimiting(WebApplicationBuilder builder)
    {
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // I write the Retry-After header myself when a request is
            // rejected. The built-in limiter does not send it on its
            // own, and without it a good client cannot back off cleanly.
            options.OnRejected = async (context, token) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        ((int)retryAfter.TotalSeconds).ToString();
                }
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                await context.HttpContext.Response.WriteAsync(
                    "Too many requests. Try again later.", token);
            };

            // Strict limit for login: 5 tries per minute per IP.
            options.AddPolicy("login", context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 5,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));

            // Loose limit for the general API: 100 per minute per IP.
            options.AddPolicy("general", context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 100,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));
        });
    }

    // Example use. Call this from Program.cs after UseRateLimiter():
    // RateLimitSetup.Map(app);
    public static void Map(WebApplication app)
    {
        app.MapPost("/login", (LoginRequest request) =>
            Results.Ok(new { Message = "Login checked." }))
            .RequireRateLimiting("login");

        app.MapGet("/products", () =>
            Results.Ok(new[] { "Book", "Pen" }))
            .RequireRateLimiting("general");
    }
}

public sealed record LoginRequest(string UserName, string Password);
