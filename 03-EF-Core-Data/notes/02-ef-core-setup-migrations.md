# 02 — EF Core Setup and Migrations

## TL;DR

I never edit a shared database by hand. I change my models, write a migration, read it, and apply it. The migration is the contract between my code and my database.

## The problem I hit

I added a `Price` column to my `Product` class and deployed. The app crashed: the database still had the old table with no `Price` column. I fixed the database by hand, and the next deploy broke again, because no one knew what the database should look like. A team with no shared truth about the schema will break like this.

## How it works

A migration is a C# file with `Up` and `Down` methods, plus a snapshot of the model. I apply migrations in order; the database keeps a table of which ones ran.

```csharp
// StoreDbContext.cs — the context owns the tables and the connection.
public class StoreDbContext : DbContext
{
    public StoreDbContext(DbContextOptions<StoreDbContext> options)
        : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();
}
```

```csharp
// Program.cs — register the context with SQLite.
builder.Services.AddDbContext<StoreDbContext>(options =>
    options.UseSqlite("Data Source=store.db"));
```

```bash
# Install the tools once (Design package included, see below).
dotnet tool install --global dotnet-ef
dotnet add package Microsoft.EntityFrameworkCore.Design

# Create a migration after I change a model.
dotnet ef migrations add AddProductPrice

# Apply it to the database.
dotnet ef database update
```

`migrations add` reads my models, compares them with the last snapshot, and writes a new migration file. `database update` runs every migration that has not run yet, in order. The `Design` package is what makes `dotnet ef` work; it belongs in the project with `PrivateAssets="All"`.

💡 **Why this matters:** with migrations, any teammate can rebuild my database with one command, and I can roll back with `database update <PreviousMigrationName>`.

### Seeding: starter data, done once

Seeding fills an empty database with starter rows. I run it once, on first start, and I check both tables first: if I check products only and the app crashes after saving categories, the next start seeds the categories again and makes duplicates. I seed both in one transaction and one save. See `SeedData.cs`. I seed in development only — never in production.

```csharp
// The seed guard: both tables, not products only.
if (await db.Categories.AnyAsync() || await db.Products.AnyAsync())
{
    return;
}
```

### When can I delete a migration?

Almost never. The rule I follow:

| Situation | Delete? |
|---|---|
| Local learning project, empty database, migration never ran anywhere else | Yes, then `migrations add` again |
| Migration already ran on a teammate's machine, in test, or in production | No — I add a new migration that undoes it |

Deleting a migration that already ran leaves the history table and the files out of sync, and the next `database update` breaks.

### A hand-written migration in the store-api project

The store-api project ships a migration I wrote by hand, not with `dotnet ef`: `20260102000000_AddOrderPriceSnapshotAndConstraints`. It adds the order price snapshot, the `CHECK` constraints, the unique category-name index, the product-name search index, and the `Restrict` delete rule for orders, with explicit `Up` and `Down` methods. A generated migration is the default — I write one by hand only when I need exact control. After one, the next `dotnet ef migrations add` regenerates the snapshot from the model, so if the file and the snapshot ever disagree, the model wins and I read the diff before I apply it.

## What can go wrong

- Running `database update` on production with no backup. A migration that drops a column deletes data forever.
- Adding a non-nullable column to a table with rows: old rows have no value for it, so the migration fails.
- Two developers creating a migration at the same time: two migrations with the same base, and the merge breaks.
- A migration that works on SQLite but fails on SQL Server: the two databases handle types and defaults differently.
- I never edit an old migration that already ran: old migrations are history, and I add a new one instead.

⚠️ **Watch out:** `EnsureCreated()` builds the database from my models with no history. I never use it in a real project — once the app has real data, it is a dead end, because I cannot change a column or roll back.

## When to use it

| Situation | My choice |
|---|---|
| A model change | A new migration, read before I apply it |
| A quick throwaway demo | Migrations anyway — the habit matters more than the demo |
| A broken dev database | `database update <Previous>`, then `migrations remove` |
| Production deploy | Backup first, `migrations script` to read the SQL, then apply |

## Try it

1. Change a model, run `migrations add`, and read the `Up` method before I apply it.
2. Run `dotnet ef migrations script` to see the SQL without running it.
3. I check `__EFMigrationsHistory`: it lists every migration that ran. A migration in the folder but not in the table has not run yet.

```bash
# Roll back one step on a dev database, then re-apply it.
dotnet ef database update AddProductPrice
dotnet ef migrations remove
dotnet ef database update

# See the SQL a migration will run, without running it.
dotnet ef migrations script --output migration.sql

# List migrations, and check the model matches the last one.
dotnet ef migrations list
dotnet ef migrations has-pending-model-changes
```

📌 **Remember:** I read every migration before I apply it. A migration I have not read is a deploy I have not reviewed.

## Exit checklist

- [ ] I can create and apply a migration, and roll one back.
- [ ] I never edit a shared database by hand.
- [ ] I never delete a migration that already ran somewhere else.
- [ ] My seed runs once, in one transaction, in development only.

---

← Previous: [SQL Basics for Backend](01-sql-basics-for-backend.md) | [Next: Relationships →](03-relationships.md) | [↑ Level contents](../README.md)
