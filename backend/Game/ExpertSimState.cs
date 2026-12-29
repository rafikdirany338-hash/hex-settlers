using System.Numerics;

namespace HexSettlers.Api.Game;

internal sealed class ExpertSimState
{
    public GameState Source { get; private set; }
    public int Seat { get; private set; }
    public int PlayerCount { get; private set; }
    public int TurnNumber { get; private set; }

    public int[] MyHand { get; private set; }
    public int[] Bank { get; private set; }
    public sbyte[] VertexOwner { get; private set; }
    public bool[] VertexIsCity { get; private set; }
    public sbyte[] EdgeOwner { get; private set; }

    public int RemainingRoads { get; set; }
    public int RemainingSettlements { get; set; }
    public int RemainingCities { get; set; }
    public int DevDeckCount { get; set; }
    public bool PlayedDevCardThisTurn { get; set; }

    public int MyPlayedKnights { get; set; }
    public int MyVpDevCards { get; set; }
    public int MyPlayableKnights { get; set; }
    public int MyPlayableRoadBuilding { get; set; }
    public int MyPlayableYearOfPlenty { get; set; }
    public int MyPlayableMonopoly { get; set; }
    public int FreshDevCardsBought { get; set; }

    public int? LongestRoadSeat { get; set; }
    public int? LargestArmySeat { get; set; }
    public int[] LongestRoadLengths { get; private set; }
    public int[] PublicVps { get; private set; }

    public int RobberHexId { get; set; }
    public int BoughtResMask { get; set; }
    public int SoldResMask { get; set; }
    public int MaritimeTradesDone { get; set; }
    public double ExtraTacticalBonus { get; set; }

    private ExpertSimState(
        GameState source,
        int seat,
        int playerCount,
        int turnNumber,
        int[] myHand,
        int[] bank,
        sbyte[] vertexOwner,
        bool[] vertexIsCity,
        sbyte[] edgeOwner,
        int[] longestRoadLengths,
        int[] publicVps)
    {
        Source = source;
        Seat = seat;
        PlayerCount = playerCount;
        TurnNumber = turnNumber;
        MyHand = myHand;
        Bank = bank;
        VertexOwner = vertexOwner;
        VertexIsCity = vertexIsCity;
        EdgeOwner = edgeOwner;
        LongestRoadLengths = longestRoadLengths;
        PublicVps = publicVps;
    }

    public static ExpertSimState FromGameState(GameState s, int seat)
    {
        int pCount = s.Players.Count;
        int vCount = s.Vertices.Count;
        int eCount = s.Edges.Count;

        var me = s.Players[seat];
        var myHand = new int[5];
        var bank = new int[5];
        for (int i = 0; i < 5; i++)
        {
            var r = (ResourceType)i;
            myHand[i] = me.Hand.TryGetValue(r, out int hq) ? hq : 0;
            bank[i] = s.Bank.TryGetValue(r, out int bq) ? bq : 0;
        }

        var vOwner = new sbyte[vCount];
        var vCity = new bool[vCount];
        for (int i = 0; i < vCount; i++)
        {
            var v = s.Vertices[i];
            vOwner[i] = v.OwnerSeat.HasValue ? (sbyte)v.OwnerSeat.Value : (sbyte)-1;
            vCity[i] = v.IsCity;
        }

        var eOwner = new sbyte[eCount];
        for (int i = 0; i < eCount; i++)
        {
            var e = s.Edges[i];
            eOwner[i] = e.OwnerSeat.HasValue ? (sbyte)e.OwnerSeat.Value : (sbyte)-1;
        }

        int vpCards = 0;
        int knights = 0;
        int roadBuilding = 0;
        int yearOfPlenty = 0;
        int monopoly = 0;
        foreach (var d in me.DevCards)
        {
            if (d.Type == DevCardType.VictoryPoint)
            {
                vpCards++;
                continue;
            }
            if (d.BoughtOnTurn < s.TurnNumber)
            {
                switch (d.Type)
                {
                    case DevCardType.Knight: knights++; break;
                    case DevCardType.RoadBuilding: roadBuilding++; break;
                    case DevCardType.YearOfPlenty: yearOfPlenty++; break;
                    case DevCardType.Monopoly: monopoly++; break;
                }
            }
        }

        var lrLengths = new int[pCount];
        var pubVps = new int[pCount];
        for (int i = 0; i < pCount; i++)
        {
            lrLengths[i] = s.Players[i].LongestRoadLength;
            pubVps[i] = CatanEngine.GetPublicVp(s, i);
        }

        var sim = new ExpertSimState(s, seat, pCount, s.TurnNumber, myHand, bank, vOwner, vCity, eOwner, lrLengths, pubVps)
        {
            RemainingRoads = me.RemainingRoads,
            RemainingSettlements = me.RemainingSettlements,
            RemainingCities = me.RemainingCities,
            DevDeckCount = s.DevDeck.Count,
            PlayedDevCardThisTurn = s.PlayedDevCardThisTurn,
            MyPlayedKnights = me.PlayedKnights,
            MyVpDevCards = vpCards,
            MyPlayableKnights = knights,
            MyPlayableRoadBuilding = roadBuilding,
            MyPlayableYearOfPlenty = yearOfPlenty,
            MyPlayableMonopoly = monopoly,
            FreshDevCardsBought = 0,
            LongestRoadSeat = s.LongestRoadSeat,
            LargestArmySeat = s.LargestArmySeat,
            RobberHexId = s.RobberHexId,
            BoughtResMask = 0,
            SoldResMask = 0,
            MaritimeTradesDone = 0,
            ExtraTacticalBonus = 0.0
        };

        return sim;
    }

    public ExpertSimState Clone()
    {
        var copy = new ExpertSimState(
            Source,
            Seat,
            PlayerCount,
            TurnNumber,
            (int[])MyHand.Clone(),
            (int[])Bank.Clone(),
            (sbyte[])VertexOwner.Clone(),
            (bool[])VertexIsCity.Clone(),
            (sbyte[])EdgeOwner.Clone(),
            (int[])LongestRoadLengths.Clone(),
            (int[])PublicVps.Clone())
        {
            RemainingRoads = RemainingRoads,
            RemainingSettlements = RemainingSettlements,
            RemainingCities = RemainingCities,
            DevDeckCount = DevDeckCount,
            PlayedDevCardThisTurn = PlayedDevCardThisTurn,
            MyPlayedKnights = MyPlayedKnights,
            MyVpDevCards = MyVpDevCards,
            MyPlayableKnights = MyPlayableKnights,
            MyPlayableRoadBuilding = MyPlayableRoadBuilding,
            MyPlayableYearOfPlenty = MyPlayableYearOfPlenty,
            MyPlayableMonopoly = MyPlayableMonopoly,
            FreshDevCardsBought = FreshDevCardsBought,
            LongestRoadSeat = LongestRoadSeat,
            LargestArmySeat = LargestArmySeat,
            RobberHexId = RobberHexId,
            BoughtResMask = BoughtResMask,
            SoldResMask = SoldResMask,
            MaritimeTradesDone = MaritimeTradesDone,
            ExtraTacticalBonus = ExtraTacticalBonus
        };
        return copy;
    }

    public int MyHandTotal() => MyHand[0] + MyHand[1] + MyHand[2] + MyHand[3] + MyHand[4];

    public int GetMyTotalVp() => PublicVps[Seat] + MyVpDevCards;

    public int[] GetMyPortRates()
    {
        bool has3to1 = false;
        var rates = new[] { 4, 4, 4, 4, 4 };
        var vertices = Source.Vertices;
        for (int i = 0; i < vertices.Count; i++)
        {
            if (VertexOwner[i] != Seat) continue;
            var harbor = vertices[i].Harbor;
            if (harbor == null) continue;
            switch (harbor.Value)
            {
                case HarborType.Any3To1: has3to1 = true; break;
                case HarborType.Lumber: rates[0] = 2; break;
                case HarborType.Brick: rates[1] = 2; break;
                case HarborType.Wool: rates[2] = 2; break;
                case HarborType.Grain: rates[3] = 2; break;
                case HarborType.Ore: rates[4] = 2; break;
            }
        }
        if (has3to1)
        {
            for (int i = 0; i < 5; i++)
                if (rates[i] > 3) rates[i] = 3;
        }
        return rates;
    }

