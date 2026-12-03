# Level 4 — Real Backend Skills

![Level 4 icon](../assets/icons/level-4.svg)

This level is about the skills that make an API safe, fast, and ready for real users.

Levels 1 to 3 taught me C#, ASP.NET Core, and EF Core. Now I learn what happens after the basic API works. Real users log in. Real users try to break things. Real traffic is heavy. Real data must stay safe.

## Level map

| | |
|---|---|
| **Assumes** | I finished Level 3: EF Core, migrations, relationships, transactions, pagination. |
| **Unlocks** | Level 5 (clean architecture, CQRS, logging, testing, Docker, production). |
| **After this level I can** | Log users in with JWT, control who can do what, cache safely, run slow work in the background, accept file uploads safely, serve files safely, and protect my API from abuse. I also spot JWT traps, cache invalidation bugs, and failed jobs that vanish silently. |

## Contents

I read the notes in order. Notes 07–10 are the second half of notes 01, 03, 04, and 05, and they share those notes' tasks. Each of notes 01–06 has a matching task and a code snippet.

1. [JWT Auth](notes/01-jwt-auth.md) — I log users in with JWT tokens, and I keep tokens safe
2. [JWT Traps](notes/07-jwt-traps.md) — the second half of note 01: ClockSkew, claim mapping, and the clock (task 1)
3. [Roles and Authorization](notes/02-roles-authorization.md) — I control who can do what
4. [Caching with Redis](notes/03-caching-redis.md) — I make the API fast with caching
5. [Caching: Invalidation and Stampedes](notes/08-caching-invalidation.md) — the second half of note 03: clear on write and the stampede lock (task 3)
6. [Background Jobs](notes/04-background-jobs.md) — I run slow work in the background
7. [Background Jobs: Retry and Dead-Letter Queue](notes/09-background-jobs-retry.md) — the second half of note 04: retries and failed jobs I can see (task 4)
8. [File Upload](notes/05-file-upload.md) — I accept file uploads safely
9. [File Download, Storage, and Limits](notes/10-file-download-storage.md) — the second half of note 05: serve, store, and cap files (task 5)
10. [Rate Limiting](notes/06-rate-limiting.md) — I protect the API from abuse

- [Tasks](tasks/) — one practical task per note for notes 01–06: `task1.md` to `task6.md`. Notes 07–10 share the task of their first half.
- [Examples](examples/) — one code snippet per note: `01-...cs` to `06-...cs`. Snippets, not runnable projects: I copy them into a project to run them.
- [Problems](problems/) — `easy.md` (5 problems) and `medium.md` (5 problems)
- [Project: auth-store-api](projects/auth-store-api/) — JWT login, roles, cached product list, rate-limited login, and safe file upload
- [Exam](exam.md) — 11 questions, with answers in [exam-solutions.md](exam-solutions.md)
- [Tests](../tests/DotNetForge.Tests/) — xUnit tests for the store-api project from Level 3. These tests cover that Level 3 project, not a Level 4 project — they are listed here because Level 4 builds on the same store API. I run them with `dotnet test` from the repo root.

## Tasks

| Task | Title |
| --- | --- |
| [Task 1](tasks/task1.md) | Add JWT Login to a Store API |
| [Task 2](tasks/task2.md) | Add Roles: Admin vs User |
| [Task 3](tasks/task3.md) | Cache the Product List |
| [Task 4](tasks/task4.md) | Move Email to a Background Job |
| [Task 5](tasks/task5.md) | Safe Product Image Upload |
| [Task 6](tasks/task6.md) | Add Rate Limiting |

## What I will learn

- How I log users in with JWT tokens, and how I keep tokens safe.
- How I spot the JWT traps: the 5-minute ClockSkew, the claim mapping that hides `sub`, and the clock I cannot test.
- How I control who can do what, with roles and authorization.
- How I make an API fast with caching, and how I clear the cache at the right time.
- How I stop 100 requests from rebuilding the cache at once.
- How I run slow work in the background, without blocking the user.
- How I retry a failed job three times, and where a job goes after three failures.
- How I accept file uploads safely, without letting attackers upload dangerous files.
- How I serve an uploaded file safely, and how I stop uploads from filling the disk.
- How I protect my API from abuse, with rate limiting.

After this level, I can build an API that is not only working, but also secure and stable.

## How I use this level

1. I read one note at a time. I do not rush.
2. I read the code in the note, then I open the matching snippet file in `examples/`.
3. I do the matching task in `tasks/`. A task takes 30 to 60 minutes.
4. I try the problems in `problems/`. I start with easy, then I try medium.
5. I build the project in `projects/auth-store-api/`. It puts the ideas together: JWT + roles + caching, plus a rate limit on login, a safe image upload, and a background worker that sends order emails, with retries and a dead-letter queue. The pattern lives in notes 04 and 09 and task 4.
6. I take the exam in `exam.md`. I check my answers in `exam-solutions.md`.

I work in order: 01, 07, 02, 03, 08, 04, 09, 05, 10, 06. Each note builds on the one before it.

## Files in this level

```
04-Backend-Skills/
  README.md
  exam.md
  exam-solutions.md
  notes/
    01-jwt-auth.md
    02-roles-authorization.md
    03-caching-redis.md
    04-background-jobs.md
    05-file-upload.md
    06-rate-limiting.md
    07-jwt-traps.md
    08-caching-invalidation.md
    09-background-jobs-retry.md
    10-file-download-storage.md
  tasks/
    task1.md
    task2.md
    task3.md
    task4.md
    task5.md
    task6.md
  examples/
    01-jwt-auth.cs
    02-roles-authorization.cs
    03-caching-redis.cs
    04-background-jobs.cs
    05-file-upload.cs
    06-rate-limiting.cs
  problems/
    easy.md
    medium.md
  projects/
    auth-store-api/
      README.md
      Program.cs
      AuthService.cs
      CacheService.cs
      DeadLetterQueue.cs
      EmailWorker.cs
      JobQueue.cs
      AuthStoreApi.csproj
      appsettings.json
      Properties/
```

## Security warning — I read this first

I never commit real secrets to GitHub. I never put a real password, API key, or JWT secret in my code.

- I use User Secrets in development: `dotnet user-secrets set "Jwt:Key" "your-dev-secret"`.
- I use environment variables in production.
- I use a long random secret, at least 32 characters.
- I keep JWT tokens short-lived. Fifteen minutes is a good start.
- I never trust client input. I always check it on the server.
- I never store a plain password. I store only a strong hash.

The code in this level uses demo secrets and demo users. It is for learning only. It is not ready for real production use. A real system also needs refresh tokens, token revoke, HTTPS everywhere, and a real user store.

## What I need

- .NET 10 SDK
- A code editor, such as Visual Studio Code
- Basic knowledge of ASP.NET Core Minimal APIs and EF Core from Levels 2 and 3
- Redis is optional. The caching snippets work with in-memory cache too. I can install Redis later, when I am ready.

## Time

I plan about ten days. One note per day, and one task per day while tasks last. Then one day for the project, and one day for the exam and review.

Next: [Level 5 — Architecture and Production](../05-Architecture-Production/README.md)

## Last verified

Last verified: 3 December 2026 — build passed with 0 warnings and 0 errors, 33/33 tests passed through the xUnit console runner, links open, structure matches the folders (.NET 10.0.404).
