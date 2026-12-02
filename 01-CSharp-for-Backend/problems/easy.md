# Easy Problems - Level 1

Solve each problem in a small console app. Write the code, run it, and check the output by hand.

## 1. Safe greeting

A shop app greets a customer by name. The name can be missing in the database.

Goal: write a method `Greet(string? name)` that prints `Hello, Sara` when the name is `Sara`, and prints `Hello, guest` when the name is null or empty. Do not crash on null.

Input: `"Sara"`, `null`, `""`.
Output: `Hello, Sara`, `Hello, guest`, `Hello, guest`.

Hints: use `??` or `string.IsNullOrEmpty`. Do not use `!`.

## 2. Discount copy

An order has a total of 200 and status `Created`. A second order must be the same order, but paid.

Goal: create the first order as a record, then create a second order with `with` and status `OrderStatus.Paid`. Print both statuses. The first must still say `Created`.

Input: total 200, status `OrderStatus.Created`.
Output: first status `Created`, second status `Paid`.

Hints: use a `record` with `Id`, `Total`, and `Status`, where `Status` is an `OrderStatus` enum (`Created`, `Paid`, `Shipped`, `Cancelled`). Use `with`, not a setter.

## 3. Paid orders only

A list has 6 orders. Some are paid, some are not. Each order has a customer name and a total.

Goal: print the names and totals of paid orders only, sorted by total from largest to smallest.

Input: a list of 6 orders with mixed `IsPaid` values.
Output: paid orders only, sorted largest first.

Hints: use `Where` and `OrderByDescending`. Call `ToList()` once at the end.

## 4. Two slow calls

Two fake services each take 1 second. One loads a user. One loads the user's last order.

Goal: load both at the same time and print both results. The total time should be about 1 second, not 2.

Input: user id 1.
Output: user name and last order, printed after about 1 second.

Hints: start both tasks first, then `await Task.WhenAll`. Use `Task.Delay` to fake the slow calls.

## 5. Safe number

A user types a price into a text box. The text can be wrong, like `"abc"`.

Goal: write a method that returns the price as a decimal when the text is valid, and returns 0 when the text is not valid. Do not throw for bad input.

Input: `"120"`, `"abc"`, `"-5"`.
Output: `120`, `0`, `0`.

Hints: use `decimal.TryParse` and a check for a negative value. No try block is needed.
