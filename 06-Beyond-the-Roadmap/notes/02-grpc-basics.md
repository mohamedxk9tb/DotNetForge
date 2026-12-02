# 02 — gRPC Basics

gRPC is a fast way for two services to talk to each other, using a contract file and binary messages.

## The real problem

Your shop API needs prices from a pricing service and stock from a warehouse service. REST with JSON works, but it is slow and loose: the JSON has no strict contract, a missing field breaks at runtime, and every call pays the cost of text parsing. With 100 calls per request, that cost adds up. Service-to-service calls need speed and a contract that fails at build time, not at 3 AM.

## Options

**Option A: REST with JSON.** Easy to debug in a browser, every tool supports it, but text is slow and the contract is only a promise in docs.

**Option B: gRPC.** Binary messages, HTTP/2, and a `.proto` contract file that generates typed clients and servers. Fast, strict, and streaming built in. Harder to call from a browser and harder to debug by hand.

**Option C: Message queue.** Good when the answer can wait. Bad when the caller needs the price right now to show the checkout page.

## Trade-offs

Use gRPC when two services you own talk to each other a lot, and speed and a strict contract matter. Do not use it for public APIs. Browsers and outside developers expect REST and JSON. Do not use it for a call that happens once a day. The setup cost is not worth it.

gRPC needs HTTP/2 and a `.proto` file both sides agree on. Changing the contract is a real event: old clients break if you remove a field. You must version fields carefully, never reuse a field number.

## My decision and why

I pick gRPC for internal service-to-service calls and REST for everything public. The `.proto` file is the contract, and it is shared like a real API document. I keep messages small and flat, add deadlines to every call, and never let one slow service block the whole request. If the pricing service is down, the shop should fail fast with a clear error, not hang for 30 seconds.

## Code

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
// Server side
public sealed class PriceGrpcService : PriceService.PriceServiceBase
{
    public override Task<PriceResponse> GetPrice(PriceRequest request, ServerCallContext context)
        => Task.FromResult(new PriceResponse
        {
            ProductId = request.ProductId,
            PriceCents = 1999,
            Currency = "USD"
        });
}

// Client side
var channel = GrpcChannel.ForAddress("https://pricing.internal:5001");
var client = new PriceService.PriceServiceClient(channel);
var reply = await client.GetPriceAsync(new PriceRequest { ProductId = "abc" });
var price = reply.PriceCents / 100m; // cents back to dollars, for display only
Console.WriteLine($"{reply.ProductId}: {price} {reply.Currency}");
```

## Line-by-line walkthrough

- The `.proto` file defines the service and the messages. Field numbers (1, 2, 3) are part of the contract and must never change meaning.
- proto3 has no `decimal` type, so I send money as integer cents (`price_cents`) and convert to dollars only for display. Whole cents can never pick up a floating-point rounding error.
- `PriceServiceBase` is the generated server class. You override one method per RPC.
- `ServerCallContext` carries deadlines and cancellation from the caller.
- `GrpcChannel.ForAddress` opens one long-lived HTTP/2 connection. Reuse the channel, do not create one per call.
- `GetPriceAsync` is the generated typed client. A wrong field name is a build error, not a runtime surprise.

## What can go wrong in production

- **No deadline.** A slow service hangs the caller forever. Always set a deadline, usually a few seconds.
- **Breaking the contract.** Renaming a field or reusing a number breaks old clients with strange errors.
- **HTTP/2 blocked.** Some proxies and load balancers do not support HTTP/2, and gRPC fails with confusing errors.
- **No TLS in production.** gRPC without TLS is fine on your machine, but plain text between services is a security hole.
- **Big messages.** gRPC has a default 4 MB limit. Sending a huge list breaks with a cryptic error. Page the data instead.

## How to debug it

First, check the status code. gRPC errors carry codes like `Unavailable`, `DeadlineExceeded`, and `NotFound` — read the code, not just the message. If the call never reaches the server, check the address, the port, and TLS. If it works locally but not in production, suspect HTTP/2 on the load balancer. Turn on gRPC logging and look at the first error, not the last retry. Test with `grpcurl` when you need to call the service by hand.

## How I review this in a PR

- Is there a deadline on the call? No deadline means a hang is possible.
- Is the `.proto` change backward compatible? A removed or renumbered field is a breaking change.
- Is the channel reused? A new channel per request leaks connections.
- Is the error handled? `RpcException` with `Unavailable` should be a retry or a clear error, not a 500 with a stack trace.
- Does this call need to be gRPC at all? A rare call to a public API should stay REST.
- Is the message small? A list of 10,000 items belongs in pages, not one reply.

## Common mistakes

1. **No deadline or timeout.** One slow service freezes the whole request chain.
2. **Breaking field numbers.** Never reuse a number. Only add new fields with new numbers.
3. **Creating a channel per call.** Channels are expensive. Create once, reuse everywhere.
4. **Using gRPC for a public API.** Outside clients expect REST and JSON, not a `.proto` file.
5. **Returning huge messages.** Page large results, or the 4 MB limit will bite you.

---

← Previous: [SignalR: Real-Time Messages](01-signalr-realtime.md) | [Next: Messaging: RabbitMQ and Kafka →](03-messaging-rabbitmq-kafka.md) | [↑ Appendix contents](../README.md)
