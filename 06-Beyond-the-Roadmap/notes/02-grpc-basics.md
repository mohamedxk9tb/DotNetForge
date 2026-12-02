# 02 — gRPC Basics

**TL;DR:** gRPC is a fast way for two services I own to talk to each other, using a `.proto` contract file and binary messages.
I add a deadline to every call, and I reuse one channel for the whole app lifetime.

## The problem I hit

My shop API needs prices from a pricing service. REST with JSON works, but it is slow and loose: the JSON has no strict contract, a missing field breaks at runtime, and every call pays the cost of text parsing. With 100 calls per request, that cost adds up.

> ⚠️ **Watch out:** a call with no deadline can hang forever. One slow service freezes my whole request chain. I always set a deadline, usually a few seconds.

## How it works

The `.proto` file is the contract. It generates typed clients and servers. I keep messages small and flat, and I never reuse a field number.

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
// Server side: a known product gets its price, an unknown one gets NotFound.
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

// Client side: I register ONE channel in DI and reuse it for the whole app lifetime.
// A new channel per request leaks connections.
builder.Services.AddSingleton(GrpcChannel.ForAddress("https://pricing.internal:5001"));
builder.Services.AddScoped(sp => new PriceService.PriceServiceClient(
    sp.GetRequiredService<GrpcChannel>()));

// The call, with a 2-second deadline. A slow pricing service fails fast.
var client = sp.GetRequiredService<PriceService.PriceServiceClient>();
var deadline = DateTime.UtcNow.AddSeconds(2);
var reply = await client.GetPriceAsync(
    new PriceRequest { ProductId = "keyboard" },
    new CallOptions(deadline: deadline));
var price = reply.PriceCents / 100m; // cents back to dollars, for display only
```

Packages I need, with the commands:

```bash
dotnet add package Grpc.AspNetCore      # server
dotnet add package Grpc.Net.Client      # client
dotnet add package Grpc.Tools           # generates code from the .proto file
```

The walkthrough, in short:

- Field numbers (1, 2, 3) are part of the contract and must never change meaning. I only add new fields with new numbers.
- proto3 has no `decimal` type, so I send money as integer cents (`price_cents`) and convert to dollars only for display.
- I register the channel once in DI and reuse it. A new channel per request leaks connections.
- `CallOptions(deadline: ...)` sets the deadline on the call. Without it, a slow service hangs my caller.
- `RpcException` with `StatusCode.NotFound` is how the server says "unknown product". The client reads the status code, not just the message.

To call the service by hand, I use `grpcurl`. It needs server reflection on in the service (dev only): `AddGrpcReflection()` and `MapGrpcReflectionService()`.

> 💡 **Why this matters:** a wrong field name in gRPC is a build error, not a runtime surprise at 3 AM. The `.proto` file is shared like a real API document.

## What can go wrong

- **No deadline.** A slow service hangs the caller forever. I always set a deadline.
- **Breaking the contract.** Renaming a field or reusing a number breaks old clients with strange errors.

## When to use it

| Situation | My call |
|---|---|
| Two services I own talk to each other a lot | gRPC: fast, strict contract. |
| A public API, or a call from a browser | REST and JSON. Outside clients expect it. |
| The answer can wait | A message queue, not a direct call. |
| A call that happens once a day | REST. The gRPC setup cost is not worth it. |

## Try it

1. I write the `.proto` file and generate the server and client.
2. I return a price for a known product Id, and `NotFound` for an unknown one.
3. I add a 2-second deadline to the call and reuse one channel from DI.
4. I add a new field with a new number (for example `discount_percent = 4`) and check that the old client still works.

> 📌 **Remember:** I never reuse a field number, and I never remove a field. I only add new fields with new numbers.

## Exit checklist

- [ ] Every call has a deadline, and a slow service fails fast.
- [ ] One channel is created and reused for the whole app lifetime.
- [ ] An unknown product returns `NotFound`, not a 500 and not a fixed price.
- [ ] The `.proto` change is backward compatible.

---

← Previous: [SignalR: Real-Time Messages](01-signalr-realtime.md) | [Next: Messaging: RabbitMQ and Kafka →](03-messaging-rabbitmq-kafka.md) | [↑ Appendix contents](../README.md)

Official docs: [gRPC services with ASP.NET Core — Microsoft Learn](https://learn.microsoft.com/en-us/aspnet/core/grpc/)
