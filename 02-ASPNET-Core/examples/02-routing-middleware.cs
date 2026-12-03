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

// Error handling runs FIRST, so it catches errors from every step below,
// including the timing middleware. Without the HasStarted check, writing
// a 500 after the endpoint already started the response would throw.
// When the response has started, I log and rethrow instead: the rethrow
// aborts the partial response instead of letting it finish as if it
// succeeded, and it keeps the original stack.
// This pipeline is a teaching example with no login: in a real app I add
// UseAuthentication() before UseAuthorization(), both before the Map calls.
app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (Exception ex)
    {
        var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Unhandled error on {Method} {Path}",
            context.Request.Method, context.Request.Path);
        if (context.Response.HasStarted)
        {
            logger.LogWarning(
                "Response already started on {Method} {Path}. Rethrowing to abort it.",
                context.Request.Method, context.Request.Path);
            throw;
        }
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(new { Error = "Something went wrong." });
    }
});

// Middleware 2 (runs second): add a request ID to every response.
app.Use(async (context, next) =>
{
    var requestId = Guid.NewGuid().ToString("N")[..8];
    context.Response.Headers.Append("X-Request-Id", requestId);
    context.Items["RequestId"] = requestId;

    // Without this line, the request never reaches the endpoint.
    await next(context);
});

// Middleware 3 (runs third): log how long the request took.
// try/finally, so the timing is logged even when the endpoint throws:
// without it, a request to /boom would log nothing at all.
// The failed flag matters: when next() throws, the error handler above
// turns it into a 500, but Response.StatusCode here is still the
// default 200 — so I log 500 myself instead of recording a 200 for a
// failed request. (The same failed-flag shape lives in the
// ecommerce-api timing middleware in Level 5.)
app.Use(async (context, next) =>
{
    var timer = Stopwatch.StartNew();
    var failed = false;
    try
    {
        await next(context);
    }
    catch
    {
        failed = true;
        throw;
    }
    finally
    {
        timer.Stop();

        var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
        logger.LogInformation(
            "{Method} {Path} -> {StatusCode} in {ElapsedMs} ms",
            context.Request.Method,
            context.Request.Path,
            failed ? StatusCodes.Status500InternalServerError : context.Response.StatusCode,
            timer.ElapsedMilliseconds);
    }
});

// Endpoints are registered after the middleware, so the middleware runs
// first for every request.
app.MapGet("/hello", () => Results.Ok(new { Message = "Hello" }));

app.MapGet("/slow", async () =>
{
    await Task.Delay(200);
    return Results.Ok(new { Message = "Done, slowly." });
});

// Throws on purpose: the error handler above turns it into a 500 with
// the one error shape, and the timing middleware still logs it.
app.MapGet("/boom", () => throw new InvalidOperationException("Boom."));

app.Run();
