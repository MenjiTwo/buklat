using Buklat.Data;
using Buklat.Models;
using Buklat.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Buklat.Controllers;

[ApiController]
[Route("api/circulation")]
public class CirculationController : ControllerBase
{
    private static readonly HashSet<string> AllowedConditions = new(StringComparer.OrdinalIgnoreCase)
    {
        "Good", "Fair", "Damaged", "Lost"
    };

    private static readonly HashSet<string> AllowedStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Borrowed", "Returned", "Overdue", "Lost"
    };

    private readonly BuklatDbContext _db;
    private readonly RealtimeEventBus _events;

    public CirculationController(BuklatDbContext db, RealtimeEventBus events)
    {
        _db = db;
        _events = events;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? q, [FromQuery] string? status)
    {
        var now = DateTime.UtcNow;

        var rawLogs = await _db.CirculationLogs
            .AsNoTracking()
            .Include(l => l.ResourceItem)
                .ThenInclude(r => r!.Category)
            .Include(l => l.LibraryMember)
            .OrderByDescending(l => l.BorrowedAt)
            .ToListAsync();

        var projected = rawLogs.Select(l =>
        {
            var isOpen = l.ReturnedAt is null && !l.Status.Equals("Returned", StringComparison.OrdinalIgnoreCase)
                         && !l.Status.Equals("Lost", StringComparison.OrdinalIgnoreCase);
            var isOverdue = isOpen && l.DueDate < now;
            var effectiveStatus = isOverdue ? "Overdue" : l.Status;
            var daysOverdue = isOverdue ? Math.Max(1, (int)Math.Ceiling((now - l.DueDate).TotalDays)) : 0;

            return new
            {
                l.Id,
                l.ReferenceNumber,
                l.ResourceItemId,
                ResourceTitle = l.ResourceItem?.Title ?? "(Deleted Resource)",
                ResourceCallNumber = l.ResourceItem?.CallNumber ?? "",
                CategoryCode = l.ResourceItem?.Category?.Code ?? "",
                l.LibraryMemberId,
                MemberCode = l.LibraryMember?.MemberCode ?? "",
                MemberName = l.LibraryMember?.FullName ?? "(Deleted Member)",
                MemberType = l.LibraryMember?.MemberType ?? "",
                l.BorrowedAt,
                l.DueDate,
                l.ReturnedAt,
                Status = effectiveStatus,
                StoredStatus = l.Status,
                IsOverdue = isOverdue,
                DaysOverdue = daysOverdue,
                l.ConditionOnReturn,
                l.Notes
            };
        });

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLowerInvariant();
            projected = projected.Where(l =>
                l.ReferenceNumber.ToLowerInvariant().Contains(term) ||
                l.ResourceTitle.ToLowerInvariant().Contains(term) ||
                l.ResourceCallNumber.ToLowerInvariant().Contains(term) ||
                l.MemberName.ToLowerInvariant().Contains(term) ||
                l.MemberCode.ToLowerInvariant().Contains(term) ||
                (l.Notes != null && l.Notes.ToLowerInvariant().Contains(term)));
        }

        if (!string.IsNullOrWhiteSpace(status) && !status.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            var target = status.Trim();
            if (target.Equals("Active", StringComparison.OrdinalIgnoreCase))
            {
                projected = projected.Where(l => l.Status is "Borrowed" or "Overdue");
            }
            else
            {
                projected = projected.Where(l => l.Status.Equals(target, StringComparison.OrdinalIgnoreCase));
            }
        }

        return Ok(projected.ToList());
    }

    [HttpPost]
    public async Task<IActionResult> Borrow([FromBody] BorrowRequest request)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var resource = await _db.ResourceItems
            .Include(r => r.Category)
            .FirstOrDefaultAsync(r => r.Id == request.ResourceItemId);

        if (resource is null)
        {
            return NotFound(new { error = "Selected resource item was not found." });
        }

        var member = await _db.LibraryMembers
            .FirstOrDefaultAsync(m => m.Id == request.LibraryMemberId);

        if (member is null)
        {
            return NotFound(new { error = "Selected library member was not found." });
        }

        if (!member.Status.Equals("Active", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { error = $"Member '{member.FullName}' is currently {member.Status} and cannot borrow resources." });
        }

        if (resource.AvailableCopies <= 0)
        {
            return BadRequest(new { error = $"No available copies of '{resource.Title}' remain on the shelf." });
        }

        var activeLoansCount = await _db.CirculationLogs.CountAsync(l =>
            l.LibraryMemberId == member.Id &&
            l.ReturnedAt == null &&
            l.Status != "Returned" &&
            l.Status != "Lost");

        if (activeLoansCount >= member.MaxBorrowLimit)
        {
            return BadRequest(new
            {
                error = $"Member '{member.FullName}' has reached their borrowing limit ({activeLoansCount}/{member.MaxBorrowLimit} active loans)."
            });
        }

        var alreadyHoldingCopy = await _db.CirculationLogs.AnyAsync(l =>
            l.LibraryMemberId == member.Id &&
            l.ResourceItemId == resource.Id &&
            l.ReturnedAt == null &&
            l.Status != "Returned" &&
            l.Status != "Lost");

        if (alreadyHoldingCopy)
        {
            return BadRequest(new
            {
                error = $"Member '{member.FullName}' already has an unreturned copy of '{resource.Title}'."
            });
        }

        var now = DateTime.UtcNow;
        var defaultDays = resource.Category?.DefaultLoanDays ?? 7;
        var dueDate = request.DueDate.HasValue
            ? DateTime.SpecifyKind(request.DueDate.Value, DateTimeKind.Utc)
            : now.AddDays(defaultDays);

        if (dueDate.Date < now.Date)
        {
            return BadRequest(new { error = "Due date cannot be earlier than today." });
        }

        var nextSeq = (await _db.CirculationLogs.MaxAsync(l => (int?)l.Id) ?? 0) + 1;
        var refNumber = $"CIR-{now.Year}-{nextSeq:D4}";
        while (await _db.CirculationLogs.AnyAsync(l => l.ReferenceNumber == refNumber))
        {
            nextSeq++;
            refNumber = $"CIR-{now.Year}-{nextSeq:D4}";
        }

        var log = new CirculationLog
        {
            ReferenceNumber = refNumber,
            ResourceItemId = resource.Id,
            LibraryMemberId = member.Id,
            BorrowedAt = now,
            DueDate = dueDate,
            Status = "Borrowed",
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim()
        };

        resource.AvailableCopies -= 1;
        _db.CirculationLogs.Add(log);

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        _events.Publish("circulation", "borrowed", log.Id);

        return Created($"/api/circulation/{log.Id}", new
        {
            log.Id,
            log.ReferenceNumber,
            log.ResourceItemId,
            ResourceTitle = resource.Title,
            log.LibraryMemberId,
            MemberName = member.FullName,
            log.BorrowedAt,
            log.DueDate,
            log.Status,
            log.Notes
        });
    }

    [HttpPost("{id:int}/return")]
    public async Task<IActionResult> ReturnItem(int id, [FromBody] ReturnRequest request)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var log = await _db.CirculationLogs
            .Include(l => l.ResourceItem)
            .FirstOrDefaultAsync(l => l.Id == id);

        if (log is null)
        {
            return NotFound(new { error = "Circulation log not found." });
        }

        if (log.ReturnedAt is not null || log.Status.Equals("Returned", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { error = $"Loan {log.ReferenceNumber} has already been returned." });
        }

        var normalizedCondition = AllowedConditions.FirstOrDefault(c =>
            c.Equals(request.ConditionOnReturn.Trim(), StringComparison.OrdinalIgnoreCase));

        if (normalizedCondition is null)
        {
            return BadRequest(new { error = "Return condition must be Good, Fair, Damaged, or Lost." });
        }

        log.ReturnedAt = DateTime.UtcNow;
        log.ConditionOnReturn = normalizedCondition;
        log.Status = normalizedCondition.Equals("Lost", StringComparison.OrdinalIgnoreCase) ? "Lost" : "Returned";

        if (!string.IsNullOrWhiteSpace(request.Notes))
        {
            log.Notes = request.Notes.Trim();
        }

        if (log.ResourceItem is not null && log.Status == "Returned")
        {
            log.ResourceItem.AvailableCopies = Math.Min(log.ResourceItem.TotalCopies, log.ResourceItem.AvailableCopies + 1);
        }

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        _events.Publish("circulation", "returned", log.Id);

        return Ok(new
        {
            log.Id,
            log.ReferenceNumber,
            log.Status,
            log.ReturnedAt,
            log.ConditionOnReturn,
            log.Notes
        });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] CirculationUpdateRequest request)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var log = await _db.CirculationLogs
            .Include(l => l.ResourceItem)
            .FirstOrDefaultAsync(l => l.Id == id);

        if (log is null)
        {
            return NotFound(new { error = "Circulation log not found." });
        }

        var normalizedStatus = AllowedStatuses.FirstOrDefault(s =>
            s.Equals(request.Status.Trim(), StringComparison.OrdinalIgnoreCase));

        if (normalizedStatus is null)
        {
            return BadRequest(new { error = "Status must be Borrowed, Overdue, Returned, or Lost." });
        }

        if (request.DueDate < log.BorrowedAt.Date)
        {
            return BadRequest(new { error = "Due date cannot be earlier than the borrow date." });
        }

        var wasHoldingCopy = !log.Status.Equals("Returned", StringComparison.OrdinalIgnoreCase);
        var willHoldCopy = !normalizedStatus.Equals("Returned", StringComparison.OrdinalIgnoreCase);

        if (log.ResourceItem is not null)
        {
            if (wasHoldingCopy && !willHoldCopy)
            {
                log.ResourceItem.AvailableCopies = Math.Min(log.ResourceItem.TotalCopies, log.ResourceItem.AvailableCopies + 1);
                log.ReturnedAt ??= DateTime.UtcNow;
            }
            else if (!wasHoldingCopy && willHoldCopy)
            {
                if (log.ResourceItem.AvailableCopies <= 0)
                {
                    return BadRequest(new { error = "No available shelf copies left to reopen this circulation record." });
                }
                log.ResourceItem.AvailableCopies -= 1;
                log.ReturnedAt = normalizedStatus == "Lost" ? DateTime.UtcNow : null;
            }
        }

        log.DueDate = DateTime.SpecifyKind(request.DueDate, DateTimeKind.Utc);
        log.Status = normalizedStatus == "Overdue" ? "Borrowed" : normalizedStatus;
        log.ConditionOnReturn = string.IsNullOrWhiteSpace(request.ConditionOnReturn) ? null : request.ConditionOnReturn.Trim();
        log.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        _events.Publish("circulation", "updated", log.Id);

        return Ok(new
        {
            log.Id,
            log.ReferenceNumber,
            log.DueDate,
            log.Status,
            log.ReturnedAt,
            log.ConditionOnReturn,
            log.Notes
        });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var log = await _db.CirculationLogs
            .Include(l => l.ResourceItem)
            .FirstOrDefaultAsync(l => l.Id == id);

        if (log is null)
        {
            return NotFound(new { error = "Circulation log not found." });
        }

        var holdsCopy = !log.Status.Equals("Returned", StringComparison.OrdinalIgnoreCase);
        if (holdsCopy && log.ResourceItem is not null)
        {
            log.ResourceItem.AvailableCopies = Math.Min(log.ResourceItem.TotalCopies, log.ResourceItem.AvailableCopies + 1);
        }

        _db.CirculationLogs.Remove(log);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        _events.Publish("circulation", "deleted", id);
        return NoContent();
    }
}
