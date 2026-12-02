# Task 6 - Pattern Matching

Matches note 06: Pattern Matching.

## Goal

Replace an if-else chain with a switch expression that describes an order in one clear place. Add a new status and see the compiler point at the switch.

## What to build

A console app with an `Order` record and a `Describe` method.

- `Order` has `Id`, `Total`, `Status`, and `IsPaid`.
- `Describe` is a switch expression that returns a string.
- It handles six arms: `Cancelled`, a large paid order (paid and total over 500), a normal paid order, `Shipped`, a free unpaid order (total 0 and `IsPaid` false), and a created order waiting for payment.
- There is no `_` arm on the enum switch: the compiler must warn me if I add a status and forget an arm.
- The app prints the description for 6 orders, one per arm.
- The app also has a `CheckValue` method that matches on type: int, string, null, and anything else.

## Steps

1. Create a new console project with `dotnet new console -n OrderStatus`.
2. Create the `Order` record.
3. Write `Describe` as a switch expression with property patterns and one relational pattern (`> 500`).
4. Put the large paid order arm before the normal paid order arm.
5. Create 6 orders that cover every arm and print each description.
6. Write `CheckValue` with type patterns and a `null` arm before the `_` arm.
7. Test `CheckValue` with `10`, `-5`, `""`, `"Hi"`, `null`, and `2.5` (which must hit the `Unknown type` arm).

## Acceptance criteria

- [ ] `Describe` is a switch expression, not an if-else chain.
- [ ] The large paid arm comes before the normal paid arm.
- [ ] Every arm is covered by at least one test order — 6 orders for 6 arms.
- [ ] `Describe` has no `_` arm hiding a missing enum case.
- [ ] `CheckValue` handles null before the `_` arm.
- [ ] The output is correct for all test values.

## My review checklist

- [ ] Are the arms ordered from specific to general?
- [ ] Is there a `_` arm on the enum switch hiding a new case? If yes, remove it.
- [ ] Is the same status string typed in many places? Use an enum or a constant.
- [ ] Is each arm short and does it return a value?
- [ ] If a new status is added later, will the compiler or a test catch the missing case?
