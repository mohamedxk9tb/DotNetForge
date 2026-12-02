# Task 2 - Records and Immutability

Matches note 02: Records and Immutability.

## Goal

Build a small order tracker where an order status can only change by creating a new version. The old version must stay unchanged so you can see the full history.

## What to build

A console app with an `Order` record and a list that stores every version.

- `Order` has `Id`, `CustomerName`, `Total`, and `Status` (an `OrderStatus` enum: `Created`, `Paid`, `Shipped`, `Cancelled`).
- The app creates an order with status `OrderStatus.Created`.
- It creates a new version with status `OrderStatus.Paid` using `with`.
- It creates a new version with status `OrderStatus.Shipped` using `with`.
- It prints all three versions. The first must still say `Created`.
- It checks that two orders with the same values are equal with `==`.

## Steps

1. Create a new console project with `dotnet new console -n OrderTracker`.
2. Create the `Order` record and the `OrderStatus` enum. Make the record `sealed`.
3. Create the first order. Add it to a `List<Order>` called `history`.
4. Use `with` to make the paid version. Add it to `history`.
5. Use `with` to make the shipped version from the paid version. Add it to `history`.
6. Print every version in `history` with its status.
7. Create a second order with the same values as the first and print the result of `==`.

## Acceptance criteria

- [ ] The first version still says `Created` after the later versions are made.
- [ ] All changes use `with`. No property is set after creation.
- [ ] The record is `sealed`.
- [ ] Two records with the same values are equal with `==`.
- [ ] The history list has three versions, in order.

## My review checklist

- [ ] Is this data or changing state? If it is data, a record is the right choice.
- [ ] Is there a mutable collection inside the record? If yes, replace it with a read-only list.
- [ ] Is `with` used for every change, with no cast or workaround?
- [ ] Is the record `sealed` unless there is a real reason to inherit?
- [ ] Can a reader follow the history by reading the code, without guessing who changed what?
