public enum AppealStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2
}

public class BanAppeal
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = "";
    public AppUser User { get; set; } = null!;
    public string Reason { get; set; } = "";
    public AppealStatus Status { get; set; } = AppealStatus.Pending;
    public string? DecisionNote { get; set; }
    public string? ReviewedById { get; set; }
    public AppUser? ReviewedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReviewedAt { get; set; }
}
