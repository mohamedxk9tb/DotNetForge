# Store API — Level 3 Project

A small Minimal API store built with EF Core and SQLite. It puts all seven Level 3 notes together: SQL through LINQ, migrations, relationships, good queries, transactions, and pagination.

## What It Does

- Products with categories (one category has many products).
- `GET /products` with pagination, search, and category filtering.
- `GET /products/{id}` for one product.
- `POST /products` to create a product.
- `POST /products/{id}/purchase` to buy a product: it creates an order and reduces stock with a conditional update, so two buyers cannot sell the same last item twice. The order keeps a price snapshot (`UnitPrice` and `ProductName`) from the moment of purchase.
- Seed data on first run: 3 categories and 8 products.

## Tests

I test this project with xUnit in `tests/DotNetForge.Tests/` (from the repo root):

```bash
dotnet test
```

The tests run the real API in memory against a throwaway SQLite file: a product with a negative price gets `400`, a missing product gets `404`, creating a product returns the real category name, and a purchase reduces the stock and keeps the price snapshot on the order. I never claim a green run until I run that command.

## How to Run

You need the .NET 10 SDK.

```bash
cd 03-EF-Core-Data/projects/store-api
dotnet run
```

The API starts on `http://localhost:5000` (check the terminal for the exact port). The database file `store.db` is created next to the project on first run.

Try it with `curl`:

```bash
curl "http://localhost:5000/products?page=1&pageSize=5"
curl "http://localhost:5000/products?search=phone"
curl "http://localhost:5000/products?categoryId=1"
curl http://localhost:5000/products/1
curl -X POST http://localhost:5000/products \
  -H "Content-Type: application/json" \
  -d '{"name":"Headphones","price":59.99,"stock":30,"categoryId":1}'
curl -X POST http://localhost:5000/products/1/purchase \
  -H "Content-Type: application/json" \
  -d '{"quantity":2}'
```

## Migrations

An `InitialCreate` migration ships in `Migrations/`, so the first `dotnet run` creates the database and seeds it. The project applies migrations on startup in development (`MigrateAsync` in `Program.cs`). A second, hand-written migration ships too: `20260102000000_AddOrderPriceSnapshotAndConstraints` adds the order price snapshot, the `CHECK` constraints, the unique category-name index, the product-name search index, and the `Restrict` delete rule for orders. I wrote it by hand with explicit `Up`/`Down` methods; the next generated migration (`dotnet ef migrations add ...`) regenerates the model snapshot from the model.

```bash
dotnet ef migrations add <MigrationName>
dotnet ef database update
```

To see the SQL a migration will run, without running it:

```bash
dotnet ef migrations script
```

To roll back the last migration on a dev database:

```bash
dotnet ef database update <PreviousMigrationName>
dotnet ef migrations remove
```

## Endpoints

| Method | Endpoint | What it does |
|---|---|---|
| `GET` | `/` | Health check: API name and version |
| `GET` | `/products?page=&pageSize=&search=&categoryId=` | Paged, filtered product list with total count |
| `GET` | `/products/{id}` | One product, or 404 |
| `POST` | `/products` | Create a product; validates name, price, stock, and category |
| `POST` | `/products/{id}/purchase` | Buy a quantity: conditional stock update + order with a price snapshot, in one transaction |

`page` defaults to 1 and `pageSize` to 20. `pageSize` is capped at 50, so no request can load the whole table.

## Files

| File | What it is |
|---|---|
| `Program.cs` | App setup, SQLite registration, and all endpoints |
| `Product.cs` | `Product`, `Category`, and `Order` models (the order keeps a `UnitPrice` and `ProductName` snapshot) |
| `Pricing.cs` | Pure price math (line total, 10% discount at 200+) — covered by unit tests |
| `StoreDbContext.cs` | `DbSet`s, the relationship rules, and the constraints (checks, unique name, search index) |
| `SeedData.cs` | Seed data: runs once, only when the database is empty, in one transaction |
| `Migrations/20260102000000_AddOrderPriceSnapshotAndConstraints.cs` | Hand-written migration: price snapshot, checks, indexes, `Restrict` for orders |

## 4 Decisions I Made

### 1. Read-only lists use `Select` into a DTO, not entities

The list endpoint projects only `Id`, `Name`, `Price`, `Stock`, and the category name, with `AsNoTracking()`. This is the N+1 fix from Note 04: one query, only the columns the client needs, no tracking, no JSON loop, and no leaked fields. `Include` would load full tracked entities for a page that never edits them. If a future endpoint needs to edit a product, it will load the entity with `FindAsync` instead.

### 2. A purchase is a conditional update, not just one save

`POST /products/{id}/purchase` reduces the stock with `ExecuteUpdateAsync` and a `WHERE Stock >= quantity` condition, and I check how many rows changed. Two buyers of the last item cannot both pass: the second update changes zero rows and gets "Not enough stock." instead of selling stock that does not exist. The stock update and the order insert run in one explicit transaction, so there is no state where the order exists but the stock was never reduced. No external call (such as a payment API) would ever go inside it.

### 3. Deleting a category is blocked while it has products

The relationship in `StoreDbContext` uses `OnDelete(DeleteBehavior.Restrict)`. Deleting a category with products fails instead of silently deleting the products with it. This is a data safety rule, not a convenience: a delete that wipes 40 products must be a deliberate, reviewed action, never a side effect of cleaning up a category name. The same rule applies to orders: deleting a product that has orders is blocked, so an order is never erased as a side effect.

### 4. An order keeps a price snapshot, and the database enforces the rules

The order copies `UnitPrice` and `ProductName` from the product at purchase time, so a later price change never rewrites what the customer paid. The database backs this up with `CHECK` constraints (`Price >= 0`, `Stock >= 0`, `Quantity >= 0`), a unique index on `Category.Name`, and a `NOCASE` index on `Product.Name` for the search endpoint. Two notes on SQLite: `decimal(18, 2)` is stored as `TEXT`, so the precision is a promise in my code, not in the database; and a `DateTime` loses its `Kind` on read-back, so I always store UTC and treat a value read back as UTC.

## Switching to SQL Server

The project uses SQLite so it runs anywhere with no server. To switch to SQL Server:

1. Install the provider: `dotnet add package Microsoft.EntityFrameworkCore.SqlServer`.
2. In `Program.cs`, replace `options.UseSqlite("Data Source=store.db")` with `options.UseSqlServer("Server=localhost;Database=StoreDb;Trusted_Connection=True;TrustServerCertificate=True")`.
3. Delete the old SQLite migrations only if this is still a local learning project whose migrations never ran anywhere shared, run `dotnet ef migrations add InitialCreate`, then `dotnet ef database update`. I never delete a migration that already ran on another machine, in test, or in production.

The models, queries, and transactions do not change. Only the provider and the connection string change. Keep the connection string in configuration (`appsettings.json` or an environment variable) in a real app, never hard-coded.
