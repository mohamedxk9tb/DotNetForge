# DotNetForge — Commit Plan

16 commits. One story, in order: setup, tools, then one level at a time, then the appendix.

Rules for the person who runs this plan:

- Run the commits in order, 1 to 16. Do not squash them.
- Each commit message is exact. Copy it as written.
- A file appears in exactly one commit. Do not move files between commits.
- All 211 files were verified on disk on 2026-11-29 (182 files from the 14-commit plan + 29 audit fixes: `resources.md`, `tools/glossary.md`, `tools/resources/courses.md`, `tools/resources/books.md`, 6 icons in `assets/icons/`, 6 animated SVGs in `assets/animated/`, and 13 files in `06-Beyond-the-Roadmap/`). No placeholders remain.
- No GitHub Actions. No banner image. No Arabic anywhere.

## Commit 1 — Root and setup

```text
chore: repo setup with README, license and build config
```

Files:

- `README.md`
- `COMMIT_PLAN.md`
- `LICENSE`
- `.gitignore`
- `.editorconfig`
- `Directory.Build.props`
- `DotNetForge.sln`
- `resources.md`

## Commit 2 — Tools and assets

```text
docs: add tools, scripts and diagrams
```

Files:

- `tools/progress-tracker.md`
- `tools/cheat-sheets/csharp.md`
- `tools/cheat-sheets/ef-core.md`
- `tools/cheat-sheets/http-status-codes.md`
- `tools/cheat-sheets/jwt.md`
- `tools/api-testing/todo-api.http`
- `tools/api-testing/store-api.http`
- `tools/api-testing/auth-api.http`
- `tools/docker/docker-compose.yml`
- `tools/docker/README.md`
- `tools/code-review-checklist.md`
- `tools/decision-guides/minimal-api-vs-controller.md`
- `tools/decision-guides/sql-vs-nosql.md`
- `tools/decision-guides/caching-when.md`
- `tools/interview-questions.md`
- `tools/glossary.md`
- `tools/resources/courses.md`
- `tools/resources/books.md`
- `scripts/run-examples.sh`
- `scripts/run-examples.ps1`
- `assets/README.md`
- `assets/request-lifecycle.svg`
- `assets/middleware-pipeline.svg`
- `assets/di-lifetimes.svg`
- `assets/ef-core-n-plus-1.svg`
- `assets/jwt-flow.svg`
- `assets/clean-architecture.svg`
- `assets/caching-flow.svg`
- `assets/cqrs-flow.svg`
- `assets/docker-deploy.svg`
- `assets/testing-pyramid.svg`
- `assets/icons/level-1.svg`
- `assets/icons/level-2.svg`
- `assets/icons/level-3.svg`
- `assets/icons/level-4.svg`
- `assets/icons/level-5.svg`
- `assets/icons/tools.svg`
- `assets/animated/middleware-pipeline.svg`
- `assets/animated/jwt-flow.svg`
- `assets/animated/n-plus-1.svg`
- `assets/animated/di-lifetimes.svg`
- `assets/animated/caching-flow.svg`
- `assets/animated/cqrs-flow.svg`

## Commit 3 — Level 1, part 1: language basics

```text
feat(level1): C# basics - types, records and LINQ
```

Files:

- `01-CSharp-for-Backend/README.md`
- `01-CSharp-for-Backend/notes/01-types-and-nullable.md`
- `01-CSharp-for-Backend/notes/02-records-and-immutability.md`
- `01-CSharp-for-Backend/notes/03-linq-collections.md`
- `01-CSharp-for-Backend/tasks/task1.md`
- `01-CSharp-for-Backend/tasks/task2.md`
- `01-CSharp-for-Backend/tasks/task3.md`
- `01-CSharp-for-Backend/examples/01-types-and-nullable.cs`
- `01-CSharp-for-Backend/examples/02-records-and-immutability.cs`
- `01-CSharp-for-Backend/examples/03-linq-collections.cs`

## Commit 4 — Level 1, part 2: async, errors and the project

```text
feat(level1): async, exceptions, pattern matching and order-processor project
```

Files:

