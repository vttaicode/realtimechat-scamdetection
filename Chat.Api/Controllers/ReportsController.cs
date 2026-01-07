using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Authorize]
[Route("api/reports")]
public class ReportsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ReportsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateReportDto dto, CancellationToken ct)
    {
        if (dto.MessageId == Guid.Empty)
        {
            return BadRequest("MessageId is required.");
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var message = await _db.Messages
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == dto.MessageId, ct);
        if (message is null)
        {
            return NotFound("Message not found.");
        }

        if (message.SenderId == userId)
        {
            return BadRequest("Không thể tự báo cáo tin nhắn của mình.");
        }

        var isMember = await _db.ConversationMembers
            .AnyAsync(m => m.ConversationId == message.ConversationId && m.UserId == userId, ct);
        if (!isMember)
        {
            return Forbid();
        }

        var exists = await _db.MessageReports
            .AnyAsync(r => r.MessageId == message.Id && r.ReporterId == userId, ct);
        if (exists)
        {
            return Conflict("Bạn đã báo cáo tin nhắn này.");
        }

        var report = new MessageReport
        {
            Id = Guid.NewGuid(),
            MessageId = message.Id,
            ReporterId = userId,
            CreatedAt = DateTime.UtcNow
        };

        _db.MessageReports.Add(report);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }
}
