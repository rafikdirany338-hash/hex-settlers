namespace HexSettlers.Api.Game;

public static class CatanEngine
{
    public static readonly ResourceType[] AllResources =
        [ResourceType.Lumber, ResourceType.Brick, ResourceType.Wool, ResourceType.Grain, ResourceType.Ore];

    private static readonly string[] SeatColors = ["#dc2626", "#2563eb", "#ea580c", "#f1f5f9"];

    public static readonly Dictionary<ResourceType, int> RoadCost = new()
    { [ResourceType.Lumber] = 1, [ResourceType.Brick] = 1 };
    public static readonly Dictionary<ResourceType, int> SettlementCost = new()
    { [ResourceType.Lumber] = 1, [ResourceType.Brick] = 1, [ResourceType.Wool] = 1, [ResourceType.Grain] = 1 };
    public static readonly Dictionary<ResourceType, int> CityCost = new()
    { [ResourceType.Grain] = 2, [ResourceType.Ore] = 3 };
    public static readonly Dictionary<ResourceType, int> DevCardCost = new()
    { [ResourceType.Wool] = 1, [ResourceType.Grain] = 1, [ResourceType.Ore] = 1 };

    public static GameState CreateGame(
        string gameId,
        List<(int? UserId, string Name, bool IsBot, BotDifficulty Difficulty)> seats,
        Random rng,
        bool rollForTurnOrder = false)
    {
        var state = new GameState { GameId = gameId };
        BoardGenerator.Generate(state, rng);

        // Standard 25 development cards
        var deck = new List<DevCardType>();
        for (int i = 0; i < 14; i++) deck.Add(DevCardType.Knight);
        for (int i = 0; i < 5; i++) deck.Add(DevCardType.VictoryPoint);
        for (int i = 0; i < 2; i++) deck.Add(DevCardType.RoadBuilding);
        for (int i = 0; i < 2; i++) deck.Add(DevCardType.YearOfPlenty);
        for (int i = 0; i < 2; i++) deck.Add(DevCardType.Monopoly);
        BoardGenerator.Shuffle(deck, rng);
        state.DevDeck = deck;

        for (int i = 0; i < seats.Count; i++)
        {
            state.Players.Add(new PlayerState
            {
                Seat = i,
                UserId = seats[i].UserId,
                Name = seats[i].Name,
                Color = SeatColors[i],
                IsBot = seats[i].IsBot,
                BotDifficulty = seats[i].Difficulty
            });
        }

        state.CurrentSeat = 0;
        if (rollForTurnOrder && seats.Count > 1)
        {
            state.Phase = GamePhase.SetupRollOrder;
            state.AddLog("Roll dice to determine starting turn order (highest goes first; ties broken first-come, first-served).");
        }
        else
        {
            state.Phase = GamePhase.SetupSettlement;
            state.AddLog($"Game started. {state.Players[0].Name} places the first settlement.");
        }
        return state;
    }

    public static string ResourceDisplayName(ResourceType r) => r switch
    {
        ResourceType.Lumber => "Wood",
        ResourceType.Brick => "Clay",
        ResourceType.Wool => "Sheep",
        ResourceType.Grain => "Hay",
        ResourceType.Ore => "Rock",
        _ => r.ToString()
    };

    public static ResourceType? TerrainToResource(TerrainType t) => t switch
    {
        TerrainType.Forest => ResourceType.Lumber,
        TerrainType.Hills => ResourceType.Brick,
        TerrainType.Pasture => ResourceType.Wool,
        TerrainType.Fields => ResourceType.Grain,
        TerrainType.Mountains => ResourceType.Ore,
        _ => null
    };

    public static bool CanAfford(PlayerState p, Dictionary<ResourceType, int> cost) =>
        cost.All(kv => p.Hand[kv.Key] >= kv.Value);

    private static void PayBank(GameState s, PlayerState p, Dictionary<ResourceType, int> cost)
    {
        foreach (var (res, qty) in cost)
        {
            p.Hand[res] -= qty;
            s.Bank[res] += qty;
        }
    }

    public static bool DistanceRuleOk(GameState s, int vertexId)
    {
        var v = s.Vertices[vertexId];
        if (v.OwnerSeat != null) return false;
        return v.AdjacentVertexIds.All(adj => s.Vertices[adj].OwnerSeat == null);
    }

    public static List<int> GetValidSetupSettlementVertices(GameState s) =>
        s.Vertices.Where(v => DistanceRuleOk(s, v.Id)).Select(v => v.Id).ToList();

    public static List<int> GetValidBuildSettlementVertices(GameState s, int seat)
    {
        var p = s.Players[seat];
        if (p.RemainingSettlements <= 0) return [];
        return s.Vertices
            .Where(v => DistanceRuleOk(s, v.Id) && v.AdjacentEdgeIds.Any(eid => s.Edges[eid].OwnerSeat == seat))
            .Select(v => v.Id)
            .ToList();
    }

    public static List<int> GetValidCityVertices(GameState s, int seat)
    {
        var p = s.Players[seat];
        if (p.RemainingCities <= 0) return [];
        return s.Vertices.Where(v => v.OwnerSeat == seat && !v.IsCity).Select(v => v.Id).ToList();
    }

    public static List<int> GetValidRoadEdges(GameState s, int seat, int? mustTouchVertex = null)
    {
        if (s.Players[seat].RemainingRoads <= 0) return [];

        return s.Edges.Where(e =>
        {
            if (e.OwnerSeat != null) return false;
            if (mustTouchVertex != null)
                return e.VertexA == mustTouchVertex || e.VertexB == mustTouchVertex;

            return EndpointConnects(s, e.VertexA, seat) || EndpointConnects(s, e.VertexB, seat);
        }).Select(e => e.Id).ToList();
    }

    private static bool EndpointConnects(GameState s, int vertexId, int seat)
    {
        var v = s.Vertices[vertexId];
        if (v.OwnerSeat == seat) return true;
        if (v.OwnerSeat != null) return false; // Blocked by opponent settlement/city
        return v.AdjacentEdgeIds.Any(eid => s.Edges[eid].OwnerSeat == seat);
    }

