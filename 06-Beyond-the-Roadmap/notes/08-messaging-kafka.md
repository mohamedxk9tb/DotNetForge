# 08 — Messaging: Kafka Event Streams

## TL;DR

Kafka keeps every event in an append-only log that many readers can replay.
I use it when many readers need every event, or when I need replay — not for one-worker jobs.

## The problem I hit

An order is placed, and five readers need to know: email, stock, warehouse, audit, analytics. RabbitMQ deletes an acked message, so a late reader gets nothing. Kafka keeps the events, so a reader that joins later still starts from the beginning — if I set retention to cover that long.

> ⚠️ **Watch out:** Kafka keeps messages for a set retention time, not forever. The default is 7 days, so I set retention on purpose.

## How it works

A topic is a named log split into partitions. The message key picks the partition, so one order's events stay in order. A consumer group shares the work: one reader per partition. The offset is my place in the log. Package: `dotnet add package Confluent.Kafka`.

I run Kafka locally with the compose file in this appendix — one broker in KRaft mode (no ZooKeeper), plus a short-lived init container that creates the topic:

```bash
docker compose -f ../docker-compose.kafka.yml up -d
docker exec kafka /opt/kafka/bin/kafka-topics.sh --bootstrap-server localhost:9092   --describe --topic orders.placed   # shows the 3 partitions
```

A rebalance is Kafka moving partitions between the readers of a group: when a reader joins or dies, the group re-assigns its partitions, and work that was in flight on the dead reader can run twice on the new one — that is "rebalance redelivery", and it is why my consumer stays idempotent.

```csharp
// ct is the cancellation token: Ctrl+C stops the consumer cleanly.
using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };
var ct = cts.Token;

// Producer: the key is the order Id, so one order's events stay in order.
using var producer = new ProducerBuilder<string, string>(new ProducerConfig
{
    BootstrapServers = "localhost:9092"
}).Build();

await producer.ProduceAsync("orders.placed", new Message<string, string>
{
    Key = orderId.ToString(),
    Value = JsonSerializer.Serialize(new { OrderId = orderId })
});

// Consumer: one reader in the group. I commit the offset only after the work.
using var consumer = new ConsumerBuilder<string, string>(new ConsumerConfig
{
    BootstrapServers = "localhost:9092",
    GroupId = "email-workers",
    AutoOffsetReset = AutoOffsetReset.Earliest,
    EnableAutoCommit = false
}).Build();

consumer.Subscribe("orders.placed");
while (true)
{
    var result = consumer.Consume(ct);
    await SendConfirmationEmailAsync(result.Message.Key, ct); // idempotent
    consumer.Commit(result); // after the work, never before
}
```

- `Earliest`: a new group reads from the start.
- No auto-commit: I commit by hand, after the work. Auto-commit can commit early, and a crash then loses the message.

> 💡 **Why this matters:** a new reader can replay the whole log from offset 0 — as long as the events are still inside retention. I add analytics later without changing the producer at all, but only for the window retention kept.

## What can go wrong

- **Order lost.** Order holds only inside one partition. I never assume order across keys.
- **Early commit.** A crash after the commit but before the work loses the message.
- **Rebalance redelivery.** A dead reader's partitions move on, and work in flight can run twice. My consumer stays idempotent.
- **Retention deletes history.** I set it on purpose for each topic.

## When to use it

| Situation | My call |
|---|---|
| Many readers, replay, audit | Kafka. |
| One worker, one job, then done | RabbitMQ — see note 03. |
| The user waits for the answer | A direct call, not a queue. |
| A small team, one server | A database outbox table first. |

## Try it

1. I start Kafka locally with `docker compose -f ../docker-compose.kafka.yml up -d` and check the topic exists with `kafka-topics.sh --describe --topic orders.placed` (3 partitions).
2. I produce 3 events with one order Id key and check they all land in one partition. First I ask the broker which partition holds them — `kafka-get-offsets.sh` shows the latest offset per partition, and the partition with offset 3 got my 3 events:

```bash
docker exec kafka /opt/kafka/bin/kafka-get-offsets.sh --bootstrap-server localhost:9092 --topic orders.placed
```

Then I read them back from that partition with `docker exec kafka /opt/kafka/bin/kafka-console-consumer.sh --bootstrap-server localhost:9092 --topic orders.placed --partition <the-partition-number> --from-beginning --max-messages 3`.
3. I kill a consumer mid-task and check another reader in the group takes over.
4. I start a second group and replay from the beginning.

> 📌 **Remember:** the key keeps order, the offset is my place in the log, and I commit only after the work is done.

## Exit checklist

- [ ] The key is the order Id.
- [ ] The consumer commits the offset only after the work is done.
- [ ] The consumer is idempotent — a rebalance can redeliver.
- [ ] Retention is set on purpose.

---

← Previous: [Messaging: RabbitMQ and the Outbox](03-messaging-rabbitmq-outbox.md) | [Next: Azure Deployment Basics →](04-azure-deployment-basics.md) | [↑ Appendix contents](../README.md)

Official docs: [Apache Kafka documentation — kafka.apache.org](https://kafka.apache.org/documentation/)
