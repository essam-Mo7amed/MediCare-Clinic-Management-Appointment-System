using System.Collections.Concurrent;
using DepiProject.Data;
using DepiProject.Services;
using MediCare.Services.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace DepiProject.Hubs;

[Authorize]
public sealed class NotificationHub : Hub
{
    internal sealed record ActiveConnection(HubCallerContext Context, string? VersionClaim);

    internal static readonly ConcurrentDictionary<
        string,
        ConcurrentDictionary<string, ActiveConnection>
    > Connections = new(StringComparer.Ordinal);

    public override Task OnConnectedAsync()
    {
        var userId = Context.UserIdentifier;
        if (!string.IsNullOrEmpty(userId))
        {
            var version = Context.User?.FindFirst(SessionValidation.VersionClaim)?.Value;
            var userConns = Connections.GetOrAdd(
                userId,
                _ => new ConcurrentDictionary<string, ActiveConnection>(StringComparer.Ordinal)
            );
            userConns[Context.ConnectionId] = new ActiveConnection(Context, version);
        }
        return base.OnConnectedAsync();
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.UserIdentifier;
        if (!string.IsNullOrEmpty(userId) && Connections.TryGetValue(userId, out var userConns))
        {
            userConns.TryRemove(Context.ConnectionId, out _);
            if (userConns.IsEmpty)
                Connections.TryRemove(userId, out _);
        }
        return base.OnDisconnectedAsync(exception);
    }
}

public sealed class SignalRNotificationPublisher(
    IHubContext<NotificationHub> hub,
    IServiceScopeFactory scopes
) : INotificationRealtimePublisher
{
    public async Task NotifyUserAsync(
        string userId,
        NotificationView notification,
        CancellationToken ct
    )
    {
        if (!NotificationHub.Connections.TryGetValue(userId, out var userConns) || userConns.IsEmpty)
            return;

        string? currentVersion;
        using (var scope = scopes.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DepiDbContext>();
            var state = await db.Users
                .AsNoTracking()
                .Where(u => u.Id == userId && u.IsActive)
                .Select(u => u.SecurityStamp)
                .SingleOrDefaultAsync(ct);
            currentVersion = state != null ? SessionValidation.Version(state) : null;
        }

        var validIds = new List<string>();
        foreach (var (connId, entry) in userConns.ToArray())
        {
            if (
                currentVersion == null
                || !string.Equals(entry.VersionClaim, currentVersion, StringComparison.Ordinal)
            )
            {
                if (userConns.TryRemove(connId, out var removed))
                {
                    try { removed.Context.Abort(); } catch { }
                }
            }
            else
            {
                validIds.Add(connId);
            }
        }

        if (userConns.IsEmpty)
            NotificationHub.Connections.TryRemove(userId, out _);

        if (validIds.Count > 0)
            await hub.Clients.Clients(validIds).SendAsync("NotificationReceived", notification, ct);
    }

    public void RevokeUser(string userId)
    {
        if (!NotificationHub.Connections.TryRemove(userId, out var userConns))
            return;
        foreach (var (_, entry) in userConns)
        {
            try { entry.Context.Abort(); } catch { }
        }
    }
}
