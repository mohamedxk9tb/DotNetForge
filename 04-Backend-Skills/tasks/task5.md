# Task 5 — Safe Product Image Upload

**Note:** `notes/05-file-upload.md` (and `notes/10-file-download-storage.md` for download, storage, and limits)
**Example:** `examples/05-file-upload.cs`
**Time:** 45-60 minutes

## Goal

Add a safe image upload endpoint. Only Admin can upload. Only JPG and PNG files under 2 MB are accepted. The real file bytes are checked, the file is renamed, and it is stored outside `wwwroot`.

## Steps

1. Start from your store API with Admin auth from Task 2.
2. Add `POST /products/{id}/image` with an `IFormFile` parameter. Protect it with `AdminOnly`. Check the product exists first — an upload for a missing product returns `404` and no file is saved.
3. Check, in this order: file is not null and not empty, size is 2 MB or less, extension is `.jpg`, `.jpeg`, or `.png`. Also add the request-size limit (`[RequestSizeLimit(2 * 1024 * 1024 + 64 * 1024)]` on a controller action, `WithMetadata(new RequestSizeLimitAttribute(...))` on a Minimal API endpoint): 2 MB for the file plus 64 KB of multipart overhead, so a legal exactly-2 MB file is not rejected — the `Length` check stays the authoritative file limit, and the two numbers must never be set equal. The limit rejects an oversized upload before your code runs, while the `Length` check runs only after Kestrel has buffered the file.
4. Check the full magic bytes and cross-check them with the extension: JPEG starts with `FF D8 FF`, PNG starts with the full 8-byte `89 50 4E 47 0D 0A 1A 0A`. PNG bytes with a `.jpg` name (or the reverse) fail, and a 4-byte prefix alone is not enough. Reject anything else.
5. Save the file with a new GUID name plus the checked extension, in an `uploads` folder outside `wwwroot`.
6. Return `200` with the new file name. Do not return the user-supplied file name.
7. Test with curl and a real small image, a text file renamed to `.png`, a 3 MB file, and no file. Only the real small image must pass.
8. Add `GET /products/{id}/image` that serves the file with the correct content type, only after checking the file exists.

## Acceptance Criteria

- [ ] An upload for a missing product returns `404` and saves no file.
- [ ] Real JPG/PNG under 2 MB uploads and returns a GUID file name.
- [ ] A text file renamed to `.png` is rejected.
- [ ] A file over 2 MB is rejected.
- [ ] A file with no auth, or with a User token, is rejected (`401` / `403`).
- [ ] The saved file name is a GUID. The user file name is never used in the path.
- [ ] The file is stored outside `wwwroot`.
- [ ] The download endpoint sets the correct image content type.

## My Review Checklist

- [ ] Is the extension check an allow list, not a block list?
- [ ] Are magic bytes checked, or only the extension?
- [ ] Is the user file name used anywhere in a path? It must not be.
- [ ] Is there a size limit and a total quota? Who cleans old files?
- [ ] Is the upload endpoint protected by auth?
- [ ] Is there a virus scan plan before serving files in production?
- [ ] Would a file named `../../evil.exe` escape the folder? Prove it cannot.
