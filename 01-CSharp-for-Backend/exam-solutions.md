# Level 1 Exam - Solutions

## Q1. B

`string?` means the value can be null. `string` without `?` means it must have a value. The compiler warns you when you use a `string?` without a null check.

## Q2. B

`with` creates a new record. The old record does not change. That is the point of immutability: a change makes a new version instead of changing shared data.

## Q3. B

A LINQ query does nothing until you use its result. `ToList()`, `foreach`, `Count()`, or `First()` runs it. If the source list changes before you use the query, the result changes too.

## Q4. B

An async method that returns a value must return `Task<T>`. Here the value is an `int`, so the return type is `Task<int>`. `async void` cannot be awaited and its exceptions crash the process.

## Q5. `0`

`code` is null, so `code?.Length` is null instead of crashing. `?? 0` turns that null into `0`. The line prints `0`.

## Q6. It prints `20`, `30`, `40`

The query is lazy. It does not run when it is created. It runs inside the `foreach`, after `40` was added. So the result includes `40`. If you had called `ToList()` before adding `40`, the result would be `20` and `30` only.

## Q7. `Small`, `Medium`, `Large`

`50` matches `_` because it is not over 100. `200` matches `> 100`. `600` matches `> 500`. The arms are checked from top to bottom, so the most specific arm must come first.

## Q8. Senior fix

Mark the email as `string?` in the model, because the business says it is optional. Then handle the null case where it matters: use a default, skip the email step, or return a clear message. Adding `?.` at the crash line hides the bug. It stops the crash but does not answer the real question: what should happen when the email is missing? The fix must decide that, and the type must say the value can be null so the next developer sees it too.

## Q9. Gain and risk

The senior gains short code that reads like the business question: filter paid orders, group by customer, sum, sort. A reader sees the intent in one line instead of tracing three loops. The risk is lazy evaluation: the query runs again each time it is used, and it runs only when it is used. The senior calls `ToList()` once, at the end, after the filter, so the result is computed once and the data is not loaded before it is filtered.

## Q10. Faster, and the risk

Run both calls at the same time with `Task.WhenAll`. Start the payment task and the shipping task without awaiting them, then await both together. The request takes about as long as the slower call, not the sum of both. The risk is overload: if you start too many parallel calls, you can hit the payment or shipping service too hard, or use too many connections. Limit the number of parallel calls, and handle the case where one call fails while the other succeeds.
