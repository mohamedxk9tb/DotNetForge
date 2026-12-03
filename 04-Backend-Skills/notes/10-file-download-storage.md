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

The quota is a number I check before I save, after the checks in note 05; the cleanup is a `BackgroundService` like the email worker in note 04:

```csharp
// A quota check, in the upload handler (note 05), after the checks
// and before I save: I refuse the upload when the folder is full.
var folderSize = new DirectoryInfo(folder)
    .EnumerateFiles().Sum(f => f.Length);
if (folderSize + file.Length > 100 * 1024 * 1024)
    return Results.BadRequest(new { Error = "Upload quota reached." });
```

```csharp
// A cleanup worker: once an hour, I delete files older than 30 days.
// It never deletes the mapping file itself, and it drops the mapping
// of every file it deletes, then saves the mapping — so the download
// returns 404 instead of serving a deleted file.
public sealed class UploadCleanupWorker : BackgroundService
{
    private readonly string _folder;
    private readonly ConcurrentDictionary<int, string> _productImages;

    public UploadCleanupWorker(string folder,
        ConcurrentDictionary<int, string> productImages,
        ILogger<UploadCleanupWorker> logger)
    {
        _folder = folder;
        _productImages = productImages;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            var folder = new DirectoryInfo(_folder);
            if (folder.Exists)
            {
                var cutoff = DateTime.UtcNow.AddDays(-30);
                var removedAny = false;
                foreach (var file in folder.EnumerateFiles())
                {
                    if (file.Name == ProductImageMap.SidecarFileName
                        || file.Name.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    if (file.CreationTimeUtc >= cutoff) continue;
                    file.Delete();
                    foreach (var pair in _productImages)
                    {
                        if (pair.Value == file.Name)
                        {
                            _productImages.TryRemove(pair.Key, out _);
                            removedAny = true;
                        }
                    }
                }
                if (removedAny) ProductImageMap.Save(_folder, _productImages);
            }
            await Task.Delay(TimeSpan.FromHours(1), token);
        }
    }
}

// I register it in Program.cs — with the folder and the image mapping,
// so it can drop mappings for files it deletes:
builder.Services.AddHostedService(sp => new UploadCleanupWorker(
    uploadsFolder,
    sp.GetRequiredService<ConcurrentDictionary<int, string>>(),
    sp.GetRequiredService<ILogger<UploadCleanupWorker>>()));
```

The product-to-file mapping itself lives in a JSON sidecar file, `uploads/product-images.json`, saved after every upload, replace, and delete, and loaded at startup. I chose a sidecar over a field on the product record because the products are demo data in memory: a sidecar is the part that outlives a restart, so a download still works after one. The write goes to a temp file first, then moves over the old file, so a crash mid-write never leaves half a JSON file behind.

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
- [ ] My cleanup job runs, drops the mapping of each file it deletes, and I have a virus scan plan before serving in production.

---

← Previous: [File Upload](05-file-upload.md) | [Next: Rate Limiting →](06-rate-limiting.md) | [↑ Level contents](../README.md)

Task: [task5.md](../tasks/task5.md) | Example: [05-file-upload.cs](../examples/05-file-upload.cs)
