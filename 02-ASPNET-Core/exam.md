# Level 2 Exam — ASP.NET Core

Answer all 11 questions. No notes, no search. Then check `exam-solutions.md`.

---

## Part A — Multiple Choice (4 questions)

### Q1

I build a small internal service with 5 endpoints, on my own. Which style fits best, and why?

A. Controllers, because Minimal APIs cannot handle 5 endpoints.
B. Minimal APIs, because they are short, direct, and easy to read for a small service.
C. RPC style with verbs in the URL, because it is the fastest to write.
D. GraphQL, because every API should use GraphQL.

### Q2

My middleware logs the request, but the endpoint never runs. What is the most likely cause?

A. The middleware is registered after the `Map` calls.
B. The middleware forgot to call `await next(context)`.
C. The route has a typo in the URL.
D. The log level is set to `Warning`.

### Q3

A service holds the current request's correlation ID and the time the request started. Which lifetime is correct?

A. Singleton, because it is fastest.
B. Transient, because a new instance every time is safest.
C. Scoped, because one instance per request holds exactly this request's data.
D. Singleton, because the data never changes.

### Q4

Read this code. `appsettings.json` sets `Shop.MaxItemsPerOrder` to `0`. What happens at startup?

```csharp
builder.Services.AddOptions<ShopOptions>()
    .Bind(builder.Configuration.GetSection("Shop"))
    .ValidateDataAnnotations()
    .ValidateOnStart();

public sealed class ShopOptions
{
    [Required]
    public required string Name { get; set; }

    [Range(1, 100)]
    public int MaxItemsPerOrder { get; set; } = 10;
}
```

A. The app starts on the default value `10`, because validation only warns.
B. The app fails fast at startup, because `0` breaks the `[Range(1, 100)]` rule.
C. The endpoint returns 400 the first time a client calls `/shop`.
D. Nothing happens: `ValidateOnStart` only checks the section name, not the values.

---

## Part B — Code Reading (3 questions)

### Q5

Read this code. What happens when a client calls `GET /greet/Ali`?

```csharp
builder.Services.AddScoped<IGreeter, Greeter>();
app.MapGet("/greet/{name}", (string name, IGreeter greeter) =>
{
    return Results.Ok(new { Message = greeter.Greet(name) });
});
```

A. The app crashes, because `IGreeter` is an interface and cannot be created.
B. The framework injects a `Greeter` and returns 200 with `{"Message": "Hello, Ali!"}`.
C. The endpoint returns 404, because the route has a parameter.
D. The endpoint returns 400, because `name` is not in the body.

### Q6

Read this code. What happens when a client calls `POST /todos` with `{ "title": "" }`?

```csharp
app.MapPost("/todos", (CreateTodoRequest request) =>
{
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
```

Assume `CreateTodoRequest.Title` has `[Required]` and `[StringLength(100, MinimumLength = 1)]`.

A. The todo is created with an empty title and the API returns 201.
B. The API returns 400 with a validation error, and no todo is created.
C. The API returns 500, because validation throws.
D. The API returns 404, because the title is empty.

### Q7

Read this code. What is wrong with it?

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<ICartService, CartService>();
var app = builder.Build();

app.MapPost("/cart", (ICartService cart, string item) =>
{
    cart.Add(item);
    return Results.Ok();
});
```

Assume `CartService` holds a `List<string>` of items for the current user.

A. Nothing is wrong. This is the correct way to use a singleton.
B. The route is wrong. It should be `/api/v1/cart`.
C. The cart is shared across all users and all requests, so one user sees another user's items.
D. The endpoint should return 201 instead of 200.

---

## Part C — Design and Trade-offs (4 questions)

### Q8

My `Program.cs` has grown to 900 lines with 25 endpoints, validation copied in each one, and three different error shapes. I need to fix it. What do I change, and in what order? Name at least three concrete steps.

### Q9

My API runs in development, staging, and production. Each environment needs a different database connection string and a different log level. A tutorial suggests putting all three connection strings in `appsettings.json` and committing the file. What is wrong with that plan, and what do I do instead?

### Q10

I must change the response of `GET /api/v1/todos`: the field `title` becomes `name`, and a new field `dueDate` is added. A mobile app in production uses the old shape. How do I ship this change without breaking the mobile app? Explain the steps.

### Q11

Look at the middleware pipeline diagram in note 02. A request comes in. Which step runs first, which step runs last, and where does the response travel after the endpoint runs? I register `UseAuthorization` before `UseAuthentication` — what does the diagram order say is wrong with that?
