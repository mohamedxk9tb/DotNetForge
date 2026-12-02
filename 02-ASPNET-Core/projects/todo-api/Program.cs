// Program.cs — a complete Minimal API Todo app.
// In-memory store, validation, proper status codes, one error shape, logging.
// Run it with: dotnet run
// Then try the curl examples in README.md.

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using TodoApi;

var builder = WebApplication.CreateBuilder(args);

// The store is a singleton: one shared in-memory list for the whole app.
builder.Services.AddSingleton<TodoStore>();

var app = builder.Build();

// Error-handling middleware, registered FIRST so it catches everything below.
// It turns any unhandled exception into a 500 with one error shape.
app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    catch (Exception ex)
    {
        // Full error goes to the log. The client gets only a short message.
        app.Logger.LogError(ex, "Unhandled error on {Method} {Path}",
            context.Request.Method, context.Request.Path);

        // If the endpoint already started the response, I cannot change
        // its status or body anymore. I log and let the started response
        // finish instead of throwing a second exception.
        if (!context.Response.HasStarted)
        {
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(new { Error = "Something went wrong." });
        }
    }
});

// Simple request log: one line per request, with method, path, and status.
// try/finally, so a request that fails is still logged.
app.Use(async (context, next) =>
{
    try
    {
        await next(context);
    }
    finally
    {
        app.Logger.LogInformation("{Method} {Path} -> {StatusCode}",
            context.Request.Method, context.Request.Path, context.Response.StatusCode);
    }
});

var todos = app.MapGroup("/api/v1/todos");

// GET /api/v1/todos — one page of todos, plus the total count.
// pageSize is clamped to 1..50: a negative pageSize used to reach
// Take(-1) and return a 500. Now it is clamped, never rejected silently.
todos.MapGet("/", (TodoStore store, int page = 1, int pageSize = 10) =>
{
    page = Math.Max(page, 1);
    pageSize = Math.Clamp(pageSize, 1, 50);
    var all = store.GetAll();
    var items = all.Skip((page - 1) * pageSize).Take(pageSize).ToList();
    return Results.Ok(new { Items = items, Total = all.Count, Page = page, PageSize = pageSize });
});

// GET /api/v1/todos/{id} — one todo, or 404 with the standard error shape.
todos.MapGet("/{id:guid}", (Guid id, TodoStore store) =>
{
    var todo = store.GetById(id);
    return todo is null
        ? Results.NotFound(new { Error = $"Todo {id} was not found." })
        : Results.Ok(todo);
});

// POST /api/v1/todos — create. Bad input returns 400, success returns 201.
todos.MapPost("/", (CreateTodoRequest request, TodoStore store) =>
{
    var errors = Validate(request);
    if (errors is not null)
    {
        return Results.BadRequest(new { Error = "Validation failed.", Errors = errors });
    }

    var todo = store.Add(request.Title);
    app.Logger.LogInformation("Created todo {TodoId}", todo.Id);
    return Results.Created($"/api/v1/todos/{todo.Id}", todo);
});

// PUT /api/v1/todos/{id} — full update. Missing todo returns 404.
todos.MapPut("/{id:guid}", (Guid id, UpdateTodoRequest request, TodoStore store) =>
{
    var errors = Validate(request);
    if (errors is not null)
    {
        return Results.BadRequest(new { Error = "Validation failed.", Errors = errors });
    }

    var updated = store.Update(id, request.Title, request.IsDone);
    return updated is null
        ? Results.NotFound(new { Error = $"Todo {id} was not found." })
        : Results.Ok(updated);
});

// DELETE /api/v1/todos/{id} — delete. Missing todo returns 404, success returns 204.
todos.MapDelete("/{id:guid}", (Guid id, TodoStore store) =>
{
    var deleted = store.Delete(id);
    if (!deleted)
    {
        return Results.NotFound(new { Error = $"Todo {id} was not found." });
    }

    app.Logger.LogInformation("Deleted todo {TodoId}", id);
    return Results.NoContent();
});

app.Run();

// Local helper: runs the data annotations on a request object.
// Returns null when the request is valid, or a list of field errors.
static List<object>? Validate(object request)
{
    var results = new List<ValidationResult>();
    var context = new ValidationContext(request);
    if (Validator.TryValidateObject(request, context, results, validateAllProperties: true))
    {
        return null;
    }

    return results
        .Select(r => (object)new
        {
            Field = r.MemberNames.FirstOrDefault() ?? "",
            Message = r.ErrorMessage ?? "Invalid value.",
        })
        .ToList();
}
