# Tests

I run the tests with:

```bash
dotnet test
```

from the repo root, or from this folder. Last run here on 3 December 2026: `dotnet build DotNetForge.sln` passed with 0 warnings and 0 errors, and the 34 xUnit tests passed 34/34 through the xUnit console runner (in-process, 7.159s). `dotnet test` (VSTest) still needs verification on a normal machine — its loopback traffic is redirected to the proxy in the assistant sandbox, so I do not claim a VSTest run yet.

## What is covered

- `StoreApiTests` — integration tests on the Level 3 store-api, run
  in memory with `WebApplicationFactory` against a throwaway SQLite
  file: a product with a negative price gets `400`, a missing product
  gets `404`, creating a product returns the real category name, the
  list returns a page with a total count, and a purchase reduces the
  stock and keeps the price snapshot on the order.
- `PricingTests` — unit tests for the pure price math in
  `03-EF-Core-Data/projects/store-api/Pricing.cs` (line total and
  the 10% discount at 200 or more).
- `EcommerceApiTests` — integration tests on the Level 5
  ecommerce-api capstone, run in memory with
  `WebApplicationFactory` against a throwaway SQLite file, with
  test JWTs minted from a known test signing key set in the
  factory (the real login is only used by the password tests):
  a non-owner gets `404` on another caller's order (read, list,
  and cancel) while an Admin lists all orders; eight concurrent
  cancels restore the stock exactly once; a wrong password —
  short, long, or empty — gets `401` and the right one logs in;
  and a page far past the end returns an empty page, never a
  wrapped offset, for both products and orders.
