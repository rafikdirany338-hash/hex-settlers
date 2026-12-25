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
    public bool IsBot { get; set; }
    public BotDifficulty BotDifficulty { get; set; } = BotDifficulty.Medium;
}

public class LobbyRoom
{
    public string LobbyId { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Name { get; set; } = "";
    public int HostUserId { get; set; }
    public int MaxPlayers { get; set; } = 4;
    public bool IsPrivate { get; set; }
    public List<LobbySlot> Slots { get; set; } = [];
}

public class GameSession
{
    public object SyncRoot { get; } = new();
    public GameState State { get; set; } = null!;
    public bool BotLoopRunning { get; set; }
    public bool MatchRecorded { get; set; }
}

public class GameManager(
    IHubContext<GameHub> hubContext,
    IServiceScopeFactory scopeFactory,
    IPiiCryptoService crypto,
    ILogger<GameManager> logger)
{
    public ConcurrentDictionary<int, HashSet<string>> OnlineUsers { get; } = new();
    public ConcurrentDictionary<string, LobbyRoom> Lobbies { get; } = new();
    public ConcurrentDictionary<string, GameSession> Games { get; } = new();
    public ConcurrentDictionary<int, string> UserActiveGame { get; } = new();

    private readonly object _queueLock = new();
    private readonly Dictionary<int, List<(int UserId, string Username)>> _queues = new()
    {
        [2] = [],
        [3] = [],
        [4] = []
    };

    public void TrackConnection(int userId, string connId)
    {
        var set = OnlineUsers.GetOrAdd(userId, _ => []);
        lock (set) set.Add(connId);
    }

    public void RemoveConnection(int userId, string connId)
    {
        if (OnlineUsers.TryGetValue(userId, out var set))
        {
            lock (set)
            {
                set.Remove(connId);
                if (set.Count == 0) OnlineUsers.TryRemove(userId, out _);
            }
        }
    }

    public bool IsOnline(int userId) => OnlineUsers.ContainsKey(userId);

    public async Task NotifyUserAsync(int userId, string method, object? payload)
    {
        await hubContext.Clients.User(userId.ToString()).SendAsync(method, payload);
    }

    private static LobbyRoom CloneLobby(LobbyRoom r) => new()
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
            IsBot = s.IsBot,
            BotDifficulty = s.BotDifficulty
        }).ToList()
    };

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
        var room = new LobbyRoom
        {
            HostUserId = hostId,
            MaxPlayers = maxPlayers,
            IsPrivate = isPrivate,
            Name = string.IsNullOrWhiteSpace(name) ? $"{hostName}'s Table" : name.Trim(),
            Slots = [new LobbySlot { UserId = hostId, Name = hostName }]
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
            if (room.Slots.Any(s => s.UserId == userId)) return (true, null, CloneLobby(room), leftLobbyId, oldRoom);
            if (room.Slots.Count >= room.MaxPlayers) return (false, "Lobby is full.", null, leftLobbyId, oldRoom);
            room.Slots.Add(new LobbySlot { UserId = userId, Name = username });
            return (true, null, CloneLobby(room), leftLobbyId, oldRoom);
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
                matchedSlots = q.Take(playerCount)
                    .Select(x => new LobbySlot { UserId = x.UserId, Name = x.Username })
                    .ToList();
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
        var state = CatanEngine.CreateGame(gameId, seats, Random.Shared);
        var session = new GameSession { State = state };
        Games[gameId] = session;

        foreach (var p in state.Players.Where(p => p.UserId != null))
            UserActiveGame[p.UserId!.Value] = gameId;

        await BroadcastGameStateAsync(session);
        EnsureBotLoop(session);
        return gameId;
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
                        }
                    }
                    if (acted)
                    {
                        nextDelayMs = actedType switch
                        {
                            "RollDice" => 1250,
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

    private async Task RecordIfFinishedAsync(GameSession session)
    {
        int? winnerSeat;
        string gameId, winnerName;
        int? winnerUserId;
        int count;
        List<int> participantIds;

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
            participantIds = session.State.Players.Where(p => p.UserId != null).Select(p => p.UserId!.Value).ToList();
        }

        foreach (var uid in participantIds)
            UserActiveGame.TryRemove(uid, out _);
        Games.TryRemove(gameId, out _);

        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.MatchRecords.Add(new MatchRecord
        {
            GameId = gameId,
            WinnerUserId = winnerUserId,
            WinnerName = crypto.Encrypt(winnerName),
            PlayerCount = count
        });

        var users = await db.Users.Where(u => participantIds.Contains(u.Id)).ToListAsync();
        foreach (var u in users)
        {
            u.GamesPlayed++;
            if (u.Id == winnerUserId) u.Wins++;
        }
        await db.SaveChangesAsync();
    }
}