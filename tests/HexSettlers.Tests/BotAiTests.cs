using System.Diagnostics;
using HexSettlers.Api.Game;
using Xunit;
using Xunit.Abstractions;

namespace HexSettlers.Tests;

public class BotAiTests(ITestOutputHelper output)
{
    private static int Pips(int token) => token switch
    {
        2 or 12 => 1,
        3 or 11 => 2,
        4 or 10 => 3,
        5 or 9 => 4,
        6 or 8 => 5,
        _ => 0
    };

    private static GameState CreateMainTurnGame(int seed, BotDifficulty botDiff)
    {
        var rng = new Random(seed);
        var s = CatanEngine.CreateGame($"bot-{seed}",
        [
            (1, "Human", false, BotDifficulty.Medium),
            (null, "Bot", true, botDiff)
        ], rng);

        while (s.Phase is GamePhase.SetupSettlement or GamePhase.SetupRoad)
        {
            int seat = s.CurrentSeat;
            if (s.Phase == GamePhase.SetupSettlement)
            {
                var v = CatanEngine.GetValidSetupSettlementVertices(s)[0];
                Assert.True(CatanEngine.ApplyAction(s, seat, new GameActionRequest { Type = "PlaceSetupSettlement", VertexId = v }, rng).Ok);
            }
            else
            {
                var newSettle = s.Vertices.First(v =>
                    v.OwnerSeat == seat && !v.AdjacentEdgeIds.Any(aid => s.Edges[aid].OwnerSeat == seat));
                var e = CatanEngine.GetValidRoadEdges(s, seat, newSettle.Id)[0];
                Assert.True(CatanEngine.ApplyAction(s, seat, new GameActionRequest { Type = "PlaceSetupRoad", EdgeId = e }, rng).Ok);
            }
        }

        s.Phase = GamePhase.MainTurn;
        s.TurnNumber = 4;
        s.CurrentSeat = 0;
        return s;
    }

    private static void ClearBoardOwnership(GameState s)
    {
        foreach (var v in s.Vertices)
        {
            v.OwnerSeat = null;
            v.IsCity = false;
            v.Harbor = null;
        }
        foreach (var e in s.Edges)
            e.OwnerSeat = null;
        foreach (var p in s.Players)
        {
            p.RemainingSettlements = 5;
            p.RemainingCities = 4;
            p.RemainingRoads = 15;
            p.LongestRoadLength = 0;
            p.PlayedKnights = 0;
            p.DevCards.Clear();
            foreach (var r in CatanEngine.AllResources)
                p.Hand[r] = 0;
        }
        foreach (var r in CatanEngine.AllResources)
            s.Bank[r] = 19;
        s.LongestRoadSeat = null;
        s.LargestArmySeat = null;
        s.PlayedDevCardThisTurn = false;
        s.BotProposedTradeThisTurn = false;
        s.ActiveTrades.Clear();
        s.PendingDiscardSeats.Clear();
        s.StealCandidateSeats.Clear();
    }

    private static List<int>? FindSimpleEdgePath(
        GameState s,
        int startVertex,
        int targetEdgeCount,
        HashSet<int> forbiddenVertices)
    {
        var usedVertices = new HashSet<int> { startVertex };
        var path = new List<int>(targetEdgeCount);

        bool Dfs(int curr)
        {
            if (path.Count == targetEdgeCount) return true;
            foreach (var eid in s.Vertices[curr].AdjacentEdgeIds)
            {
                var e = s.Edges[eid];
                int next = e.VertexA == curr ? e.VertexB : e.VertexA;
                if (usedVertices.Contains(next) || forbiddenVertices.Contains(next)) continue;
                usedVertices.Add(next);
                path.Add(eid);
                if (Dfs(next)) return true;
                path.RemoveAt(path.Count - 1);
                usedVertices.Remove(next);
            }
            return false;
        }

        if (forbiddenVertices.Contains(startVertex)) return null;
        return Dfs(startVertex) ? path : null;
    }

    private static List<int> PathVertices(GameState s, int startVertex, List<int> edges)
    {
        var verts = new List<int> { startVertex };
        int curr = startVertex;
        foreach (var eid in edges)
        {
            var e = s.Edges[eid];
            curr = e.VertexA == curr ? e.VertexB : e.VertexA;
            verts.Add(curr);
        }
        return verts;
    }

    private static int FindDistantVertex(GameState s, IEnumerable<int> avoidVertices, int minGraphDist = 2)
    {
        var avoidSet = avoidVertices.ToHashSet();
        var dist = new Dictionary<int, int>();
        var queue = new Queue<int>();
        foreach (var av in avoidSet)
        {
            dist[av] = 0;
            queue.Enqueue(av);
        }
        while (queue.Count > 0)
        {
            var u = queue.Dequeue();
            foreach (var v in s.Vertices[u].AdjacentVertexIds)
            {
                if (dist.ContainsKey(v)) continue;
                dist[v] = dist[u] + 1;
                queue.Enqueue(v);
            }
        }
        return s.Vertices
            .Where(v => v.OwnerSeat == null && (!dist.TryGetValue(v.Id, out var d) || d >= minGraphDist))
            .OrderByDescending(v => dist.TryGetValue(v.Id, out var d) ? d : 99)
            .First().Id;
    }

    private static void PlaceBuildingDirect(GameState s, int seat, int vertexId, bool isCity)
    {
        var v = s.Vertices[vertexId];
        v.OwnerSeat = seat;
        v.IsCity = isCity;
        if (isCity) s.Players[seat].RemainingCities--;
        else s.Players[seat].RemainingSettlements--;
    }

