// Example 06: API Design
// This is a SNIPPET, not a full app. It shows clean REST design:
// nouns in URLs, version in the path, right status codes, one error shape.
// Run it with: dotnet run (in a project created with "dotnet new web").
// Then call: curl http://localhost:5000/api/v1/todos

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

// A group keeps the /api/v1/todos prefix (and version) in one place.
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
    // ":guid" makes the route match only valid GUIDs.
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

// Delete returns 204 No Content for a todo that exists, and 404 when the
// id is unknown. A 204 for a missing todo would lie to the client.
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
