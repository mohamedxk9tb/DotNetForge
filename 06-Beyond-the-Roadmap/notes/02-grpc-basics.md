# 02 — gRPC Basics

**TL;DR:** gRPC is a fast way for two services I own to talk, using a `.proto` contract and binary messages.
I add a deadline to every call, and I reuse one channel for the whole app lifetime.

## The problem I hit

My shop API needs prices from a pricing service. REST with JSON is slow and loose: no strict contract, and a missing field breaks at runtime.

> ⚠️ **Watch out:** a call with no deadline can hang forever and freeze my whole request chain. I always set a deadline.

## How it works

The `.proto` file is the contract. It generates typed clients and servers.

```proto
syntax = "proto3";
option csharp_namespace = "Pricing";

service PriceService {
  rpc GetPrice (PriceRequest) returns (PriceResponse);
}

message PriceRequest { string product_id = 1; }
message PriceResponse { string product_id = 1; int64 price_cents = 2; string currency = 3; }
```

```csharp
// Server: known product → price, unknown → NotFound.
public sealed class PriceGrpcService : PriceService.PriceServiceBase
{
    public override Task<PriceResponse> GetPrice(PriceRequest request, ServerCallContext context)
    {
        if (request.ProductId != "keyboard")
            throw new RpcException(new Status(StatusCode.NotFound,
                $"Product {request.ProductId} was not found."));
        return Task.FromResult(new PriceResponse
        {
            ProductId = request.ProductId,
            PriceCents = 1999,
            Currency = "USD"
        });
    }
}

// Client: ONE channel in DI, reused.
builder.Services.AddSingleton(GrpcChannel.ForAddress("https://pricing.internal:5001"));
builder.Services.AddScoped(sp => new PriceService.PriceServiceClient(sp.GetRequiredService<GrpcChannel>()));

// The call, with a 2-second deadline.
var client = sp.GetRequiredService<PriceService.PriceServiceClient>();
var reply = await client.GetPriceAsync(new PriceRequest { ProductId = "keyboard" },
    new CallOptions(deadline: DateTime.UtcNow.AddSeconds(2)));
var price = reply.PriceCents / 100m; // cents to dollars
```

Packages:

```bash
dotnet add package Grpc.AspNetCore Grpc.Net.Client Grpc.Tools # server, client, codegen
```

### Money: proto3 has no decimal

I send money as integer cents, converting to dollars only for display. For fractions of a cent I use `Money` with units and nanos — never `float` or `double`.

```proto
message Money { int64 units = 1; int32 nanos = 2; } // 19.99 = 19 units + 990,000,000 nanos
```

```csharp
// Nanos is 0..999,999,999 for a positive price.
public static Money ToMoney(decimal price)
{
    var units = Math.Truncate(price);
    return new() { Units = (long)units, Nanos = (int)((price - units) * 1_000_000_000m) };
}

public static decimal ToDecimal(Money money) => money.Units + money.Nanos / 1_000_000_000m;
```

### Nullability: proto3 cannot tell "not set" from zero

A plain proto3 field has no presence: unset `int32` reads as `0`, unset `string` as `""`. When "not set" differs from zero, I use `optional` or a wrapper type.

```proto
import "google/protobuf/wrappers.proto";

message Product {
  string id = 1;
  optional int32 discount_percent = 2; // check HasDiscountPercent
  google.protobuf.StringValue nickname = 3; // a real null
}
```

`optional` gives presence tracking (`HasDiscountPercent`); wrappers map to nullable C# types (`int?`, `string?`). I use them only where null means something.

### Field numbers: never reuse, keep 1–15 for common fields

Numbers 1–15 take one byte on the wire, so I keep them for fields in every message. I never reuse a deleted number: an old client still sends it. I mark deleted fields as reserved:

```proto
message PriceResponse {
  string product_id = 1;
  int64 price_cents = 2;
  string currency = 3;
  reserved 4;          // deleted
  reserved "old_name";
}
```

Numbers 19000–19999 are reserved by protobuf itself.

> 💡 **Why this matters:** a wrong field name is a build error, not a runtime surprise at 3 AM.

## What can go wrong

- **No deadline.** A slow service hangs the caller.
- **Breaking the contract.** Renaming a field or reusing a number breaks old clients.
- **Treating 0 as "not set".** An unset field reads as 0.

## When to use it

| Situation | My call |
|---|---|
| Two services I own, many calls | gRPC: fast, strict contract. |
| A public API or browser call | REST and JSON. |
| The answer can wait | A message queue. |

## Try it

1. I write the `.proto` file and generate the code.
2. A known Id returns a price; an unknown one returns `NotFound`.
3. I add a 2-second deadline and reuse one channel.
4. I add a field with a fresh number; the old client still works.
5. I convert 19.99m to `Money` and back.

> 📌 **Remember:** I never reuse a field number — a deleted one stays reserved.

## Exit checklist

- [ ] Every call has a deadline.
- [ ] One channel, reused.
- [ ] An unknown product returns `NotFound`.
- [ ] The `.proto` change is backward compatible.
- [ ] Money uses `Money` or cents, never float.
- [ ] A deleted field number stays reserved.

---

← Previous: [SignalR: Real-Time Messages](01-signalr-realtime.md) | [Next: Messaging: RabbitMQ and the Outbox →](03-messaging-rabbitmq-kafka.md) | [↑ Appendix contents](../README.md)

Official docs: [gRPC services with ASP.NET Core — Microsoft Learn](https://learn.microsoft.com/en-us/aspnet/core/grpc/)
