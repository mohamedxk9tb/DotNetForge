# Minimal API vs Controller

## The real problem

You ship a small API. Your team grows. New developers open the code and ask: where does a request go? In a big app, the answer is hard to find. Endpoints live in many files. Some logic hides in filters. Some hides in base classes. A new hire changes one thing and breaks three endpoints.

The real problem is not "which style is faster." The real problem is: how do we keep the code easy to read, easy to test, and easy to change when the team grows?

## Options

**Option A: Minimal API.** You map endpoints in `Program.cs` or in small endpoint files. Each endpoint is a short lambda or method. No base class. No attributes on a class.

**Option B: Controller.** You create a class that inherits from `ControllerBase`. You add methods with attributes like `[HttpGet]` and `[HttpPost]`. The framework finds the class and routes requests to it.

**Option C: Mix both.** Use Minimal APIs for simple endpoints and controllers for complex areas. This is allowed. Many real teams do it.

## Trade-offs

Minimal APIs are short and direct. You see the route and the logic in one place. They have less boilerplate. They are a good fit for small services and microservices.

Controllers are structured. They group related endpoints in one class. They work well with filters, model binding, and large teams. They are the older, well-known style. Every ASP.NET developer knows them.

Minimal APIs can become messy in `Program.cs` if you put everything there. Controllers can become messy too, when one controller grows to 500 lines with ten actions.

## The senior decision and why

For this level, use Minimal APIs. The reason is simple: you learn the core ideas faster. You see routing, binding, and responses without extra layers. You can still move to controllers later. The ideas transfer.

For a big team with many endpoints and shared filters, a senior may choose controllers. That is a valid choice. The senior decision is not "one style always wins." It is "pick the style that fits the size of the app and the size of the team."

## Code

```csharp
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// A simple GET endpoint. No controller class needed.
app.MapGet("/hello", () => Results.Ok(new { Message = "Hello" }));

// A POST endpoint. The framework binds the JSON body to the record.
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

## Line-by-line walkthrough

`WebApplication.CreateBuilder(args)` builds the app and reads config. `builder.Build()` creates the app object. `app.MapGet("/hello", ...)` maps a GET route to a handler. The handler returns `Results.Ok(...)`, which sends status 200 with JSON. `app.MapPost("/todos", ...)` maps a POST route. The `TodoInput` parameter is bound from the JSON body automatically. If the title is empty, we return 400. If it is valid, we create a `Todo` and return 201 with a location header. `app.Run()` starts the server.

## What can go wrong in production

First, `Program.cs` grows to 1,000 lines. Nobody can find anything. Second, you copy the same validation code into ten endpoints. A bug fix in one place never reaches the others. Third, you return different error shapes from different endpoints. Clients cannot parse errors in one way.

## How to debug it

Start with the route. Run the app and call the endpoint with `curl`. If you get 404, the route is wrong or the app did not map it. Check the order of `Map` calls and the exact path. If you get 400, the JSON body does not match the model. Print the model or log the request. If the endpoint works locally but not in production, check the port, the URL, and the reverse proxy settings.

## How a senior would review this in a PR

A senior asks: is `Program.cs` small? Are endpoints grouped in small files? Is validation in one place? Are status codes correct (201 for create, 400 for bad input)? Is the response shape the same across endpoints? If the PR adds a fifth endpoint to `Program.cs`, the senior asks for a separate endpoint file.

## Common mistakes

- Putting all endpoints in `Program.cs`.
- Returning 200 for a create instead of 201.
- Returning a plain string as an error instead of a JSON object.
- Using a controller and a Minimal API for the same route, so one hides the other.
- Copying validation logic instead of sharing it.

**Key takeaway:** Minimal APIs and controllers both work. Pick one style for a project and stay consistent. Keep endpoints small. Keep `Program.cs` thin. Move logic into services so endpoints stay short.

---

← Previous: [Pattern Matching](../../01-CSharp-for-Backend/notes/06-pattern-matching.md) | [Next: Routing and Middleware →](02-routing-middleware.md) | [↑ Level contents](../README.md)
