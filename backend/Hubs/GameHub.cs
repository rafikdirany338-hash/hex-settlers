using System.Security.Claims;
using HexSettlers.Api.Data;
using HexSettlers.Api.Game;
using HexSettlers.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace HexSettlers.Api.Hubs;

[Authorize]
public class GameHub(GameManager gm, IServiceScopeFactory scopeFactory, IPiiCryptoService crypto) : Hub
{
    private const string GuestRestrictedMessage = "Create a free account to use friends, multiplayer, and account settings.";
    private int CurrentUserId => int.Parse(Context.User!.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private string CurrentUsername => Context.User!.FindFirstValue(ClaimTypes.Name)!;
    private bool IsGuest => string.Equals(Context.User?.FindFirstValue("guest"), "1", StringComparison.Ordinal);

    private async Task NotifyFriendsPresenceAsync(int userId, bool online)
    {
        List<int> friendIds;
        using (var scope = scopeFactory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            friendIds = await db.Friendships
                .Where(f => f.Status == FriendshipStatus.Accepted && (f.RequesterId == userId || f.AddresseeId == userId))
                .Select(f => f.RequesterId == userId ? f.AddresseeId : f.RequesterId)
                .ToListAsync();
        }

        foreach (var fid in friendIds)
        {
            if (gm.IsOnline(fid))
                await gm.NotifyUserAsync(fid, "PresenceChanged", new { userId, online });
        }
    }

    public override async Task OnConnectedAsync()
    {
        var tokenStamp = Context.User?.FindFirstValue("sst") ?? "";
        using (var scope = scopeFactory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = await db.Users.FindAsync(CurrentUserId);
            if (user == null ||
                string.IsNullOrEmpty(tokenStamp) ||
                !string.Equals(tokenStamp, user.SecurityStamp, StringComparison.Ordinal))
            {
                Context.Abort();
                return;
            }
        }

        gm.TrackConnection(CurrentUserId, Context.ConnectionId, tokenStamp, () => Context.Abort());
        await base.OnConnectedAsync();
        if (!IsGuest)
            await NotifyFriendsPresenceAsync(CurrentUserId, true);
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
        if (!IsGuest && !gm.IsOnline(CurrentUserId))
            await NotifyFriendsPresenceAsync(CurrentUserId, false);
        await base.OnDisconnectedAsync(exception);
    }

    public async Task CreateLobby(int maxPlayers, bool isPrivate, string? name)
    {
        if (IsGuest && !isPrivate)
        {
            await Clients.Caller.SendAsync("Error", GuestRestrictedMessage);
            return;
        }
        if (!gm.CheckUserRateLimit(CurrentUserId, "lobby", 10, TimeSpan.FromSeconds(60)))
        {
            await Clients.Caller.SendAsync("Error", "Too many lobby actions. Please wait a moment.");
            return;
        }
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
        if (IsGuest)
        {
            await Clients.Caller.SendAsync("Error", GuestRestrictedMessage);
            return;
        }
        if (!gm.CheckUserRateLimit(CurrentUserId, "lobby", 10, TimeSpan.FromSeconds(60)))
        {
            await Clients.Caller.SendAsync("Error", "Too many lobby actions. Please wait a moment.");
            return;
        }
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
        if (IsGuest)
        {
            await Clients.Caller.SendAsync("Error", GuestRestrictedMessage);
            return;
        }
        if (!gm.CheckUserRateLimit(CurrentUserId, "invite", 6, TimeSpan.FromSeconds(60)))
        {
            await Clients.Caller.SendAsync("Error", "Slow down — too many invites sent.");
            return;
        }
        if (friendUserId == CurrentUserId)
            return;
        if (!gm.IsUserInLobby(lobbyId, CurrentUserId, out var room) || room == null)
        {
            await Clients.Caller.SendAsync("Error", "You can only invite friends to your current table.");
            return;
        }

        bool isFriend;
        using (var scope = scopeFactory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            isFriend = await db.Friendships.AnyAsync(f =>
                f.Status == FriendshipStatus.Accepted &&
                ((f.RequesterId == CurrentUserId && f.AddresseeId == friendUserId) ||
                 (f.RequesterId == friendUserId && f.AddresseeId == CurrentUserId)));
        }
        if (!isFriend)
        {
            await Clients.Caller.SendAsync("Error", "You can only invite accepted friends.");
            return;
        }

        await gm.NotifyUserAsync(friendUserId, "GameInvite", new
        {
            lobbyId = room.LobbyId,
            fromUsername = CurrentUsername,
            lobbyName = room.Name,
            maxPlayers = room.MaxPlayers
        });
    }

    public async Task EnsurePartyAndInvite(int friendUserId)
    {
        if (IsGuest)
        {
            await Clients.Caller.SendAsync("Error", GuestRestrictedMessage);
            return;
        }
        if (!gm.CheckUserRateLimit(CurrentUserId, "invite", 6, TimeSpan.FromSeconds(60)))
        {
            await Clients.Caller.SendAsync("Error", "Slow down — too many invites sent.");
            return;
        }
        if (friendUserId == CurrentUserId)
            return;

        string friendUsername;
        using (var scope = scopeFactory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            bool isFriend = await db.Friendships.AnyAsync(f =>
                f.Status == FriendshipStatus.Accepted &&
                ((f.RequesterId == CurrentUserId && f.AddresseeId == friendUserId) ||
                 (f.RequesterId == friendUserId && f.AddresseeId == CurrentUserId)));
            if (!isFriend)
            {
                await Clients.Caller.SendAsync("Error", "You can only invite accepted friends.");
                return;
            }

            var friendUser = await db.Users.FindAsync(friendUserId);
            if (friendUser == null)
            {
                await Clients.Caller.SendAsync("Error", "Friend not found.");
                return;
            }
            friendUsername = crypto.Decrypt(friendUser.Username);
        }

        var (ok, err, room, created) = gm.EnsurePartyForUser(CurrentUserId, CurrentUsername);
        if (!ok || room == null)
        {
            await Clients.Caller.SendAsync("Error", err ?? "Could not create party.");
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, $"lobby:{room.LobbyId}");

        var (recOk, recErr, updatedRoom) = gm.RecordPendingInvite(room.LobbyId, friendUserId, friendUsername);
        if (!recOk || updatedRoom == null)
        {
            await Clients.Caller.SendAsync("Error", recErr ?? "Could not invite friend.");
            if (created)
                await Clients.Caller.SendAsync("LobbyUpdated", room);
            return;
        }

        await Clients.Group($"lobby:{updatedRoom.LobbyId}").SendAsync("LobbyUpdated", updatedRoom);
        if (created)
            await Clients.All.SendAsync("LobbiesUpdated", gm.GetPublicLobbies());

        await gm.NotifyUserAsync(friendUserId, "GameInvite", new
        {
            lobbyId = updatedRoom.LobbyId,
            fromUsername = CurrentUsername,
            lobbyName = updatedRoom.Name,
            maxPlayers = updatedRoom.MaxPlayers
        });
    }

    public async Task CancelPartyInvite(string lobbyId, int targetUserId)
    {
        var (ok, room) = gm.CancelPendingInvite(lobbyId, CurrentUserId, targetUserId);
        if (ok && room != null)
            await Clients.Group($"lobby:{room.LobbyId}").SendAsync("LobbyUpdated", room);
    }

    public async Task EnsurePartyAndAddBot(BotDifficulty difficulty)
    {
        if (!gm.CheckUserRateLimit(CurrentUserId, "lobby", 10, TimeSpan.FromSeconds(60)))
        {
            await Clients.Caller.SendAsync("Error", "Too many lobby actions. Please wait a moment.");
            return;
        }

        var (ok, err, room, _) = gm.EnsurePartyForUser(CurrentUserId, CurrentUsername);
        if (!ok || room == null)
        {
            await Clients.Caller.SendAsync("Error", err ?? "Could not create party.");
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, $"lobby:{room.LobbyId}");
        var (bOk, bErr, updated) = gm.AddBot(room.LobbyId, CurrentUserId, difficulty);
        if (!bOk || updated == null)
        {
            await Clients.Caller.SendAsync("Error", bErr ?? "Could not add bot.");
            return;
        }

        await Clients.Group($"lobby:{updated.LobbyId}").SendAsync("LobbyUpdated", updated);
        await Clients.All.SendAsync("LobbiesUpdated", gm.GetPublicLobbies());
    }

    public async Task SelectAvatar(string avatarId)
    {
        var (ok, err, room) = gm.SetUserAvatar(CurrentUserId, avatarId);
        if (!ok)
        {
            await Clients.Caller.SendAsync("Error", err ?? "Could not change character.");
            return;
        }
        if (room != null)
            await Clients.Group($"lobby:{room.LobbyId}").SendAsync("LobbyUpdated", room);
    }

    public async Task UpdateLobbySettings(string lobbyId, int maxPlayers, bool isPrivate, string? name)
    {
        if (IsGuest && !isPrivate)
        {
            await Clients.Caller.SendAsync("Error", GuestRestrictedMessage);
            return;
        }
        if (!gm.CheckUserRateLimit(CurrentUserId, "lobby", 10, TimeSpan.FromSeconds(60)))
        {
            await Clients.Caller.SendAsync("Error", "Too many lobby actions. Please wait a moment.");
            return;
        }

        var (ok, err, room) = gm.UpdateLobbySettings(lobbyId, CurrentUserId, maxPlayers, isPrivate, name);
        if (!ok || room == null)
        {
            await Clients.Caller.SendAsync("Error", err ?? "Could not update table settings.");
            return;
        }

        await Clients.Group($"lobby:{room.LobbyId}").SendAsync("LobbyUpdated", room);
        await Clients.All.SendAsync("LobbiesUpdated", gm.GetPublicLobbies());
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
        if (IsGuest)
        {
            await Clients.Caller.SendAsync("Error", GuestRestrictedMessage);
            return;
        }
        var (ok, err, matched, _, queueSize) = await gm.JoinMatchmakingAsync(playerCount, CurrentUserId, CurrentUsername);
        if (!ok) { await Clients.Caller.SendAsync("Error", err); return; }
        await Clients.Caller.SendAsync("QueueStatus", new { inQueue = !matched, playerCount, queueSize });
    }

    public async Task StartQuickBotMatch()
    {
        if (!gm.CheckUserRateLimit(CurrentUserId, "lobby", 10, TimeSpan.FromSeconds(60)))
        {
            await Clients.Caller.SendAsync("Error", "Too many lobby actions. Please wait a moment.");
            return;
        }

        var (ok, err, _, leftLobbyId, oldRoom) = await gm.LaunchQuickSoloBotGameAsync(CurrentUserId, CurrentUsername);
        if (!ok)
        {
            await Clients.Caller.SendAsync("Error", err ?? "Could not start bot match.");
            return;
        }

        if (leftLobbyId != null)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"lobby:{leftLobbyId}");
            if (oldRoom != null)
                await Clients.Group($"lobby:{leftLobbyId}").SendAsync("LobbyUpdated", oldRoom);
            await Clients.Caller.SendAsync("LobbyUpdated", (object?)null);
            await Clients.All.SendAsync("LobbiesUpdated", gm.GetPublicLobbies());
        }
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
        if (!gm.CheckUserRateLimit(CurrentUserId, "chat", 5, TimeSpan.FromSeconds(5)))
        {
            await Clients.Caller.SendAsync("Error", "You are sending messages too quickly.");
            return;
        }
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