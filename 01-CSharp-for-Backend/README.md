# Level 1 — Modern C# for Backend

![Level 1 icon](../assets/icons/level-1.svg)

I learn modern C# as a backend tool here. No desktop. No GUI. Only the C# I need to build APIs and services.

## Level map

| # | Note | What I learn |
| --- | --- | --- |
| 00 | [The C# I Need Before Level 2](notes/00-csharp-you-need.md) | interfaces, attributes, generics, properties, inheritance, object initializers |
| 01 | [Types and Nullable](notes/01-types-and-nullable.md) | types, null, `?`, `??`, guards |
| 02 | [Records and Immutability](notes/02-records-and-immutability.md) | records, `with`, value equality, `OrderStatus` enum |
| 03 | [LINQ and Collections](notes/03-linq-collections.md) | LINQ, lazy evaluation, `Where`, `GroupBy` |
| 04 | [Async and Await](notes/04-async-await.md) | async, await, `Task`, `WhenAll`, cancellation |
| 05 | [Exceptions](notes/05-exceptions.md) | exceptions, custom exceptions, `TryParse`, rethrow, `Result<T>` |
| 06 | [Pattern Matching](notes/06-pattern-matching.md) | switch expressions, property and type patterns |

- [Tasks](tasks/) — one practical task per note: `task1.md` to `task6.md`
- [Examples](examples/) — one runnable example per note: `01-...cs` to `06-...cs`
- [Problems](problems/) — `easy.md` (5 problems) and `medium.md` (5 problems)
- [Project: order-processor](projects/order-processor/) — a console app that uses all six topics together
- [Exam](exam.md) — 11 questions, with answers in [exam-solutions.md](exam-solutions.md)

## Tasks

| Task | Title |
| --- | --- |
| [Task 1](tasks/task1.md) | Types and Nullable |
| [Task 2](tasks/task2.md) | Records and Immutability |
| [Task 3](tasks/task3.md) | LINQ and Collections |
| [Task 4](tasks/task4.md) | Async and Await |
| [Task 5](tasks/task5.md) | Exceptions |
| [Task 6](tasks/task6.md) | Pattern Matching |

## Assumes

- Basic C# syntax: variables, methods, classes, loops, if statements.
- .NET 10 SDK installed. A code editor — VS Code is enough.
- No database or web framework is needed for this level.

## Unlocks

- Level 2 (ASP.NET Core): I write endpoints in C# that use records, nullable types, async, and exceptions from this level.
- Level 3 (EF Core): I query a database with the LINQ from this level.

## After this level I can

- Use types and nullable reference types to stop null crashes before they reach production.
- Use records and immutability to stop shared data from changing by accident.
- Use LINQ to write short, clear queries over collections instead of long loops.
- Use async and await so my server can handle many waiting requests at once.
- Use exceptions correctly: catch what I can handle, log the rest, never hide a failure.
- Use pattern matching to replace long if-else chains with clear rules.

## How I use this level

1. I read one note at a time, in order. The notes build on each other.
2. I run the matching example: I create a console project once, then replace `Program.cs` with the example file. The `examples/` folder has no project file, so `dotnet run` inside it does not work.
3. I do the matching task. I build the small thing. I do not just read it.
4. I try the problems in `problems/`. Easy first, then medium.
5. I finish the `order-processor` project. It uses all six topics together.
6. I take the exam in `exam.md` and check my answers in `exam-solutions.md`.

I do not skip the tasks. Reading about async is not the same as writing async code that works.

## File list

| File | What it is |
| --- | --- |
| `README.md` | This file |
| `exam.md` | 11 questions: 4 multiple choice, 3 code reading, 4 design questions |
| `exam-solutions.md` | Answers with short reasons |
| `notes/00-csharp-you-need.md` | The C# tools Level 2 and Level 3 use: interfaces, attributes, generics, properties, inheritance, object initializers |
| `notes/01-types-and-nullable.md` | Types, null, `?`, `??`, guards |
| `notes/02-records-and-immutability.md` | Records, `with`, value equality |
| `notes/03-linq-collections.md` | LINQ, lazy evaluation, `Where`, `GroupBy` |
| `notes/04-async-await.md` | Async, await, `Task`, `WhenAll`, cancellation |
| `notes/05-exceptions.md` | Exceptions, custom exceptions, `TryParse`, rethrow |
| `notes/06-pattern-matching.md` | Switch expressions, property and type patterns |
| `tasks/task1.md` – `tasks/task6.md` | One practical task per note, in the same order |
| `examples/01-types-and-nullable.cs` – `examples/06-pattern-matching.cs` | One runnable example per note |
| `problems/easy.md` | 5 easy problems |
| `problems/medium.md` | 5 medium problems |
| `projects/order-processor/` | A small console app that uses all six topics |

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

Note: the code in this level targets .NET 10 with nullable enabled. I verified the build on 3 December 2026: `dotnet build DotNetForge.sln` from the repo root passed with 0 warnings and 0 errors in 7.26s, and the 34 xUnit tests passed 34/34 through the xUnit console runner (in-process, 7.159s). `dotnet test` (VSTest) does not run in the assistant sandbox, so I verify `dotnet test` on a normal machine too. The SDK version is 10.0.115, pinned in `global.json`.

Next: [Level 2 — ASP.NET Core](../02-ASPNET-Core/README.md)

## Last verified

Last verified: 3 December 2026 — build passed with 0 warnings and 0 errors, 34/34 tests passed through the xUnit console runner, links open, structure matches the folders (.NET 10.0.404).
