using HexSettlers.Api.Game;
using Xunit;

namespace HexSettlers.Tests;

public class CatanEngineTests
{
    private sealed class ScriptedRandom : Random
    {
        private readonly Queue<int> _values = new();

        public ScriptedRandom(params int[] values)
        {
            foreach (var v in values) _values.Enqueue(v);
        }

        public override int Next(int maxValue) =>
            _values.Count > 0 ? Math.Clamp(_values.Dequeue(), 0, Math.Max(0, maxValue - 1)) : 0;

        public override int Next(int minValue, int maxValue) =>
            _values.Count > 0 ? Math.Clamp(_values.Dequeue(), minValue, Math.Max(minValue, maxValue - 1)) : minValue;
    }

    private static List<(int? UserId, string Name, bool IsBot, BotDifficulty Difficulty)> ThreeSeats() =>
    [
        (1, "Alice", false, BotDifficulty.Medium),
        (2, "Bob", false, BotDifficulty.Medium),
        (3, "Carol", false, BotDifficulty.Medium)
    ];

    private static GameState CreatePostSetupGame(int playerCount = 3, int seed = 42)
    {
        var rng = new Random(seed);
        var seats = Enumerable.Range(0, playerCount)
            .Select(i => ((int?)(i + 1), $"P{i}", false, BotDifficulty.Medium))
            .ToList();
        var s = CatanEngine.CreateGame($"g-{seed}", seats, rng);

        while (s.Phase is GamePhase.SetupSettlement or GamePhase.SetupRoad)
        {
            int seat = s.CurrentSeat;
            if (s.Phase == GamePhase.SetupSettlement)
            {
                var verts = CatanEngine.GetValidSetupSettlementVertices(s);
                var res = CatanEngine.ApplyAction(s, seat, new GameActionRequest
                {
                    Type = "PlaceSetupSettlement",
                    VertexId = verts[0]
                }, rng);
                Assert.True(res.Ok, res.Error);
            }
            else
            {
                var newSettle = s.Vertices.First(v =>
                    v.OwnerSeat == seat && !v.AdjacentEdgeIds.Any(aid => s.Edges[aid].OwnerSeat == seat));
                var edges = CatanEngine.GetValidRoadEdges(s, seat, newSettle.Id);
                var res = CatanEngine.ApplyAction(s, seat, new GameActionRequest
                {
                    Type = "PlaceSetupRoad",
                    EdgeId = edges[0]
                }, rng);
                Assert.True(res.Ok, res.Error);
            }
        }

        return s;
    }

    private static List<int> FindSimpleEdgePath(GameState s, int targetLength, HashSet<int>? blockedEdges = null, HashSet<int>? forbiddenVertices = null)
    {
        blockedEdges ??= [];
        forbiddenVertices ??= [];
        var usedEdges = new HashSet<int>();
        var path = new List<int>();

        bool Dfs(int vId)
        {
            if (path.Count == targetLength) return true;
            foreach (var eid in s.Vertices[vId].AdjacentEdgeIds)
            {
                if (blockedEdges.Contains(eid) || usedEdges.Contains(eid)) continue;
                var e = s.Edges[eid];
                int nextV = e.VertexA == vId ? e.VertexB : e.VertexA;
                if (forbiddenVertices.Contains(nextV)) continue;

                usedEdges.Add(eid);
                path.Add(eid);
                if (Dfs(nextV)) return true;
                path.RemoveAt(path.Count - 1);
                usedEdges.Remove(eid);
            }
            return false;
        }

        foreach (var v in s.Vertices)
        {
            if (forbiddenVertices.Contains(v.Id)) continue;
            if (Dfs(v.Id)) return path;
        }

        throw new InvalidOperationException($"Could not find simple edge path of length {targetLength}.");
    }

    private static void ResetBoardOwnership(GameState s)
    {
        foreach (var v in s.Vertices)
        {
            v.OwnerSeat = null;
            v.IsCity = false;
        }
        foreach (var e in s.Edges)
            e.OwnerSeat = null;
        foreach (var p in s.Players)
        {
            p.RemainingRoads = 15;
            p.RemainingSettlements = 5;
            p.RemainingCities = 4;
            p.LongestRoadLength = 0;
            p.PlayedKnights = 0;
            p.DevCards.Clear();
            foreach (var r in CatanEngine.AllResources)
            {
                s.Bank[r] = 19;
                p.Hand[r] = 0;
            }
        }
        s.LongestRoadSeat = null;
        s.LargestArmySeat = null;
        s.WinnerSeat = null;
        s.ActiveTrades.Clear();
        s.PendingDiscardSeats.Clear();
        s.StealCandidateSeats.Clear();
        s.PlayedDevCardThisTurn = false;
        s.LastPayouts.Clear();
        s.Phase = GamePhase.MainTurn;
        s.CurrentSeat = 0;
    }

    private static void GiveFromBank(GameState s, int seat, ResourceType res, int qty)
    {
        s.Bank[res] -= qty;
        s.Players[seat].Hand[res] += qty;
    }

    private static int TokenPips(int token) => token switch
    {
        2 or 12 => 1,
        3 or 11 => 2,
        4 or 10 => 3,
        5 or 9 => 4,
        6 or 8 => 5,
        _ => 0
    };

    private static TerrainType? HarborTerrain(HarborType h) => h switch
    {
        HarborType.Lumber => TerrainType.Forest,
        HarborType.Brick => TerrainType.Hills,
        HarborType.Wool => TerrainType.Pasture,
        HarborType.Grain => TerrainType.Fields,
        HarborType.Ore => TerrainType.Mountains,
        _ => null
    };

