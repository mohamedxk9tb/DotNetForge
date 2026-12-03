# SignalR Order Status — Level 6 Small Project

A live order-status demo, built on note 01 (`notes/01-signalr-realtime.md`). When an order ships, only the buyer watching that order sees the update — at once, with no refresh.

## What it shows

- A SignalR hub (`OrdersHub`) with `[Authorize]` and an ownership check in `JoinOrderGroup`. A user can only join the group of an order they own (or an admin can join any).
- A notifier service (`OrderNotifier`) that sends `OrderStatusChanged` to one order group from normal code.
- A client (`wwwroot/index.html`) with `.withAutomaticReconnect()` and an `onreconnected` handler that reloads the current order status — SignalR never replays missed messages.
- Two demo orders: `order-1` belongs to `alice`, `order-2` belongs to `bob`.

## How to run

You need the .NET 10 SDK.

```bash
cd 06-Beyond-the-Roadmap/projects/signalr-order-status
dotnet run
```

Open `http://localhost:5000` in your browser (check the console output for the real port).

## Setup — demo passwords

The demo login needs three passwords, and there is no password in the code. They come from `DemoAuth:*` configuration, in this order:

1. `appsettings.Development.json` (local, gitignored — never committed) with a `DemoAuth` section:
   ```json
   {
     "DemoAuth": {
       "AlicePassword": "alice-dev-only",
       "BobPassword": "bob-dev-only",
       "AdminPassword": "admin-dev-only"
     }
   }
   ```
   The file already exists on this machine with the dev-only defaults above, so the demo works out of the box here. On a fresh clone it does not exist — create it with the values above, or use option 2 or 3.
2. Environment variables: `DemoAuth__AlicePassword`, `DemoAuth__BobPassword`, `DemoAuth__AdminPassword`.
3. User secrets (this project has a `UserSecretsId` in `SignalR.csproj`):
   ```bash
   dotnet user-secrets set "DemoAuth:AlicePassword" "a-long-random-password"
   ```

If a password is not set anywhere, that user cannot log in — the app prints a `WARNING` in the console at startup and refuses the login. The test page (`wwwroot/index.html`) pre-fills the dev-only defaults above, so it keeps working as long as the passwords match the configured values.

## Try it

1. Log in as `alice` / `alice-dev-only`. Watch `order-1`.
2. Open the same page in a second tab. Log in as `bob` / `bob-dev-only`. Watch `order-2`.
3. In the first tab, click **Ship this order**. The first tab shows the live update. The second tab shows nothing — it watches a different order.
4. Try to watch the other user's order: the hub refuses with "You do not own this order."
5. Stop the server for 5 seconds, start it again, and check that the page reconnects and reloads the current order status.

Demo users: `alice` / `alice-dev-only` (owns `order-1`), `bob` / `bob-dev-only` (owns `order-2`), `admin` / `admin-dev-only` (any order). Those are the dev-only defaults from `appsettings.Development.json` — change them in configuration, never in code.

The JWT signing key (`Jwt:Key`) comes from the environment or user secrets, never from a committed file. In Development only, a missing key means the app generates a random one for the run.

I check the demo passwords with `PasswordHasher`, not with a SHA-256 hash comparison. A plain SHA-256 hash is fast, so an attacker can guess many passwords quickly, and it has no salt, so two users with the same password get the same hash. `PasswordHasher` is slow on purpose and salts each password, so a stolen hash is much harder to use. I learned this rule in Level 4, and I keep it here: a plain-text password check is never acceptable, not even in a demo.

## Endpoints

| Method | Path | Auth | What it does |
|---|---|---|---|
| POST | `/auth/login` | — | Demo login, returns a JWT (15 min) |
| GET | `/orders/{id}` | Owner or admin | One order with its status |
| POST | `/orders/{id}/ship` | Owner or admin | Ship the order and notify its SignalR group |
| Hub | `/hubs/orders` | Logged in | `JoinOrderGroup(orderId)`, `OrderStatusChanged` messages |

## Files

```text
signalr-order-status/
  README.md
  SignalR.csproj
  Program.cs        Minimal API + demo login + order endpoints
  OrdersHub.cs      The hub ([Authorize] + ownership check) and the notifier
  appsettings.Development.json   Local only (gitignored): dev-only demo passwords
  wwwroot/
    index.html      Test page: login, watch, ship, reconnect handling
```
