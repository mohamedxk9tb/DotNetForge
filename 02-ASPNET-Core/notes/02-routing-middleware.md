# 02 — Routing and Middleware

## TL;DR

Middleware runs in the order I register it: error handling, HTTPS and static files, routing, auth, then the endpoints. The teaching app here uses two steps: error handler, then request log, then the endpoints. I register auth before the `Map` calls so the pipeline reads top to bottom; the real rule is `UseAuthentication` before `UseAuthorization`.

## The problem I hit

A request hit my API and failed, and nobody knew where it stopped. Blocked by auth? Did it reach the endpoint? Did a middleware step throw? The problem was order: one wrong line can break auth, hide errors, or serve the wrong response.

> 💡 **Why this matters:** the pipeline is a chain. I read it top to bottom like a story: this runs first, this runs next, this is where the request ends.

```mermaid
flowchart LR
    A[Error handler] --> B[HTTPS + Static files] --> C[Routing] --> D[Authentication] --> E[Authorization] --> F[Endpoint]
```

![Middleware pipeline](../../assets/middleware-pipeline.svg)

Read the diagram: a request passes down step by step — exception handling first, then HTTPS and static files, routing, authentication, authorization, and the endpoint last. The response travels back up the same steps. The teaching app here uses two steps: error handler, then request log — no auth, no timing log.

Two words I use here: authentication answers "who is calling?"; authorization answers "may this caller do this?" I meet both in Level 4.

![Middleware pipeline, animated](../../assets/animated/middleware-pipeline.svg)

The animated version shows the same idea: the red dot is the request.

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
        // If the endpoint already started the response, I cannot change
        // its status or body anymore. I log that, then rethrow: the
        // rethrow aborts the partial response instead of letting it
        // finish as if it succeeded, and it keeps the original stack.
        if (context.Response.HasStarted)
        {
            app.Logger.LogWarning(
                "Response already started on {Method} {Path}. Rethrowing to abort it.",
                context.Request.Method, context.Request.Path);
            throw;
        }
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(new { Error = "Something went wrong." });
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

// I register auth before the endpoints, so the pipeline reads top to
// bottom. This pipeline is a teaching example with no login, so there
// is no UseAuthentication line here — in a real app I register a
// scheme, then call UseAuthentication() before UseAuthorization(),
// both before the Map calls.
app.MapGet("/hello", () => Results.Ok(new { Message = "Hello" }));

app.MapGet("/slow", async () =>
{
    await Task.Delay(100);
    return Results.Ok(new { Message = "Done" });
});

// Throws on purpose, so I can watch the error handler catch it.
app.MapGet("/boom", () => throw new InvalidOperationException("Boom."));

app.Run();
```

`app.Use(...)` registers middleware. It takes the `HttpContext` and a `next` delegate. Without `await next(context)`, the request never reaches the endpoint. The `MapGet` calls register the endpoints after the middleware, so the middleware runs first for every request. The `dotnet new web` template ships no error handler and no auth. I add `UseExceptionHandler` and `UseAuthorization` by hand, and `UseAuthorization` needs `builder.Services.AddAuthorization()` first.

### Request lifecycle

![Request lifecycle](../../assets/request-lifecycle.svg)

Read the diagram: the client sends a request. Kestrel receives it and hands it to the middleware pipeline. The middleware runs in order — auth and logging live here. Routing finds the matching endpoint. The endpoint runs my code and calls a service, which talks to the database, and the answer travels back the same way. One line per box: Client sends, Kestrel receives, Middleware checks, Routing finds, Endpoint answers, Service works, Database stores.

> ⚠️ **Watch out:** a middleware that changes the response after the endpoint already started sending it throws: headers cannot change once the response has started. I check `Response.HasStarted` first — when it has started, I log and rethrow, so the partial response aborts instead of finishing as if it succeeded.

## What can go wrong

I forget `await next(context)` and the request hangs or returns empty. I place auth after the endpoint mapping, so the guard sits below what it guards. A `Map` call only registers an endpoint, so middleware after it still runs — the order that truly breaks is `UseAuthentication` after `UseAuthorization`. A middleware throws with no error handler early on, so the client gets a raw 500 with no useful body. A middleware reads the request body, so the endpoint then sees an empty body — the stream was already consumed. I register the same middleware twice, so the logs run twice. A failed request logged as 200: when `next()` throws, `StatusCode` is still 200, so I track a failed flag and log 500 instead.

> 📌 **Remember:** error handling first, `UseAuthentication` before `UseAuthorization`, and every middleware calls `next`. I check the order before I check the code.

## When to use it

| Case | What I use |
| --- | --- |
| Work that must run for every request (request ID, timing) | Custom middleware, early in the pipeline |
| A check for one endpoint or one group only | An endpoint filter, not middleware |
| A thrown exception anywhere below | Error handling as the first middleware |
| Auth that must gate the endpoints | `UseAuthentication()` before `UseAuthorization()`, before the `Map` calls |

## Try it

1. Replace the template's `Program.cs` in a project from `dotnet new web` with the code above and run it.
2. Call `/hello` with `curl -v` and find the `X-Request-Id` header.
3. Call `/boom` and read the 500 with the one error shape. Then move the error handler below the request-ID middleware, call `/boom` again, and see the raw error — then move it back.

## Exit checklist

- [ ] Error handling is the first middleware in the pipeline.
- [ ] Auth is registered before the `Map` calls, so the pipeline reads top to bottom.
- [ ] Every middleware calls `await next(context)`.
- [ ] No middleware changes headers or status after the response has started.

---

← Previous: [Minimal API vs Controller](01-minimal-api-vs-controller.md) | [Next: Dependency Injection →](03-dependency-injection.md) | [↑ Level contents](../README.md)

Task: [task2.md](../tasks/task2.md) | Example: [02-routing-middleware.cs](../examples/02-routing-middleware.cs)
