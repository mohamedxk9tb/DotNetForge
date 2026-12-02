# 03 — Messaging: RabbitMQ and the Outbox

**TL;DR:** a message queue lets one part of my system send work to another part without waiting for the answer.
I use RabbitMQ for one-worker jobs, and I save the order and the message together, so a crash never loses the email.

## The problem I hit

A user places an order. My API must save it, send a confirmation email, and update stock — all inside one request. That is slow, and if the email server is down, the whole order fails.

> ⚠️ **Watch out:** queues deliver at least once, not exactly once. Duplicates will happen. Every consumer of mine must be idempotent.

## How it works

Outbox pattern: I save the order and the message in one database transaction, in an outbox table. A publisher reads the outbox and sends each message.

```csharp
public sealed class OrderEventPublisher(IConnection connection)
{
    public async Task PublishOrderPlacedAsync(Guid orderId, CancellationToken ct)
    {
        using var channel = await connection.CreateChannelAsync(ct);
        await channel.ExchangeDeclareAsync("orders.dlx", ExchangeType.Fanout, durable: true);
        await channel.QueueDeclareAsync("orders.placed.dlq", durable: true, exclusive: false, autoDelete: false);
        await channel.QueueBindAsync("orders.placed.dlq", "orders.dlx", routingKey: "");
        var args = new Dictionary<string, object?> { ["x-dead-letter-exchange"] = "orders.dlx" };
        await channel.QueueDeclareAsync("orders.placed", durable: true, exclusive: false, autoDelete: false, arguments: args);
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { OrderId = orderId }));
        var props = new BasicProperties { Persistent = true };
        await channel.BasicPublishAsync(exchange: "", routingKey: "orders.placed",
            basicProperties: props, body: body);
    }
}

public sealed class OrderPlacedConsumer(IConnection connection, ILogger<OrderPlacedConsumer> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var channel = await connection.CreateChannelAsync(ct);
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            try
            {
                var orderId = JsonSerializer.Deserialize<OrderPlaced>(ea.Body.Span).OrderId;
                await SendConfirmationEmailAsync(orderId, ct);
                await channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to handle order message.");
                await channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
            }
        };
        await channel.BasicConsumeAsync("orders.placed", autoAck: false, consumer);
        await Task.Delay(Timeout.Infinite, ct);
    }

    private Task SendConfirmationEmailAsync(Guid orderId, CancellationToken ct)
        => Task.CompletedTask;

    private sealed record OrderPlaced(Guid OrderId);
}
```

- `autoAck: false`: the consumer acks by hand, after the work.
- Durable queue, persistent message: both survive a restart.

> 💡 **Why this matters:** without the outbox, a crash between saving and publishing loses the email forever.

## What can go wrong

- **Handled twice.** A crash after the work but before the ack means a redelivery — two emails without idempotency.
- **Outbox missing.** The order is saved but the message is never sent.
- **Poison message.** A message that always fails blocks the queue — I nack it to the dead-letter exchange.

## When to use it

| Situation | My call |
|---|---|
| One worker, soon: an email | RabbitMQ. |
| Many readers, forever: all order events | Kafka — see note 08. |
| The user waits | A direct call. |
| A small team, one server | A database outbox table. |

## Try it

1. I start RabbitMQ locally and watch queue depth in the management UI.
2. I save an order and its outbox row together.
3. I kill the worker mid-task; another worker must get the message.
4. I send the same message twice: only one email.

> 📌 **Remember:** a message carries an Id, not a full object — and I ack only after the work is done.

## Exit checklist

- [ ] The order and the outbox row save in one transaction.
- [ ] Queue durable, message persistent.
- [ ] The consumer is idempotent, with a dead-letter exchange.
- [ ] The worker acks after the work.

---

← Previous: [gRPC Basics](02-grpc-basics.md) | [Next: Messaging: Kafka →](08-messaging-kafka.md) | [↑ Appendix contents](../README.md)

Official docs: [RabbitMQ .NET client — rabbitmq.com](https://www.rabbitmq.com/client-libraries/dotnet)