- `01-CSharp-for-Backend/notes/04-async-await.md`
- `01-CSharp-for-Backend/notes/05-exceptions.md`
- `01-CSharp-for-Backend/notes/06-pattern-matching.md`
- `01-CSharp-for-Backend/tasks/task4.md`
- `01-CSharp-for-Backend/tasks/task5.md`
- `01-CSharp-for-Backend/tasks/task6.md`
- `01-CSharp-for-Backend/examples/04-async-await.cs`
- `01-CSharp-for-Backend/examples/05-exceptions.cs`
- `01-CSharp-for-Backend/examples/06-pattern-matching.cs`
- `01-CSharp-for-Backend/problems/easy.md`
- `01-CSharp-for-Backend/problems/medium.md`
- `01-CSharp-for-Backend/exam.md`
- `01-CSharp-for-Backend/exam-solutions.md`
- `01-CSharp-for-Backend/projects/order-processor/README.md`
- `01-CSharp-for-Backend/projects/order-processor/Program.cs`
- `01-CSharp-for-Backend/projects/order-processor/Order.cs`
- `01-CSharp-for-Backend/projects/order-processor/OrderProcessor.csproj`

## Commit 5 — Level 2, part 1: APIs and middleware

```text
feat(level2): ASP.NET Core basics - Minimal APIs, routing and DI
```

Files:

- `02-ASPNET-Core/README.md`
- `02-ASPNET-Core/notes/01-minimal-api-vs-controller.md`
- `02-ASPNET-Core/notes/02-routing-middleware.md`
- `02-ASPNET-Core/notes/03-dependency-injection.md`
- `02-ASPNET-Core/tasks/task1.md`
- `02-ASPNET-Core/tasks/task2.md`
- `02-ASPNET-Core/tasks/task3.md`
- `02-ASPNET-Core/examples/01-minimal-api-vs-controller.cs`
- `02-ASPNET-Core/examples/02-routing-middleware.cs`
- `02-ASPNET-Core/examples/03-dependency-injection.cs`

## Commit 6 — Level 2, part 2: config, validation and the Todo API

```text
feat(level2): config, validation, API design and todo-api project
```

Files:

- `02-ASPNET-Core/notes/04-configuration-logging.md`
- `02-ASPNET-Core/notes/05-validation-error-handling.md`
- `02-ASPNET-Core/notes/06-api-design.md`
- `02-ASPNET-Core/tasks/task4.md`
- `02-ASPNET-Core/tasks/task5.md`
- `02-ASPNET-Core/tasks/task6.md`
- `02-ASPNET-Core/examples/04-configuration-logging.cs`
- `02-ASPNET-Core/examples/05-validation-error-handling.cs`
- `02-ASPNET-Core/examples/06-api-design.cs`
- `02-ASPNET-Core/problems/easy.md`
- `02-ASPNET-Core/problems/medium.md`
- `02-ASPNET-Core/exam.md`
- `02-ASPNET-Core/exam-solutions.md`
- `02-ASPNET-Core/projects/todo-api/README.md`
- `02-ASPNET-Core/projects/todo-api/Program.cs`
- `02-ASPNET-Core/projects/todo-api/Todo.cs`
- `02-ASPNET-Core/projects/todo-api/TodoStore.cs`
- `02-ASPNET-Core/projects/todo-api/TodoApi.csproj`

## Commit 7 — Level 3, part 1: SQL and EF Core setup

```text
feat(level3): SQL basics and EF Core setup with migrations
```

Files:

- `03-EF-Core-Data/README.md`
- `03-EF-Core-Data/notes/01-sql-basics-for-backend.md`
- `03-EF-Core-Data/notes/02-ef-core-setup-migrations.md`
- `03-EF-Core-Data/tasks/task1.md`
- `03-EF-Core-Data/tasks/task2.md`
- `03-EF-Core-Data/examples/01-sql-basics-for-backend.cs`
- `03-EF-Core-Data/examples/02-ef-core-setup-migrations.cs`

## Commit 8 — Level 3, part 2: relations and good queries

```text
feat(level3): relationships, good queries and the N+1 fix
```

Files:

- `03-EF-Core-Data/notes/03-relationships.md`
- `03-EF-Core-Data/notes/04-good-queries-n-plus-1.md`
- `03-EF-Core-Data/tasks/task3.md`
- `03-EF-Core-Data/tasks/task4.md`
- `03-EF-Core-Data/examples/03-relationships.cs`
- `03-EF-Core-Data/examples/04-good-queries-n-plus-1.cs`

## Commit 9 — Level 3, part 3: transactions, paging and the Store API

```text
feat(level3): transactions, pagination and store-api project
```

