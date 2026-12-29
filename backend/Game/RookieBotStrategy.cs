namespace HexSettlers.Api.Game;

internal static class RookieBotStrategy
{
    private sealed record BuildGoal(string Name, Dictionary<ResourceType, int> Cost, int Missing, double PriorityScore);

    private static int Pips(int token) => token switch
    {
        2 or 12 => 1,
        3 or 11 => 2,
        4 or 10 => 3,
        5 or 9 => 4,
        6 or 8 => 5,
        _ => 0
    };

    private static int MissingForCost(IReadOnlyDictionary<ResourceType, int> hand, IReadOnlyDictionary<ResourceType, int> cost)
    {
        int missing = 0;
        foreach (var (res, needed) in cost)
        {
            int have = hand.TryGetValue(res, out var h) ? h : 0;
            if (have < needed)
                missing += needed - have;
        }
        return missing;
    }

    private static bool CanTakeGoal(GameState s, int seat, string name)
    {
        var bot = s.Players[seat];
        return name switch
        {
            "City" => bot.RemainingCities > 0 && CatanEngine.GetValidCityVertices(s, seat).Count > 0,
            "Settlement" => bot.RemainingSettlements > 0 && CatanEngine.GetValidBuildSettlementVertices(s, seat).Count > 0,
            "Road" => bot.RemainingRoads > 0 && CatanEngine.GetValidRoadEdges(s, seat).Count > 0,
            _ => false
        };
    }

    private static BuildGoal? PickSimpleBuildGoal(GameState s, int seat, IReadOnlyDictionary<ResourceType, int> hand)
    {
        var goals = new List<BuildGoal>(3);

        void Add(string name, Dictionary<ResourceType, int> cost, double baseValue)
        {
            if (!CanTakeGoal(s, seat, name)) return;
            int missing = MissingForCost(hand, cost);
            goals.Add(new BuildGoal(name, cost, missing, baseValue - missing * 2.2));
        }

        Add("City", CatanEngine.CityCost, 8.0);
        Add("Settlement", CatanEngine.SettlementCost, 7.5);
        Add("Road", CatanEngine.RoadCost, 4.0);

        if (goals.Count == 0) return null;

        return goals
            .OrderBy(g => g.Missing)
            .ThenByDescending(g => g.PriorityScore)
            .First();
    }

    public static GameActionRequest PickRollOrPreKnight(GameState s, int seat, Random rng)
    {
        var bot = s.Players[seat];
        bool knightReady = !s.PlayedDevCardThisTurn &&
                           bot.DevCards.Any(d => d.Type == DevCardType.Knight && d.BoughtOnTurn < s.TurnNumber);
        if (knightReady)
        {
            var rHex = s.Hexes[s.RobberHexId];
            bool blockingMe = rHex.VertexIds.Any(vid => s.Vertices[vid].OwnerSeat == seat);
            if (blockingMe && Pips(rHex.NumberToken) >= 4)
                return new GameActionRequest { Type = "PlayDevCard", DevCard = DevCardType.Knight };
        }
        return new GameActionRequest { Type = "RollDice" };
    }

    public static int PickSetupVertex(GameState s, int seat, Random rng)
    {
        var candidates = CatanEngine.GetValidSetupSettlementVertices(s);

        int VertexPips(int vid) => s.Vertices[vid].AdjacentHexIds.Sum(h => Pips(s.Hexes[h].NumberToken));
        var nonZero = candidates.Where(vid => VertexPips(vid) > 0).ToList();
        var pool = nonZero.Count > 0 ? nonZero : candidates;

        var ranked = pool
            .Select(vid =>
            {
                var v = s.Vertices[vid];
                int pips = 0;
                var distinctRes = new HashSet<ResourceType>();
                foreach (var hId in v.AdjacentHexIds)
                {
                    var h = s.Hexes[hId];
                    pips += Pips(h.NumberToken);
                    var r = CatanEngine.TerrainToResource(h.Terrain);
                    if (r != null) distinctRes.Add(r.Value);
                }
                double score = pips + distinctRes.Count * 0.6 + rng.NextDouble() * 2.5;
                return (Id: vid, Score: score);
            })
            .OrderByDescending(x => x.Score)
            .ToList();

        return ranked[0].Id;
    }