    public bool CanAfford(Dictionary<ResourceType, int> cost)
    {
        foreach (var kv in cost)
        {
            if (MyHand[(int)kv.Key] < kv.Value) return false;
        }
        return true;
    }

    private void PayBank(Dictionary<ResourceType, int> cost)
    {
        foreach (var kv in cost)
        {
            int idx = (int)kv.Key;
            MyHand[idx] -= kv.Value;
            Bank[idx] += kv.Value;
        }
    }

    public bool DistanceRuleOk(int vertexId)
    {
        if (vertexId < 0 || vertexId >= VertexOwner.Length) return false;
        if (VertexOwner[vertexId] != -1) return false;
        var adj = Source.Vertices[vertexId].AdjacentVertexIds;
        for (int i = 0; i < adj.Count; i++)
        {
            if (VertexOwner[adj[i]] != -1) return false;
        }
        return true;
    }

    public bool EndpointConnects(int vertexId, int playerSeat)
    {
        if (VertexOwner[vertexId] == playerSeat) return true;
        if (VertexOwner[vertexId] != -1) return false; // Blocked by opponent settlement/city
        var adjEdges = Source.Vertices[vertexId].AdjacentEdgeIds;
        for (int i = 0; i < adjEdges.Count; i++)
        {
            if (EdgeOwner[adjEdges[i]] == playerSeat) return true;
        }
        return false;
    }

    public List<int> GetValidCityVertices()
    {
        var result = new List<int>();
        if (RemainingCities <= 0) return result;
        for (int i = 0; i < VertexOwner.Length; i++)
        {
            if (VertexOwner[i] == Seat && !VertexIsCity[i])
                result.Add(i);
        }
        return result;
    }

    public List<int> GetValidBuildSettlementVertices()
    {
        var result = new List<int>();
        if (RemainingSettlements <= 0) return result;
        var vertices = Source.Vertices;
        for (int i = 0; i < vertices.Count; i++)
        {
            if (!DistanceRuleOk(i)) continue;
            var adjEdges = vertices[i].AdjacentEdgeIds;
            for (int j = 0; j < adjEdges.Count; j++)
            {
                if (EdgeOwner[adjEdges[j]] == Seat)
                {
                    result.Add(i);
                    break;
                }
            }
        }
        return result;
    }

    public List<int> GetValidRoadEdges(int? mustTouchVertex = null)
    {
        var result = new List<int>();
        if (RemainingRoads <= 0) return result;
        var edges = Source.Edges;
        for (int i = 0; i < edges.Count; i++)
        {
            if (EdgeOwner[i] != -1) continue;
            var e = edges[i];
            if (mustTouchVertex.HasValue)
            {
                if (e.VertexA == mustTouchVertex.Value || e.VertexB == mustTouchVertex.Value)
                    result.Add(i);
            }
            else if (EndpointConnects(e.VertexA, Seat) || EndpointConnects(e.VertexB, Seat))
            {
                result.Add(i);
            }
        }
        return result;
    }

    public int ComputeLongestRoadForSeat(int playerSeat)
    {
        var vertices = Source.Vertices;
        var edges = Source.Edges;
        int eCount = edges.Count;
        int vCount = vertices.Count;

        Span<bool> used = eCount <= 128 ? stackalloc bool[eCount] : new bool[eCount];
        Span<bool> isStart = vCount <= 128 ? stackalloc bool[vCount] : new bool[vCount];

        bool anyEdge = false;
        for (int i = 0; i < eCount; i++)
        {
            if (EdgeOwner[i] == playerSeat)
            {
                isStart[edges[i].VertexA] = true;
                isStart[edges[i].VertexB] = true;
                anyEdge = true;
            }
        }
        if (!anyEdge) return 0;

        int best = 0;
        for (int vId = 0; vId < vCount; vId++)
        {
            if (!isStart[vId]) continue;
            int found = LongestRoadDfs(vId, 0, playerSeat, vertices, edges, used);
            if (found > best) best = found;
        }
        return best;
    }

    private int LongestRoadDfs(
        int vId,
        int depth,
        int playerSeat,
        List<Vertex> vertices,
        List<Edge> edges,
        Span<bool> used)
    {
        int best = depth;
        var adjEdges = vertices[vId].AdjacentEdgeIds;
        for (int i = 0; i < adjEdges.Count; i++)
        {
            int eId = adjEdges[i];
            if (used[eId] || EdgeOwner[eId] != playerSeat) continue;
            var e = edges[eId];
            int nextV = e.VertexA == vId ? e.VertexB : e.VertexA;
            used[eId] = true;

            int owner = VertexOwner[nextV];
            int cand;
            if (owner != -1 && owner != playerSeat)
            {
                cand = depth + 1; // Blocked by opponent settlement/city
            }
            else
            {
                cand = LongestRoadDfs(nextV, depth + 1, playerSeat, vertices, edges, used);
            }
            if (cand > best) best = cand;
            used[eId] = false;
        }
        return best;
    }

    public void RecomputeLongestRoad()
    {
        int? prev = LongestRoadSeat;
        int maxLen = 0;
        for (int i = 0; i < PlayerCount; i++)
        {
            int len = ComputeLongestRoadForSeat(i);
            LongestRoadLengths[i] = len;
            if (len > maxLen) maxLen = len;
        }

        if (maxLen < 5)
        {
            LongestRoadSeat = null;
            return;
        }

        if (prev.HasValue && prev.Value >= 0 && prev.Value < PlayerCount && LongestRoadLengths[prev.Value] == maxLen)
            return;

        int leader = -1;
        int count = 0;
        for (int i = 0; i < PlayerCount; i++)
        {
            if (LongestRoadLengths[i] == maxLen)
            {
                leader = i;
                count++;
            }
        }
        LongestRoadSeat = count == 1 ? leader : null;
    }

    private void RecomputeLargestArmy()
    {
        int? prev = LargestArmySeat;
        int maxK = 0;
        Span<int> knights = PlayerCount <= 8 ? stackalloc int[PlayerCount] : new int[PlayerCount];
        for (int i = 0; i < PlayerCount; i++)
        {
            int k = i == Seat ? MyPlayedKnights : Source.Players[i].PlayedKnights;
            knights[i] = k;
            if (k > maxK) maxK = k;
        }

        if (maxK < 3)
        {
            LargestArmySeat = null;
            return;
        }

        if (prev.HasValue && prev.Value >= 0 && prev.Value < PlayerCount && knights[prev.Value] == maxK)
            return;

        int leader = -1;
        int count = 0;
        for (int i = 0; i < PlayerCount; i++)
        {
            if (knights[i] == maxK)
            {
                leader = i;
                count++;
            }
        }
        LargestArmySeat = count == 1 ? leader : null;
    }

    public void RecomputePublicVps()
    {
        for (int i = 0; i < PlayerCount; i++) PublicVps[i] = 0;
        for (int i = 0; i < VertexOwner.Length; i++)
        {
            int o = VertexOwner[i];
            if (o >= 0 && o < PlayerCount)
                PublicVps[o] += VertexIsCity[i] ? 2 : 1;
        }
        if (LongestRoadSeat.HasValue && LongestRoadSeat.Value >= 0 && LongestRoadSeat.Value < PlayerCount)
            PublicVps[LongestRoadSeat.Value] += 2;
        if (LargestArmySeat.HasValue && LargestArmySeat.Value >= 0 && LargestArmySeat.Value < PlayerCount)
            PublicVps[LargestArmySeat.Value] += 2;
    }

    public bool TryBuildCity(int vertexId)
    {
        if (RemainingCities <= 0) return false;
        if (!CanAfford(CatanEngine.CityCost)) return false;
        if (vertexId < 0 || vertexId >= VertexOwner.Length) return false;
        if (VertexOwner[vertexId] != Seat || VertexIsCity[vertexId]) return false;

        PayBank(CatanEngine.CityCost);
        VertexIsCity[vertexId] = true;
        RemainingCities--;
        RemainingSettlements++;
        RecomputePublicVps();
        return true;
    }

