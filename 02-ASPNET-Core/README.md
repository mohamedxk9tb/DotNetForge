# Level 2 — ASP.NET Core

![Level 2 icon](../assets/icons/level-2.svg)

I build real backend APIs with ASP.NET Core here. This level takes me from "I can write C#" to "I can ship an API that other apps can use."

## Level map

| # | Note | What I learn |
| --- | --- | --- |
| 00 | [Web Foundations](notes/00-web-foundations.md) | HTTP request and response, status codes, JSON, curl, `.http` files |
| 01 | [Minimal API vs Controller](notes/01-minimal-api-vs-controller.md) | Minimal APIs, controllers, filters, binding |
| 02 | [Routing and Middleware](notes/02-routing-middleware.md) | Routing and the middleware pipeline |
| 03 | [Dependency Injection](notes/03-dependency-injection.md) | Dependency injection and service lifetimes |
| 04 | [Configuration and Logging](notes/04-configuration-logging.md) | Configuration, the options pattern, and logging |
| 05 | [Validation and Error Handling](notes/05-validation-error-handling.md) | Validation and one error shape |
| 06 | [API Design](notes/06-api-design.md) | REST API design, status codes, versioning |

- [Tasks](tasks/) — one practical task per note: `task1.md` to `task6.md`
- [Examples](examples/) — one runnable example per note: `01-...cs` to `06-...cs`
- [Problems](problems/) — `easy.md` (5 problems) and `medium.md` (5 problems)
- [Project: todo-api](projects/todo-api/) — a complete Minimal API Todo app
- [Exam](exam.md) — 11 questions, with answers in [exam-solutions.md](exam-solutions.md)

## Tasks

| Task | Title |
| --- | --- |
| [Task 1](tasks/task1.md) | Build the Same API Twice |
| [Task 2](tasks/task2.md) | Build a Middleware Pipeline You Can Trace |
| [Task 3](tasks/task3.md) | Fix the Lifetimes |
| [Task 4](tasks/task4.md) | Config in Three Environments |
| [Task 5](tasks/task5.md) | One Error Shape for the Whole API |
| [Task 6](tasks/task6.md) | Design a Clean REST API |

## Assumes

- Level 1 (modern C#) or the same basics: records, nullable reference types, `async`/`await`.
- .NET 10 SDK installed. I check with `dotnet --version`.
- A tool to call APIs: `curl`, Postman, or my browser. Note 00 teaches `curl` and the ready-made `.http` files in `tools/api-testing/`.

## Unlocks

- Level 3 (EF Core): I replace the in-memory todo store with a real database.
- Level 4 (Backend Skills): I add auth, caching, and background jobs to an API like this one.

## After this level I can

- Choose between a Minimal API and a controller, and keep one style per route group — by default, one style per project.
- Read and build a middleware pipeline in the right order.
- Register services with the right lifetime — scoped per request, never per user.
- Read config with the options pattern and log with levels, without leaking secrets.
- Validate input and return one error shape: `{ Error, Errors? }`.
- Design a clean REST API that clients can trust: nouns, status codes, pagination, versioning.

## How I use this level

1. I read the notes in order, 00 to 06. Each note starts with a real production problem, not with theory.
2. I run the example for the note I just read. Each example is a small snippet in a project from `dotnet new web`. I replace the contents of the template's `Program.cs` with the snippet — I never paste it next to the template code, or the file has two `Program` bodies and does not build. The same rule holds for every Try-it step in this level: replace the template's `Program.cs` contents with the code in the note. I read the comments, then I change one thing and see what breaks.
3. I do the task for that note. Each task has acceptance criteria. I do not skip them.
4. I solve the problems in `problems/`. Easy first, then medium.
5. I build the Todo API project. It pulls everything together.
6. I take the exam and check my answers in `exam-solutions.md`. If I score under 7, I re-read the notes I missed.

## Files

| File | What it is |
| --- | --- |
| `notes/00-web-foundations.md` | HTTP request and response, status codes, JSON, curl, `.http` files |
| `notes/01-minimal-api-vs-controller.md` | Minimal API vs controller: options, trade-offs, my decision |
| `notes/02-routing-middleware.md` | Routing and the middleware pipeline |
| `notes/03-dependency-injection.md` | Dependency injection and service lifetimes |
| `notes/04-configuration-logging.md` | Configuration, the options pattern, and logging |
| `notes/05-validation-error-handling.md` | Validation and one error shape |
| `notes/06-api-design.md` | REST API design, status codes, versioning |
| `tasks/task1.md` – `tasks/task6.md` | One practical task per note, in the same order |
| `examples/01-minimal-api-vs-controller.cs` – `examples/06-api-design.cs` | Small runnable snippets, one per note |
| `problems/easy.md` | 5 easy practice problems |
| `problems/medium.md` | 5 medium practice problems |
| `projects/todo-api/` | A complete Minimal API Todo app (no test project yet) |
| `exam.md` | 11 questions: multiple choice, code reading, design |
| `exam-solutions.md` | Answers with short reasons |

## Rules for this level

- Simple English only. Short sentences. No magic.
- Every endpoint returns the right status code: 201 for create, 400 for bad input, 404 for not found.
- Every API returns one error shape, `{ Error, Errors? }`. I never leak a stack trace to a client.
- I keep `Program.cs` thin. I move logic into services.
- I verified the build on 3 December 2026: `dotnet build DotNetForge.sln` passed with 0 warnings and 0 errors in 7.26s, and the 34 xUnit tests passed 34/34 through the xUnit console runner (in-process, 7.159s). `dotnet test` (VSTest) does not run in the assistant sandbox, so I verify `dotnet test` on a normal machine too.

## How to run an example

Each example is a snippet, not a full app. I create a project once, then replace `Program.cs` with the example file:

```bash
dotnet new web -n MyExample
cd MyExample
dotnet run
```

For the project, I go to `projects/todo-api` and run:

```bash
dotnet run
```

Next: [Level 3 — Data with EF Core](../03-EF-Core-Data/README.md)

## Last verified

Last verified: 3 December 2026 — build passed with 0 warnings and 0 errors, 34/34 tests passed through the xUnit console runner, links open, structure matches the folders (.NET 10.0.404).
