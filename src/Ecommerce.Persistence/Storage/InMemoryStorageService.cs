using System.Collections.Concurrent;
using Ecommerce.Application.Common.Storage;

namespace Ecommerce.Persistence.Storage;

public sealed class InMemoryStorageService : IStorageService
{
    private readonly ConcurrentDictionary<string, byte[]> _storage = new();
    private readonly string _baseUrl;

    public InMemoryStorageService(string baseUrl = "https://mock-storage.local")
    {
        _baseUrl = baseUrl.TrimEnd('/');
    }

    public async Task<string> UploadFileAsync(string key, Stream fileStream, string contentType, CancellationToken ct = default)
    {
        using var ms = new MemoryStream();
        await fileStream.CopyToAsync(ms, ct);
        _storage[key] = ms.ToArray();
        return $"{_baseUrl}/{key.TrimStart('/')}";
    }

    public Task DeleteFileAsync(string key, CancellationToken ct = default)
    {
        _storage.TryRemove(key, out _);
        return Task.CompletedTask;
    }

    public bool HasFile(string key) => _storage.ContainsKey(key);
}
