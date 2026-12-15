using Buklat.Data;
using Buklat.Models;
using Buklat.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Buklat.Controllers;

[ApiController]
[Route("api/members")]
public class MembersController : ControllerBase
{
    private static readonly HashSet<string> AllowedTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "Student", "Faculty", "Staff", "Researcher"
    };

    private static readonly HashSet<string> AllowedStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Active", "Suspended", "Inactive"
    };

    private readonly BuklatDbContext _db;
    private readonly RealtimeEventBus _events;

    public MembersController(BuklatDbContext db, RealtimeEventBus events)
    {
        _db = db;
        _events = events;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? q,
        [FromQuery] string? status,
        [FromQuery] string? memberType)
    {
        var now = DateTime.UtcNow;
        var query = _db.LibraryMembers
            .AsNoTracking()
            .Include(m => m.CirculationLogs)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLower();
            query = query.Where(m =>
                m.MemberCode.ToLower().Contains(term) ||
                m.FullName.ToLower().Contains(term) ||
                m.Email.ToLower().Contains(term) ||
                m.Department.ToLower().Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(m => m.Status.ToLower() == status.Trim().ToLower());
        }

        if (!string.IsNullOrWhiteSpace(memberType) && !memberType.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(m => m.MemberType.ToLower() == memberType.Trim().ToLower());
        }

        var members = await query
            .OrderBy(m => m.FullName)
            .Select(m => new
            {
                m.Id,
                m.MemberCode,
                m.FullName,
                m.Email,
                m.Phone,
                m.Department,
                m.MemberType,
                m.Status,
                m.MaxBorrowLimit,
                m.RegisteredAt,
                ActiveLoans = m.CirculationLogs.Count(l => l.ReturnedAt == null && l.Status != "Returned" && l.Status != "Lost"),
                OverdueLoans = m.CirculationLogs.Count(l => l.ReturnedAt == null && l.Status != "Returned" && l.Status != "Lost" && l.DueDate < now),
                TotalLoans = m.CirculationLogs.Count
            })
            .ToListAsync();

        return Ok(members);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var member = await _db.LibraryMembers
            .AsNoTracking()
            .Where(m => m.Id == id)
            .Select(m => new
            {
                m.Id,
                m.MemberCode,
                m.FullName,
                m.Email,
                m.Phone,
                m.Department,
                m.MemberType,
                m.Status,
                m.MaxBorrowLimit,
                m.RegisteredAt,
                ActiveLoans = m.CirculationLogs.Count(l => l.ReturnedAt == null && l.Status != "Returned" && l.Status != "Lost")
            })
            .FirstOrDefaultAsync();

        if (member is null)
        {
            return NotFound(new { error = "Library member not found." });
        }

        return Ok(member);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] MemberUpsertRequest request)
    {
        var code = request.MemberCode.Trim().ToUpperInvariant();
        var email = request.Email.Trim().ToLowerInvariant();

        if (await _db.LibraryMembers.AnyAsync(m => m.MemberCode.ToUpper() == code))
        {
            return Conflict(new { error = $"Member code '{code}' is already registered." });
        }

        if (await _db.LibraryMembers.AnyAsync(m => m.Email.ToLower() == email))
        {
            return Conflict(new { error = $"Email '{email}' is already linked to another member." });
        }

        var normalizedType = AllowedTypes.FirstOrDefault(t => t.Equals(request.MemberType.Trim(), StringComparison.OrdinalIgnoreCase));
        if (normalizedType is null)
        {
            return BadRequest(new { error = "Member type must be Student, Faculty, Staff, or Researcher." });
        }

        var normalizedStatus = AllowedStatuses.FirstOrDefault(s => s.Equals(request.Status.Trim(), StringComparison.OrdinalIgnoreCase));
        if (normalizedStatus is null)
        {
            return BadRequest(new { error = "Member status must be Active, Suspended, or Inactive." });
        }

        var entity = new LibraryMember
        {
            MemberCode = code,
            FullName = request.FullName.Trim(),
            Email = email,
            Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim(),
            Department = request.Department.Trim(),
            MemberType = normalizedType,
            Status = normalizedStatus,
            MaxBorrowLimit = request.MaxBorrowLimit,
            RegisteredAt = DateTime.UtcNow
        };

        _db.LibraryMembers.Add(entity);
        await _db.SaveChangesAsync();

        _events.Publish("members", "created", entity.Id);

        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, new
        {
            entity.Id,
            entity.MemberCode,
            entity.FullName,
            entity.Email,
            entity.Phone,
            entity.Department,
            entity.MemberType,
            entity.Status,
            entity.MaxBorrowLimit,
            entity.RegisteredAt,
            ActiveLoans = 0
        });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] MemberUpsertRequest request)
    {
        var entity = await _db.LibraryMembers.FindAsync(id);
        if (entity is null)
        {
            return NotFound(new { error = "Library member not found." });
        }

        var code = request.MemberCode.Trim().ToUpperInvariant();
        var email = request.Email.Trim().ToLowerInvariant();

        if (await _db.LibraryMembers.AnyAsync(m => m.Id != id && m.MemberCode.ToUpper() == code))
        {
            return Conflict(new { error = $"Member code '{code}' belongs to another member." });
        }

        if (await _db.LibraryMembers.AnyAsync(m => m.Id != id && m.Email.ToLower() == email))
        {
            return Conflict(new { error = $"Email '{email}' belongs to another member." });
        }

        var normalizedType = AllowedTypes.FirstOrDefault(t => t.Equals(request.MemberType.Trim(), StringComparison.OrdinalIgnoreCase));
        if (normalizedType is null)
        {
            return BadRequest(new { error = "Member type must be Student, Faculty, Staff, or Researcher." });
        }

        var normalizedStatus = AllowedStatuses.FirstOrDefault(s => s.Equals(request.Status.Trim(), StringComparison.OrdinalIgnoreCase));
        if (normalizedStatus is null)
        {
            return BadRequest(new { error = "Member status must be Active, Suspended, or Inactive." });
        }

        entity.MemberCode = code;
        entity.FullName = request.FullName.Trim();
        entity.Email = email;
        entity.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
        entity.Department = request.Department.Trim();
        entity.MemberType = normalizedType;
        entity.Status = normalizedStatus;
        entity.MaxBorrowLimit = request.MaxBorrowLimit;

        await _db.SaveChangesAsync();
        _events.Publish("members", "updated", entity.Id);

        return Ok(new
        {
            entity.Id,
            entity.MemberCode,
            entity.FullName,
            entity.Email,
            entity.Status,
            entity.MaxBorrowLimit
        });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var entity = await _db.LibraryMembers
            .Include(m => m.CirculationLogs)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (entity is null)
        {
            return NotFound(new { error = "Library member not found." });
        }

        var activeLoans = entity.CirculationLogs.Count(l => l.ReturnedAt == null && l.Status != "Returned");
        if (activeLoans > 0)
        {
            return Conflict(new
            {
                error = $"Cannot delete member '{entity.FullName}' while they still have {activeLoans} active unreturned loan(s)."
            });
        }

        if (entity.CirculationLogs.Count > 0)
        {
            return Conflict(new
            {
                error = $"Cannot delete member '{entity.FullName}' because {entity.CirculationLogs.Count} circulation history record(s) reference them. Set their status to Inactive instead, or remove their logs first."
            });
        }

        _db.LibraryMembers.Remove(entity);
        await _db.SaveChangesAsync();

        _events.Publish("members", "deleted", id);
        return NoContent();
    }
}