    private static void AssertBalancedCenterDesertBoard(GameState s)
    {
        int[] expectedTokens = [2, 3, 3, 4, 4, 5, 5, 6, 6, 8, 8, 9, 9, 10, 10, 11, 11, 12];

        Assert.Equal(19, s.Hexes.Count);
        Assert.Equal(54, s.Vertices.Count);
        Assert.Equal(72, s.Edges.Count);
        Assert.Equal(9, s.Harbors.Count);

        Assert.Equal(4, s.Hexes.Count(h => h.Terrain == TerrainType.Forest));
        Assert.Equal(4, s.Hexes.Count(h => h.Terrain == TerrainType.Pasture));
        Assert.Equal(4, s.Hexes.Count(h => h.Terrain == TerrainType.Fields));
        Assert.Equal(3, s.Hexes.Count(h => h.Terrain == TerrainType.Hills));
        Assert.Equal(3, s.Hexes.Count(h => h.Terrain == TerrainType.Mountains));
        Assert.Equal(1, s.Hexes.Count(h => h.Terrain == TerrainType.Desert));

        // Center (0, 0) must ALWAYS be Desert with NumberToken 0 and RobberHexId pointing to it
        var center = s.Hexes.Single(h => h.Q == 0 && h.R == 0);
        Assert.Equal(TerrainType.Desert, center.Terrain);
        Assert.Equal(0, center.NumberToken);
        Assert.Equal(0, center.CenterX);
        Assert.Equal(0, center.CenterY);
        Assert.Equal(center.Id, s.RobberHexId);

        var nonZeroTokens = s.Hexes.Where(h => h.NumberToken != 0).Select(h => h.NumberToken).OrderBy(x => x).ToArray();
        Assert.Equal(expectedTokens, nonZeroTokens);

        // No adjacent 6/8, no adjacent identical numbers, anti-clumping on Hills/Mountains and 4-tile terrains
        foreach (var h in s.Hexes)
        {
            if (h.NumberToken is 6 or 8)
            {
                foreach (var nid in h.NeighborHexIds)
                    Assert.NotInRange(s.Hexes[nid].NumberToken, 6, 8);
            }
            if (h.NumberToken > 0)
            {
                foreach (var nid in h.NeighborHexIds)
                    Assert.NotEqual(h.NumberToken, s.Hexes[nid].NumberToken);
            }
            if (h.Terrain is TerrainType.Hills or TerrainType.Mountains)
            {
                foreach (var nid in h.NeighborHexIds)
                    Assert.NotEqual(h.Terrain, s.Hexes[nid].Terrain);
            }
            else if (h.Terrain != TerrainType.Desert)
            {
                int sameNeighbors = h.NeighborHexIds.Count(nid => s.Hexes[nid].Terrain == h.Terrain);
                Assert.True(sameNeighbors <= 1, $"Terrain {h.Terrain} clumped with {sameNeighbors} same-terrain neighbors.");
            }
        }

        // Per-resource hot-number cap (<= 1 of 6/8) & pip balance
        foreach (var t in new[] { TerrainType.Forest, TerrainType.Fields, TerrainType.Pasture })
        {
            var tiles = s.Hexes.Where(h => h.Terrain == t).ToList();
            Assert.True(tiles.Count(h => h.NumberToken is 6 or 8) <= 1, $"More than one 6/8 on {t}");
            Assert.InRange(tiles.Sum(h => TokenPips(h.NumberToken)), 10, 16);
        }
        foreach (var t in new[] { TerrainType.Hills, TerrainType.Mountains })
        {
            var tiles = s.Hexes.Where(h => h.Terrain == t).ToList();
            Assert.True(tiles.Count(h => h.NumberToken is 6 or 8) <= 1, $"More than one 6/8 on {t}");
            Assert.InRange(tiles.Sum(h => TokenPips(h.NumberToken)), 7, 13);
        }

        // 9 harbors (4x 3:1, 5x 2:1) wired to 18 distinct coastal vertices, no 6/8 self-port collision
        Assert.Equal(4, s.Harbors.Count(h => h.Type == HarborType.Any3To1));
        foreach (var ht in new[] { HarborType.Lumber, HarborType.Brick, HarborType.Wool, HarborType.Grain, HarborType.Ore })
            Assert.Equal(1, s.Harbors.Count(h => h.Type == ht));

        var harborVerts = new HashSet<int>();
        foreach (var hb in s.Harbors)
        {
            var va = s.Vertices[hb.VertexA];
            var vb = s.Vertices[hb.VertexB];
            Assert.Equal(hb.Type, va.Harbor);
            Assert.Equal(hb.Type, vb.Harbor);
            Assert.True(harborVerts.Add(va.Id));
            Assert.True(harborVerts.Add(vb.Id));

            var matchTerrain = HarborTerrain(hb.Type);
            if (matchTerrain != null)
            {
                var touching = va.AdjacentHexIds.Union(vb.AdjacentHexIds);
                Assert.DoesNotContain(touching, hid =>
                    s.Hexes[hid].Terrain == matchTerrain && s.Hexes[hid].NumberToken is 6 or 8);
            }
        }
        Assert.Equal(18, harborVerts.Count);
    }

    [Fact]
    public void BoardGenerator_ProducesValidSpiralLayoutAcrossSeeds()
    {
        for (int seed = 1; seed <= 50; seed++)
        {
            var s = CatanEngine.CreateGame($"seed-{seed}", ThreeSeats(), new Random(seed));
            AssertBalancedCenterDesertBoard(s);
        }
    }

    [Fact]
    public void BoardGenerator_FallbackAndHarborSynergy_HoldUnderDegenerateRng()
    {
        var s = CatanEngine.CreateGame("fallback", ThreeSeats(), new ScriptedRandom(0));
        AssertBalancedCenterDesertBoard(s);
    }

