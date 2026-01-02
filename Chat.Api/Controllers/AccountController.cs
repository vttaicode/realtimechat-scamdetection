using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Authorize]
[Route("api/account")]
public class AccountController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _userManager;
    private readonly BanService _banService;

    public AccountController(AppDbContext db, UserManager<AppUser> userManager, BanService banService)
    {
        _db = db;
        _userManager = userManager;
        _banService = banService;
    }

    [HttpGet("status")]
    public async Task<ActionResult<AccountStatusDto>> GetStatus(CancellationToken ct)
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
        var scamCount = await _db.MessageScamAnalyses
            .Where(a => a.Label == "Scam" && a.Message.SenderId == userId)
            .CountAsync(ct);

        var latestAppeal = await _db.BanAppeals
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.CreatedAt)
            .FirstOrDefaultAsync(ct);

        return new AccountStatusDto
        {
            IsBanned = banStatus.IsBanned,
            IsPermanentBanned = banStatus.IsPermanent,
            BannedUntilUtc = banStatus.BannedUntilUtc,
            BanReason = banStatus.Reason,
            ScamCount = scamCount,
            ScamBanThreshold = _banService.GetAutoBanThreshold(),
            AppealStatus = latestAppeal?.Status,
            AppealCreatedAt = latestAppeal?.CreatedAt,
            AppealReviewedAt = latestAppeal?.ReviewedAt,
            AppealDecisionNote = latestAppeal?.DecisionNote
        };
    }
}
