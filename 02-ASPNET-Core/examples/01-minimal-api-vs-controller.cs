// Example 01: Minimal API vs Controller
// This is a SNIPPET, not a full app. It shows both styles side by side.
// Run it with: dotnet run (in a project created with "dotnet new web").
// Then call: curl http://localhost:5000/minimal/books
//         and: curl http://localhost:5000/api/books

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

// Controllers need these two lines. Minimal APIs do not.
builder.Services.AddControllers();

var app = builder.Build();

// --- Style A: Minimal API. Short, direct, no class. ---
var books = new List<Book>
{
    new(Guid.NewGuid(), "Clean Code", "Robert Martin"),
    new(Guid.NewGuid(), "The Pragmatic Programmer", "Andy Hunt"),
};

app.MapGet("/minimal/books", () => Results.Ok(books));

app.MapPost("/minimal/books", (BookInput input) =>
{
    if (string.IsNullOrWhiteSpace(input.Title))
    {
        return Results.BadRequest(new { Error = "Title is required." });
    }

    var book = new Book(Guid.NewGuid(), input.Title, input.Author);
    books.Add(book);
    return Results.Created($"/minimal/books/{book.Id}", book);
});

// --- Style B: Controller. Same endpoints, grouped in a class. ---
app.MapControllers();

app.Run();

// Types must come AFTER the top-level statements in a Program.cs file.
public record Book(Guid Id, string Title, string Author);
public record BookInput(string Title, string Author);

[ApiController]
[Route("api/books")]
public sealed class BooksController : ControllerBase
{
    private static readonly List<Book> Store = new()
    {
        new Book(Guid.NewGuid(), "Clean Code", "Robert Martin"),
        new Book(Guid.NewGuid(), "The Pragmatic Programmer", "Andy Hunt"),
    };

    [HttpGet]
    public IActionResult GetAll() => Ok(Store);

    [HttpPost]
    public IActionResult Create(BookInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Title))
        {
            return BadRequest(new { Error = "Title is required." });
        }

        var book = new Book(Guid.NewGuid(), input.Title, input.Author);
        Store.Add(book);
        return Created($"/api/books/{book.Id}", book);
    }
}
