# Level 1 - Modern C# for Backend

## Contents

Read the notes in order. Each note has a matching task and example.

1. [Types and Nullable](notes/01-types-and-nullable.md) — types, null, `?`, `??`, guards
2. [Records and Immutability](notes/02-records-and-immutability.md) — records, `with`, value equality
3. [LINQ and Collections](notes/03-linq-collections.md) — LINQ, lazy evaluation, `Where`, `GroupBy`
4. [Async and Await](notes/04-async-await.md) — async, await, `Task`, `WhenAll`, cancellation
5. [Exceptions](notes/05-exceptions.md) — exceptions, custom exceptions, `TryParse`, rethrow
6. [Pattern Matching](notes/06-pattern-matching.md) — switch expressions, property and type patterns

- [Tasks](tasks/) — one practical task per note: `task1.md` to `task6.md`
- [Examples](examples/) — one runnable example per note: `01-...cs` to `06-...cs`
- [Problems](problems/) — `easy.md` (5 problems) and `medium.md` (5 problems)
- [Project: order-processor](projects/order-processor/) — a console app that uses all six topics together
- [Exam](exam.md) — 10 questions, with answers in [exam-solutions.md](exam-solutions.md)

## What this level is

This level teaches modern C# as a backend tool. No desktop. No GUI. Only the C# you need to build APIs and services.

You learn by reading a real production problem first, then the options, then my decision. Each note ends with what can go wrong and how I would review the code in a PR.

## What you will learn

After this level, you can:

- Use types and nullable reference types to stop null crashes before they reach production.
- Use records and immutability to stop shared data from changing by accident.
- Use LINQ to write short, clear queries over collections instead of long loops.
- Use async and await so your server can handle many waiting requests at once.
- Use exceptions correctly: catch what you can handle, log the rest, never hide a failure.
- Use pattern matching to replace long if-else chains with clear rules.

## Prerequisites

- .NET 10 SDK installed.
- A code editor. VS Code is enough.
- Basic C# syntax: variables, methods, classes, loops, if statements.
- No database or web framework is needed for this level.

## How to use this level

1. Read one note at a time, in order. The notes build on each other.
2. Run the matching example: `dotnet run` inside the example folder, or copy the file into a new console project.
3. Do the matching task. Build the small thing. Do not just read it.
4. Try the problems in `problems/`. Start with easy, then medium.
5. Finish the `order-processor` project. It uses all six topics together.
6. Take the exam in `exam.md`. Check your answers in `exam-solutions.md`.

Do not skip the tasks. Reading about async is not the same as writing async code that works.

## File list

- `README.md` - this file.
- `exam.md` - 10 questions: 4 multiple choice, 3 code reading, 3 design questions.
- `exam-solutions.md` - answers with short reasons.
- `notes/01-types-and-nullable.md` - types, null, `?`, `??`, guards.
- `notes/02-records-and-immutability.md` - records, `with`, value equality.
- `notes/03-linq-collections.md` - LINQ, lazy evaluation, `Where`, `GroupBy`.
- `notes/04-async-await.md` - async, await, `Task`, `WhenAll`, cancellation.
- `notes/05-exceptions.md` - exceptions, custom exceptions, `TryParse`, rethrow.
- `notes/06-pattern-matching.md` - switch expressions, property and type patterns.
- `tasks/task1.md` to `tasks/task6.md` - one practical task per note, in the same order.
- `examples/01-types-and-nullable.cs` to `examples/06-pattern-matching.cs` - one runnable example per note.
- `problems/easy.md` - 5 easy problems.
- `problems/medium.md` - 5 medium problems.
- `projects/order-processor/` - a small console app that uses all six topics.

## How to run an example

Create a console project once, then replace `Program.cs` with the example file:

```bash
dotnet new console -n MyExample
cd MyExample
dotnet run
```

For the project, go to `projects/order-processor` and run:

```bash
dotnet run
```

Note: the code in this level was written for .NET 10 with nullable enabled. It builds clean with `dotnet build DotNetForge.sln` from the repo root (use .NET 10 SDK 10.0.115, pinned in `global.json`).
