# Level 2 — ASP.NET Core

Build real backend APIs with ASP.NET Core. This level takes you from "I can write C#" to "I can ship an API that other apps can use."

## Contents

Read the notes in order. Each note has a matching task and example.

1. [Minimal API vs Controller](notes/01-minimal-api-vs-controller.md) — options, trade-offs, senior decision
2. [Routing and Middleware](notes/02-routing-middleware.md) — routing and the middleware pipeline
3. [Dependency Injection](notes/03-dependency-injection.md) — dependency injection and service lifetimes
4. [Configuration and Logging](notes/04-configuration-logging.md) — configuration, the options pattern, and logging
5. [Validation and Error Handling](notes/05-validation-error-handling.md) — validation and one error shape
6. [API Design](notes/06-api-design.md) — REST API design, status codes, versioning

- [Tasks](tasks/) — one practical task per note: `task1.md` to `task6.md`
- [Examples](examples/) — one runnable example per note: `01-...cs` to `06-...cs`
- [Problems](problems/) — `easy.md` (5 problems) and `medium.md` (5 problems)
- [Project: todo-api](projects/todo-api/) — a complete Minimal API Todo app
- [Exam](exam.md) — 10 questions, with answers in [exam-solutions.md](exam-solutions.md)

## What You Will Learn

- When to use a Minimal API and when to use a controller.
- How routing and middleware move a request through your app.
- How dependency injection works, and the three service lifetimes.
- How configuration and logging work in each environment.
- How to validate input and return one clear error shape.
- How to design a clean REST API that clients can trust.

## How to Use This Level

1. Read the notes in order, 01 to 06. Each note starts with a real production problem, not with theory.
2. Run the example for the note you just read. Each example is a small, self-contained snippet. Read the comments, then change one thing and see what breaks.
3. Do the task for that note. Each task has acceptance criteria. Do not skip them.
4. Solve the problems in `problems/`. Easy first, then medium.
5. Build the Todo API project. It pulls everything together.
6. Take the exam. Check your answers in `exam-solutions.md`. If you score under 7, re-read the notes you missed.

## Files

| File | What it is |
| --- | --- |
| `notes/01-minimal-api-vs-controller.md` | Minimal API vs controller: options, trade-offs, senior decision |
| `notes/02-routing-middleware.md` | Routing and the middleware pipeline |
| `notes/03-dependency-injection.md` | Dependency injection and service lifetimes |
| `notes/04-configuration-logging.md` | Configuration, the options pattern, and logging |
| `notes/05-validation-error-handling.md` | Validation and one error shape |
| `notes/06-api-design.md` | REST API design, status codes, versioning |
| `tasks/task1.md` – `tasks/task6.md` | One practical task per note, in the same order |
| `examples/01-minimal-api-vs-controller.cs` – `examples/06-api-design.cs` | Small runnable snippets, one per note |
| `problems/easy.md` | 5 easy practice problems |
| `problems/medium.md` | 5 medium practice problems |
| `projects/todo-api/` | A complete Minimal API Todo app with tests you can run |
| `exam.md` | 10 questions: multiple choice, code reading, design |
| `exam-solutions.md` | Answers with short reasons |

## Prerequisites

- Level 1 (modern C#) or the same basics: records, nullable reference types, `async`/`await`.
- .NET 8 SDK installed. Check with `dotnet --version`.
- A tool to call APIs: `curl`, Postman, or your browser.

## Rules for This Level

- Simple English only. Short sentences. No magic.
- Every endpoint returns the right status code: 201 for create, 400 for bad input, 404 for not found.
- Every API returns one error shape. Never leak a stack trace to a client.
- Keep `Program.cs` thin. Move logic into services.
