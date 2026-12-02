# 02 — gRPC Basics

## TL;DR

gRPC is a fast way for two services I own to talk, using a `.proto` contract and binary messages.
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

The `.proto` file alone does nothing until I tell the project about it. The server project needs the `GrpcServices="Server"` item, the client project needs `GrpcServices="Client"` — without the item, no code is generated and the `PriceService` types do not exist.

```xml
<!-- Server .csproj -->
<ItemGroup>
  <Protobuf Include="Protos\pricing.proto" GrpcServices="Server" />
</ItemGroup>

<!-- Client (shop API) .csproj -->
<ItemGroup>
  <Protobuf Include="Protos\pricing.proto" GrpcServices="Client" />
</ItemGroup>
```

Packages:

```bash
dotnet add package Grpc.AspNetCore Grpc.Net.Client Grpc.Tools # server, client, codegen
```

The server registers gRPC and maps the service. Without `MapGrpcService`, the service exists but no request ever reaches it.

```csharp
// Server Program.cs
builder.Services.AddGrpc();
builder.Services.AddSingleton(TimeProvider.System);

var app = builder.Build();
app.MapGrpcService<PriceGrpcService>();
app.Run();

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
```

The client registers one channel for the whole app lifetime, and one typed client built from it. The channel is a singleton; the client is scoped, so each request gets the same channel through its own client.

```csharp
// Client (shop API) Program.cs
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(GrpcChannel.ForAddress("https://pricing.internal:5001"));
builder.Services.AddScoped(sp => new PriceService.PriceServiceClient(sp.GetRequiredService<GrpcChannel>()));

// The call, with a 2-second deadline, inside an endpoint.
// sp above is the service provider of that scoped registration —
// it resolves the channel the client needs.
app.MapGet("/price/{id}", async (string id, PriceService.PriceServiceClient client, TimeProvider time) =>
{
    var reply = await client.GetPriceAsync(new PriceRequest { ProductId = id },
        new CallOptions(deadline: time.GetUtcNow().AddSeconds(2).UtcDateTime));
    return Results.Ok(new { price = reply.PriceCents / 100m }); // cents to dollars
});
```

The deadline comes from `TimeProvider`, never from `DateTime.UtcNow` — Level 4, note 07 bans `DateTime.UtcNow` because tests cannot freeze it. `TimeProvider.System` is the real clock; in a test I swap it for a `FakeTimeProvider`.

> 💡 **Why this matters:** a wrong field name is a build error, not a runtime surprise at 3 AM.

## What can go wrong

- **No deadline.** A slow service hangs the caller.
- **No `MapGrpcService`.** The service is registered but unreachable.
- **No `<Protobuf>` item.** No code is generated, so the build fails on missing types.
- **A channel per request.** A new channel per request leaks connections. One channel, reused.
- **Breaking the contract.** Renaming a field or reusing a number breaks old clients — see note 10.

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
4. I stop the pricing service and check that the shop answers fast with a clear error instead of hanging.

> 📌 **Remember:** every call has a deadline, one channel is reused, and the `.proto` file is the contract.

## Exit checklist

- [ ] Every call has a deadline, from `TimeProvider`.
- [ ] One channel, reused.
- [ ] An unknown product returns `NotFound`.
- [ ] The server maps the service with `MapGrpcService`.
- [ ] The `.proto` file is listed in both `.csproj` files.

---

← Previous: [SignalR: Real-Time Messages](01-signalr-realtime.md) | [Next: gRPC Advanced →](10-grpc-advanced.md) | [↑ Appendix contents](../README.md)

Official docs: [gRPC services with ASP.NET Core — Microsoft Learn](https://learn.microsoft.com/en-us/aspnet/core/grpc/)

Task: [task2.md](../tasks/task2.md)
