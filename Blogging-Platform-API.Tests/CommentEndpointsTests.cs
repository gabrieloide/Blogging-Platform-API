using System.Net;
using System.Net.Http.Json;
using Blogging_Platform_API.DTO;

namespace Blogging_Platform_API.Tests;

public class CommentEndpointsTests : IClassFixture<BloggingApiFactory>
{
    private readonly HttpClient _client;

    public CommentEndpointsTests(BloggingApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Comment_Crud_And_NotFound_Flow()
    {
        // Setup category and post
        var catRes = await _client.PostAsJsonAsync("/categories", new CreateCategoryDTO { Name = "CommentsCat" });
        catRes.EnsureSuccessStatusCode();
        var cat = (await catRes.Content.ReadFromJsonAsync<CategoryDTO>())!;

        var postRes = await _client.PostAsJsonAsync("/posts", new CreatePostDTO
        {
            Title = "Post With Comments",
            Content = "Discuss below.",
            CategoryId = cat.Id
        });
        postRes.EnsureSuccessStatusCode();
        var post = (await postRes.Content.ReadFromJsonAsync<PostDTO>())!;

        // Comment on non-existent post returns 404
        var missingPostRes = await _client.PostAsJsonAsync("/posts/99999/comments", new CreateCommentDTO
        {
            AuthorName = "Alice",
            Content = "Hello"
        });
        Assert.Equal(HttpStatusCode.NotFound, missingPostRes.StatusCode);

        // Invalid comment returns 400
        var invalidRes = await _client.PostAsJsonAsync($"/posts/{post.Id}/comments", new CreateCommentDTO
        {
            AuthorName = "",
            Content = ""
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalidRes.StatusCode);

        // Create comment
        var createRes = await _client.PostAsJsonAsync($"/posts/{post.Id}/comments", new CreateCommentDTO
        {
            AuthorName = "Gabriel",
            Content = "Great post!"
        });
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var comment = (await createRes.Content.ReadFromJsonAsync<CommentDTO>())!;
        Assert.Equal("Gabriel", comment.AuthorName);
        Assert.Equal(post.Id, comment.PostId);

        // List comments for post
        var listRes = await _client.GetAsync($"/posts/{post.Id}/comments");
        Assert.Equal(HttpStatusCode.OK, listRes.StatusCode);
        var comments = (await listRes.Content.ReadFromJsonAsync<List<CommentDTO>>())!;
        Assert.Single(comments);

        // Update comment
        var updateRes = await _client.PutAsJsonAsync($"/posts/{post.Id}/comments/{comment.Id}", new UpdateCommentDTO
        {
            AuthorName = "Gabriel F.",
            Content = "Updated comment!"
        });
        Assert.Equal(HttpStatusCode.OK, updateRes.StatusCode);
        var updated = (await updateRes.Content.ReadFromJsonAsync<CommentDTO>())!;
        Assert.Equal("Updated comment!", updated.Content);

        // Delete comment
        var deleteRes = await _client.DeleteAsync($"/posts/{post.Id}/comments/{comment.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteRes.StatusCode);

        var getDeletedRes = await _client.GetAsync($"/posts/{post.Id}/comments/{comment.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getDeletedRes.StatusCode);
    }
}
