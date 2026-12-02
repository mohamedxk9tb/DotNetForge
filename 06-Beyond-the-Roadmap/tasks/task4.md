# Task 4 — Azure: Deploy the Shop API

Related note: [notes/04-azure-deployment-basics.md](../notes/04-azure-deployment-basics.md)

## Goal

Deploy a small shop API to Azure App Service with a real database, using a staging slot first. By the end, the live site answers on a public URL, secrets live in Azure and not in git, and a bad deploy can be undone by swapping slots back.

## Steps

1. Read `notes/04-azure-deployment-basics.md`.
2. Create a free Azure account and a resource group for this task. Set a budget alert of 75 dollars on the resource group. I pick 75 because the Standard tier below costs about 70 dollars a month, so a 10-dollar alert would fire on day one. I delete the resource group when I finish the task, so the meter stops.
3. Create an App Service (Standard tier, S1 or higher) and an Azure SQL Database (free or basic tier) in the same resource group. I need Standard or higher because Deployment Slots do not work on the Free (F1) tier — there is no slot to deploy to on F1, so the staging slot in the steps below would be impossible.
4. Add a `/health` endpoint to the shop API if it does not have one. It must return 200 when the app is alive.
5. Make the API read the connection string from configuration, with a fail-fast error if it is missing. Remove any connection string or secret from the code and from git history if one was ever committed.

> ⚠️ **Watch out:** rewriting published git history breaks every clone of the repo. Do it in this order, and only if the secret was really committed: **first rotate the secret** (make a new connection string / key in Azure, so the leaked one stops working), **then** clean the history with `git filter-repo` (install it first; it is not built into git), **then** force-push and tell everyone with a clone to re-clone — a normal `git pull` will not fix their copy. If the repo is shared and you cannot coordinate a re-clone, rotate the secret and leave the history alone: a rotated secret is safe even if the old one stays visible in an old commit.
6. Put the real connection string in App Settings in the Azure portal. Never put it in `appsettings.json` in the repo.
7. Publish the API and deploy it to a staging slot. Test `https://<your-app>-staging.azurewebsites.net/health` in the browser.
8. Run the database migrations against the Azure SQL database as part of the deploy. Use one of these two mechanisms, never both: either the app runs `await db.Database.MigrateAsync()` in a scope at startup in Production (see note 04), or the pipeline runs `dotnet ef database update` against the Azure connection string as a deploy step. Check the tables exist in the Azure database before testing an order.
9. Swap the staging slot into production. Test the production URL and place a test order through it.
10. Test the rollback: deploy a small change to staging, swap it in, then swap back and check that the old version is live again.

## Acceptance criteria

- [ ] The production URL answers and `/health` returns 200.
- [ ] The connection string is in App Settings, not in the repo.
- [ ] No secret appears in `git log` or in any committed file.
- [ ] The deploy went to staging first, and the swap moved it to production.
- [ ] Migrations ran against the Azure database, and a test order is saved there.
- [ ] The swap-back rollback works and the old version comes back.
- [ ] A budget alert is set on the resource group.

## My review checklist

- [ ] Are secrets out of the code? Search the diff for connection strings and keys.
- [ ] Does the app fail fast on a missing setting?
- [ ] Is there a health endpoint, and does Azure use it?
- [ ] Are migrations part of the deploy? What happens if someone forgets them?
- [ ] Is the deploy repeatable from a clean machine, or only from your laptop?
- [ ] Is there a budget alert? What happens if the bill grows?
