using Buklat.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Buklat.Controllers;

[ApiController]
[Route("api/dashboard")]
public class DashboardController : ControllerBase
{
    private readonly BuklatDbContext _db;

    public DashboardController(BuklatDbContext db)
    {
        _db = db;
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary()
    {
        var now = DateTime.UtcNow;

        var totalCategories = await _db.ResourceCategories.CountAsync();
        var totalTitles = await _db.ResourceItems.CountAsync();
        var totalCopies = await _db.ResourceItems.SumAsync(r => r.TotalCopies);
        var availableCopies = await _db.ResourceItems.SumAsync(r => r.AvailableCopies);
        var activeMembers = await _db.LibraryMembers.CountAsync(m => m.Status == "Active");
        var totalMembers = await _db.LibraryMembers.CountAsync();
        var activeLoans = await _db.CirculationLogs.CountAsync(l => l.ReturnedAt == null && l.Status != "Returned" && l.Status != "Lost");
        var overdueLoans = await _db.CirculationLogs.CountAsync(l => l.ReturnedAt == null && l.Status != "Returned" && l.Status != "Lost" && l.DueDate < now);
        var returnedLoans = await _db.CirculationLogs.CountAsync(l => l.Status == "Returned");

        return Ok(new
        {
            totalCategories,
            totalTitles,
            totalCopies,
            availableCopies,
            activeMembers,
            totalMembers,
            activeLoans,
            overdueLoans,
            returnedLoans
        });
    }
}