    public bool TryBuildSettlement(int vertexId)
    {
        if (RemainingSettlements <= 0) return false;
        if (!CanAfford(CatanEngine.SettlementCost)) return false;
        if (!DistanceRuleOk(vertexId)) return false;

        bool connected = false;
        var adjEdges = Source.Vertices[vertexId].AdjacentEdgeIds;
        for (int i = 0; i < adjEdges.Count; i++)
        {
            if (EdgeOwner[adjEdges[i]] == Seat)
            {
                connected = true;
                break;
            }
        }
        if (!connected) return false;

        PayBank(CatanEngine.SettlementCost);
        VertexOwner[vertexId] = (sbyte)Seat;
        VertexIsCity[vertexId] = false;
        RemainingSettlements--;
        RecomputeLongestRoad(); // Detects cutting an opponent's road
        RecomputePublicVps();
        return true;
    }

    public bool TryBuildRoad(int edgeId, bool free = false)
    {
        if (RemainingRoads <= 0) return false;
        if (!free && !CanAfford(CatanEngine.RoadCost)) return false;
        if (edgeId < 0 || edgeId >= EdgeOwner.Length || EdgeOwner[edgeId] != -1) return false;

        var e = Source.Edges[edgeId];
        if (!EndpointConnects(e.VertexA, Seat) && !EndpointConnects(e.VertexB, Seat)) return false;

        if (!free) PayBank(CatanEngine.RoadCost);
        EdgeOwner[edgeId] = (sbyte)Seat;
        RemainingRoads--;
        RecomputeLongestRoad();
        RecomputePublicVps();
        return true;
    }

    public bool TryBuyDevCard()
    {
        if (DevDeckCount <= 0) return false;
        if (!CanAfford(CatanEngine.DevCardCost)) return false;

        PayBank(CatanEngine.DevCardCost);
        DevDeckCount--;
        FreshDevCardsBought++;
        return true;
    }

    public bool TryMaritimeTrade(ResourceType give, ResourceType recv)
    {
        if (give == recv || !Enum.IsDefined(give) || !Enum.IsDefined(recv)) return false;
        int giveIdx = (int)give;
        int recvIdx = (int)recv;
        int giveBit = 1 << giveIdx;
        int recvBit = 1 << recvIdx;
        if ((BoughtResMask & giveBit) != 0 || (SoldResMask & recvBit) != 0) return false;

        int rate = GetMyPortRates()[giveIdx];
        if (MyHand[giveIdx] < rate || Bank[recvIdx] < 1) return false;

        MyHand[giveIdx] -= rate;
        Bank[giveIdx] += rate;
        Bank[recvIdx]--;
        MyHand[recvIdx]++;
        SoldResMask |= giveBit;
        BoughtResMask |= recvBit;
        MaritimeTradesDone++;
        return true;
    }

    public bool TryPlayYearOfPlenty(ResourceType r1, ResourceType r2)
    {
        if (PlayedDevCardThisTurn || MyPlayableYearOfPlenty <= 0) return false;
        if (!Enum.IsDefined(r1) || !Enum.IsDefined(r2)) return false;

        int i1 = (int)r1;
        int i2 = (int)r2;
        int bankTotal = Bank[0] + Bank[1] + Bank[2] + Bank[3] + Bank[4];
        if (bankTotal == 0) return false;
        if (bankTotal == 1)
        {
            if (Bank[i1] <= 0 && Bank[i2] <= 0) return false;
        }
        else
        {
            bool enough = i1 == i2
                ? Bank[i1] >= 2
                : Bank[i1] >= 1 && Bank[i2] >= 1;
            if (!enough) return false;
        }

        MyPlayableYearOfPlenty--;
        PlayedDevCardThisTurn = true;
        if (Bank[i1] > 0) { Bank[i1]--; MyHand[i1]++; }
        if (Bank[i2] > 0) { Bank[i2]--; MyHand[i2]++; }
        return true;
    }

    public bool TryPlayMonopoly(ResourceType target, int estimatedCardsGained)
    {
        if (PlayedDevCardThisTurn || MyPlayableMonopoly <= 0) return false;
        if (!Enum.IsDefined(target)) return false;

        MyPlayableMonopoly--;
        PlayedDevCardThisTurn = true;
        if (estimatedCardsGained > 0)
        {
            MyHand[(int)target] += estimatedCardsGained;
            // Opponent denial swing: removing cards from rivals disrupts their tempo too
            ExtraTacticalBonus += estimatedCardsGained * 2.2;
        }
        return true;
    }

    public bool TryPlayKnight(int targetHexId, bool targetHasCards)
    {
        if (PlayedDevCardThisTurn || MyPlayableKnights <= 0) return false;
        if (targetHexId < 0 || targetHexId >= Source.Hexes.Count || targetHexId == RobberHexId) return false;

        MyPlayableKnights--;
        PlayedDevCardThisTurn = true;
        MyPlayedKnights++;
        RecomputeLargestArmy();
        RecomputePublicVps();

        RobberHexId = targetHexId;

        // Tactical bonus captures steal value & opponent production suppression
        // (own pip unblock/block and Largest Army VP are already evaluated directly from state)
        var hex = Source.Hexes[targetHexId];
        var res = CatanEngine.TerrainToResource(hex.Terrain);
        int pips = ExpertPositionEvaluator.Pips(hex.NumberToken);
        var scarcity = ExpertPositionEvaluator.ComputeBoardResourceScarcity(Source);

        bool hitsSelf = false;
        bool stopsNineVp = false;
        double oppSuppress = 0.0;
        if (res.HasValue && pips > 0)
        {
            double rWeight = scarcity[(int)res.Value] * (res.Value is ResourceType.Grain or ResourceType.Ore ? 1.15 : 1.0);
            for (int i = 0; i < hex.VertexIds.Count; i++)
            {
                int vId = hex.VertexIds[i];
                int o = VertexOwner[vId];
                if (o < 0 || o >= PlayerCount) continue;
                double mult = VertexIsCity[vId] ? 2.0 : 1.0;
                if (o == Seat)
                {
                    hitsSelf = true;
                }
                else
                {
                    int oppVp = PublicVps[o];
                    if (oppVp >= 9) stopsNineVp = true;
                    double threat = ExpertPositionEvaluator.ComputeOpponentThreat(Source, Seat, o);
                    oppSuppress += mult * pips * rWeight * (0.28 + threat * 0.045 + (oppVp >= 8 ? 0.5 : 0.0));
                }
            }
        }

        double tactical = Math.Min(oppSuppress, 9.5);
        if (targetHasCards) tactical += 3.5;
        if (hitsSelf && !stopsNineVp) tactical -= 4.5;
        ExtraTacticalBonus += tactical;
        return true;
    }
}

internal static class ExpertPositionEvaluator
{
    public static int Pips(int token) => token switch
    {
        2 or 12 => 1,
        3 or 11 => 2,
        4 or 10 => 3,
        5 or 9 => 4,
        6 or 8 => 5,
        _ => 0
    };

    public static double[] ComputeBoardResourceScarcity(GameState s)
    {
        var totalPips = new int[5];
        for (int i = 0; i < s.Hexes.Count; i++)
        {
            var h = s.Hexes[i];
            var res = CatanEngine.TerrainToResource(h.Terrain);
            if (res.HasValue)
                totalPips[(int)res.Value] += Pips(h.NumberToken);
        }

        var scarcity = new double[5];
        for (int i = 0; i < 5; i++)
            scarcity[i] = Math.Clamp(13.0 / Math.Max(4, totalPips[i]), 0.85, 1.55);
        return scarcity;
    }

