# Level 4 — Exam

Answer all 11 questions. No code help, no notes for the first try. Then check your answers in `exam-solutions.md`.

## Part A — Multiple Choice (4 questions)

### Q1. A JWT token is stolen. What limits the damage most?

A. A long secret
B. A short token life
C. A big token with many claims
D. Storing the token in a URL

### Q2. Where must the role check happen?

A. Only in the front-end, so the user sees a nice error
B. Only in the database, after the action is done
C. On the server, before the handler runs
D. In the client, in local storage

### Q3. A product price changes, but users still see the old price. What is the most likely bug?

A. The cache was never cleared after the update
B. The JWT secret is too short
C. The rate limit is too low
D. The background job is too slow

### Q4. A login endpoint gets 10,000 password tries in one hour from one IP. What is the first fix?

A. Make the password longer for all users
B. Add rate limiting: 5 tries per minute per IP, return `429`
C. Remove the login endpoint
D. Cache the login response

## Part B — Code Reading (3 questions)

### Q5. Read this code. What is wrong?

```csharp
app.MapPost("/login", (string userName, string password) =>
{
    var token = auth.CreateToken("5", userName, "Admin");
    return Results.Ok(new { Token = token });
});
```

### Q6. Read this code. What happens when 200 requests arrive at the same second the cache expires?

```csharp
app.MapGet("/products", async (CacheService cache, AppDbContext db) =>
{
    var cached = await cache.GetProductsAsync();
    if (cached is not null) return Results.Ok(cached);
    var products = await db.Products.ToListAsync();
    await cache.SetProductsAsync(products);
    return Results.Ok(products);
});
```

### Q7. Read this code. What is the security bug?

```csharp
app.MapPost("/upload", async (IFormFile file) =>
{
    var path = Path.Combine("uploads", file.FileName);
    await using var target = File.Create(path);
    await file.CopyToAsync(target);
    return Results.Ok(new { FileName = file.FileName });
});
```

## Part C — Design and Trade-offs (4 questions)

### Q8. Cache stampede vs stale data

Your product list is cached for 60 seconds. At noon, the cache expires and 200 users hit the database at once. You can (a) shorten the expiry to 10 seconds, or (b) add a lock so only one request rebuilds the cache. Which do you pick, and what is the trade-off of your choice?

### Q9. JWT vs session

I build a new API for a mobile app and a web app, with three servers behind a load balancer. I consider JWT. Another developer suggests a session stored in server memory. Which do I pick, and why? What is the main risk of my choice, and how do I reduce it?

### Q10. Background job failure

An order email job fails three times in your background worker. The user never gets a confirmation. Design what happens next: what do you log, where does the job go, and how do you make sure the user is not emailed twice if the job is retried later? Explain your trade-offs.

### Q11. Look at the rate limiting decision diagram in note 06. A bot sends 6 login requests in 10 seconds from one IP. Follow the diagram: which limit applies, what happens to the 6th request, and what does the response carry so a good client knows when to try again? Why does the diagram send a 429 instead of making the request wait in a queue?
