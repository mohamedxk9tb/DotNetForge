// Example 01: Minimal API vs Controller
// This is a SNIPPET, not a full app. It shows both styles side by side.
// Run it with: dotnet run (in a project created with "dotnet new web").
// Then call: curl http://localhost:5000/minimal/books
//         and: curl http://localhost:5000/api/books

using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

// Controllers need these two lines. Minimal APIs do not.
builder.Services.AddControllers();

// ONE shared store for both styles, thread-safe. The old version had two
// separate List<Book> stores: a book added through the Minimal API never
// showed up in the controller, and a plain List is not thread-safe when
// two requests write at the same time.
builder.Services.AddSingleton<BookStore>();

var app = builder.Build();

// --- Style A: Minimal API. Short, direct, no class. ---
app.MapGet("/minimal/books", (BookStore store) => Results.Ok(store.GetAll()));

app.MapPost("/minimal/books", (BookInput input, BookStore store) =>
{
    if (string.IsNullOrWhiteSpace(input.Title))
    {
        return Results.BadRequest(new { Error = "Title is required." });
    }

    var book = store.Add(input.Title, input.Author);
    return Results.Created($"/minimal/books/{book.Id}", book);
});

// --- Style B: Controller. Same endpoints, grouped in a class. ---
app.MapControllers();

app.Run();

// Types must come AFTER the top-level statements in a Program.cs file.
public record Book(Guid Id, string Title, string Author);
public record BookInput(string Title, string Author);

// The shared store. Both styles read and write the same books.
public sealed class BookStore
{
    private readonly ConcurrentDictionary<Guid, Book> _books = new();

    public BookStore()
    {
        Add("Clean Code", "Robert Martin");
        Add("The Pragmatic Programmer", "Andy Hunt");
    }

    public IEnumerable<Book> GetAll() => _books.Values.OrderBy(b => b.Title).ToList();

    public Book Add(string title, string author)
    {
        var book = new Book(Guid.NewGuid(), title, author);
        _books[book.Id] = book;
        return book;
    }
}

[ApiController]
[Route("api/books")]
public sealed class BooksController : ControllerBase
{
    private readonly BookStore _store;

    public BooksController(BookStore store)
    {
        _store = store;
    }

    [HttpGet]
    public IActionResult GetAll() => Ok(_store.GetAll());

    [HttpPost]
    public IActionResult Create(BookInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Title))
        {
            return BadRequest(new { Error = "Title is required." });
        }

        var book = _store.Add(input.Title, input.Author);
        return Created($"/api/books/{book.Id}", book);
    }
}
