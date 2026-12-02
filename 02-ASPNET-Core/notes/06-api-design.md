# 06 — API Design

## TL;DR

I design a REST API as a contract: nouns in the URL, verbs in the HTTP method, the right status code, one error shape, pagination on every list, and a version in the URL before I break anything.

## The problem I hit

My API worked, but nobody could use it without asking me questions. One endpoint was `/getTodos`. Another was `/todo/create`. A third returned 200 when a create failed. Clients guessed. Mobile developers wrote workarounds. A year later, I had to change a response shape, and three apps broke at once. The problem was not code. It was a contract.

> 💡 **Why this matters:** a client developer should be able to use my API from the route table alone, without asking me anything.

## How it works

```csharp
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// A group keeps the /api/v1/todos prefix in one place.
var todos = app.MapGroup("/api/v1/todos");

// In a real app this store is a service. Here it is one seeded todo,
// so the 404 paths below are real: an unknown id is not found.
var store = new Dictionary<Guid, Todo>
{
    [Guid.Parse("11111111-1111-1111-1111-111111111111")] = new(
        Guid.Parse("11111111-1111-1111-1111-111111111111"), "Learn Minimal APIs", false)
};

todos.MapGet("/", (int? page, int? pageSize) =>
{
    int p = Math.Max(page ?? 1, 1);
    int size = Math.Clamp(pageSize ?? 10, 1, 50);
    var items = store.Values
        .OrderBy(t => t.Id)
        .Skip((p - 1) * size)
        .Take(size)
        .ToList();
    return Results.Ok(items);
});

todos.MapGet("/{id:guid}", (Guid id) =>
{
    return store.TryGetValue(id, out var todo)
        ? Results.Ok(todo)
        : Results.NotFound(new { Error = $"Todo {id} was not found." });
});

todos.MapPost("/", (CreateTodoRequest request) =>
{
    if (string.IsNullOrWhiteSpace(request.Title))
    {
        return Results.BadRequest(new { Error = "Title is required." });
    }

    var todo = new Todo(Guid.NewGuid(), request.Title, false);
    store[todo.Id] = todo;
    return Results.Created($"/api/v1/todos/{todo.Id}", todo);
});

todos.MapPut("/{id:guid}", (Guid id, UpdateTodoRequest request) =>
{
    if (!store.ContainsKey(id))
    {
        return Results.NotFound(new { Error = $"Todo {id} was not found." });
    }
    if (string.IsNullOrWhiteSpace(request.Title))
    {
        return Results.BadRequest(new { Error = "Title is required." });
    }

    var updated = new Todo(id, request.Title, request.IsDone);
    store[id] = updated;
    return Results.Ok(updated);
});

todos.MapDelete("/{id:guid}", (Guid id) =>
{
    return store.Remove(id)
        ? Results.NoContent()
        : Results.NotFound(new { Error = $"Todo {id} was not found." });
});

app.Run();

// Types must come AFTER the top-level statements in a Program.cs file.
public sealed record Todo(Guid Id, string Title, bool IsDone);
public sealed record CreateTodoRequest(string Title);
public sealed record UpdateTodoRequest(string Title, bool IsDone);
```

`Skip(n)` skips the first n rows and `Take(n)` returns the next n — together they turn `page` and `pageSize` into one slice of the list. `MapGroup("/api/v1/todos")` creates a group with a shared prefix and version. `:guid` makes the route match only valid GUIDs. A create returns 201 with the new resource. A delete returns 204 No Content, which means "done, nothing to send back". An update or delete of a missing id returns 404 — a 200 for a todo that does not exist would lie to the client.

> ⚠️ **Watch out:** a list endpoint without pagination returns 100,000 rows one day. I paginate every list from the start: `?page=1&pageSize=10`, with the page size clamped to 50.

## What can go wrong

I change a field name and a mobile app breaks. I nest resources too deep: `/users/{id}/orders/{id}/items/{id}` is hard to read and hard to cache. I expose internal IDs or database details in the response. I accept a huge request body with no size limit, and one bad client slows the whole server.

> 📌 **Remember:** I version before I break anything. `/api/v1/todos` stays working when I ship v2. I never rename or remove a field in v1.

## When to use it

| Case | What I use |
| --- | --- |
| A resource (todos, books, orders) | A noun in the URL: `GET /todos` |
| An action (create, update, delete) | The HTTP method, never a verb in the URL |
| A create / a read / an update / a delete | 201 / 200 / 200 / 204 |
| Bad input / a missing resource / a crash | 400 / 404 / 500, all with `{ Error, Errors? }` |
| A list of any size | Pagination, page size clamped to 50 |
| A breaking change | A new version: `/api/v2/...`, v1 untouched |

## Try it

1. Replace the contents of the template's `Program.cs` in a project from `dotnet new web` with the code above and run it.
2. Call `PUT /api/v1/todos/11111111-1111-1111-1111-111111111111` with body `{"title": "Learn Minimal APIs", "isDone": true}`, then the same PUT with a random id and the same body — read the two status codes.
3. Call `DELETE` on the seeded id twice and read the second response.

## Exit checklist

- [ ] Every route is a noun. No URL has `get`, `create`, or `delete` in it.
- [ ] Status codes are right: 201 for create, 204 for delete, 404 for a missing id.
- [ ] Every list endpoint paginates.
- [ ] Every error uses `{ Error, Errors? }`, and the version is in the URL.

---

← Previous: [Validation and Error Handling](05-validation-error-handling.md) | [Next: SQL Basics for Backend →](../../03-EF-Core-Data/notes/01-sql-basics-for-backend.md) | [↑ Level contents](../README.md)

Task: [task6.md](../tasks/task6.md) | Example: [06-api-design.cs](../examples/06-api-design.cs)
