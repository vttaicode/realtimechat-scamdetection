using Microsoft.AspNetCore.Identity;

public record BanStatus(bool IsBanned, bool IsPermanent, DateTime? BannedUntilUtc, string? Reason);

public class BanService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly IConfiguration _config;

    public BanService(UserManager<AppUser> userManager, IConfiguration config)
    {
        _userManager = userManager;
        _config = config;
    }

    public int GetAutoBanThreshold()
    {
        return _config.GetValue("Scam:AutoBanThreshold", 5);
    }

    public TimeSpan GetAutoBanDuration()
    {
        var minutes = _config.GetValue("Scam:AutoBanMinutes", 60);
        return TimeSpan.FromMinutes(Math.Max(1, minutes));
    }

    public async Task<BanStatus> GetStatusAsync(AppUser user, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        if (user.IsPermanentlyBanned)
        {
            return new BanStatus(true, true, null, user.BanReason);
        }

        if (user.BannedUntilUtc.HasValue)
        {
            if (user.BannedUntilUtc.Value > now)
            {
                return new BanStatus(true, false, user.BannedUntilUtc, user.BanReason);
            }

            user.BannedUntilUtc = null;
            user.BanReason = null;
            user.BannedAtUtc = null;
            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                return new BanStatus(true, false, user.BannedUntilUtc, user.BanReason);
            }
        }

        return new BanStatus(false, false, null, null);
    }

    public async Task<BanStatus> GetStatusAsync(string userId, CancellationToken ct = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return new BanStatus(false, false, null, null);
        }

        return await GetStatusAsync(user, ct);
    }

    public async Task ApplyBanAsync(AppUser user, bool permanent, TimeSpan? duration, string? reason)
    {
        var now = DateTime.UtcNow;
        user.IsPermanentlyBanned = permanent;
        user.BannedAtUtc = now;
        user.BanReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        user.BannedUntilUtc = permanent ? null : now.Add(duration ?? GetAutoBanDuration());

        await _userManager.UpdateAsync(user);
    }

    public async Task ClearBanAsync(AppUser user)
    {
        user.IsPermanentlyBanned = false;
        user.BannedUntilUtc = null;
        user.BanReason = null;
        user.BannedAtUtc = null;

        await _userManager.UpdateAsync(user);
    }
}
