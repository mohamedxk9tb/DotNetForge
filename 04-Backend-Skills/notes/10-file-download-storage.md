# 10 — File Download, Storage, and Limits

## TL;DR

The upload passed. Now I must serve the file without leaking the server, filling the disk, or running a script. I serve through one endpoint, I store outside `wwwroot`, and I cap size and count.

## The problem I hit

The upload worked, and the file was safe. Then a user asked for the image back, and my app served it from the uploads folder directly — with the wrong content type, so the browser ran it. Then the disk filled up: 2 MB per file, a thousand files, no cleanup, no quota. Uploading safe is half the job.

## How it works

### Download through one endpoint

`productImages` is the dictionary from note 05: product id to the GUID file name the upload saved.

```csharp
// Download: I serve the file through a controlled endpoint, with the
// right content type. I never serve the uploads folder directly.
app.MapGet("/products/{id:int}/image", (int id) =>
{
    if (!productImages.TryGetValue(id, out var fileName)) return Results.NotFound(new { Error = "Product image not found." });
    var path = Path.Combine(Directory.GetCurrentDirectory(), "uploads", fileName);
    if (!File.Exists(path)) return Results.NotFound(new { Error = "Product image not found." });
    var contentType = Path.GetExtension(fileName).ToLowerInvariant() switch
    {
        ".png" => "image/png",
        _ => "image/jpeg",
    };
    return Results.File(path, contentType);
}).RequireAuthorization();
```

The file name in the path comes from my own store, never from the request. The endpoint checks the file exists, then sets the content type from the checked extension. A missing file is a `404`, not a crash.

### Storage and limits

I store the file outside `wwwroot`, because files there are served directly by the web server, and a bad file there can run as code. The request-size limit rejects an oversized upload before my code runs. The `Length` check inside the handler runs only after Kestrel has already buffered the file, so it is a second check, not the first line of defence. I also set a quota: a maximum total size for the uploads folder, and a background job that deletes old files. A disk-full attack needs many uploads, and a quota stops it early.

The quota is a number I check before I save; the cleanup is a `BackgroundService` like the email worker in note 04:

```csharp
// A quota check, at the top of the upload handler (note 05):
// I refuse the upload when the folder is already full.
var folderSize = new DirectoryInfo(folder)
    .EnumerateFiles().Sum(f => f.Length);
if (folderSize + file.Length > 100 * 1024 * 1024)
    return Results.BadRequest(new { Error = "Upload quota reached." });
```

```csharp
// A cleanup worker: once an hour, I delete files older than 30 days.
public sealed class UploadCleanupWorker : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            var folder = Path.Combine(Directory.GetCurrentDirectory(), "uploads");
            foreach (var file in new DirectoryInfo(folder).EnumerateFiles())
            {
                if (file.CreationTimeUtc < DateTime.UtcNow.AddDays(-30))
                    file.Delete();
            }
            await Task.Delay(TimeSpan.FromHours(1), token);
        }
    }
}

// I register it in Program.cs:
builder.Services.AddHostedService<UploadCleanupWorker>();
```

> 💡 **Why this matters:** the upload checks the file once. The download must stay safe forever: one endpoint, one content type, no direct folder serving.

## What can go wrong

- A disk-full attack: many large uploads fill the disk. I set a size limit and a quota, and I clean old files with a background job.
- A virus or script in an image: I serve uploads with the correct image content type, never from the client. For real safety, I scan uploads before I serve them.
- A wrong content type: the browser runs the file instead of showing it. I set the type from the checked extension, never from the upload.

> ⚠️ **Watch out:** I never accept `.svg` without thought. SVG can contain JavaScript. I treat it as code, not as an image.

## When to use it

| Situation | My choice |
|---|---|
| Learning, one server | Local disk, outside `wwwroot`, with a quota and a cleanup job |
| Production | Cloud storage (S3, Azure Blob) — the same checks apply |
| Very small files only (e.g. tiny avatars) | Database storage is acceptable; images/videos stay on disk/blob |

## Try it

1. I download the image with `GET /products/{id}/image` and check the content type.
2. I ask for an image of a product with no file. I must get `404`.
3. I shorten the worker delay to one minute for the test, put a file older than 30 days in the uploads folder, and check it is gone after the next run.

> 📌 **Remember:** a file upload is user input, and user input is hostile. I check size, I check real bytes, I rename it, I store it safe, and I serve it safe.

## Exit checklist

- [ ] My download endpoint sets the right content type and requires auth.
- [ ] The file lives outside `wwwroot`, and no folder is served directly.
- [ ] I have a size limit at the request level and a quota for the whole folder.
- [ ] I have a cleanup plan, and a virus scan plan before serving in production.

---

← Previous: [File Upload](05-file-upload.md) | [Next: Rate Limiting →](06-rate-limiting.md) | [↑ Level contents](../README.md)

Task: [task5.md](../tasks/task5.md) | Example: [05-file-upload.cs](../examples/05-file-upload.cs)