    [Fact]
    public void SnakeSetup_EnforcesDistanceRule_GrantsSecondResources_AndSetsRoadLength()
    {
        var rng = new Random(7);
        var s = CatanEngine.CreateGame("snake", ThreeSeats(), rng);

        int[] expectedOrder = [0, 1, 2, 2, 1, 0];
        var placedOrder = new List<int>();
        var secondSettlementGains = new Dictionary<int, Dictionary<ResourceType, int>>();

        for (int step = 0; step < 6; step++)
        {
            Assert.Equal(GamePhase.SetupSettlement, s.Phase);
            Assert.Equal(expectedOrder[step], s.CurrentSeat);
            placedOrder.Add(s.CurrentSeat);

            int seat = s.CurrentSeat;
            var validVerts = CatanEngine.GetValidSetupSettlementVertices(s);
            int chosenV = validVerts[0];

            // Occupied vertex rejected on later steps
            if (step > 0)
            {
                var occupied = s.Vertices.First(v => v.OwnerSeat != null);
                Assert.False(CatanEngine.ApplyAction(s, seat, new GameActionRequest { Type = "PlaceSetupSettlement", VertexId = occupied.Id }, rng).Ok);
                var adjacent = s.Vertices[occupied.AdjacentVertexIds[0]];
                Assert.False(CatanEngine.ApplyAction(s, seat, new GameActionRequest { Type = "PlaceSetupSettlement", VertexId = adjacent.Id }, rng).Ok);
            }

            // Capture expected second-settlement resources
            var expectedGain = new Dictionary<ResourceType, int>();
            if (step >= 3)
            {
                foreach (var hid in s.Vertices[chosenV].AdjacentHexIds)
                {
                    var res = CatanEngine.TerrainToResource(s.Hexes[hid].Terrain);
                    if (res != null)
                        expectedGain[res.Value] = expectedGain.GetValueOrDefault(res.Value) + 1;
                }
                secondSettlementGains[seat] = expectedGain;
            }

            var bankBefore = new Dictionary<ResourceType, int>(s.Bank);
            Assert.True(CatanEngine.ApplyAction(s, seat, new GameActionRequest { Type = "PlaceSetupSettlement", VertexId = chosenV }, rng).Ok);
            Assert.Equal(GamePhase.SetupRoad, s.Phase);

            if (step >= 3)
            {
                foreach (var r in CatanEngine.AllResources)
                {
                    int exp = expectedGain.GetValueOrDefault(r);
                    Assert.Equal(exp, s.Players[seat].Hand[r]);
                    Assert.Equal(bankBefore[r] - exp, s.Bank[r]);
                }
            }

            // Reject a setup road that does not touch the newly placed settlement
            var disconnectedEdge = s.Edges.First(e => e.OwnerSeat == null && e.VertexA != chosenV && e.VertexB != chosenV);
            Assert.False(CatanEngine.ApplyAction(s, seat, new GameActionRequest { Type = "PlaceSetupRoad", EdgeId = disconnectedEdge.Id }, rng).Ok);

            var validRoad = CatanEngine.GetValidRoadEdges(s, seat, chosenV)[0];
            Assert.True(CatanEngine.ApplyAction(s, seat, new GameActionRequest { Type = "PlaceSetupRoad", EdgeId = validRoad }, rng).Ok);
            Assert.True(s.Players[seat].LongestRoadLength >= 1);
        }

        Assert.Equal(expectedOrder, placedOrder);
        Assert.Equal(GamePhase.RollDice, s.Phase);
        Assert.Equal(0, s.CurrentSeat);
        Assert.Equal(3, secondSettlementGains.Count);
        Assert.All(s.Players, p => Assert.InRange(p.LongestRoadLength, 1, 2));
    }

