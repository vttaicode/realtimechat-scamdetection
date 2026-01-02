public class PresenceTracker
{
    private readonly Dictionary<string, HashSet<string>> _onlineUsers = new();
    private readonly object _lock = new();

    public Task<bool> UserConnectedAsync(string userId, string connectionId)
    {
        lock (_lock)
        {
            if (!_onlineUsers.TryGetValue(userId, out var connections))
            {
                connections = new HashSet<string>();
                _onlineUsers[userId] = connections;
            }

            var wasOffline = connections.Count == 0;
            connections.Add(connectionId);
            return Task.FromResult(wasOffline);
        }
    }

    public Task<bool> UserDisconnectedAsync(string userId, string connectionId)
    {
        lock (_lock)
        {
            if (!_onlineUsers.TryGetValue(userId, out var connections))
            {
                return Task.FromResult(false);
            }

            connections.Remove(connectionId);
            if (connections.Count > 0)
            {
                return Task.FromResult(false);
            }

            _onlineUsers.Remove(userId);
            return Task.FromResult(true);
        }
    }

    public Task<List<string>> GetOnlineUsersAsync()
    {
        lock (_lock)
        {
            return Task.FromResult(_onlineUsers.Keys.OrderBy(x => x).ToList());
        }
    }
}
