# Task 4 — Move Email to a Background Job

**Note:** `notes/04-background-jobs.md` (and `notes/09-background-jobs-retry.md` for retry and the dead-letter queue)
**Example:** `examples/04-background-jobs.cs`
**Time:** 45-60 minutes

## Goal

Make order creation fast. `POST /orders` returns at once. The confirmation email runs in the background, with retries, and a failed job is logged, not lost silently.

## Steps

1. Start from your store API with an orders endpoint.
2. Create a `JobQueue` class with a `Channel<EmailJob>` and `EnqueueAsync` / `DequeueAsync` methods.
3. Create an `EmailWorker` class that extends `BackgroundService`. It reads jobs in a loop and processes each one.
4. Register both in `Program.cs`: `AddSingleton<JobQueue>()` and `AddHostedService<EmailWorker>()`.
5. Change `POST /orders`: save the order, enqueue an `EmailJob` with the order id and email, and return `201` at once. Do not send the email inside the handler.
6. In the worker, simulate the email with a 2-second delay and a log line "Email sent for order X". For learning, make one job fail on the first try (for example, order id 999) to test retries.
7. Add retry logic: 3 tries, wait 2 seconds, then 4 seconds. Log each failure. After 3 failures, log an error.
8. Test: create an order and time the response. It must return in well under 1 second. Check the logs: the email log must appear after the response.

## Acceptance Criteria

- [ ] `POST /orders` returns `201` fast (under 1 second), before the email finishes.
- [ ] The worker logs "Email sent" for each order, after the response.
- [ ] A failing job retries 3 times, then logs an error.
- [ ] A bad job does not stop the next good job.
- [ ] The job carries only an id and an email, not a huge object.
- [ ] The worker stops cleanly when the app stops (uses the cancellation token).

## My Review Checklist

- [ ] What happens if the app restarts before the job runs? Is that acceptable here?
- [ ] Is the job safe to run twice? What if the retry sends two emails?
- [ ] Is there a log for enqueue, success, retry, and final failure?
- [ ] Is the queue bounded in production? What happens when it grows?
- [ ] Is any slow work left inside the request handler?
- [ ] Is there an empty `catch` that hides errors?
