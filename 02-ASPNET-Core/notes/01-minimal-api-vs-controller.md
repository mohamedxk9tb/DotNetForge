# 01 — Minimal API vs Controller

## TL;DR

I use Minimal APIs for a small service: the route and the logic sit in one place, with no base class. For a big team with many endpoints and shared filters, I may use controllers instead. I pick one style per route group and stay consistent; by default, one style for the whole project.

## The problem I hit

I shipped a small API, and as it grew, new developers opened the code and asked: where does a request go? Endpoints lived in many files. Some logic hid in filters. Some hid in base classes. A new hire changed one thing and broke three endpoints. The real problem was not "which style is faster". The real problem was: how do I keep the code easy to read, easy to test, and easy to change when the team grows?

> 💡 **Why this matters:** the style I pick decides where a new developer looks first. I want that answer to be one obvious place.

## How it works

```csharp
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// A simple GET endpoint. No controller class is needed.
app.MapGet("/hello", () => Results.Ok(new { Message = "Hello" }));

// A POST endpoint. The framework binds the JSON body to the record,
// and it binds route values, query strings, and headers the same way.
// A Minimal API endpoint can also use an endpoint filter for one
// endpoint only, instead of middleware (a step in the request pipeline — I explain it fully in note 02) for the whole app.
app.MapPost("/todos", (TodoInput input) =>
{
    if (string.IsNullOrWhiteSpace(input.Title))
    {
        return Results.BadRequest(new { Error = "Title is required." });
    }

    var todo = new Todo(Guid.NewGuid(), input.Title, false);
    return Results.Created($"/todos/{todo.Id}", todo);
});

app.Run();

public record TodoInput(string Title);
public record Todo(Guid Id, string Title, bool IsDone);
```

`WebApplication.CreateBuilder(args)` builds the app and reads config. `app.MapGet("/hello", ...)` maps a GET route to a handler that returns 200 with JSON. `app.MapPost("/todos", ...)` maps a POST route, and the `TodoInput` parameter is bound from the JSON body automatically. A valid create returns 201 with a location header. A controller does the same job with a class that inherits from `ControllerBase` and methods marked `[HttpGet]` and `[HttpPost]`.

> ⚠️ **Watch out:** `Program.cs` grows to 1,000 lines if I put every endpoint in it. I move endpoints into small files grouped by resource, and I move logic into services.

## What can go wrong

I copy the same validation code into ten endpoints, and a bug fix in one place never reaches the others. I return different error shapes from different endpoints, so clients cannot parse errors in one way. I use a controller and a Minimal API for the same route, so one hides the other. I return 200 for a create instead of 201, so clients cannot tell a create from a read.

> 📌 **Remember:** my one error shape for this level is `{ Error, Errors? }` — a message, plus a field-error list only for validation. I use it in every note, every example, and the todo-api project. On the wire the same shape arrives with lowercase names — `{"error": "..."}` — because ASP.NET Core serializes JSON as camelCase by default; in my C# code I still write `Error`.

## When to use it

| Case | What I use |
| --- | --- |
| A small service, a few endpoints, a small team | Minimal APIs |
| Many endpoints, shared filters, a large team | Controllers |
| A simple endpoint that needs one extra check | An endpoint filter on a Minimal API |
| A project that already uses one style | The same style — one style per route group, and by default one style for the whole project. I do not mix both for the same route or the same resource |

## Try it

1. Replace the contents of the template's `Program.cs` in a project from `dotnet new web` with the code above and run it.
2. Call `POST /todos` with an empty title, then with a valid title, and read the status codes.
3. Move the two endpoints into a separate file grouped by resource and keep `Program.cs` thin.

## Exit checklist

- [ ] `Program.cs` is thin: endpoints live in small files, logic lives in services.
- [ ] Validation sits in one place, not copied into every endpoint.
- [ ] A create returns 201, bad input returns 400, and every error uses `{ Error, Errors? }`.
- [ ] One style per route group (by default, one style for the whole project).

---

← Previous: [Web Foundations](00-web-foundations.md) | [Next: Routing and Middleware →](02-routing-middleware.md) | [↑ Level contents](../README.md)

Task: [task1.md](../tasks/task1.md) | Example: [01-minimal-api-vs-controller.cs](../examples/01-minimal-api-vs-controller.cs)
