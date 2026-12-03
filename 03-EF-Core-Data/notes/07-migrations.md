# 07 — Migrations

## TL;DR

I never edit a shared database by hand. I change a model, write a migration, read it, apply it. The migration is the contract between my code and my database.

## The problem I hit

I added a `Price` column to `Product` and deployed. The app crashed: the old table had no `Price` column. I fixed it by hand, and the next deploy broke again. Without a shared truth about the schema, teams break like this.

## How it works

A migration is a C# file with `Up` and `Down`, plus a snapshot of the model. The database tracks which ones ran.

```bash
dotnet ef migrations add AddProductPrice
dotnet ef database update
```

`migrations add` reads my models, compares them with the last snapshot, and writes the new file. `database update` runs each migration that has not run yet, in order.

> 💡 **Why this matters:** with migrations, any reader rebuilds my database with one command, and I roll back with `database update <PreviousMigrationName>`.

### Seeding: starter data once

Seeding fills an empty database with starter rows, once, on first start. I check both tables first — if either one already has rows, I stop. The old version checked products only: if the app crashed after saving the categories but before saving the products, the next start saw products missing, seeded the categories again, and made duplicates. I seed both in one transaction and one save.

```csharp
// The guard, from the store-api SeedData: either table non-empty means done.
if (await db.Categories.AnyAsync() || await db.Products.AnyAsync())
{
    return;
}
```

### Deleting a migration?

- Never ran anywhere else: yes, then `migrations add` again.
- Already ran anywhere shared: no — a new migration undoes it, or history and files fall out of sync.

### One hand-written migration

The store-api ships one hand-written migration: `20260102000000_AddOrderPriceSnapshotAndConstraints` — price snapshot, `CHECK` constraints, two indexes, `Restrict` delete for orders. Generated is the default; by hand only for control. After one, the next `migrations add` rebuilds the snapshot from the model — the model wins.

## What can go wrong

- No backup before `database update` on production: a dropped column deletes data forever.
- A non-nullable column on a table with rows: EF Core fills the old rows with the CLR default (`0`, `""`), so the migration succeeds — but a silent `0` price or an empty name can be wrong for the business. I read the generated migration and pick a default with meaning, or I add the column as nullable first, fill the old rows, then make it non-nullable in a second migration.
- Two developers creating a migration at once: same base, and the merge breaks.
- Works on SQLite, fails on SQL Server: the two handle types and defaults differently.
- Old migrations are history: I never edit one that already ran.

> ⚠️ **Watch out:** `EnsureCreated()` builds the database from my models with no history. I never use it in a real project: with real data, there is no way back. The Level 5 capstone used to be the one exception — a throwaway database in Development only — and I have since replaced it with a real migration (`Migrations/InitialCreate`, applied with `MigrateAsync()` in Development and `dotnet ef database update` on deploy).

## When to use it

| Situation | My choice |
|---|---|
| A model change | A new migration, read first |
| A quick throwaway demo | Migrations anyway — the habit matters |
| A broken dev database | `database update <Previous>`, then `migrations remove` |
| Production deploy | Backup first, `migrations script`, then apply |

## Try it

1. Change a model, run `migrations add`, read `Up` before I apply it.
2. Run `dotnet ef migrations script` to see the SQL without running it.
3. I check `__EFMigrationsHistory`: a migration in the folder but not in the table has not run.

To roll back the last migration on a dev database, I step back to the previous migration, remove the file, then update again:

```bash
dotnet ef database update AddProductPrice
dotnet ef migrations remove
dotnet ef database update
```

> 📌 **Remember:** I read every migration before I apply it — an unread one is a deploy I have not reviewed.

## Exit checklist

- [ ] I can create, apply, and roll back migrations.
- [ ] I never edit a shared database by hand.
- [ ] I never delete a migration that already ran.
- [ ] My seed runs once, in one transaction, dev only.

---

← Previous: [EF Core Setup and the DbContext](02-ef-core-setup-dbcontext.md) | [Next: Relationships →](03-relationships.md) | [↑ Level contents](../README.md)

Task: [task2.md](../tasks/task2.md) | Example: [02-ef-core-setup-migrations.cs](../examples/02-ef-core-setup-migrations.cs)
