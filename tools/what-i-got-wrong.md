# What I Got Wrong

I wrote this repo while learning, and I got things wrong. I fixed each mistake below, and I wrote down the lesson so I do not make the same mistake twice. I add a new entry here before I fix a new flaw, never after. The log comes first. That is the rule.

## 1. I committed a live JWT secret with plain-text passwords

**What I did wrong:** I put a real JWT signing key and plain-text user passwords in `appsettings.json`, and I committed the file. Anyone who cloned the repo could read the key, forge a token, and log in as any user — including an admin.

**What I learned:** A committed secret is a leaked secret. Deleting the file later does not help, because the secret still lives in the git history. The only safe fix is to throw the key away, make a new one, and never put a real secret in a committed file again.

**The rule now:** No secret ever goes in a committed file. I keep keys and passwords in User Secrets while I develop, and in environment variables when I deploy. I check every `appsettings.json` in the repo before I commit, and I treat a secret in git history as a secret I must rotate, not delete.

## 2. I wrote N+1 code that crashes with NullReferenceException

**What I did wrong:** In my store list, I loaded the products, then I read `p.Category.Name` for each product without loading the category. I thought EF Core would run one more query per product — the N+1 problem. It did not. This repo has no lazy loading, so the unloaded navigation was `null`, and reading it threw a `NullReferenceException` on the first product.

**What I learned:** A null navigation read and N+1 look alike, but they are two different bugs. N+1 means one query per row. A null read means no query at all — just a crash. Counting queries finds N+1. It never finds the null read, because no extra query ever runs.

**The rule now:** I never read a navigation property I did not load. I use `Include` when I will edit the entities, and `Select` into a DTO when the list is read-only. I wrote the full story in `03-EF-Core-Data/notes/04-good-queries-n-plus-1.md`, and I test list pages with 50 rows, not 5.

## 3. I wrote .http files that call endpoints that do not exist

**What I did wrong:** I wrote `.http` test files with requests for endpoints I planned to build, not endpoints the project really had. A reader who ran the file got `404` on requests I wrote myself, and they could not tell whether their code was broken or my file was wrong.

**What I learned:** A test file is a promise. If the request is in the file, the endpoint must exist. An invented endpoint teaches the reader to distrust my files, and then they stop using the real ones too.

**The rule now:** Every request in `tools/api-testing/` must call an endpoint that exists in the project today. I run each `.http` file against the running project before I commit it. No planned endpoints, no guessed routes.

**I broke my own rule again:** I wrote this rule, but `tools/api-testing/todo-api.http` still called `/todos` while the project serves `/api/v1/todos` — all 10 requests returned `404`, and the header comment claimed I had checked every request against `Program.cs`, which was false. I fixed it: every request now calls `/api/v1/todos`, the header states the real prefix and the `page` / `pageSize` query parameters, and I checked each request against `Program.cs` for real this time.

## 4. My refresh-token endpoint returned the token hash

**What I did wrong:** When a user refreshed their token, my endpoint sent back the stored refresh-token hash in the response. The hash is the secret the server uses to check the token. Sending it to the client gave away the very value an attacker needs to forge a refresh.

**What I learned:** A hash is still a secret. I store the hash so I can check a token without storing the token itself — but the hash must never leave the server. The client only ever sees the plain token, once, at the moment I create it.

**The rule now:** I return the plain refresh token once, at creation, and I never return the hash. I store only the hash, and I compare hashes on the server. I check every auth response the same way I check `appsettings.json`: nothing secret leaves the server.

## 5. My CreateOrder took stock from a failed order

**What I did wrong:** In `CreateOrder`, I reduced the product stock first, and then the order failed — bad input, a missing product, a payment check. The order never existed, but the stock was already gone. A few failed orders later, products showed as out of stock when they were still on the shelf.

**What I learned:** Two changes that belong together must happen together, or not at all. "Take the money and reduce the stock" is one action, not two. If the second half fails, the first half must roll back with it.

**The rule now:** I wrap the order and the stock change in one database transaction. I validate everything first, then I change the stock, then I save — all inside the same transaction. If anything fails, nothing is saved. I wrote the pattern in `03-EF-Core-Data/notes/05-transactions.md`.

## 6. I ran migrations and seed data in Production with no guard

**What I did wrong:** I called `MigrateAsync` and my seed method on every app start, in every environment — including Production. A deploy could change the live database schema by itself, and my seed code could overwrite real data with my dev test data.

**What I learned:** A migration is a change to real data, and it deserves a human decision. Running it on start means the app can change the database before anyone checks the change, and seed data written for my laptop has no place in a live database.

**The rule now:** I run migrations and seed data only in Development, behind an environment check. In Production, I run migrations by hand, on purpose, before I deploy. The app never changes the live schema on its own.

## 7. I wrote a Controller task nobody could finish

**What I did wrong:** In Level 2, I wrote a task that asked the reader to build something with controllers that the level had not taught yet — the tools, the setup, and the pattern were all missing from the notes. The task was impossible as written, and a reader who tried it would think they were the problem.

**What I learned:** A task is only fair if everything it needs is already in the notes. If the reader has to guess a step, the task is broken, not the reader. I check every task by doing it myself, following only what the level taught.

**The rule now:** I write the task after I write the note, and I do the task myself with only the notes open. If I need a fact that is not in the notes, I add it to the note first. A task is done only when its acceptance checklist is true — and when I could finish it as a student, not as the author.

## 8. I asked for Azure Deployment Slots on the Free tier

**What I did wrong:** In the Level 6 Azure task, I told the reader to use Deployment Slots on the Free tier. The Free tier has no slots. The task asked for a feature that costs money, while promising the reader the whole track is free.

**What I learned:** A deployment task must match the tier it names. If I say "free", every step must work on the free tier. A paid feature hiding in a free task wastes the reader's time and their trust — and a student who cannot pay will simply stop.

**The rule now:** The Azure task uses the Standard S1 tier, and I say the price out loud (about 70 dollars a month) before the reader starts. I check every service I name against its real pricing page, and I never promise "free" for a step that needs a paid tier.

## 9. I used decimal in a proto3 file

**What I did wrong:** In my gRPC notes, I put a `decimal` field in a `.proto` file. Proto3 has no `decimal` type. The file would not compile, and a reader who copied it got a build error on code I told them was correct.

**What I learned:** A type that exists in C# does not exist everywhere. Proto3 has a small, fixed set of types, and money needs a type the contract can carry — a `string`, or an integer number of cents. I must check the target language's types, not assume C# types travel with me.

**The rule now:** I never use `decimal` in a `.proto` file. I send money as a `string` (or as integer cents), and I say why in the note. I build every contract file I show, in the tool that reads it, before I commit it.

## 10. I wrote a retry that kills the worker

**What I did wrong:** I wrote a background job that retried a failed message at once, with no limit and no wait between tries. One bad message — a bug, a dead service, bad data — made the worker retry it forever, as fast as it could. The worker never moved on to the next message, the queue backed up, and one broken message took the whole job system down.

**What I learned:** A retry with no limit is not resilience, it is a loop. The message that always fails must stop being retried, and the worker must keep working on the messages that can succeed. Waiting longer between tries — backoff — gives a sick service time to recover, instead of hitting it harder while it is down.

**The rule now:** Every retry has a limit (how many times), a backoff (wait longer after each failure), and a dead-letter queue where the message goes after the last try, so I can look at it later. I never retry at once, and I never retry forever.
