# 10 — gRPC Advanced: Money, Nullability, and Field Numbers

## TL;DR

proto3 has no decimal and no null, and a field number is part of the contract forever.
I send money as cents or as a `Money` message, I use `optional` or a wrapper only where "not set" means something, and I never reuse a field number.

## The problem I hit

My prices worked until I needed a fraction of a cent, a discount that can be "no discount", and a new field on an old client. Proto3 gives me none of those for free: it has no decimal type, an unset field reads as zero, and a reused field number silently means two different things to two clients.

> ⚠️ **Watch out:** a field number is a promise. An old client still sends the old number with the old meaning. Reusing it corrupts both sides silently.

## How it works

### Money: proto3 has no decimal

I send money as integer cents, converting to dollars only for display. For fractions of a cent I use `Money` with units and nanos — never `float` or `double`, because binary floating point cannot hold 19.99 exactly.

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

A plain proto3 field has no presence: unset `int32` reads as `0`, unset `string` as `""`. When "not set" differs from zero — a discount of 0% is not the same as no discount — I use `optional` or a wrapper type.

```proto
import "google/protobuf/wrappers.proto";

message Product {
  string id = 1;
  optional int32 discount_percent = 2; // check HasDiscountPercent
  google.protobuf.StringValue nickname = 3; // a real null
}
```

`optional` gives presence tracking (`HasDiscountPercent`); wrappers map to nullable C# types (`int?`, `string?`). I use them only where null means something — everywhere else, plain fields keep the contract small.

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

> 💡 **Why this matters:** money in a float loses cents silently, a zero that meant "not set" gives a wrong discount, and a reused field number breaks old clients without any error.

## What can go wrong

- **Money in a float.** 19.99 becomes 19.989999 and the totals drift.
- **Treating 0 as "not set".** An unset field reads as 0.
- **Reusing a field number.** Old and new clients disagree on what the field means.
- **Wrappers everywhere.** Every field nullable makes the contract noisy and the code full of null checks.

## When to use it

| Situation | My call |
|---|---|
| Whole dollars and cents only | Integer cents. |
| Fractions of a cent | `Money` with units and nanos. |
| "Not set" differs from zero | `optional` or a wrapper, only for that field. |
| A field is deleted | `reserved`, never reuse. |

## Try it

1. I convert 19.99m to `Money` and back, and check the round trip is exact.
2. I add a field with a fresh number to `PriceResponse`; the old client still works.
3. I add `optional int32 discount_percent` and check `HasDiscountPercent` is false when the server leaves it unset.
4. I delete a field, mark it `reserved`, and confirm the old client still works.

> 📌 **Remember:** I never reuse a field number — a deleted one stays reserved.

## Exit checklist

- [ ] Money uses `Money` or cents, never float.
- [ ] A deleted field number stays reserved.
- [ ] The `.proto` change is backward compatible.
- [ ] `optional` or a wrapper is used only where "not set" differs from zero.

---

← Previous: [gRPC Basics](02-grpc-basics.md) | [Next: Messaging: RabbitMQ and the Outbox →](03-messaging-rabbitmq-outbox.md) | [↑ Appendix contents](../README.md)

Official docs: [gRPC services with ASP.NET Core — Microsoft Learn](https://learn.microsoft.com/en-us/aspnet/core/grpc/)

Task: [task2.md](../tasks/task2.md)
