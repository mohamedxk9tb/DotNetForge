// Example 02: Routing and Middleware
// This is a SNIPPET, not a full app. It shows the middleware pipeline order.
// Run it with: dotnet run (in a project created with "dotnet new web").
// Then call: curl -v http://localhost:5000/hello
// Watch the X-Request-Id header and the logs.

using System.Diagnostics;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Middleware 1 (runs first): add a request ID to every response.
app.Use(async (context, next) =>
{
    var requestId = Guid.NewGuid().ToString("N")[..8];
    context.Response.Headers.Append("X-Request-Id", requestId);
    context.Items["RequestId"] = requestId;

    // Without this line, the request never reaches the endpoint.
    await next(context);
});

// Middleware 2 (runs second): log how long the request took.
app.Use(async (context, next) =>
{
    var timer = Stopwatch.StartNew();
    await next(context);
    timer.Stop();

    var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
    logger.LogInformation(
        "{Method} {Path} -> {StatusCode} in {ElapsedMs} ms",
        context.Request.Method,
        context.Request.Path,
        context.Response.StatusCode,
        timer.ElapsedMilliseconds);
});

// Routing: endpoints are registered after the middleware.
app.MapGet("/hello", () => Results.Ok(new { Message = "Hello" }));

app.MapGet("/slow", async () =>
{
    await Task.Delay(200);
    return Results.Ok(new { Message = "Done, slowly." });
});

app.Run();