    public static Dictionary<ResourceType, int> GetBestPortRates(GameState s, int seat)
    {
        var harbors = s.Vertices.Where(v => v.OwnerSeat == seat && v.Harbor != null).Select(v => v.Harbor!.Value).ToHashSet();
        bool has3to1 = harbors.Contains(HarborType.Any3To1);
        var result = new Dictionary<ResourceType, int>();
        foreach (var r in AllResources)
        {
            bool has2to1 = r switch
            {
                ResourceType.Lumber => harbors.Contains(HarborType.Lumber),
                ResourceType.Brick => harbors.Contains(HarborType.Brick),
                ResourceType.Wool => harbors.Contains(HarborType.Wool),
                ResourceType.Grain => harbors.Contains(HarborType.Grain),
                ResourceType.Ore => harbors.Contains(HarborType.Ore),
                _ => false
            };
            result[r] = has2to1 ? 2 : has3to1 ? 3 : 4;
        }
        return result;
    }

    public static int GetPublicVp(GameState s, int seat)
    {
        int settlements = s.Vertices.Count(v => v.OwnerSeat == seat && !v.IsCity);
        int cities = s.Vertices.Count(v => v.OwnerSeat == seat && v.IsCity);
        int vp = settlements + cities * 2;
        if (s.LongestRoadSeat == seat) vp += 2;
        if (s.LargestArmySeat == seat) vp += 2;
        return vp;
    }

    public static int GetTotalVp(GameState s, int seat)
    {
        int vpCards = s.Players[seat].DevCards.Count(d => d.Type == DevCardType.VictoryPoint);
        return GetPublicVp(s, seat) + vpCards;
    }

    public static ActionResult ApplyAction(GameState s, int actorSeat, GameActionRequest req, Random rng)
    {
        if (s.Phase == GamePhase.GameOver)
            return new(false, "Game is already over.");

        int vpBefore = GetPublicVp(s, actorSeat);
        int? lrBefore = s.LongestRoadSeat;
        int? laBefore = s.LargestArmySeat;
        string actorNameBefore = s.Players[actorSeat].Name;
        string actorColorBefore = s.Players[actorSeat].Color;

        ActionResult result;
        // Actions allowed outside CurrentSeat turn
        if (req.Type == "RollForOrder")
        {
            result = HandleRollForOrder(s, actorSeat, rng);
        }
        else if (req.Type == "Discard")
        {
            result = HandleDiscard(s, actorSeat, req.Resources);
        }
        else if (req.Type == "RespondTrade")
        {
            result = HandleRespondTrade(s, actorSeat, req.OfferId ?? -1, req.Accept ?? false);
        }
        else if (actorSeat != s.CurrentSeat)
        {
            return new(false, "Not your turn.");
        }
        else
        {
            result = req.Type switch
            {
                "PlaceSetupSettlement" => HandleSetupSettlement(s, actorSeat, req.VertexId ?? -1),
                "PlaceSetupRoad" => HandleSetupRoad(s, actorSeat, req.EdgeId ?? -1),
                "RollDice" => HandleRollDice(s, actorSeat, rng),
                "MoveRobber" => HandleMoveRobber(s, actorSeat, req.HexId ?? -1, rng),
                "Steal" => HandleSteal(s, actorSeat, req.TargetSeat ?? -1, rng),
                "BuildRoad" => HandleBuildRoad(s, actorSeat, req.EdgeId ?? -1, free: false),
                "BuildRoadBuilding" => HandleBuildRoad(s, actorSeat, req.EdgeId ?? -1, free: true),
                "BuildSettlement" => HandleBuildSettlement(s, actorSeat, req.VertexId ?? -1),
                "BuildCity" => HandleBuildCity(s, actorSeat, req.VertexId ?? -1),
                "BuyDevCard" => HandleBuyDevCard(s, actorSeat),
                "PlayDevCard" => HandlePlayDevCard(s, actorSeat, req),
                "MaritimeTrade" => HandleMaritimeTrade(s, actorSeat, req.GiveResource, req.ReceiveResource),
                "OfferTrade" => HandleOfferTrade(s, actorSeat, req.Give, req.Want),
                "ExecuteTrade" => HandleExecuteTrade(s, actorSeat, req.OfferId ?? -1, req.TargetSeat ?? -1),
                "CancelTrade" => HandleCancelTrade(s, actorSeat, req.OfferId ?? -1),
                "EndTurn" => HandleEndTurn(s, actorSeat),
                _ => new(false, $"Unknown action '{req.Type}'.")
            };
        }

        if (result.Ok)
            RecordLastAction(s, actorSeat, actorNameBefore, actorColorBefore, req, vpBefore, lrBefore, laBefore);

        return result;
    }

    private static ActionResult HandleRollForOrder(GameState s, int actorSeat, Random rng)
    {
        if (s.Phase != GamePhase.SetupRollOrder)
            return new(false, "Not in turn-order roll phase.");
        if (s.OrderRolls.ContainsKey(actorSeat))
            return new(false, "You already rolled for turn order.");

        int d1 = rng.Next(1, 7);
        int d2 = rng.Next(1, 7);
        int total = d1 + d2;
        int seq = ++s.OrderRollCounter;

        s.LastDie1 = d1;
        s.LastDie2 = d2;
        s.RollSequence++;
        s.OrderRolls[actorSeat] = new OrderRollResult(actorSeat, d1, d2, total, seq);
        s.AddLog($"{s.Players[actorSeat].Name} rolled {d1} + {d2} = {total} for turn order.");

        if (s.OrderRolls.Count >= s.Players.Count)
        {
            var ordered = s.Players
                .OrderByDescending(p => s.OrderRolls[p.Seat].Total)
                .ThenBy(p => s.OrderRolls[p.Seat].Sequence) // First-come, first-served on ties
                .ToList();

            var orderText = string.Join(" → ", ordered.Select(p => $"{p.Name} ({s.OrderRolls[p.Seat].Total})"));
            for (int i = 0; i < ordered.Count; i++)
                ordered[i].Seat = i;

            s.Players = ordered;
            s.OrderRolls.Clear();
            s.SetupStep = 0;
            s.CurrentSeat = 0;
            s.Phase = GamePhase.SetupSettlement;
            s.AddLog($"Turn order: {orderText}. {s.Players[0].Name} places the first settlement!");
        }

        return new(true);
    }

