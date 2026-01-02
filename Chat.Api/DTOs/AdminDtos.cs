public class TopSenderDto
{
    public string UserId { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public int MessageCount { get; set; }
}

public class AdminStatsDto
{
    public int TotalUsers { get; set; }
    public int TotalConversations { get; set; }
    public int TotalMessages { get; set; }
    public int TotalScam { get; set; }
    public int TotalClean { get; set; }
    public List<TopSenderDto> TopSenders { get; set; } = new();
    public List<TopSenderDto> TopScamSenders { get; set; } = new();
}

public class AdminUserDto
{
    public string Id { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string Email { get; set; } = "";
    public bool IsAdmin { get; set; }
    public bool IsBanned { get; set; }
    public bool IsPermanentBanned { get; set; }
    public DateTime? BannedUntilUtc { get; set; }
    public string? BanReason { get; set; }
    public int ScamCount { get; set; }
}
