# Routing and Middleware

## The real problem

A request hits your API. It must pass through several steps: logging, authentication, routing, and the endpoint. In production, a request fails and nobody knows where it stopped. Was it blocked by auth? Did it reach the endpoint? Did a middleware step throw?

The real problem is order. Middleware runs in the order you register it. One wrong line in the pipeline can break auth, hide errors, or serve the wrong response.

## Options

**Option A: Use the default pipeline.** `UseHttpsRedirection`, `UseAuthorization`, then `Map` calls. This is fine for most apps. The defaults are safe.

**Option B: Add custom middleware.** You write a small class or a lambda that runs before or after the endpoint. Use it for logging, timing, or request IDs.

**Option C: Use endpoint filters.** Filters run only for one endpoint or a group. They are a lighter way to add behavior to a few endpoints instead of the whole pipeline.

## Trade-offs

Custom middleware affects every request. That is powerful and dangerous. A slow middleware slows everything. A buggy middleware breaks everything. Endpoint filters are safer because they touch only some endpoints, but they cannot do work that must happen before routing, like adding a request ID.

The default pipeline is simple and tested. Custom middleware gives control. More control means more ways to break the app.

## The senior decision and why

Use the default pipeline first. Add custom middleware only when you have a clear reason, like a request ID or a timing log. Keep each middleware small and focused on one job. Put it in the right place in the order. Auth must run before the endpoint. Error handling must run early so it catches errors from later steps.

## Code

```csharp
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Custom middleware: adds a request ID to every response.
// It runs for every request, in the order it is registered.
app.Use(async (context, next) =>
{
    var requestId = Guid.NewGuid().ToString("N")[..8];
    context.Response.Headers.Append("X-Request-Id", requestId);
    context.Items["RequestId"] = requestId;

    await next(context);
});

// Routing happens here. Map calls register endpoints.
app.MapGet("/hello", () => Results.Ok(new { Message = "Hello" }));

app.MapGet("/slow", async () =>
{
    await Task.Delay(100);
    return Results.Ok(new { Message = "Done" });
});

app.Run();
```

## Line-by-line walkthrough

`app.Use(...)` registers middleware. It takes the `HttpContext` and a `next` delegate. We create a short request ID and add it as a response header. We also store it in `context.Items` so later code can read it. `await next(context)` calls the next step in the pipeline. Without this line, the request never reaches the endpoint. `app.MapGet` registers the endpoints after the middleware, so the middleware runs first for every request.

## What can go wrong in production

First, you forget `await next(context)`. The request hangs or returns an empty response. Second, you place auth after the endpoint mapping, so it never runs. Third, a middleware throws and there is no error handler early in the pipeline, so the client gets a raw 500 with no useful body. Fourth, a middleware reads the request body and the endpoint then sees an empty body, because the body stream was already consumed. Fifth, you register the same middleware twice by mistake, so logging and timing run twice and the numbers look wrong. Sixth, a middleware changes the response after the endpoint already started sending it, which throws an error because headers cannot change once the response has started.

## How to debug it

Add a log line at the start and end of each middleware. Send one request and read the logs in order. The last log line before the failure tells you which step broke. Check the `X-Request-Id` header in the response to match a request with its logs. Use `curl -v` to see status, headers, and body together. If the response is empty, the pipeline stopped early: some middleware did not call `next`. Comment out your custom middleware one by one and test again. When the request works, the last middleware you removed is the suspect. Also check `context.Response.HasStarted` before you try to change headers or status in a later step.

## How a senior would review this in a PR

A senior checks the order first. Is error handling early? Is auth before the endpoints? Does every middleware call `next`? Is the middleware small, with one job? Does it avoid slow work like database calls? Is there a test that sends a request through the full pipeline?

## Common mistakes

- Forgetting to call `next`.
- Registering auth after `Map` calls.
- Reading the request body in middleware without enabling buffering.
- Doing heavy work in middleware, like calling an external API for every request.
- Adding ten middlewares when one filter would do.

**Key takeaway:** The pipeline is a chain. Order is everything. Keep middleware small, call `next`, and log enough to trace one request from start to finish.

---

← Previous: [Minimal API vs Controller](01-minimal-api-vs-controller.md) | [Next: Dependency Injection →](03-dependency-injection.md) | [↑ Level contents](../README.md)
