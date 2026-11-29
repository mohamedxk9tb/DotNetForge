# Dependency Injection

## The real problem

Your endpoint needs a database, a logger, and an email sender. You create them with `new` inside the endpoint. Now you cannot test the endpoint without a real database. You cannot swap the email sender for a fake one in tests. Every endpoint creates its own copy of the same service, and the code is full of `new` calls that hide the real dependencies.

In production, a service holds a database connection. Two endpoints share it at the same time. Requests clash. Data leaks from one user to another. The real problem is lifetime: who creates the service, how long does it live, and who cleans it up?

## Options

**Option A: Create services with `new` in each endpoint.** Simple at first. Terrible later. No sharing, no testing, no control over lifetime.

**Option B: Use the built-in dependency injection (DI) container.** You register services in `Program.cs` with `AddScoped`, `AddSingleton`, or `AddTransient`. The framework creates them and passes them to your endpoints. This is the standard way in ASP.NET Core.

**Option C: Use a service locator.** You ask the container for a service by type inside your code. It works, but it hides dependencies. A reader cannot see what a class needs. Seniors avoid it.

## Trade-offs

DI adds a small learning curve. You must learn three lifetimes and when to use each. In return, you get testable code and clear dependencies. `new` is easy to understand, but it ties your code to concrete classes and makes tests slow and fragile.

Singleton is cheap: one instance for the whole app. Scoped is safe: one instance per request. Transient is fresh: a new instance every time. Pick the wrong one and you get bugs that only appear under load.

## The senior decision and why

Use the built-in DI container. Register services with the shortest safe lifetime. Use scoped for anything that touches a database or holds request data. Use singleton only for stateless services, like a configuration reader. Use transient for small, stateless helpers. Never inject a scoped service into a singleton. The container will stop you, and it is right: the singleton would hold a dead request's data forever.

## Code

```csharp
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

// Scoped: one Greeter per request. Safe and simple.
builder.Services.AddScoped<IGreeter, Greeter>();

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

## Line-by-line walkthrough

`IGreeter` is an interface. The endpoint depends on the interface, not the class. `Greeter` is the real implementation. `AddScoped<IGreeter, Greeter>()` tells the container: when someone asks for `IGreeter`, create a `Greeter`, one per request. In the `MapGet` handler, `IGreeter greeter` is a parameter. The framework sees it, asks the container, and passes the instance in. The endpoint never calls `new`. It only uses the interface.

## What can go wrong in production

First, you register a service as singleton but it holds user data. User A sees user B's data. Second, you inject a scoped service into a singleton and the app throws at startup or serves stale data. Third, you register a service as transient but it opens a database connection each time, and you run out of connections under load. Fourth, you forget to register a service and the app crashes at startup with a clear error — this one is actually good, because it fails fast instead of failing at 3 a.m.

## How to debug it

Read the startup error first. The container tells you exactly which service is missing and which class asked for it. If data leaks between users, check the lifetime: is the service singleton when it should be scoped? Add a log line in the service constructor with the instance ID. If the same ID appears in two different requests, the lifetime is wrong. If a service is null, you probably created the class with `new` instead of letting the container create it.

## How a senior would review this in a PR

A senior checks three things. Is the service registered with the right lifetime? Does the class depend on interfaces, not concrete classes? Is there a test that passes a fake implementation? If the PR adds a `new Database()` inside an endpoint, the senior asks for DI instead. If the PR registers everything as singleton "for speed," the senior asks what state each service holds.

## Common mistakes

- Injecting a scoped service into a singleton.
- Using singleton for a service that holds request data.
- Creating services with `new` inside endpoints.
- Registering the same service twice with different lifetimes.
- Using the service locator pattern to hide dependencies.
- Making everything transient and opening a new connection per use.

**Key takeaway:** DI is not magic. It is a list of "when someone asks for X, build Y." Learn the three lifetimes. Register with the shortest safe one. Let the container build your objects so your code stays testable.

---

← Previous: [Routing and Middleware](02-routing-middleware.md) | [Next: Configuration and Logging →](04-configuration-logging.md) | [↑ Level contents](../README.md)