    private static void RecordLastAction(
        GameState s,
        int actorSeat,
        string actorName,
        string actorColor,
        GameActionRequest req,
        int vpBefore,
        int? lrBefore,
        int? laBefore)
    {
        int vpDelta = req.Type == "RollForOrder" ? 0 : Math.Max(0, GetPublicVp(s, actorSeat) - vpBefore);
        bool claimedLR = req.Type != "RollForOrder" && s.LongestRoadSeat == actorSeat && lrBefore != actorSeat;
        bool claimedLA = req.Type != "RollForOrder" && s.LargestArmySeat == actorSeat && laBefore != actorSeat;

        string targetName = req.TargetSeat is >= 0 && req.TargetSeat < s.Players.Count
            ? s.Players[req.TargetSeat.Value].Name
            : "a rival";

        string summary = req.Type switch
        {
            "RollForOrder" => s.Phase == GamePhase.SetupSettlement
                ? $"rolled {s.LastDie1 + s.LastDie2} — {s.Players[0].Name} goes first!"
                : $"rolled {s.LastDie1 + s.LastDie2} for turn order",
            "PlaceSetupSettlement" => "placed a starting Settlement (+1 VP)",
            "PlaceSetupRoad" => "placed a starting Road",
            "RollDice" => (s.LastDie1 + s.LastDie2) == 7
                ? "rolled 7 — Bandit!"
                : $"rolled {s.LastDie1 + s.LastDie2}",
            "MoveRobber" => "moved the Bandit",
            "Steal" => $"stole 1 card from {targetName}",
            "Discard" => $"discarded {req.Resources?.Values.Sum() ?? 0} cards",
            "BuildRoad" => "built a Road",
            "BuildRoadBuilding" => "placed a free Road",
            "BuildSettlement" => "built a Settlement (+1 VP)",
            "BuildCity" => "upgraded a City (+1 VP)",
            "BuyDevCard" => "bought a Development Card",
            "PlayDevCard" => req.DevCard switch
            {
                DevCardType.Knight => "played a Knight",
                DevCardType.RoadBuilding => "played Road Crew",
                DevCardType.YearOfPlenty => "played Harvest Boon",
                DevCardType.Monopoly => $"claimed all {(req.Resource1 != null ? ResourceDisplayName(req.Resource1.Value) : "")}",
                _ => "played a Development Card"
            },
            "MaritimeTrade" => $"traded {(req.GiveResource != null ? ResourceDisplayName(req.GiveResource.Value) : "")} → {(req.ReceiveResource != null ? ResourceDisplayName(req.ReceiveResource.Value) : "")} with Bank",
            "OfferTrade" => "posted a trade offer",
            "RespondTrade" => req.Accept == true ? "accepted a trade" : "declined a trade",
            "ExecuteTrade" => $"traded with {targetName}",
            "CancelTrade" => "canceled a trade offer",
            "EndTurn" => "ended their turn",
            _ => req.Type
        };

        if (claimedLR)
            summary += " & claimed Longest Road (+2 VP)!";
        if (claimedLA)
            summary += " & claimed Largest Force (+2 VP)!";

        int? vertexId = req.Type is "PlaceSetupSettlement" or "BuildSettlement" or "BuildCity" ? req.VertexId : null;
        int? edgeId = req.Type is "PlaceSetupRoad" or "BuildRoad" or "BuildRoadBuilding" ? req.EdgeId : null;
        int? hexId = req.Type is "MoveRobber" ? req.HexId : null;

        s.LastAction = new GameActionEvent
        {
            Sequence = ++s.ActionSequence,
            Seat = actorSeat,
            PlayerName = actorName,
            PlayerColor = actorColor,
            Kind = req.Type,
            Summary = summary,
            VertexId = vertexId,
            EdgeId = edgeId,
            HexId = hexId,
            VpDelta = vpDelta
        };
    }

    private static ActionResult HandleSetupSettlement(GameState s, int seat, int vertexId)
    {
        if (s.Phase != GamePhase.SetupSettlement) return new(false, "Not in setup settlement phase.");
        if (vertexId < 0 || vertexId >= s.Vertices.Count || !DistanceRuleOk(s, vertexId))
            return new(false, "Invalid settlement vertex (violates distance rule or occupied).");

        var v = s.Vertices[vertexId];
        var p = s.Players[seat];
        v.OwnerSeat = seat;
        p.RemainingSettlements--;

        bool isSecond = s.SetupStep >= s.Players.Count;
        var gained = new List<ResourceType>();
        if (isSecond)
        {
            foreach (var hId in v.AdjacentHexIds)
            {
                var res = TerrainToResource(s.Hexes[hId].Terrain);
                if (res != null && s.Bank[res.Value] > 0)
                {
                    p.Hand[res.Value]++;
                    s.Bank[res.Value]--;
                    gained.Add(res.Value);
                }
            }
        }

        s.Phase = GamePhase.SetupRoad;
        string extra = gained.Count > 0 ? $" (+{string.Join(", ", gained.Select(ResourceDisplayName))})" : "";
        s.AddLog($"{p.Name} placed setup settlement on vertex {vertexId}{extra}.");
        return new(true);
    }

    private static ActionResult HandleSetupRoad(GameState s, int seat, int edgeId)
    {
        if (s.Phase != GamePhase.SetupRoad) return new(false, "Not in setup road phase.");
        if (edgeId < 0 || edgeId >= s.Edges.Count) return new(false, "Invalid edge.");

        var e = s.Edges[edgeId];
        if (e.OwnerSeat != null) return new(false, "Edge occupied.");

        var targetVertex = s.Vertices.FirstOrDefault(v =>
            v.OwnerSeat == seat && !v.AdjacentEdgeIds.Any(aid => s.Edges[aid].OwnerSeat == seat));
        if (targetVertex == null || (e.VertexA != targetVertex.Id && e.VertexB != targetVertex.Id))
            return new(false, "Setup road must connect to your newly placed settlement.");

        e.OwnerSeat = seat;
        s.Players[seat].RemainingRoads--;
        s.AddLog($"{s.Players[seat].Name} placed setup road on edge {edgeId}.");
        RecomputeLongestRoad(s);

        s.SetupStep++;
        int n = s.Players.Count;
        if (s.SetupStep >= 2 * n)
        {
            s.CurrentSeat = 0;
            s.Phase = GamePhase.RollDice;
            s.AddLog($"Setup complete! {s.Players[0].Name}'s turn to roll.");
        }
        else
        {
            s.CurrentSeat = s.SetupStep < n ? s.SetupStep : (2 * n - 1 - s.SetupStep);
            s.Phase = GamePhase.SetupSettlement;
        }
        return new(true);
    }

