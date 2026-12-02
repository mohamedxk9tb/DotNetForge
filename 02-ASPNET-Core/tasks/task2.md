# Task 2 — Build a Middleware Pipeline You Can Trace

**Note:** 02 — Routing and Middleware

## Goal

Build a pipeline with two custom middlewares: one that adds a request ID, and one that logs how long each request took. Prove with logs that you can trace one request from start to finish.

## Steps

1. Create a new folder `task2` and run `dotnet new web -n Task2Api` inside it.
2. Add a request-ID middleware: it creates a short ID, adds it as the `X-Request-Id` response header, and stores it in `context.Items`.
3. Add a timing middleware: it starts a timer, calls `next` inside a `try/finally`, then logs the method, path, status code, and time in milliseconds. The `finally` matters: without it, the timing line never runs for `/boom`, because the exception skips the log line after `next`.
4. Add three endpoints: `GET /fast`, `GET /slow` (waits 200 ms), and `GET /boom` (throws an exception).
5. Register an error-handling middleware FIRST in the pipeline, so it catches the exception from `/boom` and returns 500 with `{ "Error": "Something went wrong." }`.
6. Run the app. Call all three endpoints with `curl -v`. Check that every response has an `X-Request-Id` header and that the logs show the timing.

## Acceptance Criteria

- [ ] Every response has an `X-Request-Id` header.
- [ ] The log shows method, path, status code, and time for each request.
- [ ] `GET /slow` logs about 200 ms.
- [ ] `GET /boom` returns 500 with a JSON error, not a stack trace.
- [ ] The error handler is registered before the other middlewares.

## My Review Checklist

- [ ] Does every middleware call `await next(context)`?
- [ ] Is the order right: error handling first, then request ID, then timing?
- [ ] Does the timing middleware log after `next` returns, so it measures the full request?
- [ ] Could a client use the request ID to help you find their failed request in the logs?
- [ ] Is any middleware doing slow work that would hurt every request?
