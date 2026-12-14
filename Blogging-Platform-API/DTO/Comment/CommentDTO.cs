namespace Blogging_Platform_API.DTO;

public class CommentDTO
{
    public int Id { get; set; }
    public int PostId { get; set; }
    public string AuthorName { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
