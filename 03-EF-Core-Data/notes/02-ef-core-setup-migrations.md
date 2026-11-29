# 02 — EF Core Setup and Migrations

## The real problem

A developer adds a `Price` column to the `Product` class, deploys, and the app crashes. The database still has the old table with no `Price` column. Every query fails. The developer then edits the production database by hand to add the column, and the next deploy breaks again because no one knows what the database should look like. The team has no shared truth about the schema. This is how a small change causes a real outage. Migrations exist to stop this exact problem.

## Options

**Option A: Create the database by hand and never use migrations.** You write SQL scripts and run them yourself. This works for one person and one database, but two developers soon make different changes, and no one can rebuild the database from scratch.

**Option B: Use `EnsureCreated()` in code.** EF Core builds the database from your models on first run. This is very easy for a demo, but it has no history. You cannot change a column later, and you cannot roll back. It is a trap in a real project.

**Option C: Use migrations.** Each change to the models becomes a migration file: a small C# file with `Up` and `Down` methods, plus a snapshot of the model. You apply migrations in order, and the database keeps a table of which ones ran. This is the standard path.

## Trade-offs

Option A gives full control, but it depends on humans remembering to run scripts in the right order. Option B is the fastest start, but it cannot evolve. Once the app has real data, `EnsureCreated()` is a dead end. Option C costs a little setup: you install the EF Core tools and learn two commands. In return, you get a clear history, a way to roll back, and a database any teammate can rebuild with one command. For a team, that trade is always worth it.

## The senior decision and why

Choose Option C, migrations, from day one. Even for a solo project. The reason is simple: your models will change, and you need a record of every change. A senior never edits a shared database by hand. A senior writes a migration, reviews the SQL it will run, applies it to a test database first, and only then applies it to production. Migrations are the contract between your code and your database.

## Code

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
# Create a migration after you change a model.
dotnet ef migrations add AddProductPrice

# Apply it to the database.
dotnet ef database update
```

## Line-by-line walkthrough

`StoreDbContext` inherits from `DbContext`. That is the class EF Core uses to talk to the database. The constructor takes `DbContextOptions<StoreDbContext>`, which carries the connection string and provider. You never build this object by hand; the dependency injection container builds it for you. `DbSet<Product> Products` is the `Products` table. `Set<Product>()` returns that set. In `Program.cs`, `AddDbContext` registers the context, and `UseSqlite("Data Source=store.db")` says the database is a local file called `store.db`. The first command, `migrations add`, reads your models, compares them with the last snapshot, and writes a new migration file. The second command, `database update`, runs every migration that has not run yet, in order.

## What can go wrong in production

Running `database update` on production without a backup is risky. A migration that drops a column deletes data forever. A migration that adds a non-nullable column to a table with rows will fail, because old rows have no value for it. Two developers who both create a migration at the same time can create two migrations with the same base, and the merge will break. A migration that works on SQLite may fail on SQL Server, because the two databases handle types and defaults differently. Never run a migration you have not read first.

## How to debug it

If `dotnet ef` says the tool is missing, install it with `dotnet tool install --global dotnet-ef`. If a migration fails, read the error, then open the migration file and read its `Up` method. That is the SQL it will run. To see the SQL without running it, use `dotnet ef migrations script`. If the database is in a bad state, check the `__EFMigrationsHistory` table: it lists every migration that ran. Compare it with your `Migrations` folder. A migration in the folder but not in the table has not run yet. A migration in the table but not in the folder means someone deleted a file. Do not delete migration files by hand. To undo the last migration on a dev database, run `dotnet ef database update <PreviousMigrationName>`, then `dotnet ef migrations remove`.

## How a senior would review this in a PR

A senior opens the migration file before approving the PR. The questions are: does this migration do only one thing? Does it drop a column or a table, and if so, where is the backup plan? Does a new non-nullable column have a default value, or is it added as nullable first? Is the migration tested on a copy of real data, not on an empty database? The senior also checks that no one edited an old migration file. Old migrations are history. You never rewrite history; you add a new migration.

## Common mistakes

- Using `EnsureCreated()` in a real project.
- Editing the database by hand instead of writing a migration.
- Editing an old migration that already ran on another machine.
- Adding a non-nullable column to a table that already has rows, with no default.
- Forgetting to commit the migration files, so the next developer has different models and no migration.
- Running `database update` on production from a laptop, with no backup and no plan to roll back.

---

← Previous: [SQL Basics for Backend](01-sql-basics-for-backend.md) | [Next: Relationships →](03-relationships.md) | [↑ Level contents](../README.md)
