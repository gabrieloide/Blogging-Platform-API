using Blogging_Platform_API.DTO;
using Blogging_Platform_API.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Blogging_Platform_API.Endpoints;

public static class TagEndpoints
{
    private const string GetTagByIdRoute = "GetTagById";

    public static void MapTagEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/tags")
            .WithTags("Tags");

        group.MapGet("/", GetAllTags)
            .WithName("GetAllTags")
            .WithSummary("List all tags")
            .Produces<List<TagDTO>>(StatusCodes.Status200OK);

        group.MapGet("/{id:int}", GetTagById)
            .WithName(GetTagByIdRoute)
            .WithSummary("Get a tag by ID")
            .Produces<TagDTO>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateTag)
            .WithName("CreateTag")
            .WithSummary("Create a new tag")
            .Produces<TagDTO>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id:int}", UpdateTag)
            .WithName("UpdateTag")
            .WithSummary("Update an existing tag")
            .Produces<TagDTO>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id:int}", DeleteTag)
            .WithName("DeleteTag")
            .WithSummary("Delete a tag")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    public static async Task<IResult> GetAllTags(BloggingPlatformDb db, CancellationToken ct)
    {
        var tags = await db.Tags
            .AsNoTracking()
            .OrderBy(t => t.Name)
            .Select(t => new TagDTO { Id = t.Id, Name = t.Name })
            .ToListAsync(ct);

        return TypedResults.Ok(tags);
    }

    public static async Task<IResult> GetTagById(int id, BloggingPlatformDb db, CancellationToken ct)
    {
        var tag = await db.Tags
            .AsNoTracking()
            .Where(t => t.Id == id)
            .Select(t => new TagDTO { Id = t.Id, Name = t.Name })
            .FirstOrDefaultAsync(ct);

        if (tag is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Tag not found",
                detail: $"Tag with ID {id} was not found.");
        }

        return TypedResults.Ok(tag);
    }

    public static async Task<IResult> CreateTag(CreateTagDTO dto, BloggingPlatformDb db, CancellationToken ct)
    {
        var errors = ValidationHelper.Validate(dto);
        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var trimmedName = dto.Name.Trim();
        var exists = await db.Tags
            .AnyAsync(t => t.Name.ToLower() == trimmedName.ToLower(), ct);

        if (exists)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Tag already exists",
                detail: $"A tag named '{trimmedName}' already exists.");
        }

        var tag = new Tag { Name = trimmedName };
        db.Tags.Add(tag);
        await db.SaveChangesAsync(ct);

        var response = new TagDTO { Id = tag.Id, Name = tag.Name };

        return TypedResults.CreatedAtRoute(response, GetTagByIdRoute, new { id = tag.Id });
    }

    public static async Task<IResult> UpdateTag(int id, UpdateTagDTO dto, BloggingPlatformDb db, CancellationToken ct)
    {
        var errors = ValidationHelper.Validate(dto);
        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var tag = await db.Tags.FindAsync([id], ct);
        if (tag is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Tag not found",
                detail: $"Tag with ID {id} was not found.");
        }

        var trimmedName = dto.Name.Trim();
        var duplicate = await db.Tags
            .AnyAsync(t => t.Id != id && t.Name.ToLower() == trimmedName.ToLower(), ct);

        if (duplicate)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Tag already exists",
                detail: $"A tag named '{trimmedName}' already exists.");
        }

        tag.Name = trimmedName;
        await db.SaveChangesAsync(ct);

        return TypedResults.Ok(new TagDTO { Id = tag.Id, Name = tag.Name });
    }

    public static async Task<IResult> DeleteTag(int id, BloggingPlatformDb db, CancellationToken ct)
    {
        var tag = await db.Tags.FindAsync([id], ct);
        if (tag is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Tag not found",
                detail: $"Tag with ID {id} was not found.");
        }

        db.Tags.Remove(tag);
        await db.SaveChangesAsync(ct);

        return TypedResults.NoContent();
    }
}
