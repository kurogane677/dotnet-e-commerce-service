using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Ecommerce.Application.Catalog;
using Ecommerce.Application.Models.Requests;
using Ecommerce.Domain.Entities.Product;
using Ecommerce.Domain.Entities.User;
using Ecommerce.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Ecommerce.Tests;

public sealed class ProductImageIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public ProductImageIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task AddProductImage_FirstImageDefaultsToPrimary()
    {
        var (sellerClient, sellerId) = await CreateAuthenticatedClientAsync("SELLER");
        var product = await CreateProductAsync(sellerId.ToString());

        var request = new CreateProductImageRequest("https://example.com/img1.png", null, false);
        var response = await sellerClient.PostAsJsonAsync($"/api/products/{product.Id}/images", request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(json.RootElement.GetProperty("success").GetBoolean());

        var data = json.RootElement.GetProperty("data");
        Assert.Equal("https://example.com/img1.png", data.GetProperty("url").GetString());
        Assert.Equal(0, data.GetProperty("sortOrder").GetInt32());
        Assert.True(data.GetProperty("isPrimary").GetBoolean());
    }

    [Fact]
    public async Task AddProductImage_SubsequentImagesIncrementSortOrder_AndRespectPrimaryFlag()
    {
        var (sellerClient, sellerId) = await CreateAuthenticatedClientAsync("SELLER");
        var product = await CreateProductAsync(sellerId.ToString());

        // First image (primary)
        await sellerClient.PostAsJsonAsync($"/api/products/{product.Id}/images", new CreateProductImageRequest("https://example.com/1.png"));

        // Second image set as primary
        var response = await sellerClient.PostAsJsonAsync(
            $"/api/products/{product.Id}/images",
            new CreateProductImageRequest("https://example.com/2.png", null, true)
        );

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var data = json.RootElement.GetProperty("data");
        Assert.Equal(1, data.GetProperty("sortOrder").GetInt32());
        Assert.True(data.GetProperty("isPrimary").GetBoolean());

        // Check list of images: first image should have isPrimary = false now
        var listResponse = await _client.GetAsync($"/api/products/{product.Id}/images");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        using var listJson = JsonDocument.Parse(await listResponse.Content.ReadAsStringAsync());
        var listData = listJson.RootElement.GetProperty("data").EnumerateArray().ToList();
        Assert.Equal(2, listData.Count);

        var firstImg = listData.First(x => x.GetProperty("sortOrder").GetInt32() == 0);
        var secondImg = listData.First(x => x.GetProperty("sortOrder").GetInt32() == 1);
        Assert.False(firstImg.GetProperty("isPrimary").GetBoolean());
        Assert.True(secondImg.GetProperty("isPrimary").GetBoolean());
    }

    [Fact]
    public async Task AddProductImage_DuplicateSortOrder_ReturnsConflict()
    {
        var (sellerClient, sellerId) = await CreateAuthenticatedClientAsync("SELLER");
        var product = await CreateProductAsync(sellerId.ToString());

        await sellerClient.PostAsJsonAsync($"/api/products/{product.Id}/images", new CreateProductImageRequest("https://example.com/1.png", 5));
        var dup = await sellerClient.PostAsJsonAsync($"/api/products/{product.Id}/images", new CreateProductImageRequest("https://example.com/2.png", 5));

        Assert.Equal(HttpStatusCode.Conflict, dup.StatusCode);
    }

    [Fact]
    public async Task UpdateProductImage_CanUpdateUrlSortOrderAndPrimary()
    {
        var (sellerClient, sellerId) = await CreateAuthenticatedClientAsync("SELLER");
        var product = await CreateProductAsync(sellerId.ToString());

        var addRes = await sellerClient.PostAsJsonAsync($"/api/products/{product.Id}/images", new CreateProductImageRequest("https://example.com/orig.png", 0));
        using var addJson = JsonDocument.Parse(await addRes.Content.ReadAsStringAsync());
        var imageId = addJson.RootElement.GetProperty("data").GetProperty("id").GetGuid();

        var updateReq = new UpdateProductImageRequest("https://example.com/updated.png", 2, true);
        var updateRes = await sellerClient.PutAsJsonAsync($"/api/products/{product.Id}/images/{imageId}", updateReq);

        Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);
        using var updateJson = JsonDocument.Parse(await updateRes.Content.ReadAsStringAsync());
        var updatedData = updateJson.RootElement.GetProperty("data");
        Assert.Equal("https://example.com/updated.png", updatedData.GetProperty("url").GetString());
        Assert.Equal(2, updatedData.GetProperty("sortOrder").GetInt32());
        Assert.True(updatedData.GetProperty("isPrimary").GetBoolean());
    }

    [Fact]
    public async Task DeleteProductImage_ReassignsPrimaryIfDeletedWasPrimary()
    {
        var (sellerClient, sellerId) = await CreateAuthenticatedClientAsync("SELLER");
        var product = await CreateProductAsync(sellerId.ToString());

        var res1 = await sellerClient.PostAsJsonAsync($"/api/products/{product.Id}/images", new CreateProductImageRequest("https://example.com/1.png", 0, true));
        using var j1 = JsonDocument.Parse(await res1.Content.ReadAsStringAsync());
        var img1Id = j1.RootElement.GetProperty("data").GetProperty("id").GetGuid();

        await sellerClient.PostAsJsonAsync($"/api/products/{product.Id}/images", new CreateProductImageRequest("https://example.com/2.png", 1, false));

        // Delete first image (which is primary)
        var delRes = await sellerClient.DeleteAsync($"/api/products/{product.Id}/images/{img1Id}");
        Assert.Equal(HttpStatusCode.NoContent, delRes.StatusCode);

        // Remaining image must become primary
        var listRes = await _client.GetAsync($"/api/products/{product.Id}/images");
        using var listJ = JsonDocument.Parse(await listRes.Content.ReadAsStringAsync());
        var remaining = listJ.RootElement.GetProperty("data").EnumerateArray().ToList();
        Assert.Single(remaining);
        Assert.True(remaining[0].GetProperty("isPrimary").GetBoolean());
    }

    [Fact]
    public async Task ProductImage_Authorization_DifferentSellerForbidden_AdminAllowed()
    {
        var (seller1Client, seller1Id) = await CreateAuthenticatedClientAsync("SELLER");
        var (seller2Client, _) = await CreateAuthenticatedClientAsync("SELLER");
        var (adminClient, _) = await CreateAuthenticatedClientAsync("ADMIN");

        var product = await CreateProductAsync(seller1Id.ToString());

        // Seller 2 attempts to add image -> Forbidden
        var forbiddenRes = await seller2Client.PostAsJsonAsync(
            $"/api/products/{product.Id}/images",
            new CreateProductImageRequest("https://example.com/hack.png")
        );
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenRes.StatusCode);

        // Admin adds image -> OK
        var adminRes = await adminClient.PostAsJsonAsync(
            $"/api/products/{product.Id}/images",
            new CreateProductImageRequest("https://example.com/admin.png")
        );
        Assert.Equal(HttpStatusCode.Created, adminRes.StatusCode);
    }

    [Fact]
    public async Task ProductGet_IncludesImagesInResponse()
    {
        var (sellerClient, sellerId) = await CreateAuthenticatedClientAsync("SELLER");
        var product = await CreateProductAsync(sellerId.ToString());

        await sellerClient.PostAsJsonAsync($"/api/products/{product.Id}/images", new CreateProductImageRequest("https://example.com/p1.png", 1, true));
        await sellerClient.PostAsJsonAsync($"/api/products/{product.Id}/images", new CreateProductImageRequest("https://example.com/p2.png", 0, false));

        var res = await _client.GetAsync($"/api/products/{product.Id}");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        using var json = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        var images = json.RootElement.GetProperty("data").GetProperty("images").EnumerateArray().ToList();
        Assert.Equal(2, images.Count);
        // Ordered by sort_order
        Assert.Equal(0, images[0].GetProperty("sortOrder").GetInt32());
        Assert.Equal(1, images[1].GetProperty("sortOrder").GetInt32());
    }

    private static byte[] CreateValid1x1PngBytes()
    {
        // Minimal valid 1x1 PNG
        return Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");
    }

    [Fact]
    public async Task UploadProductImage_ValidFile_UploadsAndCreatesImageRecord()
    {
        var (sellerClient, sellerId) = await CreateAuthenticatedClientAsync("SELLER");
        var product = await CreateProductAsync(sellerId.ToString());

        using var form = new MultipartFormDataContent();
        var fileBytes = CreateValid1x1PngBytes();
        var fileContent = new ByteArrayContent(fileBytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(fileContent, "file", "photo.png");
        form.Add(new StringContent("true"), "isPrimary");

        var response = await sellerClient.PostAsync($"/api/products/{product.Id}/images/upload", form);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(json.RootElement.GetProperty("success").GetBoolean());

        var data = json.RootElement.GetProperty("data");
        Assert.Contains($"/products/{product.Id}/", data.GetProperty("url").GetString()!);
        Assert.EndsWith(".webp", data.GetProperty("url").GetString()!);
        Assert.True(data.GetProperty("isPrimary").GetBoolean());
    }

    [Fact]
    public async Task UploadProductImage_Exceeds1MB_ReturnsBadRequest()
    {
        var (sellerClient, sellerId) = await CreateAuthenticatedClientAsync("SELLER");
        var product = await CreateProductAsync(sellerId.ToString());

        using var form = new MultipartFormDataContent();
        // 1MB + 1 byte
        var largeBytes = new byte[1 * 1024 * 1024 + 1];
        var fileContent = new ByteArrayContent(largeBytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(fileContent, "file", "big.png");

        var response = await sellerClient.PostAsync($"/api/products/{product.Id}/images/upload", form);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UploadProductImage_InvalidMimeType_ReturnsBadRequest()
    {
        var (sellerClient, sellerId) = await CreateAuthenticatedClientAsync("SELLER");
        var product = await CreateProductAsync(sellerId.ToString());

        using var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent("echo bad"u8.ToArray());
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/x-sh");
        form.Add(fileContent, "file", "script.sh");

        var response = await sellerClient.PostAsync($"/api/products/{product.Id}/images/upload", form);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UploadProductImage_FakeExtensionWithInvalidContent_ReturnsBadRequest()
    {
        var (sellerClient, sellerId) = await CreateAuthenticatedClientAsync("SELLER");
        var product = await CreateProductAsync(sellerId.ToString());

        using var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent("not a real image binary"u8.ToArray());
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(fileContent, "file", "fake.png");

        var response = await sellerClient.PostAsync($"/api/products/{product.Id}/images/upload", form);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task DeleteProductImage_CleansUpStorage()
    {
        var (sellerClient, sellerId) = await CreateAuthenticatedClientAsync("SELLER");
        var product = await CreateProductAsync(sellerId.ToString());

        using var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(CreateValid1x1PngBytes());
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(fileContent, "file", "test.png");

        var uploadRes = await sellerClient.PostAsync($"/api/products/{product.Id}/images/upload", form);
        Assert.Equal(HttpStatusCode.Created, uploadRes.StatusCode);
        using var json = JsonDocument.Parse(await uploadRes.Content.ReadAsStringAsync());
        var imageId = json.RootElement.GetProperty("data").GetProperty("id").GetGuid();

        var delRes = await sellerClient.DeleteAsync($"/api/products/{product.Id}/images/{imageId}");
        Assert.Equal(HttpStatusCode.NoContent, delRes.StatusCode);

        var listRes = await _client.GetAsync($"/api/products/{product.Id}/images");
        using var listJson = JsonDocument.Parse(await listRes.Content.ReadAsStringAsync());
        Assert.Empty(listJson.RootElement.GetProperty("data").EnumerateArray());
    }

    private async Task<(HttpClient Client, Guid UserId)> CreateAuthenticatedClientAsync(string roleName)
    {
        var email = $"user-{Guid.NewGuid():N}@example.com";
        await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            fullName = $"{roleName} User",
            username = $"u{Guid.NewGuid():N}"[..15],
            email = email,
            password = "SecurePassword123!"
        });

        Guid userId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
            var user = db.Users.First(u => u.Email == email);
            userId = user.Id;
            var role = db.Roles.FirstOrDefault(r => r.Name == roleName) ?? new Roles { Id = Guid.NewGuid(), Name = roleName };
            if (!db.Roles.Any(r => r.Name == roleName)) db.Roles.Add(role);
            db.UserRoles.Add(new UserRoles { UserId = user.Id, RoleId = role.Id });
            await db.SaveChangesAsync();
        }

        var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest { email = email, password = "SecurePassword123!" });
        using var loginJson = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        var token = loginJson.RootElement.GetProperty("data").GetProperty("tokens").GetProperty("accessToken").GetString()!;

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return (client, userId);
    }

    private async Task<Products> CreateProductAsync(string createdBy)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
        var product = new Products
        {
            Id = Guid.NewGuid(),
            Name = $"Test Product {Guid.NewGuid():N}",
            Sku = $"SKU-{Guid.NewGuid():N}"[..12],
            Price = 50m,
            StockQty = 10,
            IsActive = true,
            CreatedBy = createdBy,
            CreatedAt = DateTime.UtcNow
        };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return product;
    }
}
