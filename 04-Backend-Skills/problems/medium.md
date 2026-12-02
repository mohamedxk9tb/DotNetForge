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

**Story:** An admin token leaks in a log file. The token lives for 15 minutes. In those 15 minutes, an attacker deletes products. The team wants to stop the damage faster.

**Goal:** Design a fix that limits the damage from a leaked token. Write the plan and implement at least one part: shorter token life, a revoke check for admin actions, or a login alert. Explain the trade-off of your choice.

**Hints:**
- Short life helps, but it does not stop a token that is still valid.
- A revoke list needs a database check. That check costs speed. Where is it worth it?
- Never log a full token. Find where tokens could leak in your code.

## 3. The Cache Stampede

**Story:** The product list cache expires at noon. At that exact second, 200 users visit the home page. All 200 requests miss the cache and hit the database at once. The database falls over.

**Goal:** Design a fix for the stampede. Implement a simple version: a lock so only one request rebuilds the cache, or a background job that warms the cache before it expires. Explain why your fix works and what its limit is.

**Hints:**
- Read the stampede section in note 08.
- A lock must be short. Do not hold it while you wait for a slow database call without a timeout.
- What happens if the one request that rebuilds the cache fails?

## 4. The Lost Order Email

**Story:** A store uses an in-memory background queue for order emails. The server restarts for an update. Five order emails were in the queue. They are gone. Five users never get a confirmation.

**Goal:** Change the design so a restart does not lose order emails. You can use Hangfire, a database job table, or a message queue. Pick one, explain why, and sketch the code: how a job is saved, how it is read, and how a failure is retried.

**Hints:**
- Read the trade-offs in note 04 (and the retry rules in note 09). In-memory is fast but not safe.
- A job must be saved before the API returns `201`. Why?
- A job must be safe to run twice. How do you stop a retry from sending two emails?

## 5. The Bot That Never Sleeps

**Story:** A bot tries passwords on the login endpoint. It uses many IPs, 5 tries per minute per IP. Rate limiting slows it, but it still tries all day. The team wants a stronger defence without blocking real users.

**Goal:** Design a layered defence for login: rate limiting, plus two more layers. Implement at least one extra layer, for example account lockout after 5 failed tries, a CAPTCHA after 3 failed tries, or an alert after 20 failed tries from one account. Explain the trade-off: what does each layer cost a real user?

**Hints:**
- Rate limiting alone is not enough. Read note 06, section 7.
- Lockout can be abused: an attacker can lock a real user out. How do you limit that harm?
- Log failed logins, but never log the password. What should the log contain?
