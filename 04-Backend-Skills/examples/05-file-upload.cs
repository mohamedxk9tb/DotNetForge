// Example 05 - Safe File Upload
// SNIPPET, not a runnable project: copy FileUpload into a Minimal API
// project to run it.
// .NET 10, C# 14, nullable enabled.
// Rules: only JPG/PNG, max 2 MB, check magic bytes, rename with a GUID,
// store outside wwwroot. Never trust the client file name or content type.
// The product must exist before I accept any file, and the file is
// served back through a controlled download endpoint, never directly.

using Microsoft.AspNetCore.Mvc;

public static class FileUpload
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png"];
    private const long MaxSizeBytes = 2 * 1024 * 1024;

    // The request limit is the file limit plus 64 KB of multipart
    // overhead (headers and boundaries): a request limit set exactly
    // equal to the file limit rejects a legal exactly-2 MB file.
    // The Length check below stays the authoritative file limit.
    private const long MaxRequestBytes = MaxSizeBytes + 64 * 1024;

    // A prefix/signature check, not a full decode: PNG needs its full
    // 8-byte signature, and the bytes must match the extension — PNG
    // bytes with a .jpg name fail, and JPEG bytes with a .png name fail.
    public static bool IsImageHeader(byte[] header, int read, string extension)
    {
        // JPEG starts with FF D8 FF. PNG starts with 89 50 4E 47 0D 0A 1A 0A.
        var isJpeg = read >= 3
            && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
        var isPng = read >= 8
            && header[0] == 0x89 && header[1] == 0x50
            && header[2] == 0x4E && header[3] == 0x47 && header[4] == 0x0D
            && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A;
        return extension switch
        {
            ".png" => isPng,
            ".jpg" or ".jpeg" => isJpeg,
            _ => false,
        };
    }

    // Call this from Program.cs: FileUpload.Map(app, products, productImages);
    // products: the product store, used only to check the product exists.
    // productImages: product id -> saved GUID file name.
    public static void Map(
        WebApplication app,
        System.Collections.Concurrent.ConcurrentDictionary<int, Product> products,
        System.Collections.Concurrent.ConcurrentDictionary<int, string> productImages)
    {
        app.MapPost("/products/{id:int}/image", async (int id, IFormFile file) =>
        {
            if (!products.ContainsKey(id)) return Results.NotFound("Product does not exist.");

            if (file is null || file.Length == 0)
                return Results.BadRequest("No file was uploaded.");

            // This Length check runs only after Kestrel has already
            // buffered the file. The request-size limit below rejects
            // an oversized upload before my code runs.
            if (file.Length > MaxSizeBytes)
                return Results.BadRequest("File is too large. Max size is 2 MB.");

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
                return Results.BadRequest("Only .jpg and .png files are allowed.");

            await using var stream = file.OpenReadStream();
            var header = new byte[8];
            var read = 0;
            while (read < header.Length)
            {
                var n = await stream.ReadAsync(header.AsMemory(read));
                if (n == 0) break;
                read += n;
            }
            if (!IsImageHeader(header, read, extension))
                return Results.BadRequest("File content does not match a valid image of the stated type.");

            // Safe name: a new GUID. The user name is never used in the path.
            var safeName = $"{Guid.NewGuid()}{extension}";
            var folder = Path.Combine(Directory.GetCurrentDirectory(), "uploads");
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, safeName);

            stream.Position = 0;
            await using var target = File.Create(path);
            await stream.CopyToAsync(target);

            productImages[id] = safeName;
            return Results.Ok(new { ProductId = id, FileName = safeName });
        })
        .RequireAuthorization("AdminOnly")
        // [RequestSizeLimit] on a controller action; on a Minimal API
        // endpoint I set the same metadata with WithMetadata.
        // MaxRequestBytes is the 2 MB file limit plus 64 KB of multipart
        // overhead — never set the two numbers equal.
        // .NET adds antiforgery metadata to a form endpoint by default:
        // without DisableAntiforgery the upload throws a 500, because
        // no antiforgery middleware is registered. I disable it on
        // purpose — this API uses a Bearer token, not a cookie.
        .DisableAntiforgery()
        .WithMetadata(new RequestSizeLimitAttribute(MaxRequestBytes));

        // Download: I serve the file with the right content type.
        // I never serve the uploads folder directly.
        app.MapGet("/products/{id:int}/image", (int id) =>
        {
            if (!productImages.TryGetValue(id, out var fileName)) return Results.NotFound();
            var path = Path.Combine(Directory.GetCurrentDirectory(), "uploads", fileName);
            if (!File.Exists(path)) return Results.NotFound();
            var contentType = Path.GetExtension(fileName).ToLowerInvariant() switch
            {
                ".png" => "image/png",
                _ => "image/jpeg",
            };
            return Results.File(path, contentType);
        }).RequireAuthorization();
    }
}
