using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

public class AppDbContext : IdentityDbContext<AppUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<ConversationMember> ConversationMembers => Set<ConversationMember>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<MessageScamAnalysis> MessageScamAnalyses => Set<MessageScamAnalysis>();
    public DbSet<BanAppeal> BanAppeals => Set<BanAppeal>();
    public DbSet<MessageReport> MessageReports => Set<MessageReport>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ConversationMember>()
            .HasKey(x => new { x.ConversationId, x.UserId });

        builder.Entity<ConversationMember>()
            .HasOne(x => x.Conversation)
            .WithMany(c => c.Members)
            .HasForeignKey(x => x.ConversationId);

        builder.Entity<Message>()
            .HasOne(m => m.ScamAnalysis)
            .WithOne(a => a.Message)
            .HasForeignKey<MessageScamAnalysis>(a => a.MessageId);

        builder.Entity<Message>()
            .HasIndex(m => new { m.SenderId, m.ClientMessageId })
            .IsUnique();

        builder.Entity<BanAppeal>()
            .HasOne(a => a.User)
            .WithMany()
            .HasForeignKey(a => a.UserId);

        builder.Entity<BanAppeal>()
            .HasOne(a => a.ReviewedBy)
            .WithMany()
            .HasForeignKey(a => a.ReviewedById)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<BanAppeal>()
            .HasIndex(a => new { a.UserId, a.Status });

        builder.Entity<MessageReport>()
            .HasOne(r => r.Message)
            .WithMany()
            .HasForeignKey(r => r.MessageId);

        builder.Entity<MessageReport>()
            .HasOne(r => r.Reporter)
            .WithMany()
            .HasForeignKey(r => r.ReporterId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<MessageReport>()
            .HasOne(r => r.ReviewedBy)
            .WithMany()
            .HasForeignKey(r => r.ReviewedById)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<MessageReport>()
            .HasIndex(r => new { r.ReporterId, r.MessageId })
            .IsUnique();
    }
}
