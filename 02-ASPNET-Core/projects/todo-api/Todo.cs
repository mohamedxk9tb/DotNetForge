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

/// <summary>Body of POST /api/v1/todos. The title is required.</summary>
// [property: ...] matters: on a record, an attribute on a positional
// parameter lands on the constructor parameter, not the property —
// and Validator only reads the property. Without [property:],
// TryValidateObject sees no rules and every bad title passes.
public sealed record CreateTodoRequest(
    [property: Required(ErrorMessage = "Title is required.")]
    [property: StringLength(200, MinimumLength = 1, ErrorMessage = "Title must be 1 to 200 characters.")]
    [property: RegularExpression(@".*\S.*", ErrorMessage = "Title cannot be only spaces.")]
    string Title);

/// <summary>Body of PUT /api/v1/todos/{id}. Full update: title and done flag.</summary>
public sealed record UpdateTodoRequest(
    [property: Required(ErrorMessage = "Title is required.")]
    [property: StringLength(200, MinimumLength = 1, ErrorMessage = "Title must be 1 to 200 characters.")]
    [property: RegularExpression(@".*\S.*", ErrorMessage = "Title cannot be only spaces.")]
    string Title,
    bool IsDone);