    [Fact]
    public void DiceSeven_EnforcesFloorHalfDiscard_MovesRobber_AndSteals()
    {
        var s = CreatePostSetupGame(3, seed: 11);
        ResetBoardOwnership(s);

        // Place settlements for seats 1 and 2 on a non-desert target hex so moving robber gives 2 steal targets
        var targetHex = s.Hexes.First(h => h.Id != s.RobberHexId);
        s.Vertices[targetHex.VertexIds[0]].OwnerSeat = 1;
        s.Vertices[targetHex.VertexIds[2]].OwnerSeat = 2;

        // Hands: seat 0 = 9 cards (must discard 4), seat 1 = 7 (exempt), seat 2 = 8 (must discard 4)
        GiveFromBank(s, 0, ResourceType.Lumber, 5);
        GiveFromBank(s, 0, ResourceType.Brick, 4);
        GiveFromBank(s, 1, ResourceType.Wool, 7);
        GiveFromBank(s, 2, ResourceType.Ore, 4);
        GiveFromBank(s, 2, ResourceType.Grain, 4);

        s.Phase = GamePhase.RollDice;
        s.CurrentSeat = 0;

        var rollRng = new ScriptedRandom(3, 4); // sum = 7
        var rollRes = CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "RollDice" }, rollRng);
        Assert.True(rollRes.Ok, rollRes.Error);
        Assert.Equal(GamePhase.Discard, s.Phase);
        Assert.Equal([0, 2], s.PendingDiscardSeats);

        // Wrong count rejected
        Assert.False(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "Discard",
            Resources = new() { [ResourceType.Lumber] = 3 }
        }, rollRng).Ok);

        // Exempt player rejected
        Assert.False(CatanEngine.ApplyAction(s, 1, new GameActionRequest
        {
            Type = "Discard",
            Resources = new() { [ResourceType.Wool] = 3 }
        }, rollRng).Ok);

        int bankLumberBefore = s.Bank[ResourceType.Lumber];
        int bankOreBefore = s.Bank[ResourceType.Ore];

        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "Discard",
            Resources = new() { [ResourceType.Lumber] = 2, [ResourceType.Brick] = 2 }
        }, rollRng).Ok);
        Assert.Equal(GamePhase.Discard, s.Phase);

        Assert.True(CatanEngine.ApplyAction(s, 2, new GameActionRequest
        {
            Type = "Discard",
            Resources = new() { [ResourceType.Ore] = 2, [ResourceType.Grain] = 2 }
        }, rollRng).Ok);

        Assert.Equal(GamePhase.MoveRobber, s.Phase);
        Assert.Equal(bankLumberBefore + 2, s.Bank[ResourceType.Lumber]);
        Assert.Equal(bankOreBefore + 2, s.Bank[ResourceType.Ore]);

        // Cannot keep robber on same hex
        Assert.False(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "MoveRobber",
            HexId = s.RobberHexId
        }, rollRng).Ok);

        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "MoveRobber",
            HexId = targetHex.Id
        }, rollRng).Ok);

        Assert.Equal(GamePhase.Steal, s.Phase);
        Assert.Contains(1, s.StealCandidateSeats);
        Assert.Contains(2, s.StealCandidateSeats);

        int p0Before = s.Players[0].TotalCards;
        int p1Before = s.Players[1].TotalCards;
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "Steal",
            TargetSeat = 1
        }, new ScriptedRandom(0)).Ok);

        Assert.Equal(GamePhase.MainTurn, s.Phase);
        Assert.Equal(p0Before + 1, s.Players[0].TotalCards);
        Assert.Equal(p1Before - 1, s.Players[1].TotalCards);
    }

    [Fact]
    public void ProductionRoll_PopulatesRollSequenceAndLastPayouts_AndHandlesBankShortage()
    {
        var s = CreatePostSetupGame(3, seed: 19);
        ResetBoardOwnership(s);

        var forestHex = s.Hexes.First(h => h.Terrain == TerrainType.Forest && h.NumberToken != 0);
        forestHex.NumberToken = 6;
        // Disable other 6s for deterministic isolation
        foreach (var other in s.Hexes.Where(h => h.Id != forestHex.Id && h.NumberToken == 6))
            other.NumberToken = 12;

        // Move robber onto another hex first
        var blockedHex = s.Hexes.First(h => h.Id != forestHex.Id && h.Terrain == TerrainType.Hills);
        blockedHex.NumberToken = 6;
        s.RobberHexId = blockedHex.Id;

        int vCity = forestHex.VertexIds[0];
        int vSettle = forestHex.VertexIds[2];
        int vBlocked = blockedHex.VertexIds.First(vid => vid != vCity && vid != vSettle);

        s.Vertices[vCity].OwnerSeat = 0;
        s.Vertices[vCity].IsCity = true;
        s.Vertices[vSettle].OwnerSeat = 1;
        s.Vertices[vBlocked].OwnerSeat = 2;

        // 1. Normal payout + robber block verification
        s.Phase = GamePhase.RollDice;
        var res1 = CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "RollDice" }, new ScriptedRandom(3, 3));
        Assert.True(res1.Ok, res1.Error);
        Assert.Equal(1, s.RollSequence);
        Assert.Equal(2, s.Players[0].Hand[ResourceType.Lumber]);
        Assert.Equal(1, s.Players[1].Hand[ResourceType.Lumber]);
        Assert.Equal(0, s.Players[2].Hand[ResourceType.Brick]); // Blocked by robber

        Assert.Contains(s.LastPayouts, p =>
            p.VertexId == vCity && p.HexId == forestHex.Id && p.Seat == 0 && p.Resource == ResourceType.Lumber && p.Amount == 2);
        Assert.Contains(s.LastPayouts, p =>
            p.VertexId == vSettle && p.HexId == forestHex.Id && p.Seat == 1 && p.Resource == ResourceType.Lumber && p.Amount == 1);
        Assert.DoesNotContain(s.LastPayouts, p => p.HexId == blockedHex.Id);

        // 2. Multi-player bank exhaustion (bank=1, demand=2+1 -> nobody gets Lumber)
        s.Bank[ResourceType.Lumber] = 1;
        s.Phase = GamePhase.RollDice;
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "RollDice" }, new ScriptedRandom(2, 4)).Ok);
        Assert.Equal(2, s.RollSequence);
        Assert.Equal(1, s.Bank[ResourceType.Lumber]);
        Assert.Equal(2, s.Players[0].Hand[ResourceType.Lumber]);
        Assert.Equal(1, s.Players[1].Hand[ResourceType.Lumber]);
        Assert.Empty(s.LastPayouts);

        // 3. Single-player bank shortage (bank=1, city demands 2 -> receives 1, bank becomes 0)
        s.Vertices[vSettle].OwnerSeat = null;
        s.Phase = GamePhase.RollDice;
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "RollDice" }, new ScriptedRandom(1, 5)).Ok);
        Assert.Equal(3, s.RollSequence);
        Assert.Equal(0, s.Bank[ResourceType.Lumber]);
        Assert.Equal(3, s.Players[0].Hand[ResourceType.Lumber]);
        var payout = Assert.Single(s.LastPayouts);
        Assert.Equal(new ResourcePayout(vCity, forestHex.Id, 0, ResourceType.Lumber, 1), payout);
    }

    [Fact]
    public void MaritimeAndHarborTrades_Enforce4To1_3To1_And2To1Rates()
    {
        var s = CreatePostSetupGame(2, seed: 5);
        ResetBoardOwnership(s);
        var rng = new Random(1);

        // Default 4:1
        Assert.Equal(4, CatanEngine.GetBestPortRates(s, 0)[ResourceType.Lumber]);
        GiveFromBank(s, 0, ResourceType.Lumber, 3);
        Assert.False(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "MaritimeTrade",
            GiveResource = ResourceType.Lumber,
            ReceiveResource = ResourceType.Ore
        }, rng).Ok);
        GiveFromBank(s, 0, ResourceType.Lumber, 1);
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "MaritimeTrade",
            GiveResource = ResourceType.Lumber,
            ReceiveResource = ResourceType.Ore
        }, rng).Ok);
        Assert.Equal(0, s.Players[0].Hand[ResourceType.Lumber]);
        Assert.Equal(1, s.Players[0].Hand[ResourceType.Ore]);

        // 3:1 Harbor
        var h3 = s.Harbors.First(h => h.Type == HarborType.Any3To1);
        s.Vertices[h3.VertexA].OwnerSeat = 0;
        Assert.Equal(3, CatanEngine.GetBestPortRates(s, 0)[ResourceType.Brick]);
        GiveFromBank(s, 0, ResourceType.Brick, 3);
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "MaritimeTrade",
            GiveResource = ResourceType.Brick,
            ReceiveResource = ResourceType.Grain
        }, rng).Ok);
        Assert.Equal(0, s.Players[0].Hand[ResourceType.Brick]);
        Assert.Equal(1, s.Players[0].Hand[ResourceType.Grain]);

        // 2:1 Specific Resource Harbor
        var hOre = s.Harbors.First(h => h.Type == HarborType.Ore);
        s.Vertices[hOre.VertexA].OwnerSeat = 0;
        Assert.Equal(2, CatanEngine.GetBestPortRates(s, 0)[ResourceType.Ore]);
        Assert.Equal(3, CatanEngine.GetBestPortRates(s, 0)[ResourceType.Wool]);
        GiveFromBank(s, 0, ResourceType.Ore, 1); // now has 2 Ore
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "MaritimeTrade",
            GiveResource = ResourceType.Ore,
            ReceiveResource = ResourceType.Wool
        }, rng).Ok);
        Assert.Equal(0, s.Players[0].Hand[ResourceType.Ore]);
        Assert.Equal(1, s.Players[0].Hand[ResourceType.Wool]);
    }

    [Fact]
    public void PlayerTrade_OfferRespondExecuteAndCancel()
    {
        var s = CreatePostSetupGame(3, seed: 23);
        ResetBoardOwnership(s);
        var rng = new Random(1);

        GiveFromBank(s, 0, ResourceType.Lumber, 2);
        GiveFromBank(s, 1, ResourceType.Ore, 1);
        // Seat 2 has no Ore

        // Reject empty and overlapping offers
        Assert.False(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "OfferTrade",
            Give = new(),
            Want = new() { [ResourceType.Ore] = 1 }
        }, rng).Ok);
        Assert.False(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "OfferTrade",
            Give = new() { [ResourceType.Lumber] = 1 },
            Want = new() { [ResourceType.Lumber] = 1 }
        }, rng).Ok);

        // Post valid offer
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "OfferTrade",
            Give = new() { [ResourceType.Lumber] = 1 },
            Want = new() { [ResourceType.Ore] = 1 }
        }, rng).Ok);
        int offerId = s.ActiveTrades[0].Id;

        // Seat 2 cannot accept without Ore
        Assert.False(CatanEngine.ApplyAction(s, 2, new GameActionRequest { Type = "RespondTrade", OfferId = offerId, Accept = true }, rng).Ok);
        // Seat 2 declines, seat 1 accepts
        Assert.True(CatanEngine.ApplyAction(s, 2, new GameActionRequest { Type = "RespondTrade", OfferId = offerId, Accept = false }, rng).Ok);
        Assert.True(CatanEngine.ApplyAction(s, 1, new GameActionRequest { Type = "RespondTrade", OfferId = offerId, Accept = true }, rng).Ok);

        // Cannot execute with declining player
        Assert.False(CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "ExecuteTrade", OfferId = offerId, TargetSeat = 2 }, rng).Ok);

        // Execute with seat 1
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "ExecuteTrade", OfferId = offerId, TargetSeat = 1 }, rng).Ok);
        Assert.Empty(s.ActiveTrades);
        Assert.Equal(1, s.Players[0].Hand[ResourceType.Lumber]);
        Assert.Equal(1, s.Players[0].Hand[ResourceType.Ore]);
        Assert.Equal(1, s.Players[1].Hand[ResourceType.Lumber]);
        Assert.Equal(0, s.Players[1].Hand[ResourceType.Ore]);

        // Post & cancel
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "OfferTrade",
            Give = new() { [ResourceType.Lumber] = 1 },
            Want = new() { [ResourceType.Brick] = 1 }
        }, rng).Ok);
        int cancelId = s.ActiveTrades[0].Id;
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "CancelTrade", OfferId = cancelId }, rng).Ok);
        Assert.Empty(s.ActiveTrades);
    }

    [Fact]
    public void DevCards_AllFive_EnforceTurnLock_AndOnePerTurnCap()
    {
        var s = CreatePostSetupGame(3, seed: 31);
        ResetBoardOwnership(s);
        var rng = new Random(1);

        // Seed starting settlement/road for RoadBuilding
        var baseVert = s.Vertices[0];
        baseVert.OwnerSeat = 0;

        // Buy a dev card on Turn 1 -> cannot play on same turn
        GiveFromBank(s, 0, ResourceType.Wool, 1);
        GiveFromBank(s, 0, ResourceType.Grain, 1);
        GiveFromBank(s, 0, ResourceType.Ore, 1);
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "BuyDevCard" }, rng).Ok);
        var bought = Assert.Single(s.Players[0].DevCards);
        Assert.Equal(s.TurnNumber, bought.BoughtOnTurn);
        if (bought.Type != DevCardType.VictoryPoint)
        {
            Assert.False(CatanEngine.ApplyAction(s, 0, new GameActionRequest
            {
                Type = "PlayDevCard",
                DevCard = bought.Type,
                Resource1 = ResourceType.Ore,
                Resource2 = ResourceType.Grain
            }, rng).Ok);
        }

        // Load all 5 dev cards bought on an earlier turn
        s.Players[0].DevCards.Clear();
        s.TurnNumber = 2;
        s.PlayedDevCardThisTurn = false;
        s.Players[0].DevCards.AddRange([
            new DevCardInstance { Type = DevCardType.Knight, BoughtOnTurn = 1 },
            new DevCardInstance { Type = DevCardType.RoadBuilding, BoughtOnTurn = 1 },
            new DevCardInstance { Type = DevCardType.YearOfPlenty, BoughtOnTurn = 1 },
            new DevCardInstance { Type = DevCardType.Monopoly, BoughtOnTurn = 1 },
            new DevCardInstance { Type = DevCardType.VictoryPoint, BoughtOnTurn = 1 }
        ]);

        // VictoryPoint cannot be manually played, counts in private VP only
        Assert.Equal(1, CatanEngine.GetPublicVp(s, 0));
        Assert.Equal(2, CatanEngine.GetTotalVp(s, 0));
        Assert.False(CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "PlayDevCard", DevCard = DevCardType.VictoryPoint }, rng).Ok);

        // 1. Knight + 1/turn cap
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "PlayDevCard", DevCard = DevCardType.Knight }, rng).Ok);
        Assert.Equal(1, s.Players[0].PlayedKnights);
        Assert.Equal(GamePhase.MoveRobber, s.Phase);
        var moveHex = s.Hexes.First(h => h.Id != s.RobberHexId);
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "MoveRobber", HexId = moveHex.Id }, rng).Ok);
        Assert.Equal(GamePhase.MainTurn, s.Phase);
        Assert.False(CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "PlayDevCard", DevCard = DevCardType.YearOfPlenty, Resource1 = ResourceType.Ore, Resource2 = ResourceType.Grain }, rng).Ok);

        // 2. RoadBuilding on next turn
        s.TurnNumber++;
        s.PlayedDevCardThisTurn = false;
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "PlayDevCard", DevCard = DevCardType.RoadBuilding }, rng).Ok);
        Assert.Equal(GamePhase.RoadBuilding, s.Phase);
        Assert.Equal(2, s.FreeRoadsRemaining);
        var freeEdge1 = CatanEngine.GetValidRoadEdges(s, 0)[0];
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "BuildRoadBuilding", EdgeId = freeEdge1 }, rng).Ok);
        Assert.Equal(1, s.FreeRoadsRemaining);
        var freeEdge2 = CatanEngine.GetValidRoadEdges(s, 0)[0];
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "BuildRoadBuilding", EdgeId = freeEdge2 }, rng).Ok);
        Assert.Equal(GamePhase.MainTurn, s.Phase);

        // 3. YearOfPlenty on next turn
        s.TurnNumber++;
        s.PlayedDevCardThisTurn = false;
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "PlayDevCard",
            DevCard = DevCardType.YearOfPlenty,
            Resource1 = ResourceType.Ore,
            Resource2 = ResourceType.Brick
        }, rng).Ok);
        Assert.Equal(1, s.Players[0].Hand[ResourceType.Ore]);
        Assert.Equal(1, s.Players[0].Hand[ResourceType.Brick]);

        // 4. Monopoly on next turn
        GiveFromBank(s, 1, ResourceType.Wool, 3);
        GiveFromBank(s, 2, ResourceType.Wool, 2);
        s.TurnNumber++;
        s.PlayedDevCardThisTurn = false;
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest
        {
            Type = "PlayDevCard",
            DevCard = DevCardType.Monopoly,
            Resource1 = ResourceType.Wool
        }, rng).Ok);
        Assert.Equal(5, s.Players[0].Hand[ResourceType.Wool]);
        Assert.Equal(0, s.Players[1].Hand[ResourceType.Wool]);
        Assert.Equal(0, s.Players[2].Hand[ResourceType.Wool]);
    }

    [Fact]
    public void LongestRoad_Transfers_Ties_AndBreaksOnOpponentSettlement()
    {
        var s = CreatePostSetupGame(3, seed: 37);
        ResetBoardOwnership(s);
        var rng = new Random(1);

        // Build seat 0 path of length 5
        var path0 = FindSimpleEdgePath(s, 5);
        var path0Edges = new HashSet<int>(path0);
        var path0Verts = path0.SelectMany(eid => new[] { s.Edges[eid].VertexA, s.Edges[eid].VertexB }).ToHashSet();

        // Build seat 1 disjoint path of length 6
        var path1 = FindSimpleEdgePath(s, 6, blockedEdges: path0Edges, forbiddenVertices: path0Verts);

        // Give seat 0 first edge's anchor settlement & build 5 roads via engine
        var anchor0 = s.Edges[path0[0]].VertexA;
        s.Vertices[anchor0].OwnerSeat = 0;
        GiveFromBank(s, 0, ResourceType.Lumber, 5);
        GiveFromBank(s, 0, ResourceType.Brick, 5);
        foreach (var eid in path0)
            Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "BuildRoad", EdgeId = eid }, rng).Ok);

        Assert.Equal(5, s.Players[0].LongestRoadLength);
        Assert.Equal(0, s.LongestRoadSeat);

        // Build 5 roads for seat 1 -> tie keeps seat 0
        s.CurrentSeat = 1;
        s.Vertices[s.Edges[path1[0]].VertexA].OwnerSeat = 1;
        GiveFromBank(s, 1, ResourceType.Lumber, 6);
        GiveFromBank(s, 1, ResourceType.Brick, 6);
        foreach (var eid in path1.Take(5))
            Assert.True(CatanEngine.ApplyAction(s, 1, new GameActionRequest { Type = "BuildRoad", EdgeId = eid }, rng).Ok);

        Assert.Equal(5, s.Players[1].LongestRoadLength);
        Assert.Equal(0, s.LongestRoadSeat); // Keeps on tie

        // Seat 1 extends to 6 -> transfers to seat 1
        Assert.True(CatanEngine.ApplyAction(s, 1, new GameActionRequest { Type = "BuildRoad", EdgeId = path1[5] }, rng).Ok);
        Assert.Equal(6, s.Players[1].LongestRoadLength);
        Assert.Equal(1, s.LongestRoadSeat);

        // Find an interior vertex in the middle of seat 1's 6-edge path (vertex between edges 2 and 3)
        var e2 = s.Edges[path1[2]];
        var e3 = s.Edges[path1[3]];
        int splitVertex = (e2.VertexA == e3.VertexA || e2.VertexA == e3.VertexB) ? e2.VertexA : e2.VertexB;
        Assert.True(CatanEngine.DistanceRuleOk(s, splitVertex));

        // Connect seat 0 to splitVertex (simulate via direct ownership of adjacent edge not in path1, then BuildSettlement)
        var entryEdge = s.Vertices[splitVertex].AdjacentEdgeIds.First(eid => !path1.Contains(eid));
        s.Edges[entryEdge].OwnerSeat = 0;

        s.CurrentSeat = 0;
        GiveFromBank(s, 0, ResourceType.Lumber, 1);
        GiveFromBank(s, 0, ResourceType.Brick, 1);
        GiveFromBank(s, 0, ResourceType.Wool, 1);
        GiveFromBank(s, 0, ResourceType.Grain, 1);
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "BuildSettlement", VertexId = splitVertex }, rng).Ok);

        // Seat 1's road is split 3 + 3 (< 5), so Longest Road transfers back to seat 0 (length 5)
        Assert.Equal(3, s.Players[1].LongestRoadLength);
        Assert.Equal(0, s.LongestRoadSeat);
    }

    [Fact]
    public void LargestArmy_AwardsAtThree_KeepsOnTie_AndTransfersOnOvertake()
    {
        var s = CreatePostSetupGame(2, seed: 41);
        ResetBoardOwnership(s);
        var rng = new Random(1);
        s.TurnNumber = 2;

        // Seat 0 plays 2 knights -> no award yet
        for (int i = 0; i < 2; i++)
        {
            s.Players[0].DevCards.Add(new DevCardInstance { Type = DevCardType.Knight, BoughtOnTurn = 1 });
            s.CurrentSeat = 0;
            s.Phase = GamePhase.MainTurn;
            s.PlayedDevCardThisTurn = false;
            Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "PlayDevCard", DevCard = DevCardType.Knight }, rng).Ok);
            Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "MoveRobber", HexId = s.Hexes.First(h => h.Id != s.RobberHexId).Id }, rng).Ok);
            Assert.Null(s.LargestArmySeat);
        }

        // Seat 0 plays 3rd knight -> awarded (+2 VP)
        s.Players[0].DevCards.Add(new DevCardInstance { Type = DevCardType.Knight, BoughtOnTurn = 1 });
        s.PlayedDevCardThisTurn = false;
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "PlayDevCard", DevCard = DevCardType.Knight }, rng).Ok);
        Assert.Equal(0, s.LargestArmySeat);
        Assert.Equal(2, CatanEngine.GetPublicVp(s, 0));
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "MoveRobber", HexId = s.Hexes.First(h => h.Id != s.RobberHexId).Id }, rng).Ok);

        // Seat 1 plays 3 knights -> tie keeps seat 0
        for (int i = 0; i < 3; i++)
        {
            s.Players[1].DevCards.Add(new DevCardInstance { Type = DevCardType.Knight, BoughtOnTurn = 1 });
            s.CurrentSeat = 1;
            s.Phase = GamePhase.MainTurn;
            s.PlayedDevCardThisTurn = false;
            Assert.True(CatanEngine.ApplyAction(s, 1, new GameActionRequest { Type = "PlayDevCard", DevCard = DevCardType.Knight }, rng).Ok);
            Assert.True(CatanEngine.ApplyAction(s, 1, new GameActionRequest { Type = "MoveRobber", HexId = s.Hexes.First(h => h.Id != s.RobberHexId).Id }, rng).Ok);
            Assert.Equal(0, s.LargestArmySeat);
        }

        // Seat 1 plays 4th knight -> transfers to seat 1
        s.Players[1].DevCards.Add(new DevCardInstance { Type = DevCardType.Knight, BoughtOnTurn = 1 });
        s.PlayedDevCardThisTurn = false;
        Assert.True(CatanEngine.ApplyAction(s, 1, new GameActionRequest { Type = "PlayDevCard", DevCard = DevCardType.Knight }, rng).Ok);
        Assert.Equal(1, s.LargestArmySeat);
        Assert.Equal(0, CatanEngine.GetPublicVp(s, 0));
        Assert.Equal(2, CatanEngine.GetPublicVp(s, 1));
    }

    [Fact]
    public void VictoryDetection_AtTenVp_EndsGameAndRevealsPrivateState()
    {
        var s = CreatePostSetupGame(2, seed: 53);
        ResetBoardOwnership(s);
        var rng = new Random(1);

        // Seat 0: 4 cities (8 VP) + 1 hidden VP card (9 VP)
        var cityVerts = new List<int>();
        foreach (var v in s.Vertices)
        {
            if (CatanEngine.DistanceRuleOk(s, v.Id))
            {
                v.OwnerSeat = 0;
                v.IsCity = true;
                cityVerts.Add(v.Id);
                if (cityVerts.Count == 4) break;
            }
        }
        s.Players[0].DevCards.Add(new DevCardInstance { Type = DevCardType.VictoryPoint, BoughtOnTurn = 1 });
        GiveFromBank(s, 1, ResourceType.Lumber, 3);

        // Verify hidden VP card keeps seat 1 from seeing seat 0's hand/private VP before GameOver
        var midView = CatanEngine.ProjectForSeat(s, 1);
        Assert.Null(midView.Players[0].PrivateVp);
        Assert.Null(midView.Players[0].Hand);
        Assert.Equal(8, midView.Players[0].PublicVp);
        Assert.Equal(9, CatanEngine.GetTotalVp(s, 0));

        // Build 5th settlement -> 10 VP -> GameOver
        int winVertex = s.Vertices.First(v => CatanEngine.DistanceRuleOk(s, v.Id)).Id;
        var winEdge = s.Vertices[winVertex].AdjacentEdgeIds[0];
        s.Edges[winEdge].OwnerSeat = 0;
        GiveFromBank(s, 0, ResourceType.Lumber, 1);
        GiveFromBank(s, 0, ResourceType.Brick, 1);
        GiveFromBank(s, 0, ResourceType.Wool, 1);
        GiveFromBank(s, 0, ResourceType.Grain, 1);

        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "BuildSettlement", VertexId = winVertex }, rng).Ok);
        Assert.Equal(GamePhase.GameOver, s.Phase);
        Assert.Equal(0, s.WinnerSeat);

        // Further actions rejected
        Assert.False(CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "EndTurn" }, rng).Ok);

        // All hands and private VP revealed to seat 1 after GameOver
        var endView = CatanEngine.ProjectForSeat(s, 1);
        Assert.Equal(10, endView.Players[0].PrivateVp);
        Assert.NotNull(endView.Players[0].Hand);
        Assert.NotNull(endView.Players[1].Hand);
    }

    [Fact]
    public void SetupRollOrder_SortsHighestDescending_WithFcfsTieBreak()
    {
        var seats = new List<(int? UserId, string Name, bool IsBot, BotDifficulty Difficulty)>
        {
            (1, "Alice", false, BotDifficulty.Medium),
            (2, "Bob", false, BotDifficulty.Medium),
            (3, "Carol", false, BotDifficulty.Medium),
            (4, "Dave", false, BotDifficulty.Medium)
        };
        var s = CatanEngine.CreateGame("order-test", seats, new Random(7), rollForTurnOrder: true);
        Assert.Equal(GamePhase.SetupRollOrder, s.Phase);

        // Dave rolls FIRST and gets 9 (4+5)
        Assert.True(CatanEngine.ApplyAction(s, 3, new GameActionRequest { Type = "RollForOrder" }, new ScriptedRandom(3, 4)).Ok);
        // Duplicate roll rejected
        Assert.False(CatanEngine.ApplyAction(s, 3, new GameActionRequest { Type = "RollForOrder" }, new ScriptedRandom(5, 5)).Ok);

        // Bob rolls SECOND and gets 12 (6+6) -> highest!
        Assert.True(CatanEngine.ApplyAction(s, 1, new GameActionRequest { Type = "RollForOrder" }, new ScriptedRandom(5, 5)).Ok);
        // Alice rolls THIRD and gets 9 (3+6) -> tied with Dave, but Dave rolled FIRST (FCFS)!
        Assert.True(CatanEngine.ApplyAction(s, 0, new GameActionRequest { Type = "RollForOrder" }, new ScriptedRandom(2, 5)).Ok);
        // Carol rolls FOURTH and gets 4 (2+2) -> lowest
        Assert.True(CatanEngine.ApplyAction(s, 2, new GameActionRequest { Type = "RollForOrder" }, new ScriptedRandom(1, 1)).Ok);

        Assert.Equal(GamePhase.SetupSettlement, s.Phase);
        Assert.Equal(0, s.CurrentSeat);
        Assert.Empty(s.OrderRolls);

        // Expected descending order with FCFS tie-break: Bob (12), Dave (9, 1st), Alice (9, 3rd), Carol (4)
        Assert.Equal(["Bob", "Dave", "Alice", "Carol"], s.Players.Select(p => p.Name).ToArray());
        Assert.Equal([0, 1, 2, 3], s.Players.Select(p => p.Seat).ToArray());
    }

    [Fact]
    public void SetupRollOrder_BotAiAndAfkFallback_RollAutomatically()
    {
        var seats = new List<(int? UserId, string Name, bool IsBot, BotDifficulty Difficulty)>
        {
            (1, "Human", false, BotDifficulty.Medium),
            (null, "Bot1", true, BotDifficulty.Easy)
        };
        var s = CatanEngine.CreateGame("order-bot-test", seats, new Random(19), rollForTurnOrder: true);

        var botMove = BotAI.ChooseNextAction(s, new Random(19));
        Assert.NotNull(botMove);
        Assert.Equal(1, botMove!.Value.Seat);
        Assert.Equal("RollForOrder", botMove.Value.Action.Type);

        var fallback = BotAI.ChooseFallbackActionForSeat(s, 0, new Random(19));
        Assert.NotNull(fallback);
        Assert.Equal("RollForOrder", fallback!.Type);
    }
}
