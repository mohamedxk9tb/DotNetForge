# 06 — Beyond the Roadmap

![Level 6 icon](../assets/icons/level-6.svg)

This appendix is optional. It comes after Level 5. It is not a full level. Level 6 is an appendix: it has notes, tasks, one project and an exam, but no `examples/` or `problems/`.

I do not need it to finish the roadmap. I do not need it to build the final store API. It covers eight topics in ten short notes that real backend developers meet after the basics: real-time messages, gRPC, message queues, cloud deployment, integration tests with real databases, refresh token rotation, reuse detection, and refresh rate limiting.

I read a note only when I need it. Each note is short. Each note has one task, except note 08 (Kafka), which has none; notes 06, 07 and 09 share task 6. I do the task only if the topic matters to my next project.

## Appendix map

| # | Note | Task | Example |
|---|---|---|---|
| 01 | [SignalR: Real-Time Messages](notes/01-signalr-realtime.md) | [Task 1](tasks/task1.md) | [Project: signalr-order-status](projects/signalr-order-status/) |
| 02 | [gRPC Basics](notes/02-grpc-basics.md) | [Task 2](tasks/task2.md) | — |
| 03 | [Messaging: RabbitMQ and the Outbox](notes/03-messaging-rabbitmq-outbox.md) | [Task 3](tasks/task3.md) | — |
| 04 | [Azure Deployment Basics](notes/04-azure-deployment-basics.md) | [Task 4](tasks/task4.md) | — |
| 05 | [Integration Testing with Testcontainers](notes/05-integration-testing-testcontainers.md) | [Task 5](tasks/task5.md) | — |
| 06 | [Refresh Token Rotation](notes/06-refresh-token-rotation.md) | [Task 6](tasks/task6.md) | — |
| 07 | [Refresh Token Reuse Detection](notes/07-refresh-token-reuse-detection.md) | [Task 6](tasks/task6.md) | — |
| 08 | [Messaging: Kafka Event Streams](notes/08-messaging-kafka.md) | — | — |
| 09 | [Refresh Endpoint Rate Limiting](notes/09-refresh-rate-limiting.md) | [Task 6](tasks/task6.md) | — |
| 10 | [gRPC Advanced: Money, Nullability, and Field Numbers](notes/10-grpc-advanced.md) | [Task 2](tasks/task2.md) | — |

- [Exam](exam.md) — 13 questions, with answers in [exam-solutions.md](exam-solutions.md)
- [Project: signalr-order-status](projects/signalr-order-status/) — a small SignalR demo: live order status, with `[Authorize]`, an ownership check, and automatic reconnect in the client

## Tasks

| Task | Title |
| --- | --- |
| [Task 1](tasks/task1.md) | SignalR: Live Order Status |
| [Task 2](tasks/task2.md) | gRPC: A Pricing Service |
| [Task 3](tasks/task3.md) | Messaging: Order Placed, Email Later |
| [Task 4](tasks/task4.md) | Azure: Deploy the Shop API |
| [Task 5](tasks/task5.md) | Testcontainers: Test the Real Database |
| [Task 6](tasks/task6.md) | Refresh Token Rotation |

Note 08 (Kafka) has no task; notes 06, 07 and 09 share task 6, and note 10 shares task 2.

## Assumes

- I finished Level 5: clean architecture, CQRS, testing, Docker, performance, and the production checklist.
- I can run `dotnet run` and `dotnet test` from a terminal.

## Unlocks

- My own real project, with real-time features, service-to-service calls, queues, cloud deploys, and safe long sessions — when my project actually needs them.

## After this appendix I can

- Add live updates with SignalR, with auth, ownership checks, and reconnect handling.
- Talk service-to-service with gRPC, with a deadline on every call and one reused channel — and send money and optional fields without breaking old clients.
- Move slow work into a RabbitMQ queue with the outbox pattern, idempotent consumers, and a dead-letter queue — and say when Kafka fits instead.
- Deploy to Azure from a pipeline, with a staging slot, a health check, and a swap-back rollback.
- Test against a real SQL Server container with Testcontainers, with migrations and a pinned image.
- Rotate refresh tokens with reuse detection and a rate-limited refresh endpoint.

## How to use this appendix

- I pick one topic. I read its note. I do its task. I move on.
- I skip a topic if my project does not need it. A shop API with no chat does not need SignalR. A small API with one server does not need Kafka.
- These notes are short on purpose. They give my decision and the common mistakes, not a full course. When I need more, I read the official docs linked at the end of each note.
- Notes 06, 07, and 09 belong together: rotation (06) is only half the protection without reuse detection (07), and the refresh endpoint needs a rate limit (09). Task 6 covers all three.

Back to the start: [DotNetForge README](../README.md)

## Last verified

Last verified: 3 December 2026 — build passed with 0 warnings and 0 errors, 34/34 tests passed through the xUnit console runner, links open, structure matches the folders (.NET 10.0.404).
