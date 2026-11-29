# Level 3 — Data with EF Core

## Contents

Read the notes in order. Each note has a matching task and example.

1. [SQL Basics for Backend](notes/01-sql-basics-for-backend.md) — the SQL you actually use in backend work
2. [EF Core Setup and Migrations](notes/02-ef-core-setup-migrations.md) — EF Core setup and migrations
3. [Relationships](notes/03-relationships.md) — one-to-many, many-to-many, and loading
4. [Good Queries and the N+1 Problem](notes/04-good-queries-n-plus-1.md) — good queries and the N+1 problem
5. [Transactions](notes/05-transactions.md) — transactions and safe money moves
6. [Pagination and Filtering](notes/06-pagination-filtering.md) — pagination and filtering that scale

- [Tasks](tasks/) — one practical task per note: `task1.md` to `task6.md`
- [Examples](examples/) — one runnable example per note: `01-...cs` to `06-...cs`
- [Problems](problems/) — `easy.md` (5 problems) and `medium.md` (5 problems)
- [Project: store-api](projects/store-api/) — a Minimal API store: products, categories, pagination, transactions, seed data
- [Exam](exam.md) — 10 questions, with answers in [exam-solutions.md](exam-solutions.md)

## What This Level Is About

Most backend bugs live in the data layer. A slow page, a lost order, a broken deploy — the cause is often a bad query, a missing transaction, or a careless migration. This level teaches you how to work with data the way a senior backend engineer does: with SQL you can read, EF Core you can control, and habits that keep production safe.

You will learn by building. Every note starts with a real production problem, compares real options, and ends with code you can run.

## What You Will Learn

By the end of this level, you will be able to:

- Read and write the SQL every backend developer needs: `SELECT`, `JOIN`, `WHERE`, `GROUP BY`, `ORDER BY`, and `LIMIT`.
- Set up EF Core with SQLite, create migrations, and update a database safely.
- Model one-to-many and many-to-many relationships, and load them without surprise queries.
- Spot and fix the N+1 query problem, and choose between `Include`, `Select`, and `AsNoTracking`.
- Use transactions so an order is never half saved.
- Build pagination and filtering that stays fast when the table grows to 100,000 rows.
- Debug slow queries and review data code in a pull request like a senior.

## How to Use This Level

1. Read the notes in order, from `01` to `06`. Each note builds on the one before it.
2. Run the example in `examples/` for that note. Read it line by line. Change one thing and see what breaks.
3. Do the matching task in `tasks/`. A task is only done when every item in its acceptance checklist is true.
4. Try the problems in `problems/easy.md`, then `problems/medium.md`. Use the hints, not a full solution.
5. Build the project in `projects/store-api/`. It puts all six notes together in one small store API.
6. Take the exam in `exam.md` without looking at `exam-solutions.md`. Then check your answers and read the reasons.

You need .NET 8 SDK to run the code. No account, no cloud, and no paid service is needed.

## File List

| File | What it is |
|---|---|
| `notes/01-sql-basics-for-backend.md` | SQL you actually use in backend work |
| `notes/02-ef-core-setup-migrations.md` | EF Core setup and migrations |
| `notes/03-relationships.md` | One-to-many, many-to-many, and loading |
| `notes/04-good-queries-n-plus-1.md` | Good queries and the N+1 problem |
| `notes/05-transactions.md` | Transactions and safe money moves |
| `notes/06-pagination-filtering.md` | Pagination and filtering that scale |
| `tasks/task1.md` – `task6.md` | One practical task per note, in the same order |
| `examples/01-...cs` – `examples/06-...cs` | Small runnable snippets, one per note |
| `problems/easy.md` | 5 easy practice problems |
| `problems/medium.md` | 5 medium practice problems |
| `exam.md` | 10 questions: 4 multiple choice, 3 code reading, 3 design |
| `exam-solutions.md` | Answers with short reasons |
| `projects/store-api/` | Minimal API store: products, categories, pagination, transactions, seed data |

## Database Choice: SQLite First

All examples and the project use **SQLite**. It is a single local file (`store.db`). You run it with no server, no install, and no password. That is the right choice for learning and for a small local project.

The EF Core code is written so the database can change in one place: the `UseSqlite` call in `Program.cs` / `OnConfiguring`. The models, queries, and transactions stay the same.

### Switching to SQL Server

When you are ready for a real server, change only the provider:

1. Install the SQL Server provider package: `Microsoft.EntityFrameworkCore.SqlServer`.
2. Replace `UseSqlite("Data Source=store.db")` with `UseSqlServer("Server=localhost;Database=StoreDb;Trusted_Connection=True;TrustServerCertificate=True")`.
3. Delete the old SQLite migrations if you made any, then run `dotnet ef migrations add InitialCreate` and `dotnet ef database update` again.

Do not mix providers in one project. Pick one, and keep the connection string in configuration, never hard-coded in a real app.

## What Comes Next

Level 4 adds real backend skills on top of this data layer: validation, auth, caching, logging, and tests. Keep your Level 3 project. You will extend it there.
