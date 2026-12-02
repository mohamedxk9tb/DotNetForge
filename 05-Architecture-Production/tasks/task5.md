# Task 5 — Performance: Find and Fix the Slow Endpoint

Related note: [notes/05-performance-observability.md](../notes/05-performance-observability.md)

## Goal

Find a slow endpoint with measurement, not guessing. Fix an N+1 query, add paging, and add one log line per request with its time. Prove the fix with numbers before and after.

## Steps

1. Read `notes/05-performance-observability.md` and `examples/05-performance-observability.cs`.
2. Build a small API with a `GET /orders` endpoint that returns orders. Seed it with at least 200 orders in memory. On purpose, write the slow version first: for each order, call a separate method to load its customer name, one by one. Count the calls with a counter: an `int` that the load-one method increments on every call, and log its value at the end of the request.
3. Add the timing middleware from the example: one structured log line per request with method, path, time in milliseconds, and status code. Register it in `Program.cs`.
4. Measure the slow version: call `GET /orders` 5 times, write down the time for each call. Also read the counter: it must show one "load one" call per order in the response.
5. Fix the N+1: load all customer names in one call, then map them in memory. Measure again, 5 times. Write down the before and after numbers — the counter must drop to 1 call per request.
6. Add paging to `GET /orders`: `?page=1&pageSize=20`, max page size 50. A request with no paging must not return all 200 orders. A request with `pageSize=1000` must return at most 50.
7. Add a second endpoint `GET /products` that returns all products with no paging. Measure it with 10,000 products in memory. See why it is slow. Then add paging to it too.
8. Add a test that proves the paging rule: page 1 and page 2 return different items, and no page returns more than the page size.
9. Write a short report (10 lines) in a comment at the top of your code or in a text file: before time, after time, number of calls before, number of calls after, and what you changed.

## Acceptance criteria

- [ ] The timing middleware logs one line per request, with time and status.
- [ ] The N+1 version is measured before the fix, with real numbers.
- [ ] The fixed version makes one batched call instead of one call per order.
- [ ] The after time is no slower than the before time, and you wrote both numbers down — the proof of the fix is the counter: 1 batched call per request instead of one per order.
- [ ] `GET /orders` and `GET /products` both have paging with a max of 50.
- [ ] The paging test passes.
- [ ] No endpoint returns an unbounded list.

## My review checklist

- [ ] Did you measure before you changed anything? A fix without a before number is a guess.
- [ ] Is there a query inside a loop anywhere? Search for it.
- [ ] Does any log line contain personal data, a password, or a token? It must not.
- [ ] Is the log one line per request, or one line per item? One line per item is a flood.
- [ ] Is the cache expiry clear, if you added a cache? A cache with no expiry is a bug that waits.
- [ ] Did you change one thing at a time? If you changed three things, you do not know which one helped.
