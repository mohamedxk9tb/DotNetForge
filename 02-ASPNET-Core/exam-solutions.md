# Level 2 Exam — Solutions

## Part A — Multiple Choice

### Q1 — B

Minimal APIs are short and direct. For a small service with 5 endpoints, they are easy to read and easy to change. Controllers also work, but they add structure a small service does not need. GraphQL is too much for this size.

### Q2 — B

If middleware never calls `await next(context)`, the pipeline stops there. The request never reaches the endpoint. A missing `next` call is the most common middleware bug.

### Q3 — C

Scoped gives one instance per request. Each user's request gets its own cart. A singleton would share one cart across all users, which leaks data between them.

### Q4 — C

Bad input from the client is a 400. The error shape should say what is wrong so the client can fix the request. A 200 would lie about success, and a 500 would blame the server for a client mistake.

## Part B — Code Reading

### Q5 — B

The container is told that `IGreeter` maps to `Greeter`. When the endpoint runs, the framework injects a `Greeter` instance. The route parameter `{name}` binds to `name`, so the response is 200 with `Hello, Ali!`.

### Q6 — B

The empty title fails the `[Required]` and `[StringLength]` rules. `TryValidateObject` returns false, so the endpoint returns 400 and never creates the todo. Validation runs before any data is saved.

### Q7 — C

`CartService` is registered as a singleton, so one instance serves every request from every user. Its `List<string>` is shared. User A adds an item, user B sees it. A per-user cart must be scoped, not singleton.

## Part C — Design and Trade-offs

### Q8 — Example answer

1. Move endpoints out of `Program.cs` into small endpoint files or route groups, one group per resource.
2. Move validation into one place: data annotations or a shared validator, so the same rule is not copied 25 times.
3. Pick one error shape and use it in every endpoint, for example `{ Error, Errors }` with the right status code.
4. (Bonus) Move business logic into services so endpoints stay short and testable.

### Q9 — Example answer

Connection strings are secrets. Committing them to Git exposes them to everyone with access to the repo, including future teammates and anyone who gets a copy. Instead: keep safe defaults in `appsettings.json`, put real secrets in environment variables (or a secret store), and use `appsettings.{Environment}.json` for per-environment settings that are not secret. Use the options pattern to read them in typed form.

### Q10 — Example answer

Do not change v1. Ship the new shape as v2: `GET /api/v2/todos`. Keep v1 working for the mobile app. Tell clients about v2 and give them time to move. Only remove v1 after no client uses it anymore. If you must add a field to v1, only add fields — never rename or remove one — because adding a field rarely breaks a client that ignores unknown fields.
