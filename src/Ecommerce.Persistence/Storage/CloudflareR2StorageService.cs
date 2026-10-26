using Amazon.S3;
using Amazon.S3.Model;
using Ecommerce.Application.Common.Storage;
using Microsoft.Extensions.Options;

namespace Ecommerce.Persistence.Storage;

public sealed class CloudflareR2StorageService : IStorageService
{
    private readonly CloudflareR2Options _options;
    private readonly IAmazonS3 _s3Client;

    public CloudflareR2StorageService(IOptions<CloudflareR2Options> options, IAmazonS3? s3Client = null)
    {
        _options = options.Value;
        if (s3Client is not null)
        {
            _s3Client = s3Client;
        }
        else
        {
            var config = new AmazonS3Config
            {
                ServiceURL = $"https://{_options.AccountId}.r2.cloudflarestorage.com",
                ForcePathStyle = true,
                AuthenticationRegion = string.IsNullOrWhiteSpace(_options.Region) ? "auto" : _options.Region
            };
            _s3Client = new AmazonS3Client(_options.AccessKeyId, _options.SecretAccessKey, config);
        }
    }

    public async Task<string> UploadFileAsync(string key, Stream fileStream, string contentType, CancellationToken ct = default)
    {
        var putRequest = new PutObjectRequest
        {
            BucketName = _options.BucketName,
            Key = key,
            InputStream = fileStream,
            ContentType = contentType,
            DisablePayloadSigning = true
        };

        await _s3Client.PutObjectAsync(putRequest, ct);
        return $"{_options.PublicBaseUrl.TrimEnd('/')}/{key.TrimStart('/')}";
    }

    public async Task DeleteFileAsync(string key, CancellationToken ct = default)
    {
        var deleteRequest = new DeleteObjectRequest
        {
            BucketName = _options.BucketName,
            Key = key
        };

        await _s3Client.DeleteObjectAsync(deleteRequest, ct);
    }
}
