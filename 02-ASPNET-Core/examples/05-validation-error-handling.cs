// Example 05: Validation and Error Handling
// This is a SNIPPET, not a full app. It shows one error shape for all failures.
// Run it with: dotnet run (in a project created with "dotnet new web").
// Then call: curl -X POST http://localhost:5000/todos -H "Content-Type: application/json" -d '{"title":"","priority":9}'
// Try an empty title, a priority of 9, and a valid body.

using System.ComponentModel.DataAnnotations;
using FluentValidation;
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

// FluentValidation (a separate package: dotnet add package FluentValidation).
// Same endpoint shape as above, but the rules live in a validator class.
app.MapPost("/todos/fluent", async (CreateTodoRequest request) =>
{
    var validator = new CreateTodoValidator();
    var result = await validator.ValidateAsync(request);
    if (!result.IsValid)
    {
        var errors = result.Errors
            .Select(e => new
            {
                Field = e.PropertyName,
                Message = e.ErrorMessage,
            })
            .ToList();

        return Results.BadRequest(new { Error = "Validation failed.", Errors = errors });
    }

    var todo = new Todo(Guid.NewGuid(), request.Title, request.Priority);
    return Results.Created($"/todos/{todo.Id}", todo);
});

app.Run();

// Types must come AFTER the top-level statements in a Program.cs file.
// Data annotations describe the rules on the model itself.
// [property: ...] matters: on a record, an attribute on a positional
// parameter lands on the constructor parameter, not the property —
// and Validator only reads the property. Without [property:],
// TryValidateObject sees no rules and every bad title passes.
public sealed record CreateTodoRequest(
    [property: Required(ErrorMessage = "Title is required.")]
    [property: StringLength(100, MinimumLength = 1)]
    [property: RegularExpression(@".*\S.*", ErrorMessage = "Title cannot be only spaces.")]
    string Title,

    [property: Range(1, 5, ErrorMessage = "Priority must be between 1 and 5.")]
    int Priority);

public sealed record Todo(Guid Id, string Title, int Priority);

// Complex rules live in a validator class, not in annotations.
public sealed class CreateTodoValidator : AbstractValidator<CreateTodoRequest>
{
    public CreateTodoValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Priority).InclusiveBetween(1, 5);
    }
}
