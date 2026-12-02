# Tests

I run the tests with:

```bash
dotnet test
```

from the repo root, or from this folder. Last run here on 2 December 2026: `dotnet build DotNetForge.sln` passed with 0 warnings and 0 errors, and the 9 xUnit tests passed 9/9 through the xUnit console runner (in-process). `dotnet test` (VSTest) still needs verification on a normal machine — its loopback traffic is redirected to the proxy in the assistant sandbox, so I do not claim a VSTest run yet.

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
