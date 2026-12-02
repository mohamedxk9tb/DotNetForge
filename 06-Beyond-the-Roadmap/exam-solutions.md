# Level 6 Exam — Solutions

These are reasoned answers, not answer keys. Read the reason, not just the letter. If your answer differs, check whether your reason holds — a different answer with a good reason can still be right.

## Q1. B — check login and ownership first

A client can call any hub method with any Id. If I add the connection to the group at once (A), any user can join any order's group and read another buyer's order updates. The hub must check that the caller is logged in (`[Authorize]` on the hub) and owns order 42 before it calls `AddToGroupAsync`. (C) is wrong twice: `Clients.All` floods every client, and a full order is too big a message. (D) is wrong: the hub is a postman, not a database — SignalR does not store messages.

## Q2. B — the number is part of the contract

Field numbers in a `.proto` file are part of the contract. If I change what number 2 means, old clients read the wrong field with strange errors. I only add new fields with new numbers, and I never remove a field. (A) is wrong: the number is not a comment. (C) is wrong: display order is not the number's job. (D) is wrong: the number is not a service version.

## Q3. B — redelivery, so the consumer must be idempotent

The ack is what tells RabbitMQ the work is done. The worker crashed after the email but before the ack, so RabbitMQ gives the message to another worker, and the email is sent twice — unless the consumer checks a sent-orders table first and skips an order Id it already sent. That check is idempotency, and it is required because queues deliver at least once, not exactly once. (A) is wrong: the message is not gone. (C) is wrong: the queue does not delete itself. (D) is wrong: the dead-letter queue is for messages that fail too many times, not for a crash before ack.

## Q4. B — slots start at Standard

Deployment Slots do not work on the Free (F1) tier. There is no slot to deploy to on F1. If I plan a staging slot, I need Standard (S1) or higher. (A) and (C) are wrong: no tier setting or name makes a slot appear on Free. (D) is wrong: there is no "one deploy a day" slot on Free.

## Q5. B — false confidence

The in-memory provider is not SQL Server. It accepts queries the real database rejects — a wrong column name, a bad mapping, a query SQL Server refuses — so the test passes and production fails. A database test must run against a real SQL Server container (Testcontainers), with migrations run against it. (A) is the mistake itself. (C) is backwards: the in-memory provider is faster, not slower — that speed is what tempts people to use it. (D) is wrong: `IClassFixture` works with any fixture, including an in-memory one.

## Q6. The channel dies when StartAsync ends

The bug is `using var channel` inside `StartAsync`. When `StartAsync` returns, the `using` disposes the channel — and the consumer was registered on that channel. The consumer stops working the moment the service finishes starting, usually before any message arrives. The fix: make the consumer a `BackgroundService`, create the channel in `ExecuteAsync`, keep it in a field for the life of the service, and close it in `StopAsync`. Two more gaps in the same code: `SendConfirmationEmailAsync` is never defined, and there is no try/catch — an exception in the handler is unobserved, and the message is never acked or nacked, so it stays unacked and blocks the queue. I wrap the work in try/catch and call `BasicNackAsync` with `requeue: false` on failure, so a poison message goes to the dead-letter exchange instead of blocking the queue.

## Q7. Two bugs: no AddHealthChecks, and a fail-fast that runs in dev too

First, `MapHealthChecks("/health")` with no `AddHealthChecks()` registered has nothing to run — the endpoint exists but no check is wired up. I add `builder.Services.AddHealthChecks()` before `app.Build()`. Second, the fail-fast database check runs in every environment, including dev. In dev I use a real local database, and a check that throws on startup hides nothing — but the note's rule is to fail fast in Production only, so a dev database problem shows up as a normal dev error, not a startup crash. I wrap the check in `if (app.Environment.IsProduction())`. A fake "always healthy" default would be worse: it would hide a broken database behind a green `/health`.

## Q8. KeyNotFoundException — a missing id crashes the whole request

`byId[id]` throws `KeyNotFoundException` when an id is missing from the dictionary. One missing id crashes the whole request, instead of skipping that id. The fix is `TryGetValue`: I keep only the ids the dictionary has, and I skip the rest (or I return a clear error for the missing one, if the caller must know). The rule: a lookup by key from data I do not fully control must never use the indexer directly.

## Q9. The outbox pattern, in order

1. **Database:** I add an outbox table, and I save the order and the outbox row in one database transaction. If either fails, both roll back. Now a crash cannot leave an order with no message — the message is in the database, in the same transaction as the order.
2. **Publisher:** I add a small publisher (a background service) that reads unsent outbox rows and sends them to RabbitMQ, then marks them sent. The web request never publishes directly — it only writes the outbox row. Publishing after the save, from the request, is the bug: the crash window sits between the two steps.
3. **How I know it works:** I kill the process between the save and the publish, then restart it. The outbox row is still there, the publisher sends it, and the email goes out. I also check the outbox table for rows older than a minute — an old unsent row means the publisher is dead, and I alert on it. A test that only checks the happy path proves nothing; I test the crash.

## Q10. Three checks, in order

1. **The token chain for that user.** I find their family and look at `RevokedAt` and `ReplacedById`. If I see two refreshes at the same second, it is a double refresh: two tabs (or two requests) refreshed with the same token, one won, the other looked like reuse, and the family was killed. Fix: a short grace period (10 seconds) in which a second refresh rotates the replacement token instead of killing the family — see note 07.
2. **The client storage.** I check whether the client stores only the newest token. If the client keeps an old token (for example, one tab holds token A while another holds token B), the old token comes back after rotation and trips reuse detection. Fix: the client overwrites its stored token on every refresh, and every tab reads the same storage.
3. **The logs for reuse events.** I check whether reuse detection fired for many users at once, or just this one. If it fired for everyone, the client is retrying the same token (a retry loop, or a failed request retried with the same token). Fix: the client retries only the failed HTTP call, never the refresh itself, and it never sends the same refresh token twice. If it fired for one user only, and the chain shows a reuse after the grace period, I treat it as possible theft: the family revoke was correct, and the user signs in again with a new family.
