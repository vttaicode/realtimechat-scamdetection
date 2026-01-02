using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Authorize]
[Route("api/appeals")]
public class AppealsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _userManager;
    private readonly BanService _banService;

    public AppealsController(AppDbContext db, UserManager<AppUser> userManager, BanService banService)
    {
        _db = db;
        _userManager = userManager;
        _banService = banService;
    }

    [HttpPost]
    public async Task<ActionResult<AppealDto>> Submit(SubmitAppealDto dto, CancellationToken ct)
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

        var status = await _banService.GetStatusAsync(user, ct);
        if (!status.IsBanned)
        {
            return BadRequest("Only banned users can submit an appeal.");
        }

        if (string.IsNullOrWhiteSpace(dto.Reason))
        {
            return BadRequest("Reason is required.");
        }

        var pending = await _db.BanAppeals
            .AnyAsync(a => a.UserId == userId && a.Status == AppealStatus.Pending, ct);
        if (pending)
        {
            return BadRequest("You already have a pending appeal.");
        }

        var appeal = new BanAppeal
        {
            UserId = userId,
            Reason = dto.Reason.Trim(),
            Status = AppealStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };

        _db.BanAppeals.Add(appeal);
        await _db.SaveChangesAsync(ct);

        return new AppealDto
        {
            Id = appeal.Id,
            Reason = appeal.Reason,
            Status = appeal.Status,
            DecisionNote = appeal.DecisionNote,
            CreatedAt = appeal.CreatedAt,
            ReviewedAt = appeal.ReviewedAt
        };
    }
}