    private static (GameState State, long ExpertTicks, int ExpertCalls, int Actions) RunFullBotGame(
        string gameId,
        int seed,
        BotDifficulty[] seatDiffs,
        int maxTurns = 250,
        int maxActions = 4000)
    {
        var rng = new Random(seed);
        var seats = seatDiffs
            .Select((d, i) => ((int?)null, $"{d}-{i}", true, d))
            .ToList();
        var s = CatanEngine.CreateGame(gameId, seats, rng);

        long expertTicks = 0;
        int expertCalls = 0;
        int actions = 0;

        while (s.Phase != GamePhase.GameOver)
        {
            Assert.True(s.TurnNumber <= maxTurns,
                $"Game {gameId} exceeded turn cap ({maxTurns}) at turn {s.TurnNumber}, phase {s.Phase}.");
            Assert.True(actions < maxActions,
                $"Game {gameId} exceeded action cap ({maxActions}) at turn {s.TurnNumber}, phase {s.Phase}.");

            var actingSeatHint = s.CurrentSeat;
            bool isExpertTurn = actingSeatHint >= 0 && actingSeatHint < s.Players.Count &&
                                s.Players[actingSeatHint].BotDifficulty == BotDifficulty.Hard &&
                                s.PendingDiscardSeats.Count == 0 &&
                                s.ActiveTrades.Count == 0;

            var sw = isExpertTurn ? Stopwatch.StartNew() : null;
            var next = BotAI.ChooseNextAction(s, rng);
            if (sw != null)
            {
                sw.Stop();
                expertTicks += sw.ElapsedTicks;
                expertCalls++;
            }

            Assert.NotNull(next);
            var (seat, action) = next!.Value;
            Assert.NotEqual("WAIT_TRADE", action.Type);

            var res = CatanEngine.ApplyAction(s, seat, action, rng);
            Assert.True(res.Ok,
                $"Illegal bot action in {gameId} T{s.TurnNumber} phase={s.Phase} seat={seat} diff={s.Players[seat].BotDifficulty} type={action.Type}: {res.Error}");
            actions++;
        }

        Assert.NotNull(s.WinnerSeat);
        return (s, expertTicks, expertCalls, actions);
    }

    // =====================================================================
    // Existing Tests (Preserved Intact)
    // =====================================================================

