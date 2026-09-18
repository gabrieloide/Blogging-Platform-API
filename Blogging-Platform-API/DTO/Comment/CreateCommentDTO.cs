namespace Blogging_Platform_API.DTO;

public class CreateCommentDTO
{
    public int Id { get; set; }
    public string Author { get; set; }
    public string Content { get; set; }
    public DateTime CreatedAt { get; set; }
    
}