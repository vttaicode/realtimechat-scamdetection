public class SendMessageDto
{
    public Guid ConversationId { get; set; }
    public string Content { get; set; } = "";
    public string? ImageUrl { get; set; }
    public string? ClientMessageId { get; set; }
}

public class MessageDto
{
    public Guid Id { get; set; }
    public Guid ConversationId { get; set; }
    public string SenderId { get; set; } = "";
    public string Content { get; set; } = "";
    public string? ImageUrl { get; set; }
    public string ClientMessageId { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public float ScamScore { get; set; }
    public string ScamLabel { get; set; } = "";
    public string[] Reasons { get; set; } = Array.Empty<string>();
}
