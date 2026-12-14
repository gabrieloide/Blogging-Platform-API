namespace Blogging_Platform_API.DTO;

public class PostDTO
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public CategoryDTO Category { get; set; } = null!;
    public List<TagDTO> Tags { get; set; } = new();
    public int CommentCount { get; set; }
}
