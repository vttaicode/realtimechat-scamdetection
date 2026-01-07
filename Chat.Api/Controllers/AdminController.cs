using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin")]
public class AdminController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _userManager;
    private readonly BanService _banService;

    public AdminController(AppDbContext db, UserManager<AppUser> userManager, BanService banService)
    {
        _db = db;
        _userManager = userManager;
        _banService = banService;
    }

    [HttpGet("stats")]
    public async Task<ActionResult<AdminStatsDto>> GetStats(CancellationToken ct)
    {
        var totalUsers = await _db.Users.CountAsync(ct);
        var totalConversations = await _db.Conversations.CountAsync(ct);
        var totalMessages = await _db.Messages.CountAsync(ct);
        var totalScam = await _db.MessageScamAnalyses.CountAsync(a => a.Label == "Scam", ct);
        var totalClean = await _db.MessageScamAnalyses.CountAsync(a => a.Label != "Scam", ct);

        var topSendersRaw = await _db.Messages
            .GroupBy(m => m.SenderId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(5)
            .ToListAsync(ct);

        var senderIds = topSendersRaw.Select(x => x.UserId).ToList();
        var senderNames = await _db.Users
            .Where(u => senderIds.Contains(u.Id))
            .Select(u => new { u.Id, u.DisplayName })
            .ToListAsync(ct);

        var senderMap = senderNames.ToDictionary(x => x.Id, x => x.DisplayName);
        var topSenders = topSendersRaw.Select(x => new TopSenderDto
        {
            UserId = x.UserId,
            DisplayName = senderMap.TryGetValue(x.UserId, out var name) ? name : x.UserId,
            MessageCount = x.Count
        }).ToList();

        var topScamRaw = await _db.MessageScamAnalyses
            .Where(a => a.Label == "Scam")
            .GroupBy(a => a.Message.SenderId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count)
            .Take(5)
            .ToListAsync(ct);

        var scamIds = topScamRaw.Select(x => x.UserId).ToList();
        var scamNames = await _db.Users
            .Where(u => scamIds.Contains(u.Id))
            .Select(u => new { u.Id, u.DisplayName })
            .ToListAsync(ct);

        var scamMap = scamNames.ToDictionary(x => x.Id, x => x.DisplayName);
        var topScamSenders = topScamRaw.Select(x => new TopSenderDto
        {
            UserId = x.UserId,
            DisplayName = scamMap.TryGetValue(x.UserId, out var name) ? name : x.UserId,
            MessageCount = x.Count
        }).ToList();

        return new AdminStatsDto
        {
            TotalUsers = totalUsers,
            TotalConversations = totalConversations,
            TotalMessages = totalMessages,
            TotalScam = totalScam,
            TotalClean = totalClean,
            TopSenders = topSenders,
            TopScamSenders = topScamSenders
        };
    }

    [HttpGet("users")]
    public async Task<ActionResult<List<AdminUserDto>>> GetUsers(CancellationToken ct)
    {
        var users = await _db.Users
            .OrderBy(u => u.DisplayName)
            .Select(u => new
            {
                u.Id,
                u.DisplayName,
                u.Email,
                u.IsPermanentlyBanned,
                u.BannedUntilUtc,
                u.BanReason
            })
            .ToListAsync(ct);

        var adminRoleId = await _db.Roles
            .Where(r => r.Name == "Admin")
            .Select(r => r.Id)
            .FirstOrDefaultAsync(ct);

        var adminIds = new HashSet<string>();
        if (!string.IsNullOrWhiteSpace(adminRoleId))
        {
            adminIds = await _db.UserRoles
                .Where(ur => ur.RoleId == adminRoleId)
                .Select(ur => ur.UserId)
                .ToHashSetAsync(ct);
        }

        var scamCounts = await _db.MessageScamAnalyses
            .Where(a => a.Label == "Scam")
            .GroupBy(a => a.Message.SenderId)
            .Select(g => new { UserId = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var scamMap = scamCounts.ToDictionary(x => x.UserId, x => x.Count);
        var now = DateTime.UtcNow;

        var result = users.Select(u => new AdminUserDto
        {
            Id = u.Id,
            DisplayName = u.DisplayName,
            Email = u.Email ?? "",
            IsAdmin = adminIds.Contains(u.Id),
            IsPermanentBanned = u.IsPermanentlyBanned,
            BannedUntilUtc = u.BannedUntilUtc,
            BanReason = u.BanReason,
            IsBanned = u.IsPermanentlyBanned || (u.BannedUntilUtc.HasValue && u.BannedUntilUtc > now),
            ScamCount = scamMap.TryGetValue(u.Id, out var count) ? count : 0
        }).ToList();

        return result;
    }

    [HttpPost("users/{id}/ban")]
    public async Task<IActionResult> BanUser(string id, BanUserDto dto, CancellationToken ct)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
        {
            return NotFound();
        }

        if (await _userManager.IsInRoleAsync(user, "Admin"))
        {
            return BadRequest("Cannot ban admin users.");
        }

        if (!dto.IsPermanent)
        {
            if (!dto.DurationMinutes.HasValue || dto.DurationMinutes.Value <= 0)
            {
                return BadRequest("DurationMinutes must be greater than 0.");
            }
        }

        var duration = dto.IsPermanent ? (TimeSpan?)null : TimeSpan.FromMinutes(dto.DurationMinutes!.Value);
        await _banService.ApplyBanAsync(user, dto.IsPermanent, duration, dto.Reason);
        return NoContent();
    }

    [HttpPost("users/{id}/unban")]
    public async Task<IActionResult> UnbanUser(string id, CancellationToken ct)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
        {
            return NotFound();
        }

        await _banService.ClearBanAsync(user);
        return NoContent();
    }

    [HttpGet("reports")]
    public async Task<ActionResult<List<AdminReportDto>>> GetReports(CancellationToken ct)
    {
        var reports = await _db.MessageReports
            .Include(r => r.Message)
            .Include(r => r.Reporter)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync(ct);

        if (reports.Count == 0)
        {
            return new List<AdminReportDto>();
        }

        var senderIds = reports
            .Select(r => r.Message.SenderId)
            .Distinct()
            .ToList();

        var senders = await _db.Users
            .Where(u => senderIds.Contains(u.Id))
            .Select(u => new { u.Id, u.DisplayName, u.Email })
            .ToListAsync(ct);

        var senderMap = senders.ToDictionary(x => x.Id, x => x);

        var result = reports.Select(r =>
        {
            senderMap.TryGetValue(r.Message.SenderId, out var sender);
            var reporterName = string.IsNullOrWhiteSpace(r.Reporter.DisplayName)
                ? r.Reporter.Email ?? r.ReporterId
                : r.Reporter.DisplayName;
            var senderName = sender is null
                ? r.Message.SenderId
                : string.IsNullOrWhiteSpace(sender.DisplayName)
                    ? sender.Email ?? sender.Id
                    : sender.DisplayName;

            return new AdminReportDto
            {
                Id = r.Id,
                MessageId = r.MessageId,
                ConversationId = r.Message.ConversationId,
                ReporterId = r.ReporterId,
                ReporterDisplayName = reporterName,
                ReporterEmail = r.Reporter.Email ?? "",
                SenderId = r.Message.SenderId,
                SenderDisplayName = senderName,
                SenderEmail = sender?.Email ?? "",
                Content = r.Message.Content,
                ImageUrl = r.Message.ImageUrl,
                CreatedAt = r.CreatedAt,
                MessageCreatedAt = r.Message.CreatedAt,
                Decision = r.Decision
            };
        }).ToList();

        return result;
    }

    [HttpPost("reports/{id:guid}/ban")]
    public async Task<IActionResult> BanFromReport(Guid id, BanUserDto dto, CancellationToken ct)
    {
        var report = await _db.MessageReports
            .Include(r => r.Message)
            .FirstOrDefaultAsync(r => r.Id == id, ct);
        if (report is null)
        {
            return NotFound();
        }

        if (report.Decision != ReportDecision.Pending)
        {
            return BadRequest("Report is already resolved.");
        }

        var sender = await _db.Users.FirstOrDefaultAsync(u => u.Id == report.Message.SenderId, ct);
        if (sender is null)
        {
            return NotFound("User not found.");
        }

        if (await _userManager.IsInRoleAsync(sender, "Admin"))
        {
            return BadRequest("Cannot ban admin users.");
        }

        if (!dto.IsPermanent)
        {
            if (!dto.DurationMinutes.HasValue || dto.DurationMinutes.Value <= 0)
            {
                return BadRequest("DurationMinutes must be greater than 0.");
            }
        }

        var duration = dto.IsPermanent ? (TimeSpan?)null : TimeSpan.FromMinutes(dto.DurationMinutes!.Value);
        await _banService.ApplyBanAsync(sender, dto.IsPermanent, duration, dto.Reason);

        report.Decision = ReportDecision.Banned;
        report.ReviewedAt = DateTime.UtcNow;
        report.ReviewedById = User.FindFirstValue(ClaimTypes.NameIdentifier);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    [HttpPost("reports/{id:guid}/dismiss")]
    public async Task<IActionResult> DismissReport(Guid id, CancellationToken ct)
    {
        var report = await _db.MessageReports.FirstOrDefaultAsync(r => r.Id == id, ct);
        if (report is null)
        {
            return NotFound();
        }

        if (report.Decision != ReportDecision.Pending)
        {
            return BadRequest("Report is already resolved.");
        }

        report.Decision = ReportDecision.Dismissed;
        report.ReviewedAt = DateTime.UtcNow;
        report.ReviewedById = User.FindFirstValue(ClaimTypes.NameIdentifier);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    [HttpGet("appeals")]
    public async Task<ActionResult<List<AdminAppealDto>>> GetAppeals(CancellationToken ct)
    {
        var appeals = await _db.BanAppeals
            .Include(a => a.User)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync(ct);

        var now = DateTime.UtcNow;
        var result = appeals.Select(a => new AdminAppealDto
        {
            Id = a.Id,
            UserId = a.UserId,
            DisplayName = a.User.DisplayName,
            Email = a.User.Email ?? "",
            Reason = a.Reason,
            Status = a.Status,
            DecisionNote = a.DecisionNote,
            CreatedAt = a.CreatedAt,
            ReviewedAt = a.ReviewedAt,
            IsBanned = a.User.IsPermanentlyBanned ||
                       (a.User.BannedUntilUtc.HasValue && a.User.BannedUntilUtc > now),
            IsPermanentBanned = a.User.IsPermanentlyBanned,
            BannedUntilUtc = a.User.BannedUntilUtc
        }).ToList();

        return result;
    }

    [HttpPost("appeals/{id:guid}/approve")]
    public async Task<IActionResult> ApproveAppeal(Guid id, AppealDecisionDto dto, CancellationToken ct)
    {
        var appeal = await _db.BanAppeals
            .Include(a => a.User)
            .FirstOrDefaultAsync(a => a.Id == id, ct);
        if (appeal is null)
        {
            return NotFound();
        }

        if (appeal.Status != AppealStatus.Pending)
        {
            return BadRequest("Appeal is already resolved.");
        }

        await _banService.ClearBanAsync(appeal.User);
        appeal.Status = AppealStatus.Approved;
        appeal.DecisionNote = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim();
        appeal.ReviewedAt = DateTime.UtcNow;
        appeal.ReviewedById = User.FindFirstValue(ClaimTypes.NameIdentifier);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    [HttpPost("appeals/{id:guid}/reject")]
    public async Task<IActionResult> RejectAppeal(Guid id, AppealDecisionDto dto, CancellationToken ct)
    {
        var appeal = await _db.BanAppeals
            .Include(a => a.User)
            .FirstOrDefaultAsync(a => a.Id == id, ct);
        if (appeal is null)
        {
            return NotFound();
        }

        if (appeal.Status != AppealStatus.Pending)
        {
            return BadRequest("Appeal is already resolved.");
        }

        if (dto.MakePermanent)
        {
            var reason = string.IsNullOrWhiteSpace(dto.Note) ? "Appeal rejected" : dto.Note.Trim();
            await _banService.ApplyBanAsync(appeal.User, true, null, reason);
        }

        appeal.Status = AppealStatus.Rejected;
        appeal.DecisionNote = string.IsNullOrWhiteSpace(dto.Note) ? null : dto.Note.Trim();
        appeal.ReviewedAt = DateTime.UtcNow;
        appeal.ReviewedById = User.FindFirstValue(ClaimTypes.NameIdentifier);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }

    [HttpDelete("users/{id}")]
    public async Task<IActionResult> DeleteUser(string id, CancellationToken ct)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrWhiteSpace(currentUserId) && currentUserId == id)
        {
            return BadRequest("Cannot delete the current user.");
        }

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
        {
            return NotFound();
        }

        if (await _userManager.IsInRoleAsync(user, "Admin"))
        {
            return BadRequest("Cannot delete admin users.");
        }

        var memberships = await _db.ConversationMembers
            .Where(m => m.UserId == id)
            .ToListAsync(ct);
        if (memberships.Count > 0)
        {
            _db.ConversationMembers.RemoveRange(memberships);
            await _db.SaveChangesAsync(ct);
        }

        var result = await _userManager.DeleteAsync(user);
        if (!result.Succeeded)
        {
            var message = string.Join("; ", result.Errors.Select(e => e.Description));
            return BadRequest(message);
        }

        return NoContent();
    }
}
