# Task 2 — Set Up EF Core and Ship Two Migrations

Related notes: [notes/02-ef-core-setup-dbcontext.md](../notes/02-ef-core-setup-dbcontext.md) and [notes/07-migrations.md](../notes/07-migrations.md)

## Goal

Set up EF Core with SQLite in a small console project, and make two schema changes through migrations — never by hand.

## Steps

1. Create a new console project with .NET 10. Add the packages `Microsoft.EntityFrameworkCore`, `Microsoft.EntityFrameworkCore.Sqlite`, and `Microsoft.EntityFrameworkCore.Design` (the Design package is what makes `dotnet ef` work; add `PrivateAssets="All"` to it). Install the `dotnet-ef` tool.
2. Create a `StoreDbContext` with `DbSet<Product>` and `DbSet<Category>`. Create the `Product` and `Category` classes with `Id` and `Name`, and give `Product` a `Price`.
3. Run `dotnet ef migrations add InitialCreate`, then read the generated migration file from top to bottom. Write one sentence saying what its `Up` method does.
4. Run `dotnet ef database update`. Check that `store.db` exists and that the `__EFMigrationsHistory` table has one row.
5. Change the model: add a `Stock` property to `Product`. Run `dotnet ef migrations add AddProductStock`. Read the new migration file before you apply it.
6. Run `dotnet ef database update` again. Then roll back one step with `dotnet ef database update InitialCreate`, check that the `Stock` column is gone, and re-apply with `dotnet ef database update`.

## Acceptance Criteria

- [ ] The project builds and runs with .NET 10 and EF Core on SQLite.
- [ ] Two migration files exist: `InitialCreate` and `AddProductStock`.
- [ ] The database was created only by `database update`, never by hand.
- [ ] `__EFMigrationsHistory` shows the correct migrations after each step.
- [ ] The rollback removed the `Stock` column, and re-applying brought it back.
- [ ] You can explain, in one sentence each, what each migration does.

## My Review Checklist

- [ ] Was every migration file read before it was applied?
- [ ] Does each migration do only one thing?
- [ ] Was the database edited by hand at any point? It must not be.
- [ ] Could another developer rebuild this database from scratch with one command?
- [ ] Is the connection string in one place, and is there no `EnsureCreated()` in the code — unless it is a Development-only demo that owns its database and says so in its README?
