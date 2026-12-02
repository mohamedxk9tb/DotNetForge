# Medium Problems - Level 1

Solve each problem in a small console app. These need two or three topics together. Write the code, run it, and check the output by hand.

## 1. Sales report with a missing customer

A shop has a list of orders. Each order has a customer name, a total, and a paid flag. One order has a null customer name because the data is old.

Goal: build a report of total paid sales per customer, sorted from largest to smallest. Skip orders with a null customer name. Do not crash. Print each customer and total.

Input: at least 8 orders, mixed paid and unpaid, one with a null customer.
Output: one line per customer, for example `Sara: 350`, sorted largest first.

Hints: filter with `Where` before you group. Use `o.Customer is not null` in the filter. Group with `GroupBy`, sum with `Sum`, sort with `OrderByDescending`.

## 2. Order history that cannot be changed

An order moves through statuses: `Created`, `Paid`, `Shipped`. A bug in the old code changed old versions by accident.

Goal: store every version of one order in a list. Each status change must create a new record with `with`, moving `Status` through the `OrderStatus` enum (`Created`, `Paid`, `Shipped`). Print all versions. Prove the first version still says `Created` after all changes.

Input: one order, total 150.
Output: three lines, one per version, with the status of each.

Hints: use a `sealed record`. Keep the history in a `List<Order>`. Never set a property after creation.

## 3. Checkout with a timeout

A checkout calls a payment service and a stock service. Each call takes 1 second. The payment service sometimes hangs.

Goal: run both calls at the same time. Cancel the whole checkout if it takes more than 2 seconds. Print a clear message when it is cancelled. Print success when both calls finish in time. To make the timeout reachable, make the payment call take 5 seconds (a hang), while the stock call takes 1 second — with both calls at 1 second and a 2 second timeout, cancellation could never happen.

Input: order id 1, timeout 2 seconds, payment call delayed 5 seconds.
Output: `Checkout done` on success, or `Checkout cancelled` on timeout.

Hints: use a `CancellationTokenSource` with a timeout. Pass the token to both calls. Catch `OperationCanceledException`. Start both tasks before you await them.

Acceptance: run it twice — once with both calls at 1 second (I must see `Checkout done`), and once with the payment call at 5 seconds (I must see `Checkout cancelled`, not a hang and not a success).

## 4. Payment errors, three kinds

A payment method can fail in three ways: bad input (a negative amount), a business failure (amount over 1000), and an unknown error.

Goal: write a method `Pay(decimal amount)` that throws `ArgumentOutOfRangeException` for a negative amount and a custom `PaymentFailedException` for an amount over 1000. Add a fourth input that produces a genuinely unexpected error: amount `777` makes `Pay` throw `InvalidOperationException` (the payment gateway is down). Write a caller that catches each case separately — out of range, payment failed, unexpected — and prints a different message for each. Do not use one general catch for all three kinds.

Input: `-10`, `500`, `1500`, `777`.
Output: a bad input message, a success message, a payment failed message, and an unexpected error message.

Hints: create the custom exception as a `sealed` class. Order the catch blocks from specific to general: `ArgumentOutOfRangeException` before `ArgumentException`, then `PaymentFailedException`, then `Exception`. The third kind of failure must come from a real fourth path in the code — I cannot catch an error that no input can produce.

## 5. Describe any order, any value

An admin tool must describe an order in one line. The order can be cancelled, paid and large, paid and small, shipped, free and unpaid, or in any other state.

Goal: write a switch expression that returns a different message for each case. A large paid order is a paid order with a total over 500. A free unpaid order has total 0 and `IsPaid` false. Add a second method that takes an `object?` and returns `Negative number`, `Number`, `Empty text`, `Text`, `No value`, or `Unknown type`.

Input: at least 6 orders that cover every arm, plus values `10`, `-5`, `"Hi"`, `""`, `null`, and `2.5`.
Output: one correct line per order and per value.

Hints: use property patterns and a relational pattern (`> 500`). Put the large paid arm before the normal paid arm. Put the `null` arm before the `_` arm.
