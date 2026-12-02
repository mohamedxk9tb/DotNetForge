# Level 5 Exam — Solutions

## Q1. Answer: B

The price rule lives in the Domain model. Every use case then follows the same rule, and a test can check it with no database. A controller check is not enough, because another controller or a background job could skip it. The front-end check is nice for users, but it is not a rule: a client can bypass it.

## Q2. Answer: B

A Query must never change data. It only reads. If a read changes data, caching breaks, the same GET returns different results, and bugs become hard to reproduce. A counter update is a Command, not a Query.

## Q3. Answer: B

It is not a unit test. A unit test should be fast (milliseconds) and have no real dependencies. A test that calls a real payment API is an integration test at best, and a slow, flaky one. Move the rule to a pure class and test it there, or mock the payment API.

## Q4. Answer: B

You cannot tell which version `latest` was. `latest` is a moving label: it points to whatever was pushed last. Always deploy a version tag like `1.0.0`, so you can name the exact version to roll back to.

## Q5. The N+1 query problem

`GetCustomerNames` calls `loadOne` once per id, inside a loop. For 100 ids, that is 100 separate calls, each with network time. The fix is to load all names in one call, then map them in memory: one method like `loadMany(ids)` that returns a dictionary, then `ids.Where(id => byId.TryGetValue(id, out _)).Select(id => byId[id])` — the same `TryGetValue` form as note 05. A missing id is skipped, never a crash: `byId[id]` on its own throws `KeyNotFoundException`. The `Total` method is fine because it works on data already in memory, with no call per line.

## Q6. What it proves, and what is missing

It proves the happy path with no discount: 100 times 2 is 200. What is missing: a test for a real discount (for example 10 percent off), and tests for bad input (negative price, zero quantity, discount over 50). A test that only checks the happy path is half a test. The bug that returns is usually in an edge case this test does not cover.

## Q7. What is wrong with the Dockerfile

It is a single-stage build with the SDK image. The final image is huge, it contains the SDK and the source code, and it runs as root. Fix it with a multi-stage build: build in the SDK stage, copy only the published files into the small `aspnet:10.0` runtime stage, add `USER app`, and use a `.dockerignore` file. Also, `COPY . ./` before restore breaks the layer cache; copy the `.csproj` file and restore first.

## Q8. Recommend CQRS Lite, or no CQRS at all

Recommend Option A (one model) or Option B (CQRS Lite, same database). Full CQRS with two databases is over-engineering for 3 endpoints and 100 users a day. The cost is high: two databases to run and back up, sync code, and eventual consistency where a new order may not show up at once. What would change my mind: real numbers, such as read load in the thousands per minute, a dashboard query that is slow even with indexes, or a read model that is very different from the write model. "It feels slow" is not enough.

## Q9. Steps to find and fix the slow list

1. Measure first: check the request logs, sort by time, and confirm this endpoint is the slowest. Do not guess.
2. Reproduce it with real data size: 50,000 rows, not 20.
3. Count the queries: turn on EF Core logging in dev and count how many SQL queries one request makes. Look for N+1.
4. Check the query plan for a missing index.
5. Add paging (`OrderBy` first, then `Skip` with `Take`, max 50) and return only the fields the screen needs.
6. Measure again and compare before and after.

What NOT to do first: add more servers, add caching everywhere, or rewrite the endpoint. Caching a list of 50,000 products hides the real problem and risks stale data.

## Q10. Do not deploy on Friday evening

Stop the release. Three failing items are three real risks: no tested backup means you cannot recover the data; the developer exception page leaks stack traces and config to attackers; no version tag means you cannot roll back cleanly. The smallest safe next step is to fix the cheapest item first (turn off the developer exception page and tag the release), then test a backup restore on a test machine, then deploy on a working day when the team is available and someone is on call. "Just this once" is how the bad weekend starts.

## Q11. The Query path reads, never writes

The dashboard is a read, so the bottom path in the diagram serves it: the Query handler reads the one shared store and shapes a DTO with only the fields the screen needs — the order total and the customer name. That handler must never change data. If I add "mark as viewed" inside a Query, a read becomes a write, and caching breaks: a cached read would run a write, or a write would hide behind a read that looks safe to cache.
