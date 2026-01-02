using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Authorize]
[Route("api/messages")]
public class MessagesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IScamDetector _detector;
    private readonly IHubContext<ChatHub> _hub;
    private readonly UserManager<AppUser> _userManager;
    private readonly BanService _banService;

    public MessagesController(
        AppDbContext db,
        IScamDetector detector,
        IHubContext<ChatHub> hub,
        UserManager<AppUser> userManager,
        BanService banService)
    {
        _db = db;
        _detector = detector;
        _hub = hub;
        _userManager = userManager;
        _banService = banService;
    }

    [HttpPost]
    public async Task<ActionResult<MessageDto>> Send(SendMessageDto dto, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return Unauthorized();
        }

        var banStatus = await _banService.GetStatusAsync(user, ct);
        if (banStatus.IsBanned)
        {
            return StatusCode(StatusCodes.Status403Forbidden, FormatBanMessage(banStatus));
        }

        var content = dto.Content?.Trim() ?? "";
        var imageUrl = string.IsNullOrWhiteSpace(dto.ImageUrl) ? null : dto.ImageUrl.Trim();

        if (string.IsNullOrWhiteSpace(content) && string.IsNullOrWhiteSpace(imageUrl))
        {
            return BadRequest("Content or image is required.");
        }

        if (!string.IsNullOrWhiteSpace(imageUrl) && !IsAllowedImageUrl(imageUrl))
        {
            return BadRequest("Invalid image URL.");
        }

        var isMember = await _db.ConversationMembers
            .AnyAsync(m => m.ConversationId == dto.ConversationId && m.UserId == userId, ct);
        if (!isMember)
        {
            return Forbid();
        }

        var analysis = await _detector.AnalyzeAsync(content, ct);
        if (!User.IsInRole("Admin") && analysis.Label == "Scam")
        {
            var threshold = _banService.GetAutoBanThreshold();
            var scamCount = await _db.MessageScamAnalyses
                .Where(a => a.Label == "Scam" && a.Message.SenderId == userId)
                .CountAsync(ct);

            if (scamCount + 1 > threshold)
            {
                var duration = _banService.GetAutoBanDuration();
                await _banService.ApplyBanAsync(user, false, duration, "Auto-ban for scam messages.");
                var until = DateTime.UtcNow.Add(duration);
                return StatusCode(
                    StatusCodes.Status403Forbidden,
                    $"You have been banned until {until:yyyy-MM-dd HH:mm} UTC for scam messages.");
            }
        }

        var clientMessageId = string.IsNullOrWhiteSpace(dto.ClientMessageId)
            ? Guid.NewGuid().ToString("N")
            : dto.ClientMessageId.Trim();

        var message = new Message
        {
            ConversationId = dto.ConversationId,
            SenderId = userId,
            Content = content,
            ImageUrl = imageUrl,
            ClientMessageId = clientMessageId,
            CreatedAt = DateTime.UtcNow
        };

        _db.Messages.Add(message);
        await _db.SaveChangesAsync(ct);

        var analysisEntity = new MessageScamAnalysis
        {
            MessageId = message.Id,
            Score = analysis.Score,
            Label = analysis.Label,
            ReasonsJson = JsonSerializer.Serialize(analysis.Reasons),
            ModelVersion = analysis.ModelVersion,
            CreatedAt = DateTime.UtcNow
        };

        _db.MessageScamAnalyses.Add(analysisEntity);
        await _db.SaveChangesAsync(ct);

        var dtoOut = new MessageDto
        {
            Id = message.Id,
            ConversationId = message.ConversationId,
            SenderId = message.SenderId,
            Content = message.Content,
            ImageUrl = message.ImageUrl,
            ClientMessageId = message.ClientMessageId,
            CreatedAt = message.CreatedAt,
            ScamScore = analysis.Score,
            ScamLabel = analysis.Label,
            Reasons = analysis.Reasons
        };

        await _hub.Clients.Group(dto.ConversationId.ToString())
            .SendAsync("message:new", dtoOut, ct);

        return dtoOut;
    }

    private static bool IsAllowedImageUrl(string url)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out var absolute))
        {
            return absolute.AbsolutePath.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase);
        }

        return url.StartsWith("/uploads/", StringComparison.OrdinalIgnoreCase);
    }

    private static string FormatBanMessage(BanStatus status)
    {
        if (status.IsPermanent)
        {
            return "Your account is permanently banned.";
        }

        if (status.BannedUntilUtc.HasValue)
        {
            return $"Your account is banned until {status.BannedUntilUtc:yyyy-MM-dd HH:mm} UTC.";
        }

        return "Your account is banned.";
    }
}
