# 03 — Messaging: RabbitMQ and Kafka

**TL;DR:** a message queue lets one part of my system send work to another part without waiting for the answer.
I use RabbitMQ for one-worker jobs and Kafka for event streams — and I never publish a message outside the same database transaction that saves the order.

## The problem I hit

A user places an order. My API must save the order, send a confirmation email, update stock, and tell the warehouse. Doing all of that inside one request is slow, and if the email server is down, the whole order fails. The user only cares that the order is saved. The rest can happen a few seconds later. A queue breaks one big fragile request into small steps that can retry on their own.

> ⚠️ **Watch out:** queues deliver at least once, not exactly once. Duplicates will happen. Every consumer of mine must be idempotent: handling the same message twice is safe.

## How it works

I use the outbox pattern: I save the order and the message in one database transaction, in an outbox table. A small publisher reads the outbox and sends the message to RabbitMQ. If the process crashes between the two steps, the message is still in the outbox, so nothing is lost.

```csharp
// Producer: the outbox publisher sends what the database already saved.
public sealed class OrderEventPublisher(IConnection connection)
{
    public async Task PublishOrderPlacedAsync(Guid orderId, CancellationToken ct)
    {
        using var channel = await connection.CreateChannelAsync(ct);
        await channel.ExchangeDeclareAsync("orders.dlx", ExchangeType.Fanout, durable: true); // dead-letter exchange
        await channel.QueueDeclareAsync("orders.placed.dlq", durable: true, exclusive: false, autoDelete: false);
        await channel.QueueBindAsync("orders.placed.dlq", "orders.dlx", routingKey: "");
        var args = new Dictionary<string, object?> { ["x-dead-letter-exchange"] = "orders.dlx" };
        await channel.QueueDeclareAsync("orders.placed", durable: true, exclusive: false, autoDelete: false, arguments: args);
        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { OrderId = orderId }));
        var props = new BasicProperties { Persistent = true };
        await channel.BasicPublishAsync(exchange: "", routingKey: "orders.placed",
            mandatory: false, basicProperties: props, body: body);
    }
}

// Consumer: a hosted service. The channel lives as long as the service does.
public sealed class OrderPlacedConsumer(IConnection connection, ILogger<OrderPlacedConsumer> logger)
    : BackgroundService
{
    private IChannel? _channel;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        _channel = await connection.CreateChannelAsync(ct);
        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            try
            {
                var orderId = JsonSerializer.Deserialize<OrderPlaced>(ea.Body.Span).OrderId;
                await SendConfirmationEmailAsync(orderId, ct);
                await _channel.BasicAckAsync(ea.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                // I never ack a failed message. Nack sends it to the dead-letter exchange.
                logger.LogError(ex, "Failed to handle order message.");
                await _channel.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: false);
            }
        };
        await _channel.BasicConsumeAsync("orders.placed", autoAck: false, consumer);
        await Task.Delay(Timeout.Infinite, ct);
    }

    // The real email sender. It checks a sent-orders table first, so a redelivery
    // never sends the same email twice.
    private Task SendConfirmationEmailAsync(Guid orderId, CancellationToken ct)
        => Task.CompletedTask; // Replace with the real mail call + sent-order check.

    private sealed record OrderPlaced(Guid OrderId);
}
```

The walkthrough, in short:

- `autoAck: false` means the consumer must ack by hand. Auto-ack deletes the message before the work is done.

> 💡 **Why this matters:** the order and the message are saved in one transaction. Without the outbox, my process can crash after saving the order and before publishing, and the email is lost forever with no trace.

## What can go wrong

- **Message handled twice.** A crash after the work but before the ack means a redelivery. Without idempotency, the user gets two emails or two charges.
- **Outbox missing.** The order is saved but the message is never sent, because the process crashed between the two steps. I save the order and the message in one database transaction, then publish from the outbox table.

## When to use it

| Situation | My call |
|---|---|
| One worker, soon: send this email, resize this image | RabbitMQ. |
| Many readers, forever: every order event, every audit record | Kafka. I can replay old messages. |
| The work must happen now and the user waits for the result | A direct call, not a queue. |
| A small team, one server | A plain database outbox table, no broker yet. |

## Try it

1. I start RabbitMQ locally and open the management UI to watch queue depth.
2. I save an order and its outbox row in one transaction, then publish from the outbox.
3. I kill the worker mid-task and check that RabbitMQ gives the message to another worker.
4. I send the same message twice and check that only one email is sent.

> 📌 **Remember:** a message carries an Id, not a full object. The consumer loads fresh data. And I ack only after the work is done.

## Exit checklist

- [ ] The order and the outbox row save in one transaction.
- [ ] The queue is durable and the message is persistent.
- [ ] The consumer is idempotent, with try/catch and `BasicNackAsync` to a dead-letter exchange.
- [ ] The worker acks only after the work is done.

---

← Previous: [gRPC Basics](02-grpc-basics.md) | [Next: Azure Deployment Basics →](04-azure-deployment-basics.md) | [↑ Appendix contents](../README.md)

Official docs: [RabbitMQ .NET client — rabbitmq.com](https://www.rabbitmq.com/client-libraries/dotnet)
