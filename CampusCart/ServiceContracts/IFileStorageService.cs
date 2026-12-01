namespace CampusCart.ServiceContracts;

public record FileUploadResult(bool Success, List<string> SavedPaths, string? Error = null)
{
    public static FileUploadResult Ok(List<string> paths) => new(true, paths, null);
    public static FileUploadResult Fail(string error) => new(false, new List<string>(), error);
}

public interface IFileStorageService
{
    Task<FileUploadResult> SaveProductImagesAsync(IEnumerable<IFormFile>? files, int maxFiles = 5, CancellationToken cancellationToken = default);
    void DeleteFile(string? relativePath);
    Task<FileUploadResult> SaveProfileImageAsync(IFormFile? file, CancellationToken cancellationToken = default);
}