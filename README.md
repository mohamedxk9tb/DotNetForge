![DotNetForge banner](assets/banner.png)

# DotNetForge

[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![C# 14](https://img.shields.io/badge/C%23-14-239120?logo=csharp&logoColor=white)](https://learn.microsoft.com/dotnet/csharp/)
[![License: MIT](https://img.shields.io/badge/License-MIT-b91c1c.svg)](LICENSE)
[![Levels: 5+1](https://img.shields.io/badge/Levels-5%2B1-1a1a2e.svg)](#the-5-levels)

> A structured .NET backend engineering roadmap with practical implementations. Not a language course.

## Who Made This

Hi, I'm Mohamed Kotb, a third-year computer science student on the Full Stack .NET track. I built this roadmap while learning backend myself, because I wanted one clear path from my first API to a production-shaped system — the path I wish I had when I started. Everything here is what I tried, what broke for me, and what I would do next time.

In DotNetForge, I show you how to build real backend systems with .NET. You will not only learn C# syntax. You will learn how I think: how to design an API, how to protect data, how to find a slow query, and how to ship code that other people can trust.

I made this for students like me — Arab students who want a clear path from zero backend skills to a production-shaped API. All content is in simple English. Short sentences. Simple words. Real code.

## Who Is This For?

- You know the basics of programming, but you have never built a backend.
- You are a student who wants a job in backend development.
- You know some C#, but your APIs break under real traffic.
- You want to learn by building, not by watching videos.

You do not need work experience. You need time, patience, and a computer.

## What You Need Before You Start

- **.NET 10 SDK** — download it free from Microsoft. Check it with `dotnet --version`. This track targets .NET 10 (LTS until 14 November 2028).
- **Visual Studio Code** — free, light, and enough for the whole track. The C# extension helps a lot.
- **Git** — to copy this repo and save your work.
- **Docker (optional)** — only for Level 4 caching with Redis, for SQL Server, and for Level 5 note 04 (Docker) and Level 6 note 05 (Testcontainers). You can finish Levels 1 to 3 without it. See `tools/docker/README.md` when you need it.

No paid service is needed for Levels 1–5. No cloud account is needed for Levels 1–5 — Level 6 note 04 (Azure deployment) needs an Azure account. Everything else runs on your own machine.

## How To Use This Roadmap

Each level follows the same rhythm. Follow it in order. Do not skip steps.

1. **Read the notes.** Each note starts with a real production problem, compares real options, and ends with my decision.
2. **Run the examples.** The files in `examples/` are snippets, not runnable projects: copy one into a project to run it (each level README shows how). Read it line by line. Change one thing and see what breaks.
3. **Do the tasks.** Each task has a clear goal and an acceptance checklist. A task is done only when every item is true.
4. **Solve the problems.** Start with easy, then medium. Use the hints. Do not look for a full solution first.
5. **Build the project.** Each level ends with a real project. It puts all the notes together.
6. **Take the exam.** Close the notes. Answer alone. Then check `exam-solutions.md` and read the reasons.

One note per day is a good pace. One level takes about one week. The full track takes about five weeks.

## Learning Path

```mermaid
flowchart LR
    A[Level 1<br/>Modern C#] --> B[Level 2<br/>ASP.NET Core]
    B --> C[Level 3<br/>EF Core & Data]
    C --> D[Level 4<br/>Real Backend Skills]
    D --> E[Level 5<br/>Architecture & Production]
    E --> F[Final Project<br/>Full Store API]
    F --> G[Level 6<br/>Beyond the Roadmap<br/>optional appendix]
```

Level 1 gives you the language. Level 2 gives you the API. Level 3 gives you the data. Level 4 makes it safe and fast. Level 5 shows you how I design and ship a real API.

## The 5 Levels

| Level | What You Will Learn |
|---|---|
| [Level 1 — Modern C# for Backend](01-CSharp-for-Backend/README.md) | Modern C# for backend work: records, LINQ, async and await, null safety, and clean code habits. |
| [Level 2 — ASP.NET Core](02-ASPNET-Core/README.md) | Build REST APIs with ASP.NET Core: routing, Minimal APIs and controllers, dependency injection, middleware, and validation. |
| [Level 3 — Data with EF Core](03-EF-Core-Data/README.md) | SQL for backend work, EF Core setup and migrations, relationships, good queries, the N+1 problem, transactions, and pagination. |
| [Level 4 — Real Backend Skills](04-Backend-Skills/README.md) | JWT auth, roles and authorization, caching with Redis, background jobs, file uploads, and rate limiting. |
| [Level 5 — Architecture and Production](05-Architecture-Production/README.md) | Clean architecture, CQRS, testing, logging, Docker deployment, and the final production-shaped store API (JWT auth, persistent database, DTOs, paging). |

After Level 5, there is an optional appendix: [06 — Beyond the Roadmap](06-Beyond-the-Roadmap/README.md) — SignalR, gRPC, messaging, Azure deployment, integration testing with Testcontainers, refresh-token rotation, reuse detection, and refresh rate limiting, plus a small SignalR project and a 13-question exam. It is not a full level. Read a note only when you need it.

When you want to go deeper, see [resources.md](resources.md): verified Microsoft Learn paths, free courses, and 5 backend books I recommend.

## What Is Inside

```text
DotNetForge/
  README.md                  Main guide (this file)
  CONTRIBUTING.md            How to add a note, a task, or a project
  MAINTENANCE.md             How I review, verify, and upgrade this repo
  LICENSE                    MIT License
  .gitignore                 Standard .NET ignore rules
  .editorconfig              Code style rules
  Directory.Build.props      Shared build settings (.NET 10, C# 14)
  DotNetForge.sln            Solution file: all six projects in one place (the five level projects + the xUnit tests)
  01-CSharp-for-Backend/     Level 1: notes, tasks, examples, problems, exam, project
  02-ASPNET-Core/            Level 2: notes, tasks, examples, problems, exam, project
  03-EF-Core-Data/           Level 3: notes, tasks, examples, problems, exam, project
  04-Backend-Skills/         Level 4: notes, tasks, examples, problems, exam, project
  05-Architecture-Production/ Level 5: notes, tasks, examples, problems, exam, final project
  06-Beyond-the-Roadmap/     Appendix (optional): SignalR, gRPC, messaging, Azure, Testcontainers, refresh tokens
  resources.md               Books and courses to go deeper, with verified links
  tools/                     Trackers, cheat sheets, API test files, Docker, guides, glossary
  tools/what-i-got-wrong.md  The mistakes I fixed, and the rules that stop them coming back
  scripts/                   Helper scripts to run examples
  assets/                    Diagrams (SVG) and icons for the hard ideas
  tests/                     xUnit tests (DotNetForge.Tests)
  global.json                Pins .NET SDK 10.0.115
```

The Level 6 project (`signalr-order-status`) is not in the solution — it runs on its own with `dotnet run` from its folder.

Every level has the same shape: `README.md`, `notes/`, `tasks/`, `examples/`, `problems/`, `exam.md`, `exam-solutions.md`, and `projects/`. Once you learn one level, you know where everything lives. Level 6 is an appendix: it has notes, tasks, one project and an exam, but no `examples/` or `problems/`.

## Tools

The `tools/` folder holds things you will use again and again:

- [Progress tracker](tools/progress-tracker.md) — a checklist for all five levels plus the Level 6 appendix. Copy it and tick boxes as you finish.
- [Cheat sheets](tools/cheat-sheets/) — short tables for C#, EF Core, HTTP status codes, and JWT.
- [API testing](tools/api-testing/) — ready `.http` files for the Todo API, Store API, Auth API, and the Ecommerce API. Open them in VS Code with the REST Client extension.
- **Docker** — SQL Server 2022 and Redis in one command. See `tools/docker/README.md`.
- [Code review checklist](tools/code-review-checklist.md) — what I check before I approve your pull request.
- [Decision guides](tools/decision-guides/) — Minimal API vs controller, SQL vs NoSQL, and when to cache.
- [Interview questions](tools/interview-questions.md) — 30 questions with short model answers, grouped by level.
- [Glossary](tools/glossary.md) — every hard English term in the repo, one simple line each.
- **Books and courses** — [resources.md](resources.md) and `tools/resources/`: verified Microsoft Learn paths, free courses, and 5 backend books I recommend.

The `assets/` folder holds 12 static diagrams that explain the hard ideas with pictures: the request lifecycle, the middleware pipeline, DI lifetimes, the N+1 problem, the JWT flow, clean architecture, caching, CQRS, Docker deployment, the testing pyramid, refresh token rotation, and the outbox flow. Each diagram is shown in its note, with a short "Read the diagram" walkthrough that points at its parts step by step. The `assets/animated/` folder holds 6 animated versions of the hardest flows (middleware pipeline, JWT flow, N+1, DI lifetimes, caching, CQRS), and `assets/icons/` holds one icon per level (levels 1–6) plus one for tools.

## How To Run Projects Locally

```bash
# 1. Check your .NET version (you need the .NET 10 SDK, 10.0.115 — see global.json)
dotnet --version

# 2. Go to any project folder, for example the Level 2 Todo API
cd 02-ASPNET-Core/projects/todo-api

# 3. Restore packages and run
dotnet run
```

To build all six projects at once, from the repo root:

```bash
dotnet build DotNetForge.sln
```

Every project has its own `.csproj` file, so it also runs on its own with a bare `dotnet run` from its folder. No setup steps, no files to copy — for Levels 1–3. The Level 4 project (`auth-store-api`) needs 7 user-secrets first — see its README.

The API will print its local address, usually `http://localhost:5000` (check the console output for the real port — the Level 4 project, `auth-store-api`, has a `launchSettings.json` with an `http` profile pinned to `http://localhost:5000` and no HTTPS profile, so no fixed HTTPS port exists; the other projects have no `launchSettings.json`). Open that address in your browser, or send requests with the `.http` files in `tools/api-testing/`.

To run any example quickly, use the helper script:

```bash
bash scripts/run-examples.sh --help
```

On Windows PowerShell:

```powershell
.\scripts\run-examples.ps1 -Help
```

If a project needs a database, read its own `README.md` first. Level 3 uses SQLite, a single local file with no server. Level 4 caching can use in-memory cache, or Redis from `tools/docker/docker-compose.yml`.

## Contributing

I keep growing this roadmap with everyone who uses it. If you find a mistake, a bad example, or a hard sentence, you can help:

1. Open an issue and describe the problem in simple words.
2. Or fork the repo, fix it, and open a pull request.
3. Keep the style: simple English, short sentences, real code, no filler.

Small fixes are welcome. A fixed typo helps the next student.

Before you add a note, a task, or a project, read [CONTRIBUTING.md](CONTRIBUTING.md) — it has the note template, the length limits, and the checklist I use. If you want to know how I keep this repo alive, read [MAINTENANCE.md](MAINTENANCE.md). And if you want to see what I already got wrong and fixed, read [tools/what-i-got-wrong.md](tools/what-i-got-wrong.md).

## Last verified

I last checked this repo on **3 December 2026** (Cairo time). What I actually verified: all 428 internal links resolve (0 broken, checked by script); the 5 books live in `tools/resources/books.md` and `resources.md` links to the full book and course lists instead of repeating them; the new Microsoft Learn authentication link opens. Structure: 47 notes, every one ≤800 words by the CONTRIBUTING count (longest 794), each with exactly 3 callouts and a `TL;DR` heading; 12 static diagrams and 6 animated ones, all embedded in their notes; exams have 11 questions in Levels 1–5 and 13 in Level 6, matching their solutions and READMEs; the two renamed notes leave zero references to the old names. Build: `dotnet build DotNetForge.sln` passed with 0 warnings and 0 errors, the SignalR project (not in the solution) builds clean on its own, and the 34 xUnit tests passed 34/34 through the xUnit console runner (in-process, 7.159s). Live smoke tests passed too: auth login, `/me`, orders, products and dead-letters; capstone health and products; todo-api validation (empty title → 400, valid title → 201); SignalR login (correct → 200, wrong → 401); capstone order ownership (own order 200, second cancel 409, stock restored) and pagination overflow (empty page, not page 1's rows). The capstone migration applied cleanly to a fresh database, and the real health probe answered 200 with a live database and 503 with an unreachable one. `dotnet test` (VSTest) does not run in the assistant sandbox — its loopback traffic is redirected to the proxy — so I still verify `dotnet test` on a normal machine.

## License

DotNetForge is open source under the MIT License. See [LICENSE](LICENSE). You can use it, copy it, and share it freely. If it helps you, tell another student about it.

---

**Build slow. Build safe. Think the way I do.**
