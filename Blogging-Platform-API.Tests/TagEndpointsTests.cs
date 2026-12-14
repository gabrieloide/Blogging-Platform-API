using System.Net;
using System.Net.Http.Json;
using Blogging_Platform_API.DTO;
using Microsoft.AspNetCore.Mvc;

namespace Blogging_Platform_API.Tests;

public class TagEndpointsTests : IClassFixture<BloggingApiFactory>
{
    private readonly HttpClient _client;

    public TagEndpointsTests(BloggingApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Tag_Crud_And_Error_Flow()
    {
        // Create
        var createRes = await _client.PostAsJsonAsync("/tags", new CreateTagDTO { Name = "CSharp" });
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var created = (await createRes.Content.ReadFromJsonAsync<TagDTO>())!;
        Assert.Equal("CSharp", created.Name);

        // Duplicate returns 409
        var dupRes = await _client.PostAsJsonAsync("/tags", new CreateTagDTO { Name = "csharp" });
        Assert.Equal(HttpStatusCode.Conflict, dupRes.StatusCode);

        // Invalid returns 400
        var invalidRes = await _client.PostAsJsonAsync("/tags", new CreateTagDTO { Name = "" });
        Assert.Equal(HttpStatusCode.BadRequest, invalidRes.StatusCode);

        // Get by ID
        var getRes = await _client.GetAsync($"/tags/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getRes.StatusCode);

        // List
        var listRes = await _client.GetAsync("/tags");
        Assert.Equal(HttpStatusCode.OK, listRes.StatusCode);
        var tags = await listRes.Content.ReadFromJsonAsync<List<TagDTO>>();
        Assert.NotNull(tags);
        Assert.Contains(tags, t => t.Id == created.Id);

        // Update
        var updateRes = await _client.PutAsJsonAsync($"/tags/{created.Id}", new UpdateTagDTO { Name = "DotNet10" });
        Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);
        var updated = (await updateRes.Content.ReadFromJsonAsync<TagDTO>())!;
        Assert.Equal("DotNet10", updated.Name);

        // Delete
        var deleteRes = await _client.DeleteAsync($"/tags/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteRes.StatusCode);

        // Get non-existent returns 404 ProblemDetails
        var notFoundRes = await _client.GetAsync($"/tags/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, notFoundRes.StatusCode);
        var problem = await notFoundRes.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(404, problem.Status);
    }
}
