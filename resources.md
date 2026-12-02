# Resources

Extra material to go deeper. It supports the roadmap. It does not replace it.

## How to Use These

1. Read the roadmap first. Follow the five levels in order.
2. Use a course or a book only when a level tells you to go deeper, or when you are stuck on one idea.
3. Books and courses are deep dives. They give you more detail on one topic. They are not a shortcut past the notes, tasks, and projects.
4. Do not read everything at once. Pick one resource. Finish it. Then come back to the code.
5. All links below were checked and open at the time this file was written. If a link breaks later, search the title on the same site.

## Microsoft Learn Paths

These are the official Microsoft learning paths. They are free. Start here when you want guided lessons from Microsoft.

- **ASP.NET Core learning path** — Build a web app with ASP.NET Core, step by step. Best for Level 2. See `tools/resources/courses.md`.
- **EF Core learning path** — Microsoft has no single EF Core learning path, so use the EF Core learning module plus the official EF Core docs instead. Best for Level 3. See `tools/resources/courses.md`.
- **C# learning path** — Learn C# from the start with Microsoft. Best for Level 1. See `tools/resources/courses.md`.

Full list with links: [`tools/resources/courses.md`](tools/resources/courses.md).

## Free Courses

Free video and text courses for C#, ASP.NET Core, and backend APIs. Best for learners who like to watch or follow along.

- **freeCodeCamp — Foundational C# with Microsoft** — Free C# course made with Microsoft. Best for Level 1.
- **freeCodeCamp — Back End Development and APIs** — Free course on APIs and backend basics. Best for Level 2.
- **Microsoft Learn — Build a web API with ASP.NET Core** — Free short module. Build a real API. Best for Level 2.

Full list with links: [`tools/resources/courses.md`](tools/resources/courses.md).

## Books

A short list. Each book is a deep dive for one part of backend work. Read one book at a time, after the matching level.

- **Clean Code** by Robert C. Martin (1st edition, 2008) — Write code that other people can read and change. Best for Level 1.
- **Designing Data-Intensive Applications** by Martin Kleppmann (1st edition, 2017) — How databases, storage, and data systems really work. Best for Level 3.
- **The Pragmatic Programmer** by David Thomas and Andrew Hunt (20th Anniversary Edition, 2nd edition, 2019) — Practical habits for a working programmer. Best for Level 1.
- **Release It!** by Michael T. Nygard (2nd edition, 2018) — How to design software that survives real production. Best for Level 5.
- **Domain-Driven Design Distilled** by Vaughn Vernon (1st edition, 2016) — A short, clear start to domain-driven design. Best for Level 5.

Full list with notes: [`tools/resources/books.md`](tools/resources/books.md).

## Which Database I Use, and Why

I use two databases in this track, and I use each one for a different job. I picked them on purpose, and I do not mix them in one project.

**SQL Server is the database I learn for real work.** Most backend jobs around me — in Egypt, in ITI training, and in the companies that hire .NET developers here — run on SQL Server. When I learn SQL Server, I learn the database my future team already uses: its tools, its SQL words (`TOP`, `OFFSET` / `FETCH`), and the way it behaves under real load. That is why I treat SQL Server as the learning database of this track, even though the notes start with SQLite so I can begin with no setup.

**SQLite is the database I run while I learn, and the database I keep for small work.** It is one local file, with no server, no install, and no password. I use it in the Level 3 notes and project, in the Level 5 capstone by default, and in my fast tests, because I can start it at once with `dotnet run` and throw it away when I am done.

| Database | When I use it | When I do not use it |
|---|---|---|
| **SQL Server** | Learning for a job; any real server app; the Level 6 Testcontainers tests against a real SQL Server container; the capstone when I run `docker-compose.yml` | When I need zero setup to start learning — then I use SQLite first and switch later |
| **SQLite** | The Level 3 notes and store-api project; the capstone by default (`shop.db`); small local projects; fast tests with a throwaway file | Real multi-user apps; any data that must survive outside one machine; anything with real users and real traffic |
| **PostgreSQL** | I do not use it in this track. I reach for it when a job or a project needs it — it is a strong open-source server database, and my EF Core code moves to it the same way it moves to SQL Server | I do not pick it just because it is popular. SQL Server is the database my audience meets at work, so SQL Server is the one I learn here |

Why each one sits where it sits in this repo:

- **Level 3 uses SQLite first** because the goal of Level 3 is EF Core, not server setup. I change the database in one place — the `UseSqlite` call — and the models, queries, and transactions stay the same. When I am ready, I switch that one call to `UseSqlServer` and run the migrations again. I wrote the steps in `03-EF-Core-Data/README.md`.
- **The capstone uses SQLite by default and SQL Server in compose** because I want the final project to run at once with `dotnet run`, and still show the real server path. The connection string name is `ShopDb` in both cases, and it always comes from configuration, never hard-coded.
- **Level 6 tests against a real SQL Server container** with Testcontainers, because a test that checks migrations and real database behavior must run on the real database, not on a file.

I keep one rule across all of it: one project, one database. I pick it, I name it in the project `README.md`, and I keep the connection string in configuration.

## Words You Do Not Know

If a term in the notes is new to you, check the glossary first: [`tools/glossary.md`](tools/glossary.md). It defines every hard term in this repo in one simple line.
