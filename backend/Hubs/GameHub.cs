using System.Security.Claims;
using HexSettlers.Api.Data;
using HexSettlers.Api.Game;
using HexSettlers.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace HexSettlers.Api.Hubs;

[Authorize]
public class GameHub(GameManager gm, IServiceScopeFactory scopeFactory) : Hub
{
    private int CurrentUserId => int.Parse(Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private string CurrentUsername => Context.User!.FindFirstValue(ClaimTypes.Name)!;

    public override async Task OnConnectedAsync()
    {
        using (var scope = scopeFactory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.FindAsync(CurrentUserId);
            var tokenStamp = Context.User?.FindFirstValue("sst");
            if (user == null ||
                (!string.IsNullOrEmpty(tokenStamp) && !string.Equals(tokenStamp, user.SecurityStamp, StringComparison.Ordinal)))
            {
                Context.Abort();
                return;
            }
        }

        gm.TrackConnection(CurrentUserId, Context.ConnectionId);
        await base.OnConnectedAsync();
        await Clients.Others.SendAsync("PresenceChanged", new { userId = CurrentUserId, online = true });
        if (gm.UserActiveGame.TryGetValue(CurrentUserId, out var gId))
        {
            var view = gm.GetViewForUser(gId, CurrentUserId);
            if (view != null) await Clients.Caller.SendAsync("GameStateUpdated", view);
        }
        else
        {
            var room = gm.GetLobbyForUser(CurrentUserId);
            if (room != null)
            {
                await Groups.AddToGroupAsync(Context.ConnectionId, $"lobby:{room.LobbyId}");
                await Clients.Caller.SendAsync("LobbyUpdated", room);
            }
        }
        await Clients.Caller.SendAsync("LobbiesUpdated", gm.GetPublicLobbies());
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        gm.RemoveConnection(CurrentUserId, Context.ConnectionId);
        gm.LeaveMatchmaking(CurrentUserId);
        if (!gm.IsOnline(CurrentUserId))
            await Clients.Others.SendAsync("PresenceChanged", new { userId = CurrentUserId, online = false });
        await base.OnDisconnectedAsync(exception);
    }

    public async Task CreateLobby(int maxPlayers, bool isPrivate, string? name)
    {
        var (ok, err, room, leftLobbyId, oldRoom) = gm.CreateLobby(CurrentUserId, CurrentUsername, maxPlayers, isPrivate, name);
        if (!ok || room == null) { await Clients.Caller.SendAsync("Error", err); return; }
        if (leftLobbyId != null)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"lobby:{leftLobbyId}");
            if (oldRoom != null)
                await Clients.Group($"lobby:{leftLobbyId}").SendAsync("LobbyUpdated", oldRoom);
        }
        await Groups.AddToGroupAsync(Context.ConnectionId, $"lobby:{room.LobbyId}");
        await Clients.Caller.SendAsync("LobbyUpdated", room);
        await Clients.All.SendAsync("LobbiesUpdated", gm.GetPublicLobbies());
    }

    public async Task JoinLobby(string lobbyId)
    {
        var (ok, err, room, leftLobbyId, oldRoom) = gm.JoinLobby(lobbyId, CurrentUserId, CurrentUsername);
        if (!ok || room == null) { await Clients.Caller.SendAsync("Error", err); return; }
        if (leftLobbyId != null)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"lobby:{leftLobbyId}");
            if (oldRoom != null)
                await Clients.Group($"lobby:{leftLobbyId}").SendAsync("LobbyUpdated", oldRoom);
        }
        await Groups.AddToGroupAsync(Context.ConnectionId, $"lobby:{room.LobbyId}");
        await Clients.Group($"lobby:{room.LobbyId}").SendAsync("LobbyUpdated", room);
        await Clients.All.SendAsync("LobbiesUpdated", gm.GetPublicLobbies());
    }

    public async Task AddBot(string lobbyId, BotDifficulty difficulty)
    {
        var (ok, err, room) = gm.AddBot(lobbyId, CurrentUserId, difficulty);
        if (!ok || room == null) { await Clients.Caller.SendAsync("Error", err); return; }
        await Clients.Group($"lobby:{room.LobbyId}").SendAsync("LobbyUpdated", room);
        await Clients.All.SendAsync("LobbiesUpdated", gm.GetPublicLobbies());
    }

    public async Task RemoveSlot(string lobbyId, int slotIndex)
    {
        var (ok, room, removedUserId) = gm.RemoveSlot(lobbyId, CurrentUserId, slotIndex);
        if (ok && room != null)
        {
            if (removedUserId != null)
            {
                await gm.NotifyUserAsync(removedUserId.Value, "LobbyUpdated", null);
                await gm.NotifyUserAsync(removedUserId.Value, "Error", "You were removed from the table.");
            }
            await Clients.Group($"lobby:{room.LobbyId}").SendAsync("LobbyUpdated", room);
            await Clients.All.SendAsync("LobbiesUpdated", gm.GetPublicLobbies());
        }
    }

    public async Task LeaveLobby(string lobbyId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"lobby:{lobbyId}");
        var (closed, room) = gm.LeaveLobby(lobbyId, CurrentUserId);
        if (!closed && room != null)
            await Clients.Group($"lobby:{lobbyId}").SendAsync("LobbyUpdated", room);
        await Clients.Caller.SendAsync("LobbyUpdated", (object?)null);
        await Clients.All.SendAsync("LobbiesUpdated", gm.GetPublicLobbies());
    }

    public async Task InviteFriend(string lobbyId, int friendUserId)
    {
        if (!gm.Lobbies.TryGetValue(lobbyId, out var room)) return;
        await gm.NotifyUserAsync(friendUserId, "GameInvite", new
        {
            lobbyId = room.LobbyId,
            fromUsername = CurrentUsername,
            lobbyName = room.Name,
            maxPlayers = room.MaxPlayers
        });
    }

    public async Task StartLobby(string lobbyId)
    {
        var (ok, err, _) = await gm.StartLobbyAsync(lobbyId, CurrentUserId);
        if (!ok) { await Clients.Caller.SendAsync("Error", err); return; }
        await Clients.Group($"lobby:{lobbyId}").SendAsync("LobbyUpdated", (object?)null);
        await Clients.All.SendAsync("LobbiesUpdated", gm.GetPublicLobbies());
    }

    public async Task JoinMatchmaking(int playerCount)
    {
        var (ok, err, matched, _, queueSize) = await gm.JoinMatchmakingAsync(playerCount, CurrentUserId, CurrentUsername);
        if (!ok) { await Clients.Caller.SendAsync("Error", err); return; }
        await Clients.Caller.SendAsync("QueueStatus", new { inQueue = !matched, playerCount, queueSize });
    }

    public async Task LeaveMatchmaking()
    {
        gm.LeaveMatchmaking(CurrentUserId);
        await Clients.Caller.SendAsync("QueueStatus", new { inQueue = false, playerCount = 0, queueSize = 0 });
    }

    public async Task PerformAction(string gameId, GameActionRequest request)
    {
        var res = await gm.PerformActionAsync(gameId, CurrentUserId, request);
        if (!res.Ok)
            await Clients.Caller.SendAsync("Error", res.Error ?? "Action rejected.");
    }

    public async Task SendChat(string gameId, string message)
    {
        if (string.IsNullOrWhiteSpace(message) || message.Length > 300) return;
        if (!gm.Games.TryGetValue(gameId, out var session)) return;
        List<int> recipients;
        lock (session.SyncRoot)
        {
            if (!session.State.Players.Any(p => p.UserId == CurrentUserId)) return;
            recipients = session.State.Players.Where(p => p.UserId != null).Select(p => p.UserId!.Value).ToList();
        }
        foreach (var uid in recipients)
            await gm.NotifyUserAsync(uid, "ChatMessage", new { gameId, from = CurrentUsername, text = message.Trim(), ts = DateTime.UtcNow });
    }

    public async Task LeaveActiveGame(string gameId)
    {
        await gm.LeaveActiveGameAsync(gameId, CurrentUserId);
        await Clients.Caller.SendAsync("GameStateUpdated", (object?)null);
    }

    public async Task RematchGame(string gameId)
    {
        var (ok, err, startedGame, room, inviteIds) = await gm.RematchAsync(gameId, CurrentUserId, CurrentUsername);
        if (!ok)
        {
            await Clients.Caller.SendAsync("Error", err ?? "Unable to start rematch.");
            return;
        }
        if (startedGame) return; // GameStateUpdated was already broadcast to the caller

        if (room != null)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"lobby:{room.LobbyId}");
            await Clients.Caller.SendAsync("GameStateUpdated", (object?)null);
            await Clients.Group($"lobby:{room.LobbyId}").SendAsync("LobbyUpdated", room);
            foreach (var uid in inviteIds)
            {
                await gm.NotifyUserAsync(uid, "GameInvite", new
                {
                    lobbyId = room.LobbyId,
                    fromUsername = CurrentUsername,
                    lobbyName = room.Name,
                    maxPlayers = room.MaxPlayers
                });
            }
        }
    }
}