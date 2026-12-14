using System.ComponentModel.DataAnnotations;

namespace Buklat.Models;

public class LibraryMember
{
    public int Id { get; set; }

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

    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;

    public ICollection<CirculationLog> CirculationLogs { get; set; } = new List<CirculationLog>();
}
