# Level 4 — Real Backend Skills

Welcome to Level 4. This level is about the skills that make an API safe, fast, and ready for real users.

Levels 1 to 3 taught you C#, ASP.NET Core, and EF Core. Now you learn what happens after the basic API works. Real users log in. Real users try to break things. Real traffic is heavy. Real data must stay safe.

This level is practical. Every note starts with a real production problem. You will see options, trade-offs, and a senior decision. Then you will write code, test it, and review it like a senior engineer.

## Contents

Read the notes in order. Each note has a matching task and example.

1. [JWT Auth](notes/01-jwt-auth.md) — log users in with JWT tokens, and keep tokens safe
2. [Roles and Authorization](notes/02-roles-authorization.md) — control who can do what
3. [Caching with Redis](notes/03-caching-redis.md) — make the API fast with caching
4. [Background Jobs](notes/04-background-jobs.md) — run slow work in the background
5. [File Upload](notes/05-file-upload.md) — accept file uploads safely
6. [Rate Limiting](notes/06-rate-limiting.md) — protect the API from abuse

- [Tasks](tasks/) — one practical task per note: `task1.md` to `task6.md`
- [Examples](examples/) — one runnable example per note: `01-...cs` to `06-...cs`
- [Problems](problems/) — `easy.md` (5 problems) and `medium.md` (5 problems)
- [Project: auth-store-api](projects/auth-store-api/) — puts all the ideas together
- [Exam](exam.md) — 10 questions, with answers in [exam-solutions.md](exam-solutions.md)

## What You Will Learn

- How to log users in with JWT tokens, and how to keep tokens safe.
- How to control who can do what, with roles and authorization.
- How to make an API fast with caching, and how to clear the cache at the right time.
- How to run slow work in the background, without blocking the user.
- How to accept file uploads safely, without letting attackers upload dangerous files.
- How to protect your API from abuse, with rate limiting.

After this level, you can build an API that is not only working, but also secure and stable.

## How to Use This Level

1. Read one note at a time. Do not rush.
2. Read the code in the note, then open the matching example file in `examples/`.
3. Do the matching task in `tasks/`. A task takes 30 to 60 minutes.
4. Try the problems in `problems/`. Start with easy, then try medium.
5. Build the project in `projects/auth-store-api/`. It puts all the ideas together.
6. Take the exam in `exam.md`. Check your answers in `exam-solutions.md`.

Work in order: 01, then 02, then 03, and so on. Each note builds on the one before it.

## Files in This Level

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
```

## Security Warning — Read This First

Never commit real secrets to GitHub. Never put a real password, API key, or JWT secret in your code.

- Use User Secrets in development: `dotnet user-secrets set "Jwt:Key" "your-dev-secret"`.
- Use environment variables in production.
- Use a long random secret, at least 32 characters.
- Keep JWT tokens short-lived. Fifteen minutes is a good start.
- Never trust client input. Always check it on the server.
- Never store a plain password. Store only a strong hash.

The code in this level uses demo secrets and demo users. It is for learning only. It is not ready for real production use. A real system also needs refresh tokens, token revoke, HTTPS everywhere, and a real user store.

## What You Need

- .NET 8 SDK
- A code editor, such as Visual Studio Code
- Basic knowledge of ASP.NET Core Minimal APIs and EF Core from Levels 2 and 3
- Redis is optional. The caching examples work with in-memory cache too. You can install Redis later, when you are ready.

## Time

Plan about one week. One note and one task per day. Then one day for the project, and one day for the exam and review.

Good luck. Build slow, build safe, and think like a senior.
