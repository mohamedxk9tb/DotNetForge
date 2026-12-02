// Example 05: Validation and Error Handling
// This is a SNIPPET, not a full app. It shows one error shape for all failures.
// Run it with: dotnet run (in a project created with "dotnet new web").
// Then call: curl -X POST http://localhost:5000/todos -H "Content-Type: application/json" -d '{"title":"","priority":9}'
// Try an empty title, a priority of 9, and a valid body.

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapPost("/todos", (CreateTodoRequest request) =>
{
    // Minimal APIs do not validate annotations automatically,
    // so we validate by hand here.
    var results = new List<ValidationResult>();
    var context = new ValidationContext(request);
    if (!Validator.TryValidateObject(request, context, results, validateAllProperties: true))
    {
        var errors = results
            .Select(r => new
            {
                Field = r.MemberNames.FirstOrDefault() ?? "",
                Message = r.ErrorMessage,
            })
            .ToList();

        // One error shape, used by every endpoint in the app.
        return Results.BadRequest(new { Error = "Validation failed.", Errors = errors });
    }

    var todo = new Todo(Guid.NewGuid(), request.Title, request.Priority);
    return Results.Created($"/todos/{todo.Id}", todo);
});

app.MapGet("/todos/{id:guid}", (Guid id) =>
{
    // Same error shape for "not found".
    return Results.NotFound(new { Error = $"Todo {id} was not found." });
});

app.Run();

// Types must come AFTER the top-level statements in a Program.cs file.
// Data annotations describe the rules on the model itself.
public sealed record CreateTodoRequest(
    [Required(ErrorMessage = "Title is required.")]
    [StringLength(100, MinimumLength = 1)]
    [RegularExpression(@".*\S.*", ErrorMessage = "Title cannot be only spaces.")]
    string Title,

    [Range(1, 5, ErrorMessage = "Priority must be between 1 and 5.")]
    int Priority);

public sealed record Todo(Guid Id, string Title, int Priority);
