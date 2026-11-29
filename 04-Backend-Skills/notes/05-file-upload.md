# 05 — File Upload

## The real problem

A store let sellers upload a product image. One seller uploaded `image.jpg.exe`. The server saved it, and another part served it as a program. Another seller uploaded a 500 MB video and filled the disk. The site went down.

File upload is one of the most dangerous features in a web app. The file comes from a stranger. Treat it as hostile until you prove it is safe.
Never trust the file name, extension, or content type from the client. Check the real bytes on the server.

## Options

**Option A: Save to local disk.** Simple for learning. Save the file in a folder outside `wwwroot`, with a new random name. The limit: one server only, and you must manage disk space and backups.

**Option B: Save to cloud storage, such as S3 or Azure Blob.** The standard choice in production. It scales, it backs up, and it serves files fast. The cost: setup, and a cloud account. The code still needs the same checks.

**Option C: Save the file bytes in the database.** Easy to back up with the data, but it makes the database big and slow. Good only for very small files. Bad for images and videos.

## Trade-offs

Local disk is fast to build, but it does not scale. Cloud storage scales, but it needs config and cost control. Database storage is simple to query, but it hurts performance.

For this level, use local disk with safe rules. Learn the checks first. The checks are the same in every option. The storage place can change later.

## The senior decision and why

Accept only images: JPEG and PNG. Max size: 2 MB. Check the real file signature, called magic bytes, not only the extension. Rename every file with a new GUID. Store it outside `wwwroot`. Serve it through a controlled endpoint, not as a direct static file.

Why rename? A user file name can contain `../` and escape your folder. A GUID name has no user input in it.

Why outside `wwwroot`? Files there are served directly by the web server. A bad file there can run as code.

## Code

```csharp
app.MapPost("/products/{id:int}/image", async (int id, IFormFile file) =>
{
    if (file is null || file.Length == 0)
        return Results.BadRequest("No file was uploaded.");

    // Max size: 2 MB.
    if (file.Length > 2 * 1024 * 1024)
        return Results.BadRequest("File is too large. Max size is 2 MB.");

    var allowed = new[] { ".jpg", ".jpeg", ".png" };
    var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
    if (!allowed.Contains(extension))
        return Results.BadRequest("Only .jpg and .png files are allowed.");

    // Check the real bytes, not only the name.
    await using var stream = file.OpenReadStream();
    var header = new byte[8];
    var read = await stream.ReadAsync(header);
    if (read < 4 || !IsImageHeader(header))
        return Results.BadRequest("File content is not a valid image.");

    // Safe name: a new GUID plus the checked extension.
    var safeName = $"{Guid.NewGuid()}{extension}";
    var folder = Path.Combine(Directory.GetCurrentDirectory(), "uploads");
    Directory.CreateDirectory(folder);
    var path = Path.Combine(folder, safeName);

    stream.Position = 0;
    await using var target = File.Create(path);
    await stream.CopyToAsync(target);

    return Results.Ok(new { FileName = safeName });
}).RequireAuthorization("AdminOnly").DisableAntiforgery();

static bool IsImageHeader(byte[] header)
{
    // JPEG starts with FF D8 FF. PNG starts with 89 50 4E 47.
    var isJpeg = header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
    var isPng = header[0] == 0x89 && header[1] == 0x50
        && header[2] == 0x4E && header[3] == 0x47;
    return isJpeg || isPng;
}
```

## Line-by-line walkthrough

`IFormFile file` is the uploaded file. Do not trust its name.

The size check comes first. It stops a huge file before you read it.

The allowed list is small and explicit. An allow list is safer than a block list.

`IsImageHeader` reads the first bytes. JPEG and PNG have fixed magic bytes. A file named `photo.png` with EXE bytes will fail this check.

`Guid.NewGuid()` makes a safe name. The user name is never used in the path. `stream.Position = 0` rewinds the stream after the header check, so the full file is copied.

`DisableAntiforgery()` is needed here for testing with curl. In a real browser form, keep antiforgery on and send the token.

## What can go wrong in production

A path traversal attack is the top risk. A file name such as `../../startup.cs` can overwrite code if you use the user name. Our GUID name blocks this attack completely.

A disk-full attack is the second risk. Many large uploads fill the disk. Set a size limit and a quota, and clean old files with a background job.

A virus or script in an image is the third risk. Serve uploads with the correct image content type, never from the client. For real safety, scan uploads before you serve them.

## How to debug it

Test with a real small image, and with a text file renamed to `.png`. The second test must fail.

Test with a 3 MB file. It must fail with "too large". Test with no file. It must fail with a clear message.

Check the `uploads` folder after a good upload. Is the name a GUID? Is the size correct? If the file is 0 bytes, the stream position was wrong.

ASP.NET Core has a default request size limit. For 2 MB, the default is fine.

## How a senior would review this in a PR

A senior would ask: what is the max size? What types are allowed? Do you check magic bytes or only the extension? Do you use the user file name in the path? Where is the file stored? Who can download it? Is there a virus scan? Is there a quota?

A senior would check that the upload endpoint requires Admin, or at least login. A public upload with no auth is an open door.

A senior would reject a PR that saves `file.FileName` directly, stores files in `wwwroot`, or has no size limit.

## Common mistakes

- Trusting the file extension or the content type from the client.
- Using `file.FileName` in the save path. This allows path traversal.
- No size limit. One user can fill the disk.
- Saving uploads inside `wwwroot` where they can run as code.
- Storing the full file in the database for every image.
- No cleanup job. Old files pile up forever.
- Accepting `.svg` without thought. SVG can contain JavaScript. Treat it as code.

Rule to remember: a file upload is user input, and user input is hostile. Check size, check real bytes, rename it, store it safe, and serve it safe.

---

← Previous: [Background Jobs](04-background-jobs.md) | [Next: Rate Limiting →](06-rate-limiting.md) | [↑ Level contents](../README.md)
