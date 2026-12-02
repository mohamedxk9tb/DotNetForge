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

    public static bool IsImageHeader(byte[] header)
    {
        // JPEG starts with FF D8 FF. PNG starts with 89 50 4E 47.
        var isJpeg = header.Length >= 3
            && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
        var isPng = header.Length >= 4
            && header[0] == 0x89 && header[1] == 0x50
            && header[2] == 0x4E && header[3] == 0x47;
        return isJpeg || isPng;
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
            var read = await stream.ReadAsync(header);
            if (read < 4 || !IsImageHeader(header))
                return Results.BadRequest("File content is not a valid image.");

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
        // No DisableAntiforgery() here: without antiforgery middleware
        // that call changes nothing. If I add AddAntiforgery later,
        // curl must send the token instead.
        .WithMetadata(new RequestSizeLimitAttribute(MaxSizeBytes));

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