    public static int[] EstimateOpponentResourceCountsPublic(GameState s, int seat)
    {
        var est = new int[5];
        int oppTotalCards = 0;
        for (int i = 0; i < s.Players.Count; i++)
        {
            if (i != seat) oppTotalCards += s.Players[i].TotalCards;
        }
        if (oppTotalCards <= 0) return est;

        var me = s.Players[seat];
        int bankSum = 0;
        int myHandSum = 0;
        for (int r = 0; r < 5; r++)
        {
            var res = (ResourceType)r;
            bankSum += s.Bank.TryGetValue(res, out int bq) ? bq : 0;
            myHandSum += me.Hand.TryGetValue(res, out int hq) ? hq : 0;
        }

        // Exact public bank card counting whenever total supply is conserved at 95 (19 x 5)
        if (bankSum + myHandSum + oppTotalCards == 95)
        {
            for (int r = 0; r < 5; r++)
            {
                var res = (ResourceType)r;
                int bq = s.Bank.TryGetValue(res, out int b) ? b : 0;
                int hq = me.Hand.TryGetValue(res, out int h) ? h : 0;
                est[r] = Math.Clamp(19 - bq - hq, 0, oppTotalCards);
            }
            return est;
        }

        // Fallback: opponent board-production share * totalOpponentCards
        var oppPips = new double[5];
        double totalOppPips = 0.0;
        for (int i = 0; i < s.Hexes.Count; i++)
        {
            var h = s.Hexes[i];
            var res = CatanEngine.TerrainToResource(h.Terrain);
            if (!res.HasValue) continue;
            int p = Pips(h.NumberToken);
            if (p <= 0) continue;
            double robberFactor = h.Id == s.RobberHexId ? 0.25 : 1.0;

            for (int j = 0; j < h.VertexIds.Count; j++)
            {
                var v = s.Vertices[h.VertexIds[j]];
                if (v.OwnerSeat.HasValue && v.OwnerSeat.Value != seat)
                {
                    double contrib = (v.IsCity ? 2.0 : 1.0) * p * robberFactor;
                    oppPips[(int)res.Value] += contrib;
                    totalOppPips += contrib;
                }
            }
        }

        if (totalOppPips <= 0.0)
        {
            int per = oppTotalCards / 5;
            for (int r = 0; r < 5; r++) est[r] = per;
            return est;
        }

        for (int r = 0; r < 5; r++)
            est[r] = Math.Clamp((int)Math.Round(oppTotalCards * oppPips[r] / totalOppPips), 0, oppTotalCards);
        return est;
    }

    public static double ComputeOpponentThreat(GameState s, int mySeat, int oppSeat)
    {
        if (oppSeat < 0 || oppSeat >= s.Players.Count || oppSeat == mySeat) return 0.0;
        var opp = s.Players[oppSeat];
        int oppVp = CatanEngine.GetPublicVp(s, oppSeat);
        int myVp = CatanEngine.GetPublicVp(s, mySeat);

        double vpThreat = oppVp * 2.2;
        if (oppVp >= 6) vpThreat += (oppVp - 5) * 2.8;
        if (oppVp >= 8) vpThreat += (oppVp - 7) * 9.0;
        if (oppVp >= 9) vpThreat += 18.0;

        int oppDevs = opp.DevCards.Count; // Public count only
        double hiddenVpRisk = oppDevs * (oppVp >= 7 ? 4.2 : oppVp >= 6 ? 2.6 : oppVp >= 5 ? 1.8 : 1.0);

        double oppPips = 0.0;
        for (int i = 0; i < s.Vertices.Count; i++)
        {
            var v = s.Vertices[i];
            if (v.OwnerSeat != oppSeat) continue;
            double mult = v.IsCity ? 2.0 : 1.0;
            for (int j = 0; j < v.AdjacentHexIds.Count; j++)
            {
                var h = s.Hexes[v.AdjacentHexIds[j]];
                if (CatanEngine.TerrainToResource(h.Terrain).HasValue)
                    oppPips += mult * Pips(h.NumberToken) * (h.Id == s.RobberHexId ? 0.5 : 1.0);
            }
        }

        double armyThreat = s.LargestArmySeat == oppSeat ? 2.5 : opp.PlayedKnights >= 2 ? 2.0 : opp.PlayedKnights * 0.5;
        double roadThreat = s.LongestRoadSeat == oppSeat ? 2.5 : opp.LongestRoadLength >= 4 ? 1.8 : opp.LongestRoadLength >= 3 ? 0.6 : 0.0;
        double liquidity = Math.Min(opp.TotalCards, 10) * 0.35;
        double aheadBonus = oppVp > myVp ? (oppVp - myVp) * 1.4 : 0.0;

        return vpThreat + hiddenVpRisk + oppPips * 0.42 + armyThreat + roadThreat + liquidity + aheadBonus;
    }

    public static double EvaluateSingleSetupVertex(GameState s, int seat, int vertexId, double[] scarcity)
    {
        if (vertexId < 0 || vertexId >= s.Vertices.Count) return -1e9;
        var v = s.Vertices[vertexId];

        Span<int> resPips = stackalloc int[5];
        int resMask = 0;
        int numMask = 0;
        int producingHexes = 0;
        int totalPips = 0;
        double weightedPips = 0.0;

        for (int i = 0; i < v.AdjacentHexIds.Count; i++)
        {
            var h = s.Hexes[v.AdjacentHexIds[i]];
            var res = CatanEngine.TerrainToResource(h.Terrain);
            if (!res.HasValue) continue;
            int p = Pips(h.NumberToken);
            if (p <= 0) continue;

            int rIdx = (int)res.Value;
            resPips[rIdx] += p;
            resMask |= 1 << rIdx;
            if (h.NumberToken >= 2 && h.NumberToken <= 12)
                numMask |= 1 << h.NumberToken;
            totalPips += p;
            producingHexes++;

            // Soft scarcity + slight Grain/Ore bias without throwing away 2-3 raw pips
            double softScarcity = 0.72 + 0.28 * scarcity[rIdx];
            double roleBias = res.Value switch
            {
                ResourceType.Grain => 1.10,
                ResourceType.Ore => 1.08,
                ResourceType.Brick => 1.04,
                ResourceType.Lumber => 1.03,
                ResourceType.Wool => 0.96,
                _ => 1.0
            };
            weightedPips += p * softScarcity * roleBias;
        }

        int distinctRes = BitOperations.PopCount((uint)resMask);
        int distinctNums = BitOperations.PopCount((uint)numMask);

        double score = weightedPips * 2.25 + totalPips * 1.15;
        score += distinctRes * 2.1;
        score += distinctNums * 0.95;
        if (producingHexes == 3) score += 1.4;
        if (resPips[3] > 0 && resPips[4] > 0) score += 1.8; // Grain+Ore core
        if (resPips[0] > 0 && resPips[1] > 0) score += 1.2; // Lumber+Brick tempo

        // Duplicate number risk on same vertex reduces roll spread
        int dupNums = producingHexes - distinctNums;
        if (dupNums > 0) score -= dupNums * 0.9;

        // Harbor synergy
        if (v.Harbor.HasValue)
        {
            var hb = v.Harbor.Value;
            if (hb == HarborType.Any3To1)
            {
                score += 1.8 + totalPips * 0.12;
            }
            else
            {
                int rIdx = hb switch
                {
                    HarborType.Lumber => 0,
                    HarborType.Brick => 1,
                    HarborType.Wool => 2,
                    HarborType.Grain => 3,
                    HarborType.Ore => 4,
                    _ => -1
                };
                if (rIdx >= 0)
                    score += 1.4 + resPips[rIdx] * 0.55;
            }
        }

        // Mild expansion room check (2-hop open spots)
        int openRoom = 0;
        for (int i = 0; i < v.AdjacentVertexIds.Count; i++)
        {
            var mid = s.Vertices[v.AdjacentVertexIds[i]];
            for (int j = 0; j < mid.AdjacentVertexIds.Count; j++)
            {
                int candId = mid.AdjacentVertexIds[j];
                if (candId == vertexId) continue;
                var cand = s.Vertices[candId];
                if (cand.OwnerSeat != null) continue;
                if (v.AdjacentVertexIds.Contains(candId)) continue;
                bool ok = true;
                for (int k = 0; k < cand.AdjacentVertexIds.Count; k++)
                {
                    if (s.Vertices[cand.AdjacentVertexIds[k]].OwnerSeat != null)
                    { ok = false; break; }
                }
                if (ok) openRoom++;
            }
        }
        score += Math.Min(openRoom, 4) * 0.25;

        return score;
    }

