# Task 2 — gRPC: A Pricing Service

Related note: `notes/02-grpc-basics.md`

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
3. Implement `GetPrice` on the server. Return a fixed price for a known product Id, and a `NotFound` error for an unknown one.
4. Create a shop API project that references the same `.proto` file and calls the pricing service with a generated client.
5. Add a deadline of 2 seconds to the call. If the pricing service is slow, the shop must return a clear error fast.
6. Reuse one `GrpcChannel` for the whole app lifetime. Do not create a channel per request.
7. Add a new field to `PriceResponse`, for example `discount_percent` with a new field number. (`currency` already exists in the note's example, so it is not a new field.) Check that the old client still works.
8. Test the service by hand with `grpcurl`, or with a small console client.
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
