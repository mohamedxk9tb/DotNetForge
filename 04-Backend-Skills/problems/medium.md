# Level 4 — Medium Problems

Solve these after the easy problems. Each one needs two or more ideas from this level. Think about trade-offs first, then write code.

## 1. The Stale Price

**Story:** A store caches the product list for 60 seconds. A manager changes a price from $50 to $40. For one minute, users still see $50 and buy at the old price. The manager is angry.

**Goal:** Make the price change show at once, without removing the cache completely. After an update, the next read must show the new price.

**Hints:**
- Cache invalidation on write is the fix. Where must you call it?
- Test in order: read, read, update, read. The last read must show the new price.
- What if the update succeeds but the cache clear fails? Think about what to log.

## 2. The Stolen Admin Token

**Story:** An admin token leaks in a log file. The token lives for 15 minutes — 20 with the default 5-minute ClockSkew, until note 07's fix sets the skew to zero. In that window, an attacker deletes products. The team wants to stop the damage faster.

**Goal:** Design a fix that limits the damage from a leaked token. Write the plan and implement at least one part: shorter token life, a revoke check for admin actions, or a login alert. Explain the trade-off of your choice.

**Hints:**
- Short life helps, but it does not stop a token that is still valid.
- A revoke list needs a database check. That check costs speed. Where is it worth it?
- Never log a full token. Find where tokens could leak in your code.

## 3. The Cache Stampede

**Story:** The product list cache expires at noon. At that exact second, 200 users visit the home page. All 200 requests miss the cache and hit the database at once. The database falls over.

**Goal:** Design a fix for the stampede. Implement a simple version: a lock so only one request rebuilds the cache. Explain why your fix works and what its limit is.

**Hints:**
- Read the stampede section in note 08.
- A lock must be short — but note where the timeout sits: the 2-second timeout is on waiting for the lock, not on holding it. The rebuild holds the lock while it loads from the database, so keep the rebuild to one page and never call a slow service while you hold it.
- What happens if the one request that rebuilds the cache fails?

## 4. The Lost Order Email

**Story:** A store uses an in-memory background queue for order emails. The server restarts for an update. Five order emails were in the queue. They are gone. Five users never get a confirmation.

**Goal:** Change the design so a restart does not lose order emails. Build the database job table (the option this level already taught in Level 3): sketch the code — how a job is saved, how it is read, and how a failure is retried. Hangfire and a message queue are the other two options: read about them, compare, and explain why you would pick one later — do not build them here.

**Hints:**
- Read the trade-offs in note 04 (and the retry rules in note 09). In-memory is fast but not safe.
- A job must be saved before the API returns `201`. Why?
- A job must be safe to run twice. How do you stop a retry from sending two emails?

## 5. The Bot That Never Sleeps

**Story:** A bot tries passwords on the login endpoint. It uses many IPs, 5 tries per minute per IP. Rate limiting slows it, but it still tries all day. The team wants a stronger defence without blocking real users.

**Goal:** Design a layered defence for login on paper: rate limiting, plus two more layers. Sketch each layer — what it stops, what it costs a real user, and what it needs (a table, a lockout counter, an alert rule). Do not implement CAPTCHA, account lockout, or alerting: none of them is taught in this level yet. The deliverable is the design and the trade-off table, not running code.

**Hints:**
- Rate limiting alone is not enough. Read note 06, "What can go wrong".
- Lockout can be abused: an attacker can lock a real user out. How do you limit that harm?
- Log failed logins, but never log the password. What should the log contain?