    public static double EvaluateSetupPortfolio(GameState s, int seat, int v1, int v2, bool v2GrantsStartHand, double[] scarcity)
    {
        if (v1 < 0 || v1 >= s.Vertices.Count || v2 < 0 || v2 >= s.Vertices.Count || v1 == v2)
            return -1e9;
        var vert1 = s.Vertices[v1];
        var vert2 = s.Vertices[v2];
        if (vert1.AdjacentVertexIds.Contains(v2)) return -1e9;

        Span<int> resPips = stackalloc int[5];
        int resMask = 0;
        int numMask = 0;
        int totalProdHexes = 0;
        int totalPips = 0;
        bool has3to1 = vert1.Harbor == HarborType.Any3To1 || vert2.Harbor == HarborType.Any3To1;
        Span<bool> has2to1 = stackalloc bool[5];

        AccumulateSetupVertex(s, vert1, resPips, ref resMask, ref numMask, ref totalProdHexes, ref totalPips, ref has3to1, has2to1);
        AccumulateSetupVertex(s, vert2, resPips, ref resMask, ref numMask, ref totalProdHexes, ref totalPips, ref has3to1, has2to1);

        // Scarcity-weighted production with mild concave cap unless owning matching 2:1 port
        double score = 0.0;
        for (int r = 0; r < 5; r++)
        {
            int p = resPips[r];
            if (p <= 0) continue;
            double eff = p <= 6 ? p : has2to1[r] ? p : 6.0 + (p - 6) * 0.72;
            double roleBias = r switch
            {
                3 => 1.16, // Grain
                4 => 1.12, // Ore
                1 => 1.04, // Brick
                0 => 1.04, // Lumber
                2 => 0.96, // Wool
                _ => 1.0
            };
            double softScarcity = 0.72 + 0.28 * scarcity[r];
            score += eff * softScarcity * roleBias * 1.85;
        }

        // Resource coverage
        int distinctRes = BitOperations.PopCount((uint)resMask);
        score += distinctRes switch
        {
            5 => 10.5,
            4 => 6.2,
            3 => 1.8,
            _ => -3.5
        };

        // Specific missing-resource penalties
        bool strongOws = resPips[3] >= 4 && resPips[4] >= 4 && resPips[2] >= 3;
        if (resPips[3] == 0) score -= 5.2; // No Grain is brutal
        if (resPips[4] == 0) score -= 2.8;
        if (resPips[0] == 0) score -= (strongOws && (has3to1 || has2to1[3] || has2to1[4] || has2to1[2])) ? 1.2 : 2.8;
        if (resPips[1] == 0) score -= (strongOws && (has3to1 || has2to1[3] || has2to1[4] || has2to1[2])) ? 1.2 : 2.8;
        if (resPips[2] == 0) score -= 2.2;

        // Distinct dice-number spread (reliability across rolls)
        int distinctNums = BitOperations.PopCount((uint)numMask);
        score += distinctNums * 1.35;
        int dupNums = totalProdHexes - distinctNums;
        if (dupNums > 0) score -= dupNums * 0.75;

        // Archetype synergies: OWS, Road/Expansion, Port Engine
        if (strongOws)
            score += 3.8 + Math.Min(resPips[3], Math.Min(resPips[4], resPips[2])) * 0.4;
        if (resPips[0] >= 3 && resPips[1] >= 3 && resPips[3] >= 3 && resPips[2] >= 2)
            score += 3.2; // Balanced expansion engine

        for (int r = 0; r < 5; r++)
        {
            if (has2to1[r])
                score += 1.6 + resPips[r] * 0.72;
        }
        if (has3to1)
            score += 1.8 + Math.Min(totalPips, 24) * 0.14;

        // Starting hand bonus from 2nd settlement
        if (v2GrantsStartHand)
        {
            Span<int> startHand = stackalloc int[5];
            for (int i = 0; i < vert2.AdjacentHexIds.Count; i++)
            {
                var h = s.Hexes[vert2.AdjacentHexIds[i]];
                var res = CatanEngine.TerrainToResource(h.Terrain);
                if (res.HasValue && s.Bank.TryGetValue(res.Value, out int bq) && bq > 0)
                    startHand[(int)res.Value]++;
            }

            if (startHand[0] >= 1 && startHand[1] >= 1) score += 2.6; // Immediate road ready
            if (startHand[2] >= 1 && startHand[3] >= 1 && startHand[4] >= 1) score += 2.4; // DevCard ready
            int settleHave = (startHand[0] > 0 ? 1 : 0) + (startHand[1] > 0 ? 1 : 0) + (startHand[2] > 0 ? 1 : 0) + (startHand[3] > 0 ? 1 : 0);
            if (settleHave >= 3) score += 2.2;
            for (int r = 0; r < 5; r++)
                score += startHand[r] * (scarcity[r] * 0.45);
        }

        // Combined expansion room (unique 2-hop open spots around v1 or v2)
        int vCount = s.Vertices.Count;
        Span<bool> seen = vCount <= 128 ? stackalloc bool[vCount] : new bool[vCount];
        int roomCount = 0;
        double roomQuality = 0.0;
        for (int pass = 0; pass < 2; pass++)
        {
            var anchor = pass == 0 ? vert1 : vert2;
            for (int i = 0; i < anchor.AdjacentVertexIds.Count; i++)
            {
                var mid = s.Vertices[anchor.AdjacentVertexIds[i]];
                for (int j = 0; j < mid.AdjacentVertexIds.Count; j++)
                {
                    int candId = mid.AdjacentVertexIds[j];
                    if (candId == v1 || candId == v2 || seen[candId]) continue;
                    seen[candId] = true;
                    if (vert1.AdjacentVertexIds.Contains(candId) || vert2.AdjacentVertexIds.Contains(candId)) continue;
                    var cand = s.Vertices[candId];
                    if (cand.OwnerSeat != null) continue;
                    bool distOk = true;
                    for (int k = 0; k < cand.AdjacentVertexIds.Count; k++)
                    {
                        if (s.Vertices[cand.AdjacentVertexIds[k]].OwnerSeat != null)
                        { distOk = false; break; }
                    }
                    if (!distOk) continue;

                    int cp = 0;
                    for (int k = 0; k < cand.AdjacentHexIds.Count; k++)
                    {
                        var h = s.Hexes[cand.AdjacentHexIds[k]];
                        if (CatanEngine.TerrainToResource(h.Terrain).HasValue)
                            cp += Pips(h.NumberToken);
                    }
                    roomCount++;
                    if (cp >= 7) roomQuality += (cp - 5) * 0.25;
                }
            }
        }
        score += Math.Min(roomCount, 6) * 0.4 + Math.Min(roomQuality, 3.0);

        return score;
    }

    private static void AccumulateSetupVertex(
        GameState s,
        Vertex v,
        Span<int> resPips,
        ref int resMask,
        ref int numMask,
        ref int totalProdHexes,
        ref int totalPips,
        ref bool has3to1,
        Span<bool> has2to1)
    {
        for (int i = 0; i < v.AdjacentHexIds.Count; i++)
        {
            var h = s.Hexes[v.AdjacentHexIds[i]];
            var res = CatanEngine.TerrainToResource(h.Terrain);
            if (!res.HasValue) continue;
            int p = Pips(h.NumberToken);
            if (p <= 0) continue;
            int rIdx = (int)res.Value;
            resPips[rIdx] += p;
            resMask |= 1 << rIdx;
            if (h.NumberToken >= 2 && h.NumberToken <= 12)
                numMask |= 1 << h.NumberToken;
            totalProdHexes++;
            totalPips += p;
        }

        if (v.Harbor.HasValue)
        {
            switch (v.Harbor.Value)
            {
                case HarborType.Any3To1: has3to1 = true; break;
                case HarborType.Lumber: has2to1[0] = true; break;
                case HarborType.Brick: has2to1[1] = true; break;
                case HarborType.Wool: has2to1[2] = true; break;
                case HarborType.Grain: has2to1[3] = true; break;
                case HarborType.Ore: has2to1[4] = true; break;
            }
        }
    }

