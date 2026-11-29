// Example 03: Dependency Injection
// This is a SNIPPET, not a full app. It shows the three service lifetimes.
// Run it with: dotnet run (in a project created with "dotnet new web").
// Then call: curl http://localhost:5000/demo
// Call it twice. The scoped ID changes, the singleton ID stays the same.

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

// Singleton: one instance for the whole app. Use for stateless services.
builder.Services.AddSingleton<ISingletonService, DemoService>();

// Scoped: one instance per request. Use for anything with request data.
builder.Services.AddScoped<IScopedService, DemoService>();

// Transient: a new instance every time it is asked for.
builder.Services.AddTransient<ITransientService, DemoService>();

var app = builder.Build();

app.MapGet("/demo", (
    ISingletonService singleton,
    IScopedService scoped,
    ITransientService transient1,
    ITransientService transient2) =>
{
    // transient1 and transient2 are two DIFFERENT objects.
    return Results.Ok(new
    {
        SingletonId = singleton.Id,
        ScopedId = scoped.Id,
        TransientId1 = transient1.Id,
        TransientId2 = transient2.Id,
        TransientAreDifferent = transient1.Id != transient2.Id,
    });
});

app.Run();

// Types must come AFTER the top-level statements in a Program.cs file.
public interface ISingletonService
{
    Guid Id { get; }
}

public interface IScopedService
{
    Guid Id { get; }
}

public interface ITransientService
{
    Guid Id { get; }
}

// One class, three lifetimes. Each registration gets its own instance.
public sealed class DemoService
    : ISingletonService, IScopedService, ITransientService
{
    public Guid Id { get; } = Guid.NewGuid();
}
