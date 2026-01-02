using Microsoft.AspNetCore.Identity;

public class AppUser : IdentityUser
{
    public string DisplayName { get; set; } = "";
    public DateTime? BannedUntilUtc { get; set; }
    public bool IsPermanentlyBanned { get; set; }
    public string? BanReason { get; set; }
    public DateTime? BannedAtUtc { get; set; }
}