    public static double EvaluatePosition(ExpertSimState sim)
    {
        // 1. Instant Win
        int myVp = sim.GetMyTotalVp();
        if (myVp >= 10) return 1_000_000.0;

        var s = sim.Source;
        int seat = sim.Seat;
        double[] scarcity = ComputeBoardResourceScarcity(s);
        int[] portRates = sim.GetMyPortRates();

        // 2. Non-linear accelerating VP curve + opponent VP suppression delta
        double score = myVp * 26.0;
        if (myVp >= 6) score += (myVp - 5) * 6.0;
        if (myVp >= 8) score += (myVp - 7) * 12.0;
        if (myVp == 9) score += 26.0;

        int maxOppRoadLen = 0;
        int maxOppKnights = 0;
        for (int o = 0; o < sim.PlayerCount; o++)
        {
            if (o == seat) continue;
            int baseOppVp = CatanEngine.GetPublicVp(s, o);
            int curOppVp = sim.PublicVps[o];
            if (curOppVp < baseOppVp)
            {
                int drop = baseOppVp - curOppVp;
                score += drop * (baseOppVp >= 8 ? 19.0 : 13.5);
            }
            else if (curOppVp > baseOppVp)
            {
                score -= (curOppVp - baseOppVp) * 14.0;
            }

            int baseOppRoad = s.Players[o].LongestRoadLength;
            int curOppRoad = sim.LongestRoadLengths[o];
            if (curOppRoad < baseOppRoad && baseOppRoad >= 4)
                score += (baseOppRoad - curOppRoad) * 2.6;

            if (curOppRoad > maxOppRoadLen) maxOppRoadLen = curOppRoad;
            int ok = s.Players[o].PlayedKnights;
            if (ok > maxOppKnights) maxOppKnights = ok;
        }

        // 3. Production engine (settlements 1x, cities 2x, robber discounted)
        Span<double> myPips = stackalloc double[5];
        Span<double> rawPips = stackalloc double[5];
        int distinctNumsMask = 0;
        int mySettlements = 0;
        int myCities = 0;
        bool has3to1 = false;
        double totalEffPips = 0.0;

        var vertices = s.Vertices;
        for (int i = 0; i < vertices.Count; i++)
        {
            if (sim.VertexOwner[i] != seat) continue;
            var v = vertices[i];
            double mult = sim.VertexIsCity[i] ? 2.0 : 1.0;
            if (sim.VertexIsCity[i]) myCities++;
            else mySettlements++;
            if (v.Harbor == HarborType.Any3To1) has3to1 = true;

            for (int j = 0; j < v.AdjacentHexIds.Count; j++)
            {
                var h = s.Hexes[v.AdjacentHexIds[j]];
                var res = CatanEngine.TerrainToResource(h.Terrain);
                if (!res.HasValue) continue;
                int p = Pips(h.NumberToken);
                if (p <= 0) continue;
                int rIdx = (int)res.Value;
                double robberMult = h.Id == sim.RobberHexId ? 0.25 : 1.0;
                double eff = mult * p * robberMult;
                myPips[rIdx] += eff;
                rawPips[rIdx] += mult * p;
                totalEffPips += eff;
                if (h.NumberToken >= 2 && h.NumberToken <= 12)
                    distinctNumsMask |= 1 << h.NumberToken;
            }
        }

        // Phase-aware resource weights
        Span<double> phaseWeight = stackalloc double[5];
        if (myVp <= 4 && sim.TurnNumber <= 20)
        {
            phaseWeight[0] = 1.12; phaseWeight[1] = 1.12; phaseWeight[2] = 0.90; phaseWeight[3] = 1.16; phaseWeight[4] = 1.08;
        }
        else if (myVp <= 6)
        {
            phaseWeight[0] = 0.96; phaseWeight[1] = 0.96; phaseWeight[2] = 0.95; phaseWeight[3] = 1.24; phaseWeight[4] = 1.24;
        }
        else
        {
            phaseWeight[0] = 0.85; phaseWeight[1] = 0.85; phaseWeight[2] = 1.00; phaseWeight[3] = 1.30; phaseWeight[4] = 1.34;
        }

        double prodScore = 0.0;
        int coveredRes = 0;
        for (int r = 0; r < 5; r++)
        {
            double p = myPips[r];
            if (rawPips[r] > 0) coveredRes++;
            bool hasPort2 = portRates[r] == 2;
            double concave;
            if (p <= 6.0)
                concave = p;
            else if (p <= 10.0)
                concave = 6.0 + (p - 6.0) * (hasPort2 ? 1.0 : 0.78);
            else
                concave = 6.0 + 4.0 * (hasPort2 ? 1.0 : 0.78) + (p - 10.0) * (hasPort2 ? 0.85 : 0.50);
            prodScore += concave * scarcity[r] * phaseWeight[r] * 1.30;
        }

        // Distinct dice spread
        prodScore += BitOperations.PopCount((uint)distinctNumsMask) * 0.75;

        // Missing-resource engine penalties
        if (rawPips[3] == 0) prodScore -= 4.0;
        if (rawPips[4] == 0) prodScore -= 2.8;
        if (rawPips[0] == 0) prodScore -= myVp <= 5 ? 1.8 : 0.9;
        if (rawPips[1] == 0) prodScore -= myVp <= 5 ? 1.8 : 0.9;
        if (rawPips[2] == 0) prodScore -= 1.5;

        // OWS & balanced engine synergy
        double owsCore = Math.Min(myPips[3], Math.Min(myPips[4], myPips[2]));
        prodScore += owsCore * 0.35;
        if (myPips[3] >= 4 && myPips[4] >= 4 && sim.RemainingCities > 0 && mySettlements > 0)
            prodScore += 1.6;
        if (coveredRes == 5 && rawPips[0] >= 2 && rawPips[1] >= 2 && rawPips[2] >= 2 && rawPips[3] >= 2 && rawPips[4] >= 2)
            prodScore += 2.5;

        // Structural bonus for Cities (never lose a real City to speculative roads; strong engine foundation)
        double cityBonus = sim.PlayerCount == 2
            ? myCities * 8.0 + (myCities >= 1 ? 3.5 : 0.0)
            : myCities * 9.0 + (myCities >= 1 ? 3.5 : 0.0);
        score += prodScore + cityBonus;

        // 4. Port synergy
        for (int r = 0; r < 5; r++)
        {
            if (portRates[r] == 2)
                score += 2.0 + myPips[r] * 0.75;
        }
        if (has3to1)
            score += 1.6 + Math.Min(totalEffPips, 24.0) * 0.14;

        // 5. Expansion & road network (best open spots at 0, 1, 2 roads away)
        if (sim.RemainingSettlements > 0)
        {
            score += EvaluateExpansionPotential(sim, scarcity, rawPips, portRates, has3to1);
        }

        // 6. Longest Road & Largest Army
        int myRoadLen = sim.LongestRoadLengths[seat];
        if (sim.LongestRoadSeat == seat)
        {
            int lead = myRoadLen - maxOppRoadLen;
            score += lead switch
            {
                >= 3 => 4.0,
                2 => 3.0,
                1 => 1.5,
                _ => 0.0
            };
        }
        else if (myRoadLen >= 3)
        {
            int target = Math.Max(5, maxOppRoadLen + 1);
            int needed = target - myRoadLen;
            if (needed <= sim.RemainingRoads)
            {
                score += needed switch
                {
                    1 => sim.PlayerCount == 2 ? 3.8 : 4.2,
                    2 => 1.6,
                    3 => 0.5,
                    _ => 0.0
                };
            }
        }

        int myKnights = sim.MyPlayedKnights;
        if (sim.LargestArmySeat == seat)
        {
            int lead = myKnights - maxOppKnights;
            score += lead switch
            {
                >= 2 => 3.5,
                1 => 2.0,
                _ => 0.0
            };
        }
        else
        {
            int target = Math.Max(3, maxOppKnights + 1);
            int needed = target - myKnights;
            if (needed == 1)
                score += (sim.PlayerCount >= 3 ? 7.0 : 6.0) + (sim.MyPlayableKnights > 0 ? (sim.PlayerCount >= 3 ? 3.5 : 3.0) : 0.0);
            else if (needed == 2)
                score += 2.4 + (sim.MyPlayableKnights >= 2 ? 1.8 : 0.0);
            else if (myKnights >= 1)
                score += myKnights * 0.75;
        }

        // 7. Held dev card option value + FreshDevCardsBought EV (never beats immediate City/Settlement!)
        double devScore = 0.0;
        devScore += sim.MyPlayableMonopoly * 4.5;
        devScore += sim.MyPlayableRoadBuilding * (sim.RemainingRoads >= 2 ? 3.8 : sim.RemainingRoads == 1 ? 2.2 : 0.2);
        devScore += sim.MyPlayableYearOfPlenty * 2.0;
        devScore += sim.MyPlayableKnights * 3.2;

        double freshEv = myVp >= 7 ? (sim.PlayerCount >= 3 ? 9.4 : 8.8) : 7.4;
        if (sim.PlayerCount >= 3 && sim.LargestArmySeat != seat && myKnights >= 1)
            freshEv += 0.8;
        devScore += sim.FreshDevCardsBought * freshEv;
        score += devScore;

        // 8. Hand quality & sharp 7-card discard risk penalty
        int handTotal = sim.MyHandTotal();
        double handVal = 0.0;
        for (int r = 0; r < 5; r++)
        {
            int qty = sim.MyHand[r];
            if (qty <= 0) continue;
            double cardBase = r switch
            {
                3 => sim.RemainingCities > 0 ? 1.65 : 1.35,
                4 => sim.RemainingCities > 0 ? 1.60 : 1.15,
                0 => 1.35,
                1 => 1.35,
                2 => 1.25,
                _ => 1.25
            };
            double baseVal = cardBase * (0.65 + 0.35 * scarcity[r]) * 0.85;
            if (qty <= 3 || portRates[r] == 2)
                handVal += qty * baseVal;
            else
                handVal += 3 * baseVal + (qty - 3) * (baseVal * 0.62); // Monopoly/overstock exposure
        }

        // Strictly monotonic build-hand progress bonuses (prevents beam pruning right before building!)
        if (sim.RemainingCities > 0 && mySettlements > 0)
        {
            int missCity = Math.Max(0, 2 - sim.MyHand[3]) + Math.Max(0, 3 - sim.MyHand[4]);
            if (missCity == 0) handVal += 12.0;
            else if (missCity == 1) handVal += 4.2;
            else if (missCity == 2) handVal += 1.8;
        }
        if (sim.RemainingSettlements > 0 && sim.GetValidBuildSettlementVertices().Count > 0)
        {
            int missSettle = Math.Max(0, 1 - sim.MyHand[0]) + Math.Max(0, 1 - sim.MyHand[1])
                + Math.Max(0, 1 - sim.MyHand[2]) + Math.Max(0, 1 - sim.MyHand[3]);
            if (missSettle == 0) handVal += 9.0;
            else if (missSettle == 1) handVal += 2.6;
            else if (missSettle == 2) handVal += 1.0;
        }
        if (sim.DevDeckCount > 0)
        {
            int missDev = Math.Max(0, 1 - sim.MyHand[2]) + Math.Max(0, 1 - sim.MyHand[3]) + Math.Max(0, 1 - sim.MyHand[4]);
            if (missDev == 0) handVal += 2.6;
            else if (missDev == 1) handVal += 1.2;
        }

        // Sharp 7-card discard risk penalty when ending turn > 7 cards (scaled by player count)
        if (handTotal > 7)
        {
            double prob7 = 1.0 - Math.Pow(5.0 / 6.0, sim.PlayerCount);
            double expectedLost = handTotal / 2.0;
            handVal -= prob7 * expectedLost * 3.8 + (handTotal - 7) * 2.2;
        }

        score += handVal;
        score += sim.ExtraTacticalBonus;

        return score;
    }