Files:

- `03-EF-Core-Data/notes/05-transactions.md`
- `03-EF-Core-Data/notes/06-pagination-filtering.md`
- `03-EF-Core-Data/tasks/task5.md`
- `03-EF-Core-Data/tasks/task6.md`
- `03-EF-Core-Data/examples/05-transactions.cs`
- `03-EF-Core-Data/examples/06-pagination-filtering.cs`
- `03-EF-Core-Data/problems/easy.md`
- `03-EF-Core-Data/problems/medium.md`
- `03-EF-Core-Data/exam.md`
- `03-EF-Core-Data/exam-solutions.md`
- `03-EF-Core-Data/projects/store-api/README.md`
- `03-EF-Core-Data/projects/store-api/Program.cs`
- `03-EF-Core-Data/projects/store-api/Product.cs`
- `03-EF-Core-Data/projects/store-api/StoreDbContext.cs`
- `03-EF-Core-Data/projects/store-api/SeedData.cs`
- `03-EF-Core-Data/projects/store-api/StoreApi.csproj`
- `03-EF-Core-Data/projects/store-api/Migrations/20260101000000_InitialCreate.cs`
- `03-EF-Core-Data/projects/store-api/Migrations/20260101000000_InitialCreate.Designer.cs`
- `03-EF-Core-Data/projects/store-api/Migrations/StoreDbContextModelSnapshot.cs`

## Commit 10 — Level 4, part 1: auth and caching

```text
feat(level4): JWT auth, roles and caching with Redis
```

Files:

- `04-Backend-Skills/README.md`
- `04-Backend-Skills/notes/01-jwt-auth.md`
- `04-Backend-Skills/notes/02-roles-authorization.md`
- `04-Backend-Skills/notes/03-caching-redis.md`
- `04-Backend-Skills/tasks/task1.md`
- `04-Backend-Skills/tasks/task2.md`
- `04-Backend-Skills/tasks/task3.md`
- `04-Backend-Skills/examples/01-jwt-auth.cs`
- `04-Backend-Skills/examples/02-roles-authorization.cs`
- `04-Backend-Skills/examples/03-caching-redis.cs`

## Commit 11 — Level 4, part 2: jobs, uploads, limits and the Auth API

```text
feat(level4): background jobs, file uploads, rate limiting and auth-store-api project
```

Files:

- `04-Backend-Skills/notes/04-background-jobs.md`
- `04-Backend-Skills/notes/05-file-upload.md`
- `04-Backend-Skills/notes/06-rate-limiting.md`
- `04-Backend-Skills/tasks/task4.md`
- `04-Backend-Skills/tasks/task5.md`
- `04-Backend-Skills/tasks/task6.md`
- `04-Backend-Skills/examples/04-background-jobs.cs`
- `04-Backend-Skills/examples/05-file-upload.cs`
- `04-Backend-Skills/examples/06-rate-limiting.cs`
- `04-Backend-Skills/problems/easy.md`
- `04-Backend-Skills/problems/medium.md`
- `04-Backend-Skills/exam.md`
- `04-Backend-Skills/exam-solutions.md`
- `04-Backend-Skills/projects/auth-store-api/README.md`
- `04-Backend-Skills/projects/auth-store-api/Program.cs`
- `04-Backend-Skills/projects/auth-store-api/AuthService.cs`
- `04-Backend-Skills/projects/auth-store-api/CacheService.cs`
- `04-Backend-Skills/projects/auth-store-api/AuthStoreApi.csproj`
- `04-Backend-Skills/projects/auth-store-api/appsettings.json`

## Commit 12 — Level 5, part 1: architecture and CQRS

```text
feat(level5): clean architecture and CQRS
```

Files:

- `05-Architecture-Production/README.md`
- `05-Architecture-Production/notes/01-clean-architecture.md`
- `05-Architecture-Production/notes/02-cqrs.md`
- `05-Architecture-Production/tasks/task1.md`
- `05-Architecture-Production/tasks/task2.md`
- `05-Architecture-Production/examples/01-clean-architecture.cs`
- `05-Architecture-Production/examples/02-cqrs.cs`

## Commit 13 — Level 5, part 2: testing and deployment

```text
feat(level5): testing with xUnit and Docker deployment
```

Files:

