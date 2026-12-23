using HexSettlers.Api.Game;
using Xunit;

namespace HexSettlers.Tests;

public class AdversarialQaTests
{
    private static List<(int? UserId, string Name, bool IsBot, BotDifficulty Difficulty)> MakeSeats(int count, bool allBots = false) =>
        Enumerable.Range(0, count)
            .Select(i => ((int?)(allBots ? null : i + 1), allBots ? $"Bot{i}" : $"P{i}", allBots, (BotDifficulty)(i % 3)))
            .ToList();

    private static GameState CreateMainTurnGame(int playerCount = 3, int seed = 10, bool allBots = false)
    {
        var rng = new Random(seed);
        var s = CatanEngine.CreateGame($"qa-{seed}", MakeSeats(playerCount, allBots), rng);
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
        s.TurnNumber = 2;
        s.CurrentSeat = 0;
        return s;
    }

    [Fact]
    public void PlayDevCard_InvalidPayloadOrEmptyBank_DoesNotConsumeCardOrLockTurn()
    {
        var s = CreateMainTurnGame(2, seed: 1);
        var rng = new Random(1);
        var p0 = s.Players[0];

        p0.DevCards.Add(new DevCardInstance { Type = DevCardType.YearOfPlenty, BoughtOnTurn = 1 });
        p0.DevCards.Add(new DevCardInstance { Type = DevCardType.Monopoly, BoughtOnTurn = 1 });

        // Missing resources on YearOfPlenty -> must NOT remove card or set PlayedDevCardThisTurn
        Assert.False(CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "PlayDevCard", DevCard = DevCardType.YearOfPlenty }, rng).Ok);
        Assert.False(s.PlayedDevCardThisTurn);
        Assert.Contains(p0.DevCards, d => d.Type == DevCardType.YearOfPlenty);

        // Missing resource on Monopoly -> must NOT remove card or set PlayedDevCardThisTurn
        Assert.False(CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "PlayDevCard", DevCard = DevCardType.Monopoly }, rng).Ok);
        Assert.False(s.PlayedDevCardThisTurn);
        Assert.Contains(p0.DevCards, d => d.Type == DevCardType.Monopoly);

        // Invalid enum value
        Assert.False(CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "PlayDevCard", DevCard = (DevCardType)999 }, rng).Ok);
        Assert.False(s.PlayedDevCardThisTurn);

        // Empty bank for YearOfPlenty -> rejected cleanly without consuming card
        foreach (var r in CatanEngine.AllResources) s.Bank[r] = 0;
        Assert.False(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "PlayDevCard",
            DevCard = DevCardType.YearOfPlenty,
            Resource1 = ResourceType.Ore,
            Resource2 = ResourceType.Grain
        }, rng).Ok);
        Assert.False(s.PlayedDevCardThisTurn);
        Assert.Contains(p0.DevCards, d => d.Type == DevCardType.YearOfPlenty);

        // Requesting 2 of a resource when bank only has 1 (and >=2 total) -> rejected cleanly
        s.Bank[ResourceType.Ore] = 1;
        s.Bank[ResourceType.Brick] = 1;
        Assert.False(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "PlayDevCard",
            DevCard = DevCardType.YearOfPlenty,
            Resource1 = ResourceType.Ore,
            Resource2 = ResourceType.Ore
        }, rng).Ok);
        Assert.False(s.PlayedDevCardThisTurn);
        Assert.Contains(p0.DevCards, d => d.Type == DevCardType.YearOfPlenty);

        // Valid YearOfPlenty with 1 Ore + 1 Brick succeeds and consumes card
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "PlayDevCard",
            DevCard = DevCardType.YearOfPlenty,
            Resource1 = ResourceType.Ore,
            Resource2 = ResourceType.Brick
        }, rng).Ok);
        Assert.True(s.PlayedDevCardThisTurn);
        Assert.DoesNotContain(p0.DevCards, d => d.Type == DevCardType.YearOfPlenty);
    }

    [Fact]
    public void InvalidEnumKeys_AndOverflowOrSpamTradeOffers_AreRejectedCleanly()
    {
        var s = CreateMainTurnGame(3, seed: 2);
        var rng = new Random(1);
        s.Players[0].Hand[ResourceType.Lumber] = 5;

        // Invalid enum in MaritimeTrade
        Assert.False(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "MaritimeTrade",
            GiveResource = (ResourceType)99,
            ReceiveResource = ResourceType.Ore
        }, rng).Ok);

        // Invalid enum in Discard
        s.Phase = GamePhase.Discard;
        s.PendingDiscardSeats.Add(0);
        Assert.False(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "Discard",
            Resources = new() { [(ResourceType)99] = 1 }
        }, rng).Ok);
        Assert.False(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "Discard",
            Resources = new()
        }, rng).Ok);
        s.PendingDiscardSeats.Clear();
        s.Phase = GamePhase.MainTurn;

        // Invalid enum in OfferTrade
        Assert.False(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "OfferTrade",
            Give = new() { [(ResourceType)77] = 1 },
            Want = new() { [ResourceType.Ore] = 1 }
        }, rng).Ok);

        // Overflow / unrealistic want quantity rejected
        Assert.False(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "OfferTrade",
            Give = new() { [ResourceType.Lumber] = 1 },
            Want = new() { [ResourceType.Ore] = int.MaxValue }
        }, rng).Ok);

        // Trade offer spam cap (max 3 open offers)
        for (int i = 0; i < 3; i++)
        {
            Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest
            {
                Type = "OfferTrade",
                Give = new() { [ResourceType.Lumber] = 1 },
                Want = new() { [ResourceType.Ore] = 1 }
            }, rng).Ok);
        }
        Assert.False(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "OfferTrade",
            Give = new() { [ResourceType.Lumber] = 1 },
            Want = new() { [ResourceType.Ore] = 1 }
        }, rng).Ok);
    }

    [Fact]
    public void RespondTrade_DuplicateFlipFlopSpam_IsRejected()
    {
        var s = CreateMainTurnGame(3, seed: 3);
        var rng = new Random(1);
        s.Players[0].Hand[ResourceType.Lumber] = 1;
        s.Players[1].Hand[ResourceType.Ore] = 1;

        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "OfferTrade",
            Give = new() { [ResourceType.Lumber] = 1 },
            Want = new() { [ResourceType.Ore] = 1 }
        }, rng).Ok);
        int offerId = s.ActiveTrades[0].Id;

        Assert.True(CatanEngine.ApplyAction(s, 1, new GameActionRequest { Type = "RespondTrade", OfferId = offerId, Accept = true }, rng).Ok);
        // Flip-flopping or re-submitting response must be rejected
        Assert.False(CatanEngine.ApplyAction(s, 1, new GameActionRequest { Type = "RespondTrade", OfferId = offerId, Accept = false }, rng).Ok);
        Assert.False(CatanEngine.ApplyAction(s, 1, new GameActionRequest { Type = "RespondTrade", OfferId = offerId, Accept = true }, rng).Ok);
    }

    [Fact]
    public void BotAI_OpenTradeDuringMoveRobberOrRoadBuilding_DoesNotEmitIllegalRespondTrade()
    {
        var s = CreateMainTurnGame(3, seed: 4, allBots: true);
        var rng = new Random(4);
        s.Players[0].Hand[ResourceType.Lumber] = 2;

        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "OfferTrade",
            Give = new() { [ResourceType.Lumber] = 1 },
            Want = new() { [ResourceType.Ore] = 1 }
        }, rng).Ok);

        // Simulate human/bot playing Knight into MoveRobber while offer is open
        s.Phase = GamePhase.MoveRobber;
        s.CurrentSeat = 0;
        var move1 = BotAI.ChooseNextAction(s, rng);
        Assert.NotNull(move1);
        Assert.Equal("MoveRobber", move1!.Value.Action.Type);

        // Simulate RoadBuilding while offer is open
        s.Phase = GamePhase.RoadBuilding;
        s.FreeRoadsRemaining = 2;
        var move2 = BotAI.ChooseNextAction(s, rng);
        Assert.NotNull(move2);
        Assert.Equal("BuildRoadBuilding", move2!.Value.Action.Type);
    }

    [Fact]
    public void BotAI_TwoToOneHarborsWithNoBuildableSpots_EndsTurnWithoutTradeLoop()
    {
        var s = CreateMainTurnGame(2, seed: 5, allBots: true);
        var bot = s.Players[0];
        bot.BotDifficulty = BotDifficulty.Medium;
        bot.RemainingRoads = 0;
        bot.RemainingSettlements = 0;
        bot.RemainingCities = 0;
        s.DevDeck.Clear();

        foreach (var h in s.Harbors) s.Vertices[h.VertexA].OwnerSeat = 0;
        foreach (var r in CatanEngine.AllResources)
        {
            bot.Hand[r] = 5;
            s.Bank[r] = 10;
        }
        bot.Hand[ResourceType.Wool] = 0;

        var move = BotAI.ChooseNextAction(s, new Random(1));
        Assert.NotNull(move);
        Assert.Equal("EndTurn", move!.Value.Action.Type);
    }

    [Fact]
    public void BotAI_YearOfPlentyWhenOreAndGrainEmpty_PicksAvailableBankResources()
    {
        var s = CreateMainTurnGame(2, seed: 6, allBots: true);
        var bot = s.Players[0];
        bot.BotDifficulty = BotDifficulty.Hard;
        bot.DevCards.Add(new DevCardInstance { Type = DevCardType.YearOfPlenty, BoughtOnTurn = 1 });

        foreach (var r in CatanEngine.AllResources)
        {
            s.Bank[r] = 0;
            bot.Hand[r] = 0;
        }
        s.Bank[ResourceType.Wool] = 1;
        s.Bank[ResourceType.Brick] = 1;

        var move = BotAI.ChooseNextAction(s, new Random(1));
        Assert.NotNull(move);
        Assert.Equal("PlayDevCard", move!.Value.Action.Type);
        Assert.Equal(DevCardType.YearOfPlenty, move.Value.Action.DevCard);

        var res = CatanEngine.ApplyAction(s, 0, move.Value.Action, new Random(1));
        Assert.True(res.Ok, res.Error);
        Assert.Equal(1, bot.Hand[ResourceType.Wool]);
        Assert.Equal(1, bot.Hand[ResourceType.Brick]);
    }

    [Fact]
    public void ProjectForSeat_ReturnsIsolatedSnapshot_ImmuneToPostProjectionMutation()
    {
        var s = CreateMainTurnGame(3, seed: 8);
        s.Players[0].Hand[ResourceType.Lumber] = 1;
        s.Players[1].Hand[ResourceType.Ore] = 1;

        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "OfferTrade",
            Give = new() { [ResourceType.Lumber] = 1 },
            Want = new() { [ResourceType.Ore] = 1 }
        }, new Random(1)).Ok);

        var view = CatanEngine.ProjectForSeat(s, 0);
        int origOfferId = view.ActiveTrades[0].Id;
        int? origVertOwner = view.Vertices[0].OwnerSeat;
        int? origEdgeOwner = view.Edges[0].OwnerSeat;

        // Mutate server state after projection
        s.Vertices[0].OwnerSeat = 2;
        s.Edges[0].OwnerSeat = 2;
        s.ActiveTrades[0].Responses[1] = true;
        s.ActiveTrades.Clear();

        Assert.Equal(origVertOwner, view.Vertices[0].OwnerSeat);
        Assert.Equal(origEdgeOwner, view.Edges[0].OwnerSeat);
        Assert.Single(view.ActiveTrades);
        Assert.Equal(origOfferId, view.ActiveTrades[0].Id);
        Assert.Null(view.ActiveTrades[0].Responses[1]);
    }

    [Theory]
    [InlineData(101)]
    [InlineData(202)]
    [InlineData(303)]
    public void FullFourBotMatch_CompletesToGameOverWithoutIllegalMoves(int seed)
    {
        var rng = new Random(seed);
        var s = CatanEngine.CreateGame($"bots-{seed}", MakeSeats(4, allBots: true), rng);

        int steps = 0;
        const int maxSteps = 5000;
        while (s.Phase != GamePhase.GameOver && steps < maxSteps)
        {
            var move = BotAI.ChooseNextAction(s, rng);
            Assert.NotNull(move);
            var res = CatanEngine.ApplyAction(s, move!.Value.Seat, move.Value.Action, rng);
            Assert.True(res.Ok, $"Seed {seed}, step {steps}, phase {s.Phase}, seat {move.Value.Seat}, action {move.Value.Action.Type} failed: {res.Error}");
            steps++;
        }

        Assert.Equal(GamePhase.GameOver, s.Phase);
        Assert.NotNull(s.WinnerSeat);
        Assert.True(CatanEngine.GetTotalVp(s, s.WinnerSeat!.Value) >= 10);
    }
}