    public static int PickSetupRoad(GameState s, int seat, Random rng)
    {
        var newSettle = s.Vertices.First(v =>
            v.OwnerSeat == seat && !v.AdjacentEdgeIds.Any(aid => s.Edges[aid].OwnerSeat == seat));
        var edges = CatanEngine.GetValidRoadEdges(s, seat, newSettle.Id);

        var scored = edges.Select(eid =>
        {
            var e = s.Edges[eid];
            int otherV = e.VertexA == newSettle.Id ? e.VertexB : e.VertexA;
            var openNeighbors = s.Vertices[otherV].AdjacentVertexIds
                .Where(av => CatanEngine.DistanceRuleOk(s, av))
                .ToList();
            double bestPips = openNeighbors.Count > 0
                ? openNeighbors.Max(av => s.Vertices[av].AdjacentHexIds.Sum(h => Pips(s.Hexes[h].NumberToken)))
                : -1;
            return (EdgeId: eid, HasOpen: openNeighbors.Count > 0, Score: bestPips + rng.NextDouble() * 0.5);
        }).ToList();

        var withOpen = scored.Where(x => x.HasOpen).ToList();
        var pool = withOpen.Count > 0 ? withOpen : scored;
        var top = pool.OrderByDescending(x => x.Score).Take(3).ToList();
        return top[rng.Next(top.Count)].EdgeId;
    }

    public static int PickRobberHex(GameState s, int seat, Random rng)
    {
        var otherHexes = s.Hexes.Where(h => h.Id != s.RobberHexId).ToList();

        bool HasSelf(HexTile h) => h.VertexIds.Any(vid => s.Vertices[vid].OwnerSeat == seat);
        bool HasOpponent(HexTile h) => h.VertexIds.Any(vid =>
        {
            var owner = s.Vertices[vid].OwnerSeat;
            return owner != null && owner != seat;
        });

        var cleanOppHexes = otherHexes.Where(h => !HasSelf(h) && HasOpponent(h)).ToList();
        var nonSelfHexes = otherHexes.Where(h => !HasSelf(h)).ToList();
        var pool = cleanOppHexes.Count > 0
            ? cleanOppHexes
            : nonSelfHexes.Count > 0
                ? nonSelfHexes
                : otherHexes;

        var top = pool
            .Select(h =>
            {
                int pips = Pips(h.NumberToken);
                double score = 0;
                foreach (var vid in h.VertexIds)
                {
                    var v = s.Vertices[vid];
                    if (v.OwnerSeat is >= 0 and < 4 && v.OwnerSeat != seat)
                        score += pips * (v.IsCity ? 2.0 : 1.0);
                }
                return (HexId: h.Id, Score: score + rng.NextDouble() * 1.5);
            })
            .OrderByDescending(x => x.Score)
            .Take(3)
            .ToList();

        return top[rng.Next(top.Count)].HexId;
    }

    public static int PickStealTarget(GameState s, int seat, Random rng)
    {
        if (s.StealCandidateSeats.Count == 1)
            return s.StealCandidateSeats[0];

        return s.StealCandidateSeats
            .OrderByDescending(st =>
                CatanEngine.GetPublicVp(s, st) * 8 +
                s.Players[st].TotalCards +
                rng.NextDouble() * 2.0)
            .First();
    }

    public static GameActionRequest BuildDiscardAction(GameState s, int seat, Random rng)
    {
        var p = s.Players[seat];
        int need = p.TotalCards / 2;
        var resDict = CatanEngine.AllResources.ToDictionary(r => r, _ => 0);
        var temp = new Dictionary<ResourceType, int>(p.Hand);
        var goal = PickSimpleBuildGoal(s, seat, p.Hand);

        for (int i = 0; i < need; i++)
        {
            var pick = temp.Where(kv => kv.Value > 0)
                .OrderByDescending(kv =>
                {
                    int neededForGoal = goal != null && goal.Cost.TryGetValue(kv.Key, out var req) ? req : 0;
                    int surplus = kv.Value - neededForGoal;
                    return surplus * 2.0 + kv.Value * 0.2 + rng.NextDouble() * 0.5;
                })
                .First().Key;
            temp[pick]--;
            resDict[pick]++;
        }
        return new GameActionRequest { Type = "Discard", Resources = resDict };
    }

