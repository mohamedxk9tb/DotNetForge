// Example 05 - Safe File Upload
// .NET 10, C# 14, nullable enabled.
// Rules: only JPG/PNG, max 2 MB, check magic bytes, rename with a GUID,
// store outside wwwroot. Never trust the client file name or content type.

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

    // Call this from Program.cs: FileUpload.Map(app);
    public static void Map(WebApplication app)
    {
        app.MapPost("/products/{id:int}/image", async (int id, IFormFile file) =>
        {
            if (file is null || file.Length == 0)
                return Results.BadRequest("No file was uploaded.");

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

            return Results.Ok(new { ProductId = id, FileName = safeName });
        }).RequireAuthorization("AdminOnly").DisableAntiforgery();
    }
}
