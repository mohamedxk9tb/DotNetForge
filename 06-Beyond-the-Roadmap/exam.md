# Level 6 Exam — Beyond the Roadmap

Answer all 10 questions. Multiple choice: pick one answer. Code reading: read the code, then answer. Design questions: explain your decision and the trade-off. Read the note for each topic first — the exam covers notes 01 to 07.

## Multiple Choice

### Q1. A client connects to your SignalR hub and calls `JoinOrderGroup("order-42")`. What must the hub do first?

A. Add the connection to the group at once — the client asked for it.
B. Check that the caller is logged in and owns order 42, then add the connection to the group.
C. Send the full order to `Clients.All` so every tab sees it.
D. Store the order in the hub, so the message survives a restart.

### Q2. In gRPC, what does a `.proto` field number mean?

A. Nothing — it is only a comment for humans.
B. It is part of the contract. You must never change what a number means, and you only add new fields with new numbers.
C. It is the order the fields show up on screen.
D. It is the version of the service — you bump it on every deploy.

### Q3. A RabbitMQ consumer reads a message, sends the email, then acks. The worker crashes after the email but before the ack. What happens, and what must your code handle?

A. Nothing happens — the message is gone, and the email is sent once.
B. RabbitMQ gives the message to another worker, so the email may be sent twice. Your consumer must be idempotent.
C. The queue deletes itself, and you must rebuild it by hand.
D. The message goes to the dead-letter queue at once, and the email is never sent.

### Q4. You deploy an API to Azure App Service on the Free (F1) tier and want a staging slot. What is true?

A. It works — every tier has slots.
B. It is impossible. Deployment Slots start at the Standard tier. You need Standard (S1) or higher for a staging slot.
C. It works if you name the slot `staging`.
D. Slots exist on Free, but only for one deploy a day.

### Q5. A Testcontainers test saves an order and reads it back. The test uses the in-memory EF Core provider instead of a SQL Server container. What is wrong?

A. Nothing — the in-memory provider is the same as SQL Server.
B. The in-memory provider accepts queries the real database rejects, so the test gives false confidence. Use a real SQL Server container.
C. The test will be too slow to run.
D. The test cannot use `IClassFixture` with the in-memory provider.

## Code Reading

### Q6. Read this code. What is the bug, and what breaks first?

```csharp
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

### Q7. Read this code. What is wrong with the health check and the fail-fast check?

```csharp
var app = builder.Build();
app.MapHealthChecks("/health");
if (!await db.Database.CanConnectAsync())
    throw new InvalidOperationException("Cannot reach the database.");
app.Run();
```

### Q8. Read this code. What happens when the order Id does not exist, and why is that a problem?

```csharp
public static List<string> GetNamesFast(
    List<int> ids, Func<List<int>, Dictionary<int, string>> loadMany)
{
    var byId = loadMany(ids);
    return ids.Select(id => byId[id]).ToList();
}
```

## Design / Trade-off

### Q9. Your shop API saves an order, then publishes an `OrderPlaced` message to RabbitMQ so a worker sends the confirmation email. The process crashes between saving the order and publishing the message. The order exists, but no email is ever sent, and nothing in your logs shows the loss. Explain the fix, in order: what do you change in the database, what do you change in the publisher, and how do you know the fix works?

### Q10. A user reports: "I was logged out for no reason, twice this week." Your app uses refresh token rotation with reuse detection. List the three things you check first, in order, and for each one say what you would see if that was the cause — and what your fix would be.
