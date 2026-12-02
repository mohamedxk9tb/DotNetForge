# Task 2 — gRPC: A Pricing Service

Related note: [notes/02-grpc-basics.md](../notes/02-grpc-basics.md)

## Goal

Build a small pricing service with gRPC and call it from a shop API. The shop asks for a price by product Id and gets a typed answer. By the end, every call has a deadline, the contract lives in a `.proto` file, and a slow pricing service fails fast instead of hanging the shop.

## Steps

1. Read `notes/02-grpc-basics.md`.
2. Create a gRPC service project for pricing, with a `.proto` file that defines `PriceService`, `PriceRequest`, and `PriceResponse`. Add the packages the note names:

```bash
dotnet add package Grpc.AspNetCore      # server
dotnet add package Grpc.Net.Client      # client
dotnet add package Grpc.Tools           # generates code from the .proto file
```

The `.proto` file generates no code until the project lists it. Add this item to the server `.csproj`, and the same item with `GrpcServices="Client"` to the shop API `.csproj`:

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

Without the item, the `PriceService` types do not exist and the build fails.
3. Implement `GetPrice` on the server. Return a fixed price for a known product Id, and a `NotFound` error for an unknown one.
4. Create a shop API project that references the same `.proto` file and calls the pricing service with a generated client.
5. Add a deadline of 2 seconds to the call. If the pricing service is slow, the shop must return a clear error fast.
6. Reuse one `GrpcChannel` for the whole app lifetime. Do not create a channel per request.
7. Read `notes/10-grpc-advanced.md`, then add a new field to `PriceResponse`, for example `discount_percent` with a new field number. (`currency` already exists in the note's example, so it is not a new field.) Check that the old client still works.
8. Test the service by hand with a small console client. Create a console project, add the same `.csproj` `<Protobuf>` item with `GrpcServices="Client"`, add the `Grpc.Net.Client` and `Grpc.Tools` packages, and run this:

```csharp
using Grpc.Net.Client;
using Pricing;

var time = TimeProvider.System; // the real clock — never DateTime.UtcNow, see note 02
using var channel = GrpcChannel.ForAddress("https://localhost:5001");
var client = new PriceService.PriceServiceClient(channel);

// A known product returns a price; an unknown one returns NotFound.
var reply = await client.GetPriceAsync(
    new PriceRequest { ProductId = "keyboard" },
    deadline: time.GetUtcNow().AddSeconds(2).UtcDateTime);
Console.WriteLine($"Price: {reply.PriceCents / 100m} {reply.Currency}");

try
{
    await client.GetPriceAsync(
        new PriceRequest { ProductId = "unknown" },
        deadline: time.GetUtcNow().AddSeconds(2).UtcDateTime);
}
catch (Grpc.Core.RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.NotFound)
{
    Console.WriteLine("Unknown product: NotFound, as expected.");
}
```

9. Run `dotnet build` on both projects and fix every error.

## Acceptance criteria

- [ ] The `.proto` file defines the service and both messages.
- [ ] The shop gets a price for a known product Id.
- [ ] An unknown product Id returns a `NotFound` gRPC error, not a 500.
- [ ] Every call has a 2-second deadline, and a slow service fails fast.
- [ ] One channel is created and reused for the whole app lifetime.
- [ ] Adding a new field with a new number does not break the old client.
- [ ] `dotnet build` succeeds on both projects.

## My review checklist

- [ ] Is there a deadline on every call? A call without one can hang the request.
- [ ] Is the `.proto` change backward compatible? No field was removed or renumbered.
- [ ] Is the channel reused? A new channel per request leaks connections.
- [ ] Are gRPC errors handled? `Unavailable` should be a retry or a clear error, not a raw stack trace.
- [ ] Does this call need gRPC at all? Would REST be simpler here?
- [ ] Is the message small? No huge lists in one reply.
