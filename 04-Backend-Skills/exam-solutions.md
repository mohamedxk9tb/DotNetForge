# Level 4 — Exam Solutions

## Q1. Answer: B — A short token life

A long secret helps, but a stolen token is already signed. A short life (15 minutes) limits how long the stolen token works. A big token is worse, and a token in a URL leaks in logs and history.

## Q2. Answer: C — On the server, before the handler runs

Front-end checks are for user experience only. They can be bypassed in seconds. The server must check the role before the action happens.

## Q3. Answer: A — The cache was never cleared after the update

This is the classic invalidation bug. The write path must call `ClearProductsAsync()` on every create, update, and delete. Without it, the cache serves old data until it expires.

## Q4. Answer: B — Add rate limiting: 5 tries per minute per IP, return `429`

Rate limiting slows the attack at once. A longer password does not stop the tries. Caching a login response is wrong and dangerous. Rate limiting is one layer — add lockout, monitoring, and alerts too.

## Q5. The login code never checks the password

The code creates an Admin token for anyone who calls it, with any password, or no password at all. It also gives every user the Admin role. The fix: check the name and password against a hashed password store, return `401` with "Invalid login." on failure, and give the role from the user record, not from the request.

## Q6. A cache stampede

All 200 requests miss the cache at the same time. All 200 hit the database at once. The database can fall over. The fix: a short lock so only one request rebuilds the cache, or a background job that warms the cache before it expires. A short expiry alone does not fix it — it can make it worse.

## Q7. Three bugs in one endpoint

First, it uses `file.FileName` in the path. A name like `../../evil.exe` can escape the folder (path traversal). Second, it checks nothing: no size limit, no extension check, no magic bytes check. Any file can be uploaded. Third, it has no auth. Anyone can upload. The fix: allow list of extensions, check magic bytes, max 2 MB, rename with a GUID, store outside `wwwroot`, and require Admin.

## Q8. Cache stampede vs stale data

Best answer: (b) a lock, or (c) a warm-up job — or both. Shortening the expiry to 10 seconds (a) makes the stampede happen more often, not less.

- A lock: only one request rebuilds the cache, others wait or get the old value. Trade-off: the lock must be short, with a timeout. If the rebuild fails, you need a fallback.
- A warm-up job: the cache is rebuilt before it expires, so users never see a miss. Trade-off: extra work, and the job itself can fail. You still need a lock as a backup.
- Either way, keep a short expiry and clear on write, so a price change shows fast.

## Q9. JWT vs session

Pick JWT. A session in server memory does not work across three servers unless you add shared storage. Each server would have its own sessions, and a user could be logged out when the load balancer sends them to another server. Sticky sessions are the workaround — the balancer always sends one user to the same server — but they break when that server restarts, and they do not fix revoke. JWT is stateless: any server can check the signature.

Main risk: revoke is hard. A valid token stays valid until it expires, even if the user is removed. Reduce it with a short life (15 minutes), refresh tokens, and a revoke check for sensitive admin actions.

## Q10. Background job failure

After 3 failures: log an error with the order id and the last error, but never log secrets. Move the job to a dead-letter list (a database table or a failed-jobs queue), not back into the main queue. Alert a human — a log alert, an email to the team, or a dashboard. Do not retry forever.

To avoid two emails: make the job idempotent. Before sending, check if an email was already sent for this order id (a flag in the database). If yes, skip it. Or store a unique job id and skip duplicates. Trade-off: the check costs one database read, but it is cheaper than sending a duplicate email or charging twice.
