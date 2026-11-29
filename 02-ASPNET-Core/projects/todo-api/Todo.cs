// Todo.cs — the data shapes for the Todo API.
// A Todo is a record: small, immutable, and easy to send as JSON.
using System.ComponentModel.DataAnnotations;

namespace TodoApi;

/// <summary>A single todo item.</summary>
public sealed record Todo(
    Guid Id,
    string Title,
    bool IsDone,
    DateTime CreatedAt);

/// <summary>Body of POST /todos. The title is required.</summary>
public sealed record CreateTodoRequest(
    [Required(ErrorMessage = "Title is required.")]
    [StringLength(200, MinimumLength = 1, ErrorMessage = "Title must be 1 to 200 characters.")]
    string Title);

/// <summary>Body of PUT /todos/{id}. Full update: title and done flag.</summary>
public sealed record UpdateTodoRequest(
    [Required(ErrorMessage = "Title is required.")]
    [StringLength(200, MinimumLength = 1, ErrorMessage = "Title must be 1 to 200 characters.")]
    string Title,
    bool IsDone);