    private static double EvaluateExpansionPotential(
        ExpertSimState sim,
        double[] scarcity,
        ReadOnlySpan<double> rawPips,
        int[] portRates,
        bool has3to1)
    {
        var s = sim.Source;
        var vertices = s.Vertices;
        var edges = s.Edges;
        int seat = sim.Seat;
        int vCount = vertices.Count;

        Span<int> dist = vCount <= 128 ? stackalloc int[vCount] : new int[vCount];
        Span<int> queue = vCount <= 128 ? stackalloc int[vCount] : new int[vCount];
        for (int i = 0; i < vCount; i++) dist[i] = 99;

        int head = 0, tail = 0;
        for (int i = 0; i < vCount; i++)
        {
            if (sim.VertexOwner[i] == seat)
            {
                dist[i] = 0;
                queue[tail++] = i;
            }
            else if (sim.VertexOwner[i] == -1)
            {
                var adjE = vertices[i].AdjacentEdgeIds;
                for (int j = 0; j < adjE.Count; j++)
                {
                    if (sim.EdgeOwner[adjE[j]] == seat)
                    {
                        dist[i] = 0;
                        queue[tail++] = i;
                        break;
                    }
                }
            }
        }

        // BFS up to 2 roads away through unowned edges & non-opponent-owned vertices
        while (head < tail)
        {
            int vId = queue[head++];
            int d = dist[vId];
            if (d >= 2) continue;

            var adjE = vertices[vId].AdjacentEdgeIds;
            for (int i = 0; i < adjE.Count; i++)
            {
                int eId = adjE[i];
                if (sim.EdgeOwner[eId] != -1) continue;
                var e = edges[eId];
                int nextV = e.VertexA == vId ? e.VertexB : e.VertexA;
                int owner = sim.VertexOwner[nextV];
                if (owner != -1 && owner != seat) continue;
                if (d + 1 < dist[nextV])
                {
                    dist[nextV] = d + 1;
                    queue[tail++] = nextV;
                }
            }
        }

        double d0Best1 = 0, d0Best2 = 0;
        double d1Best1 = 0, d1Best2 = 0;
        double d2Best1 = 0, d2Best2 = 0;

        for (int vId = 0; vId < vCount; vId++)
        {
            int d = dist[vId];
            if (d > 2 || !sim.DistanceRuleOk(vId)) continue;

            var v = vertices[vId];
            double spotScore = 0.0;
            for (int i = 0; i < v.AdjacentHexIds.Count; i++)
            {
                var h = s.Hexes[v.AdjacentHexIds[i]];
                var res = CatanEngine.TerrainToResource(h.Terrain);
                if (!res.HasValue) continue;
                int p = Pips(h.NumberToken);
                if (p <= 0) continue;
                int rIdx = (int)res.Value;
                double coverBonus = rawPips[rIdx] == 0 ? 1.55 : rawPips[rIdx] < 3 ? 1.2 : 1.0;
                spotScore += p * scarcity[rIdx] * coverBonus;
            }

            // Harbor bonus on target spot
            if (v.Harbor.HasValue)
            {
                var hb = v.Harbor.Value;
                if (hb == HarborType.Any3To1 && !has3to1)
                    spotScore += 3.2;
                else if (hb != HarborType.Any3To1)
                {
                    int rIdx = hb switch
                    {
                        HarborType.Lumber => 0,
                        HarborType.Brick => 1,
                        HarborType.Wool => 2,
                        HarborType.Grain => 3,
                        HarborType.Ore => 4,
                        _ => -1
                    };
                    if (rIdx >= 0 && portRates[rIdx] > 2)
                        spotScore += 2.0 + rawPips[rIdx] * 0.65;
                }
            }

            // Racing bonus if an opponent road/settlement is nearby
            bool oppNearby = false;
            var adjE = v.AdjacentEdgeIds;
            for (int i = 0; i < adjE.Count && !oppNearby; i++)
            {
                int eo = sim.EdgeOwner[adjE[i]];
                if (eo != -1 && eo != seat) { oppNearby = true; break; }
            }
            if (!oppNearby)
            {
                for (int i = 0; i < v.AdjacentVertexIds.Count && !oppNearby; i++)
                {
                    var mv = vertices[v.AdjacentVertexIds[i]];
                    for (int j = 0; j < mv.AdjacentEdgeIds.Count; j++)
                    {
                        int eo = sim.EdgeOwner[mv.AdjacentEdgeIds[j]];
                        if (eo != -1 && eo != seat) { oppNearby = true; break; }
                    }
                }
            }
            if (oppNearby && spotScore >= 6.0) spotScore += 2.4;

            if (d == 0) UpdateTop2(spotScore, ref d0Best1, ref d0Best2);
            else if (d == 1) UpdateTop2(spotScore, ref d1Best1, ref d1Best2);
            else UpdateTop2(spotScore, ref d2Best1, ref d2Best2);
        }

        // Bounded expansion potential so speculative roads never outscore real Cities or Settlements
        double exp = d0Best1 * 0.24 + d0Best2 * 0.08
                   + d1Best1 * 0.14 + d1Best2 * 0.04
                   + d2Best1 * 0.06 + d2Best2 * 0.02;
        return Math.Min(exp, sim.PlayerCount == 2 ? 10.5 : 9.0);
    }