    private static ActionResult HandleRollDice(GameState s, int seat, Random rng)
    {
        if (s.Phase != GamePhase.RollDice) return new(false, "Cannot roll right now.");
        if (CheckVictory(s, seat)) return new(true);

        int d1 = rng.Next(1, 7);
        int d2 = rng.Next(1, 7);
        int sum = d1 + d2;

        s.LastDie1 = d1;
        s.LastDie2 = d2;
        s.RollSequence++;
        s.LastPayouts.Clear();
        s.AddLog($"{s.Players[seat].Name} rolled {d1} + {d2} = {sum}.");

        if (sum == 7)
        {
            s.PhaseAfterRobber = GamePhase.MainTurn;
            s.PendingDiscardSeats = s.Players.Where(p => p.TotalCards > 7).Select(p => p.Seat).ToList();
            if (s.PendingDiscardSeats.Count > 0)
            {
                s.Phase = GamePhase.Discard;
                string names = string.Join(", ", s.PendingDiscardSeats.Select(st => s.Players[st].Name));
                s.AddLog($"Players with >7 cards must discard half: {names}.");
            }
            else
            {
                s.Phase = GamePhase.MoveRobber;
                s.AddLog($"{s.Players[seat].Name} must move the robber.");
            }
            return new(true);
        }

        // Collect per-vertex production demands across all player seats (0..3)
        var entries = new List<(int VertexId, int HexId, int Seat, ResourceType Res, int Amount)>();
        foreach (var h in s.Hexes.Where(h => h.NumberToken == sum && h.Id != s.RobberHexId))
        {
            var res = TerrainToResource(h.Terrain);
            if (res == null) continue;
            foreach (var vId in h.VertexIds)
            {
                var v = s.Vertices[vId];
                if (v.OwnerSeat is >= 0 and < 4)
                    entries.Add((vId, h.Id, v.OwnerSeat.Value, res.Value, v.IsCity ? 2 : 1));
            }
        }

        var gainedBySeat = new Dictionary<int, Dictionary<ResourceType, int>>();
        var rawPayouts = new List<ResourcePayout>();

        foreach (var res in AllResources)
        {
            var resEntries = entries.Where(e => e.Res == res).ToList();
            if (resEntries.Count == 0) continue;

            var seatTotals = resEntries
                .GroupBy(e => e.Seat)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));
            int totalNeeded = seatTotals.Values.Sum();

