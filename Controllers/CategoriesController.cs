using Buklat.Data;
using Buklat.Models;
using Buklat.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Buklat.Controllers;

[ApiController]
[Route("api/categories")]
public class CategoriesController : ControllerBase
{
    private readonly BuklatDbContext _db;
    private readonly RealtimeEventBus _events;

    public CategoriesController(BuklatDbContext db, RealtimeEventBus events)
    {
        _db = db;
        _events = events;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? q)
    {
        var query = _db.ResourceCategories
            .AsNoTracking()
            .Include(c => c.ResourceItems)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLower();
            query = query.Where(c =>
                c.Code.ToLower().Contains(term) ||
                c.Name.ToLower().Contains(term) ||
                (c.Description != null && c.Description.ToLower().Contains(term)));
        }

        var categories = await query
            .OrderBy(c => c.Name)
            .Select(c => new
            {
                c.Id,
                c.Code,
                c.Name,
                c.Description,
                c.DefaultLoanDays,
                c.CreatedAt,
                ResourceCount = c.ResourceItems.Count,
                TotalCopies = c.ResourceItems.Sum(r => r.TotalCopies),
                AvailableCopies = c.ResourceItems.Sum(r => r.AvailableCopies)
            })
            .ToListAsync();

        return Ok(categories);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var category = await _db.ResourceCategories
            .AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new
            {
                c.Id,
                c.Code,
                c.Name,
                c.Description,
                c.DefaultLoanDays,
                c.CreatedAt,
                ResourceCount = c.ResourceItems.Count
            })
            .FirstOrDefaultAsync();

        if (category is null)
        {
            return NotFound(new { error = "Category not found." });
        }

        return Ok(category);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CategoryUpsertRequest request)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        var name = request.Name.Trim();

        if (await _db.ResourceCategories.AnyAsync(c => c.Code.ToUpper() == code))
        {
            return Conflict(new { error = $"Category code '{code}' already exists." });
        }

        var entity = new ResourceCategory
        {
            Code = code,
            Name = name,
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            DefaultLoanDays = request.DefaultLoanDays,
            CreatedAt = DateTime.UtcNow
        };

        _db.ResourceCategories.Add(entity);
        await _db.SaveChangesAsync();

        _events.Publish("categories", "created", entity.Id);

        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, new
        {
            entity.Id,
            entity.Code,
            entity.Name,
            entity.Description,
            entity.DefaultLoanDays,
            entity.CreatedAt,
            ResourceCount = 0,
            TotalCopies = 0,
            AvailableCopies = 0
        });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] CategoryUpsertRequest request)
    {
        var entity = await _db.ResourceCategories.FindAsync(id);
        if (entity is null)
        {
            return NotFound(new { error = "Category not found." });
        }

        var code = request.Code.Trim().ToUpperInvariant();
        if (await _db.ResourceCategories.AnyAsync(c => c.Id != id && c.Code.ToUpper() == code))
        {
            return Conflict(new { error = $"Category code '{code}' is already used by another category." });
        }

        entity.Code = code;
        entity.Name = request.Name.Trim();
        entity.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        entity.DefaultLoanDays = request.DefaultLoanDays;

        await _db.SaveChangesAsync();
        _events.Publish("categories", "updated", entity.Id);

        return Ok(new
        {
            entity.Id,
            entity.Code,
            entity.Name,
            entity.Description,
            entity.DefaultLoanDays,
            entity.CreatedAt
        });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var entity = await _db.ResourceCategories
            .Include(c => c.ResourceItems)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (entity is null)
        {
            return NotFound(new { error = "Category not found." });
        }

        if (entity.ResourceItems.Count > 0)
        {
            return Conflict(new
            {
                error = $"Cannot delete category '{entity.Name}' because {entity.ResourceItems.Count} resource item(s) are assigned to it. Reassign or remove those items first."
            });
        }

        _db.ResourceCategories.Remove(entity);
        await _db.SaveChangesAsync();

        _events.Publish("categories", "deleted", id);
        return NoContent();
    }
}
