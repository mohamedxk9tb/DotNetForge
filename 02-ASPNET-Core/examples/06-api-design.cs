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

todos.MapGet("/", () =>
{
    // In a real app this list comes from a service or database.
    return Results.Ok(new List<Todo>());
});

todos.MapGet("/{id:guid}", (Guid id) =>
{
    // ":guid" makes the route match only valid GUIDs.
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

todos.MapPut("/{id:guid}", (Guid id, UpdateTodoRequest request) =>
{
    if (string.IsNullOrWhiteSpace(request.Title))
    {
        return Results.BadRequest(new { Error = "Title is required." });
    }

    var updated = new Todo(id, request.Title, request.IsDone);
    return Results.Ok(updated);
});

// Delete returns 204 No Content: done, nothing to send back.
todos.MapDelete("/{id:guid}", (Guid id) => Results.NoContent());

app.Run();

// Types must come AFTER the top-level statements in a Program.cs file.
public sealed record Todo(Guid Id, string Title, bool IsDone);
public sealed record CreateTodoRequest(string Title);
public sealed record UpdateTodoRequest(string Title, bool IsDone);
