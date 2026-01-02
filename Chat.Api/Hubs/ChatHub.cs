using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

[Authorize]
public class ChatHub : Hub
{
    private readonly AppDbContext _db;
    private readonly PresenceTracker _presence;

    public ChatHub(AppDbContext db, PresenceTracker presence)
    {
        _db = db;
        _presence = presence;
    }

    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrWhiteSpace(userId))
        {
            var conversationIds = await _db.ConversationMembers
                .Where(m => m.UserId == userId)
                .Select(m => m.ConversationId)
                .ToListAsync();

            foreach (var conversationId in conversationIds)
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, conversationId.ToString());
            }

            var becameOnline = await _presence.UserConnectedAsync(userId, Context.ConnectionId);
            if (becameOnline)
            {
                var online = await _presence.GetOnlineUsersAsync();
                await Clients.All.SendAsync("presence:update", online);
            }
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!string.IsNullOrWhiteSpace(userId))
        {
            var wentOffline = await _presence.UserDisconnectedAsync(userId, Context.ConnectionId);
            if (wentOffline)
            {
                var online = await _presence.GetOnlineUsersAsync();
                await Clients.All.SendAsync("presence:update", online);
            }
        }

        await base.OnDisconnectedAsync(exception);
    }

    public async Task JoinConversation(string conversationId)
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new HubException("Unauthorized.");
        }

        if (!Guid.TryParse(conversationId, out var conversationGuid))
        {
            throw new HubException("Invalid conversation id.");
        }

        try
        {
            var isMember = await _db.ConversationMembers
                .AnyAsync(m => m.ConversationId == conversationGuid && m.UserId == userId);
            if (!isMember)
            {
                throw new HubException("Not a member.");
            }

            await Groups.AddToGroupAsync(Context.ConnectionId, conversationGuid.ToString());
        }
        catch (HubException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new HubException($"Join failed: {ex.Message}");
        }
    }

    public Task LeaveConversation(string conversationId)
    {
        if (!Guid.TryParse(conversationId, out var conversationGuid))
        {
            return Task.CompletedTask;
        }

        return Groups.RemoveFromGroupAsync(Context.ConnectionId, conversationGuid.ToString());
    }

    public async Task<List<string>> GetOnlineUsers()
    {
        return await _presence.GetOnlineUsersAsync();
    }
}
