using Blogging_Platform_API.DTO;
using Blogging_Platform_API.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Blogging_Platform_API.Endpoints;

public static class CommentEndpoints
{
    private const string GetCommentByIdRoute = "GetCommentById";

    public static void MapCommentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/posts/{postId:int}/comments")
            .WithTags("Comments");

        group.MapGet("/", GetCommentsForPost)
            .WithName("GetCommentsForPost")
            .WithSummary("List all comments for a post")
            .Produces<List<CommentDTO>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{commentId:int}", GetCommentById)
            .WithName(GetCommentByIdRoute)
            .WithSummary("Get a specific comment for a post")
            .Produces<CommentDTO>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateComment)
            .WithName("CreateComment")
            .WithSummary("Add a comment to a post")
            .Produces<CommentDTO>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{commentId:int}", UpdateComment)
            .WithName("UpdateComment")
            .WithSummary("Update an existing comment")
            .Produces<CommentDTO>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{commentId:int}", DeleteComment)
            .WithName("DeleteComment")
            .WithSummary("Delete a comment")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    public static async Task<IResult> GetCommentsForPost(int postId, BloggingPlatformDb db, CancellationToken ct)
    {
        var postExists = await db.Posts.AnyAsync(p => p.Id == postId, ct);
        if (!postExists)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Post not found",
                detail: $"Post with ID {postId} was not found.");
        }

        var comments = await db.Comments
            .AsNoTracking()
            .Where(c => c.PostId == postId)
            .OrderByDescending(c => c.CreatedAt)
            .ThenByDescending(c => c.Id)
            .Select(c => new CommentDTO
            {
                Id = c.Id,
                PostId = c.PostId,
                AuthorName = c.AuthorName,
                Content = c.Content,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt
            })
            .ToListAsync(ct);

        return TypedResults.Ok(comments);
    }

    public static async Task<IResult> GetCommentById(int postId, int commentId, BloggingPlatformDb db, CancellationToken ct)
    {
        var comment = await db.Comments
            .AsNoTracking()
            .Where(c => c.PostId == postId && c.Id == commentId)
            .Select(c => new CommentDTO
            {
                Id = c.Id,
                PostId = c.PostId,
                AuthorName = c.AuthorName,
                Content = c.Content,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt
            })
            .FirstOrDefaultAsync(ct);

        if (comment is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Comment not found",
                detail: $"Comment with ID {commentId} on post {postId} was not found.");
        }

        return TypedResults.Ok(comment);
    }

    public static async Task<IResult> CreateComment(int postId, CreateCommentDTO dto, BloggingPlatformDb db, CancellationToken ct)
    {
        var errors = ValidationHelper.Validate(dto);
        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var postExists = await db.Posts.AnyAsync(p => p.Id == postId, ct);
        if (!postExists)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Post not found",
                detail: $"Post with ID {postId} was not found.");
        }

        var now = DateTime.UtcNow;
        var comment = new Comment
        {
            PostId = postId,
            AuthorName = dto.AuthorName.Trim(),
            Content = dto.Content.Trim(),
            CreatedAt = now,
            UpdatedAt = now
        };

        db.Comments.Add(comment);
        await db.SaveChangesAsync(ct);

        var response = new CommentDTO
        {
            Id = comment.Id,
            PostId = comment.PostId,
            AuthorName = comment.AuthorName,
            Content = comment.Content,
            CreatedAt = comment.CreatedAt,
            UpdatedAt = comment.UpdatedAt
        };

        return TypedResults.CreatedAtRoute(response, GetCommentByIdRoute, new { postId, commentId = comment.Id });
    }

    public static async Task<IResult> UpdateComment(int postId, int commentId, UpdateCommentDTO dto, BloggingPlatformDb db, CancellationToken ct)
    {
        var errors = ValidationHelper.Validate(dto);
        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var comment = await db.Comments
            .FirstOrDefaultAsync(c => c.PostId == postId && c.Id == commentId, ct);

        if (comment is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Comment not found",
                detail: $"Comment with ID {commentId} on post {postId} was not found.");
        }

        comment.AuthorName = dto.AuthorName.Trim();
        comment.Content = dto.Content.Trim();
        comment.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);

        var response = new CommentDTO
        {
            Id = comment.Id,
            PostId = comment.PostId,
            AuthorName = comment.AuthorName,
            Content = comment.Content,
            CreatedAt = comment.CreatedAt,
            UpdatedAt = comment.UpdatedAt
        };

        return TypedResults.Ok(response);
    }

    public static async Task<IResult> DeleteComment(int postId, int commentId, BloggingPlatformDb db, CancellationToken ct)
    {
        var comment = await db.Comments
            .FirstOrDefaultAsync(c => c.PostId == postId && c.Id == commentId, ct);

        if (comment is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Comment not found",
                detail: $"Comment with ID {commentId} on post {postId} was not found.");
        }

        db.Comments.Remove(comment);
        await db.SaveChangesAsync(ct);

        return TypedResults.NoContent();
    }
}
