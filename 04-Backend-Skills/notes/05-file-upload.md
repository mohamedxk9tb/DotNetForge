# 05 — File Upload

## TL;DR

A file upload is user input, and user input is hostile. I accept only real JPG and PNG images under 2 MB, I check the real bytes, and I rename the file. Download and storage live in note 10.

## The problem I hit

My store let sellers upload a product image. One seller uploaded `image.jpg.exe`. The server saved it, and another part served it as a program. Another seller uploaded a 500 MB video and filled the disk. The site went down. I never trust the file name, the extension, or the content type from the client. I check the real bytes on the server.

## How it works

```csharp
// Product id -> saved file name. The upload fills it in;
// the download in note 10 reads it.
var productImages = new ConcurrentDictionary<int, string>();

// The request-size limit rejects oversized uploads first.
// Note 10 explains why it is not my only check.
app.MapPost("/products/{id:int}/image", async (int id, IFormFile file) =>
{
    // I check the product exists before I accept any file.
    if (!products.ContainsKey(id)) return Results.NotFound(new { Error = "Product does not exist." });

    if (file is null || file.Length == 0)
        return Results.BadRequest(new { Error = "No file was uploaded." });

    // Max size: 2 MB.
    if (file.Length > 2 * 1024 * 1024)
        return Results.BadRequest(new { Error = "File is too large. Max size is 2 MB." });

    var allowed = new[] { ".jpg", ".jpeg", ".png" };
    var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
    if (!allowed.Contains(extension))
        return Results.BadRequest(new { Error = "Only .jpg and .png files are allowed." });

    // I check the real bytes, not only the name.
    await using var stream = file.OpenReadStream();
    var header = new byte[8];
    var read = await stream.ReadAsync(header);
    if (read < 4 || !IsImageHeader(header))
        return Results.BadRequest(new { Error = "File content is not a valid image." });

    // Safe name: a new GUID plus the checked extension.
    var safeName = $"{Guid.NewGuid()}{extension}";
    var folder = Path.Combine(Directory.GetCurrentDirectory(), "uploads");
    Directory.CreateDirectory(folder);
    var path = Path.Combine(folder, safeName);

    stream.Position = 0;
    await using var target = File.Create(path);
    await stream.CopyToAsync(target);

    productImages[id] = safeName;
    return Results.Ok(new { FileName = safeName });
})
.RequireAuthorization("AdminOnly")
.WithMetadata(new RequestSizeLimitAttribute(2 * 1024 * 1024));

static bool IsImageHeader(byte[] header)
{
    // JPEG starts with FF D8 FF. PNG starts with 89 50 4E 47.
    var isJpeg = header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
    var isPng = header[0] == 0x89 && header[1] == 0x50
        && header[2] == 0x4E && header[3] == 0x47;
    return isJpeg || isPng;
}
```

I rename every file with a new GUID because a user file name can contain `../` and escape my folder. A GUID name has no user input in it. I store the file outside `wwwroot`, because files there are served directly by the web server, and a bad file there can run as code.

> 💡 **Why this matters:** the extension check is an allow list, not a block list. A file named `photo.png` with EXE bytes fails the magic-bytes check. The name never decides — the bytes decide.

> 💡 **If you see this line in other code:** `DisableAntiforgery()` turns off antiforgery validation on one endpoint — but only when validation is on in the first place. CSRF is an attack where a bad site makes a logged-in browser send a request it never meant to send. Adding `AddAntiforgery` alone does not turn validation on for a Minimal API endpoint: the endpoint must opt in with `.ValidateAntiforgery()` (in MVC it is automatic). My endpoint has no validation on, so there is nothing to disable.

## What can go wrong

- A path traversal attack: a file name such as `../../startup.cs` can overwrite code if I use the user name. My GUID name blocks this attack completely.
- An upload for a product that does not exist: orphan files with no owner. I check the product first.

> ⚠️ **Watch out:** I never accept `.svg` without thought. SVG can contain JavaScript. I treat it as code, not as an image.

## When to use it

| Situation | My choice |
|---|---|
| Learning, one server | Local disk, outside `wwwroot`, GUID names |
| Production | Cloud storage (S3, Azure Blob) — the same checks apply |

## Try it

1. I upload a real small image. It must pass and return a GUID file name.
2. I upload a text file renamed to `.png`. It must fail the magic-bytes check.
3. I upload a 3 MB file. It must fail on size. I upload with no file. It must fail with a clear message.

> 📌 **Remember:** a file upload is user input, and user input is hostile. I check size, I check real bytes, and I rename it.

## Exit checklist

- [ ] My endpoint checks the product exists, the size, the extension, and the magic bytes.
- [ ] The saved name is a GUID, and the file lives outside `wwwroot`.
- [ ] I have a size limit at the request level, and my upload endpoint requires Admin.
- [ ] I read note 10 for download, storage, and limits.

---

← Previous: [Background Jobs: Retry and Dead-Letter Queue](09-background-jobs-retry.md) | [Next: File Download, Storage, and Limits →](10-file-download-storage.md) | [↑ Level contents](../README.md)

Task: [task5.md](../tasks/task5.md) | Example: [05-file-upload.cs](../examples/05-file-upload.cs)
