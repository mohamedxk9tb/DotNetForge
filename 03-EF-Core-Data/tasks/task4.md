# Task 4 — Find and Fix N+1

Related note: [notes/04-good-queries-n-plus-1.md](../notes/04-good-queries-n-plus-1.md)

## Goal

Create an N+1 problem on purpose, measure it with query logging, then fix it twice: once with `Include` and once with `Select`.

## Steps

1. Seed 50 products across 3 categories in your project.
2. Turn on query logging in development with `options.LogTo(Console.WriteLine)` when you configure the context.
3. Write the bad version first: load all products with `ToListAsync()`, then loop and run one extra query per product with `FindAsync(p.CategoryId)`, and print the category name. Run it and count the queries in the log. Write the count down. Expect 4, not 51: 1 for the products, then 1 per category, because `FindAsync` checks the change tracker first and a category already loaded is never queried again. The count is 51 only if all 50 products have different categories. Note: just reading `p.Category!.Name` in the loop would NOT make N+1 — this repo has no lazy loading, so that read throws a `NullReferenceException` instead of running any query.
4. Fix it with `Include(p => p.Category)`. Run it again and count the queries. Write the count down.
5. Fix it again with `Select` into a `ProductDto` plus `AsNoTracking()`, with no `Include`. Run it and count the queries. Write the count down.
6. Compare the three counts and the SQL of each version. Write a short note: which version is fastest for a read-only list, and why? Keep the note under 10 lines.

## Acceptance Criteria

- [ ] The bad version is written, run, and its query count is recorded (4 with 50 products across 3 categories: 1 for the products, then 1 per category, because `FindAsync` checks the change tracker first. It is 51 only if all 50 products have different categories and none is tracked yet).
- [ ] The `Include` version runs 1 query.
- [ ] The `Select` version runs 1 query and uses `AsNoTracking()`.
- [ ] The SQL of each version was read, not just the C#.
- [ ] The comparison note names the fastest version for a read-only list and gives the reason.

## My Review Checklist

- [ ] Is the query count fixed, not growing with the row count?
- [ ] Does the read-only version use `AsNoTracking()` and a DTO?
- [ ] Is there any loop left that touches a navigation property?
- [ ] Was the fix tested with 50 rows, not 5?
- [ ] If the code later needs to edit the result, is `Include` used instead of `Select`?