    public static int PickExpansionRoad(GameState s, int seat, Random rng)
    {
        var edges = CatanEngine.GetValidRoadEdges(s, seat);

        var top = edges
            .Select(eid =>
            {
                var e = s.Edges[eid];
                double best = 0;
                foreach (var vId in new[] { e.VertexA, e.VertexB })
                {
                    if (CatanEngine.DistanceRuleOk(s, vId))
                    {
                        double spotScore = s.Vertices[vId].AdjacentHexIds.Sum(h => Pips(s.Hexes[h].NumberToken)) + 5;
                        best = Math.Max(best, spotScore);
                    }
                    else
                    {
                        best = Math.Max(best, s.Vertices[vId].AdjacentVertexIds
                            .Where(av => CatanEngine.DistanceRuleOk(s, av))
                            .Select(av => (double)s.Vertices[av].AdjacentHexIds.Sum(h => Pips(s.Hexes[h].NumberToken)))
                            .DefaultIfEmpty(0).Max());
                    }
                }
                return (EdgeId: eid, Score: best + rng.NextDouble() * 0.5);
            })
            .OrderByDescending(x => x.Score)
            .Take(3)
            .ToList();

        return top[rng.Next(top.Count)].EdgeId;
    }

    private static ResourceType PickMonopolyTarget(GameState s, int seat, BuildGoal? goal)
    {
        var bot = s.Players[seat];
        if (goal != null)
        {
            var missingForGoal = goal.Cost
                .Where(kv => bot.Hand[kv.Key] < kv.Value)
                .OrderByDescending(kv => kv.Value - bot.Hand[kv.Key])
                .Select(kv => (ResourceType?)kv.Key)
                .FirstOrDefault();
            if (missingForGoal != null) return missingForGoal.Value;
        }

        return CatanEngine.AllResources.OrderBy(r => bot.Hand[r]).First();
    }

    private static (ResourceType R1, ResourceType R2)? PickYearOfPlentyResources(GameState s, int seat, BuildGoal? goal)
    {
        if (s.Bank.Values.Sum() == 0) return null;
        var bot = s.Players[seat];

        var wanted = new List<ResourceType>();
        if (goal != null)
        {
            foreach (var (res, req) in goal.Cost)
            {
                int need = req - bot.Hand[res];
                for (int i = 0; i < need && wanted.Count < 2; i++)
                    wanted.Add(res);
            }
        }

        var available = CatanEngine.AllResources
            .Where(r => s.Bank[r] > 0)
            .OrderBy(r => bot.Hand[r])
            .ToList();

        ResourceType r1 = wanted.Count > 0 && s.Bank[wanted[0]] > 0 ? wanted[0] : available[0];
        ResourceType? r2 = null;
        if (wanted.Count > 1)
        {
            var cand = wanted[1];
            if (cand == r1 ? s.Bank[cand] >= 2 : s.Bank[cand] >= 1)
                r2 = cand;
        }
        if (r2 == null)
        {
            var r2Candidates = CatanEngine.AllResources
                .Where(r => r == r1 ? s.Bank[r] >= 2 : s.Bank[r] >= 1)
                .OrderBy(r => bot.Hand[r])
                .ToList();
            r2 = r2Candidates.Count > 0 ? r2Candidates[0] : r1;
        }
        return (r1, r2.Value);
    }

