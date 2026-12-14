using Blogging_Platform_API.DTO;
using Blogging_Platform_API.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Blogging_Platform_API.Endpoints;

public static class CategoryEndpoints
{
    private const string GetCategoryByIdRoute = "GetCategoryById";

    public static void MapCategoryEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/categories")
            .WithTags("Categories");

        group.MapGet("/", GetAllCategories)
            .WithName("GetAllCategories")
            .WithSummary("List all categories")
            .Produces<List<CategoryDTO>>(StatusCodes.Status200OK);

        group.MapGet("/{id:int}", GetCategoryById)
            .WithName(GetCategoryByIdRoute)
            .WithSummary("Get a category by ID")
            .Produces<CategoryDTO>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", CreateCategory)
            .WithName("CreateCategory")
            .WithSummary("Create a new category")
            .Produces<CategoryDTO>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id:int}", UpdateCategory)
            .WithName("UpdateCategory")
            .WithSummary("Update an existing category")
            .Produces<CategoryDTO>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id:int}", DeleteCategory)
            .WithName("DeleteCategory")
            .WithSummary("Delete a category")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    public static async Task<IResult> GetAllCategories(BloggingPlatformDb db, CancellationToken ct)
    {
        var categories = await db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDTO { Id = c.Id, Name = c.Name })
            .ToListAsync(ct);

        return TypedResults.Ok(categories);
    }

    public static async Task<IResult> GetCategoryById(int id, BloggingPlatformDb db, CancellationToken ct)
    {
        var category = await db.Categories
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CategoryDTO { Id = c.Id, Name = c.Name })
            .FirstOrDefaultAsync(ct);

        if (category is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Category not found",
                detail: $"Category with ID {id} was not found.");
        }

        return TypedResults.Ok(category);
    }

    public static async Task<IResult> CreateCategory(CreateCategoryDTO dto, BloggingPlatformDb db, CancellationToken ct)
    {
        var errors = ValidationHelper.Validate(dto);
        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var trimmedName = dto.Name.Trim();
        var exists = await db.Categories
            .AnyAsync(c => c.Name.ToLower() == trimmedName.ToLower(), ct);

        if (exists)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Category already exists",
                detail: $"A category named '{trimmedName}' already exists.");
        }

        var category = new Category { Name = trimmedName };
        db.Categories.Add(category);
        await db.SaveChangesAsync(ct);

        var response = new CategoryDTO { Id = category.Id, Name = category.Name };

        return TypedResults.CreatedAtRoute(response, GetCategoryByIdRoute, new { id = category.Id });
    }

    public static async Task<IResult> UpdateCategory(int id, UpdateCategoryDTO dto, BloggingPlatformDb db, CancellationToken ct)
    {
        var errors = ValidationHelper.Validate(dto);
        if (errors.Count > 0)
        {
            return TypedResults.ValidationProblem(errors);
        }

        var category = await db.Categories.FindAsync([id], ct);
        if (category is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Category not found",
                detail: $"Category with ID {id} was not found.");
        }

        var trimmedName = dto.Name.Trim();
        var duplicate = await db.Categories
            .AnyAsync(c => c.Id != id && c.Name.ToLower() == trimmedName.ToLower(), ct);

        if (duplicate)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Category already exists",
                detail: $"A category named '{trimmedName}' already exists.");
        }

        category.Name = trimmedName;
        await db.SaveChangesAsync(ct);

        return TypedResults.Ok(new CategoryDTO { Id = category.Id, Name = category.Name });
    }

    public static async Task<IResult> DeleteCategory(int id, BloggingPlatformDb db, CancellationToken ct)
    {
        var category = await db.Categories.FindAsync([id], ct);
        if (category is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Category not found",
                detail: $"Category with ID {id} was not found.");
        }

        var hasPosts = await db.Posts.AnyAsync(p => p.CategoryId == id, ct);
        if (hasPosts)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Category in use",
                detail: $"Category with ID {id} cannot be deleted because it has associated posts.");
        }

        db.Categories.Remove(category);
        await db.SaveChangesAsync(ct);

        return TypedResults.NoContent();
    }
}
