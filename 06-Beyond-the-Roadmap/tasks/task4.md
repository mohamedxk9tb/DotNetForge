# Task 4 — Azure: Deploy the Shop API

Related note: `notes/04-azure-deployment-basics.md`

## Goal

Deploy a small shop API to Azure App Service with a real database, using a staging slot first. By the end, the live site answers on a public URL, secrets live in Azure and not in git, and a bad deploy can be undone by swapping slots back.

## Steps

1. Read `notes/04-azure-deployment-basics.md`.
2. Create a free Azure account and a resource group for this task. Set a budget alert of 10 dollars on the resource group.
3. Create an App Service (free tier) and an Azure SQL Database (free or basic tier) in the same resource group.
4. Add a `/health` endpoint to the shop API if it does not have one. It must return 200 when the app is alive.
5. Make the API read the connection string from configuration, with a fail-fast error if it is missing. Remove any connection string or secret from the code and from git history if one was ever committed.
6. Put the real connection string in App Settings in the Azure portal. Never put it in `appsettings.json` in the repo.
7. Publish the API and deploy it to a staging slot. Test `https://<your-app>-staging.azurewebsites.net/health` in the browser.
8. Run the database migrations against the Azure SQL database as part of the deploy.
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

## Senior review checklist

- [ ] Are secrets out of the code? Search the diff for connection strings and keys.
- [ ] Does the app fail fast on a missing setting?
- [ ] Is there a health endpoint, and does Azure use it?
- [ ] Are migrations part of the deploy? What happens if someone forgets them?
- [ ] Is the deploy repeatable from a clean machine, or only from your laptop?
- [ ] Is there a budget alert? What happens if the bill grows?
