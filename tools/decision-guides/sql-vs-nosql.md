# Decision Guide: SQL vs NoSQL

For this track, the default answer is SQL. This guide explains why, and when the answer changes.

## Quick Answer

| Situation | Use |
|---|---|
| Orders, users, money, stock | SQL (relational) |
| Data with clear relations (order → items → product) | SQL |
| You need transactions ("all or nothing") | SQL |
| Flexible documents, no fixed shape (logs, settings, content) | NoSQL (document) |
| Huge write volume, simple reads (events, clicks, metrics) | NoSQL |
| Cache, queues, leaderboards | Redis (in-memory store) |

## Why SQL Wins in This Track

1. **Your data has relations.** An order has items. An item has a product. A product has a category. SQL was built for this.
2. **Money needs transactions.** "Take the money AND reduce the stock" must be one action, not two. SQL transactions do this. Modern document stores caught up: MongoDB has multi-document ACID transactions since version 4.0, so "NoSQL cannot do transactions" is out of date — but transactions across different stores (SQL + NoSQL together) are still painful, and SQL is still the simplest place for money.
3. **You can ask new questions later.** SQL lets you join and filter in ways you did not plan. With a document store, a new question can mean a painful migration.
4. **EF Core speaks SQL first.** The whole track (Level 3 and 4) uses EF Core with SQLite and SQL Server. You learn one tool deeply.

## When NoSQL Fits

| NoSQL type | Good for | Example |
|---|---|---|
| Document (MongoDB) | Flexible content, fast change | Blog posts, product pages with different fields |
| Key-value / cache (Redis) | Speed, temporary data | Sessions, cache, rate-limit counters |
| Wide column (Cassandra) | Huge write volume | Logs, events, sensor data |
| Search (Elasticsearch) | Full-text search | "Find products like this text" |

Note: Redis is not a database for your real data. It is a cache. If Redis dies, your data must still be safe in SQL.

## The Traps

- **"NoSQL is faster."** Faster at what? A bad SQL query is slow. A good SQL query with an index is fast. Measure first.
- **"NoSQL is easier, no schema."** No schema in the database means the schema lives in your code, in five places, with no one checking it.
- **"We will need to scale."** You will not need to scale on day one. A single SQL Server handles millions of rows. Learn to use it well first.

## My Decision

1. **Default to SQL.** Start with SQL Server (or SQLite while learning).
2. **Add Redis as a cache** when reads are slow and the data rarely changes. Never as the only copy.
3. **Add a document store only when SQL hurts:** the shape changes every week, or the write volume is huge and the reads are simple.
4. **One problem, one store.** Do not split one order across two databases. That is how data gets lost.

## In This Track

- Level 3: SQLite, then SQL Server. All data lives in SQL.
- Level 4: Redis is available in `tools/docker/docker-compose.yml`, but it is not wired into the project — the project uses `AddDistributedMemoryCache` (in-memory). Cache can die; data cannot.
- Level 5: the final project keeps SQL as the source of truth.
