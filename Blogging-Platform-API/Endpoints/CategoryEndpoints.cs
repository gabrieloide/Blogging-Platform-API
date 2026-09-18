using Blogging_Platform_API.DTO;
using Microsoft.EntityFrameworkCore;

namespace Blogging_Platform_API.Endpoints;

public static class CategoryEndpoints
{
    private const string CREATE_CATEGORY = "CreateCategory";

    public static void MapCategoryEndpoints(this IEndpointRouteBuilder app)
    {
        var category = app.MapGroup("categories");
        category.MapGet("/", GetAllCategories);
        category.MapPost("/", CreateCategory).WithName(CREATE_CATEGORY);
    }

    public static async Task<IResult> GetAllCategories(BloggingPlatformDb db)
    {
        return TypedResults.Ok(await db.Categories.AsNoTracking().Select(x => new CategoryDTO { Id = x.Id, Name = x.Name }).ToListAsync());
    }

    public static async Task<IResult> CreateCategory(BloggingPlatformDb db, CreateCategoryDTO dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            return Results.BadRequest("Category name is required.");
        }
        if (await db.Categories.AnyAsync(x => x.Name == dto.Name))
        {
            return Results.Conflict("Category with that name already exists.");
        }
        
        var category = new Category()
        {
            Name = dto.Name,
        };
        
        db.Categories.Add(category);
        await db.SaveChangesAsync();
        
        var response = new CategoryDTO
        {
            Id = category.Id,
            Name = category.Name
        };

        return TypedResults.CreatedAtRoute(
            response,
            CREATE_CATEGORY,
            new { id = category.Id });
    }
}