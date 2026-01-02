public class BanUserDto
{
    public int? DurationMinutes { get; set; }
    public bool IsPermanent { get; set; }
    public string? Reason { get; set; }
}

public class AccountStatusDto
{
    public bool IsBanned { get; set; }
    public bool IsPermanentBanned { get; set; }
    public DateTime? BannedUntilUtc { get; set; }
    public string? BanReason { get; set; }
    public int ScamCount { get; set; }
    public int ScamBanThreshold { get; set; }
    public AppealStatus? AppealStatus { get; set; }
    public DateTime? AppealCreatedAt { get; set; }
    public DateTime? AppealReviewedAt { get; set; }
    public string? AppealDecisionNote { get; set; }
}
