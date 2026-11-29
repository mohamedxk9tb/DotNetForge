# 06 — Beyond the Roadmap

This appendix is optional. It comes after Level 5. It is not a full level.

You do not need it to finish the roadmap. You do not need it to build the final store API. It covers six topics that real backend developers meet after the basics: real-time messages, gRPC, message queues, cloud deployment, integration tests with real databases, and refresh token rotation.

Read a note only when you need it. Each note is short. Each note has one task. Do the task only if the topic matters to your next project.

| # | Note | Task |
|---|------|------|
| 01 | [SignalR: Real-Time Messages](notes/01-signalr-realtime.md) | [Task 1](tasks/task1.md) |
| 02 | [gRPC Basics](notes/02-grpc-basics.md) | [Task 2](tasks/task2.md) |
| 03 | [Messaging: RabbitMQ and Kafka](notes/03-messaging-rabbitmq-kafka.md) | [Task 3](tasks/task3.md) |
| 04 | [Azure Deployment Basics](notes/04-azure-deployment-basics.md) | [Task 4](tasks/task4.md) |
| 05 | [Integration Testing with Testcontainers](notes/05-integration-testing-testcontainers.md) | [Task 5](tasks/task5.md) |
| 06 | [Refresh Token Rotation](notes/06-refresh-token-rotation.md) | [Task 6](tasks/task6.md) |

## How to use this appendix

- Pick one topic. Read its note. Do its task. Move on.
- Skip a topic if your project does not need it. A shop API with no chat does not need SignalR. A small API with one server does not need Kafka.
- These notes are short on purpose. They give you the senior decision and the common mistakes, not a full course. When you need more, read the official docs linked in each note.
