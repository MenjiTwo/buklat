using System.ComponentModel.DataAnnotations;

namespace Buklat.Models;

public class ResourceCategory
{
    public int Id { get; set; }

    [Required]
    [StringLength(16, MinimumLength = 2)]
    public string Code { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(300)]
    public string? Description { get; set; }

    [Range(1, 90)]
    public int DefaultLoanDays { get; set; } = 7;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ResourceItem> ResourceItems { get; set; } = new List<ResourceItem>();
}
