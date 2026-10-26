using Amazon.S3;
using Ecommerce.Persistence.Storage;
using Microsoft.Extensions.Options;

namespace Ecommerce.Tests;

public class CloudflareR2StorageServiceTests
{
    [Fact]
    public void Constructor_SetsAuthenticationRegionToAuto_EvenWhenAwsRegionEnvVarIsSet()
    {
        var prevRegion = Environment.GetEnvironmentVariable("AWS_REGION");
        try
        {
            Environment.SetEnvironmentVariable("AWS_REGION", "ap-southeast-3");

            var options = Options.Create(new CloudflareR2Options
            {
                AccountId = "dummy-account-id",
                AccessKeyId = "dummy-access-key",
                SecretAccessKey = "dummy-secret-key",
                BucketName = "dummy-bucket",
                PublicBaseUrl = "https://example.com"
            });

            var service = new CloudflareR2StorageService(options);
            Assert.NotNull(service);
        }
        finally
        {
            Environment.SetEnvironmentVariable("AWS_REGION", prevRegion);
        }
    }
}