    [Theory]
    [InlineData(BotDifficulty.Medium)]
    [InlineData(BotDifficulty.Hard)]
    public void EvaluateTrade_AcceptsTradeCompletingGoal_AndDeclinesTradeHurtingGoal(BotDifficulty diff)
    {
        var s = CreateMainTurnGame(seed: 11, diff);
        var rng = new Random(11);
        var human = s.Players[0];
        var bot = s.Players[1];

        foreach (var r in CatanEngine.AllResources)
        {
            human.Hand[r] = 0;
            bot.Hand[r] = 0;
        }
        // Bot is 1 Ore away from a City (has 2 Ore, 2 Grain, 2 surplus Lumber)
        bot.Hand[ResourceType.Ore] = 2;
        bot.Hand[ResourceType.Grain] = 2;
        bot.Hand[ResourceType.Lumber] = 2;
        human.Hand[ResourceType.Ore] = 1;
        human.Hand[ResourceType.Wool] = 1;

        // Beneficial trade: Human gives 1 Ore (completes City!) for 1 surplus Lumber -> ACCEPT
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "OfferTrade",
            Give = new() { [ResourceType.Ore] = 1 },
            Want = new() { [ResourceType.Lumber] = 1 }
        }, rng).Ok);
        var goodMove = BotAI.ChooseNextAction(s, rng);
        Assert.NotNull(goodMove);
        Assert.Equal("RespondTrade", goodMove!.Value.Action.Type);
        Assert.True(goodMove.Value.Action.Accept);

        // Clear and test harmful trade: Human offers Wool for Bot's needed Grain -> DECLINE
        s.ActiveTrades.Clear();
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "OfferTrade",
            Give = new() { [ResourceType.Wool] = 1 },
            Want = new() { [ResourceType.Grain] = 1 }
        }, rng).Ok);
        var badMove = BotAI.ChooseNextAction(s, rng);
        Assert.NotNull(badMove);
        Assert.Equal("RespondTrade", badMove!.Value.Action.Type);
        Assert.False(badMove.Value.Action.Accept);
    }

    [Fact]
    public void ExpertBot_DeniesOneForOneTradeToLeaderAtEightPlusVp()
    {
        var s = CreateMainTurnGame(seed: 12, BotDifficulty.Hard);
        var rng = new Random(12);
        var human = s.Players[0];
        var bot = s.Players[1];

        // Give Human 8+ public VP (2 settlements already placed + 6 VP via Cities/Longest Road)
        foreach (var v in s.Vertices.Where(v => v.OwnerSeat == 0))
            v.IsCity = true;
        s.LongestRoadSeat = 0;
        s.LargestArmySeat = 0;
        Assert.True(CatanEngine.GetPublicVp(s, 0) >= 8);

        foreach (var r in CatanEngine.AllResources)
        {
            human.Hand[r] = 0;
            bot.Hand[r] = 0;
        }
        bot.Hand[ResourceType.Ore] = 2;
        bot.Hand[ResourceType.Grain] = 2;
        bot.Hand[ResourceType.Lumber] = 2;
        human.Hand[ResourceType.Ore] = 1;

        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "OfferTrade",
            Give = new() { [ResourceType.Ore] = 1 },
            Want = new() { [ResourceType.Lumber] = 1 }
        }, rng).Ok);

        var move = BotAI.ChooseNextAction(s, rng);
        Assert.NotNull(move);
        Assert.Equal("RespondTrade", move!.Value.Action.Type);
        Assert.False(move.Value.Action.Accept);
    }

    [Theory]
    [InlineData(BotDifficulty.Medium)]
    [InlineData(BotDifficulty.Hard)]
    public void BotAI_GoalDrivenMaritimeTrade_TradesForNeededThirdOreEvenWhenHandHasTwo(BotDifficulty diff)
    {
        var s = CreateMainTurnGame(seed: 13, diff);
        var rng = new Random(13);
        s.CurrentSeat = 1;
        var bot = s.Players[1];

        foreach (var r in CatanEngine.AllResources)
        {
            bot.Hand[r] = 0;
            s.Bank[r] = 10;
        }
        bot.Hand[ResourceType.Lumber] = 4;
        bot.Hand[ResourceType.Ore] = 2;
        bot.Hand[ResourceType.Grain] = 2;

        var tradeMove = BotAI.ChooseNextAction(s, rng);
        Assert.NotNull(tradeMove);
        Assert.Equal("MaritimeTrade", tradeMove!.Value.Action.Type);
        Assert.Equal(ResourceType.Lumber, tradeMove.Value.Action.GiveResource);
        Assert.Equal(ResourceType.Ore, tradeMove.Value.Action.ReceiveResource);

        Assert.True(CatanEngine.ApplyAction(s, 1, tradeMove.Value.Action, rng).Ok);

        var buildMove = BotAI.ChooseNextAction(s, rng);
        Assert.NotNull(buildMove);
        Assert.Equal("BuildCity", buildMove!.Value.Action.Type);
    }

    [Fact]
    public void ExpertBot_PlaysPreRollKnightWhenBlocked_AndOutscoresRookieOnSetup()
    {
        // Pre-roll Knight check
        var s = CreateMainTurnGame(seed: 14, BotDifficulty.Hard);
        s.CurrentSeat = 1;
        s.Phase = GamePhase.RollDice;
        var bot = s.Players[1];
        bot.DevCards.Add(new DevCardInstance { Type = DevCardType.Knight, BoughtOnTurn = 1 });

        var botHex = s.Hexes.First(h => h.NumberToken >= 4 && h.VertexIds.Any(vid => s.Vertices[vid].OwnerSeat == 1));
        s.RobberHexId = botHex.Id;

        var move = BotAI.ChooseNextAction(s, new Random(14));
        Assert.NotNull(move);
        Assert.Equal("PlayDevCard", move!.Value.Action.Type);
        Assert.Equal(DevCardType.Knight, move.Value.Action.DevCard);

        // Setup pip average comparison (Expert vs Rookie across 15 random seeds)
        int expertTotalPips = 0;
        int rookieTotalPips = 0;
        for (int seed = 1; seed <= 15; seed++)
        {
            var r1 = new Random(seed);
            var gsExpert = CatanEngine.CreateGame($"exp-{seed}",
                [(null, "E", true, BotDifficulty.Hard), (null, "E2", true, BotDifficulty.Hard)], r1);
            var eMove = BotAI.ChooseNextAction(gsExpert, r1);
            expertTotalPips += gsExpert.Vertices[eMove!.Value.Action.VertexId!.Value]
                .AdjacentHexIds.Sum(h => Pips(gsExpert.Hexes[h].NumberToken));

            var r2 = new Random(seed);
            var gsRookie = CatanEngine.CreateGame($"rk-{seed}",
                [(null, "R", true, BotDifficulty.Easy), (null, "R2", true, BotDifficulty.Easy)], r2);
            var rkMove = BotAI.ChooseNextAction(gsRookie, r2);
            rookieTotalPips += gsRookie.Vertices[rkMove!.Value.Action.VertexId!.Value]
                .AdjacentHexIds.Sum(h => Pips(gsRookie.Hexes[h].NumberToken));
        }

        Assert.True(expertTotalPips > rookieTotalPips,
            $"Expected Expert setup pips ({expertTotalPips}) > Rookie setup pips ({rookieTotalPips}).");
    }

    [Fact]
    public void ApplyAction_RecordsLastActionTelemetry_WithoutLeakingHiddenDevCards_AndClonesOnProjection()
    {
        var s = CreateMainTurnGame(seed: 19, BotDifficulty.Hard);
        var rng = new Random(19);
        s.CurrentSeat = 0;
        var p0 = s.Players[0];

        // 1. Upgrade a settlement to a City -> VpDelta == 1, VertexId set
        var cityV = CatanEngine.GetValidCityVertices(s, 0)[0];
        p0.Hand[ResourceType.Grain] = 2;
        p0.Hand[ResourceType.Ore] = 3;
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "BuildCity", VertexId = cityV }, rng).Ok);
        Assert.NotNull(s.LastAction);
        Assert.Equal("BuildCity", s.LastAction!.Kind);
        Assert.Equal(cityV, s.LastAction.VertexId);
        Assert.Equal(1, s.LastAction.VpDelta);
        Assert.Contains("City", s.LastAction.Summary);

        // 2. Buy a Dev Card -> VpDelta == 0 and does NOT leak card type (even if VictoryPoint)
        p0.Hand[ResourceType.Wool] = 1;
        p0.Hand[ResourceType.Grain] = 1;
        p0.Hand[ResourceType.Ore] = 1;
        s.DevDeck.Clear();
        s.DevDeck.Add(DevCardType.VictoryPoint);
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "BuyDevCard" }, rng).Ok);
        Assert.Equal("BuyDevCard", s.LastAction!.Kind);
        Assert.Equal(0, s.LastAction.VpDelta);
        Assert.DoesNotContain("Victory", s.LastAction.Summary, StringComparison.OrdinalIgnoreCase);

        // 3. Projection isolates LastAction from post-projection mutation
        var view = CatanEngine.ProjectForSeat(s, 1);
        Assert.NotNull(view.LastAction);
        var projectedSeq = view.LastAction!.Sequence;
        s.LastAction.Summary = "MUTATED";
        Assert.NotEqual("MUTATED", view.LastAction.Summary);
        Assert.Equal(projectedSeq, view.LastAction.Sequence);
    }

    [Fact]
    public void ChooseFallbackActionForSeat_ReturnsLegalMovesAcrossPhases()
    {
        var rng = new Random(21);
        var s = CatanEngine.CreateGame("afk-test",
        [
            (1, "Human", false, BotDifficulty.Medium),
            (null, "Bot", true, BotDifficulty.Medium)
        ], rng);

        // SetupSettlement
        Assert.Equal(GamePhase.SetupSettlement, s.Phase);
        var s1 = BotAI.ChooseFallbackActionForSeat(s, 0, rng);
        Assert.NotNull(s1);
        Assert.True(CatanEngine.ApplyAction(s, 0, s1!, rng).Ok);

        // SetupRoad
        Assert.Equal(GamePhase.SetupRoad, s.Phase);
        var s2 = BotAI.ChooseFallbackActionForSeat(s, 0, rng);
        Assert.NotNull(s2);
        Assert.True(CatanEngine.ApplyAction(s, 0, s2!, rng).Ok);

        // Move to MainTurn RollDice
        s.CurrentSeat = 0;
        s.Phase = GamePhase.RollDice;
        Assert.Equal("RollDice", BotAI.ChooseFallbackActionForSeat(s, 0, rng)?.Type);

        // MainTurn -> EndTurn
        s.Phase = GamePhase.MainTurn;
        Assert.Equal("EndTurn", BotAI.ChooseFallbackActionForSeat(s, 0, rng)?.Type);

        // Discard
        s.Phase = GamePhase.Discard;
        s.PendingDiscardSeats = [0];
        s.Players[0].Hand[ResourceType.Lumber] = 8;
        var disc = BotAI.ChooseFallbackActionForSeat(s, 0, rng);
        Assert.NotNull(disc);
        Assert.Equal("Discard", disc!.Type);
        Assert.True(CatanEngine.ApplyAction(s, 0, disc, rng).Ok);

        // MoveRobber & Steal
        s.Phase = GamePhase.MoveRobber;
        var rob = BotAI.ChooseFallbackActionForSeat(s, 0, rng);
        Assert.Equal("MoveRobber", rob?.Type);
        s.Phase = GamePhase.Steal;
        s.StealCandidateSeats = [1];
        Assert.Equal("Steal", BotAI.ChooseFallbackActionForSeat(s, 0, rng)?.Type);
    }

    [Fact]
    public void ProjectForSeat_PopulatesVpBreakdown_AndHidesOpponentVpCardsUntilGameOver()
    {
        var s = CreateMainTurnGame(seed: 22, BotDifficulty.Hard);
        var p0 = s.Players[0];
        var p1 = s.Players[1];
        s.Vertices.First(v => v.OwnerSeat == 0).IsCity = true;
        p0.DevCards.Add(new DevCardInstance { Type = DevCardType.VictoryPoint, BoughtOnTurn = 1 });
        p1.DevCards.Add(new DevCardInstance { Type = DevCardType.VictoryPoint, BoughtOnTurn = 1 });

        var viewDuringPlay = CatanEngine.ProjectForSeat(s, 0);
        var meView = viewDuringPlay.Players[0];
        var oppView = viewDuringPlay.Players[1];

        Assert.Equal(1, meView.SettlementCount);
        Assert.Equal(1, meView.CityCount);
        Assert.Equal(1, meView.VpCardCount);
        Assert.Null(oppView.VpCardCount);

        s.Phase = GamePhase.GameOver;
        var viewGameOver = CatanEngine.ProjectForSeat(s, 0);
        Assert.Equal(1, viewGameOver.Players[1].VpCardCount);
    }

    [Fact]
    public void IntermediateBot_ProposesFairTradeToHuman_WhenCloseToCity()
    {
        var s = CreateMainTurnGame(seed: 23, BotDifficulty.Medium);
        var rng = new Random(23);
        s.CurrentSeat = 1;
        var human = s.Players[0];
        var bot = s.Players[1];

        foreach (var r in CatanEngine.AllResources)
        {
            human.Hand[r] = 0;
            bot.Hand[r] = 0;
            s.Bank[r] = 10;
        }
        // Bot is 1 Ore away from a City with 1 surplus Lumber (cannot build DevCard or maritime trade)
        bot.Hand[ResourceType.Ore] = 2;
        bot.Hand[ResourceType.Grain] = 2;
        bot.Hand[ResourceType.Lumber] = 1;
        human.Hand[ResourceType.Ore] = 1;

        var move = BotAI.ChooseNextAction(s, rng);
        Assert.NotNull(move);
        Assert.Equal("OfferTrade", move!.Value.Action.Type);
        Assert.Equal(1, move.Value.Action.Give![ResourceType.Lumber]);
        Assert.Equal(1, move.Value.Action.Want![ResourceType.Ore]);
        Assert.True(CatanEngine.ApplyAction(s, 1, move.Value.Action, rng).Ok);
        Assert.True(s.BotProposedTradeThisTurn);
    }

    // =====================================================================
    // Rookie Upgraded Tests
    // =====================================================================

    [Fact]
    public void RookieBot_AvoidsPlacingRobberOnSelf_WhenOpponentHexExists()
    {
        for (int seed = 101; seed <= 115; seed++)
        {
            var s = CreateMainTurnGame(seed, BotDifficulty.Easy);
            ClearBoardOwnership(s);
            var oppHex = s.Hexes.First(h => h.NumberToken is 6 or 8);
            var botHex = s.Hexes.First(h => h.Id != oppHex.Id && h.NumberToken is 5 or 9 &&
                                            h.VertexIds.All(vid => !oppHex.VertexIds.Contains(vid)));
            var desert = s.Hexes.First(h => h.Terrain == TerrainType.Desert);

            PlaceBuildingDirect(s, seat: 0, vertexId: oppHex.VertexIds[0], isCity: false);
            PlaceBuildingDirect(s, seat: 1, vertexId: botHex.VertexIds[0], isCity: false);
            s.RobberHexId = desert.Id;
            s.Phase = GamePhase.MoveRobber;
            s.CurrentSeat = 1;

            var move = BotAI.ChooseNextAction(s, new Random(seed));
            Assert.NotNull(move);
            Assert.Equal("MoveRobber", move!.Value.Action.Type);
            int chosenHexId = move.Value.Action.HexId!.Value;
            Assert.True(s.Hexes[chosenHexId].VertexIds.All(vid => s.Vertices[vid].OwnerSeat != 1),
                $"Seed {seed}: Rookie placed robber on its own hex {chosenHexId}.");
        }
    }

    [Fact]
    public void RookieBot_ProposesFairOneForOneTrade_WhenOneCardFromBuildWithSurplus()
    {
        var s = CreateMainTurnGame(seed: 120, BotDifficulty.Easy);
        var rng = new Random(120);
        s.CurrentSeat = 1;
        var human = s.Players[0];
        var bot = s.Players[1];

        foreach (var r in CatanEngine.AllResources)
        {
            human.Hand[r] = 0;
            bot.Hand[r] = 0;
            s.Bank[r] = 10;
        }
        // 1 Ore away from City, holding 1 surplus Lumber (cannot afford DevCard, Road, or MaritimeTrade)
        bot.Hand[ResourceType.Ore] = 2;
        bot.Hand[ResourceType.Grain] = 2;
        bot.Hand[ResourceType.Lumber] = 1;
        human.Hand[ResourceType.Ore] = 1;

        var move = BotAI.ChooseNextAction(s, rng);
        Assert.NotNull(move);
        Assert.Equal("OfferTrade", move!.Value.Action.Type);
        Assert.Equal(1, move.Value.Action.Give![ResourceType.Lumber]);
        Assert.Equal(1, move.Value.Action.Want![ResourceType.Ore]);
        Assert.True(CatanEngine.ApplyAction(s, 1, move.Value.Action, rng).Ok);
    }

    [Fact]
    public void RookieBot_AcceptsGoalImprovingTrade_AndDeclinesRipOffTrade()
    {
        var s = CreateMainTurnGame(seed: 121, BotDifficulty.Easy);
        var rng = new Random(121);
        var human = s.Players[0];
        var bot = s.Players[1];

        foreach (var r in CatanEngine.AllResources)
        {
            human.Hand[r] = 0;
            bot.Hand[r] = 0;
        }
        bot.Hand[ResourceType.Ore] = 2;
        bot.Hand[ResourceType.Grain] = 2;
        bot.Hand[ResourceType.Lumber] = 2;
        human.Hand[ResourceType.Ore] = 1;
        human.Hand[ResourceType.Wool] = 1;

        // Goal-improving 1:1 trade completing City -> ACCEPT
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "OfferTrade",
            Give = new() { [ResourceType.Ore] = 1 },
            Want = new() { [ResourceType.Lumber] = 1 }
        }, rng).Ok);
        var goodMove = BotAI.ChooseNextAction(s, rng);
        Assert.NotNull(goodMove);
        Assert.Equal("RespondTrade", goodMove!.Value.Action.Type);
        Assert.True(goodMove.Value.Action.Accept);

        // Terrible rip-off: 1 Wool for 2 Grain + 2 Ore -> DECLINE
        s.ActiveTrades.Clear();
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "OfferTrade",
            Give = new() { [ResourceType.Wool] = 1 },
            Want = new() { [ResourceType.Grain] = 2, [ResourceType.Ore] = 2 }
        }, rng).Ok);
        var badMove = BotAI.ChooseNextAction(s, rng);
        Assert.NotNull(badMove);
        Assert.Equal("RespondTrade", badMove!.Value.Action.Type);
        Assert.False(badMove.Value.Action.Accept);
    }

    [Fact]
    public void RookieBot_ExecutesBasicMaritimeTrade_WithFourPlusSurplusToCompleteBuild()
    {
        var s = CreateMainTurnGame(seed: 122, BotDifficulty.Easy);
        var rng = new Random(122);
        s.CurrentSeat = 1;
        var bot = s.Players[1];

        foreach (var v in s.Vertices) v.Harbor = null;
        foreach (var r in CatanEngine.AllResources)
        {
            bot.Hand[r] = 0;
            s.Bank[r] = 10;
        }
        bot.Hand[ResourceType.Lumber] = 4;
        bot.Hand[ResourceType.Grain] = 2;
        bot.Hand[ResourceType.Ore] = 2;

        var tradeMove = BotAI.ChooseNextAction(s, rng);
        Assert.NotNull(tradeMove);
        Assert.Equal("MaritimeTrade", tradeMove!.Value.Action.Type);
        Assert.Equal(ResourceType.Lumber, tradeMove.Value.Action.GiveResource);
        Assert.Equal(ResourceType.Ore, tradeMove.Value.Action.ReceiveResource);
        Assert.True(CatanEngine.ApplyAction(s, 1, tradeMove.Value.Action, rng).Ok);

        var buildMove = BotAI.ChooseNextAction(s, rng);
        Assert.NotNull(buildMove);
        Assert.Equal("BuildCity", buildMove!.Value.Action.Type);
    }

    // =====================================================================
    // Intermediate Promotion Tests
    // =====================================================================

    [Fact]
    public void IntermediateBot_PlaysPreRollKnight_WhenBlockedOnFourPlusPipHex()
    {
        var s = CreateMainTurnGame(seed: 130, BotDifficulty.Medium);
        s.CurrentSeat = 1;
        s.Phase = GamePhase.RollDice;
        var bot = s.Players[1];
        bot.DevCards.Add(new DevCardInstance { Type = DevCardType.Knight, BoughtOnTurn = 1 });

        var blockedHex = s.Hexes.First(h => Pips(h.NumberToken) >= 4 &&
                                            h.VertexIds.Any(vid => s.Vertices[vid].OwnerSeat == 1));
        s.RobberHexId = blockedHex.Id;

        var move = BotAI.ChooseNextAction(s, new Random(130));
        Assert.NotNull(move);
        Assert.Equal("PlayDevCard", move!.Value.Action.Type);
        Assert.Equal(DevCardType.Knight, move.Value.Action.DevCard);
    }

    [Fact]
    public void IntermediateBot_DeniesOneForOneTradeToLeaderAtEightPlusVp()
    {
        var s = CreateMainTurnGame(seed: 131, BotDifficulty.Medium);
        var rng = new Random(131);
        var human = s.Players[0];
        var bot = s.Players[1];

        foreach (var v in s.Vertices.Where(v => v.OwnerSeat == 0))
            v.IsCity = true;
        s.LongestRoadSeat = 0;
        s.LargestArmySeat = 0;
        Assert.True(CatanEngine.GetPublicVp(s, 0) >= 8);

        foreach (var r in CatanEngine.AllResources)
        {
            human.Hand[r] = 0;
            bot.Hand[r] = 0;
        }
        bot.Hand[ResourceType.Ore] = 2;
        bot.Hand[ResourceType.Grain] = 2;
        bot.Hand[ResourceType.Lumber] = 2;
        human.Hand[ResourceType.Ore] = 1;

        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "OfferTrade",
            Give = new() { [ResourceType.Ore] = 1 },
            Want = new() { [ResourceType.Lumber] = 1 }
        }, rng).Ok);

        var move = BotAI.ChooseNextAction(s, rng);
        Assert.NotNull(move);
        Assert.Equal("RespondTrade", move!.Value.Action.Type);
        Assert.False(move.Value.Action.Accept);
    }

    // =====================================================================
    // Expert Tactical Mastery Tests
    // =====================================================================

    [Fact]
    public void ExpertBot_MultiSwapMaritimeToCity_SameTurn()
    {
        var s = CreateMainTurnGame(seed: 201, BotDifficulty.Hard);
        var rng = new Random(201);
        s.CurrentSeat = 1;
        var bot = s.Players[1];

        foreach (var v in s.Vertices) v.Harbor = null;
        var botSettle = s.Vertices.First(v => v.OwnerSeat == 1);
        botSettle.Harbor = HarborType.Lumber;

        foreach (var r in CatanEngine.AllResources)
        {
            bot.Hand[r] = 0;
            s.Bank[r] = 10;
        }
        bot.Hand[ResourceType.Lumber] = 6;
        bot.Hand[ResourceType.Grain] = 2;
        bot.Hand[ResourceType.Ore] = 1;

        var m1 = BotAI.ChooseNextAction(s, rng);
        Assert.NotNull(m1);
        Assert.Equal("MaritimeTrade", m1!.Value.Action.Type);
        Assert.Equal(ResourceType.Lumber, m1.Value.Action.GiveResource);
        Assert.Equal(ResourceType.Ore, m1.Value.Action.ReceiveResource);
        Assert.True(CatanEngine.ApplyAction(s, 1, m1.Value.Action, rng).Ok);

        var m2 = BotAI.ChooseNextAction(s, rng);
        Assert.NotNull(m2);
        Assert.Equal("MaritimeTrade", m2!.Value.Action.Type);
        Assert.Equal(ResourceType.Lumber, m2.Value.Action.GiveResource);
        Assert.Equal(ResourceType.Ore, m2.Value.Action.ReceiveResource);
        Assert.True(CatanEngine.ApplyAction(s, 1, m2.Value.Action, rng).Ok);

        var m3 = BotAI.ChooseNextAction(s, rng);
        Assert.NotNull(m3);
        Assert.Equal("BuildCity", m3!.Value.Action.Type);
        Assert.True(CatanEngine.ApplyAction(s, 1, m3.Value.Action, rng).Ok);
    }

    [Fact]
    public void ExpertBot_InstantTenVpWin_ViaRoadBuildingToLongestRoad()
    {
        var s = CreateMainTurnGame(seed: 202, BotDifficulty.Hard);
        var rng = new Random(202);
        ClearBoardOwnership(s);
        s.CurrentSeat = 1;
        s.Phase = GamePhase.MainTurn;
        s.TurnNumber = 6;

        // Build bot's 6-edge simple path (4 owned + 2 open to claim Longest Road)
        List<int>? botPath = null;
        int botStart = -1;
        foreach (var v in s.Vertices)
        {
            var candidate = FindSimpleEdgePath(s, v.Id, 6, []);
            if (candidate != null)
            {
                botStart = v.Id;
                botPath = candidate;
                break;
            }
        }
        Assert.NotNull(botPath);
        var botVerts = PathVertices(s, botStart, botPath!);
        var botForbidden = botVerts.SelectMany(vid => s.Vertices[vid].AdjacentVertexIds).Concat(botVerts).ToHashSet();

        // Build rival's separate 5-edge simple path
        List<int>? rivalPath = null;
        int rivalStart = -1;
        foreach (var v in s.Vertices)
        {
            var candidate = FindSimpleEdgePath(s, v.Id, 5, botForbidden);
            if (candidate != null)
            {
                rivalStart = v.Id;
                rivalPath = candidate;
                break;
            }
        }
        Assert.NotNull(rivalPath);
        var rivalVerts = PathVertices(s, rivalStart, rivalPath!);

        // Place rival's 5-edge road + 2 settlements so rival holds Longest Road (length 5)
        foreach (var eid in rivalPath!)
        {
            s.Edges[eid].OwnerSeat = 0;
            s.Players[0].RemainingRoads--;
        }
        PlaceBuildingDirect(s, 0, rivalStart, isCity: false);
        var rivalSecond = FindDistantVertex(s, botForbidden.Concat(rivalVerts));
        PlaceBuildingDirect(s, 0, rivalSecond, isCity: false);
        s.Players[0].LongestRoadLength = 5;
        s.LongestRoadSeat = 0;

        // Place bot's 4-edge road (length 4) + 5 buildings totaling exactly 8 VP (3 cities + 2 settlements)
        for (int i = 0; i < 4; i++)
        {
            s.Edges[botPath![i]].OwnerSeat = 1;
            s.Players[1].RemainingRoads--;
        }
        PlaceBuildingDirect(s, 1, botStart, isCity: true);
        var occupied = botVerts.Concat(rivalVerts).Append(rivalSecond).ToList();
        var placed = new List<int> { botStart };
        for (int i = 0; i < 4; i++)
        {
            var nextV = FindDistantVertex(s, occupied.Concat(placed), minGraphDist: 2);
            PlaceBuildingDirect(s, 1, nextV, isCity: i < 2);
            placed.Add(nextV);
        }
        s.Players[1].LongestRoadLength = 4;
        Assert.Equal(8, CatanEngine.GetPublicVp(s, 1));
        Assert.Equal(0, s.LongestRoadSeat);
        Assert.True(s.Players[1].RemainingRoads >= 2);

        // Give bot playable RoadBuilding dev card and 0 resource cards
        s.Players[1].DevCards.Add(new DevCardInstance { Type = DevCardType.RoadBuilding, BoughtOnTurn = 2 });

        var play = BotAI.ChooseNextAction(s, rng);
        Assert.NotNull(play);
        Assert.Equal("PlayDevCard", play!.Value.Action.Type);
        Assert.Equal(DevCardType.RoadBuilding, play.Value.Action.DevCard);
        Assert.True(CatanEngine.ApplyAction(s, 1, play.Value.Action, rng).Ok);
        Assert.Equal(GamePhase.RoadBuilding, s.Phase);

        var r1 = BotAI.ChooseNextAction(s, rng);
        Assert.NotNull(r1);
        Assert.Equal("BuildRoadBuilding", r1!.Value.Action.Type);
        Assert.True(CatanEngine.ApplyAction(s, 1, r1.Value.Action, rng).Ok);

        var r2 = BotAI.ChooseNextAction(s, rng);
        Assert.NotNull(r2);
        Assert.Equal("BuildRoadBuilding", r2!.Value.Action.Type);
        Assert.True(CatanEngine.ApplyAction(s, 1, r2.Value.Action, rng).Ok);

        Assert.Equal(GamePhase.GameOver, s.Phase);
        Assert.Equal(1, s.WinnerSeat);
        Assert.True(CatanEngine.GetPublicVp(s, 1) >= 10);
    }

    [Fact]
    public void ExpertBot_RoadFirstThenSettlement_SameTurnCombo()
    {
        var s = CreateMainTurnGame(seed: 203, BotDifficulty.Hard);
        var rng = new Random(203);
        ClearBoardOwnership(s);
        s.CurrentSeat = 1;
        s.Phase = GamePhase.MainTurn;
        s.TurnNumber = 6;

        // Place bot at v0 with 1 existing road e0=(v0, v1) -> 0 immediate legal settlement spots (v1 is distance 1 from v0)
        // Rival sits far away so spots 2 edges from v0 ARE legal after building 1 road from v1!
        var center = s.Vertices.First(v => v.AdjacentHexIds.Count == 3);
        PlaceBuildingDirect(s, 1, center.Id, isCity: false);
        int e0 = center.AdjacentEdgeIds[0];
        s.Edges[e0].OwnerSeat = 1;
        s.Players[1].RemainingRoads--;

        var distant = FindDistantVertex(s, [center.Id], minGraphDist: 5);
        PlaceBuildingDirect(s, 0, distant, isCity: false);

        Assert.Empty(CatanEngine.GetValidBuildSettlementVertices(s, 1));
        Assert.NotEmpty(CatanEngine.GetValidRoadEdges(s, 1));

        var bot = s.Players[1];
        bot.Hand[ResourceType.Lumber] = 2;
        bot.Hand[ResourceType.Brick] = 2;
        bot.Hand[ResourceType.Wool] = 1;
        bot.Hand[ResourceType.Grain] = 1;
        bot.Hand[ResourceType.Ore] = 0;

        int startTurn = s.TurnNumber;
        var m1 = BotAI.ChooseNextAction(s, rng);
        Assert.NotNull(m1);
        Assert.Equal("BuildRoad", m1!.Value.Action.Type);
        Assert.True(CatanEngine.ApplyAction(s, 1, m1.Value.Action, rng).Ok);
        Assert.NotEmpty(CatanEngine.GetValidBuildSettlementVertices(s, 1));

        var m2 = BotAI.ChooseNextAction(s, rng);
        Assert.NotNull(m2);
        Assert.Equal("BuildSettlement", m2!.Value.Action.Type);
        Assert.True(CatanEngine.ApplyAction(s, 1, m2.Value.Action, rng).Ok);
        Assert.Equal(startTurn, s.TurnNumber);
    }

    [Fact]
    public void ExpertBot_SmartDevCardDiscipline_PrefersMaritimeToCityOverDevCard()
    {
        var s = CreateMainTurnGame(seed: 204, BotDifficulty.Hard);
        var rng = new Random(204);
        s.CurrentSeat = 1;
        var bot = s.Players[1];

        foreach (var v in s.Vertices) v.Harbor = null;
        foreach (var r in CatanEngine.AllResources)
        {
            bot.Hand[r] = 0;
            s.Bank[r] = 10;
        }
        bot.Hand[ResourceType.Grain] = 2;
        bot.Hand[ResourceType.Ore] = 2;
        bot.Hand[ResourceType.Wool] = 1;
        bot.Hand[ResourceType.Lumber] = 4;

        var m1 = BotAI.ChooseNextAction(s, rng);
        Assert.NotNull(m1);
        Assert.Equal("MaritimeTrade", m1!.Value.Action.Type);
        Assert.Equal(ResourceType.Lumber, m1.Value.Action.GiveResource);
        Assert.Equal(ResourceType.Ore, m1.Value.Action.ReceiveResource);
        Assert.True(CatanEngine.ApplyAction(s, 1, m1.Value.Action, rng).Ok);

        var m2 = BotAI.ChooseNextAction(s, rng);
        Assert.NotNull(m2);
        Assert.Equal("BuildCity", m2!.Value.Action.Type);
        Assert.True(CatanEngine.ApplyAction(s, 1, m2.Value.Action, rng).Ok);
    }

    [Fact]
    public void ExpertBot_PublicBankCardCountingMonopoly_TargetsFiveOreOverOtherResources()
    {
        var s = CreateMainTurnGame(seed: 205, BotDifficulty.Hard);
        var rng = new Random(205);
        ClearBoardOwnership(s);
        s.CurrentSeat = 1;
        s.Phase = GamePhase.MainTurn;
        s.TurnNumber = 6;

        // Place opponent on a high-pip Forest (Lumber) hex with NO Ore adjacency, so only public bank counting reveals the 5 Ore
        var forestHex = s.Hexes.First(h => h.Terrain == TerrainType.Forest && h.NumberToken is 6 or 8);
        var oppV = forestHex.VertexIds.First(vid =>
            s.Vertices[vid].AdjacentHexIds.All(hid => s.Hexes[hid].Terrain != TerrainType.Mountains));
        PlaceBuildingDirect(s, 0, oppV, isCity: true);

        var botV = FindDistantVertex(s, [oppV], minGraphDist: 3);
        PlaceBuildingDirect(s, 1, botV, isCity: false);

        // Conserved bank totaling exactly 95 cards across bank + hands: opponents hold 5 Ore, 0 of all others
        s.Players[0].Hand[ResourceType.Ore] = 5;
        s.Bank[ResourceType.Lumber] = 19;
        s.Bank[ResourceType.Brick] = 19;
        s.Bank[ResourceType.Wool] = 19;
        s.Bank[ResourceType.Grain] = 19;
        s.Bank[ResourceType.Ore] = 14;
        Assert.Equal(95, s.Bank.Values.Sum() + s.Players.Sum(p => p.TotalCards));

        s.Players[1].DevCards.Add(new DevCardInstance { Type = DevCardType.Monopoly, BoughtOnTurn = 2 });

        var move = BotAI.ChooseNextAction(s, rng);
        Assert.NotNull(move);
        Assert.Equal("PlayDevCard", move!.Value.Action.Type);
        Assert.Equal(DevCardType.Monopoly, move.Value.Action.DevCard);
        Assert.Equal(ResourceType.Ore, move.Value.Action.Resource1);
    }

    [Fact]
    public void ExpertBot_CombinatorialDiscard_KeepsExactCityHand()
    {
        var s = CreateMainTurnGame(seed: 206, BotDifficulty.Hard);
        var rng = new Random(206);
        var bot = s.Players[1];

        foreach (var r in CatanEngine.AllResources)
            bot.Hand[r] = 0;
        bot.Hand[ResourceType.Grain] = 2;
        bot.Hand[ResourceType.Ore] = 3;
        bot.Hand[ResourceType.Wool] = 2;
        bot.Hand[ResourceType.Lumber] = 2;
        Assert.Equal(9, bot.TotalCards);

        s.Phase = GamePhase.Discard;
        s.PendingDiscardSeats = [1];

        var move = BotAI.ChooseNextAction(s, rng);
        Assert.NotNull(move);
        Assert.Equal("Discard", move!.Value.Action.Type);
        var disc = move.Value.Action.Resources!;
        Assert.Equal(2, disc[ResourceType.Wool]);
        Assert.Equal(2, disc[ResourceType.Lumber]);
        Assert.Equal(0, disc[ResourceType.Grain]);
        Assert.Equal(0, disc[ResourceType.Ore]);
        Assert.Equal(0, disc[ResourceType.Brick]);

        Assert.True(CatanEngine.ApplyAction(s, 1, move.Value.Action, rng).Ok);
        Assert.Equal(2, bot.Hand[ResourceType.Grain]);
        Assert.Equal(3, bot.Hand[ResourceType.Ore]);
        Assert.Equal(0, bot.Hand[ResourceType.Wool]);
        Assert.Equal(0, bot.Hand[ResourceType.Lumber]);
        Assert.Equal(0, bot.Hand[ResourceType.Brick]);
    }

    [Fact]
    public void ExpertBot_SnakeDraftPairSynergy_PlacesLegalComplementaryPairIn4P()
    {
        var rng = new Random(207);
        var s = CatanEngine.CreateGame("snake-draft-4p",
        [
            (null, "M0", true, BotDifficulty.Medium),
            (null, "M1", true, BotDifficulty.Medium),
            (null, "M2", true, BotDifficulty.Medium),
            (null, "E3", true, BotDifficulty.Hard)
        ], rng);

        // Advance seats 0, 1, 2 to place their 1st settlement + road
        while (s.CurrentSeat != 3)
        {
            var m = BotAI.ChooseNextAction(s, rng);
            Assert.NotNull(m);
            Assert.True(CatanEngine.ApplyAction(s, m!.Value.Seat, m.Value.Action, rng).Ok);
        }

        Assert.Equal(3, s.SetupStep);
        Assert.Equal(GamePhase.SetupSettlement, s.Phase);

        // Seat 3 places back-to-back Settlement #1, Road #1, Settlement #2, Road #2
        for (int step = 0; step < 4; step++)
        {
            var m = BotAI.ChooseNextAction(s, rng);
            Assert.NotNull(m);
            Assert.Equal(3, m!.Value.Seat);
            var res = CatanEngine.ApplyAction(s, 3, m.Value.Action, rng);
            Assert.True(res.Ok, $"Snake draft step {step} failed: {res.Error}");
        }

        var seat3Settles = s.Vertices.Where(v => v.OwnerSeat == 3).ToList();
        Assert.Equal(2, seat3Settles.Count);
        Assert.DoesNotContain(seat3Settles[1].Id, seat3Settles[0].AdjacentVertexIds);
        Assert.Equal(2, s.Edges.Count(e => e.OwnerSeat == 3));
        Assert.True(s.Players[3].TotalCards >= 1,
            "Second setup settlement should grant starting resources.");

        var distinctResources = seat3Settles
            .SelectMany(v => v.AdjacentHexIds)
            .Select(hid => CatanEngine.TerrainToResource(s.Hexes[hid].Terrain))
            .Where(r => r != null)
            .Select(r => r!.Value)
            .ToHashSet();
        Assert.True(distinctResources.Count >= 3,
            $"Expected Expert snake draft pair to cover >= 3 distinct resources, got {distinctResources.Count}.");
    }

    // =====================================================================
    // Empirical Full-Game Tournament Strength & Stability Benchmarks
    // =====================================================================

    [Fact]
    public void Tournament_ExpertVsThreeIntermediates_40Games_WinsAtLeast45Percent()
    {
        const int games = 40;
        int expertWins = 0;
        double expertVpSum = 0;
        double oppVpSum = 0;
        int turnSum = 0;
        long totalExpertTicks = 0;
        int totalExpertCalls = 0;

        for (int g = 0; g < games; g++)
        {
            int expertSeat = g % 4;
            var diffs = new[] { BotDifficulty.Medium, BotDifficulty.Medium, BotDifficulty.Medium, BotDifficulty.Medium };
            diffs[expertSeat] = BotDifficulty.Hard;

            var (state, expTicks, expCalls, _) = RunFullBotGame($"t4p-exp-{g}", 1000 + g * 17, diffs);
            if (state.WinnerSeat == expertSeat) expertWins++;
            expertVpSum += CatanEngine.GetTotalVp(state, expertSeat);
            for (int seat = 0; seat < 4; seat++)
            {
                if (seat != expertSeat)
                    oppVpSum += CatanEngine.GetTotalVp(state, seat);
            }
            turnSum += state.TurnNumber;
            totalExpertTicks += expTicks;
            totalExpertCalls += expCalls;
        }

        double winPct = 100.0 * expertWins / games;
        double avgExpertMs = totalExpertCalls > 0
            ? totalExpertTicks * 1000.0 / Stopwatch.Frequency / totalExpertCalls
            : 0;
        output.WriteLine($"[4P] Expert vs 3 Intermediates ({games} games): Expert Wins {expertWins}/{games} ({winPct:F1}%) | Avg Expert VP: {expertVpSum / games:F2} vs Opp VP: {oppVpSum / (games * 3):F2} | Avg Turns: {turnSum / (double)games:F1} | Avg Expert Decision: {avgExpertMs:F3} ms ({totalExpertCalls} calls)");

        Assert.True(expertWins >= 18,
            $"Expected Expert vs 3 Intermediates >= 18/40 (45%), got {expertWins}/{games} ({winPct:F1}%).");
    }

    [Fact]
    public void Tournament_ExpertVsIntermediate_2P_30Games_WinsAtLeast65Percent()
    {
        const int games = 30;
        int expertWins = 0;
        double expertVpSum = 0;
        double interVpSum = 0;
        int turnSum = 0;
        long totalExpertTicks = 0;
        int totalExpertCalls = 0;

        for (int g = 0; g < games; g++)
        {
            int expertSeat = g % 2;
            int interSeat = 1 - expertSeat;
            var diffs = new BotDifficulty[2];
            diffs[expertSeat] = BotDifficulty.Hard;
            diffs[interSeat] = BotDifficulty.Medium;

            var (state, expTicks, expCalls, _) = RunFullBotGame($"t2p-exp-int-{g}", 2000 + g * 23, diffs);
            if (state.WinnerSeat == expertSeat) expertWins++;
            expertVpSum += CatanEngine.GetTotalVp(state, expertSeat);
            interVpSum += CatanEngine.GetTotalVp(state, interSeat);
            turnSum += state.TurnNumber;
            totalExpertTicks += expTicks;
            totalExpertCalls += expCalls;
        }

        double winPct = 100.0 * expertWins / games;
        double avgExpertMs = totalExpertCalls > 0
            ? totalExpertTicks * 1000.0 / Stopwatch.Frequency / totalExpertCalls
            : 0;
        output.WriteLine($"[2P] Expert vs Intermediate ({games} games): Expert Wins {expertWins}/{games} ({winPct:F1}%) | Avg Expert VP: {expertVpSum / games:F2} vs Inter VP: {interVpSum / games:F2} | Avg Turns: {turnSum / (double)games:F1} | Avg Expert Decision: {avgExpertMs:F3} ms ({totalExpertCalls} calls)");

        Assert.True(expertWins >= 20,
            $"Expected Expert vs Intermediate 2P >= 20/30 (65%), got {expertWins}/{games} ({winPct:F1}%).");
    }

    [Fact]
    public void Tournament_IntermediateVsRookie_2P_30Games_WinsAtLeast60Percent()
    {
        const int games = 30;
        int interWins = 0;
        double interVpSum = 0;
        double rookieVpSum = 0;
        int turnSum = 0;

        for (int g = 0; g < games; g++)
        {
            int interSeat = g % 2;
            int rookieSeat = 1 - interSeat;
            var diffs = new BotDifficulty[2];
            diffs[interSeat] = BotDifficulty.Medium;
            diffs[rookieSeat] = BotDifficulty.Easy;

            var (state, _, _, _) = RunFullBotGame($"t2p-int-rk-{g}", 3000 + g * 29, diffs);
            if (state.WinnerSeat == interSeat) interWins++;
            interVpSum += CatanEngine.GetTotalVp(state, interSeat);
            rookieVpSum += CatanEngine.GetTotalVp(state, rookieSeat);
            turnSum += state.TurnNumber;
        }

        double winPct = 100.0 * interWins / games;
        output.WriteLine($"[2P] Intermediate vs Rookie ({games} games): Inter Wins {interWins}/{games} ({winPct:F1}%) | Avg Inter VP: {interVpSum / games:F2} vs Rookie VP: {rookieVpSum / games:F2} | Avg Turns: {turnSum / (double)games:F1}");

        Assert.True(interWins >= 18,
            $"Expected Intermediate vs Rookie 2P >= 18/30 (60%), got {interWins}/{games} ({winPct:F1}%).");
    }
}
