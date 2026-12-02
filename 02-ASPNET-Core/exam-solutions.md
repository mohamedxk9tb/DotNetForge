# Level 2 Exam — Solutions

## Part A — Multiple Choice

### Q1 — B

Minimal APIs are short and direct. For a small service with 5 endpoints, they are easy to read and easy to change. Controllers also work, but they add structure a small service does not need. GraphQL is too much for this size.

### Q2 — B

If middleware never calls `await next(context)`, the pipeline stops there. The request never reaches the endpoint. A missing `next` call is the most common middleware bug.

### Q3 — C

Scoped gives one instance per request, and the correlation ID and start time belong to this request only. A singleton would share one request's data with every later request. Note what scoped does not do: it is per request, not per user — a cart that must survive across requests needs a singleton store keyed by user id, with a thread-safe value, not a scoped service.

### Q4 — B

`ValidateDataAnnotations()` checks the `[Range(1, 100)]` rule, and `ValidateOnStart()` runs that check at startup, so a `MaxItemsPerOrder` of `0` stops the app before it serves any request. Without `ValidateOnStart`, the bad value would only fail when the endpoint first runs. (Validation of a client request is still covered in Q6: an empty title returns 400 and no todo is created.)

## Part B — Code Reading

### Q5 — B

The container is told that `IGreeter` maps to `Greeter`. When the endpoint runs, the framework injects a `Greeter` instance. The route parameter `{name}` binds to `name`, so the response is 200 with `Hello, Ali!`.

### Q6 — B

The empty title fails the `[Required]` and `[StringLength]` rules. `TryValidateObject` returns false, so the endpoint returns 400 with the one error shape — `{ "Error": "Validation failed.", "Errors": [{ "Field": "Title", "Message": "The Title field is required." }] }` — and never creates the todo. Validation runs before any data is saved.

### Q7 — C

`CartService` is registered as a singleton, so one instance serves every request from every user. Its `List<string>` is shared. User A adds an item, user B sees it. Scoped would stop the leak inside one request, but it would not keep a cart across requests — a real per-user cart needs a singleton store keyed by user id, with a thread-safe value, for example a `ConcurrentDictionary<string, ConcurrentBag<string>>`.

## Part C — Design and Trade-offs

### Q8 — Example answer

1. I move endpoints out of `Program.cs` into small endpoint files or route groups, one group per resource.
2. I move validation into one place: data annotations or a shared validator, so the same rule is not copied 25 times.
3. I pick one error shape and use it in every endpoint, for example `{ Error, Errors }` with the right status code.
4. (Bonus) I move business logic into services so endpoints stay short and testable.

### Q9 — Example answer

Connection strings are secrets. Committing them to Git exposes them to everyone with access to the repo, including anyone who gets a copy later. Instead, I keep safe defaults in `appsettings.json`, I put real secrets in environment variables (or a secret store), and I use `appsettings.{Environment}.json` for per-environment settings that are not secret. I read them with the options pattern, in typed form.

### Q10 — Example answer

I do not change v1. I ship the new shape as v2: `GET /api/v2/todos`. I keep v1 working for the mobile app. I tell clients about v2 and give them time to move. I only remove v1 after no client uses it anymore. If I must add a field to v1, I only add fields — never rename or remove one — because adding a field rarely breaks a client that ignores unknown fields.

### Q11 — Example answer

The error handler runs first and the endpoint runs last: error handler, HTTPS and static files, routing, authentication, authorization, then the endpoint. After the endpoint runs, the response travels back up the same steps. Registering `UseAuthorization` before `UseAuthentication` is wrong because authorization needs to know who the caller is first — authentication answers "who is calling?" and authorization answers "may this caller do this?", so the identity step must come before the permission step.
