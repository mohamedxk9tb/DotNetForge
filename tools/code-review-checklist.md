# Code Review Checklist

Use this before you open a pull request, and when you review someone else's code. I check all of these. Tick each box only when it is true.

## Correctness

- [ ] The code does what the task says. Nothing more, nothing less.
- [ ] Edge cases are handled: empty list, missing ID, zero, negative number.
- [ ] No code that "works on my machine" only — it runs from a fresh clone.
- [ ] No commented-out code, no `TODO` left behind, no debug prints.

## Naming and Readability

- [ ] Names say what the thing is: `GetActiveOrders()`, not `DoStuff()`.
- [ ] No magic numbers: `const int MaxPageSize = 100;`, not `Take(100)`.
- [ ] Methods are short. One method does one job.
- [ ] No copy-paste code: the same logic lives in one place.

## Errors and Validation

- [ ] Bad input returns 400 with a clear message, not 500.
- [ ] Missing things return 404, not an empty 200.
- [ ] Errors are logged with enough detail to find the bug later.
- [ ] The client never sees a stack trace or a database error message.
- [ ] `async` methods are awaited. No `.Result`, no `.Wait()`, no `async void`.

## Data

- [ ] No N+1 queries. Check with logging or a query counter.
- [ ] Queries take only the columns they need (`.Select()`), not whole rows.
- [ ] Paging has a max page size. No "return all 100,000 rows".
- [ ] Money moves and stock changes are inside one transaction.
- [ ] Migrations are included, and they run clean on an empty database.
- [ ] `AsNoTracking()` is used for read-only queries.

## Security

- [ ] No secret, password, or key in the code. Ever.
- [ ] Every endpoint checks auth (Levels 4–5 only — Levels 2–3 have no auth yet, so this item does not apply to them). Public endpoints are public on purpose, not by mistake.
- [ ] Roles are checked where they matter (admin-only actions).
- [ ] User input is validated on the server, even if the client already checks it.
- [ ] IDs in the URL belong to the logged-in user (Levels 4–5 only — no reading other users' data).
- [ ] File uploads check type, size, and name. No path tricks (`../`).

## Performance

- [ ] No work in a loop that belongs outside the loop (one query, not N).
- [ ] Cache is used only where it helps, with a clear expiry and invalidation.
- [ ] No huge objects in memory for no reason (stream files, page lists).
- [ ] `HttpClient` comes from `IHttpClientFactory`, not `new HttpClient()` each time.

## Build

- [ ] `dotnet build DotNetForge.sln` passes at the repo root, with 0 warnings and 0 errors.
- [ ] A separate `dotnet build` of `06-Beyond-the-Roadmap/projects/signalr-order-status/` passes. That project is outside the solution, so the solution build never builds it — a break there hides until someone builds it on its own.

## Tests

- [ ] The happy path has a test. The main error path has a test.
- [ ] Tests do not depend on each other, and they do not depend on order.
- [ ] Tests use a test database or fakes, never the real production database.
- [ ] All tests pass: `dotnet test tests/DotNetForge.Tests` (the shared test project — it is added separately; if it is not in your clone yet, this item is "not yet", not "pass").

## My Question

Before you approve, answer this out loud:

> "If this breaks at 3 AM, can the next person find the problem from the logs, and fix it without calling me?"

If the answer is no, the code is not ready.
