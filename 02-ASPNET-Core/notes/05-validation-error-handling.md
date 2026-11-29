# Validation and Error Handling

## The real problem

A client sends a bad request: an empty title, a negative price, a missing email. Your endpoint saves it to the database. Later, another part of the app crashes because it expected a real email. Or the endpoint throws, and the client gets a raw 500 page with a stack trace. The client cannot tell what went wrong. The support team cannot tell either.

The real problem is trust. Never trust input from outside. Check it at the door. When something fails, answer in a shape the client can read, every time.

## Options

**Option A: Check by hand in each endpoint.** Write `if` checks for every field. Simple. Easy to forget one field. Easy to copy wrong.

**Option B: Use data annotations.** Add attributes like `[Required]` and `[StringLength]` to the model. The framework validates before your code runs. Less code, but the rules live on the model.

**Option C: Use FluentValidation.** Write a validator class with readable rules. More code, but the rules are testable and easy to read. Good for complex rules, like "start date must be before end date."

## Trade-offs

Hand checks are clear for one or two fields, but they spread across endpoints and drift apart. Data annotations are quick and built in, but complex rules get awkward. FluentValidation is clean for complex rules, but it adds a library and a new class per model. All three beat no validation at all.

## The senior decision and why

Validate at the edge, in the endpoint, before any business logic runs. Use data annotations for simple rules and FluentValidation when rules get complex. Return one error shape for all endpoints: a status code, a short message, and a list of field errors. Never leak a stack trace or an internal message to the client. Log the full error on the server.

## Code

```csharp
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapPost("/todos", (CreateTodoRequest request) =>
{
    // Minimal APIs do not validate annotations automatically,
    // so we validate by hand here with Validator.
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
public sealed record CreateTodoRequest(
    [Required(ErrorMessage = "Title is required.")]
    [StringLength(100, MinimumLength = 1)]
    string Title,

    [Range(1, 5, ErrorMessage = "Priority must be between 1 and 5.")]
    int Priority);

public sealed record Todo(Guid Id, string Title, int Priority);
```

## Line-by-line walkthrough

`CreateTodoRequest` is a record with attributes. `[Required]` means the title must exist. `[StringLength]` limits it to 100 characters. `[Range]` keeps priority between 1 and 5. In the endpoint, `Validator.TryValidateObject` runs those rules. If validation fails, we build a list of field errors and return 400 with one error shape: a message plus the list. If it passes, we create the todo and return 201. The endpoint never touches the database with bad data.

## What can go wrong in production

First, you validate in the endpoint but not in the service, so another caller skips validation and saves bad data. Second, error shapes differ across endpoints, so clients write special code for each one. Third, a 500 leaks a stack trace with file paths and library versions. Fourth, validation messages are in the wrong language or leak internal field names. Fifth, you return 200 with an error body instead of a real error status, so clients think the request worked.

## How to debug it

Send a bad request with `curl` and read the response. If you get 400, read the error list: it names the field and the rule. If you get 500, read the server log, not the client response. The log has the exception and the stack trace. If validation passes but should not, check that `validateAllProperties` is true and that the attribute is on the right property. Add a log line with the received values before validation runs.

## How a senior would review this in a PR

A senior sends bad input to every endpoint in the PR. Empty strings, huge numbers, missing fields. They check that every failure returns 400 with the same error shape. They check that no stack trace reaches the client. They check that validation happens before any database call. They ask: is there a test for each rule?

## Common mistakes

- Trusting client input without validation.
- Returning 200 with an error message inside.
- Leaking stack traces to clients.
- Different error shapes in different endpoints.
- Validating only in the UI, not in the API.
- Forgetting to validate in the service layer when the API is not the only caller.

**Key takeaway:** Validate at the edge. Fail fast with 400. Answer every error in the same shape. Log the full error on the server and send the client only what it needs to fix the request.

---

← Previous: [Configuration and Logging](04-configuration-logging.md) | [Next: API Design →](06-api-design.md) | [↑ Level contents](../README.md)
