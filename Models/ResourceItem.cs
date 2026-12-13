using System.ComponentModel.DataAnnotations;

namespace Buklat.Models;

public class ResourceItem
{
    public int Id { get; set; }

    [Required]
    [StringLength(32, MinimumLength = 2)]
    public string CallNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(180, MinimumLength = 2)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(140, MinimumLength = 2)]
    public string AuthorOrCreator { get; set; } = string.Empty;

    [StringLength(40)]
    public string? IsbnOrAssetCode { get; set; }

    [Required]
    [StringLength(40)]
    public string ResourceType { get; set; } = "Book";

    [Range(1450, 2100)]
    public int? PublicationYear { get; set; }

    [Required]
    [StringLength(60)]
    public string ShelfLocation { get; set; } = "Main Stacks";

    [Range(1, 500)]
    public int TotalCopies { get; set; } = 1;

    [Range(0, 500)]
    public int AvailableCopies { get; set; } = 1;

    [StringLength(500)]
    public string? Summary { get; set; }

    [StringLength(16)]
    public string CoverColor { get; set; } = "#2C4A6E";

    [Required]
    public int CategoryId { get; set; }

    public ResourceCategory? Category { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<CirculationLog> CirculationLogs { get; set; } = new List<CirculationLog>();
}
