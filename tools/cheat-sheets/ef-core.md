# EF Core — Cheat Sheet

Short tables for EF Core. For full lessons, see Level 3.

## DbContext Setup

```csharp
public class StoreContext : DbContext
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
        => options.UseSqlite("Data Source=store.db");
}
```

| Part | What it does |
|---|---|
| `DbContext` | Your door to the database |
| `DbSet<T>` | One table (one per model) |
| `OnConfiguring` | Picks the database provider |
| `OnModelCreating` | Extra rules: keys, indexes, relations |

## Queries

| Code | What it does |
|---|---|
| `db.Products.ToList()` | All rows |
| `db.Products.Find(id)` | One row by key (fast, checks cache first) |
| `db.Products.FirstOrDefaultAsync(p => p.Id == id)` | First match, or null |
| `db.Products.Where(p => p.Price < 100)` | Filter (becomes SQL `WHERE`) |
| `.OrderBy(p => p.Name)` | Sort (becomes SQL `ORDER BY`) |
| `.Skip(20).Take(10)` | Page 3 of 10 items (becomes SQL `LIMIT` / `OFFSET`) |
| `.Select(p => new ProductDto(p.Id, p.Name))` | Take only the columns you need |
| `.AsNoTracking()` | Read-only query, faster, no change tracking |
| `.Include(p => p.Category)` | Load the related row in the same query |
| `.CountAsync()` | Count without loading rows |

## Change Tracking

| Code | What it does |
|---|---|
| `db.Products.Add(product)` | Mark a new row to insert |
| `db.Products.Update(product)` | Mark a row to update |
| `db.Products.Remove(product)` | Mark a row to delete |
| `await db.SaveChangesAsync()` | Send all changes to the database |
| `await db.SaveChangesAsync()` in a transaction | All changes succeed, or none do |

Nothing is saved until you call `SaveChangesAsync()`. That is a feature, not a bug.

## The N+1 Problem — In One Box

Bad: one query for orders, then one query per order to load its items. 1 + N queries.

```csharp
// BAD: N+1 — one query per order inside the loop.
var orders = await db.Orders.ToListAsync();
foreach (var o in orders)
{
    await db.Entry(o).Collection(x => x.Items).LoadAsync(); // one query each!
    Console.WriteLine(o.Items.Count);
}

// GOOD: one query
var orders = await db.Orders.Include(o => o.Items).ToListAsync();

// ALSO GOOD: take only what you need
var list = await db.Orders.Select(o => new { o.Id, Count = o.Items.Count }).ToListAsync();
```

Note: just reading `o.Items.Count` without loading it would not run any query. This repo has no lazy loading, so an unloaded collection navigation stays empty and the code would print 0 — that is a wrong result, not N+1. Real N+1 needs a query per row, like the `LoadAsync` call above.

## Migrations — Commands

| Command | What it does |
|---|---|
| `dotnet ef migrations add AddProducts` | Make a migration from your model changes |
| `dotnet ef database update` | Apply migrations to the database |
| `dotnet ef migrations list` | Show applied and pending migrations |
| `dotnet ef migrations remove` | Delete the last migration (only if not applied) |
| `dotnet ef database drop` | Delete the database (dev only, careful) |

You need the tools package once per project:

```bash
dotnet tool install --global dotnet-ef
dotnet add package Microsoft.EntityFrameworkCore.Design
```

## Relationships

| Relation | Example | Setup |
|---|---|---|
| One-to-many | One category, many products | `Category.Products` list + `Product.CategoryId` |
| Many-to-many | Orders and products | EF Core makes the join table for you |
| One-to-one | User and profile | One navigation property on each side |

## Transactions

```csharp
await using var tx = await db.Database.BeginTransactionAsync();
try
{
    db.Orders.Add(order);
    product.Stock -= 1;
    await db.SaveChangesAsync();
    await tx.CommitAsync();
}
catch
{
    await tx.RollbackAsync();
    throw;
}
```

Rule: money moves and stock changes always go in one transaction.
