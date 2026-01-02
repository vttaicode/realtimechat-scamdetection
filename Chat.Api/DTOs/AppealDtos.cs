public class SubmitAppealDto
{
    public string Reason { get; set; } = "";
}

public class AppealDto
{
    public Guid Id { get; set; }
    public string Reason { get; set; } = "";
    public AppealStatus Status { get; set; }
    public string? DecisionNote { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
}

public class AdminAppealDto
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Reason { get; set; } = "";
    public AppealStatus Status { get; set; }
    public string? DecisionNote { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public bool IsBanned { get; set; }
    public bool IsPermanentBanned { get; set; }
    public DateTime? BannedUntilUtc { get; set; }
}

public class AppealDecisionDto
{
    public string? Note { get; set; }
    public bool MakePermanent { get; set; }
}
