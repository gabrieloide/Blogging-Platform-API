namespace Blogging_Platform_API.DTO;

public class PostDTO
{
    public int Id  { get; set; }
    public string Title { get; set; }
    public string Content { get; set; }
    public string Slug { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public CategoryDTO Category { get; set; }
    public List<TagDTO> Tags { get; set; }
}