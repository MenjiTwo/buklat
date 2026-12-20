using System.ComponentModel.DataAnnotations;

namespace Buklat.Models;

public class CirculationLog
{
    public int Id { get; set; }

    [Required]
    [StringLength(32)]
    public string ReferenceNumber { get; set; } = string.Empty;

    [Required]
    public int ResourceItemId { get; set; }

    public ResourceItem? ResourceItem { get; set; }

    [Required]
    public int LibraryMemberId { get; set; }

    public LibraryMember? LibraryMember { get; set; }

    public DateTime BorrowedAt { get; set; } = DateTime.UtcNow;

    public DateTime DueDate { get; set; }

    public DateTime? ReturnedAt { get; set; }

    [Required]
    [StringLength(20)]
    public string Status { get; set; } = "Borrowed";

    [StringLength(40)]
    public string? ConditionOnReturn { get; set; }

    [StringLength(300)]
    public string? Notes { get; set; }
}
