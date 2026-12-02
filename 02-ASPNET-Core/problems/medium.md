# Medium Problems — Level 2

Solve these after the easy problems. Each one mixes two or three ideas from the level. If you get stuck for more than 30 minutes, read the hint, then try again.

---

## Problem 1 — The Shared Cart Bug

**Story:** You built a shopping cart API. Two users test it at the same time. User A adds a book. User B lists their cart and sees the book. User B never added anything. The bug report says "the cart is haunted."

**Goal:** Find the lifetime bug, fix it, and prove the fix: after the fix, user B sees an empty cart AND user A still sees the book. Write down, in one sentence, what the bug was and why the fix works.

**Hints:**
- Look at how the cart service is registered: singleton, scoped, or transient?
- A singleton cart is shared by every user — that is the leak.
- Scoped is NOT the fix: a scoped cart is empty on the next request, so user A would see an empty cart too. Scoped means one instance per request, not one instance per user.
- The real fix is a store keyed by user: a singleton `ConcurrentDictionary<string, List<string>>` keyed by user id, so each user reads only their own list.
- Test with two `curl` calls in a row and compare the results before and after the fix.

---

## Problem 2 — One Error Shape, Everywhere

**Story:** Your API has 6 endpoints. Three return `{ "Error": "..." }`. One returns a plain string. Two return a stack trace. The mobile team is angry: they have to write different error code for every endpoint.

**Goal:** Make every endpoint return the same error shape: `{ "Error": "..." }` for simple errors, and `{ "Error": "Validation failed.", "Errors": [...] }` for validation. Add error-handling middleware that catches any unhandled exception and returns 500 with `{ "Error": "Something went wrong." }`. No stack trace may ever reach a client.

**Hints:**
- Put the error middleware first in the pipeline, so it catches errors from later steps.
- Log the full exception on the server with `LogError`, but send the client only the short message.
- Test every endpoint with bad input and check the shape of each response.

---

## Problem 3 — Paginate or Crash

**Story:** Your `GET /products` endpoint returns all 50,000 products at once. The mobile app freezes. The server runs out of memory on a busy day.

**Goal:** Add pagination: `GET /products?page=1&pageSize=20`. Default page is 1, default page size is 20, max page size is 50. Return the page of products plus the total count, so the client can build page buttons. A request for `pageSize=1000` must be capped at 50.

**Hints:**
- Read `page` and `pageSize` as query parameters with default values.
- Clamp the page size with `Math.Clamp(pageSize, 1, 50)` and `Math.Max(page, 1)`. A negative `pageSize` must never reach `Take(-1)` — that throws and returns a 500.
- Use `Skip((page - 1) * pageSize).Take(pageSize)` on the list.
- Return an object like `{ "items": [...], "total": 50000, "page": 1, "pageSize": 20 }`.

---

## Problem 4 — Version Without Breaking Anyone

**Story:** Your `GET /api/v1/users` returns `{ "id": ..., "name": ... }`. The team wants to add `email` and rename `name` to `fullName`. A mobile app in production uses the old shape today. If you change v1, the app breaks for thousands of users.

**Goal:** Ship the new shape as `GET /api/v2/users` and keep v1 working exactly as before. Write a short note (5 lines) explaining to the mobile team how to move to v2 and when v1 will stop working.

**Hints:**
- Use `MapGroup` for each version: `/api/v1/users` and `/api/v2/users`.
- Share the data and the logic between versions. Only the response shape is different.
- Never rename or remove a field in v1. Only add fields to v1, or leave it alone.

---

## Problem 5 — The Endpoint That Does Three Jobs

**Story:** One endpoint in your API is 120 lines long. It validates input, talks to the database, sends an email, and builds the response. A bug in the email code breaks the whole endpoint, and the test for it needs a real database and a real email server.

**Goal:** Split the endpoint into three parts: the endpoint (routing and HTTP only), a service (the business logic, injected with DI), and a validator (input checks only). The endpoint must be under 20 lines. You must be able to test the service with a fake email sender.

**Hints:**
- Define an interface for the email sender and inject it into the service.
- The endpoint calls the service and maps the result to a status code. That is all it does.
- Register the service with `AddScoped` and inject it into the endpoint.
- If the endpoint still has an `if` for business rules, that rule belongs in the service.
