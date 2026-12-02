# 05 — Validation and Error Handling

## TL;DR

I validate at the edge, in the endpoint, before any business logic runs. Data annotations cover simple rules. For complex rules I use FluentValidation. Every failure returns one error shape: `{ Error, Errors? }`.

## The problem I hit

A client sent a bad request: an empty title, a negative price, a missing email. My endpoint saved it to the database. Later, another part of the app crashed because it expected a real email. Or the endpoint threw, and the client got a raw 500 page with a stack trace. The client could not tell what went wrong. The problem was trust. I never trust input from outside. I check it at the door.

> 💡 **Why this matters:** a client that can read the error can fix the request without asking me. A client that gets a stack trace files a support ticket.

## How it works

```csharp
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapPost("/todos", (CreateTodoRequest request) =>
{
    // Minimal APIs do not validate annotations automatically,
    // so I validate by hand here with Validator.
    var results = new List<ValidationResult>();
    var context = new ValidationContext(request);
    if (!Validator.TryValidateObject(request, context, results, validateAllProperties: true))
    {
        var errors = results
            .Select(r => new { Field = r.MemberNames.FirstOrDefault() ?? "", Message = r.ErrorMessage })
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
// A title of only spaces is rejected: `[Required]` treats
// whitespace-only as missing, and the RegularExpression rule is the
// backstop that names the problem.
public sealed record CreateTodoRequest(
    [property: Required(ErrorMessage = "Title is required.")]
    [property: StringLength(100, MinimumLength = 1)]
    [property: RegularExpression(@".*\S.*", ErrorMessage = "Title cannot be only spaces.")]
    string Title,

    [property: Range(1, 5, ErrorMessage = "Priority must be between 1 and 5.")]
    int Priority);

public sealed record Todo(Guid Id, string Title, int Priority);
```

`Validator.TryValidateObject` runs the rules. If validation fails, I build a list of field errors and return 400 with one error shape: a message plus the list. If it passes, I create the todo and return 201. The endpoint never touches the database with bad data.

For a complex rule — "start date must be before end date" — annotations get awkward, so I use FluentValidation (a separate package: `dotnet add package FluentValidation`). NuGet is the shared library of .NET packages: that command downloads the package from NuGet and records it in the project file.

```csharp
public sealed class CreateTodoValidator : AbstractValidator<CreateTodoRequest>
{
    public CreateTodoValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Priority).InclusiveBetween(1, 5);
    }
}
```

```csharp
// I call the validator in the endpoint and build the same error shape:
app.MapPost("/todos/fluent", async (CreateTodoRequest request) =>
{
    var validator = new CreateTodoValidator();
    var result = await validator.ValidateAsync(request);
    if (!result.IsValid)
    {
        var errors = result.Errors
            .Select(e => new { Field = e.PropertyName, Message = e.ErrorMessage })
            .ToList();
        return Results.BadRequest(new { Error = "Validation failed.", Errors = errors });
    }

    var todo = new Todo(Guid.NewGuid(), request.Title, request.Priority);
    return Results.Created($"/todos/{todo.Id}", todo);
});
```

In a real app I register validators once with `AddValidatorsFromAssembly` (from the FluentValidation package) and inject the validator instead of creating it with `new`.

> ⚠️ **Watch out:** a title of only spaces passes `[Required]` and `[StringLength(100, MinimumLength = 1)]`. I add the `RegularExpression(@".*\S.*")` rule, or I check `string.IsNullOrWhiteSpace`, in the note, the example, and the todo-api project — the same rule in all three places. That pattern only says the title must hold one character that is not a space: `.*` means any characters, and `\S` means one non-space character. I read a regex in plain words like that before I copy one.

## What can go wrong

I validate in the endpoint but not in the service, so another caller skips validation and saves bad data. Error shapes differ across endpoints, so clients write special code for each one. A 500 leaks a stack trace with file paths and library versions. I return 200 with an error body instead of a real error status, so clients think the request worked.

> 📌 **Remember:** my one error shape is `{ Error, Errors? }`. A simple failure has only `Error`. A validation failure adds `Errors`, a list of `{ Field, Message }`.

## When to use it

| Case | What I use |
| --- | --- |
| A simple rule (required, length, range) | Data annotations on the model |
| A complex rule (dates, cross-field rules) | FluentValidation, same error shape |
| Bad input from a client | 400 with `{ Error, Errors }` |
| A missing resource | 404 with `{ Error }` |
| An unhandled crash | 500 with `{ Error = "Something went wrong." }`, full detail only in the server log |

## Try it

1. Replace the contents of the template's `Program.cs` in a project from `dotnet new web` with the code above and run it.
2. Send `{"title": " ", "priority": 1}` and prove it returns 400, not 201.
3. Send `{"title": "Buy milk", "priority": 9}` and read the field error for `Priority`.

## Exit checklist

- [ ] Validation runs before any database or storage call.
- [ ] Every failure returns `{ Error, Errors? }` with the right status code.
- [ ] No stack trace ever reaches a client.
- [ ] A whitespace-only title is rejected in the note, the example, and the project.

---

← Previous: [Configuration and Logging](04-configuration-logging.md) | [Next: API Design →](06-api-design.md) | [↑ Level contents](../README.md)

Task: [task5.md](../tasks/task5.md) | Example: [05-validation-error-handling.cs](../examples/05-validation-error-handling.cs)
