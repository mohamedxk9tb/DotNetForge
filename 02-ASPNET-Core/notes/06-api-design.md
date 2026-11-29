# API Design

## The real problem

Your API works, but nobody can use it without asking you questions. One endpoint is `/getTodos`. Another is `/todo/create`. A third returns 200 when a create fails. Clients guess. Mobile developers write workarounds. A year later, you must change a response shape, and three apps break at once.

The real problem is not code. It is a contract. An API is a promise to its clients. A bad promise is expensive to keep and expensive to break.

## Options

**Option A: REST with clear resources.** Nouns in the URL, HTTP verbs for actions. `GET /todos`, `POST /todos`, `GET /todos/{id}`, `PUT /todos/{id}`, `DELETE /todos/{id}`. Status codes carry meaning: 201 for create, 404 for not found.

**Option B: RPC style.** Verbs in the URL, like `/createTodo` and `/deleteTodo`. Easy to write at first. Hard to keep consistent as the API grows.

**Option C: GraphQL.** Clients ask for exactly the fields they need. Powerful and flexible. It adds a new layer, new tooling, and new ways to write slow queries. Too much for most small APIs.

## Trade-offs

REST is simple, well known, and easy to cache. It can be chatty: a client may need three calls to get one screen of data. RPC is easy to start, but every team invents its own style, so the API becomes a mess of verbs. GraphQL fixes over-fetching, but it needs more skill and more care with performance.

## The senior decision and why

Use REST for this level and for most small APIs. Resources are nouns. Verbs live in HTTP methods, not in the URL. Use the right status code. Use the same response shape everywhere. Version the API when you must change it: `/api/v1/todos` today, `/api/v2/todos` when the shape changes. Never break v1 without warning.

## Code

```csharp
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// A group keeps the /api/v1/todos prefix in one place.
var todos = app.MapGroup("/api/v1/todos");

todos.MapGet("/", () =>
{
    return Results.Ok(new List<Todo>());
});

todos.MapGet("/{id:guid}", (Guid id) =>
{
    // Not found: return 404 with the same error shape as everywhere.
    return Results.NotFound(new { Error = $"Todo {id} was not found." });
});

todos.MapPost("/", (CreateTodoRequest request) =>
{
    if (string.IsNullOrWhiteSpace(request.Title))
    {
        return Results.BadRequest(new { Error = "Title is required." });
    }

    var todo = new Todo(Guid.NewGuid(), request.Title, false);
    return Results.Created($"/api/v1/todos/{todo.Id}", todo);
});

todos.MapDelete("/{id:guid}", (Guid id) =>
{
    return Results.NoContent();
});

app.Run();

// Types must come AFTER the top-level statements in a Program.cs file.
public sealed record Todo(Guid Id, string Title, bool IsDone);
public sealed record CreateTodoRequest(string Title);
```

## Line-by-line walkthrough

`MapGroup("/api/v1/todos")` creates a group with a shared prefix and version. Every route in the group starts with it. `MapGet("/")` lists todos. `MapGet("/{id:guid}")` reads one todo, and `:guid` makes the route match only valid GUIDs. `MapPost("/")` creates a todo and returns 201 with the new resource. `MapDelete` returns 204 No Content, which means "done, nothing to send back." The error shape is always `{ Error: "..." }`.

## What can go wrong in production

First, you change a field name and a mobile app breaks. Second, you return 200 for a create, so clients cannot tell a create from a read. Third, you nest resources too deep: `/users/{id}/orders/{id}/items/{id}` is hard to read and hard to cache. Fourth, you forget pagination, and `GET /todos` returns 100,000 rows. Fifth, you expose internal IDs or database details in the response. Sixth, you accept a huge request body with no size limit, and one bad client slows the whole server. Seventh, you forget to document the API, so every new client developer has to read your code or ask you in chat.

## How to debug it

Read the API like a client. Call each endpoint with `curl`. Check the status code, not just the body. A 200 with an error inside is a design bug. Check the shape: does every endpoint return the same error object? If a client breaks after a change, compare the old and new response field by field. Add a contract test that checks the shape of each response.

## How a senior would review this in a PR

A senior reads the routes first. Are they nouns? Are verbs in the HTTP method? Are status codes right? Is there pagination on list endpoints? Is the version in the URL? Does the response hide internal details? If the PR adds `/getTodoById`, the senior asks for `GET /todos/{id}` instead.

## Common mistakes

- Verbs in URLs, like `/createTodo` or `/getTodos`.
- Returning 200 for errors.
- No pagination on list endpoints.
- Changing a response shape without versioning.
- Exposing database IDs or internal fields.
- Different error shapes per endpoint.
- Deep nesting of resources.

**Key takeaway:** An API is a contract. Use nouns, use the right status code, keep one error shape, paginate lists, and version before you break anything.

---

← Previous: [Validation and Error Handling](05-validation-error-handling.md) | [Next: SQL Basics for Backend →](../../03-EF-Core-Data/notes/01-sql-basics-for-backend.md) | [↑ Level contents](../README.md)
