using System.ComponentModel.DataAnnotations;

namespace Blogging_Platform_API.DTO;

public class CreateTagDTO
{
    [Required(ErrorMessage = "Tag name is required.")]
    [StringLength(50, MinimumLength = 1, ErrorMessage = "Tag name must be between 1 and 50 characters.")]
    public string Name { get; set; } = string.Empty;
}
