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
    internal static readonly ConcurrentDictionary<string, HubCallerContext> Connections = new();

    public override Task OnConnectedAsync()
    {
        Connections[Context.ConnectionId] = Context;
        return base.OnConnectedAsync();
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        Connections.TryRemove(Context.ConnectionId, out _);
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
        var connections = NotificationHub.Connections.Where(pair => pair.Value.UserIdentifier == userId).ToArray();
        if (connections.Length == 0) return;

        SessionValidation.AccountState? account;
        using (var scope = scopes.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DepiDbContext>();
            account = await SessionValidation.CurrentAsync(db, userId, ct);
        }

        var validIds = new List<string>();
        foreach (var (connId, entry) in connections)
        {
            if (
                entry.User is not { } principal || account?.Allows(principal) != true
            )
            {
                if (NotificationHub.Connections.TryRemove(connId, out var removed))
                {
                    removed.Abort();
                }
            }
            else
            {
                validIds.Add(connId);
            }
        }

        if (validIds.Count > 0)
            await hub.Clients.Clients(validIds).SendAsync("NotificationReceived", notification, ct);
    }

    public void RevokeUser(string userId)
    {
        foreach (var (id, connection) in NotificationHub.Connections)
            if (connection.UserIdentifier == userId && NotificationHub.Connections.TryRemove(id, out var removed))
                removed.Abort();
    }
}
