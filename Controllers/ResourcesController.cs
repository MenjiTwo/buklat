using Buklat.Data;
using Buklat.Models;
using Buklat.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Buklat.Controllers;

[ApiController]
[Route("api/resources")]
public class ResourcesController : ControllerBase
{
    private static readonly HashSet<string> AllowedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "Book", "Textbook", "Journal", "Thesis", "Equipment", "Digital Media"
    };

    private static readonly string[] ClassicCoverColors =
    {
        "#24476B", "#7A2E2A", "#3B5949", "#6E4E2E", "#5C3D52", "#2E5A6B", "#3D4F6E", "#4F5A45"
    };

    private readonly BuklatDbContext _db;
    private readonly RealtimeEventBus _events;

    public ResourcesController(BuklatDbContext db, RealtimeEventBus events)
    {
        _db = db;
        _events = events;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? q,
        [FromQuery] int? categoryId,
        [FromQuery] string? type,
        [FromQuery] bool? availableOnly)
    {
        var query = _db.ResourceItems
            .AsNoTracking()
            .Include(r => r.Category)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLower();
            query = query.Where(r =>
                r.Title.ToLower().Contains(term) ||
                r.AuthorOrCreator.ToLower().Contains(term) ||
                r.CallNumber.ToLower().Contains(term) ||
                (r.IsbnOrAssetCode != null && r.IsbnOrAssetCode.ToLower().Contains(term)) ||
                r.ShelfLocation.ToLower().Contains(term) ||
                (r.Category != null && r.Category.Name.ToLower().Contains(term)));
        }

        if (categoryId.HasValue && categoryId.Value > 0)
        {
            query = query.Where(r => r.CategoryId == categoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(type) && !type.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(r => r.ResourceType.ToLower() == type.Trim().ToLower());
        }

        if (availableOnly == true)
        {
            query = query.Where(r => r.AvailableCopies > 0);
        }

        var items = await query
            .OrderBy(r => r.Title)
            .Select(r => new
            {
                r.Id,
                r.CallNumber,
                r.Title,
                r.AuthorOrCreator,
                r.IsbnOrAssetCode,
                r.ResourceType,
                r.PublicationYear,
                r.ShelfLocation,
                r.TotalCopies,
                r.AvailableCopies,
                CheckedOutCopies = r.TotalCopies - r.AvailableCopies,
                r.Summary,
                r.CoverColor,
                r.CategoryId,
                CategoryCode = r.Category != null ? r.Category.Code : "",
                CategoryName = r.Category != null ? r.Category.Name : "",
                DefaultLoanDays = r.Category != null ? r.Category.DefaultLoanDays : 7,
                r.CreatedAt
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await _db.ResourceItems
            .AsNoTracking()
            .Include(r => r.Category)
            .Where(r => r.Id == id)
            .Select(r => new
            {
                r.Id,
                r.CallNumber,
                r.Title,
                r.AuthorOrCreator,
                r.IsbnOrAssetCode,
                r.ResourceType,
                r.PublicationYear,
                r.ShelfLocation,
                r.TotalCopies,
                r.AvailableCopies,
                r.Summary,
                r.CoverColor,
                r.CategoryId,
                CategoryCode = r.Category != null ? r.Category.Code : "",
                CategoryName = r.Category != null ? r.Category.Name : "",
                DefaultLoanDays = r.Category != null ? r.Category.DefaultLoanDays : 7,
                r.CreatedAt
            })
            .FirstOrDefaultAsync();

        if (item is null)
        {
            return NotFound(new { error = "Resource item not found." });
        }

        return Ok(item);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] ResourceUpsertRequest request)
    {
        var callNumber = request.CallNumber.Trim();
        if (await _db.ResourceItems.AnyAsync(r => r.CallNumber.ToLower() == callNumber.ToLower()))
        {
            return Conflict(new { error = $"Call number '{callNumber}' already exists in the catalog." });
        }

        var category = await _db.ResourceCategories.FindAsync(request.CategoryId);
        if (category is null)
        {
            return BadRequest(new { error = "Selected category does not exist." });
        }

        var normalizedType = AllowedTypes.FirstOrDefault(t => t.Equals(request.ResourceType.Trim(), StringComparison.OrdinalIgnoreCase));
        if (normalizedType is null)
        {
            return BadRequest(new { error = "Resource type must be Book, Textbook, Journal, Thesis, Equipment, or Digital Media." });
        }

        var coverColor = string.IsNullOrWhiteSpace(request.CoverColor)
            ? ClassicCoverColors[Math.Abs(callNumber.GetHashCode()) % ClassicCoverColors.Length]
            : request.CoverColor.Trim();

        var entity = new ResourceItem
        {
            CallNumber = callNumber,
            Title = request.Title.Trim(),
            AuthorOrCreator = request.AuthorOrCreator.Trim(),
            IsbnOrAssetCode = string.IsNullOrWhiteSpace(request.IsbnOrAssetCode) ? null : request.IsbnOrAssetCode.Trim(),
            ResourceType = normalizedType,
            PublicationYear = request.PublicationYear,
            ShelfLocation = request.ShelfLocation.Trim(),
            TotalCopies = request.TotalCopies,
            AvailableCopies = request.TotalCopies,
            Summary = string.IsNullOrWhiteSpace(request.Summary) ? null : request.Summary.Trim(),
            CoverColor = coverColor,
            CategoryId = request.CategoryId,
            CreatedAt = DateTime.UtcNow
        };

        _db.ResourceItems.Add(entity);
        await _db.SaveChangesAsync();

        _events.Publish("resources", "created", entity.Id);

        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, new
        {
            entity.Id,
            entity.CallNumber,
            entity.Title,
            entity.AuthorOrCreator,
            entity.IsbnOrAssetCode,
            entity.ResourceType,
            entity.PublicationYear,
            entity.ShelfLocation,
            entity.TotalCopies,
            entity.AvailableCopies,
            entity.Summary,
            entity.CoverColor,
            entity.CategoryId,
            CategoryCode = category.Code,
            CategoryName = category.Name,
            category.DefaultLoanDays,
            entity.CreatedAt
        });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] ResourceUpsertRequest request)
    {
        var entity = await _db.ResourceItems.FindAsync(id);
        if (entity is null)
        {
            return NotFound(new { error = "Resource item not found." });
        }

        var callNumber = request.CallNumber.Trim();
        if (await _db.ResourceItems.AnyAsync(r => r.Id != id && r.CallNumber.ToLower() == callNumber.ToLower()))
        {
            return Conflict(new { error = $"Call number '{callNumber}' is already assigned to another resource." });
        }

        var category = await _db.ResourceCategories.FindAsync(request.CategoryId);
        if (category is null)
        {
            return BadRequest(new { error = "Selected category does not exist." });
        }

        var normalizedType = AllowedTypes.FirstOrDefault(t => t.Equals(request.ResourceType.Trim(), StringComparison.OrdinalIgnoreCase));
        if (normalizedType is null)
        {
            return BadRequest(new { error = "Resource type must be Book, Textbook, Journal, Thesis, Equipment, or Digital Media." });
        }

        var activeCheckedOut = await _db.CirculationLogs.CountAsync(l =>
            l.ResourceItemId == id && (l.Status == "Borrowed" || l.Status == "Overdue" || l.Status == "Lost"));

        if (request.TotalCopies < activeCheckedOut)
        {
            return BadRequest(new
            {
                error = $"Total copies cannot be lower than the {activeCheckedOut} copy/copies currently checked out or marked lost."
            });
        }

        entity.CallNumber = callNumber;
        entity.Title = request.Title.Trim();
        entity.AuthorOrCreator = request.AuthorOrCreator.Trim();
        entity.IsbnOrAssetCode = string.IsNullOrWhiteSpace(request.IsbnOrAssetCode) ? null : request.IsbnOrAssetCode.Trim();
        entity.ResourceType = normalizedType;
        entity.PublicationYear = request.PublicationYear;
        entity.ShelfLocation = request.ShelfLocation.Trim();
        entity.TotalCopies = request.TotalCopies;
        entity.AvailableCopies = request.TotalCopies - activeCheckedOut;
        entity.Summary = string.IsNullOrWhiteSpace(request.Summary) ? null : request.Summary.Trim();
        if (!string.IsNullOrWhiteSpace(request.CoverColor))
        {
            entity.CoverColor = request.CoverColor.Trim();
        }
        entity.CategoryId = request.CategoryId;

        await _db.SaveChangesAsync();
        _events.Publish("resources", "updated", entity.Id);

        return Ok(new
        {
            entity.Id,
            entity.CallNumber,
            entity.Title,
            entity.AuthorOrCreator,
            entity.TotalCopies,
            entity.AvailableCopies,
            entity.CategoryId
        });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var entity = await _db.ResourceItems
            .Include(r => r.CirculationLogs)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (entity is null)
        {
            return NotFound(new { error = "Resource item not found." });
        }

        var hasActiveLoans = entity.CirculationLogs.Any(l => l.ReturnedAt == null && l.Status != "Returned");
        if (hasActiveLoans)
        {
            return Conflict(new
            {
                error = $"Cannot delete '{entity.Title}' while it has active unreturned circulation record(s)."
            });
        }

        if (entity.CirculationLogs.Count > 0)
        {
            return Conflict(new
            {
                error = $"Cannot delete '{entity.Title}' because it is referenced by {entity.CirculationLogs.Count} historical circulation log(s). Remove those logs first if you want to purge this record."
            });
        }

        _db.ResourceItems.Remove(entity);
        await _db.SaveChangesAsync();

        _events.Publish("resources", "deleted", id);
        return NoContent();
    }
}
