using System.Net;
using System.Net.Http.Json;
using Blogging_Platform_API.DTO;

namespace Blogging_Platform_API.Tests;

public class PostEndpointsTests : IClassFixture<BloggingApiFactory>
{
    private readonly HttpClient _client;

    public PostEndpointsTests(BloggingApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Post_Crud_Search_Pagination_And_Validation_Flow()
    {
        // Health & OpenAPI check
        var healthRes = await _client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, healthRes.StatusCode);

        var openApiRes = await _client.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, openApiRes.StatusCode);

        // Create category
        var catRes = await _client.PostAsJsonAsync("/categories", new CreateCategoryDTO { Name = "Architecture" });
        catRes.EnsureSuccessStatusCode();
        var category = (await catRes.Content.ReadFromJsonAsync<CategoryDTO>())!;

        // Create post with invalid categoryId returns 400 ValidationProblem
        var invalidCatRes = await _client.PostAsJsonAsync("/posts", new CreatePostDTO
        {
            Title = "Invalid Post",
            Content = "Body",
            CategoryId = 99999
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidCatRes.StatusCode);

        // Create two posts with same title to verify unique slug generation
        var post1Res = await _client.PostAsJsonAsync("/posts", new CreatePostDTO
        {
            Title = "Clean Minimal APIs in .NET 10",
            Content = "Using TypedResults and ProblemDetails.",
            CategoryId = category.Id,
            Tags = ["dotnet", "minimal-api"]
        });
        Assert.Equal(HttpStatusCode.Created, post1Res.StatusCode);
        var post1 = (await post1Res.Content.ReadFromJsonAsync<PostDTO>())!;
        Assert.Equal("clean-minimal-apis-in-net-10", post1.Slug);
        Assert.Equal(2, post1.Tags.Count);

        var post2Res = await _client.PostAsJsonAsync("/posts", new CreatePostDTO
        {
            Title = "Clean Minimal APIs in .NET 10",
            Content = "Second article with same title.",
            CategoryId = category.Id,
            Tags = ["efcore"]
        });
        Assert.Equal(HttpStatusCode.Created, post2Res.StatusCode);
        var post2 = (await post2Res.Content.ReadFromJsonAsync<PostDTO>())!;
        Assert.Equal("clean-minimal-apis-in-net-10-2", post2.Slug);

        // Get by slug
        var slugRes = await _client.GetAsync($"/posts/slug/{post1.Slug}");
        Assert.Equal(HttpStatusCode.OK, slugRes.StatusCode);
        var bySlug = (await slugRes.Content.ReadFromJsonAsync<PostDTO>())!;
        Assert.Equal(post1.Id, bySlug.Id);

        // Search by term
        var searchRes = await _client.GetAsync("/posts?search=TypedResults");
        Assert.Equal(HttpStatusCode.OK, searchRes.StatusCode);
        var searchPage = (await searchRes.Content.ReadFromJsonAsync<PagedResponse<PostDTO>>())!;
        Assert.Single(searchPage.Items);
        Assert.Equal(post1.Id, searchPage.Items[0].Id);

        // Filter by tag
        var tagFilterRes = await _client.GetAsync("/posts?tag=efcore");
        Assert.Equal(HttpStatusCode.OK, tagFilterRes.StatusCode);
        var tagPage = (await tagFilterRes.Content.ReadFromJsonAsync<PagedResponse<PostDTO>>())!;
        Assert.Single(tagPage.Items);
        Assert.Equal(post2.Id, tagPage.Items[0].Id);

        // Pagination
        var pagedRes = await _client.GetAsync($"/posts?categoryId={category.Id}&page=1&pageSize=1");
        Assert.Equal(HttpStatusCode.OK, pagedRes.StatusCode);
        var paged = (await pagedRes.Content.ReadFromJsonAsync<PagedResponse<PostDTO>>())!;
        Assert.Single(paged.Items);
        Assert.Equal(2, paged.TotalCount);
        Assert.Equal(2, paged.TotalPages);

        // Update post
        var updateRes = await _client.PutAsJsonAsync($"/posts/{post1.Id}", new UpdatePostDTO
        {
            Title = "Updated Minimal APIs Guide",
            Content = "Updated content.",
            CategoryId = category.Id,
            Tags = ["dotnet"]
        });
        Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);
        var updated = (await updateRes.Content.ReadFromJsonAsync<PostDTO>())!;
        Assert.Equal("updated-minimal-apis-guide", updated.Slug);
        Assert.NotNull(updated.UpdatedAt);
        Assert.Single(updated.Tags);

        // Delete post
        var deleteRes = await _client.DeleteAsync($"/posts/{post2.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteRes.StatusCode);

        var notFoundRes = await _client.GetAsync($"/posts/{post2.Id}");
        Assert.Equal(HttpStatusCode.NotFound, notFoundRes.StatusCode);
    }
}
