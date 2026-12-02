# Level 4 — Easy Problems

Solve these after reading the notes. Each problem is small. Use the matching note and example. Do not look for a full solution first. Try, test, then check.

## 1. The Token That Never Dies

**Story:** A demo API gives a JWT token that lives for 30 days. A user loses their phone. The token is still valid for a month.

**Goal:** Change the token life to 15 minutes. Prove it: decode the token and show the `exp` claim is 15 minutes after `iat`.

**Hints:**
- Look at `CreateToken` in note 01.
- `_time.GetUtcNow().AddMinutes(15)` is the line to change.
- Decode the token payload locally (split on `.`, base64-decode the middle part). Never paste a real token on a public site.

## 2. The Open Delete Button

**Story:** A store API has `DELETE /products/{id}`. Any logged-in user can call it. A normal user deletes a product by accident.

**Goal:** Protect the delete endpoint so only Admin can call it. A User must get `403`. No token must get `401`.

**Hints:**
- Use the `AdminOnly` policy from note 02.
- Test three cases: no token, User token, Admin token.
- The check must be on the server, not only in the front-end.

## 3. The Slow Home Page

**Story:** The product list query takes 200 ms. The home page calls it on every visit. The database is slow at noon.

**Goal:** Cache the product list for 60 seconds with `IDistributedCache`. First request is a miss, second is a hit.

**Hints:**
- Use `AddDistributedMemoryCache()` locally. No Redis needed.
- Use the key `products:all`.
- Add an `X-Cache: HIT` / `MISS` header so you can see it work.

## 4. The Slow Order Email

**Story:** Creating an order takes 10 seconds because the API sends the email inside the request. Users click "Buy" twice.

**Goal:** Move the email to a background job. `POST /orders` must return before the email finishes. The email log must appear after the response.

**Hints:**
- Use a `Channel<T>` queue and a `BackgroundService` from note 04.
- The endpoint only enqueues. The worker sends the email.
- Log when the job starts and when it finishes.

## 5. The Fake Image

**Story:** A user uploads a text file named `photo.png`. The server saves it as an image. Later, the file causes an error when the app tries to show it.

**Goal:** Reject the fake image. Accept only real JPG and PNG files under 2 MB.

**Hints:**
- Check the extension first, then check the magic bytes from note 05.
- JPEG starts with `FF D8 FF`. PNG starts with `89 50 4E 47`.
- Test with a real image and with a text file renamed to `.png`.
