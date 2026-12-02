# Task 3 — Messaging: Order Placed, Email Later

Related note: `notes/03-messaging-rabbitmq-kafka.md`

Kafka is a separate note: `notes/08-messaging-kafka.md`.

## Goal

Move order confirmation emails out of the web request and into a RabbitMQ queue. The user places an order and gets an answer at once. The email is sent later by a worker. By the end, a crash before the email is sent must not lose the email, and handling the same message twice must not send two emails.

## Steps

1. Read `notes/03-messaging-rabbitmq-kafka.md`.
2. Start RabbitMQ locally with Docker: `docker run -d --name rabbitmq -p 5672:5672 -p 15672:15672 rabbitmq:4-management`.
3. Open the management UI at `http://localhost:15672` and log in with `guest` / `guest`. Check that the server is alive.
4. In the shop API, add a publisher that sends an `OrderPlaced` message to a durable queue after the order is saved. Mark the message as persistent.
5. Build a small worker (a console app or a background service) that reads the queue and "sends" the email. For this task, writing a line to a log file counts as sending.
6. Set `autoAck` to false. Ack only after the email line is written. Kill the worker mid-task and check that RabbitMQ gives the message to another worker.
7. Make the email step idempotent: keep a table or a file of sent order Ids, and skip an order Id that was already sent.
8. Send a bad message by hand (for example, empty JSON) to the queue. Check what the worker does. Add a dead-letter queue so a message that fails 3 times stops blocking the queue.
9. Check the queue depth in the management UI while the worker is stopped, then start the worker and watch the queue drain.

## Acceptance criteria

- [ ] The queue is durable and the message is persistent.
- [ ] The order endpoint answers fast, and the email happens later in the worker.
- [ ] The worker acks only after the work is done.
- [ ] Killing the worker mid-task does not lose the message.
- [ ] Sending the same message twice results in one email, not two.
- [ ] A bad message ends up in the dead-letter queue instead of blocking the queue.
- [ ] `dotnet build` succeeds on both projects.

## My review checklist

- [ ] Is the consumer idempotent? Show what happens if the same message arrives twice.
- [ ] Is the message durable and persistent? What happens on a broker restart?
- [ ] Is there a dead-letter queue? What happens to a message that always fails?
- [ ] Is the ack after the work, not before?
- [ ] Is the message small? It should carry an order Id, not the full order.
- [ ] What happens if the order is saved but the message is never sent? Is there an outbox?
