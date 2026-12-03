# Contributing to DotNetForge

I built this roadmap while learning backend myself, and I keep growing it with everyone who uses it. If you find a mistake, a bad example, or a hard sentence, you can help me fix it. This file says how I add new content, so your change fits the repo the way I write it.

## The Rules I Never Break

- **I write as myself.** Every new text is in my voice, first person: "I tried this", "I decided that". I never write as an outside expert ("a senior would do this") and never as an institution talking about "the student" from outside.
- **Simple English only.** Short sentences. Simple words. No Arabic in the content.
- **No idioms.** I say what I mean in plain words. If a phrase needs a dictionary, I rewrite it.
- **One term per idea.** I use one word for one idea, every time, in the whole repo. When I use a hard term, I define it in one simple line in [`tools/glossary.md`](tools/glossary.md) first.
- **Real code, no filler.** Every example must run. Every claim must come from something I tried.
- **No secrets, ever.** No password, token, key, or connection string with a real password in any file. Dev passwords live in environment variables or User Secrets, never in a committed file.
- **No meta files in the repo.** I keep no build plan, no audit report, and no private note inside the repo. Planning notes stay outside it.
- **One GitHub Actions workflow, and I keep it minimal.** I have one workflow, and it runs on every push: it builds the solution, runs the tests, and builds the SignalR project on its own. It does no deploy, and it uses no secret. I add no second workflow.

## How I Add a New Note

A note teaches one idea. I follow the same template every time, in this order:

1. **TL;DR** — one or two lines. What I will know after reading this note.
2. **The problem I hit** — a real problem I ran into, in my own words. No theory first. The reader must feel the pain before the fix.
3. **How it works** — the fix, with code I ran myself. I show the bad code first, then the good code, and I say why the good code is better.
4. **What can go wrong** — the traps I hit, or the traps I can see coming. Each trap is one short line.
5. **When-to-use table** — a small table: situation in the first column, my choice in the second. No long text here.
6. **Try it** — numbered steps the reader can do in five minutes on their own machine.
7. **Exit checklist** — checkboxes. The note is done only when every box is true.
8. **Exactly 3 callouts, no more.** I use the same three, in the same order:
   - 💡 **Why this matters:** right after "How it works".
   - ⚠️ **Watch out:** inside "What can go wrong".
   - 📌 **Remember:** right before the exit checklist.

I never add a fourth callout, and I never skip one of the three.

### Length limits

- A concept note is **300–600 words**. That is enough for one idea.
- **800 words is the hard maximum.** If my draft passes 800 words, I split it into two notes. I count the words in the note body, not the code.

### Diagrams

- I draw a complex flow as an SVG in `assets/`, and I embed it in its note with a short "Read the diagram" walkthrough that points at its parts step by step. A diagram no note shows is a diagram no reader sees.
- I use Mermaid only for a simple linear diagram inside a note — one straight chain of steps, no branches.
- I never draw the same idea twice in two systems: one diagram, one source, and the note text matches it.

### Where a note lives

I put the note in the right level folder, under `notes/`, with the next number in the series (`07-my-topic.md`). Then I add one row for it in the level `README.md` table, in the same order as the tasks and examples.

## How I Add a New Task

A task is practice, not teaching. I do not explain the idea again — the note already did that. A task has only three parts:

1. **Goal** — one short paragraph. What the reader will build or prove, and how they will know it works.
2. **Steps** — numbered, in order. Each step is one action. I name the file the reader must create or change.
3. **Acceptance criteria** — checkboxes. A task is done only when every item is true.

I link the task to its note at the top ("Related note: ..."). I number tasks in the same order as the notes (`task1.md` matches note 1, and so on). If my task needs a new note, I write the note first.

## How I Add a New Project

A project proves the whole level works together. A project is not done until all three are true:

1. **It runs.** I run `dotnet run` from the project folder on a clean machine, with no extra setup, and the API answers. I write the exact steps in the project `README.md`, including the port and the database it needs.
2. **It has a `.http` file.** I add one file in `tools/api-testing/` for the project, with one request per endpoint. Every request in that file must call an endpoint that really exists in the project. I never write a request for an endpoint I plan to add later.
3. **It has a test.** I add at least one test in `tests/DotNetForge.Tests/` that runs the project and checks one real behavior: a `400` for bad input, a `404` for a missing item, or a real change the endpoint makes (like stock going down after a purchase). A project with no test is not finished.

I also add the project to the level `README.md` and to the root `README.md` project list, and I add the project to `DotNetForge.sln` so `dotnet build` at the root still builds it.

## How I Add a Book, a Course, or a Link

I add it to [`resources.md`](resources.md) or to `tools/resources/books.md` / `tools/resources/courses.md`, with one line saying what it teaches and which level it fits. Then I open the link myself and check it works before I send the change. A link I did not open does not go in.

## How I Fix a Mistake

1. I open an issue, or I fix it straight in a pull request, and I describe the problem in simple words.
2. If the mistake is a technical flaw — wrong code, a wrong claim, a broken example — I write it down in [`tools/what-i-got-wrong.md`](tools/what-i-got-wrong.md) first: what I did wrong, what I learned, and the rule that stops it from happening again. Then I fix the code. The log comes before the fix, never after.
3. I keep the fix small. One pull request, one problem.
4. Small fixes are welcome. A fixed typo helps the next student.

## Before I Send a Pull Request

- [ ] Every hard term I used is defined in `tools/glossary.md`, and I used one term per idea.
- [ ] My note is 300–600 words, and never over 800.
- [ ] My note has exactly 3 callouts, in the right places.
- [ ] My code runs, my `.http` file matches real endpoints, and my test checks a real behavior.
- [ ] I ran the full local check before I sent this change, and it passed: `dotnet build DotNetForge.sln`, then `dotnet test`, then a separate `dotnet build` of `06-Beyond-the-Roadmap/projects/signalr-order-status/` (that project is outside the solution, so the solution build never builds it — I build it on its own so a break there cannot hide).
- [ ] I opened every link I added, and it works.
- [ ] I added no secret and no meta file, and if I touched the workflow I kept it to build + test only.
- [ ] If I fixed a technical flaw, I logged it in `tools/what-i-got-wrong.md` first.

