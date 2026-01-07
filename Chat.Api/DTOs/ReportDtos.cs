public class CreateReportDto
{
    public Guid MessageId { get; set; }
}

public class AdminReportDto
{
    public Guid Id { get; set; }
    public Guid MessageId { get; set; }
    public Guid ConversationId { get; set; }
    public string ReporterId { get; set; } = "";
    public string ReporterDisplayName { get; set; } = "";
    public string ReporterEmail { get; set; } = "";
    public string SenderId { get; set; } = "";
    public string SenderDisplayName { get; set; } = "";
    public string SenderEmail { get; set; } = "";
    public string Content { get; set; } = "";
    public string? ImageUrl { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime MessageCreatedAt { get; set; }
    public ReportDecision Decision { get; set; }
}
