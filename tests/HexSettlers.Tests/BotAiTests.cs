using HexSettlers.Api.Game;
using Xunit;

namespace HexSettlers.Tests;

public class BotAiTests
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
}
