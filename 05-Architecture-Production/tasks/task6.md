# Task 6 — Production Checklist: Run a Fake Launch

Related note: [notes/06-production-checklist.md](../notes/06-production-checklist.md)

## Goal

Run the production checklist from note 06 against a small API, find at least 5 real gaps, fix them, and write a rollback plan. Practice the launch discipline before real users are involved.

## Steps

1. Read `notes/06-production-checklist.md` and `examples/06-production-checklist.cs`.
2. Take the capstone project in `projects/ecommerce-api/`, or your own small API from an earlier task. Treat it as if it will go live tomorrow.
3. Copy the checklist from note 06 into a file called `launch-checklist.md` in your project. Go through it item by item, honestly. Mark each item pass or fail. Do not mark an item as pass if you did not check it.
4. Find at least 5 failing items. Common ones: no health check, developer exception page still on, no backup plan, secrets in `appsettings.json`, no version tag, no rate limiting, no rollback plan.
5. Fix the 5 items you found. For example: add the startup check from the example, add a `/health` endpoint, turn off the developer exception page outside Development, move a secret to an environment variable, and tag the release `1.0.0`. Before that, build and tag the version before it, so a rollback has somewhere to go back to: `docker build -t ecommerce-api:0.9.0 .`, deploy `0.9.0`, then build and deploy `1.0.0`.
6. Write a rollback plan in `launch-checklist.md`: which image tag to run, the exact command to run it, who runs it, and how you will know the rollback worked (which endpoint to check). The rollback tag is `0.9.0` — the version you built and deployed in step 5. A rollback to a tag that was never built does not exist.
7. Write a runbook section: the backup restore steps (even if the backup is just a file copy for now), and what to do when the health check fails.
8. Do a fake deploy: build the Docker image with the version tag, run it, call `/health`, and call one real endpoint. Then do a fake rollback: stop it, run the `0.9.0` tag, and call `/health` again.
9. Ask a classmate or a reviewer to run your checklist against your API — or review it yourself a day later, with fresh eyes. Write down what they found (or what you found) that you missed.

## Acceptance criteria

- [ ] `launch-checklist.md` exists, with every item marked pass or fail.
- [ ] Every item that failed at first is fixed.
- [ ] The startup check fails fast when a required setting is missing in production.
- [ ] The developer exception page is off outside Development.
- [ ] No secret is in the code or in `appsettings.json`.
- [ ] A rollback plan exists with a version tag, a command, and a check.
- [ ] The fake deploy and the fake rollback both worked, and `/health` answered both times.

## My review checklist

- [ ] Would you deploy this on a Friday evening? If the answer is no, what is missing?
- [ ] Is the checklist honest? A copied and pasted checklist with all items marked pass is worse than no checklist.
- [ ] Is there a tested backup, or only a claim that backups exist?
- [ ] Does the rollback plan name a real tag and a real command, or only say "roll back"?
- [ ] Who is on call, and do they know the rollback command? For this exercise, write your own name as the on-call.
- [ ] Did the reviewer — or your own fresh-eyes review a day later — find a gap you missed? If yes, add it to the checklist.
