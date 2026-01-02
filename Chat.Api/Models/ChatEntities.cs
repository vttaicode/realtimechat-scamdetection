public enum ConversationType { Direct = 0, Group = 1 }

public class Conversation
{
    public Guid Id { get; set; }
    public ConversationType Type { get; set; }
    public string? Name { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ConversationMember> Members { get; set; } = new List<ConversationMember>();
}

public class ConversationMember
{
    public Guid ConversationId { get; set; }
    public Conversation Conversation { get; set; } = null!;
    public string UserId { get; set; } = "";
    public AppUser User { get; set; } = null!;
    public string Role { get; set; } = "Member"; // Owner/Admin/Member
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
}

public class Message
{
    public Guid Id { get; set; }
    public Guid ConversationId { get; set; }
    public Conversation Conversation { get; set; } = null!;
    public string SenderId { get; set; } = "";
    public string Content { get; set; } = "";
    public string? ImageUrl { get; set; }
    public string ClientMessageId { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public MessageScamAnalysis? ScamAnalysis { get; set; }
}

public class MessageScamAnalysis
{
    public Guid Id { get; set; }
    public Guid MessageId { get; set; }
    public Message Message { get; set; } = null!;
    public float Score { get; set; }
    public string Label { get; set; } = ""; // Scam/Clean
    public string ReasonsJson { get; set; } = "[]";
    public string ModelVersion { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
