# Level 3 — Data with EF Core

![Level 3 icon](../assets/icons/level-3.svg)

Most backend bugs live in the data layer. A slow page, a lost order, a broken deploy — the cause is often a bad query, a missing transaction, or a careless migration. This level shows how I work with data: with SQL I can read, EF Core I can control, and habits that keep production safe.

## Level map

| | |
|---|---|
| **Assumes** | I finished Level 2: Minimal APIs, routing, and dependency injection. |
| **Unlocks** | Level 4 (JWT auth, roles, caching, background jobs, file upload, rate limiting) and Level 5 (architecture, logging, testing, production). |
| **After this level I can** | Read and write backend SQL, model relationships, fix N+1, use transactions, and build paged lists that stay fast. |

## Contents

I read the notes in order. Each note has a matching task; notes 02 and 07 share one task and one code snippet.

1. [SQL Basics for Backend](notes/01-sql-basics-for-backend.md) — the SQL I actually use in backend work
2. [EF Core Setup and the DbContext](notes/02-ef-core-setup-dbcontext.md) — EF Core setup and the DbContext
3. [Migrations](notes/07-migrations.md) — migrations, seeding, and hand-written migrations
4. [Relationships](notes/03-relationships.md) — one-to-many, many-to-many, and loading
5. [Good Queries and the N+1 Problem](notes/04-good-queries-n-plus-1.md) — good queries and the N+1 problem
6. [Transactions](notes/05-transactions.md) — transactions and safe money moves
7. [Pagination and Filtering](notes/06-pagination-filtering.md) — pagination and filtering that scale

- [Tasks](tasks/) — `task1.md` to `task6.md`; task 2 covers notes 02 and 07
- [Examples](examples/) — one code snippet per note: `01-...cs` to `06-...cs`. The `02-...cs` snippet covers notes 02 and 07. Snippets, not runnable projects: I copy them into a project to run them.
- [Problems](problems/) — `easy.md` (5 problems) and `medium.md` (5 problems)
- [Project: store-api](projects/store-api/) — a Minimal API store: products, categories, pagination, transactions, seed data
- [Exam](exam.md) — 11 questions, with answers in [exam-solutions.md](exam-solutions.md)
- [Tests](../tests/DotNetForge.Tests/) — xUnit tests for the store-api project. I run them with `dotnet test` from the repo root.

## Tasks

| Task | Title |
| --- | --- |
| [Task 1](tasks/task1.md) | Write SQL for a Store Report |
| [Task 2](tasks/task2.md) | Set Up EF Core and Ship Two Migrations |
| [Task 3](tasks/task3.md) | Model Products and Categories |
| [Task 4](tasks/task4.md) | Find and Fix N+1 |
| [Task 5](tasks/task5.md) | Make an Order Atomic |
| [Task 6](tasks/task6.md) | Build a Paged, Filtered Product List |

## What I will learn

By the end of this level, I can:

- Read and write the SQL every backend developer needs: `SELECT`, `JOIN`, `WHERE`, `GROUP BY`, `ORDER BY`, and `LIMIT` — and I know the SQL Server words for them (`TOP`, `OFFSET` / `FETCH`).
- Set up EF Core with SQLite, create migrations, and update a database safely.
- Model one-to-many and many-to-many relationships, and load them without surprise queries.
- Spot and fix the N+1 query problem, and choose between `Include`, `Select`, and `AsNoTracking`.
- Use transactions so an order is never half saved, and stop two buyers from taking the last item at once.
- Build pagination and filtering that stays fast on shallow pages at 100,000 rows — and I know when to switch to cursor pagination for deep pages and endless feeds.
- Debug slow queries and review data code in a pull request the way I do.

## How I use this level

1. I read the notes in this order: 01, 02, 07, 03, 04, 05, 06. Each note builds on the one before it.
2. I read the snippet in `examples/` for that note. I read it line by line, copy it into a project, change one thing, and see what breaks.
3. I do the matching task in `tasks/`. A task is only done when every item in its acceptance checklist is true.
4. I try the problems in `problems/easy.md`, then `problems/medium.md`. I use the hints, not a full solution.
5. I build the project in `projects/store-api/`. It puts all seven notes together in one small store API.
6. I take the exam in `exam.md` without looking at `exam-solutions.md`. Then I check my answers and read the reasons.

I need the .NET 10 SDK to run the code. No account, no cloud, and no paid service is needed.

## File list

| File | What it is |
|---|---|
| `notes/01-sql-basics-for-backend.md` | SQL I actually use in backend work |
| `notes/02-ef-core-setup-dbcontext.md` | EF Core setup and the DbContext |
| `notes/07-migrations.md` | Migrations, seeding, and hand-written migrations |
| `notes/03-relationships.md` | One-to-many, many-to-many, and loading |
| `notes/04-good-queries-n-plus-1.md` | Good queries and the N+1 problem |
| `notes/05-transactions.md` | Transactions and safe money moves |
| `notes/06-pagination-filtering.md` | Pagination and filtering that scale |
| `tasks/task1.md` – `task6.md` | One task per note; task 2 covers notes 02 and 07 |
| `examples/01-...cs` – `examples/06-...cs` | Code snippets; the `02-...cs` snippet covers notes 02 and 07 |
| `problems/easy.md` | 5 easy practice problems |
| `problems/medium.md` | 5 medium practice problems |
| `exam.md` | 11 questions: 4 multiple choice, 3 code reading, 4 design |
| `exam-solutions.md` | Answers with short reasons |
| `projects/store-api/` | Minimal API store: products, categories, pagination, transactions, seed data |

## Database choice: SQLite first

All snippets and the project use **SQLite**. It is a single local file (`store.db`). I run it with no server, no install, and no password. That is the right choice for learning and for a small local project.

The EF Core code is written so the database can change in one place: the `UseSqlite` call in `Program.cs` / `OnConfiguring`. The models, queries, and transactions stay the same.

### Switching to SQL Server

When I am ready for a real server, I change only the provider:

1. I install the SQL Server provider package: `Microsoft.EntityFrameworkCore.SqlServer`.
2. I replace `UseSqlite("Data Source=store.db")` with `UseSqlServer("Server=localhost;Database=StoreDb;Trusted_Connection=True;TrustServerCertificate=True")`.
3. I delete the old SQLite migrations only if this is still a local learning project whose migrations never ran anywhere shared, then I run `dotnet ef migrations add InitialCreate` and `dotnet ef database update` again. I never delete a migration that already ran on another machine, in test, or in production — there I add a new migration instead.

I do not mix providers in one project. I pick one, and I keep the connection string in configuration, never hard-coded in a real app.

## What comes next

Level 4 adds real backend skills on top of this data layer: JWT auth, roles and authorization, caching, background jobs, file upload, and rate limiting. Validation, logging, and the full testing story come in Level 5. I keep my Level 3 project. I will extend it there.

Next: [Level 4 — Real Backend Skills](../04-Backend-Skills/README.md)

## Last verified

Last verified: 3 December 2026 — build passed with 0 warnings and 0 errors, 34/34 tests passed through the xUnit console runner, links open, structure matches the folders (.NET 10.0.404).
