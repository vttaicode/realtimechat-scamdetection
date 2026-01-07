public enum ReportDecision
{
    Pending = 0,
    Banned = 1,
    Dismissed = 2
}

public class MessageReport
{
    public Guid Id { get; set; }
    public Guid MessageId { get; set; }
    public Message Message { get; set; } = null!;
    public string ReporterId { get; set; } = "";
    public AppUser Reporter { get; set; } = null!;
    public ReportDecision Decision { get; set; } = ReportDecision.Pending;
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewedById { get; set; }
    public AppUser? ReviewedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
