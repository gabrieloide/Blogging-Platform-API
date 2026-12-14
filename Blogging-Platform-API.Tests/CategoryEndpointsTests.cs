using System.Net;
using System.Net.Http.Json;
using Blogging_Platform_API.DTO;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Blogging_Platform_API.Tests;

public class CategoryEndpointsTests : IClassFixture<BloggingApiFactory>
{
    private readonly HttpClient _client;

    public CategoryEndpointsTests(BloggingApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Category_Crud_And_Validation_Flow()
    {
        // Create valid category
        var createRes = await _client.PostAsJsonAsync("/categories", new CreateCategoryDTO { Name = "Technology" });
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var created = await createRes.Content.ReadFromJsonAsync<CategoryDTO>();
        Assert.NotNull(created);
        Assert.Equal("Technology", created.Name);

        // Duplicate category (case-insensitive) returns 409 Conflict ProblemDetails
        var dupRes = await _client.PostAsJsonAsync("/categories", new CreateCategoryDTO { Name = "technology" });
        Assert.Equal(HttpStatusCode.Conflict, dupRes.StatusCode);
        var dupProblem = await dupRes.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(dupProblem);
        Assert.Equal(409, dupProblem.Status);

        // Empty name returns 400 ValidationProblem
        var invalidRes = await _client.PostAsJsonAsync("/categories", new CreateCategoryDTO { Name = "   " });
        Assert.Equal(HttpStatusCode.BadRequest, invalidRes.StatusCode);
        var validationProblem = await invalidRes.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.NotNull(validationProblem);
        Assert.True(validationProblem.Errors.ContainsKey("Name"));

        // Get by ID
        var getRes = await _client.GetAsync($"/categories/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getRes.StatusCode);
        var fetched = await getRes.Content.ReadFromJsonAsync<CategoryDTO>();
        Assert.NotNull(fetched);
        Assert.Equal(created.Id, fetched.Id);

        // List all
        var listRes = await _client.GetAsync("/categories");
        Assert.Equal(HttpStatusCode.OK, listRes.StatusCode);
        var list = await listRes.Content.ReadFromJsonAsync<List<CategoryDTO>>();
        Assert.NotNull(list);
        Assert.Contains(list, c => c.Id == created.Id);

        // Update
        var updateRes = await _client.PutAsJsonAsync($"/categories/{created.Id}", new UpdateCategoryDTO { Name = "Software Engineering" });
        Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);
        var updated = await updateRes.Content.ReadFromJsonAsync<CategoryDTO>();
        Assert.NotNull(updated);
        Assert.Equal("Software Engineering", updated.Name);

        // Delete
        var deleteRes = await _client.DeleteAsync($"/categories/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteRes.StatusCode);

        // Get after delete returns 404
        var notFoundRes = await _client.GetAsync($"/categories/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, notFoundRes.StatusCode);
    }

    [Fact]
    public async Task DeleteCategory_InUse_ReturnsConflict()
    {
        var catRes = await _client.PostAsJsonAsync("/categories", new CreateCategoryDTO { Name = "InUseCategory" });
        catRes.EnsureSuccessStatusCode();
        var cat = (await catRes.Content.ReadFromJsonAsync<CategoryDTO>())!;

        var postRes = await _client.PostAsJsonAsync("/posts", new CreatePostDTO
        {
            Title = "Post blocking category delete",
            Content = "Some content",
            CategoryId = cat.Id,
            Tags = ["dotnet"]
        });
        postRes.EnsureSuccessStatusCode();

        var deleteRes = await _client.DeleteAsync($"/categories/{cat.Id}");
        Assert.Equal(HttpStatusCode.Conflict, deleteRes.StatusCode);
    }
}
