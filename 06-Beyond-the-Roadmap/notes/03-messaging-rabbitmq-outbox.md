# 03 — Messaging: RabbitMQ and the Outbox

## TL;DR

a message queue lets one part of my system send work to another part without waiting for the answer.
I use RabbitMQ for one-worker jobs, and I save the order and the message together in one transaction, so a crash never loses the email.

## The problem I hit

A user places an order. My API must save it, send a confirmation email, and update stock — all inside one request. That is slow, and if the email server is down, the whole order fails.

> ⚠️ **Watch out:** queues deliver at least once, not exactly once. Duplicates will happen. Every consumer of mine must be idempotent.

## How it works

The outbox pattern: I save the order and the message in one database transaction, in an outbox table. A publisher reads the outbox and sends each message. The web request never publishes directly — it only writes the outbox row.

![Outbox flow](../../assets/outbox-flow.svg)

Read the diagram: the order and the outbox row save in one transaction, the publisher reads unsent rows and sends each message to the `orders.placed` queue, and the consumer checks the sent table before it sends the email and acks only after the work. The two parts that save me are the one-transaction save and the idempotent consumer.

```csharp
public sealed class OutboxMessage
{
    public Guid Id { get; set; }
    public string Type { get; set; } = string.Empty;   // "OrderPlaced"
    public string Payload { get; set; } = string.Empty; // JSON, carries the order Id only
    public DateTime CreatedAt { get; set; }
    public DateTime? SentAt { get; set; }
}

// In ShopDbContext:
public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

// The order endpoint: order + outbox row, one transaction.
public async Task PlaceOrderAsync(Order order, ShopDbContext db, TimeProvider time, CancellationToken ct)
{
    db.Orders.Add(order);
    db.OutboxMessages.Add(new OutboxMessage
    {
        Id = Guid.NewGuid(),
        Type = "OrderPlaced",
        Payload = JsonSerializer.Serialize(new { OrderId = order.Id }),
        CreatedAt = time.GetUtcNow().UtcDateTime // TimeProvider, not DateTime.UtcNow — see Level 4, note 07
    });
    await db.SaveChangesAsync(ct); // one transaction: both rows save, or neither does
}

// The publisher: a BackgroundService that reads unsent rows and publishes them.
// A BackgroundService is a singleton, so it never takes a scoped DbContext
// in its constructor — that throws. It takes an IServiceScopeFactory and
// opens a fresh scope for each round of work.
public sealed class OutboxPublisher(IServiceScopeFactory scopes, IConnection connection, TimeProvider time, ILogger<OutboxPublisher> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var channel = await connection.CreateChannelAsync(ct);
        var args = new Dictionary<string, object?> { ["x-dead-letter-exchange"] = "orders.dlx" };
        await channel.ExchangeDeclareAsync("orders.dlx", ExchangeType.Fanout, durable: true);
        await channel.QueueDeclareAsync("orders.placed.dlq", durable: true, exclusive: false, autoDelete: false);
        await channel.QueueBindAsync("orders.placed.dlq", "orders.dlx", routingKey: "");
        await channel.QueueDeclareAsync("orders.placed", durable: true, exclusive: false, autoDelete: false, arguments: args);

        while (!ct.IsCancellationRequested)
        {
            using var scope = scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
            var pending = await db.OutboxMessages
                .Where(m => m.SentAt == null)
                .OrderBy(m => m.CreatedAt)
                .Take(100)
                .ToListAsync(ct);

            foreach (var message in pending)
            {
                var body = Encoding.UTF8.GetBytes(message.Payload);
                var props = new BasicProperties { Persistent = true };
                await channel.BasicPublishAsync(exchange: "", routingKey: "orders.placed",
                    basicProperties: props, body: body);
                message.SentAt = time.GetUtcNow().UtcDateTime;
            }
            await db.SaveChangesAsync(ct); // marks the rows sent, after the publish

            if (pending.Count == 0)
                await Task.Delay(TimeSpan.FromSeconds(5), ct);
        }
    }
}

// In Program.cs:
builder.Services.AddHostedService<OutboxPublisher>();
```

