# Level 5 — Architecture and Production

![Level 5 icon](../assets/icons/level-5.svg)

The last level of DotNetForge. Levels 1 to 4 taught me how to write C#, build APIs, and work with data. This level teaches me how to build software that survives real users: clean structure, tests, fast performance, safe deploys, and a checklist before launch.

I think about the whole system, not just the code in front of me. I ask: what breaks in production? What happens when the team grows? What happens when the load grows? This level answers those questions with small, practical steps.

## Level map

| # | Note | Task | Example |
|---|---|---|---|
| 01 | [Clean Architecture](notes/01-clean-architecture.md) | [Task 1](tasks/task1.md) | `examples/01-clean-architecture.cs` |
| 02 | [CQRS](notes/02-cqrs.md) | [Task 2](tasks/task2.md) | `examples/02-cqrs.cs` |
| 03 | [Testing with xUnit](notes/03-testing-xunit.md) | [Task 3](tasks/task3.md) | `examples/03-testing-xunit.cs` |
| 04 | [Docker and Deployment](notes/04-docker-deployment.md) | [Task 4](tasks/task4.md) | `examples/04-docker-deployment.cs` |
| 05 | [Performance and Observability](notes/05-performance-observability.md) | [Task 5](tasks/task5.md) | `examples/05-performance-observability.cs` |
| 06 | [Production Checklist](notes/06-production-checklist.md) | [Task 6](tasks/task6.md) | `examples/06-production-checklist.cs` |

- [Problems](problems/) — `easy.md` (5 problems) and `medium.md` (5 problems)
- [Capstone: ecommerce-api](projects/ecommerce-api/) — the final store API: products, orders, JWT auth with an admin role, EF Core persistence (SQLite by default), DTOs, paging with totals, logging, health check, Docker with a health check
- [Exam](exam.md) — 11 questions, with answers in [exam-solutions.md](exam-solutions.md)

## Assumes

- I finished Levels 1 to 4: C#, Minimal APIs and controllers, EF Core, JWT auth, caching, and rate limiting.
- I can run `dotnet run` and `dotnet test` from a terminal.

## Unlocks

- [06 — Beyond the Roadmap](../06-Beyond-the-Roadmap/README.md) (optional appendix): SignalR, gRPC, messaging, Azure, Testcontainers, refresh-token rotation.
- My own real project, built with these habits.

## After this level I can

- Structure a real API in clean layers, and explain why each rule lives where it does.
- Split reads from writes with CQRS Lite, and say when Full CQRS is over-engineering.
- Prove a rule works with xUnit, and keep a bug fix fixed with a failing test first.
- Ship the same Docker image everywhere, with a version tag and a rollback plan.
- Find a slow endpoint with measurement, fix the N+1 query, and prove the fix with numbers.
- Run a production checklist before a release, and stop the release when an item fails.

## How to use this level

1. Read the notes in order, 01 to 06. Each note is about 800 words, in simple English. Each one starts with a real production problem I hit, then shows how it works, concept first, then code, what can go wrong, and when I use it.
2. Do the task that matches each note. Each task has a goal, steps, an acceptance checklist, and my review checklist. Do not skip the acceptance checklist.
3. I read the example file for each note. The examples are short C# 14 code snippets for .NET 10 — snippets, not runnable projects. For Docker, the example is a small `Program.cs` with a health check; the real Dockerfile is in `projects/ecommerce-api/Dockerfile`.
4. Solve the problems in `problems/`. Easy first, then medium. Use the hints, not a full solution.
5. Build the capstone project in `projects/ecommerce-api/`. It is the final store API: products, orders, JWT auth, a persistent database, DTOs, paging, logging, and a health check.
6. Take the exam in `exam.md`, then check your answers in `exam-solutions.md`.

I do not need a server database to finish this level. The capstone uses a local SQLite file by default, so it runs at once with `dotnet run`. A real SQL Server runs in `docker-compose.yml` when I want it. I do need the .NET 10 SDK to run the code.

## Files

```text
05-Architecture-Production/
  README.md
  exam.md
  exam-solutions.md
  notes/
    01-clean-architecture.md
    02-cqrs.md
    03-testing-xunit.md
    04-docker-deployment.md
    05-performance-observability.md
    06-production-checklist.md
  tasks/
    task1.md   Clean Architecture: split a messy shop API
    task2.md   CQRS: split reads from writes
    task3.md   Testing with xUnit: prove the price rules
    task4.md   Docker: ship the API in a container
    task5.md   Performance: find and fix the slow endpoint
    task6.md   Production Checklist: run a fake launch
  examples/
    01-clean-architecture.cs
    02-cqrs.cs
    03-testing-xunit.cs
    04-docker-deployment.cs
    05-performance-observability.cs
    06-production-checklist.cs
  problems/
    easy.md
    medium.md
  projects/
    ecommerce-api/
      README.md
      EcommerceApi.csproj
      appsettings.json
      appsettings.example.json
      Dockerfile
      .dockerignore
      docker-compose.yml
      Api/
        Program.cs
      Data/
        ShopDbContext.cs
      Models/
        Product.cs
        Order.cs
      Services/
        EcommerceService.cs
```

The capstone keeps one project with four folders (`Api/`, `Data/`, `Models/`, `Services/`) instead of the four projects note 01 teaches. That is a simplified shape on purpose: the folders map to the same four layers (Models is the Domain, Services is the Application, Data is the Infrastructure, Api is the API), so I can read the layers without managing four projects. The four-project solution is taught in note 01 and built in task 1. I also keep two shortcuts here: no repository interface (the service calls `ShopDbContext` directly, so swapping the database touches `Services`, not just `Data`), and `Models/Order` doubles as the EF entity with no separate `OrderEntity` — task 1 builds the full four-project form.

## Capstone: Ecommerce API

The capstone is a full e-commerce API, production-shaped — not production-ready. It has products and orders, validation, JWT auth with an admin role, a persistent database (SQLite by default, SQL Server in compose), DTOs instead of entities, paging with totals, update/delete/cancel endpoints, logging with a request Id, a health check, and a Dockerfile with a health check. It runs with a local database file, so I can run it at once with `dotnet run`.

Endpoints: `GET /health`, `POST /auth/login`, `GET /products`, `POST /products` (Admin), `PUT /products/{id}` (Admin), `DELETE /products/{id}` (Admin), `GET /products/{id}`, `GET /orders`, `POST /orders`, `GET /orders/{id}`, `POST /orders/{id}/cancel`. Full details, including how to run it, the folder layout (which mirrors the diagram in note 01), deployment notes, and what is still missing (real migrations, tests, payments), are in `projects/ecommerce-api/README.md`.

## After this level

I have finished DotNetForge. I can now build a backend API, structure it cleanly, test it, ship it in Docker, measure it, and launch it safely. The next step is to build my own real project with these habits: start simple, measure before I optimize, test the rules, and never deploy without a checklist.

Next: [Level 6 — Beyond the Roadmap](../06-Beyond-the-Roadmap/README.md)

## Last verified

Last verified: 3 December 2026 — build passed with 0 warnings and 0 errors, 33/33 tests passed through the xUnit console runner, links open, structure matches the folders (.NET 10.0.404).
