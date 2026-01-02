public class CreateConversationDto
{
    public ConversationType Type { get; set; } = ConversationType.Direct;
    public string? Name { get; set; }
    public List<string> MemberIds { get; set; } = new();
}

public class StartDirectConversationDto
{
    public string UserId { get; set; } = "";
}

public class ConversationMemberDto
{
    public string UserId { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Role { get; set; } = "";
}

public class ConversationDto
{
    public Guid Id { get; set; }
    public ConversationType Type { get; set; }
    public string? Name { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<ConversationMemberDto> Members { get; set; } = new();
}
