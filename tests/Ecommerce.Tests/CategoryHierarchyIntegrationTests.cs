using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Ecommerce.Application.Catalog;
using Ecommerce.Application.Models.Requests;
using Ecommerce.Domain.Entities.User;
using Ecommerce.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace Ecommerce.Tests;

public sealed class CategoryHierarchyIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public CategoryHierarchyIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CreateCategory_DuplicateNameCaseInsensitive_ReturnsConflict()
    {
        var adminClient = await CreateAdminClientAsync();
        var uniqueSuffix = Guid.NewGuid().ToString("N")[..6];
        var name = $"Electronics_{uniqueSuffix}";

        var first = await adminClient.PostAsJsonAsync("/api/categories", new CreateCategoryRequest(name, null));
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        // Attempt exact duplicate
        var exactDup = await adminClient.PostAsJsonAsync("/api/categories", new CreateCategoryRequest(name, null));
        Assert.Equal(HttpStatusCode.Conflict, exactDup.StatusCode);

        // Attempt case-insensitive duplicate
        var caseDup = await adminClient.PostAsJsonAsync("/api/categories", new CreateCategoryRequest(name.ToLowerInvariant(), null));
        Assert.Equal(HttpStatusCode.Conflict, caseDup.StatusCode);
    }

    [Fact]
    public async Task UpdateCategory_SelfParent_ReturnsBadRequest()
    {
        var adminClient = await CreateAdminClientAsync();
        var uniqueSuffix = Guid.NewGuid().ToString("N")[..6];
        var createRes = await adminClient.PostAsJsonAsync("/api/categories", new CreateCategoryRequest($"SelfParent_{uniqueSuffix}", null));
        Assert.Equal(HttpStatusCode.OK, createRes.StatusCode);
        var categoryId = (await ReadDataAsync(createRes)).GetProperty("id").GetGuid();

        // Update with ParentId = Id
        var updateRes = await adminClient.PutAsJsonAsync($"/api/categories/{categoryId}", new UpdateCategoryRequest($"SelfParent_{uniqueSuffix}", categoryId));
        Assert.Equal(HttpStatusCode.BadRequest, updateRes.StatusCode);
    }

    [Fact]
    public async Task UpdateCategory_IndirectCycle_ReturnsBadRequest()
    {
        var adminClient = await CreateAdminClientAsync();
        var marker = Guid.NewGuid().ToString("N")[..6];

        // A -> B -> C
        var resA = await adminClient.PostAsJsonAsync("/api/categories", new CreateCategoryRequest($"CatA_{marker}", null));
        var idA = (await ReadDataAsync(resA)).GetProperty("id").GetGuid();

        var resB = await adminClient.PostAsJsonAsync("/api/categories", new CreateCategoryRequest($"CatB_{marker}", idA));
        var idB = (await ReadDataAsync(resB)).GetProperty("id").GetGuid();

        var resC = await adminClient.PostAsJsonAsync("/api/categories", new CreateCategoryRequest($"CatC_{marker}", idB));
        var idC = (await ReadDataAsync(resC)).GetProperty("id").GetGuid();

        // Try setting A's parent to C (A -> C, while C -> B -> A). Forms cycle: C -> B -> A -> C
        var cycleRes = await adminClient.PutAsJsonAsync($"/api/categories/{idA}", new UpdateCategoryRequest($"CatA_{marker}", idC));
        Assert.Equal(HttpStatusCode.BadRequest, cycleRes.StatusCode);
    }

    [Fact]
    public async Task UpdateCategory_DeletedParent_ReturnsNotFound()
    {
        var adminClient = await CreateAdminClientAsync();
        var marker = Guid.NewGuid().ToString("N")[..6];

        var resParent = await adminClient.PostAsJsonAsync("/api/categories", new CreateCategoryRequest($"Parent_{marker}", null));
        var parentId = (await ReadDataAsync(resParent)).GetProperty("id").GetGuid();

        var resChild = await adminClient.PostAsJsonAsync("/api/categories", new CreateCategoryRequest($"Child_{marker}", null));
        var childId = (await ReadDataAsync(resChild)).GetProperty("id").GetGuid();

        // Soft-delete parent
        var delRes = await adminClient.DeleteAsync($"/api/categories/{parentId}");
        Assert.Equal(HttpStatusCode.NoContent, delRes.StatusCode);

        // Try assigning deleted parent
        var updateRes = await adminClient.PutAsJsonAsync($"/api/categories/{childId}", new UpdateCategoryRequest($"Child_{marker}", parentId));
        Assert.Equal(HttpStatusCode.NotFound, updateRes.StatusCode);
    }

    private async Task<HttpClient> CreateAdminClientAsync()
    {
        var email = $"admin-{Guid.NewGuid():N}@example.com";
        await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            fullName = "Admin User",
            username = $"adm{Guid.NewGuid():N}"[..15],
            email = email,
            password = "SecurePassword123!"
        });

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DatabaseContext>();
            var user = db.Users.First(u => u.Email == email);
            var role = db.Roles.FirstOrDefault(r => r.Name == "ADMIN") ?? new Roles { Id = Guid.NewGuid(), Name = "ADMIN" };
            if (!db.Roles.Any(r => r.Name == "ADMIN")) db.Roles.Add(role);
            db.UserRoles.Add(new UserRoles { UserId = user.Id, RoleId = role.Id });
            await db.SaveChangesAsync();
        }

        var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest { email = email, password = "SecurePassword123!" });
        using var loginJson = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        var token = loginJson.RootElement.GetProperty("data").GetProperty("tokens").GetProperty("accessToken").GetString()!;

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task<JsonElement> ReadDataAsync(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(content);
        return doc.RootElement.GetProperty("data").Clone();
    }
}
