# 03 — Dependency Injection

## TL;DR

I register services in the container and let the framework build them: scoped for anything that holds request data, singleton only for stateless services, transient for small fresh helpers. Scoped means one instance per request — not one instance per user.

## The problem I hit

My endpoint needed a database, a logger, and an email sender. I created them with `new` inside the endpoint. Then I could not test the endpoint without a real database, and I could not swap the email sender for a fake one in tests. Worse, a service held a database connection, two endpoints shared it at the same time, and data leaked from one user to another. The problem was lifetime: who creates the service, how long does it live, and who cleans it up?

> 💡 **Why this matters:** a wrong lifetime is a bug that only appears under load, with two users at once. I choose the lifetime before I write the service.

## How it works

```csharp
var builder = WebApplication.CreateBuilder(args);

// Scoped: one Greeter per request. Safe and simple.
builder.Services.AddScoped<IGreeter, Greeter>();

// Scope validation (ValidateScopes) catches a scoped service inside a
// singleton when the singleton is first resolved — on the first request,
// not at startup. It is on in Development by default, and I keep
// it that way: a bad registration should fail on my machine, not on the
// server. I keep it in Development only — I do not switch it on in Production.
var app = builder.Build();

// The framework injects IGreeter. No "new" in the endpoint.
app.MapGet("/greet/{name}", (string name, IGreeter greeter) =>
{
    return Results.Ok(new { Message = greeter.Greet(name) });
});

app.Run();

// Types must come AFTER the top-level statements in a Program.cs file.
// A small service. The interface keeps the endpoint testable.
public interface IGreeter
{
    string Greet(string name);
}

public sealed class Greeter : IGreeter
{
    public string Greet(string name) => $"Hello, {name}!";
}
```

`IGreeter` is an interface. The endpoint depends on the interface, not the class. `AddScoped<IGreeter, Greeter>()` tells the container: when someone asks for `IGreeter`, create a `Greeter`, one per request. In the `MapGet` handler, the framework sees the `IGreeter` parameter, asks the container, and passes the instance in.

![DI lifetimes](../../assets/di-lifetimes.svg)

Read the diagram: three boxes, three lifetimes. Transient makes a new object every time it is asked for — light, stateless services. Scoped makes one object per HTTP request — the `DbContext` lives here, and it is the default I reach for. Singleton makes one object for the whole app lifetime — config and cache live here, and they must be thread-safe. The rule at the bottom is the one I never break: a long-lived service must never hold a short-lived one.

![DI lifetimes, animated](../../assets/animated/di-lifetimes.svg)

> ⚠️ **Watch out:** scoped is per request, not per user. A scoped cart is empty on the next request, because the next request gets a new instance. A cart that must survive across requests needs a store keyed by user — for example a singleton `ConcurrentDictionary<string, ConcurrentBag<string>>` keyed by user id, so two requests for the same user cannot corrupt the same list — not a scoped service.

## What can go wrong

I register a service as singleton but it holds user data, and user A sees user B's data. I inject a scoped service into a singleton and the app throws on the first request that resolves it, or serves stale data — scope validation in Development catches this early, and that is a good thing. I register a service as transient but it opens a database connection each time, and I run out of connections under load. I forget to register a service and the app crashes at startup with a clear error — this one is actually good, because it fails fast instead of failing at 3am.

> 📌 **Remember:** I never inject a scoped service into a singleton. The container stops me, and it is right: the singleton would hold a dead request's data forever.

## When to use it

| Case | What I use |
| --- | --- |
| Anything that touches a database or holds request data | Scoped |
| A stateless service, like a config reader | Singleton |
| A small, stateless helper I want fresh each time | Transient |
| Data that must live across requests for one user | A store keyed by user id, not a scoped service |
| A dependency I want to fake in a test | An interface, injected — never `new` in the endpoint |

## Try it

1. Replace the contents of the template's `Program.cs` in a project from `dotnet new web` with the code above and run it.
2. Call `/greet/Ali` twice and read the two responses.
3. Add a scoped service — a `RequestClock` class that records when the request started — take it in `Greeter`'s constructor, register `Greeter` as a singleton, call `/greet/Ali`, and read the error on the first request.

## Exit checklist

- [ ] Every service is registered with the shortest safe lifetime.
- [ ] No service is created with `new` inside an endpoint.
- [ ] No scoped service is injected into a singleton.
- [ ] A singleton holds user data only as a store keyed by user id, with a thread-safe value — never one shared list, never request data.

---

← Previous: [Routing and Middleware](02-routing-middleware.md) | [Next: Configuration and Logging →](04-configuration-logging.md) | [↑ Level contents](../README.md)

Task: [task3.md](../tasks/task3.md) | Example: [03-dependency-injection.cs](../examples/03-dependency-injection.cs)
