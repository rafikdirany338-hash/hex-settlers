namespace HexSettlers.Api.Game;

internal static class IntermediateBotStrategy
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
            "DevCard" => s.DevDeck.Count > 0,
            "Road" => bot.RemainingRoads > 0 && CatanEngine.GetValidRoadEdges(s, seat).Count > 0,
            _ => false
        };
    }

    private static List<BuildGoal> GetLegalGoals(GameState s, int seat, IReadOnlyDictionary<ResourceType, int> hand)
    {
        var bot = s.Players[seat];
        var goals = new List<BuildGoal>(4);
        int myVp = CatanEngine.GetPublicVp(s, seat);
        int myLongest = bot.LongestRoadLength;
        int bestOtherLongest = s.Players.Where(p => p.Seat != seat).Select(p => p.LongestRoadLength).DefaultIfEmpty(0).Max();
        bool chasingLongestRoad = s.LongestRoadSeat != seat &&
                                  myLongest + 2 >= Math.Max(5, bestOtherLongest + 1) &&
                                  bot.RemainingRoads >= 1;

        void Add(string name, Dictionary<ResourceType, int> cost, double baseValue)
        {
            if (!CanTakeGoal(s, seat, name)) return;
            int missing = MissingForCost(hand, cost);
            double score = baseValue - missing * 2.4;
            if (myVp >= 8 && name is "City" or "Settlement") score += 4.5;
            if (name == "Road" && chasingLongestRoad) score += 3.2;
            if (name == "City")
            {
                var bestCityPips = CatanEngine.GetValidCityVertices(s, seat)
                    .Max(vid => s.Vertices[vid].AdjacentHexIds.Sum(h => Pips(s.Hexes[h].NumberToken)));
                score += bestCityPips * 0.12;
            }
            if (name == "DevCard" && s.LargestArmySeat != seat && bot.PlayedKnights >= 1)
                score += 1.4;
            goals.Add(new BuildGoal(name, cost, missing, score));
        }

        Add("City", CatanEngine.CityCost, 9.5);
        Add("Settlement", CatanEngine.SettlementCost, 8.8);
        Add("DevCard", CatanEngine.DevCardCost, 6.0);
        Add("Road", CatanEngine.RoadCost, 4.4);

        return goals;
    }

    private static BuildGoal? PickBuildGoal(GameState s, int seat, IReadOnlyDictionary<ResourceType, int> hand)
    {
        var goals = GetLegalGoals(s, seat, hand);
        if (goals.Count == 0) return null;

        return goals
            .OrderByDescending(g => g.PriorityScore)
            .ThenBy(g => g.Missing)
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
            int maxOtherKnights = s.Players.Where(p => p.Seat != seat).Select(p => p.PlayedKnights).DefaultIfEmpty(0).Max();
            bool claimsLargestArmy = s.LargestArmySeat != seat && bot.PlayedKnights + 1 >= Math.Max(3, maxOtherKnights + 1);
            if ((blockingMe && Pips(rHex.NumberToken) >= 2) || claimsLargestArmy)
                return new GameActionRequest { Type = "PlayDevCard", DevCard = DevCardType.Knight };
        }
        return new GameActionRequest { Type = "RollDice" };
    }

    public static int PickSetupVertex(GameState s, int seat, Random rng)
    {
        var candidates = CatanEngine.GetValidSetupSettlementVertices(s);

        var alreadyHaveRes = s.Vertices
            .Where(v => v.OwnerSeat == seat)
            .SelectMany(v => v.AdjacentHexIds)
            .Select(id => CatanEngine.TerrainToResource(s.Hexes[id].Terrain))
            .Where(r => r != null).Select(r => r!.Value).ToHashSet();

        return candidates.OrderByDescending(vid =>
        {
            var v = s.Vertices[vid];
            double score = 0;
            var resSet = new HashSet<ResourceType>();
            var numbers = new HashSet<int>();
            foreach (var hId in v.AdjacentHexIds)
            {
                var h = s.Hexes[hId];
                score += Pips(h.NumberToken);
                if (h.NumberToken > 0) numbers.Add(h.NumberToken);
                var r = CatanEngine.TerrainToResource(h.Terrain);
                if (r != null) resSet.Add(r.Value);
            }

            score += resSet.Count * 1.6;
            score += resSet.Count(r => !alreadyHaveRes.Contains(r)) * 2.2;
            score += numbers.Count * 0.65;
            if (v.Harbor != null) score += 1.4;
            if (resSet.Contains(ResourceType.Grain) && resSet.Contains(ResourceType.Ore)) score += 1.8;
            if (resSet.Contains(ResourceType.Brick) && resSet.Contains(ResourceType.Lumber)) score += 1.4;
            if (v.AdjacentHexIds.Count == 3) score += 0.6;
            return score + rng.NextDouble() * 0.05;
        }).First();
    }

    public static int PickSetupRoad(GameState s, int seat, Random rng)
    {
        var newSettle = s.Vertices.First(v =>
            v.OwnerSeat == seat && !v.AdjacentEdgeIds.Any(aid => s.Edges[aid].OwnerSeat == seat));
        var edges = CatanEngine.GetValidRoadEdges(s, seat, newSettle.Id);

        return edges.OrderByDescending(eid =>
        {
            var e = s.Edges[eid];
            int otherV = e.VertexA == newSettle.Id ? e.VertexB : e.VertexA;
            double best = s.Vertices[otherV].AdjacentVertexIds
                .Where(av => CatanEngine.DistanceRuleOk(s, av))
                .Select(av =>
                {
                    var v = s.Vertices[av];
                    double val = v.AdjacentHexIds.Sum(h => Pips(s.Hexes[h].NumberToken));
                    if (v.Harbor != null) val += 2.2;
                    return val;
                })
                .DefaultIfEmpty(0).Max();
            return best + rng.NextDouble() * 0.05;
        }).First();
    }

    public static int PickRobberHex(GameState s, int seat, Random rng)
    {
        var hexes = s.Hexes.Where(h => h.Id != s.RobberHexId).ToList();

        return hexes.OrderByDescending(h =>
        {
            int pips = Pips(h.NumberToken);
            double score = 0;
            bool hasVictimWithCards = false;
            foreach (var vid in h.VertexIds)
            {
                var v = s.Vertices[vid];
                if (v.OwnerSeat is not (>= 0 and < 4)) continue;
                double weight = v.IsCity ? 2.0 : 1.0;
                if (v.OwnerSeat == seat)
                {
                    score -= pips * weight * 3.5;
                }
                else
                {
                    var opp = s.Players[v.OwnerSeat.Value];
                    int vp = CatanEngine.GetPublicVp(s, v.OwnerSeat.Value);
                    if (opp.TotalCards > 0) hasVictimWithCards = true;
                    score += pips * weight * (1.2 + vp * 0.3);
                }
            }
            if (hasVictimWithCards) score += 1.5;
            return score + rng.NextDouble() * 0.05;
        }).First().Id;
    }

    public static int PickStealTarget(GameState s, int seat, Random rng)
    {
        return s.StealCandidateSeats
            .OrderByDescending(st =>
                CatanEngine.GetPublicVp(s, st) * 15 +
                s.Players[st].TotalCards)
            .First();
    }

    public static GameActionRequest BuildDiscardAction(GameState s, int seat, Random rng)
    {
        var p = s.Players[seat];
        int need = p.TotalCards / 2;
        var resDict = CatanEngine.AllResources.ToDictionary(r => r, _ => 0);
        var temp = new Dictionary<ResourceType, int>(p.Hand);
        var goal = PickBuildGoal(s, seat, p.Hand);

        for (int i = 0; i < need; i++)
        {
            var pick = temp.Where(kv => kv.Value > 0)
                .OrderByDescending(kv =>
                {
                    int neededForGoal = goal != null && goal.Cost.TryGetValue(kv.Key, out var req) ? req : 0;
                    int surplus = kv.Value - neededForGoal;
                    double bonus = kv.Key is ResourceType.Ore or ResourceType.Grain ? -0.5 : 0.25;
                    return surplus * 2.0 + kv.Value * 0.25 + bonus;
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

        return edges.OrderByDescending(eid =>
        {
            var e = s.Edges[eid];
            double best = 0;
            foreach (var vId in new[] { e.VertexA, e.VertexB })
            {
                if (CatanEngine.DistanceRuleOk(s, vId))
                {
                    double spotScore = s.Vertices[vId].AdjacentHexIds.Sum(h => Pips(s.Hexes[h].NumberToken)) + 5;
                    if (s.Vertices[vId].Harbor != null) spotScore += 2.5;
                    best = Math.Max(best, spotScore);
                }
                else
                {
                    best = Math.Max(best, s.Vertices[vId].AdjacentVertexIds
                        .Where(av => CatanEngine.DistanceRuleOk(s, av))
                        .Select(av =>
                        {
                            double val = s.Vertices[av].AdjacentHexIds.Sum(h => Pips(s.Hexes[h].NumberToken));
                            if (s.Vertices[av].Harbor != null) val += 1.8;
                            return val;
                        })
                        .DefaultIfEmpty(0).Max());
                }
            }
            return best + rng.NextDouble() * 0.1;
        }).First();
    }

    private static ResourceType PickMonopolyTarget(GameState s, int seat, BuildGoal? goal)
    {
        return CatanEngine.AllResources
            .OrderByDescending(r =>
            {
                int goalNeed = goal != null && goal.Cost.TryGetValue(r, out var n) ? Math.Max(0, n - s.Players[seat].Hand[r]) : 0;
                int oppProd = s.Vertices
                    .Where(v => v.OwnerSeat != null && v.OwnerSeat != seat)
                    .SelectMany(v => v.AdjacentHexIds.Select(h => (v, h)))
                    .Where(x => CatanEngine.TerrainToResource(s.Hexes[x.h].Terrain) == r)
                    .Sum(x => Pips(s.Hexes[x.h].NumberToken) * (x.v.IsCity ? 2 : 1));
                return goalNeed * 6 + oppProd;
            })
            .First();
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
            .OrderBy(r => r is ResourceType.Ore or ResourceType.Grain ? 0 : 1)
            .ThenBy(r => bot.Hand[r])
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
                .OrderBy(r => r is ResourceType.Ore or ResourceType.Grain ? 0 : 1)
                .ThenBy(r => bot.Hand[r])
                .ToList();
            r2 = r2Candidates.Count > 0 ? r2Candidates[0] : r1;
        }
        return (r1, r2.Value);
    }

    public static GameActionRequest PickMainTurnAction(GameState s, int seat, Random rng)
    {
        var bot = s.Players[seat];
        var goal = PickBuildGoal(s, seat, bot.Hand);

        // 0. Resolve any active trade offer this bot already posted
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

        // 1. Play dev cards tactically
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

        // 2. City > Settlement > DevCard > Road priority
        var cities = CatanEngine.GetValidCityVertices(s, seat);
        if (CatanEngine.CanAfford(bot, CatanEngine.CityCost) && cities.Count > 0)
        {
            int pick = cities.OrderByDescending(v => s.Vertices[v].AdjacentHexIds.Sum(h => Pips(s.Hexes[h].NumberToken))).First();
            return new GameActionRequest { Type = "BuildCity", VertexId = pick };
        }

        var settles = CatanEngine.GetValidBuildSettlementVertices(s, seat);
        if (CatanEngine.CanAfford(bot, CatanEngine.SettlementCost) && settles.Count > 0)
        {
            int pick = settles.OrderByDescending(v =>
            {
                var vert = s.Vertices[v];
                double val = vert.AdjacentHexIds.Sum(h => Pips(s.Hexes[h].NumberToken));
                if (vert.Harbor != null) val += 1.5;
                return val;
            }).First();
            return new GameActionRequest { Type = "BuildSettlement", VertexId = pick };
        }

        if (CatanEngine.CanAfford(bot, CatanEngine.DevCardCost) && s.DevDeck.Count > 0)
            return new GameActionRequest { Type = "BuyDevCard" };

        var roads = CatanEngine.GetValidRoadEdges(s, seat);
        bool almostSettling = settles.Count > 0 &&
                              MissingForCost(bot.Hand, CatanEngine.SettlementCost) == 1 &&
                              bot.TotalCards <= 6;
        if (CatanEngine.CanAfford(bot, CatanEngine.RoadCost) && roads.Count > 0 &&
            !almostSettling && (bot.TotalCards > 3 || settles.Count == 0))
        {
            return new GameActionRequest { Type = "BuildRoad", EdgeId = PickExpansionRoad(s, seat, rng) };
        }

        // 3. Goal-driven Maritime / Port trade (strictly reduces missing & total, never spends reserved goal cards)
        if (goal != null && goal.Missing > 0)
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

        // 4. Fair 1-for-1 trade proposal when close to completing a goal and another player has cards
        if (!s.BotProposedTradeThisTurn &&
            s.ActiveTrades.Count == 0 &&
            goal != null &&
            goal.Missing is 1 or 2 &&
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

        var goal = PickBuildGoal(s, seat, bot.Hand);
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

        // 8+ VP leader embargo unless it secures our own victory or heavily favors us
        int offererVp = CatanEngine.GetPublicVp(s, offer.FromSeat);
        int myVp = CatanEngine.GetPublicVp(s, seat);
        bool winsForMe = completesGoal && myVp >= 9;
        if (offererVp >= 8 && !winsForMe && !(completesGoal && giveCount >= wantCount + 2))
            return false;

        if (completesGoal && wantCount <= giveCount + 1) return true;
        if (improvesGoal && giveCount >= wantCount) return true;
        if (!hurtsGoal && giveCount > wantCount) return true;
        return false;
    }
}
