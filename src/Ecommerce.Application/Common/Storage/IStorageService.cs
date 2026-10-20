namespace Ecommerce.Application.Common.Storage;

public interface IStorageService
{
    Task<string> UploadFileAsync(string key, Stream fileStream, string contentType, CancellationToken ct = default);
    Task DeleteFileAsync(string key, CancellationToken ct = default);
}
