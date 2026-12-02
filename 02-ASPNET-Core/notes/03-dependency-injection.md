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
// singleton at startup. It is on in Development by default, and I keep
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

> ⚠️ **Watch out:** scoped is per request, not per user. A scoped cart is empty on the next request, because the next request gets a new instance. A cart that must survive across requests needs a store keyed by user — for example a singleton `ConcurrentDictionary<string, List<string>>` keyed by user id — not a scoped service.

## What can go wrong

I register a service as singleton but it holds user data, and user A sees user B's data. I inject a scoped service into a singleton and the app throws at startup or serves stale data — scope validation in Development catches this early, and that is a good thing. I register a service as transient but it opens a database connection each time, and I run out of connections under load. I forget to register a service and the app crashes at startup with a clear error — this one is actually good, because it fails fast instead of failing at 3am.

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

1. Copy the code above into a project from `dotnet new web` and run it.
2. Call `/greet/Ali` twice and read the two responses.
3. Register `Greeter` as a singleton, inject a scoped service into it, and read the startup error.

## Exit checklist

- [ ] Every service is registered with the shortest safe lifetime.
- [ ] No service is created with `new` inside an endpoint.
- [ ] No scoped service is injected into a singleton.
- [ ] No singleton holds user data or request data.

---

← Previous: [Routing and Middleware](02-routing-middleware.md) | [Next: Configuration and Logging →](04-configuration-logging.md) | [↑ Level contents](../README.md)
