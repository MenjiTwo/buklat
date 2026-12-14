using System.ComponentModel.DataAnnotations;

namespace Buklat.Models;

public class CategoryUpsertRequest
{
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
}

public class ResourceUpsertRequest
{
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
    public string ShelfLocation { get; set; } = string.Empty;

    [Range(1, 500)]
    public int TotalCopies { get; set; } = 1;

    [StringLength(500)]
    public string? Summary { get; set; }

    [StringLength(16)]
    public string? CoverColor { get; set; }

    [Required]
    [Range(1, int.MaxValue)]
    public int CategoryId { get; set; }
}

public class MemberUpsertRequest
{
    [Required]
    [StringLength(24, MinimumLength = 3)]
    public string MemberCode { get; set; } = string.Empty;

    [Required]
    [StringLength(120, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [StringLength(30)]
    public string? Phone { get; set; }

    [Required]
    [StringLength(100)]
    public string Department { get; set; } = string.Empty;

    [Required]
    [StringLength(30)]
    public string MemberType { get; set; } = "Student";

    [Required]
    [StringLength(20)]
    public string Status { get; set; } = "Active";

    [Range(1, 20)]
    public int MaxBorrowLimit { get; set; } = 5;
}

public class BorrowRequest
{
    [Required]
    [Range(1, int.MaxValue)]
    public int ResourceItemId { get; set; }

    [Required]
    [Range(1, int.MaxValue)]
    public int LibraryMemberId { get; set; }

    public DateTime? DueDate { get; set; }

    [StringLength(300)]
    public string? Notes { get; set; }
}

public class ReturnRequest
{
    [Required]
    [StringLength(40)]
    public string ConditionOnReturn { get; set; } = "Good";

    [StringLength(300)]
    public string? Notes { get; set; }
}

public class CirculationUpdateRequest
{
    public DateTime DueDate { get; set; }

    [Required]
    [StringLength(20)]
    public string Status { get; set; } = "Borrowed";

    [StringLength(40)]
    public string? ConditionOnReturn { get; set; }

    [StringLength(300)]
    public string? Notes { get; set; }
}
