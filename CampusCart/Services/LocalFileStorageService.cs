using CampusCart.ServiceContracts;

namespace CampusCart.Services;

public class LocalFileStorageService : IFileStorageService
{
    private readonly IWebHostEnvironment _environment;
    private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB per image
    private const string ProductImagesSubfolder = "images/products";
    private const string ProfileImagesSubfolder = "images/profiles";

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    private static readonly HashSet<string> AllowedMimeTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/webp"
    };

    public LocalFileStorageService(IWebHostEnvironment environment)
    {
        _environment = environment;
    }

    public async Task<FileUploadResult> SaveProductImagesAsync(IEnumerable<IFormFile>? files, int maxFiles = 5, CancellationToken cancellationToken = default)
    {
        var validFiles = files?
            .Where(f => f is not null && f.Length > 0)
            .ToList() ?? new List<IFormFile>();

        if (validFiles.Count == 0)
        {
            return FileUploadResult.Ok(new List<string>());
        }

        if (validFiles.Count > maxFiles)
        {
            return FileUploadResult.Fail($"You can upload a maximum of {maxFiles} images at once.");
        }

        // Validate all files up front before writing anything to disk
        foreach (var file in validFiles)
        {
            var validationError = await ValidateImageAsync(file, cancellationToken);
            if (validationError is not null)
            {
                return FileUploadResult.Fail(validationError);
            }
        }

        string webRoot = _environment.WebRootPath
            ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        string targetDirectory = Path.Combine(webRoot, "images", "products");
        Directory.CreateDirectory(targetDirectory);

        var savedPaths = new List<string>();

        try
        {
            foreach (var file in validFiles)
            {
                string ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                string uniqueFileName = $"{Guid.NewGuid():N}{ext}";
                string physicalPath = Path.Combine(targetDirectory, uniqueFileName);

                await using (var stream = new FileStream(
                    physicalPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    bufferSize: 81920,
                    useAsync: true))
                {
                    await file.CopyToAsync(stream, cancellationToken);
                }

                savedPaths.Add($"/{ProductImagesSubfolder}/{uniqueFileName}");
            }

            return FileUploadResult.Ok(savedPaths);
        }
        catch
        {
            // Roll back any partially saved files if an IO error occurs mid-batch
            foreach (var path in savedPaths)
            {
                DeleteFile(path);
            }
            throw;
        }
    }

    public void DeleteFile(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return;
        }

        string webRoot = _environment.WebRootPath
            ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

        string sanitizedRelative = relativePath.TrimStart('/', '\\')
            .Replace('/', Path.DirectorySeparatorChar);

        string fullPath = Path.GetFullPath(Path.Combine(webRoot, sanitizedRelative));
        string allowedRoot = Path.GetFullPath(Path.Combine(webRoot, "images", "products"));

        // Guard against path traversal outside wwwroot/images/products
        if (!fullPath.StartsWith(allowedRoot, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }

    private static async Task<string?> ValidateImageAsync(IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length > MaxFileSizeBytes)
        {
            return $"'{file.FileName}' exceeds the 5 MB maximum size limit.";
        }

        string extension = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
        {
            return $"'{file.FileName}' has an unsupported file type. Only JPG, PNG, and WebP images are allowed.";
        }

        if (!AllowedMimeTypes.Contains(file.ContentType))
        {
            return $"'{file.FileName}' has an invalid content type.";
        }

        if (!await HasValidImageSignatureAsync(file, extension, cancellationToken))
        {
            return $"'{file.FileName}' is not a valid image file.";
        }

        return null;
    }

    private static async Task<bool> HasValidImageSignatureAsync(
        IFormFile file,
        string extension,
        CancellationToken cancellationToken)
    {
        byte[] header = new byte[12];
        await using var stream = file.OpenReadStream();
        int bytesRead = await stream.ReadAsync(header.AsMemory(0, header.Length), cancellationToken);

        if (bytesRead < 4)
        {
            return false;
        }

        return extension.ToLowerInvariant() switch
        {
            // JPEG: FF D8 FF
            ".jpg" or ".jpeg" => header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,

            // PNG: 89 50 4E 47 0D 0A 1A 0A
            ".png" => bytesRead >= 8
                && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
                && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A,

            // WebP: "RIFF" .... "WEBP"
            ".webp" => bytesRead >= 12
                && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
                && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50,

            _ => false
        };
    }

    public async Task<FileUploadResult> SaveProfileImageAsync(
    IFormFile? file,
    CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length == 0)
        {
            return FileUploadResult.Ok(new List<string>());
        }

        var validationError = await ValidateImageAsync(file, cancellationToken);
        if (validationError is not null)
        {
            return FileUploadResult.Fail(validationError);
        }

        string webRoot = _environment.WebRootPath
            ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        string targetDirectory = Path.Combine(webRoot, "images", "profiles");
        Directory.CreateDirectory(targetDirectory);

        string ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        string uniqueFileName = $"{Guid.NewGuid():N}{ext}";
        string physicalPath = Path.Combine(targetDirectory, uniqueFileName);

        await using (var stream = new FileStream(
            physicalPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true))
        {
            await file.CopyToAsync(stream, cancellationToken);
        }

        return FileUploadResult.Ok(new List<string> { $"/{ProfileImagesSubfolder}/{uniqueFileName}" });
    }
}