            if (totalNeeded <= s.Bank[res])
            {
                foreach (var (pSeat, qty) in seatTotals)
                {
                    s.Players[pSeat].Hand[res] += qty;
                    s.Bank[res] -= qty;
                    AddGain(gainedBySeat, pSeat, res, qty);
                }
                foreach (var e in resEntries)
                    rawPayouts.Add(new ResourcePayout(e.VertexId, e.HexId, e.Seat, res, e.Amount));
            }
            else if (seatTotals.Count == 1)
            {
                var only = seatTotals.First();
                int give = Math.Min(only.Value, s.Bank[res]);
                if (give > 0)
                {
                    s.Players[only.Key].Hand[res] += give;
                    s.Bank[res] -= give;
                    AddGain(gainedBySeat, only.Key, res, give);

                    int left = give;
                    foreach (var e in resEntries)
                    {
                        if (left <= 0) break;
                        int take = Math.Min(e.Amount, left);
                        rawPayouts.Add(new ResourcePayout(e.VertexId, e.HexId, e.Seat, res, take));
                        left -= take;
                    }
                    s.AddLog($"Bank short on {ResourceDisplayName(res)}: {s.Players[only.Key].Name} took remaining {give}.");
                }
                else
                {
                    s.AddLog($"Bank empty for {ResourceDisplayName(res)}: {s.Players[only.Key].Name} received none.");
                }
            }
            else
            {
                s.AddLog($"Bank exhausted for {ResourceDisplayName(res)}: no player receives {ResourceDisplayName(res)}.");
            }
        }

        // Group payout badges per vertex/hex/seat/resource so each producing settlement/city gets its exact badge
        s.LastPayouts = rawPayouts
            .GroupBy(p => (p.VertexId, p.HexId, p.Seat, p.Resource))
            .Select(g => new ResourcePayout(g.Key.VertexId, g.Key.HexId, g.Key.Seat, g.Key.Resource, g.Sum(x => x.Amount)))
            .ToList();

        if (gainedBySeat.Count > 0)
        {
            var summary = gainedBySeat
                .OrderBy(kv => kv.Key)
                .Select(kv =>
                {
                    var items = string.Join(", ", kv.Value.Select(r => $"+{r.Value} {ResourceDisplayName(r.Key)}"));
                    return $"{s.Players[kv.Key].Name} ({items})";
                });
            s.AddLog($"Production: {string.Join("; ", summary)}.");
        }
        else
        {
            s.AddLog("No resources produced.");
        }

        s.Phase = GamePhase.MainTurn;
        return new(true);
    }

    private static void AddGain(Dictionary<int, Dictionary<ResourceType, int>> map, int seat, ResourceType res, int qty)
    {
        if (!map.TryGetValue(seat, out var perRes))
        {
            perRes = [];
            map[seat] = perRes;
        }
        perRes.TryGetValue(res, out int cur);
        perRes[res] = cur + qty;
    }

    private static ActionResult HandleDiscard(GameState s, int actorSeat, Dictionary<ResourceType, int>? cards)
    {
        if (s.Phase != GamePhase.Discard || !s.PendingDiscardSeats.Contains(actorSeat))
            return new(false, "You do not need to discard.");
        if (cards == null) return new(false, "Specify cards to discard.");

        var p = s.Players[actorSeat];
        if (cards.Count == 0 || cards.Keys.Any(k => !Enum.IsDefined(k)))
            return new(false, "Invalid resource type.");
        int required = p.TotalCards / 2;
        int total = 0;
        foreach (var (res, qty) in cards)
        {
            if (qty < 0 || qty > p.Hand[res]) return new(false, $"Invalid discard count for {ResourceDisplayName(res)}.");
            total += qty;
        }
        if (total != required) return new(false, $"Must discard exactly {required} cards.");

        foreach (var (res, qty) in cards)
        {
            p.Hand[res] -= qty;
            s.Bank[res] += qty;
        }

        s.PendingDiscardSeats.Remove(actorSeat);
        s.AddLog($"{p.Name} discarded {required} cards.");

        if (s.PendingDiscardSeats.Count == 0)
        {
            s.Phase = GamePhase.MoveRobber;
            s.AddLog($"{s.Players[s.CurrentSeat].Name} must move the robber.");
        }
        return new(true);
    }

    private static ActionResult HandleMoveRobber(GameState s, int seat, int hexId, Random rng)
    {
        if (s.Phase != GamePhase.MoveRobber) return new(false, "Cannot move robber now.");
        if (hexId < 0 || hexId >= s.Hexes.Count || hexId == s.RobberHexId)
            return new(false, "Robber must move to a different hex.");

        s.RobberHexId = hexId;
        var victims = s.Hexes[hexId].VertexIds
            .Select(vid => s.Vertices[vid].OwnerSeat)
            .Where(o => o is >= 0 and < 4 && o.Value != seat && s.Players[o.Value].TotalCards > 0)
            .Select(o => o!.Value)
            .Distinct()
            .ToList();

        s.AddLog($"{s.Players[seat].Name} moved robber to hex {hexId}.");

        if (victims.Count == 0)
        {
            s.Phase = s.PhaseAfterRobber;
        }
        else if (victims.Count == 1)
        {
            StealOne(s, seat, victims[0], rng);
            s.Phase = s.PhaseAfterRobber;
        }
        else
        {
            s.StealCandidateSeats = victims;
            s.Phase = GamePhase.Steal;
        }
        return new(true);
    }

    private static ActionResult HandleSteal(GameState s, int seat, int targetSeat, Random rng)
    {
        if (s.Phase != GamePhase.Steal || !s.StealCandidateSeats.Contains(targetSeat))
            return new(false, "Invalid steal target.");

        StealOne(s, seat, targetSeat, rng);
        s.StealCandidateSeats.Clear();
        s.Phase = s.PhaseAfterRobber;
        return new(true);
    }

    private static void StealOne(GameState s, int thiefSeat, int victimSeat, Random rng)
    {
        var victim = s.Players[victimSeat];
        var pool = new List<ResourceType>();
        foreach (var (res, qty) in victim.Hand)
            for (int i = 0; i < qty; i++) pool.Add(res);
        if (pool.Count == 0) return;

        var stolen = pool[rng.Next(pool.Count)];
        victim.Hand[stolen]--;
        s.Players[thiefSeat].Hand[stolen]++;
        s.AddLog($"{s.Players[thiefSeat].Name} stole 1 card from {victim.Name}.");
    }

    private static ActionResult HandleBuildRoad(GameState s, int seat, int edgeId, bool free)
    {
        if (!free && s.Phase != GamePhase.MainTurn) return new(false, "Cannot build road now.");
        if (free && s.Phase != GamePhase.RoadBuilding) return new(false, "Not in Road Building mode.");

        var p = s.Players[seat];
        if (p.RemainingRoads <= 0) return new(false, "No road pieces left.");
        if (!free && !CanAfford(p, RoadCost)) return new(false, "Need 1 Wood and 1 Clay.");
        if (!GetValidRoadEdges(s, seat).Contains(edgeId)) return new(false, "Invalid road placement.");

        if (!free) PayBank(s, p, RoadCost);
        s.Edges[edgeId].OwnerSeat = seat;
        p.RemainingRoads--;
        s.AddLog($"{p.Name} built a road on edge {edgeId}.");

        RecomputeLongestRoad(s);
        if (CheckVictory(s, seat)) return new(true);

        if (free)
        {
            s.FreeRoadsRemaining--;
            if (s.FreeRoadsRemaining <= 0 || GetValidRoadEdges(s, seat).Count == 0)
                s.Phase = s.PhaseAfterRoadBuilding;
        }
        return new(true);
    }

    private static ActionResult HandleBuildSettlement(GameState s, int seat, int vertexId)
    {
        if (s.Phase != GamePhase.MainTurn) return new(false, "Cannot build settlement now.");
        var p = s.Players[seat];
        if (p.RemainingSettlements <= 0) return new(false, "No settlement pieces left.");
        if (!CanAfford(p, SettlementCost)) return new(false, "Need Wood, Clay, Sheep, and Hay.");
        if (!GetValidBuildSettlementVertices(s, seat).Contains(vertexId)) return new(false, "Invalid settlement vertex.");

        PayBank(s, p, SettlementCost);
        s.Vertices[vertexId].OwnerSeat = seat;
        p.RemainingSettlements--;
        s.AddLog($"{p.Name} built a settlement on vertex {vertexId}.");

        RecomputeLongestRoad(s);
        CheckVictory(s, seat);
        return new(true);
    }

    private static ActionResult HandleBuildCity(GameState s, int seat, int vertexId)
    {
        if (s.Phase != GamePhase.MainTurn) return new(false, "Cannot build city now.");
        var p = s.Players[seat];
        if (p.RemainingCities <= 0) return new(false, "No city pieces left.");
        if (!CanAfford(p, CityCost)) return new(false, "Need 2 Hay and 3 Rock.");
        if (!GetValidCityVertices(s, seat).Contains(vertexId)) return new(false, "Must upgrade your own settlement.");

        PayBank(s, p, CityCost);
        s.Vertices[vertexId].IsCity = true;
        p.RemainingCities--;
        p.RemainingSettlements++; // Returned to supply
        s.AddLog($"{p.Name} upgraded vertex {vertexId} to a city.");
        CheckVictory(s, seat);
        return new(true);
    }

    private static ActionResult HandleBuyDevCard(GameState s, int seat)
    {
        if (s.Phase != GamePhase.MainTurn) return new(false, "Cannot buy dev card now.");
        var p = s.Players[seat];
        if (s.DevDeck.Count == 0) return new(false, "Development card deck is empty.");
        if (!CanAfford(p, DevCardCost)) return new(false, "Need 1 Sheep, 1 Hay, and 1 Rock.");

        PayBank(s, p, DevCardCost);
        var card = s.DevDeck[^1];
        s.DevDeck.RemoveAt(s.DevDeck.Count - 1);
        p.DevCards.Add(new DevCardInstance { Type = card, BoughtOnTurn = s.TurnNumber });
        s.AddLog($"{p.Name} bought a development card.");
        CheckVictory(s, seat);
        return new(true);
    }

    private static ActionResult HandlePlayDevCard(GameState s, int seat, GameActionRequest req)
    {
        if (s.Phase is not (GamePhase.RollDice or GamePhase.MainTurn))
            return new(false, "Cannot play dev card right now.");
        if (s.PlayedDevCardThisTurn)
            return new(false, "Only 1 development card allowed per turn.");
        if (req.DevCard == null || !Enum.IsDefined(req.DevCard.Value) || req.DevCard == DevCardType.VictoryPoint)
            return new(false, "Victory point cards are revealed automatically when winning.");

        var p = s.Players[seat];
        var card = p.DevCards.FirstOrDefault(d => d.Type == req.DevCard && d.BoughtOnTurn < s.TurnNumber);
        if (card == null)
            return new(false, "No playable copy of that card (cannot play on turn bought).");

        // Validate card arguments BEFORE removing the card or setting PlayedDevCardThisTurn
        if (card.Type == DevCardType.YearOfPlenty)
        {
            if (req.Resource1 == null || req.Resource2 == null ||
                !Enum.IsDefined(req.Resource1.Value) || !Enum.IsDefined(req.Resource2.Value))
                return new(false, "Choose 2 resources for Year of Plenty.");

            int bankTotal = s.Bank.Values.Sum();
            if (bankTotal == 0)
                return new(false, "Bank has no resources left.");
            if (bankTotal == 1)
            {
                if (s.Bank[req.Resource1.Value] <= 0 && s.Bank[req.Resource2.Value] <= 0)
                    return new(false, "Requested resource is out of stock in the bank.");
            }
            else
            {
                bool enough = req.Resource1 == req.Resource2
                    ? s.Bank[req.Resource1.Value] >= 2
                    : s.Bank[req.Resource1.Value] >= 1 && s.Bank[req.Resource2.Value] >= 1;
                if (!enough)
                    return new(false, "Requested resource is out of stock in the bank.");
            }
        }
        else if (card.Type == DevCardType.Monopoly)
        {
            if (req.Resource1 == null || !Enum.IsDefined(req.Resource1.Value))
                return new(false, "Choose a resource for Monopoly.");
        }

        p.DevCards.Remove(card);
        s.PlayedDevCardThisTurn = true;
        var resumePhase = s.Phase;

        switch (card.Type)
        {
            case DevCardType.Knight:
                p.PlayedKnights++;
                s.AddLog($"{p.Name} played a Knight ({p.PlayedKnights} total).");
                RecomputeLargestArmy(s);
                if (CheckVictory(s, seat)) return new(true);
                s.PhaseAfterRobber = resumePhase;
                s.Phase = GamePhase.MoveRobber;
                return new(true);

            case DevCardType.RoadBuilding:
                int allowed = Math.Min(2, p.RemainingRoads);
                if (allowed == 0 || GetValidRoadEdges(s, seat).Count == 0)
                {
                    s.AddLog($"{p.Name} played Road Building (no legal placements).");
                    return new(true);
                }
                s.FreeRoadsRemaining = allowed;
                s.PhaseAfterRoadBuilding = resumePhase;
                s.Phase = GamePhase.RoadBuilding;
                s.AddLog($"{p.Name} played Road Building ({allowed} free roads).");
                return new(true);

            case DevCardType.YearOfPlenty:
                foreach (var r in new[] { req.Resource1!.Value, req.Resource2!.Value })
                {
                    if (s.Bank[r] > 0) { s.Bank[r]--; p.Hand[r]++; }
                }
                s.AddLog($"{p.Name} played Year of Plenty ({ResourceDisplayName(req.Resource1!.Value)}, {ResourceDisplayName(req.Resource2!.Value)}).");
                return new(true);

            case DevCardType.Monopoly:
                var target = req.Resource1!.Value;
                int stolenTotal = 0;
                foreach (var other in s.Players.Where(o => o.Seat != seat))
                {
                    stolenTotal += other.Hand[target];
                    other.Hand[target] = 0;
                }
                p.Hand[target] += stolenTotal;
                s.AddLog($"{p.Name} played Monopoly on {ResourceDisplayName(target)} (claimed {stolenTotal}).");
                return new(true);

            default:
                return new(false, "Unsupported card.");
        }
    }

    private static ActionResult HandleMaritimeTrade(GameState s, int seat, ResourceType? give, ResourceType? receive)
    {
        if (s.Phase != GamePhase.MainTurn) return new(false, "Trade only during your main turn.");
        if (give == null || receive == null || !Enum.IsDefined(give.Value) || !Enum.IsDefined(receive.Value) || give == receive)
            return new(false, "Pick two distinct resources.");

        var p = s.Players[seat];
        int rate = GetBestPortRates(s, seat)[give.Value];
        if (p.Hand[give.Value] < rate) return new(false, $"Need {rate} {ResourceDisplayName(give.Value)} to trade.");
        if (s.Bank[receive.Value] < 1) return new(false, $"Bank is out of {ResourceDisplayName(receive.Value)}.");

        p.Hand[give.Value] -= rate;
        s.Bank[give.Value] += rate;
        s.Bank[receive.Value]--;
        p.Hand[receive.Value]++;
        s.AddLog($"{p.Name} traded {rate} {ResourceDisplayName(give.Value)} for 1 {ResourceDisplayName(receive.Value)} (bank/port).");
        return new(true);
    }

    private static ActionResult HandleOfferTrade(GameState s, int seat, Dictionary<ResourceType, int>? give, Dictionary<ResourceType, int>? want)
    {
        if (s.Phase != GamePhase.MainTurn) return new(false, "Trade only during main turn.");
        if (s.ActiveTrades.Count >= 3) return new(false, "Maximum of 3 open trade offers allowed at once.");
        if (give == null || want == null) return new(false, "Specify give and want resources.");
        if (give.Keys.Any(k => !Enum.IsDefined(k)) || want.Keys.Any(k => !Enum.IsDefined(k)))
            return new(false, "Invalid resource type.");

        var p = s.Players[seat];
        int gTotal = 0, wTotal = 0;
        foreach (var r in AllResources)
        {
            give.TryGetValue(r, out int g);
            want.TryGetValue(r, out int w);
            if (g < 0 || w < 0) return new(false, "Negative counts disallowed.");
            if (w > 19) return new(false, "Cannot request more than 19 of a resource.");
            if (g > 0 && w > 0) return new(false, "Cannot offer and request the same resource.");
            if (g > p.Hand[r]) return new(false, $"Insufficient {ResourceDisplayName(r)} to offer.");
            gTotal += g; wTotal += w;
        }
        if (gTotal == 0 || wTotal == 0) return new(false, "Both sides of a trade must be non-empty.");

        var offer = new TradeOffer
        {
            Id = s.NextTradeOfferId++,
            FromSeat = seat,
            Give = give.Where(kv => kv.Value > 0).ToDictionary(kv => kv.Key, kv => kv.Value),
            Want = want.Where(kv => kv.Value > 0).ToDictionary(kv => kv.Key, kv => kv.Value),
            Responses = s.Players.Where(o => o.Seat != seat).ToDictionary(o => o.Seat, _ => (bool?)null)
        };
        s.ActiveTrades.Add(offer);
        if (p.IsBot) s.BotProposedTradeThisTurn = true;
        s.AddLog($"{p.Name} posted trade #{offer.Id}.");
        return new(true);
    }

    private static ActionResult HandleRespondTrade(GameState s, int actorSeat, int offerId, bool accept)
    {
        if (s.Phase != GamePhase.MainTurn) return new(false, "Trades are only active during a main turn.");
        var offer = s.ActiveTrades.FirstOrDefault(t => t.Id == offerId);
        if (offer == null || offer.FromSeat == actorSeat || !offer.Responses.ContainsKey(actorSeat))
            return new(false, "Trade offer unavailable.");
        if (offer.Responses[actorSeat] != null)
            return new(false, "You have already responded to this trade.");
        if (accept)
        {
            var p = s.Players[actorSeat];
            if (offer.Want.Any(kv => p.Hand[kv.Key] < kv.Value))
                return new(false, "You lack the requested resources.");
        }
        offer.Responses[actorSeat] = accept;
        s.AddLog($"{s.Players[actorSeat].Name} {(accept ? "accepted" : "declined")} trade #{offerId}.");
        return new(true);
    }

    private static ActionResult HandleExecuteTrade(GameState s, int seat, int offerId, int targetSeat)
    {
        if (s.Phase != GamePhase.MainTurn) return new(false, "Not in main turn.");
        var offer = s.ActiveTrades.FirstOrDefault(t => t.Id == offerId && t.FromSeat == seat);
        if (offer == null) return new(false, "Offer not found.");
        if (!offer.Responses.TryGetValue(targetSeat, out var resp) || resp != true)
            return new(false, "That player has not accepted.");

        var from = s.Players[seat];
        var to = s.Players[targetSeat];
        if (offer.Give.Any(kv => from.Hand[kv.Key] < kv.Value) || offer.Want.Any(kv => to.Hand[kv.Key] < kv.Value))
            return new(false, "Resources changed; trade no longer valid.");

        foreach (var (r, q) in offer.Give) { from.Hand[r] -= q; to.Hand[r] += q; }
        foreach (var (r, q) in offer.Want) { to.Hand[r] -= q; from.Hand[r] += q; }

        s.ActiveTrades.Remove(offer);
        s.AddLog($"{from.Name} traded with {to.Name}.");
        return new(true);
    }

    private static ActionResult HandleCancelTrade(GameState s, int actorSeat, int offerId)
    {
        var offer = s.ActiveTrades.FirstOrDefault(t => t.Id == offerId && t.FromSeat == actorSeat);
        if (offer == null) return new(false, "Trade offer not found.");
        s.ActiveTrades.Remove(offer);
        return new(true);
    }

    private static ActionResult HandleEndTurn(GameState s, int seat)
    {
        if (s.Phase != GamePhase.MainTurn) return new(false, "Finish your turn actions before ending turn.");
        s.ActiveTrades.Clear();
        s.LastPayouts.Clear();
        s.PlayedDevCardThisTurn = false;
        s.BotProposedTradeThisTurn = false;
        s.TurnNumber++;
        s.CurrentSeat = (seat + 1) % s.Players.Count;
        s.Phase = GamePhase.RollDice;
        CheckVictory(s, s.CurrentSeat);
        return new(true);
    }

    private static void RecomputeLongestRoad(GameState s)
    {
        int? prev = s.LongestRoadSeat;
        var lengths = new Dictionary<int, int>();
        foreach (var p in s.Players)
        {
            int len = ComputeLongestRoadForSeat(s, p.Seat);
            lengths[p.Seat] = len;
            p.LongestRoadLength = len;
        }

        int maxLen = lengths.Values.Max();
        if (maxLen < 5)
        {
            s.LongestRoadSeat = null;
            if (prev != null)
                s.AddLog($"{s.Players[prev.Value].Name} lost Longest Road.");
            return;
        }

        var leaders = lengths.Where(kv => kv.Value == maxLen).Select(kv => kv.Key).ToList();
        if (prev != null && leaders.Contains(prev.Value)) return;

        s.LongestRoadSeat = leaders.Count == 1 ? leaders[0] : null;
        if (s.LongestRoadSeat != null && s.LongestRoadSeat != prev)
            s.AddLog($"{s.Players[s.LongestRoadSeat.Value].Name} holds Longest Road ({maxLen}).");
        else if (prev != null && s.LongestRoadSeat == null)
            s.AddLog($"Longest Road is now contested (tied at {maxLen}).");
    }

    private static int ComputeLongestRoadForSeat(GameState s, int seat)
    {
        var playerEdges = s.Edges.Where(e => e.OwnerSeat == seat).ToList();
        if (playerEdges.Count == 0) return 0;

        var adj = new Dictionary<int, List<Edge>>();
        foreach (var e in playerEdges)
        {
            if (!adj.ContainsKey(e.VertexA)) adj[e.VertexA] = [];
            if (!adj.ContainsKey(e.VertexB)) adj[e.VertexB] = [];
            adj[e.VertexA].Add(e);
            adj[e.VertexB].Add(e);
        }

        int best = 0;
        var used = new HashSet<int>();

        void Dfs(int vId, int depth)
        {
            if (depth > best) best = depth;
            if (!adj.TryGetValue(vId, out var edges)) return;
            foreach (var e in edges)
            {
                if (used.Contains(e.Id)) continue;
                int nextV = e.VertexA == vId ? e.VertexB : e.VertexA;
                used.Add(e.Id);
                var owner = s.Vertices[nextV].OwnerSeat;
                if (owner != null && owner != seat)
                {
                    if (depth + 1 > best) best = depth + 1;
                }
                else
                {
                    Dfs(nextV, depth + 1);
                }
                used.Remove(e.Id);
            }
        }

        foreach (var startV in adj.Keys) Dfs(startV, 0);
        return best;
    }

    private static void RecomputeLargestArmy(GameState s)
    {
        int maxK = s.Players.Max(p => p.PlayedKnights);
        if (maxK < 3) { s.LargestArmySeat = null; return; }
        var leaders = s.Players.Where(p => p.PlayedKnights == maxK).Select(p => p.Seat).ToList();
        if (s.LargestArmySeat != null && leaders.Contains(s.LargestArmySeat.Value)) return;
        s.LargestArmySeat = leaders.Count == 1 ? leaders[0] : null;
        if (s.LargestArmySeat != null)
            s.AddLog($"{s.Players[s.LargestArmySeat.Value].Name} holds Largest Army ({maxK} knights).");
    }

    private static bool CheckVictory(GameState s, int seat)
    {
        if (GetTotalVp(s, seat) >= 10)
        {
            s.Phase = GamePhase.GameOver;
            s.WinnerSeat = seat;
            s.AddLog($"{s.Players[seat].Name} WINS with {GetTotalVp(s, seat)} victory points!");
            return true;
        }
        return false;
    }

    public static ClientGameView ProjectForSeat(GameState s, int viewerSeat)
    {
        bool isMyTurn = s.CurrentSeat == viewerSeat;
        var validVertices = new List<int>();
        var validCityVertices = new List<int>();
        var validEdges = new List<int>();
        var validRobberHexes = new List<int>();

        if (isMyTurn)
        {
            switch (s.Phase)
            {
                case GamePhase.SetupSettlement:
                    validVertices = GetValidSetupSettlementVertices(s);
                    break;
                case GamePhase.SetupRoad:
                    var newSettle = s.Vertices.FirstOrDefault(v =>
                        v.OwnerSeat == viewerSeat && !v.AdjacentEdgeIds.Any(aid => s.Edges[aid].OwnerSeat == viewerSeat));
                    if (newSettle != null) validEdges = GetValidRoadEdges(s, viewerSeat, newSettle.Id);
                    break;
                case GamePhase.RoadBuilding:
                    validEdges = GetValidRoadEdges(s, viewerSeat);
                    break;
                case GamePhase.MoveRobber:
                    validRobberHexes = s.Hexes.Where(h => h.Id != s.RobberHexId).Select(h => h.Id).ToList();
                    break;
                case GamePhase.MainTurn:
                    var me = s.Players[viewerSeat];
                    if (CanAfford(me, RoadCost)) validEdges = GetValidRoadEdges(s, viewerSeat);
                    if (CanAfford(me, SettlementCost)) validVertices = GetValidBuildSettlementVertices(s, viewerSeat);
                    if (CanAfford(me, CityCost)) validCityVertices = GetValidCityVertices(s, viewerSeat);
                    break;
            }
        }

        return new ClientGameView
        {
            GameId = s.GameId,
            MySeat = viewerSeat,
            Hexes = s.Hexes,
            Vertices = s.Vertices.Select(v => new Vertex
            {
                Id = v.Id,
                X = v.X,
                Y = v.Y,
                AdjacentHexIds = v.AdjacentHexIds,
                AdjacentVertexIds = v.AdjacentVertexIds,
                AdjacentEdgeIds = v.AdjacentEdgeIds,
                Harbor = v.Harbor,
                OwnerSeat = v.OwnerSeat,
                IsCity = v.IsCity
            }).ToList(),
            Edges = s.Edges.Select(e => new Edge
            {
                Id = e.Id,
                VertexA = e.VertexA,
                VertexB = e.VertexB,
                AdjacentHexIds = e.AdjacentHexIds,
                OwnerSeat = e.OwnerSeat
            }).ToList(),
            Harbors = s.Harbors,
            Bank = new Dictionary<ResourceType, int>(s.Bank),
            DevDeckCount = s.DevDeck.Count,
            RobberHexId = s.RobberHexId,
            Phase = s.Phase,
            CurrentSeat = s.CurrentSeat,
            TurnNumber = s.TurnNumber,
            LastDie1 = s.LastDie1,
            LastDie2 = s.LastDie2,
            RollSequence = s.RollSequence,
            LastPayouts = [.. s.LastPayouts],
            PlayedDevCardThisTurn = s.PlayedDevCardThisTurn,
            FreeRoadsRemaining = s.FreeRoadsRemaining,
            PendingDiscardSeats = [.. s.PendingDiscardSeats],
            StealCandidateSeats = [.. s.StealCandidateSeats],
            OrderRolls = s.OrderRolls.Values.OrderBy(r => r.Sequence).ToList(),
            LongestRoadSeat = s.LongestRoadSeat,
            LargestArmySeat = s.LargestArmySeat,
            WinnerSeat = s.WinnerSeat,
            ActiveTrades = s.ActiveTrades.Select(t => new TradeOffer
            {
                Id = t.Id,
                FromSeat = t.FromSeat,
                Give = new Dictionary<ResourceType, int>(t.Give),
                Want = new Dictionary<ResourceType, int>(t.Want),
                Responses = new Dictionary<int, bool?>(t.Responses)
            }).ToList(),
            LastAction = s.LastAction == null ? null : new GameActionEvent
            {
                Sequence = s.LastAction.Sequence,
                Seat = s.LastAction.Seat,
                PlayerName = s.LastAction.PlayerName,
                PlayerColor = s.LastAction.PlayerColor,
                Kind = s.LastAction.Kind,
                Summary = s.LastAction.Summary,
                VertexId = s.LastAction.VertexId,
                EdgeId = s.LastAction.EdgeId,
                HexId = s.LastAction.HexId,
                VpDelta = s.LastAction.VpDelta
            },
            TurnDeadlineUtc = s.TurnDeadlineUtc,
            Logs = [.. s.Logs],
            ValidVertexIds = validVertices,
            ValidEdgeIds = validEdges,
            ValidCityVertexIds = validCityVertices,
            ValidRobberHexIds = validRobberHexes,
            Players = s.Players.Select(p =>
            {
                bool reveal = p.Seat == viewerSeat || s.Phase == GamePhase.GameOver;
                return new ClientPlayerView
                {
                    Seat = p.Seat,
                    UserId = p.UserId,
                    Name = p.Name,
                    Color = p.Color,
                    AvatarId = p.AvatarId,
                    IsBot = p.IsBot,
                    BotDifficulty = p.BotDifficulty,
                    IsMe = p.Seat == viewerSeat,
                    ResourceCount = p.TotalCards,
                    Hand = reveal ? new Dictionary<ResourceType, int>(p.Hand) : null,
                    DevCardCount = p.DevCards.Count,
                    DevCards = reveal ? [.. p.DevCards] : null,
                    PlayedKnights = p.PlayedKnights,
                    RemainingRoads = p.RemainingRoads,
                    RemainingSettlements = p.RemainingSettlements,
                    RemainingCities = p.RemainingCities,
                    LongestRoadLength = p.LongestRoadLength,
                    PublicVp = GetPublicVp(s, p.Seat),
                    PrivateVp = reveal ? GetTotalVp(s, p.Seat) : null,
                    SettlementCount = s.Vertices.Count(v => v.OwnerSeat == p.Seat && !v.IsCity),
                    CityCount = s.Vertices.Count(v => v.OwnerSeat == p.Seat && v.IsCity),
                    VpCardCount = reveal ? p.DevCards.Count(d => d.Type == DevCardType.VictoryPoint) : null,
                    BestPortRates = p.Seat == viewerSeat ? GetBestPortRates(s, p.Seat) : null
                };
            }).ToList()
        };
    }
}