    public static GameActionRequest PickMainTurnAction(GameState s, int seat, Random rng)
    {
        var bot = s.Players[seat];
        var goal = PickSimpleBuildGoal(s, seat, bot.Hand);

        // 0. Resolve own active trade offer
        var myOffer = s.ActiveTrades.FirstOrDefault(t => t.FromSeat == seat);
        if (myOffer != null)
        {
            var accepted = myOffer.Responses.FirstOrDefault(kv => kv.Value == true);
            if (myOffer.Responses.Any(kv => kv.Value == true))
                return new GameActionRequest { Type = "ExecuteTrade", OfferId = myOffer.Id, TargetSeat = accepted.Key };

            if (myOffer.Responses.Values.All(v => v == false))
                return new GameActionRequest { Type = "CancelTrade", OfferId = myOffer.Id };

            return new GameActionRequest { Type = "WAIT_TRADE" };
        }

        // 1. Play playable dev cards sensibly
        if (!s.PlayedDevCardThisTurn)
        {
            var playable = bot.DevCards.Where(d => d.BoughtOnTurn < s.TurnNumber && d.Type != DevCardType.VictoryPoint).ToList();
            foreach (var card in playable)
            {
                if (card.Type == DevCardType.YearOfPlenty)
                {
                    var pair = PickYearOfPlentyResources(s, seat, goal);
                    if (pair == null) continue;
                    return new GameActionRequest
                    {
                        Type = "PlayDevCard",
                        DevCard = DevCardType.YearOfPlenty,
                        Resource1 = pair.Value.R1,
                        Resource2 = pair.Value.R2
                    };
                }
                if (card.Type == DevCardType.Monopoly)
                {
                    var pick = PickMonopolyTarget(s, seat, goal);
                    return new GameActionRequest { Type = "PlayDevCard", DevCard = DevCardType.Monopoly, Resource1 = pick };
                }
                if (card.Type == DevCardType.RoadBuilding && CatanEngine.GetValidRoadEdges(s, seat).Count > 0)
                    return new GameActionRequest { Type = "PlayDevCard", DevCard = DevCardType.RoadBuilding };
                if (card.Type == DevCardType.Knight)
                    return new GameActionRequest { Type = "PlayDevCard", DevCard = DevCardType.Knight };
            }
        }

        // 2. City (top 2) -> Settlement (top 2) -> DevCard (if not 1 away from Settlement/City) -> Road
        var cities = CatanEngine.GetValidCityVertices(s, seat);
        if (CatanEngine.CanAfford(bot, CatanEngine.CityCost) && cities.Count > 0)
        {
            var topCities = cities
                .OrderByDescending(v => s.Vertices[v].AdjacentHexIds.Sum(h => Pips(s.Hexes[h].NumberToken)))
                .Take(2)
                .ToList();
            return new GameActionRequest { Type = "BuildCity", VertexId = topCities[rng.Next(topCities.Count)] };
        }

        var settles = CatanEngine.GetValidBuildSettlementVertices(s, seat);
        if (CatanEngine.CanAfford(bot, CatanEngine.SettlementCost) && settles.Count > 0)
        {
            var topSettles = settles
                .OrderByDescending(v => s.Vertices[v].AdjacentHexIds.Sum(h => Pips(s.Hexes[h].NumberToken)))
                .Take(2)
                .ToList();
            return new GameActionRequest { Type = "BuildSettlement", VertexId = topSettles[rng.Next(topSettles.Count)] };
        }

        bool oneAwayFromSettlement = settles.Count > 0 && MissingForCost(bot.Hand, CatanEngine.SettlementCost) == 1;
        bool oneAwayFromCity = cities.Count > 0 && MissingForCost(bot.Hand, CatanEngine.CityCost) == 1;
        if (CatanEngine.CanAfford(bot, CatanEngine.DevCardCost) && s.DevDeck.Count > 0 &&
            !oneAwayFromSettlement && !oneAwayFromCity)
        {
            return new GameActionRequest { Type = "BuyDevCard" };
        }

        var roads = CatanEngine.GetValidRoadEdges(s, seat);
        bool avoidPointlessRoad = oneAwayFromSettlement && bot.TotalCards <= 6;
        if (CatanEngine.CanAfford(bot, CatanEngine.RoadCost) && roads.Count > 0 && !avoidPointlessRoad)
            return new GameActionRequest { Type = "BuildRoad", EdgeId = PickExpansionRoad(s, seat, rng) };

        // 3. Basic Maritime trade when missing 1-2 cards for simple goal
        if (goal != null && goal.Missing is 1 or 2)
        {
            var rates = CatanEngine.GetBestPortRates(s, seat);
            int beforeTotal = bot.TotalCards;
            foreach (var give in CatanEngine.AllResources)
            {
                int rate = rates[give];
                int reserve = goal.Cost.TryGetValue(give, out var needForGive) ? needForGive : 0;
                if (bot.Hand[give] - rate < reserve) continue;

                foreach (var recv in CatanEngine.AllResources)
                {
                    if (recv == give || s.Bank[recv] <= 0) continue;
                    int needForRecv = goal.Cost.TryGetValue(recv, out var reqR) ? reqR : 0;
                    if (bot.Hand[recv] >= needForRecv) continue;

                    var simHand = new Dictionary<ResourceType, int>(bot.Hand);
                    simHand[give] -= rate;
                    simHand[recv] += 1;
                    int afterMissing = MissingForCost(simHand, goal.Cost);
                    int afterTotal = simHand.Values.Sum();

                    if (afterMissing < goal.Missing && afterTotal < beforeTotal)
                        return new GameActionRequest { Type = "MaritimeTrade", GiveResource = give, ReceiveResource = recv };
                }
            }
        }

        // 4. Simple fair 1-for-1 trade proposal when 1 card away from goal and has surplus
        if (!s.BotProposedTradeThisTurn &&
            s.ActiveTrades.Count == 0 &&
            goal != null &&
            goal.Missing == 1 &&
            s.Players.Any(p => p.Seat != seat && p.TotalCards > 0))
        {
            ResourceType? giveRes = null;
            ResourceType? wantRes = null;
            foreach (var r in CatanEngine.AllResources)
            {
                int reserve = goal.Cost.TryGetValue(r, out var req) ? req : 0;
                if (wantRes == null && bot.Hand[r] < reserve)
                    wantRes = r;
                if (giveRes == null && bot.Hand[r] > reserve)
                    giveRes = r;
            }
            if (giveRes != null && wantRes != null && giveRes != wantRes)
            {
                return new GameActionRequest
                {
                    Type = "OfferTrade",
                    Give = new Dictionary<ResourceType, int> { [giveRes.Value] = 1 },
                    Want = new Dictionary<ResourceType, int> { [wantRes.Value] = 1 }
                };
            }
        }

        return new GameActionRequest { Type = "EndTurn" };
    }

