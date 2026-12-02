# 02 — Routing and Middleware

## TL;DR

Middleware runs in the order I register it. I put error handling first, then request ID and logging, then auth, then the endpoints. If I get the order wrong, auth never runs or errors reach the client raw.

## The problem I hit

A request hit my API and failed, and nobody knew where it stopped. Was it blocked by auth? Did it reach the endpoint? Did a middleware step throw? The problem was order. Middleware runs in the order I register it. One wrong line in the pipeline can break auth, hide errors, or serve the wrong response.

> 💡 **Why this matters:** the pipeline is a chain. I read it top to bottom like a story: this runs first, this runs next, this is where the request ends.

```mermaid
flowchart LR
    A[Error handler] --> B[Request ID] --> C[Timing log] --> D[Auth] --> E[Endpoint]
```

## How it works

```csharp
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// Error handling runs FIRST, so it catches errors from every step below.
// In a real app this is UseExceptionHandler, which needs an error
// endpoint; a custom try/catch middleware does the same job here.
app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Unhandled error on {Method} {Path}",
            context.Request.Method, context.Request.Path);
        if (!context.Response.HasStarted)
        {
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(new { Error = "Something went wrong." });
        }
    }
});

// Request ID: one short ID per request, on the response and in Items.
app.Use(async (context, next) =>
{
    var requestId = Guid.NewGuid().ToString("N")[..8];
    context.Response.Headers.Append("X-Request-Id", requestId);
    context.Items["RequestId"] = requestId;
    await next(context);
});

// Auth runs before the endpoints. This pipeline is a teaching example
// with no login, so there is no UseAuthentication line here — in a real
// app I register a scheme, then call UseAuthentication() before
// UseAuthorization(), both before the Map calls.
app.MapGet("/hello", () => Results.Ok(new { Message = "Hello" }));

app.MapGet("/slow", async () =>
{
    await Task.Delay(100);
    return Results.Ok(new { Message = "Done" });
});

app.Run();
```

`app.Use(...)` registers middleware. It takes the `HttpContext` and a `next` delegate. Without `await next(context)`, the request never reaches the endpoint. The `MapGet` calls register the endpoints after the middleware, so the middleware runs first for every request. The `dotnet new web` template does not ship this exact pipeline: it has no error handler and no auth by default. I add `UseExceptionHandler` and `UseAuthorization` by hand, and `UseAuthorization` needs `builder.Services.AddAuthorization()` first.

> ⚠️ **Watch out:** a middleware that changes the response after the endpoint already started sending it throws, because headers cannot change once the response has started. I check `Response.HasStarted` before I touch headers or status.

## What can go wrong

I forget `await next(context)` and the request hangs or returns an empty response. I place auth after the endpoint mapping, so it never runs. A middleware throws and there is no error handler early in the pipeline, so the client gets a raw 500 with no useful body. A middleware reads the request body and the endpoint then sees an empty body, because the body stream was already consumed. I register the same middleware twice, so logging and timing run twice and the numbers look wrong.

> 📌 **Remember:** error handling first, auth before the endpoints, and every middleware calls `next`. I check the order before I check the code.

## When to use it

| Case | What I use |
| --- | --- |
| Work that must run for every request (request ID, timing) | Custom middleware, early in the pipeline |
| A check for one endpoint or one group only | An endpoint filter, not middleware |
| A thrown exception anywhere below | Error handling as the first middleware |
| Auth that must gate the endpoints | `UseAuthentication()` before `UseAuthorization()`, before the `Map` calls |

## Try it

1. Copy the code above into a project from `dotnet new web` and run it.
2. Call `/hello` with `curl -v` and find the `X-Request-Id` header.
3. Move the error handler below the request-ID middleware and throw from an endpoint — then move it back.

## Exit checklist

- [ ] Error handling is the first middleware in the pipeline.
- [ ] Auth runs before the `Map` calls, never after them.
- [ ] Every middleware calls `await next(context)`.
- [ ] No middleware changes headers or status after the response has started.

---

← Previous: [Minimal API vs Controller](01-minimal-api-vs-controller.md) | [Next: Dependency Injection →](03-dependency-injection.md) | [↑ Level contents](../README.md)
