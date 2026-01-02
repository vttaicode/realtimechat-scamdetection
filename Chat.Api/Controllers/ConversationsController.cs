using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Authorize]
[Route("api/conversations")]
public class ConversationsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ConversationsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<List<ConversationDto>>> GetMine(CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        await EnsureCommunityMembershipAsync(userId, ct);

        var conversations = await _db.Conversations
            .Where(c => c.Members.Any(m => m.UserId == userId))
            .Include(c => c.Members)
            .ThenInclude(m => m.User)
            .ToListAsync(ct);

        var result = conversations.Select(ToDto).ToList();
        return result;
    }

    [HttpPost]
    public async Task<ActionResult<ConversationDto>> Create(CreateConversationDto dto, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var conversation = new Conversation
        {
            Type = dto.Type,
            Name = string.IsNullOrWhiteSpace(dto.Name) ? null : dto.Name.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        var memberIds = dto.MemberIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id.Trim())
            .Where(id => id != userId)
            .Distinct()
            .ToList();

        var validMembers = await _db.Users
            .Where(u => memberIds.Contains(u.Id))
            .Select(u => u.Id)
            .ToListAsync(ct);

        conversation.Members.Add(new ConversationMember
        {
            UserId = userId,
            Role = "Owner"
        });

        foreach (var memberId in validMembers)
        {
            conversation.Members.Add(new ConversationMember
            {
                UserId = memberId,
                Role = "Member"
            });
        }

        _db.Conversations.Add(conversation);
        await _db.SaveChangesAsync(ct);

        var created = await _db.Conversations
            .Include(c => c.Members)
            .ThenInclude(m => m.User)
            .FirstAsync(c => c.Id == conversation.Id, ct);

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, ToDto(created));
    }

    [HttpPost("direct")]
    public async Task<ActionResult<ConversationDto>> StartDirect(StartDirectConversationDto dto, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(dto.UserId))
        {
            return BadRequest("UserId is required.");
        }

        if (dto.UserId == userId)
        {
            return BadRequest("Cannot start a direct chat with yourself.");
        }

        var targetExists = await _db.Users.AnyAsync(u => u.Id == dto.UserId, ct);
        if (!targetExists)
        {
            return NotFound("User not found.");
        }

        var existing = await _db.Conversations
            .Where(c => c.Type == ConversationType.Direct &&
                        c.Members.Count == 2 &&
                        c.Members.Any(m => m.UserId == userId) &&
                        c.Members.Any(m => m.UserId == dto.UserId))
            .Include(c => c.Members)
            .ThenInclude(m => m.User)
            .FirstOrDefaultAsync(ct);

        if (existing != null)
        {
            return ToDto(existing);
        }

        var conversation = new Conversation
        {
            Type = ConversationType.Direct,
            CreatedAt = DateTime.UtcNow
        };

        conversation.Members.Add(new ConversationMember
        {
            UserId = userId,
            Role = "Owner"
        });
        conversation.Members.Add(new ConversationMember
        {
            UserId = dto.UserId,
            Role = "Member"
        });

        _db.Conversations.Add(conversation);
        await _db.SaveChangesAsync(ct);

        var created = await _db.Conversations
            .Include(c => c.Members)
            .ThenInclude(m => m.User)
            .FirstAsync(c => c.Id == conversation.Id, ct);

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, ToDto(created));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ConversationDto>> GetById(Guid id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var conversation = await _db.Conversations
            .Include(c => c.Members)
            .ThenInclude(m => m.User)
            .FirstOrDefaultAsync(c => c.Id == id, ct);

        if (conversation == null)
        {
            return NotFound();
        }

        var isMember = conversation.Members.Any(m => m.UserId == userId);
        if (!isMember)
        {
            return Forbid();
        }

        return ToDto(conversation);
    }

    [HttpGet("{id:guid}/messages")]
    public async Task<ActionResult<List<MessageDto>>> GetMessages(Guid id, CancellationToken ct)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var isMember = await _db.ConversationMembers
            .AnyAsync(m => m.ConversationId == id && m.UserId == userId, ct);
        if (!isMember)
        {
            return Forbid();
        }

        var messages = await _db.Messages
            .Where(m => m.ConversationId == id)
            .OrderBy(m => m.CreatedAt)
            .Include(m => m.ScamAnalysis)
            .ToListAsync(ct);

        var result = messages.Select(ToDto).ToList();
        return result;
    }

    private static ConversationDto ToDto(Conversation conversation)
    {
        return new ConversationDto
        {
            Id = conversation.Id,
            Type = conversation.Type,
            Name = conversation.Name,
            CreatedAt = conversation.CreatedAt,
            Members = conversation.Members.Select(m => new ConversationMemberDto
            {
                UserId = m.UserId,
                DisplayName = m.User?.DisplayName ?? "",
                Role = m.Role
            }).ToList()
        };
    }

    private static MessageDto ToDto(Message message)
    {
        var analysis = message.ScamAnalysis;
        return new MessageDto
        {
            Id = message.Id,
            ConversationId = message.ConversationId,
            SenderId = message.SenderId,
            Content = message.Content,
            ImageUrl = message.ImageUrl,
            ClientMessageId = message.ClientMessageId,
            CreatedAt = message.CreatedAt,
            ScamScore = analysis?.Score ?? 0f,
            ScamLabel = analysis?.Label ?? "Clean",
            Reasons = analysis?.ReasonsJson != null
                ? System.Text.Json.JsonSerializer.Deserialize<string[]>(analysis.ReasonsJson) ?? Array.Empty<string>()
                : Array.Empty<string>()
        };
    }

    private async Task EnsureCommunityMembershipAsync(string userId, CancellationToken ct)
    {
        var communityId = await _db.Conversations
            .Where(c => c.Type == ConversationType.Group && c.Name == "Community")
            .Select(c => c.Id)
            .FirstOrDefaultAsync(ct);

        if (communityId == Guid.Empty)
        {
            var conversation = new Conversation
            {
                Type = ConversationType.Group,
                Name = "Community",
                CreatedAt = DateTime.UtcNow
            };
            conversation.Members.Add(new ConversationMember
            {
                UserId = userId,
                Role = "Owner"
            });
            _db.Conversations.Add(conversation);
            await _db.SaveChangesAsync(ct);
            return;
        }

        var isMember = await _db.ConversationMembers
            .AnyAsync(m => m.ConversationId == communityId && m.UserId == userId, ct);

        if (!isMember)
        {
            _db.ConversationMembers.Add(new ConversationMember
            {
                ConversationId = communityId,
                UserId = userId,
                Role = "Member",
                JoinedAt = DateTime.UtcNow
            });
            await _db.SaveChangesAsync(ct);
        }
    }
}
