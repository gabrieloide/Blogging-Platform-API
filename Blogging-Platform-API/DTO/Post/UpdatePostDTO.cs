namespace Blogging_Platform_API.DTO;

public class UpdatePostDTO
{
    public string  Title { get; set; }
    public string Content { get; set; }
    public int CategoryId { get; set; }
    public List<String> Tags { get; set; }
}