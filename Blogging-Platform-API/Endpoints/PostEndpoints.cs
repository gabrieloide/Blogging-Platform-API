using System.Linq.Expressions;
using Blogging_Platform_API.DTO;
using Blogging_Platform_API.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Blogging_Platform_API.Endpoints;

public static class PostEndpoints
{
    private const string GetPostByIdRoute = "GetPostById";

    public static void MapPostEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/posts")
            .WithTags("Posts");

        group.MapGet("/", GetPosts)
            .WithName("GetPosts")
            .WithSummary("Search and list posts with pagination")
            .Produces<PagedResponse<PostDTO>>(StatusCodes.Status200OK);

        group.MapGet("/{id:int}", GetPostById)
            .WithName(GetPostByIdRoute)
            .WithSummary("Get a post by ID")
            .Produces<PostDTO>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/slug/{slug}", GetPostBySlug)
            .WithName("GetPostBySlug")
            .WithSummary("Get a post by slug")
            .Produces<PostDTO>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreatePost)
            .WithName("CreatePost")
            .WithSummary("Create a new post")
            .Produces<PostDTO>(StatusCodes.Status201Created)
            .ProducesValidationProblem();

        group.MapPut("/{id:int}", UpdatePost)
            .WithName("UpdatePost")
            .WithSummary("Update an existing post")
            .Produces<PostDTO>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{id:int}", DeletePost)
            .WithName("DeletePost")
            .WithSummary("Delete a post")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static readonly Expression<Func<Post, PostDTO>> ToDtoExpression = p => new PostDTO
    {
        Id = p.Id,
        Title = p.Title,
        Content = p.Content,
        Slug = p.Slug,
        CreatedAt = p.CreatedAt,
        UpdatedAt = p.UpdatedAt,
        Category = new CategoryDTO
        {
            Id = p.Category.Id,
            Name = p.Category.Name
        },
        Tags = p.Tags
            .OrderBy(t => t.Name)
            .Select(t => new TagDTO { Id = t.Id, Name = t.Name })
            .ToList(),
        CommentCount = p.Comments.Count
    };

    public static async Task<IResult> GetPosts(
        BloggingPlatformDb db,
        string? search = null,
        int? categoryId = null,
        string? tag = null,
        int page = 1,
        int pageSize = 10,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.Posts.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(p =>
                p.Title.ToLower().Contains(term) ||
                p.Content.ToLower().Contains(term) ||
                p.Slug.ToLower().Contains(term));
        }

        if (categoryId.HasValue)
        {
            query = query.Where(p => p.CategoryId == categoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(tag))
        {
            var tagTerm = tag.Trim().ToLower();
            query = query.Where(p => p.Tags.Any(t => t.Name.ToLower() == tagTerm));
        }

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(p => p.CreatedAt)
            .ThenByDescending(p => p.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(ToDtoExpression)
            .ToListAsync(ct);

        return TypedResults.Ok(new PagedResponse<PostDTO>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }

    public static async Task<IResult> GetPostById(int id, BloggingPlatformDb db, CancellationToken ct)
    {
        var post = await db.Posts
            .AsNoTracking()
            .Where(p => p.Id == id)
            .Select(ToDtoExpression)
            .FirstOrDefaultAsync(ct);

        if (post is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Post not found",
                detail: $"Post with ID {id} was not found.");
        }

        return TypedResults.Ok(post);
    }

    public static async Task<IResult> GetPostBySlug(string slug, BloggingPlatformDb db, CancellationToken ct)
    {
        var normalizedSlug = slug.Trim().ToLowerInvariant();

        var post = await db.Posts
            .AsNoTracking()
            .Where(p => p.Slug == normalizedSlug)
            .Select(ToDtoExpression)
            .FirstOrDefaultAsync(ct);

        if (post is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Post not found",
                detail: $"Post with slug '{slug}' was not found.");
        }

        return TypedResults.Ok(post);
    }

    public static async Task<IResult> CreatePost(CreatePostDTO dto, BloggingPlatformDb db, CancellationToken ct)
    {
        var errors = ValidationHelper.Validate(dto);
        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var category = await db.Categories.FindAsync([dto.CategoryId], ct);
        if (category is null)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                [nameof(dto.CategoryId)] = [$"Category with ID {dto.CategoryId} does not exist."]
            });
        }

        var title = dto.Title.Trim();
        var slug = await EnsureUniqueSlugAsync(db, SlugGenerator.GenerateSlug(title), excludePostId: null, ct);
        var tags = await ResolveTagsAsync(db, dto.Tags, ct);

        var post = new Post
        {
            Title = title,
            Slug = slug,
            Content = dto.Content.Trim(),
            CategoryId = category.Id,
            Category = category,
            Tags = tags,
            CreatedAt = DateTime.UtcNow
        };

        db.Posts.Add(post);
        await db.SaveChangesAsync(ct);

        var response = await db.Posts
            .AsNoTracking()
            .Where(p => p.Id == post.Id)
            .Select(ToDtoExpression)
            .FirstAsync(ct);

        return TypedResults.CreatedAtRoute(response, GetPostByIdRoute, new { id = post.Id });
    }

    public static async Task<IResult> UpdatePost(int id, UpdatePostDTO dto, BloggingPlatformDb db, CancellationToken ct)
    {
        var errors = ValidationHelper.Validate(dto);
        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var post = await db.Posts
            .Include(p => p.Tags)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        if (post is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Post not found",
                detail: $"Post with ID {id} was not found.");
        }

        var category = await db.Categories.FindAsync([dto.CategoryId], ct);
        if (category is null)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                [nameof(dto.CategoryId)] = [$"Category with ID {dto.CategoryId} does not exist."]
            });
        }

        var title = dto.Title.Trim();
        if (!string.Equals(post.Title, title, StringComparison.Ordinal))
        {
            post.Slug = await EnsureUniqueSlugAsync(db, SlugGenerator.GenerateSlug(title), excludePostId: post.Id, ct);
        }

        post.Title = title;
        post.Content = dto.Content.Trim();
        post.CategoryId = category.Id;
        post.Category = category;
        post.UpdatedAt = DateTime.UtcNow;

        post.Tags.Clear();
        var resolvedTags = await ResolveTagsAsync(db, dto.Tags, ct);
        foreach (var tag in resolvedTags)
        {
            post.Tags.Add(tag);
        }

        await db.SaveChangesAsync(ct);

        var response = await db.Posts
            .AsNoTracking()
            .Where(p => p.Id == post.Id)
            .Select(ToDtoExpression)
            .FirstAsync(ct);

        return TypedResults.Ok(response);
    }

    public static async Task<IResult> DeletePost(int id, BloggingPlatformDb db, CancellationToken ct)
    {
        var post = await db.Posts.FindAsync([id], ct);
        if (post is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Post not found",
                detail: $"Post with ID {id} was not found.");
        }

        db.Posts.Remove(post);
        await db.SaveChangesAsync(ct);

        return TypedResults.NoContent();
    }

    private static async Task<string> EnsureUniqueSlugAsync(
        BloggingPlatformDb db,
        string baseSlug,
        int? excludePostId,
        CancellationToken ct)
    {
        var candidate = baseSlug;
        var suffix = 2;

        while (await db.Posts.AnyAsync(
            p => p.Slug == candidate && (!excludePostId.HasValue || p.Id != excludePostId.Value), ct))
        {
            candidate = $"{baseSlug}-{suffix}";
            suffix++;
        }

        return candidate;
    }

    private static async Task<List<Tag>> ResolveTagsAsync(
        BloggingPlatformDb db,
        IEnumerable<string>? tagNames,
        CancellationToken ct)
    {
        if (tagNames is null)
        {
            return [];
        }

        var normalizedNames = tagNames
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Select(t => t.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (normalizedNames.Count == 0)
        {
            return [];
        }

        var lowerNames = normalizedNames.Select(n => n.ToLower()).ToList();
        var existingTags = await db.Tags
            .Where(t => lowerNames.Contains(t.Name.ToLower()))
            .ToListAsync(ct);

        var existingByLower = existingTags.ToDictionary(t => t.Name.ToLower(), StringComparer.OrdinalIgnoreCase);
        var result = new List<Tag>(normalizedNames.Count);

        foreach (var name in normalizedNames)
        {
            if (existingByLower.TryGetValue(name.ToLower(), out var existing))
            {
                result.Add(existing);
            }
            else
            {
                var newTag = new Tag { Name = name };
                db.Tags.Add(newTag);
                existingByLower[name.ToLower()] = newTag;
                result.Add(newTag);
            }
        }

        return result;
    }
}
