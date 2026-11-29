# Task 3 - LINQ and Collections

Matches note 03: LINQ and Collections.

## Goal

Build a small sales report that answers a real question in one LINQ chain: total paid sales per customer, sorted from largest to smallest.

## What to build

A console app with a list of at least 8 orders and a report.

- Each order has `Id`, `Customer`, `Total`, and `IsPaid`.
- The report shows only paid orders.
- The report groups by customer and sums the total per customer.
- The report sorts from the largest total to the smallest.
- The app also prints: the largest single paid order, and whether any order is unpaid.

## Steps

1. Create a new console project with `dotnet new console -n SalesReport`.
2. Create the `Order` record and a list with at least 8 orders. Mix paid and unpaid orders. Use at least 3 customers.
3. Write one LINQ chain: `Where`, `GroupBy`, `Select`, `OrderByDescending`, `ToList`.
4. Print each row as `Customer: Total`.
5. Use `OrderByDescending` and `FirstOrDefault` to find the largest paid order. Handle the null case.
6. Use `Any` to check for unpaid orders. Do not use `Count() > 0`.

## Acceptance criteria

- [ ] The report shows only paid orders.
- [ ] Totals per customer are correct. Check them by hand.
- [ ] The rows are sorted from largest to smallest.
- [ ] The largest paid order is correct, and a null result is handled.
- [ ] `Any` is used for the unpaid check.
- [ ] `ToList()` is called once, at the end of the chain, after the filter.

## Senior review checklist

- [ ] Does the chain read like the business question?
- [ ] Is `ToList()` in the right place, after the filter?
- [ ] Is there a `First()` that could throw when nothing matches? Use `FirstOrDefault` with a null check.
- [ ] Is the query run inside a loop? If yes, move it outside.
- [ ] Is `Count()` used to check if a list is empty? Use `Any()` instead.