- `SentAt == null` means unsent. The publisher marks a row sent only after the publish, so a crash before the mark means the row is published again — that is why the consumer must be idempotent.
- Durable queue, persistent message: both survive a restart.

The consumer reads the queue, checks the order was not already emailed, sends the email once, then acks. The check is the idempotency: a redelivery finds the order Id already in the sent table and skips the email.

```csharp
// Same rule as the publisher: a singleton service takes a scope factory,
// not a scoped DbContext.
public sealed class OrderPlacedConsumer(IConnection connection, IServiceScopeFactory scopes, TimeProvider time, ILogger<OrderPlacedConsumer> logger)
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

    // Idempotency: I check the sent table first, and I record the send
    // in the same step, so a redelivery of the same order Id sends nothing.
    private async Task SendConfirmationEmailAsync(Guid orderId, CancellationToken ct)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
        if (await db.SentEmails.AnyAsync(s => s.OrderId == orderId, ct))
            return; // already sent — a duplicate delivery, not a new order

        await SendEmailAsync(orderId, ct); // the real email call
        db.SentEmails.Add(new SentEmail { OrderId = orderId, SentAt = time.GetUtcNow().UtcDateTime });
        await db.SaveChangesAsync(ct);
    }

    private Task SendEmailAsync(Guid orderId, CancellationToken ct)
        => Task.CompletedTask; // demo only: I log the send instead of calling a real mail service

    private sealed record OrderPlaced(Guid OrderId);
}

// In ShopDbContext:
public DbSet<SentEmail> SentEmails => Set<SentEmail>();

public sealed class SentEmail
{
    public Guid OrderId { get; set; } // key: one row per order, so the check above is exact
    public DateTime SentAt { get; set; }
}
```

- `autoAck: false`: the consumer acks by hand, after the work.

> 💡 **Why this matters:** without the outbox, a crash between saving and publishing loses the email forever. With it, the message is in the database before the request answers, and the publisher retries it after any crash.

## What can go wrong

- **Handled twice.** A crash after the work but before the ack means a redelivery — two emails without the sent-table check.
- **Outbox missing.** The order is saved but the message is never sent. I alert on outbox rows older than a minute — an old unsent row means the publisher is dead.
- **Poison message.** A message that always fails blocks the queue — I nack it once, with `requeue: false`, and it goes to the dead-letter exchange at once. There is no retry count in this code: the first failure is already the dead letter.

## When to use it

| Situation | My call |
|---|---|
| One worker, soon: an email | RabbitMQ. |
| Many readers, forever: all order events | Kafka — see note 08. |
| The user waits | A direct call. |
| A small team, one server | A database outbox table. |

## Try it

1. I start RabbitMQ locally and watch queue depth in the management UI.
2. I save an order and its outbox row together, then kill the API before the publisher runs. The email must still go out after I restart.
3. I start a second worker, then kill the first worker mid-task; the second worker must get the message.
4. I send the same message twice: the sent-table check means only one email.

> 📌 **Remember:** a message carries an Id, not a full object — and I ack only after the work is done.

## Exit checklist

- [ ] The order and the outbox row save in one transaction.
- [ ] Queue durable, message persistent.
- [ ] The consumer is idempotent, with a dead-letter exchange.
- [ ] The worker acks after the work.

---

← Previous: [gRPC Advanced](10-grpc-advanced.md) | [Next: Messaging: Kafka →](08-messaging-kafka.md) | [↑ Appendix contents](../README.md)

Official docs: [RabbitMQ .NET client — rabbitmq.com](https://www.rabbitmq.com/client-libraries/dotnet)

Task: [task3.md](../tasks/task3.md)
