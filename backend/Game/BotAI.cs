namespace HexSettlers.Api.Game;

public static class BotAI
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

    public static (int Seat, GameActionRequest Action)? ChooseNextAction(GameState s, Random rng)
    {
        // Always answer pending bot trade responses first (only valid during MainTurn)
        if (s.Phase == GamePhase.MainTurn)
        {
            foreach (var offer in s.ActiveTrades)
            {
                foreach (var (rSeat, resp) in offer.Responses.ToList())
                {
                    if (resp == null && s.Players[rSeat].IsBot)
                    {
                        bool accept = EvaluateTrade(s, rSeat, offer, rng);
                        return (rSeat, new GameActionRequest { Type = "RespondTrade", OfferId = offer.Id, Accept = accept });
                    }
                }
            }
        }

        // Handle pending bot discards
        foreach (var dSeat in s.PendingDiscardSeats)
        {
            if (s.Players[dSeat].IsBot)
                return (dSeat, BuildDiscardAction(s, dSeat, rng));
        }

        int seat = s.CurrentSeat;
        var bot = s.Players[seat];
        if (!bot.IsBot || s.Phase == GamePhase.GameOver) return null;

        return (seat, s.Phase switch
        {
            GamePhase.SetupSettlement => new GameActionRequest
            {
                Type = "PlaceSetupSettlement",
                VertexId = PickSetupVertex(s, seat, bot.BotDifficulty, rng)
            },
            GamePhase.SetupRoad => new GameActionRequest
            {
                Type = "PlaceSetupRoad",
                EdgeId = PickSetupRoad(s, seat, bot.BotDifficulty, rng)
            },
            GamePhase.RollDice => PickRollOrPreKnight(s, seat),
            GamePhase.MoveRobber => new GameActionRequest
            {
                Type = "MoveRobber",
                HexId = PickRobberHex(s, seat, bot.BotDifficulty, rng)
            },
            GamePhase.Steal => new GameActionRequest
            {
                Type = "Steal",
                TargetSeat = PickStealTarget(s, bot.BotDifficulty, rng)
            },
            GamePhase.RoadBuilding => new GameActionRequest
            {
                Type = "BuildRoadBuilding",
                EdgeId = PickExpansionRoad(s, seat, bot.BotDifficulty, rng)
            },
            GamePhase.MainTurn => PickMainTurnAction(s, seat, bot.BotDifficulty, rng),
            _ => new GameActionRequest { Type = "EndTurn" }
        });
    }

    private static GameActionRequest PickRollOrPreKnight(GameState s, int seat)
    {
        var bot = s.Players[seat];
        bool knightReady = !s.PlayedDevCardThisTurn &&
                           bot.DevCards.Any(d => d.Type == DevCardType.Knight && d.BoughtOnTurn < s.TurnNumber);
        if (knightReady && bot.BotDifficulty == BotDifficulty.Hard)
        {
            var rHex = s.Hexes[s.RobberHexId];
            bool blockingMe = rHex.VertexIds.Any(vid => s.Vertices[vid].OwnerSeat == seat);
            if (blockingMe && Pips(rHex.NumberToken) >= 3)
                return new GameActionRequest { Type = "PlayDevCard", DevCard = DevCardType.Knight };
        }
        return new GameActionRequest { Type = "RollDice" };
    }

    private static int PickSetupVertex(GameState s, int seat, BotDifficulty diff, Random rng)
    {
        var candidates = CatanEngine.GetValidSetupSettlementVertices(s);
        if (diff == BotDifficulty.Easy) return candidates[rng.Next(candidates.Count)];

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
            foreach (var hId in v.AdjacentHexIds)
            {
                var h = s.Hexes[hId];
                score += Pips(h.NumberToken);
                var r = CatanEngine.TerrainToResource(h.Terrain);
                if (r != null) resSet.Add(r.Value);
            }
            if (diff == BotDifficulty.Hard)
            {
                score += resSet.Count * 1.4;
                score += resSet.Count(r => !alreadyHaveRes.Contains(r)) * 1.8;
                if (v.Harbor != null) score += 1.1;
                if (resSet.Contains(ResourceType.Grain) && resSet.Contains(ResourceType.Ore)) score += 1.5;
                if (resSet.Contains(ResourceType.Brick) && resSet.Contains(ResourceType.Lumber)) score += 1.2;
            }
            return score + rng.NextDouble() * 0.05;
        }).First();
    }

    private static int PickSetupRoad(GameState s, int seat, BotDifficulty diff, Random rng)
    {
        var newSettle = s.Vertices.First(v =>
            v.OwnerSeat == seat && !v.AdjacentEdgeIds.Any(aid => s.Edges[aid].OwnerSeat == seat));
        var edges = CatanEngine.GetValidRoadEdges(s, seat, newSettle.Id);
        if (diff == BotDifficulty.Easy) return edges[rng.Next(edges.Count)];

        return edges.OrderByDescending(eid =>
        {
            var e = s.Edges[eid];
            int otherV = e.VertexA == newSettle.Id ? e.VertexB : e.VertexA;
            return s.Vertices[otherV].AdjacentVertexIds
                .Where(av => CatanEngine.DistanceRuleOk(s, av))
                .Select(av => s.Vertices[av].AdjacentHexIds.Sum(h => Pips(s.Hexes[h].NumberToken)))
                .DefaultIfEmpty(0).Max() + rng.NextDouble() * 0.05;
        }).First();
    }

    private static int PickRobberHex(GameState s, int seat, BotDifficulty diff, Random rng)
    {
        var hexes = s.Hexes.Where(h => h.Id != s.RobberHexId).ToList();
        if (diff == BotDifficulty.Easy) return hexes[rng.Next(hexes.Count)].Id;

        return hexes.OrderByDescending(h =>
        {
            int pips = Pips(h.NumberToken);
            double score = 0;
            foreach (var vid in h.VertexIds)
            {
                var v = s.Vertices[vid];
                if (v.OwnerSeat is not (>= 0 and < 4)) continue;
                double weight = v.IsCity ? 2.0 : 1.0;
                if (v.OwnerSeat == seat) score -= pips * weight * (diff == BotDifficulty.Hard ? 3.0 : 2.0);
                else
                {
                    int vp = CatanEngine.GetPublicVp(s, v.OwnerSeat.Value);
                    score += pips * weight * (diff == BotDifficulty.Hard ? (1.0 + vp * 0.25) : 1.0);
                }
            }
            return score + rng.NextDouble() * 0.05;
        }).First().Id;
    }

    private static int PickStealTarget(GameState s, BotDifficulty diff, Random rng)
    {
        if (diff == BotDifficulty.Easy) return s.StealCandidateSeats[rng.Next(s.StealCandidateSeats.Count)];
        return s.StealCandidateSeats
            .OrderByDescending(st => CatanEngine.GetPublicVp(s, st) * 10 + s.Players[st].TotalCards)
            .First();
    }

    private static GameActionRequest BuildDiscardAction(GameState s, int seat, Random rng)
    {
        var p = s.Players[seat];
        int need = p.TotalCards / 2;
        var resDict = CatanEngine.AllResources.ToDictionary(r => r, _ => 0);
        var temp = new Dictionary<ResourceType, int>(p.Hand);

        for (int i = 0; i < need; i++)
        {
            ResourceType pick;
            if (p.BotDifficulty == BotDifficulty.Easy)
            {
                var avail = temp.Where(kv => kv.Value > 0).Select(kv => kv.Key).ToList();
                pick = avail[rng.Next(avail.Count)];
            }
            else if (p.BotDifficulty == BotDifficulty.Hard)
            {
                // Preserve city core (Ore/Grain) slightly over excess Lumber/Wool
                pick = temp.Where(kv => kv.Value > 0)
                    .OrderByDescending(kv => kv.Value + (kv.Key is ResourceType.Ore or ResourceType.Grain ? -0.6 : 0.2))
                    .First().Key;
            }
            else
            {
                pick = temp.Where(kv => kv.Value > 0).OrderByDescending(kv => kv.Value).First().Key;
            }
            temp[pick]--;
            resDict[pick]++;
        }
        return new GameActionRequest { Type = "Discard", Resources = resDict };
    }

    private static int PickExpansionRoad(GameState s, int seat, BotDifficulty diff, Random rng)
    {
        var edges = CatanEngine.GetValidRoadEdges(s, seat);
        if (diff == BotDifficulty.Easy) return edges[rng.Next(edges.Count)];

        return edges.OrderByDescending(eid =>
        {
            var e = s.Edges[eid];
            double best = 0;
            foreach (var vId in new[] { e.VertexA, e.VertexB })
            {
                if (CatanEngine.DistanceRuleOk(s, vId))
                    best = Math.Max(best, s.Vertices[vId].AdjacentHexIds.Sum(h => Pips(s.Hexes[h].NumberToken)) + 5);
                else
                    best = Math.Max(best, s.Vertices[vId].AdjacentVertexIds
                        .Where(av => CatanEngine.DistanceRuleOk(s, av))
                        .Select(av => s.Vertices[av].AdjacentHexIds.Sum(h => Pips(s.Hexes[h].NumberToken)))
                        .DefaultIfEmpty(0).Max());
            }
            return best + rng.NextDouble() * 0.1;
        }).First();
    }

    private static GameActionRequest PickMainTurnAction(GameState s, int seat, BotDifficulty diff, Random rng)
    {
        var bot = s.Players[seat];

        // 1. Play dev cards tactically (Easy plays at 50% chance so cards aren't hoarded forever)
        if (!s.PlayedDevCardThisTurn)
        {
            var playable = bot.DevCards.Where(d => d.BoughtOnTurn < s.TurnNumber && d.Type != DevCardType.VictoryPoint).ToList();
            if (playable.Count > 0 && (diff != BotDifficulty.Easy || rng.NextDouble() < 0.5))
            {
                int bankTotal = s.Bank.Values.Sum();
                foreach (var card in playable)
                {
                    if (card.Type == DevCardType.YearOfPlenty)
                    {
                        if (bankTotal == 0) continue;
                        var ranked = CatanEngine.AllResources
                            .Where(r => s.Bank[r] > 0)
                            .OrderBy(r => r is ResourceType.Ore or ResourceType.Grain ? 0 : 1)
                            .ThenBy(r => bot.Hand[r])
                            .ToList();
                        var r1 = ranked[0];
                        var r2Candidates = CatanEngine.AllResources
                            .Where(r => r == r1 ? s.Bank[r] >= 2 : s.Bank[r] >= 1)
                            .OrderBy(r => r is ResourceType.Ore or ResourceType.Grain ? 0 : 1)
                            .ThenBy(r => bot.Hand[r])
                            .ToList();
                        var r2 = r2Candidates.Count > 0 ? r2Candidates[0] : r1;
                        return new GameActionRequest { Type = "PlayDevCard", DevCard = DevCardType.YearOfPlenty, Resource1 = r1, Resource2 = r2 };
                    }
                    if (card.Type == DevCardType.Monopoly)
                    {
                        var pick = CatanEngine.AllResources.OrderBy(r => bot.Hand[r]).First();
                        return new GameActionRequest { Type = "PlayDevCard", DevCard = DevCardType.Monopoly, Resource1 = pick };
                    }
                    if (card.Type == DevCardType.RoadBuilding && CatanEngine.GetValidRoadEdges(s, seat).Count > 0)
                        return new GameActionRequest { Type = "PlayDevCard", DevCard = DevCardType.RoadBuilding };
                    if (card.Type == DevCardType.Knight)
                        return new GameActionRequest { Type = "PlayDevCard", DevCard = DevCardType.Knight };
                }
            }
        }

        // 2. City > Settlement > DevCard > Road priority (Easy shuffles priority)
        var cities = CatanEngine.GetValidCityVertices(s, seat);
        if (CatanEngine.CanAfford(bot, CatanEngine.CityCost) && cities.Count > 0)
        {
            int pick = diff == BotDifficulty.Easy ? cities[rng.Next(cities.Count)]
                : cities.OrderByDescending(v => s.Vertices[v].AdjacentHexIds.Sum(h => Pips(s.Hexes[h].NumberToken))).First();
            return new GameActionRequest { Type = "BuildCity", VertexId = pick };
        }

        var settles = CatanEngine.GetValidBuildSettlementVertices(s, seat);
        if (CatanEngine.CanAfford(bot, CatanEngine.SettlementCost) && settles.Count > 0)
        {
            int pick = diff == BotDifficulty.Easy ? settles[rng.Next(settles.Count)]
                : settles.OrderByDescending(v => s.Vertices[v].AdjacentHexIds.Sum(h => Pips(s.Hexes[h].NumberToken))).First();
            return new GameActionRequest { Type = "BuildSettlement", VertexId = pick };
        }

        if (CatanEngine.CanAfford(bot, CatanEngine.DevCardCost) && s.DevDeck.Count > 0 && (diff != BotDifficulty.Easy || rng.NextDouble() < 0.5))
            return new GameActionRequest { Type = "BuyDevCard" };

        var roads = CatanEngine.GetValidRoadEdges(s, seat);
        if (CatanEngine.CanAfford(bot, CatanEngine.RoadCost) && roads.Count > 0 && (bot.TotalCards > 4 || settles.Count == 0 || diff == BotDifficulty.Easy))
            return new GameActionRequest { Type = "BuildRoad", EdgeId = PickExpansionRoad(s, seat, diff, rng) };

        // 3. Maritime / Port trade to unblock builds (Medium / Hard) — only if a build goal exists and target is missing (0)
        bool hasBuildGoal = cities.Count > 0 || settles.Count > 0 || s.DevDeck.Count > 0 || roads.Count > 0;
        if (diff != BotDifficulty.Easy && hasBuildGoal)
        {
            var rates = CatanEngine.GetBestPortRates(s, seat);
            foreach (var give in CatanEngine.AllResources)
            {
                if (bot.Hand[give] >= rates[give] + (diff == BotDifficulty.Hard ? 1 : 0))
                {
                    var candidates = CatanEngine.AllResources
                        .Where(r => r != give && s.Bank[r] > 0 && bot.Hand[r] == 0)
                        .ToList();
                    if (candidates.Count > 0)
                        return new GameActionRequest { Type = "MaritimeTrade", GiveResource = give, ReceiveResource = candidates[0] };
                }
            }
        }

        return new GameActionRequest { Type = "EndTurn" };
    }

    private static bool EvaluateTrade(GameState s, int seat, TradeOffer offer, Random rng)
    {
        var bot = s.Players[seat];
        if (offer.Want.Any(kv => bot.Hand[kv.Key] < kv.Value)) return false;
        if (bot.BotDifficulty == BotDifficulty.Easy) return rng.NextDouble() < 0.70;

        int offererVp = CatanEngine.GetPublicVp(s, offer.FromSeat);
        if (bot.BotDifficulty == BotDifficulty.Hard && offererVp >= 8) return false; // Deny leader win

        int gain = offer.Give.Sum(kv => kv.Value * (bot.Hand[kv.Key] == 0 ? 2 : 1));
        int loss = offer.Want.Sum(kv => kv.Value * (bot.Hand[kv.Key] <= kv.Value ? 2 : 1));

        if (bot.BotDifficulty == BotDifficulty.Hard)
            return offererVp >= 6 ? gain > loss : gain >= loss;

        bool surplusFair = offer.Give.Values.Sum() >= offer.Want.Values.Sum() &&
                           offer.Want.All(kv => bot.Hand[kv.Key] > 1);
        return gain >= loss || surplusFair;
    }
}