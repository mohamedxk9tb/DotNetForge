# Level 5 — Architecture and Production

Welcome to the last level of DotNetForge. Levels 1 to 4 taught you how to write C#, build APIs, and work with data. This level teaches you how to build software that survives real users: clean structure, tests, fast performance, safe deploys, and a checklist before launch.

Think like a senior engineer, not just a coder. A senior asks: what breaks in production? What happens when the team grows? What happens when the load grows? This level answers those questions with small, practical steps.

## Contents

Read the notes in order. Each note has a matching task and example.

1. [Clean Architecture](notes/01-clean-architecture.md) — keep business rules in the center
2. [CQRS](notes/02-cqrs.md) — split reads from writes
3. [Testing with xUnit](notes/03-testing-xunit.md) — prove a rule works with tests
4. [Docker and Deployment](notes/04-docker-deployment.md) — ship the same image everywhere
5. [Performance and Observability](notes/05-performance-observability.md) — measure first, then fix what is slow
6. [Production Checklist](notes/06-production-checklist.md) — a short checklist before every release

- [Tasks](tasks/) — one practical task per note: `task1.md` to `task6.md`
- [Examples](examples/) — one runnable example per note: `01-...cs` to `06-...cs`
- [Problems](problems/) — `easy.md` (5 problems) and `medium.md` (5 problems)
- [Capstone: ecommerce-api](projects/ecommerce-api/) — a full e-commerce API in structure: products, orders, validation, logging, health check, paging
- [Exam](exam.md) — 10 questions, with answers in [exam-solutions.md](exam-solutions.md)

## What you will learn

- **Clean Architecture:** keep business rules in the center, and keep the database, the web framework, and email on the outside, so a change in one place does not break five others.
- **CQRS:** split reads from writes, because they have different jobs. Hand-rolled handlers, no extra packages.
- **Testing with xUnit:** prove a rule works with `[Fact]` and `[Theory]`, cover edge cases, and keep a bug fix fixed.
- **Docker and Deployment:** ship the same image everywhere, with a multi-stage build, a health check, and a version tag you can roll back to.
- **Performance and Observability:** measure first, fix the N+1 query, add paging, and log one line per request so you can see what is slow.
- **Production Checklist:** run a short checklist before every release: config, secrets, backups, health, logs, and a rollback plan.

## How to use this level

1. Read the notes in order, 01 to 06. Each note is 800 to 1100 words, in simple English. Each one starts with a real production problem, then options, trade-offs, the senior decision, code, and what can go wrong.
2. Do the task that matches each note. Each task has a goal, steps, an acceptance checklist, and a senior review checklist. Do not skip the acceptance checklist.
3. Read the example file for each note. The examples are short, valid C# 12 for .NET 8. For Docker, the example is a small `Program.cs` with a health check; the real Dockerfile is in `projects/ecommerce-api/Dockerfile`.
4. Solve the problems in `problems/`. Easy first, then medium. Use the hints, not a full solution.
5. Build the capstone project in `projects/ecommerce-api/`. It is a full e-commerce API in structure: products, orders, validation, logging, health check, and paging.
6. Take the exam in `exam.md`, then check your answers in `exam-solutions.md`.

You do not need a real database to finish this level. The examples and the capstone use an in-memory store, with a note on how to swap to EF Core + SQL Server. You do need the .NET 8 SDK to run the code. The code builds clean: run `dotnet build DotNetForge.sln` from the repo root to check it yourself.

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
      Program.cs
      Product.cs
      Order.cs
      EcommerceService.cs
```

## Capstone: Ecommerce API

The capstone is a full e-commerce API, production-ready in structure. It has products and orders, validation, error handling, logging, a health check endpoint, and paging on every list. It runs with an in-memory store, so you can run it at once with `dotnet run`, and the README explains how to swap the store for EF Core + SQL Server.

Endpoints: `GET /health`, `GET /products`, `POST /products`, `GET /products/{id}`, `GET /orders`, `POST /orders`, `GET /orders/{id}`. Full details, including how to run it, the architecture diagram, deployment notes, and what to build next (payments, real database, tests, auth), are in `projects/ecommerce-api/README.md`.

## After this level

You have finished DotNetForge. You can now build a backend API, structure it cleanly, test it, ship it in Docker, measure it, and launch it safely. The next step is to build your own real project with these habits: start simple, measure before you optimize, test the rules, and never deploy without a checklist.
