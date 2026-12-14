using System.ComponentModel.DataAnnotations;

namespace Blogging_Platform_API.DTO;

public class UpdateCommentDTO
{
    [Required(ErrorMessage = "Author name is required.")]
    [StringLength(100, MinimumLength = 1, ErrorMessage = "Author name must be between 1 and 100 characters.")]
    public string AuthorName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Comment content is required.")]
    [StringLength(2000, MinimumLength = 1, ErrorMessage = "Comment content must be between 1 and 2000 characters.")]
    public string Content { get; set; } = string.Empty;
}
