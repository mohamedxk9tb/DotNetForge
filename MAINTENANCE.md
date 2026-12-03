# Maintenance

I keep this roadmap alive after I write it. Links rot, versions move, and new flaws show up. This file says how I check the repo, how I raise the .NET version, and what I do when I find a new technical flaw. I do this work on a fixed rhythm, not when I happen to remember it.

## The Rhythm: Every 3 Months

Every 3 months, I do one full review of the whole repo. I check three things:

1. **Links.** I open every link in `resources.md`, `tools/resources/books.md`, and `tools/resources/courses.md`. A link that no longer opens gets fixed or removed. I never leave a dead link in place.
2. **Versions.** I check the .NET version, the package versions, and the docs I point to. If a version I teach is out of support, I plan the upgrade (see below). I do not teach an unsupported version as if it were current.
3. **Structure.** I check that every level `README.md` still matches its real folders, that every note is still linked from its level table, and that every `.http` file still matches a real endpoint.

I write the date of the review down when I finish it. The review is not done until the stamps are updated (see below).

## The "Last verified" Stamp

Every level has a "Last verified" stamp in its own `README.md`, and the root `README.md` has one for the whole repo. The stamp is one line:

```markdown
Last verified: 3 December 2026 — build passed with 0 warnings and 0 errors, 34/34 tests passed through the xUnit console runner, links open, structure matches the folders.
```

I update the stamp with every review. I write the date, and I write what I actually checked in that review — links, structure, versions, or a build. I never write "verified" for a check I did not run. If I did not build the code in that review, I say so in the same line — the root `README.md` states what it checked, including the build, instead of saying "code not built here".

When I change one level between reviews — a new note, a fixed example, a new task — I update that level's stamp on the same day, with the date and what changed. The stamp always tells the truth about the last time a human looked at that level.

## How I Raise the .NET Version

When a new .NET LTS version comes out, or when the version I teach reaches the end of its support, I raise the version in three places, in this order:

1. **`global.json`** — I change the SDK version to the new one. I keep `rollForward` set to `latestPatch`, so a small patch update never breaks the build.
2. **`Directory.Build.props`** — I change `<TargetFramework>` to the new version (for example, `net10.0` to `net12.0`) and `<LangVersion>` to match it. This one file sets the version for every project in the repo, so I change it in one place only.
3. **The packages** — I raise every `Microsoft.EntityFrameworkCore.*`, `Microsoft.AspNetCore.*`, and test package to the version that matches the new .NET. I do this in every `.csproj` file. I never mix versions: all packages move together, in one change.

Then I check the rest:

- I run `dotnet build DotNetForge.sln` from the root. It must pass with no errors.
- I run `dotnet test` from the root. Every test must pass.
- I search the repo for the old version number (for example, `net10.0` or `.NET 10`) and I update every hit: level READMEs, project READMEs, `resources.md`, and the badges in the root `README.md`.
- I update the "Last verified" stamps with the new version and the date.

I never raise the version in one project and leave the rest behind. One version, whole repo, one change.

### A note on `TreatWarningsAsErrors`

`TreatWarningsAsErrors` is `true` in `Directory.Build.props`, since 2 December 2026. A warning fails the build. I do not silence a warning to make the build pass: I fix the code that warns. When I raise the .NET version, I keep it `true` — a new version must not bring back silent warnings.

## How I Handle a New Technical Flaw

A technical flaw is a wrong claim, wrong code, a broken example, a bad task, or a security hole I find in the repo. When I find one, I follow this order:

1. **I log it first.** I add an entry to [`tools/what-i-got-wrong.md`](tools/what-i-got-wrong.md): what I did wrong, what I learned, and the rule that stops it from happening again. I write the log before I touch the fix.
2. **I fix it.** I change the code, the note, or the task. One flaw, one fix. I do not mix a fix with new content.
3. **I check the same flaw everywhere.** If the flaw is a pattern — a bad query shape, a missing transaction, a hard-coded secret — I search the whole repo for the same pattern and I fix every hit, not just the one I found first.
4. **I test the fix.** I run the build and the tests. A fix I did not run is a fix I did not make.
5. **I update the stamp.** I update the "Last verified" stamp of every level I touched, with the date and what I fixed.

I never fix a flaw quietly. If I found it, the next reader can find it too — the log entry is how I prove I learned from it.

## What I Do Not Change in Maintenance

- I do not redesign the levels, rename a level, or move a note during a maintenance review. That is new content, not maintenance.
- I do not add a new database, a new cloud service, or a new tool in a maintenance pass. I only fix what is already there.
- I do not delete a note because it feels old. I update it, or I mark it clearly as out of date and say what replaced it.
