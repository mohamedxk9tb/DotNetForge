# 03 — Messaging: RabbitMQ and Kafka

A message queue lets one part of the system send work to another part without waiting for the answer.

## The real problem

A user places an order. The API must save the order, send a confirmation email, update stock, and tell the warehouse. Doing all of that inside one request is slow, and if the email server is down, the whole order fails. The user only cares that the order is saved. The rest can happen a few seconds later. A queue breaks one big fragile request into small steps that can retry on their own.

## Options

**Option A: Do it all in the request.** Simple, but slow and fragile. One slow step blocks the user, and one failure fails everything.

**Option B: RabbitMQ.** A message broker. A producer sends a message to a queue, and a consumer reads it later. Great for tasks like sending emails, where each message is handled once. Messages are removed after they are read.

**Option C: Kafka.** A distributed log. Messages stay in a topic for days, many consumers can read the same message, and you can replay old messages. Great for event streams and audit logs. Heavier to run than RabbitMQ.

## Trade-offs

Use RabbitMQ when each message is a job for one worker: send this email, resize this image, charge this card. Use Kafka when many systems need the same event, or when you need to replay history: every order event, every click, every audit record.

Do not use either when a simple database table would do. A queue adds a new server to run, monitor, and debug. If the work must happen now and the user waits for the result, a direct call is better than a queue. A queue is for "do it soon", not "do it now".

## The senior decision and why

A senior picks RabbitMQ for task queues and Kafka for event streams, and a plain database outbox table when the team is small. The key question is: who needs this message, and when? One worker, soon: RabbitMQ. Many readers, forever: Kafka. And a senior never trusts the network: every consumer must be idempotent, meaning handling the same message twice is safe. Queues deliver at least once, not exactly once, so duplicates will happen.

## Code

```csharp
// Producer: publish an event after the order is saved
public sealed class OrderEventPublisher(IConnection connection)
{
    public async Task PublishOrderPlacedAsync(Guid orderId, CancellationToken ct)
    {
        using var channel = await connection.CreateChannelAsync(ct);
        await channel.QueueDeclareAsync("orders.placed", durable: true, exclusive: false, autoDelete: false);
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { OrderId = orderId }));
        var props = new BasicProperties { Persistent = true };
        await channel.BasicPublishAsync(exchange: "", routingKey: "orders.placed", mandatory: false, basicProperties: props, body: body);
    }
}

// Consumer: handle the message, and ack only after the work is done
public sealed class OrderPlacedConsumer(IConnection connection)
{
    public async Task StartAsync(CancellationToken ct)
    {
        using var channel = await connection.CreateChannelAsync(ct);
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            await SendConfirmationEmailAsync(ea.Body);
            await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
        };
        await channel.BasicConsumeAsync("orders.placed", autoAck: false, consumer);
    }
}
```

## Line-by-line walkthrough

- `QueueDeclareAsync` with `durable: true` makes the queue survive a broker restart. Without it, a restart deletes the queue.
- `Persistent = true` makes the message survive a restart too. Durable queue plus non-persistent message still loses the message.
- `BasicPublishAsync` sends the message to the queue named `orders.placed`.
- `autoAck: false` means the consumer must ack by hand. Auto-ack deletes the message before the work is done.
- `BasicAckAsync` runs after the email is sent. If the worker crashes before the ack, RabbitMQ gives the message to another worker.

## What can go wrong in production

- **Message lost.** Non-durable queue or non-persistent message, and a restart deletes the work.
- **Message handled twice.** A crash after the work but before the ack means a redelivery. Without idempotency, the user gets two emails or two charges.
- **Poison message.** A bad message crashes the consumer every time. It retries forever and blocks the whole queue. You need a dead-letter queue for messages that fail too many times.
- **Queue grows forever.** The producer is faster than the consumer, and nobody notices until the disk is full. Monitor queue depth.
- **Outbox missing.** The order is saved but the message is never sent, because the process crashed between the two steps. Save the order and the message in one database transaction, then publish from the outbox table.

## How to debug it

Check the queue first: is the message in the queue, or did it never arrive? The RabbitMQ management UI shows queue depth and consumer count. If the queue grows, the consumer is slow or dead — check its logs. If messages arrive but nothing happens, check the ack: a consumer that never acks looks busy while doing nothing. If one message blocks everything, look for a poison message and move it to the dead-letter queue by hand.

## How a senior would review this in a PR

- Is the consumer idempotent? Show what happens if the same message arrives twice.
- Is the message durable and persistent? If not, ask what happens on a broker restart.
- Is there a dead-letter queue? A retry loop with no exit is a production incident waiting to happen.
- Is the ack after the work, not before? Ack before work means lost work on a crash.
- Is the message small? A message should carry an Id, not a full object. The consumer loads fresh data.
- Is there a reason for a queue here? A direct call may be simpler.

## Common mistakes

1. **Auto-ack on.** The message is deleted before the work is done, so a crash loses it.
2. **Not idempotent.** Handling a message twice charges the user twice.
3. **No dead-letter queue.** One bad message blocks the whole queue forever.
4. **Saving the order but not the message.** Use the outbox pattern: one transaction for both.
5. **Kafka for a simple job queue.** Kafka is a log, not a task queue. RabbitMQ fits one-worker jobs better.

---

← Previous: [gRPC Basics](02-grpc-basics.md) | [Next: Azure Deployment Basics →](04-azure-deployment-basics.md) | [↑ Appendix contents](../README.md)
