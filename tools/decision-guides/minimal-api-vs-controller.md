# Decision Guide: Minimal API vs Controller

Both build HTTP APIs in ASP.NET Core. The question is not "which is better". The question is "which fits this project".

## Quick Answer

| Situation | Use |
|---|---|
| Small API, few endpoints, learning project | Minimal API |
| Microservice with 5–15 endpoints | Minimal API |
| Big API, 30+ endpoints, many teams | Controller |
| You need versioning and complex model binding in many places | Controller |
| You are learning ASP.NET Core | Minimal API first, then learn controllers in Level 2 |

## Minimal API

```csharp
app.MapGet("/todos/{id}", async (int id, TodoDb db) =>
    await db.Todos.FindAsync(id) is { } todo ? Results.Ok(todo) : Results.NotFound());
```

**Good:**

- Less code. One file can hold a whole small API.
- Easy to read: the route and the logic are in the same place.
- Fast to start. Great for learning and for small services.

**Bad:**

- Big files get messy fast when endpoints grow.
- Shared logic (validation, auth checks) is harder to reuse.
- Shared logic is harder to isolate for testing: one file holds many endpoints, so testing one endpoint pulls in the shared setup.

## Controller

```csharp
[ApiController]
[Route("api/[controller]")]
public class TodosController : ControllerBase
{
    [HttpGet("{id}")]
    public async Task<ActionResult<Todo>> Get(int id) { ... }
}
```

**Good:**

- Clear structure: one class per resource, one method per action.
- Filters and attributes (`[Authorize]`, `[ProducesResponseType]`) apply cleanly.
- Easy to test: make the controller, call the method.
- Teams know where to look. Everyone has seen a controller before.

**Bad:**

- More files, more ceremony for a tiny API.
- Can hide logic behind attributes that new developers do not see.

## My Decision

1. **Start with Minimal APIs.** Learn the HTTP ideas first: routes, status codes, binding. That is Level 2.
2. **Move to controllers when the API grows.** When one file has 20 endpoints and you cannot find anything, it is time.
3. **You can mix them across route groups, not inside one.** One app can have Minimal APIs for one resource and controllers for another. The rule is one style per route group or resource, and by default one style per project. Mixing both for the same route or the same resource is not normal — it hides which style owns that route.
4. **The real rule:** the style matters less than the shape. Clear routes, right status codes, thin endpoints, logic in services. A messy controller is worse than a clean Minimal API.

## In This Track

- Level 2 teaches both, Minimal API first.
- Level 3 project (Store API) uses Minimal APIs.
- Level 4 project (Auth Store API) uses Minimal APIs with auth.
- Level 5 final project (ecommerce-api) uses Minimal APIs, with the logic in a service layer — controllers are not required for a production-shaped API.