- `05-Architecture-Production/notes/03-testing-xunit.md`
- `05-Architecture-Production/notes/04-docker-deployment.md`
- `05-Architecture-Production/tasks/task3.md`
- `05-Architecture-Production/tasks/task4.md`
- `05-Architecture-Production/examples/03-testing-xunit.cs`
- `05-Architecture-Production/examples/04-docker-deployment.cs`

## Commit 14 — Level 5, part 3: production and the final project

```text
feat(level5): performance, production checklist and ecommerce-api final project
```

Files:

- `05-Architecture-Production/notes/05-performance-observability.md`
- `05-Architecture-Production/notes/06-production-checklist.md`
- `05-Architecture-Production/tasks/task5.md`
- `05-Architecture-Production/tasks/task6.md`
- `05-Architecture-Production/examples/05-performance-observability.cs`
- `05-Architecture-Production/examples/06-production-checklist.cs`
- `05-Architecture-Production/problems/easy.md`
- `05-Architecture-Production/problems/medium.md`
- `05-Architecture-Production/exam.md`
- `05-Architecture-Production/exam-solutions.md`
- `05-Architecture-Production/projects/ecommerce-api/README.md`
- `05-Architecture-Production/projects/ecommerce-api/Program.cs`
- `05-Architecture-Production/projects/ecommerce-api/Product.cs`
- `05-Architecture-Production/projects/ecommerce-api/Order.cs`
- `05-Architecture-Production/projects/ecommerce-api/EcommerceService.cs`
- `05-Architecture-Production/projects/ecommerce-api/EcommerceApi.csproj`
- `05-Architecture-Production/projects/ecommerce-api/Dockerfile`
- `05-Architecture-Production/projects/ecommerce-api/.dockerignore`

## Commit 15 — Appendix, part 1: real-time, gRPC and messaging

```text
docs(appendix): SignalR, gRPC and messaging notes with tasks
```

Files:

- `06-Beyond-the-Roadmap/README.md`
- `06-Beyond-the-Roadmap/notes/01-signalr-realtime.md`
- `06-Beyond-the-Roadmap/notes/02-grpc-basics.md`
- `06-Beyond-the-Roadmap/notes/03-messaging-rabbitmq-kafka.md`
- `06-Beyond-the-Roadmap/tasks/task1.md`
- `06-Beyond-the-Roadmap/tasks/task2.md`
- `06-Beyond-the-Roadmap/tasks/task3.md`

## Commit 16 — Appendix, part 2: Azure, Testcontainers and refresh tokens

```text
docs(appendix): Azure deployment, Testcontainers testing and refresh-token rotation
```

Files:

- `06-Beyond-the-Roadmap/notes/04-azure-deployment-basics.md`
- `06-Beyond-the-Roadmap/notes/05-integration-testing-testcontainers.md`
- `06-Beyond-the-Roadmap/notes/06-refresh-token-rotation.md`
- `06-Beyond-the-Roadmap/tasks/task4.md`
- `06-Beyond-the-Roadmap/tasks/task5.md`
- `06-Beyond-the-Roadmap/tasks/task6.md`

## Coverage Check

| Area | Files covered |
|---|---|
| Root | 8 files (README, COMMIT_PLAN, LICENSE, .gitignore, .editorconfig, Directory.Build.props, DotNetForge.sln, resources.md) |
| Tools | 18 files (15 original + glossary.md + resources/courses.md + resources/books.md) |
| Scripts | 2 files |
| Assets | 23 files (README + 10 static SVGs + 6 icons + 6 animated SVGs) |
| Level 1 | 27 files |
| Level 2 | 28 files |
| Level 3 | 32 files |
| Level 4 | 29 files |
| Level 5 | 31 files (README, 6 notes, 6 tasks, 6 examples, 2 problems, 2 exam files, 8 project files) |
| Appendix 06 | 13 files (README, 6 notes, 6 tasks) |
| **Total** | **211 files** |

Per-commit counts: 1: 8, 2: 43, 3: 10, 4: 17, 5: 10, 6: 18, 7: 7, 8: 6, 9: 19, 10: 10, 11: 19, 12: 7, 13: 6, 14: 18, 15: 7, 16: 6 (= 211).

Every file in the repo appears in exactly one commit. Verified by the coordinator on 2026-11-29: all 211 files on disk are listed, each in exactly one commit, no `*` placeholders remain. Count the files again before you run commit 1. If a file is added later, put it in that level's last commit and update this plan first.
