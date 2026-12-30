using System.Collections.Concurrent;
using HexSettlers.Api.Data;
using HexSettlers.Api.Game;
using HexSettlers.Api.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace HexSettlers.Api.Services;

public class LobbySlot
{
    public int? UserId { get; set; }
    public string Name { get; set; } = "";
    public string AvatarId { get; set; } = "captain";
    public bool IsBot { get; set; }
    public BotDifficulty BotDifficulty { get; set; } = BotDifficulty.Medium;
}

public class PendingInvite
{
    public int UserId { get; set; }
    public string Username { get; set; } = "";
    public DateTime InvitedAtUtc { get; set; } = DateTime.UtcNow;
}

public class LobbyRoom
{
    public string LobbyId { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = "";
    public int HostUserId { get; set; }
    public int MaxPlayers { get; set; } = 4;
    public bool IsPrivate { get; set; }
    public List<LobbySlot> Slots { get; set; } = [];
    public List<PendingInvite> PendingInvites { get; set; } = [];
}

public class GameSession
{
    public object SyncRoot { get; } = new();
    public GameState State { get; set; } = null!;
    public bool BotLoopRunning { get; set; }
    public bool TurnTimerRunning { get; set; }
    public bool MatchRecorded { get; set; }
    public List<LobbySlot> InitialRoster { get; set; } = [];
    public Dictionary<int, int> ConsecutiveTimeouts { get; } = new();
    public DateTime? BotOfferWaitUntilUtc { get; set; }
}

public class GameManager(
    IHubContext<GameHub> hubContext,
    IServiceScopeFactory scopeFactory,
    IPiiCryptoService crypto,
    ILogger<GameManager> logger)
{
    public ConcurrentDictionary<int, ConcurrentDictionary<string, (string SecurityStamp, Action Abort)>> OnlineUsers { get; } = new();
    public ConcurrentDictionary<string, LobbyRoom> Lobbies { get; } = new();
    public ConcurrentDictionary<string, GameSession> Games { get; } = new();
    public ConcurrentDictionary<int, string> UserActiveGame { get; } = new();

    private const int TurnTimeoutSeconds = 75;
    private const int MaxLobbyNameLength = 40;
    public static readonly string[] AvailableAvatars = ["captain", "merchant", "navigator", "artisan"];
    public static readonly string[] AvailableFinishes = ["painted", "wood", "bronze", "ivory"];
    public static readonly string[] AvailableCloaks = ["seat", "crimson", "cobalt", "emerald", "ochre", "plum", "obsidian"];
    public static readonly string[] AvailableHats = ["default", "tricorn", "beret", "crown", "hood", "none"];
    public static readonly string[] AvailableProps = ["default", "staff", "lantern", "banner", "shield", "none"];
    public static readonly string[] AvailableTones = ["auto", "fair", "warm", "tan", "deep"];
    public static readonly string[] AvailableHairColors = ["auto", "raven", "chestnut", "auburn", "golden", "silver", "indigo"];
    private readonly ConcurrentDictionary<int, string> _userAvatars = new();
    private readonly ConcurrentDictionary<int, byte> _launchingQuickMatches = new();
    private readonly ConcurrentDictionary<string, List<LobbySlot>> _finishedRosters = new();
    private readonly ConcurrentDictionary<string, string> _rematchLobbies = new();
    private readonly ConcurrentDictionary<(int UserId, string Bucket), Queue<DateTime>> _userRateLimits = new();

    private readonly object _queueLock = new();
    private readonly Dictionary<int, List<(int UserId, string Username)>> _queues = new()
    {
        [2] = [],
        [3] = [],
        [4] = []
    };

    public void TrackConnection(int userId, string connId, string securityStamp, Action abort)
    {
        var map = OnlineUsers.GetOrAdd(userId, _ => new ConcurrentDictionary<string, (string, Action)>());
        map[connId] = (securityStamp, abort);
    }

    public void RemoveConnection(int userId, string connId)
    {
        if (OnlineUsers.TryGetValue(userId, out var map))
        {
            map.TryRemove(connId, out _);
            if (map.IsEmpty)
                OnlineUsers.TryRemove(userId, out _);
        }
    }

    public void RevokeStaleSessions(int userId, string activeSecurityStamp)
    {
        if (!OnlineUsers.TryGetValue(userId, out var map))
            return;

        foreach (var kv in map)
        {
            if (!string.Equals(kv.Value.SecurityStamp, activeSecurityStamp, StringComparison.Ordinal))
            {
                if (map.TryRemove(kv.Key, out var removed))
                {
                    try { removed.Abort(); } catch { /* ignore closed connection */ }
                }
            }
        }

        if (map.IsEmpty)
            OnlineUsers.TryRemove(userId, out _);
    }

    public bool CheckUserRateLimit(int userId, string bucket, int limit, TimeSpan window)
    {
        var now = DateTime.UtcNow;
        var cutoff = now - window;
        var key = (userId, bucket);

        if (_userRateLimits.Count > 5_000)
        {
            foreach (var kv in _userRateLimits)
            {
                lock (kv.Value)
                {
                    while (kv.Value.Count > 0 && kv.Value.Peek() <= cutoff)
                        kv.Value.Dequeue();
                    if (kv.Value.Count == 0)
                        _userRateLimits.TryRemove(kv.Key, out _);
                }
            }
        }

        var queue = _userRateLimits.GetOrAdd(key, _ => new Queue<DateTime>());
        lock (queue)
        {
            while (queue.Count > 0 && queue.Peek() <= cutoff)
                queue.Dequeue();
            if (queue.Count >= limit)
                return false;
            queue.Enqueue(now);
            return true;
        }
    }

    public bool IsOnline(int userId) =>
        OnlineUsers.TryGetValue(userId, out var map) && !map.IsEmpty;

    public bool IsUserInLobby(string lobbyId, int userId, out LobbyRoom? snapshot)
    {
        snapshot = null;
        if (!Lobbies.TryGetValue(lobbyId, out var room))
            return false;
        lock (room)
        {
            if (!room.Slots.Any(s => s.UserId == userId))
                return false;
            snapshot = CloneLobby(room);
            return true;
        }
    }

    private static string SanitizeLobbyName(string? rawName, string fallback)
    {
        if (string.IsNullOrWhiteSpace(rawName))
            return fallback;
        var cleaned = new string(rawName.Where(c => !char.IsControl(c)).ToArray()).Trim();
        if (cleaned.Length == 0)
            return fallback;
        return cleaned.Length > MaxLobbyNameLength ? cleaned[..MaxLobbyNameLength].TrimEnd() : cleaned;
    }

    public async Task NotifyUserAsync(int userId, string method, object? payload)
    {
        await hubContext.Clients.User(userId.ToString()).SendAsync(method, payload);
    }

    private static LobbyRoom CloneLobby(LobbyRoom r)
    {
        var cutoff = DateTime.UtcNow.AddMinutes(-3);
        r.PendingInvites.RemoveAll(p => p.InvitedAtUtc < cutoff);
        return new()
        {
            LobbyId = r.LobbyId,
            Name = r.Name,
            HostUserId = r.HostUserId,
            MaxPlayers = r.MaxPlayers,
            IsPrivate = r.IsPrivate,
            Slots = r.Slots.Select(s => new LobbySlot
            {
                UserId = s.UserId,
                Name = s.Name,
                AvatarId = s.AvatarId,
                IsBot = s.IsBot,
                BotDifficulty = s.BotDifficulty
            }).ToList(),
            PendingInvites = r.PendingInvites.Select(p => new PendingInvite
            {
                UserId = p.UserId,
                Username = p.Username,
                InvitedAtUtc = p.InvitedAtUtc
            }).ToList()
        };
    }

    public bool HasActiveGame(int userId) =>
        UserActiveGame.TryGetValue(userId, out var gid) && Games.ContainsKey(gid);

    public List<LobbyRoom> GetPublicLobbies() =>
        Lobbies.Values
            .Select(l => { lock (l) return l.IsPrivate ? null : CloneLobby(l); })
            .Where(l => l != null)
            .Cast<LobbyRoom>()
            .ToList();

    public LobbyRoom? GetLobbyForUser(int userId)
    {
        foreach (var l in Lobbies.Values)
        {
            lock (l)
            {
                if (l.Slots.Any(s => s.UserId == userId))
                    return CloneLobby(l);
            }
        }
        return null;
    }

    public LobbyRoom? UpdateLobbyUsername(int userId, string newUsername)
    {
        foreach (var l in Lobbies.Values)
        {
            lock (l)
            {
                var slot = l.Slots.FirstOrDefault(s => s.UserId == userId);
                if (slot == null) continue;
                var oldName = slot.Name;
                slot.Name = newUsername;
                if (l.HostUserId == userId && l.Name == $"{oldName}'s Table")
                    l.Name = $"{newUsername}'s Table";
                return CloneLobby(l);
            }
        }
        return null;
    }

    public static string GetBaseAvatar(string? avatarId)
    {
        if (string.IsNullOrWhiteSpace(avatarId)) return "captain";
        var trimmed = avatarId.Trim().ToLowerInvariant();
        int colon = trimmed.IndexOf(':');
        var basePart = colon >= 0 ? trimmed[..colon] : trimmed;
        return AvailableAvatars.Contains(basePart, StringComparer.OrdinalIgnoreCase) ? basePart : "captain";
    }

    public static bool TryNormalizeAvatarId(string? raw, out string normalized, out string baseAvatar)
    {
        normalized = "captain";
        baseAvatar = "captain";
        if (string.IsNullOrWhiteSpace(raw)) return false;

        var trimmed = raw.Trim().ToLowerInvariant();
        if (trimmed.Length > 80) return false;

        if (!trimmed.Contains(':'))
        {
            if (!AvailableAvatars.Contains(trimmed, StringComparer.OrdinalIgnoreCase))
                return false;
            normalized = trimmed;
            baseAvatar = trimmed;
            return true;
        }

        var parts = trimmed.Split(':');
        if (parts.Length is not (6 or 7)) return false;

        var pBase = parts[0];
        var pFinish = parts[1];
        var pCloak = parts[2];
        var pHat = parts[3];
        var pProp = parts[4];
        var pTone = parts[5];
        var pHair = parts.Length == 7 ? parts[6] : "auto";

        if (!AvailableAvatars.Contains(pBase, StringComparer.OrdinalIgnoreCase) ||
            !AvailableFinishes.Contains(pFinish, StringComparer.OrdinalIgnoreCase) ||
            !AvailableCloaks.Contains(pCloak, StringComparer.OrdinalIgnoreCase) ||
            !AvailableHats.Contains(pHat, StringComparer.OrdinalIgnoreCase) ||
            !AvailableProps.Contains(pProp, StringComparer.OrdinalIgnoreCase) ||
            !AvailableTones.Contains(pTone, StringComparer.OrdinalIgnoreCase) ||
            !AvailableHairColors.Contains(pHair, StringComparer.OrdinalIgnoreCase))
        {
            return false;
        }

        baseAvatar = pBase;
        if (pFinish == "painted" && pCloak == "seat" && pHat == "default" && pProp == "default" && pTone == "auto" && pHair == "auto")
            normalized = pBase;
        else if (pHair == "auto")
            normalized = $"{pBase}:{pFinish}:{pCloak}:{pHat}:{pProp}:{pTone}";
        else
            normalized = $"{pBase}:{pFinish}:{pCloak}:{pHat}:{pProp}:{pTone}:{pHair}";

        return true;
    }

    private string PickAvailableAvatar(IEnumerable<LobbySlot> existingSlots, string? preferred)
    {
        var takenBases = existingSlots
            .Where(s => !s.IsBot && !string.IsNullOrWhiteSpace(s.AvatarId))
            .Select(s => GetBaseAvatar(s.AvatarId))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (TryNormalizeAvatarId(preferred, out var norm, out var prefBase))
        {
            if (!takenBases.Contains(prefBase))
                return norm;

            var freeBase = AvailableAvatars.FirstOrDefault(a => !takenBases.Contains(a)) ?? "captain";
            int colon = norm.IndexOf(':');
            return colon >= 0 ? freeBase + norm[colon..] : freeBase;
        }

        return AvailableAvatars.FirstOrDefault(a => !takenBases.Contains(a)) ?? "captain";
    }

    public (bool Ok, string? Error, LobbyRoom? Room) SetUserAvatar(int userId, string avatarId)
    {
        if (!TryNormalizeAvatarId(avatarId, out var normalized, out var baseAvatar))
            return (false, "Invalid character selection.", null);

        foreach (var l in Lobbies.Values)
        {
            lock (l)
            {
                var mySlot = l.Slots.FirstOrDefault(s => s.UserId == userId);
                if (mySlot == null) continue;
                bool takenByOther = l.Slots.Any(s => !s.IsBot && s.UserId != userId &&
                    string.Equals(GetBaseAvatar(s.AvatarId), baseAvatar, StringComparison.OrdinalIgnoreCase));
                if (takenByOther)
                    return (false, "That character is already taken by another player in your party.", null);

                mySlot.AvatarId = normalized;
                _userAvatars[userId] = normalized;
                return (true, null, CloneLobby(l));
            }
        }

        _userAvatars[userId] = normalized;
        return (true, null, null);
    }

    public (bool Ok, string? Error, LobbyRoom? Room, string? LeftLobbyId, LobbyRoom? OldRoom) CreateLobby(
        int hostId, string hostName, int maxPlayers, bool isPrivate, string? name)
    {
        if (HasActiveGame(hostId))
            return (false, "You are already in an active game.", null, null, null);

        LeaveMatchmaking(hostId);

        string? leftLobbyId = null;
        LobbyRoom? oldRoom = null;
        var existing = GetLobbyForUser(hostId);
        if (existing != null)
        {
            leftLobbyId = existing.LobbyId;
            var (closed, oldSnap) = LeaveLobby(existing.LobbyId, hostId);
            oldRoom = closed ? null : oldSnap;
        }

        maxPlayers = Math.Clamp(maxPlayers, 2, 4);
        var hostAvatar = PickAvailableAvatar([], _userAvatars.GetValueOrDefault(hostId));
        var room = new LobbyRoom
        {
            HostUserId = hostId,
            MaxPlayers = maxPlayers,
            IsPrivate = isPrivate,
            Name = SanitizeLobbyName(name, $"{hostName}'s Table"),
            Slots = [new LobbySlot { UserId = hostId, Name = hostName, AvatarId = hostAvatar }]
        };
        Lobbies[room.LobbyId] = room;
        return (true, null, CloneLobby(room), leftLobbyId, oldRoom);
    }

    public (bool Ok, string? Error, LobbyRoom? Room, string? LeftLobbyId, LobbyRoom? OldRoom) JoinLobby(
        string lobbyId, int userId, string username)
    {
        if (HasActiveGame(userId))
            return (false, "You are already in an active game.", null, null, null);
        if (!Lobbies.TryGetValue(lobbyId, out var room))
            return (false, "Lobby not found.", null, null, null);

        LeaveMatchmaking(userId);

        string? leftLobbyId = null;
        LobbyRoom? oldRoom = null;
        var existing = GetLobbyForUser(userId);
        if (existing != null && existing.LobbyId != lobbyId)
        {
            leftLobbyId = existing.LobbyId;
            var (closed, oldSnap) = LeaveLobby(existing.LobbyId, userId);
            oldRoom = closed ? null : oldSnap;
        }

        lock (room)
        {
            room.PendingInvites.RemoveAll(p => p.UserId == userId);
            if (room.Slots.Any(s => s.UserId == userId)) return (true, null, CloneLobby(room), leftLobbyId, oldRoom);
            if (room.Slots.Count >= room.MaxPlayers) return (false, "Lobby is full.", null, leftLobbyId, oldRoom);
            var avatar = PickAvailableAvatar(room.Slots, _userAvatars.GetValueOrDefault(userId));
            room.Slots.Add(new LobbySlot { UserId = userId, Name = username, AvatarId = avatar });
            return (true, null, CloneLobby(room), leftLobbyId, oldRoom);
        }
    }

    public (bool Ok, string? Error, LobbyRoom? Room, bool Created) EnsurePartyForUser(int userId, string username)
    {
        var existing = GetLobbyForUser(userId);
        if (existing != null)
            return (true, null, existing, false);

        var (ok, err, created, _, _) = CreateLobby(userId, username, 4, isPrivate: true, $"{username}'s Party");
        return (ok, err, created, ok && created != null);
    }

    public (bool Ok, string? Error, LobbyRoom? Room) RecordPendingInvite(string lobbyId, int targetUserId, string targetUsername)
    {
        if (!Lobbies.TryGetValue(lobbyId, out var room))
            return (false, "Lobby not found.", null);
        lock (room)
        {
            if (room.Slots.Any(s => s.UserId == targetUserId))
                return (false, "That friend is already in your party.", CloneLobby(room));
            if (room.Slots.Count >= room.MaxPlayers)
                return (false, "Your party is already full.", CloneLobby(room));

            room.PendingInvites.RemoveAll(p => p.UserId == targetUserId);
            room.PendingInvites.Add(new PendingInvite
            {
                UserId = targetUserId,
                Username = targetUsername,
                InvitedAtUtc = DateTime.UtcNow
            });
            return (true, null, CloneLobby(room));
        }
    }

    public (bool Ok, LobbyRoom? Room) CancelPendingInvite(string lobbyId, int requesterId, int targetUserId)
    {
        if (!Lobbies.TryGetValue(lobbyId, out var room))
            return (false, null);
        lock (room)
        {
            if (room.HostUserId != requesterId)
                return (false, CloneLobby(room));
            room.PendingInvites.RemoveAll(p => p.UserId == targetUserId);
            return (true, CloneLobby(room));
        }
    }

    public (bool Ok, string? Error, LobbyRoom? Room) UpdateLobbySettings(
        string lobbyId, int requesterId, int maxPlayers, bool isPrivate, string? name)
    {
        if (!Lobbies.TryGetValue(lobbyId, out var room))
            return (false, "Lobby not found.", null);
        lock (room)
        {
            if (room.HostUserId != requesterId)
                return (false, "Only the host can change table settings.", CloneLobby(room));
            int minPlayers = Math.Max(2, room.Slots.Count);
            room.MaxPlayers = Math.Clamp(maxPlayers, minPlayers, 4);
            room.IsPrivate = isPrivate;
            room.Name = SanitizeLobbyName(name, room.Name);
            return (true, null, CloneLobby(room));
        }
    }

    public (bool Ok, string? Error, LobbyRoom? Room) AddBot(string lobbyId, int requesterId, BotDifficulty diff)
    {
        if (!Lobbies.TryGetValue(lobbyId, out var room)) return (false, "Lobby not found.", null);
        lock (room)
        {
            if (room.HostUserId != requesterId) return (false, "Only host can add bots.", null);
            if (room.Slots.Count >= room.MaxPlayers) return (false, "Lobby is full.", null);
            int idx = room.Slots.Count(s => s.IsBot) + 1;
            var tierLabel = diff switch
            {
                BotDifficulty.Easy => "Rookie",
                BotDifficulty.Medium => "Intermediate",
                BotDifficulty.Hard => "Expert",
                _ => diff.ToString()
            };
            room.Slots.Add(new LobbySlot
            {
                IsBot = true,
                BotDifficulty = diff,
                Name = $"Bot {idx} ({tierLabel})"
            });
            return (true, null, CloneLobby(room));
        }
    }

    public (bool Ok, LobbyRoom? Room, int? RemovedUserId) RemoveSlot(string lobbyId, int requesterId, int slotIndex)
    {
        if (!Lobbies.TryGetValue(lobbyId, out var room)) return (false, null, null);
        lock (room)
        {
            if (room.HostUserId != requesterId || slotIndex <= 0 || slotIndex >= room.Slots.Count)
                return (false, CloneLobby(room), null);
            var removed = room.Slots[slotIndex].UserId;
            room.Slots.RemoveAt(slotIndex);
            return (true, CloneLobby(room), removed);
        }
    }

    public (bool Closed, LobbyRoom? Room) LeaveLobby(string lobbyId, int userId)
    {
        if (!Lobbies.TryGetValue(lobbyId, out var room)) return (true, null);
        lock (room)
        {
            room.Slots.RemoveAll(s => s.UserId == userId);
            if (room.Slots.All(s => s.IsBot) || room.Slots.Count == 0)
            {
                Lobbies.TryRemove(lobbyId, out _);
                return (true, null);
            }
            if (room.HostUserId == userId)
                room.HostUserId = room.Slots.First(s => !s.IsBot).UserId!.Value;
            return (false, CloneLobby(room));
        }
    }

    public async Task<(bool Ok, string? Error, string? GameId)> StartLobbyAsync(string lobbyId, int requesterId)
    {
        if (!Lobbies.TryGetValue(lobbyId, out var room)) return (false, "Lobby not found.", null);
        List<LobbySlot> snapshot;
        lock (room)
        {
            if (room.HostUserId != requesterId) return (false, "Only host can start.", null);
            if (room.Slots.Count < 2) return (false, "Need at least 2 players (or bots).", null);
            snapshot = [.. room.Slots];
            Lobbies.TryRemove(lobbyId, out _);
        }

        string gameId = await LaunchGameAsync(snapshot);
        return (true, null, gameId);
    }

    public async Task<(bool Ok, string? Error, string? GameId, string? LeftLobbyId, LobbyRoom? OldRoom)> LaunchQuickSoloBotGameAsync(
        int userId, string username)
    {
        if (!_launchingQuickMatches.TryAdd(userId, 0))
            return (false, "You are already starting a match.", null, null, null);

        try
        {
            if (HasActiveGame(userId))
                return (false, "You are already in an active game.", null, null, null);

            LeaveMatchmaking(userId);

            string? leftLobbyId = null;
            LobbyRoom? oldRoom = null;
            var existing = GetLobbyForUser(userId);
            if (existing != null)
            {
                leftLobbyId = existing.LobbyId;
                var (closed, oldSnap) = LeaveLobby(existing.LobbyId, userId);
                oldRoom = closed ? null : oldSnap;
            }

            var avatar = PickAvailableAvatar([], _userAvatars.GetValueOrDefault(userId));
            var slots = new List<LobbySlot>
            {
                new() { UserId = userId, Name = username, AvatarId = avatar },
                new() { IsBot = true, BotDifficulty = BotDifficulty.Easy, Name = "Bot 1 (Rookie)" },
                new() { IsBot = true, BotDifficulty = BotDifficulty.Medium, Name = "Bot 2 (Intermediate)" },
                new() { IsBot = true, BotDifficulty = BotDifficulty.Medium, Name = "Bot 3 (Intermediate)" }
            };

            string gameId = await LaunchGameAsync(slots);
            return (true, null, gameId, leftLobbyId, oldRoom);
        }
        finally
        {
            _launchingQuickMatches.TryRemove(userId, out _);
        }
    }

    public async Task<(bool Ok, string? Error, bool Matched, string? GameId, int QueueSize)> JoinMatchmakingAsync(int playerCount, int userId, string username)
    {
        if (HasActiveGame(userId))
            return (false, "You are already in an active game.", false, null, 0);
        if (GetLobbyForUser(userId) != null)
            return (false, "Leave your current table before queuing.", false, null, 0);

        playerCount = Math.Clamp(playerCount, 2, 4);
        LeaveMatchmaking(userId);

        List<LobbySlot>? matchedSlots = null;
        int queueSize;
        lock (_queueLock)
        {
            var q = _queues[playerCount];
            q.Add((userId, username));
            queueSize = q.Count;
            if (q.Count >= playerCount)
            {
                matchedSlots = [];
                foreach (var x in q.Take(playerCount))
                {
                    var avatar = PickAvailableAvatar(matchedSlots, _userAvatars.GetValueOrDefault(x.UserId));
                    matchedSlots.Add(new LobbySlot { UserId = x.UserId, Name = x.Username, AvatarId = avatar });
                }
                q.RemoveRange(0, playerCount);
                queueSize = q.Count;
            }
        }

        if (matchedSlots != null)
        {
            string gameId = await LaunchGameAsync(matchedSlots);
            return (true, null, true, gameId, 0);
        }
        return (true, null, false, null, queueSize);
    }

    public void LeaveMatchmaking(int userId)
    {
        lock (_queueLock)
        {
            foreach (var q in _queues.Values)
                q.RemoveAll(x => x.UserId == userId);
        }
    }

    public async Task LeaveActiveGameAsync(string gameId, int userId)
    {
        UserActiveGame.TryRemove(userId, out _);
        if (!Games.TryGetValue(gameId, out var session)) return;

        bool removed = false;
        lock (session.SyncRoot)
        {
            var player = session.State.Players.FirstOrDefault(p => p.UserId == userId);
            if (player != null && session.State.Phase != GamePhase.GameOver)
            {
                var oldName = player.Name;
                player.IsBot = true;
                player.UserId = null;
                player.BotDifficulty = BotDifficulty.Medium;
                player.Name = $"{oldName} (Bot)";
                session.State.AddLog($"{oldName} left the match (Bot took over).");
            }

            if (!session.State.Players.Any(p => p.UserId != null && !p.IsBot))
            {
                session.State.Phase = GamePhase.GameOver;
                session.MatchRecorded = true;
                Games.TryRemove(gameId, out _);
                removed = true;
            }
        }

        if (!removed)
        {
            await BroadcastGameStateAsync(session);
            EnsureBotLoop(session);
        }
    }

    private async Task<string> LaunchGameAsync(List<LobbySlot> slots)
    {
        string gameId = Guid.NewGuid().ToString("N")[..10];
        var seats = slots.Select(s => (s.UserId, s.Name, s.IsBot, s.BotDifficulty)).ToList();
        var state = CatanEngine.CreateGame(gameId, seats, Random.Shared, rollForTurnOrder: true);
        for (int i = 0; i < slots.Count && i < state.Players.Count; i++)
            state.Players[i].AvatarId = slots[i].AvatarId;
        var session = new GameSession
        {
            State = state,
            InitialRoster = slots.Select(s => new LobbySlot
            {
                UserId = s.UserId,
                Name = s.Name,
                AvatarId = s.AvatarId,
                IsBot = s.IsBot,
                BotDifficulty = s.BotDifficulty
            }).ToList()
        };
        RefreshTurnDeadlineLocked(session.State);
        Games[gameId] = session;

        foreach (var p in state.Players.Where(p => p.UserId != null))
            UserActiveGame[p.UserId!.Value] = gameId;

        await BroadcastGameStateAsync(session);
        EnsureBotLoop(session);
        EnsureTurnTimer(session);
        return gameId;
    }

    private static void RefreshTurnDeadlineLocked(GameState s)
    {
        if (s.Phase == GamePhase.GameOver)
        {
            s.TurnDeadlineUtc = null;
            return;
        }
        bool waitingOnHuman =
            (s.Phase == GamePhase.SetupRollOrder && s.Players.Any(p => !p.IsBot && !s.OrderRolls.ContainsKey(p.Seat))) ||
            (s.Phase == GamePhase.Discard && s.PendingDiscardSeats.Any(st => !s.Players[st].IsBot)) ||
            (s.Phase != GamePhase.Discard && s.Phase != GamePhase.SetupRollOrder && !s.Players[s.CurrentSeat].IsBot);
        s.TurnDeadlineUtc = waitingOnHuman ? DateTime.UtcNow.AddSeconds(TurnTimeoutSeconds) : null;
    }

    private void EnsureTurnTimer(GameSession session)
    {
        lock (session.SyncRoot)
        {
            if (session.TurnTimerRunning || session.State.Phase == GamePhase.GameOver) return;
            session.TurnTimerRunning = true;
        }

        _ = Task.Run(async () =>
        {
            try
            {
                while (true)
                {
                    await Task.Delay(1000);
                    bool changed = false;
                    lock (session.SyncRoot)
                    {
                        if (session.State.Phase == GamePhase.GameOver || !Games.ContainsKey(session.State.GameId))
                        {
                            session.TurnTimerRunning = false;
                            break;
                        }
                        if (session.State.TurnDeadlineUtc == null || DateTime.UtcNow < session.State.TurnDeadlineUtc.Value)
                            continue;

                        if (session.State.Phase == GamePhase.SetupRollOrder)
                        {
                            var pendingHumans = session.State.Players
                                .Where(p => !p.IsBot && !session.State.OrderRolls.ContainsKey(p.Seat))
                                .Select(p => p.Seat)
                                .ToList();
                            foreach (var st in pendingHumans)
                            {
                                var res = CatanEngine.ApplyAction(session.State, st, new GameActionRequest { Type = "RollForOrder" }, Random.Shared);
                                if (res.Ok)
                                    changed = true;
                            }
                        }
                        else if (session.State.Phase == GamePhase.Discard)
                        {
                            var pendingHumans = session.State.PendingDiscardSeats
                                .Where(st => !session.State.Players[st].IsBot)
                                .ToList();
                            foreach (var st in pendingHumans)
                            {
                                var fallback = BotAI.ChooseFallbackActionForSeat(session.State, st, Random.Shared);
                                if (fallback != null)
                                {
                                    CatanEngine.ApplyAction(session.State, st, fallback, Random.Shared);
                                    session.State.AddLog($"{session.State.Players[st].Name} auto-discarded (time ran out).");
                                    changed = true;
                                }
                            }
                        }
                        else
                        {
                            int st = session.State.CurrentSeat;
                            var p = session.State.Players[st];
                            if (!p.IsBot)
                            {
                                int timeouts = session.ConsecutiveTimeouts.GetValueOrDefault(st) + 1;
                                session.ConsecutiveTimeouts[st] = timeouts;
                                var origName = p.Name;

                                if (timeouts >= 2)
                                {
                                    if (p.UserId != null)
                                        UserActiveGame.TryRemove(p.UserId.Value, out _);
                                    p.IsBot = true;
                                    p.UserId = null;
                                    p.BotDifficulty = BotDifficulty.Medium;
                                    p.Name = $"{origName} (Bot)";
                                    session.State.AddLog($"{origName} was AFK — Intermediate Bot took over.");
                                    changed = true;
                                }
                                else
                                {
                                    var fallback = BotAI.ChooseFallbackActionForSeat(session.State, st, Random.Shared);
                                    if (fallback != null)
                                    {
                                        var res = CatanEngine.ApplyAction(session.State, st, fallback, Random.Shared);
                                        if (res.Ok)
                                        {
                                            session.State.AddLog($"{origName}'s turn timed out.");
                                            changed = true;
                                        }
                                    }
                                }
                            }
                        }

                        if (changed)
                            RefreshTurnDeadlineLocked(session.State);
                    }

                    if (changed)
                    {
                        await BroadcastGameStateAsync(session);
                        await RecordIfFinishedAsync(session);
                        EnsureBotLoop(session);
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Turn timer crashed for game {GameId}", session.State.GameId);
                lock (session.SyncRoot) session.TurnTimerRunning = false;
            }
        });
    }

    public async Task<(bool Ok, string? Error, bool StartedGame, LobbyRoom? Room, List<int> InviteUserIds)> RematchAsync(
        string gameId, int userId, string username)
    {
        if (HasActiveGame(userId))
            return (false, "You are already in an active game.", false, null, []);

        if (!_finishedRosters.TryGetValue(gameId, out var roster))
            return (false, "Match roster is no longer available. Please create a new table.", false, null, []);

        if (!roster.Any(s => !s.IsBot && s.UserId == userId))
            return (false, "You were not a participant in that match.", false, null, []);

        var humans = roster.Where(s => !s.IsBot && s.UserId != null).ToList();
        var bots = roster.Where(s => s.IsBot).ToList();

        // Solo vs bots: launch a fresh match immediately with the exact same bot lineup
        if (humans.Count <= 1)
        {
            var avatar = PickAvailableAvatar([], _userAvatars.GetValueOrDefault(userId));
            var newSlots = new List<LobbySlot> { new() { UserId = userId, Name = username, AvatarId = avatar } };
            newSlots.AddRange(bots.Select(b => new LobbySlot
            {
                IsBot = true,
                BotDifficulty = b.BotDifficulty,
                Name = b.Name
            }));
            await LaunchGameAsync(newSlots);
            return (true, null, true, null, []);
        }

        // Multiplayer rematch: join existing rematch lobby if one was already opened, else create it
        if (_rematchLobbies.TryGetValue(gameId, out var existingLobbyId) && Lobbies.ContainsKey(existingLobbyId))
        {
            var (ok, err, joined, _, _) = JoinLobby(existingLobbyId, userId, username);
            if (!ok) return (false, err, false, null, []);
            return (true, null, false, joined, []);
        }

        int maxPlayers = Math.Clamp(roster.Count, 2, 4);
        var (cOk, cErr, created, _, _) = CreateLobby(userId, username, maxPlayers, isPrivate: true, name: $"{username}'s Rematch");
        if (!cOk || created == null)
            return (false, cErr, false, null, []);

        _rematchLobbies[gameId] = created.LobbyId;
        if (Lobbies.TryGetValue(created.LobbyId, out var liveRoom))
        {
            lock (liveRoom)
            {
                foreach (var b in bots)
                {
                    if (liveRoom.Slots.Count >= liveRoom.MaxPlayers) break;
                    liveRoom.Slots.Add(new LobbySlot
                    {
                        IsBot = true,
                        BotDifficulty = b.BotDifficulty,
                        Name = b.Name
                    });
                }
                created = CloneLobby(liveRoom);
            }
        }

        var inviteIds = humans.Where(h => h.UserId != userId).Select(h => h.UserId!.Value).Distinct().ToList();
        return (true, null, false, created, inviteIds);
    }

    public async Task<ActionResult> PerformActionAsync(string gameId, int userId, GameActionRequest req)
    {
        if (!Games.TryGetValue(gameId, out var session))
            return new(false, "Game not found.");

        ActionResult result;
        lock (session.SyncRoot)
        {
            var player = session.State.Players.FirstOrDefault(p => p.UserId == userId);
            if (player == null) return new(false, "Not a player in this game.");
            result = CatanEngine.ApplyAction(session.State, player.Seat, req, Random.Shared);
            if (result.Ok)
            {
                session.ConsecutiveTimeouts[player.Seat] = 0;
                RefreshTurnDeadlineLocked(session.State);
            }
        }

        if (result.Ok)
        {
            await BroadcastGameStateAsync(session);
            await RecordIfFinishedAsync(session);
            EnsureBotLoop(session);
        }
        return result;
    }

    public async Task BroadcastGameStateAsync(GameSession session)
    {
        List<(int UserId, ClientGameView View)> payloads = [];
        lock (session.SyncRoot)
        {
            foreach (var p in session.State.Players.Where(p => p.UserId != null))
                payloads.Add((p.UserId!.Value, CatanEngine.ProjectForSeat(session.State, p.Seat)));
        }

        foreach (var (uid, view) in payloads)
            await NotifyUserAsync(uid, "GameStateUpdated", view);
    }

    public ClientGameView? GetViewForUser(string gameId, int userId)
    {
        if (!Games.TryGetValue(gameId, out var session)) return null;
        lock (session.SyncRoot)
        {
            var p = session.State.Players.FirstOrDefault(x => x.UserId == userId);
            if (p == null) return null;
            return CatanEngine.ProjectForSeat(session.State, p.Seat);
        }
    }

    private void EnsureBotLoop(GameSession session)
    {
        lock (session.SyncRoot)
        {
            if (session.BotLoopRunning || session.State.Phase == GamePhase.GameOver) return;
            if (BotAI.ChooseNextAction(session.State, Random.Shared) == null) return;
            session.BotLoopRunning = true;
        }

        _ = Task.Run(async () =>
        {
            try
            {
                int sameTurnSteps = 0;
                int trackedTurn = -1;
                int trackedSeat = -1;
                int nextDelayMs = 700;

                while (true)
                {
                    await Task.Delay(nextDelayMs);
                    bool acted = false;
                    string? actedType = null;
                    bool waitForTrade = false;
                    lock (session.SyncRoot)
                    {
                        if (session.State.Phase == GamePhase.GameOver)
                        {
                            session.BotLoopRunning = false;
                            break;
                        }

                        if (session.State.TurnNumber != trackedTurn || session.State.CurrentSeat != trackedSeat)
                        {
                            trackedTurn = session.State.TurnNumber;
                            trackedSeat = session.State.CurrentSeat;
                            sameTurnSteps = 0;
                        }
                        else
                        {
                            sameTurnSteps++;
                        }

                        (int Seat, GameActionRequest Action)? move;
                        if (sameTurnSteps > 25 && session.State.Phase == GamePhase.MainTurn && session.State.Players[session.State.CurrentSeat].IsBot)
                        {
                            move = (session.State.CurrentSeat, new GameActionRequest { Type = "EndTurn" });
                        }
                        else
                        {
                            move = BotAI.ChooseNextAction(session.State, Random.Shared);
                        }

                        if (move == null)
                        {
                            session.BotLoopRunning = false;
                            break;
                        }

                        if (move.Value.Action.Type == "WAIT_TRADE")
                        {
                            var botOffer = session.State.ActiveTrades.FirstOrDefault(t => t.FromSeat == move.Value.Seat);
                            if (botOffer != null && session.BotOfferWaitUntilUtc != null && DateTime.UtcNow < session.BotOfferWaitUntilUtc.Value)
                            {
                                nextDelayMs = 500;
                                waitForTrade = true;
                            }
                            else if (botOffer != null)
                            {
                                var cancelRes = CatanEngine.ApplyAction(session.State, move.Value.Seat, new GameActionRequest { Type = "CancelTrade", OfferId = botOffer.Id }, Random.Shared);
                                session.BotOfferWaitUntilUtc = null;
                                if (cancelRes.Ok)
                                {
                                    acted = true;
                                    actedType = "CancelTrade";
                                }
                                else
                                {
                                    session.BotLoopRunning = false;
                                    break;
                                }
                            }
                            else
                            {
                                session.BotOfferWaitUntilUtc = null;
                                session.BotLoopRunning = false;
                                break;
                            }
                        }
                        else
                        {
                            var res = CatanEngine.ApplyAction(session.State, move.Value.Seat, move.Value.Action, Random.Shared);
                            if (!res.Ok)
                            {
                                logger.LogWarning("Bot illegal move skipped: {Type} -> {Err}", move.Value.Action.Type, res.Error);
                                if (session.State.Phase == GamePhase.MainTurn && session.State.Players[session.State.CurrentSeat].IsBot)
                                {
                                    var fallback = CatanEngine.ApplyAction(session.State, session.State.CurrentSeat, new GameActionRequest { Type = "EndTurn" }, Random.Shared);
                                    if (fallback.Ok)
                                    {
                                        acted = true;
                                        actedType = "EndTurn";
                                    }
                                    else
                                    {
                                        session.BotLoopRunning = false;
                                        break;
                                    }
                                }
                                else
                                {
                                    session.BotLoopRunning = false;
                                    break;
                                }
                            }
                            else
                            {
                                acted = true;
                                actedType = move.Value.Action.Type;
                                if (actedType == "OfferTrade")
                                    session.BotOfferWaitUntilUtc = DateTime.UtcNow.AddSeconds(8);
                                else if (actedType is "ExecuteTrade" or "CancelTrade")
                                    session.BotOfferWaitUntilUtc = null;
                            }
                        }

                        if (acted)
                            RefreshTurnDeadlineLocked(session.State);
                    }
                    if (waitForTrade)
                    {
                        continue;
                    }
                    if (acted)
                    {
                        nextDelayMs = actedType switch
                        {
                            "RollDice" => 1250,
                            "RollForOrder" => 650,
                            "BuildCity" or "BuildSettlement" or "BuildRoad" or "BuildRoadBuilding"
                                or "BuyDevCard" or "PlayDevCard" or "MoveRobber" or "Steal"
                                or "MaritimeTrade" or "ExecuteTrade" => 1350,
                            "PlaceSetupSettlement" or "PlaceSetupRoad" => 900,
                            "EndTurn" => 750,
                            "RespondTrade" or "Discard" => 600,
                            _ => 800
                        };
                        await BroadcastGameStateAsync(session);
                        await RecordIfFinishedAsync(session);
                    }
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Bot loop crashed for game {GameId}", session.State.GameId);
                lock (session.SyncRoot) session.BotLoopRunning = false;
            }
        });
    }

    private sealed record ParticipantMatchSnapshot(
        int UserId,
        bool Won,
        int Placement,
        int Vp,
        int Settlements,
        int Cities,
        int RoadsBuilt,
        int KnightsPlayed,
        bool HadLongestRoad,
        bool HadLargestArmy
    );

    private async Task RecordIfFinishedAsync(GameSession session)
    {
        int? winnerSeat;
        string gameId, winnerName;
        int? winnerUserId;
        int count, turnCount;
        List<int> participantIds;
        List<ParticipantMatchSnapshot> snapshots;

        lock (session.SyncRoot)
        {
            if (session.State.Phase != GamePhase.GameOver || session.MatchRecorded || session.State.WinnerSeat == null)
                return;
            session.MatchRecorded = true;
            winnerSeat = session.State.WinnerSeat;
            var w = session.State.Players[winnerSeat.Value];
            gameId = session.State.GameId;
            winnerName = w.Name;
            winnerUserId = w.UserId;
            count = session.State.Players.Count;
            turnCount = session.State.TurnNumber;

            var ranked = session.State.Players
                .Select(p => new
                {
                    Player = p,
                    Vp = CatanEngine.GetTotalVp(session.State, p.Seat),
                    Settlements = session.State.Vertices.Count(v => v.OwnerSeat == p.Seat && !v.IsCity),
                    Cities = session.State.Vertices.Count(v => v.OwnerSeat == p.Seat && v.IsCity)
                })
                .OrderByDescending(x => x.Player.Seat == winnerSeat)
                .ThenByDescending(x => x.Vp)
                .ThenByDescending(x => x.Cities)
                .ThenByDescending(x => x.Settlements)
                .ThenByDescending(x => x.Player.LongestRoadLength)
                .ToList();

            snapshots = [];
            for (int i = 0; i < ranked.Count; i++)
            {
                var item = ranked[i];
                var p = item.Player;
                if (p.UserId == null) continue;
                snapshots.Add(new ParticipantMatchSnapshot(
                    UserId: p.UserId.Value,
                    Won: p.Seat == winnerSeat,
                    Placement: i + 1,
                    Vp: item.Vp,
                    Settlements: item.Settlements,
                    Cities: item.Cities,
                    RoadsBuilt: Math.Max(0, 15 - p.RemainingRoads),
                    KnightsPlayed: p.PlayedKnights,
                    HadLongestRoad: session.State.LongestRoadSeat == p.Seat,
                    HadLargestArmy: session.State.LargestArmySeat == p.Seat
                ));
            }
            participantIds = snapshots.Select(s => s.UserId).ToList();
        }

        foreach (var uid in participantIds)
            UserActiveGame.TryRemove(uid, out _);
        Games.TryRemove(gameId, out _);

        if (_finishedRosters.Count > 100)
        {
            foreach (var oldKey in _finishedRosters.Keys.Take(25))
            {
                _finishedRosters.TryRemove(oldKey, out _);
                _rematchLobbies.TryRemove(oldKey, out _);
            }
        }
        _finishedRosters[gameId] = session.InitialRoster;

        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var encryptedWinnerName = crypto.Encrypt(winnerName);
        db.MatchRecords.Add(new MatchRecord
        {
            GameId = gameId,
            WinnerUserId = winnerUserId,
            WinnerName = encryptedWinnerName,
            PlayerCount = count
        });

        var users = await db.Users.Where(u => participantIds.Contains(u.Id)).ToListAsync();
        var byUserId = snapshots.ToDictionary(s => s.UserId);
        foreach (var u in users)
        {
            if (!byUserId.TryGetValue(u.Id, out var snap)) continue;
            u.GamesPlayed++;
            if (snap.Won)
            {
                u.Wins++;
                u.CurrentWinStreak++;
                if (u.CurrentWinStreak > u.BestWinStreak)
                    u.BestWinStreak = u.CurrentWinStreak;
            }
            else
            {
                u.CurrentWinStreak = 0;
            }
            u.TotalVpEarned += snap.Vp;
            u.TotalSettlementsBuilt += snap.Settlements;
            u.TotalCitiesBuilt += snap.Cities;
            u.TotalRoadsBuilt += snap.RoadsBuilt;
            u.TotalKnightsPlayed += snap.KnightsPlayed;
            if (snap.HadLongestRoad) u.LongestRoadAwards++;
            if (snap.HadLargestArmy) u.LargestArmyAwards++;

            db.UserMatchEntries.Add(new UserMatchEntry
            {
                UserId = u.Id,
                GameId = gameId,
                Won = snap.Won,
                Placement = snap.Placement,
                VictoryPoints = snap.Vp,
                WinnerName = encryptedWinnerName,
                PlayerCount = count,
                TurnCount = turnCount,
                SettlementsBuilt = snap.Settlements,
                CitiesBuilt = snap.Cities,
                RoadsBuilt = snap.RoadsBuilt,
                KnightsPlayed = snap.KnightsPlayed,
                HadLongestRoad = snap.HadLongestRoad,
                HadLargestArmy = snap.HadLargestArmy
            });
        }
        await db.SaveChangesAsync();
    }
}