# 02 — EF Core Setup and the DbContext

## TL;DR

One class owns my tables and my connection: the `DbContext`. I register it once in `Program.cs`, and every endpoint gets it from dependency injection. No SQL strings in my endpoints, no connection string copied around.

## The problem I hit

I had `Product` and `Category` classes, and I wrote raw SQL strings in every endpoint to talk to the database. The connection string sat in three places. One typo broke only one endpoint, and I found it in production. I needed one place that owns the tables and the connection, so a mistake breaks loudly in one place, not quietly in three.

## How it works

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

Each `DbSet` is one table. `AddDbContext` registers the context as scoped: one context per request, which is how EF Core tracks changes safely. I query it like a list, and EF Core turns my LINQ into SQL.

```bash
# Install the tools once. The Design package is what makes `dotnet ef` work.
dotnet tool install --global dotnet-ef
dotnet add package Microsoft.EntityFrameworkCore.Design
# The SQLite provider package: `UseSqlite` needs it, so I add it too.
dotnet add package Microsoft.EntityFrameworkCore.Sqlite
```

In the `.csproj` file, I find the `Design` line that `dotnet add package` wrote and add `PrivateAssets="All"` to it, so it reads `<PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="10.0.15" PrivateAssets="All" />`. The `Design` package belongs in the project with `PrivateAssets="All"`, so it never ships in the published app. In a real app I keep the connection string in configuration, never hard-coded in `Program.cs`.

> 💡 **Why this matters:** the context is the single place where my code meets the database. When the connection or a table changes, I change one file, not ten endpoints.

## What can go wrong

- `dotnet ef` is not found: I forgot the global tool install.
- `dotnet ef` fails with a missing package error: the `Design` package is missing.
- I create the context with `new` and a hard-coded connection string: the string drifts between environments, and tests cannot swap in another database.
- I register the context as a singleton: one context shared by all requests, and tracked entities from one user leak into another.

> ⚠️ **Watch out:** a `DbContext` is not thread-safe. I never share one between requests or `Task`s — one request, one context, and dependency injection handles that for me.

## When to use it

| Situation | My choice |
|---|---|
| Learning or a small local project | SQLite: one file, no server |
| A real server database | SQL Server provider, same models and queries |
| Getting the context in an endpoint | Parameter injection in the endpoint (Minimal APIs), never `new` |
| The connection string | Configuration, never hard-coded in a real app |

## Try it

1. Create a console project, add the EF Core packages (`Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Sqlite`, and `Microsoft.EntityFrameworkCore.Design` with `PrivateAssets="All"`), and register `StoreDbContext` with SQLite.
2. Add one product with `db.Products.Add(...)` and `SaveChangesAsync()`, then read it back with `ToListAsync()`.
3. Open `store.db` in DB Browser for SQLite (free, at sqlitebrowser.org): I open the file with Open Database, pick the Browse Data tab, and check the `Products` table exists with the row I added. In the same way I open the `__EFMigrationsHistory` table to see which migrations ran.

> 📌 **Remember:** the `DbContext` is the front door to my database. Everything goes through it — queries, saves, and migrations.

## Exit checklist

- [ ] I can register a `DbContext` and explain what each `DbSet` maps to.
- [ ] My connection string lives in one place, not copied into endpoints.
- [ ] The `Design` package is installed, and `dotnet ef` runs.
- [ ] I never share one context between requests.

---

← Previous: [SQL Basics for Backend](01-sql-basics-for-backend.md) | [Next: Migrations →](07-migrations.md) | [↑ Level contents](../README.md)

Task: [task2.md](../tasks/task2.md) | Example: [02-ef-core-setup-migrations.cs](../examples/02-ef-core-setup-migrations.cs)
