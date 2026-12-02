# Store API — Level 3 Project

A small Minimal API store built with EF Core and SQLite. It puts all six Level 3 notes together: SQL through LINQ, migrations, relationships, good queries, transactions, and pagination.

## What It Does

- Products with categories (one category has many products).
- `GET /products` with pagination, search, and category filtering.
- `GET /products/{id}` for one product.
- `POST /products` to create a product.
- `POST /products/{id}/purchase` to buy a product: it creates an order and reduces stock in one atomic save.
- Seed data on first run: 3 categories and 8 products.

## How to Run

You need the .NET 10 SDK.

```bash
cd projects/store-api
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

An `InitialCreate` migration ships in `Migrations/`, so the first `dotnet run` creates the database and seeds it. The project applies migrations on startup in development (`MigrateAsync` in `Program.cs`). To create a migration yourself after changing a model:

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
| `POST` | `/products/{id}/purchase` | Buy a quantity: creates an order and reduces stock atomically |

`page` defaults to 1 and `pageSize` to 20. `pageSize` is capped at 50, so no request can load the whole table.

## Files

| File | What it is |
|---|---|
| `Program.cs` | App setup, SQLite registration, and all endpoints |
| `Product.cs` | `Product`, `Category`, and `Order` models |
| `StoreDbContext.cs` | `DbContext`, `DbSet`s, and the relationship rule |
| `SeedData.cs` | Seed data: runs once, only when the database is empty |

## 3 Decisions I Made

### 1. Read-only lists use `Select` into a DTO, not entities

The list endpoint projects only `Id`, `Name`, `Price`, `Stock`, and the category name, with `AsNoTracking()`. This is the N+1 fix from Note 04: one query, only the columns the client needs, no tracking, no JSON loop, and no leaked fields. `Include` would load full tracked entities for a page that never edits them. If a future endpoint needs to edit a product, it will load the entity with `FindAsync` instead.

### 2. A purchase is one atomic save

`POST /products/{id}/purchase` changes the stock and adds the order, then calls `SaveChangesAsync` once. EF Core wraps that single save in a transaction, so the order and the stock change succeed together or fail together. There is no state where the order exists but the stock was never reduced. An explicit transaction would only be added if the endpoint ever needed more than one save, and no external call (such as a payment API) would ever go inside it.

### 3. Deleting a category is blocked while it has products

The relationship in `StoreDbContext` uses `OnDelete(DeleteBehavior.Restrict)`. Deleting a category with products fails instead of silently deleting the products with it. This is a data safety rule, not a convenience: a delete that wipes 40 products must be a deliberate, reviewed action, never a side effect of cleaning up a category name.

## Switching to SQL Server

The project uses SQLite so it runs anywhere with no server. To switch to SQL Server:

1. Install the provider: `dotnet add package Microsoft.EntityFrameworkCore.SqlServer`.
2. In `Program.cs`, replace `options.UseSqlite("Data Source=store.db")` with `options.UseSqlServer("Server=localhost;Database=StoreDb;Trusted_Connection=True;TrustServerCertificate=True")`.
3. Delete the old SQLite migrations, run `dotnet ef migrations add InitialCreate`, then `dotnet ef database update`.

The models, queries, and transactions do not change. Only the provider and the connection string change. Keep the connection string in configuration (`appsettings.json` or an environment variable) in a real app, never hard-coded.