    private static void UpdateTop2(double val, ref double best1, ref double best2)
    {
        if (val > best1) { best2 = best1; best1 = val; }
        else if (val > best2) { best2 = val; }
    }

    public static double EvaluateKeptHand(GameState s, int seat, int[] keptHand)
    {
        var me = s.Players[seat];
        double[] scarcity = ComputeBoardResourceScarcity(s);
        var portRates = CatanEngine.GetBestPortRates(s, seat);

        bool hasSettlement = false;
        for (int i = 0; i < s.Vertices.Count; i++)
        {
            if (s.Vertices[i].OwnerSeat == seat && !s.Vertices[i].IsCity)
            { hasSettlement = true; break; }
        }
        bool canUpgradeCity = me.RemainingCities > 0 && hasSettlement;
        bool hasOpenSettleSpot = me.RemainingSettlements > 0 && CatanEngine.GetValidBuildSettlementVertices(s, seat).Count > 0;
        bool canBuildRoad = me.RemainingRoads > 0 && CatanEngine.GetValidRoadEdges(s, seat).Count > 0;

        int l = keptHand[0], b = keptHand[1], w = keptHand[2], g = keptHand[3], o = keptHand[4];
        double score = 0.0;

        // Per-card scarcity & role value (prioritize Grain/Ore!)
        Span<double> cardWeight = [1.80, 1.80, 1.55, 2.65, 2.55];
        for (int r = 0; r < 5; r++)
        {
            int qty = keptHand[r];
            if (qty <= 0) continue;
            score += qty * cardWeight[r] * (0.75 + 0.25 * scarcity[r]);
            if (portRates[(ResourceType)r] == 2 && qty >= 2)
                score += (qty / 2) * 2.2;
        }

        // Exact closeness to City
        if (canUpgradeCity)
        {
            int missCity = Math.Max(0, 2 - g) + Math.Max(0, 3 - o);
            if (missCity == 0) score += 34.0;
            else if (missCity == 1) score += 20.0;
            else if (missCity == 2) score += 11.0;
            else if (missCity == 3) score += 4.0;
        }

        // Exact closeness to Settlement
        if (me.RemainingSettlements > 0)
        {
            int missSettle = Math.Max(0, 1 - l) + Math.Max(0, 1 - b) + Math.Max(0, 1 - w) + Math.Max(0, 1 - g);
            double spotMult = hasOpenSettleSpot ? 1.0 : 0.72;
            if (missSettle == 0) score += 30.0 * spotMult;
            else if (missSettle == 1) score += 17.0 * spotMult;
            else if (missSettle == 2) score += 8.0 * spotMult;
        }

        // Exact closeness to DevCard
        if (s.DevDeck.Count > 0)
        {
            int missDev = Math.Max(0, 1 - w) + Math.Max(0, 1 - g) + Math.Max(0, 1 - o);
            if (missDev == 0) score += 14.0;
            else if (missDev == 1) score += 5.5;
        }

        // Exact closeness to Road
        if (canBuildRoad)
        {
            int missRoad = Math.Max(0, 1 - l) + Math.Max(0, 1 - b);
            bool chaseLR = s.LongestRoadSeat != seat && me.LongestRoadLength >= 4;
            if (missRoad == 0) score += chaseLR ? 9.5 : 5.5;
            else if (missRoad == 1) score += chaseLR ? 3.5 : 1.5;
        }

        return score;
    }

    public static double ScoreRobberHex(GameState s, int seat, int hexId)
    {
        if (hexId < 0 || hexId >= s.Hexes.Count || hexId == s.RobberHexId)
            return -1e9;

        int pCount = s.Players.Count;
        Span<double> threats = pCount <= 8 ? stackalloc double[pCount] : new double[pCount];
        int topThreatSeat = -1;
        double topThreat = -1.0;
        for (int i = 0; i < pCount; i++)
        {
            if (i == seat) continue;
            double t = ComputeOpponentThreat(s, seat, i);
            threats[i] = t;
            if (t > topThreat) { topThreat = t; topThreatSeat = i; }
        }

        // Check if any clean opponent hex (zero self-harm) exists on the board
        bool anyCleanOppHex = false;
        for (int i = 0; i < s.Hexes.Count; i++)
        {
            if (i == s.RobberHexId) continue;
            var ch = s.Hexes[i];
            if (!CatanEngine.TerrainToResource(ch.Terrain).HasValue) continue;
            bool selfOn = false, oppOn = false;
            for (int j = 0; j < ch.VertexIds.Count; j++)
            {
                int? owner = s.Vertices[ch.VertexIds[j]].OwnerSeat;
                if (owner == seat) { selfOn = true; break; }
                if (owner.HasValue) oppOn = true;
            }
            if (!selfOn && oppOn) { anyCleanOppHex = true; break; }
        }

        var hex = s.Hexes[hexId];
        var res = CatanEngine.TerrainToResource(hex.Terrain);
        int pips = Pips(hex.NumberToken);
        if (!res.HasValue || pips <= 0)
            return -2.0; // Desert: harmless fallback if all opponent hexes hurt us

        double[] scarcity = ComputeBoardResourceScarcity(s);
        double resWeight = scarcity[(int)res.Value] * (res.Value is ResourceType.Grain or ResourceType.Ore ? 1.15 : 1.0);

        bool hitsSelf = false;
        bool hitsSelfCity = false;
        bool stopsNineVp = false;
        double selfImpact = 0.0;
        double oppImpact = 0.0;
        double stealBonus = 0.0;

        for (int i = 0; i < hex.VertexIds.Count; i++)
        {
            var v = s.Vertices[hex.VertexIds[i]];
            if (!v.OwnerSeat.HasValue) continue;
            int o = v.OwnerSeat.Value;
            double mult = v.IsCity ? 2.0 : 1.0;

            if (o == seat)
            {
                hitsSelf = true;
                if (v.IsCity) hitsSelfCity = true;
                selfImpact += mult * pips * resWeight;
            }
            else
            {
                int oppVp = CatanEngine.GetPublicVp(s, o);
                if (oppVp >= 9) stopsNineVp = true;
                double threatFactor = 0.70 + threats[o] * 0.14 + (o == topThreatSeat ? 0.55 : 0.0);
                oppImpact += mult * pips * resWeight * threatFactor;

                if (s.Players[o].TotalCards > 0)
                {
                    double sb = 2.8 + threats[o] * 0.25 + (o == topThreatSeat ? 1.8 : 0.0);
                    if (sb > stealBonus) stealBonus = sb;
                }
            }
        }

        double selfPenalty = 0.0;
        if (hitsSelf)
        {
            if (stopsNineVp)
            {
                selfPenalty = selfImpact * 2.5;
            }
            else
            {
                selfPenalty = selfImpact * 6.5;
                if (anyCleanOppHex)
                    selfPenalty += (hitsSelfCity || pips >= 4) ? 80.0 : 25.0;
                else if (hitsSelfCity || pips >= 4)
                    selfPenalty += 40.0;
            }
        }

        return oppImpact + stealBonus - selfPenalty;
    }

    public static double ScoreStealTarget(GameState s, int seat, int targetSeat)
    {
        if (targetSeat < 0 || targetSeat >= s.Players.Count || targetSeat == seat)
            return -1e6;
        var target = s.Players[targetSeat];
        if (target.TotalCards <= 0) return -1e6;

        double threat = ComputeOpponentThreat(s, seat, targetSeat);
        int vp = CatanEngine.GetPublicVp(s, targetSeat);
        double score = threat * 3.0
            + vp * 4.5
            + Math.Min(target.TotalCards, 12) * 0.9
            + target.DevCards.Count * 1.5;

        if (vp >= 9) score += 50.0;
        else if (vp >= 8) score += 20.0;

        return score;
    }
}