    public static bool EvaluateTrade(GameState s, int seat, TradeOffer offer, Random rng)
    {
        var bot = s.Players[seat];
        if (offer.Want.Any(kv => bot.Hand[kv.Key] < kv.Value)) return false;

        int giveCount = offer.Give.Values.Sum();
        int wantCount = offer.Want.Values.Sum();

        var goal = PickSimpleBuildGoal(s, seat, bot.Hand);
        int beforeMissing = goal?.Missing ?? 0;
        int afterMissing = beforeMissing;
        if (goal != null)
        {
            var simHand = new Dictionary<ResourceType, int>(bot.Hand);
            foreach (var (r, q) in offer.Want) simHand[r] -= q;
            foreach (var (r, q) in offer.Give) simHand[r] += q;
            afterMissing = MissingForCost(simHand, goal.Cost);
        }

        bool completesGoal = goal != null && beforeMissing > 0 && afterMissing == 0;
        bool improvesGoal = goal != null && afterMissing < beforeMissing;
        bool hurtsGoal = goal != null && afterMissing > beforeMissing;
        bool gainsZeroResource = offer.Give.Any(kv => bot.Hand[kv.Key] == 0);

        if (completesGoal) return true;
        if (hurtsGoal) return false;
        if (improvesGoal && wantCount <= giveCount + 1) return true;
        if (gainsZeroResource && giveCount >= wantCount) return true;
        return false;
    }
}
