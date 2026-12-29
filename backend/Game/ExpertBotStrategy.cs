namespace HexSettlers.Api.Game;

internal static class ExpertBotStrategy
{
    private const int MaxBeamDepth = 5;
    private const int BeamWidth = 14;
    private const int MaxExpandedNodes = 450;
    private const double MinActionGain = 0.08;
    private const double InstantWinThreshold = 900_000.0;

    private sealed record BeamNode(
        ExpertSimState Sim,
        GameActionRequest FirstAction,
        int Depth,
        double Eval,
        bool HasBuildDevOrWin);

    private static int Pips(int token) => ExpertPositionEvaluator.Pips(token);

    // -------------------------------------------------------------------------
    // 1. Setup Placement (Snake-Draft Pair Synergy & Corridor Lookahead)
    // -------------------------------------------------------------------------

    public static int PickSetupVertex(GameState s, int seat, Random rng)
    {
        var candidates = CatanEngine.GetValidSetupSettlementVertices(s);
        if (candidates.Count == 1) return candidates[0];

        var scarcity = ExpertPositionEvaluator.ComputeBoardResourceScarcity(s);
        var ownVertices = s.Vertices.Where(v => v.OwnerSeat == seat).ToList();

        // 2nd settlement: evaluate every legal v2 paired with existing v1
        if (ownVertices.Count >= 1)
        {
            int v1 = ownVertices[0].Id;
            int bestV2 = candidates[0];
            double bestScore = double.NegativeInfinity;
            foreach (int v2 in candidates)
            {
                double score = ExpertPositionEvaluator.EvaluateSetupPortfolio(s, seat, v1, v2, true, scarcity)
                               + rng.NextDouble() * 1e-4;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestV2 = v2;
                }
            }
            return bestV2;
        }

        // Rank all legal vertices once
        var ranked = candidates
            .Select(vid => (Vid: vid, Score: ExpertPositionEvaluator.EvaluateSingleSetupVertex(s, seat, vid, scarcity)))
            .OrderByDescending(x => x.Score)
            .ToList();

        // Back-to-back snake draft (last seat places 1st and 2nd consecutively)
        if (s.SetupStep == s.Players.Count - 1)
        {
            int topK = Math.Min(18, ranked.Count);
            int bestV1 = ranked[0].Vid;
            double bestPairScore = double.NegativeInfinity;

            for (int i = 0; i < topK; i++)
            {
                int v1 = ranked[i].Vid;
                var adj1 = s.Vertices[v1].AdjacentVertexIds;
                for (int j = 0; j < topK; j++)
                {
                    if (i == j) continue;
                    int v2 = ranked[j].Vid;
                    if (adj1.Contains(v2)) continue;

                    double score = ExpertPositionEvaluator.EvaluateSetupPortfolio(s, seat, v1, v2, true, scarcity)
                                   + rng.NextDouble() * 1e-4;
                    if (score > bestPairScore)
                    {
                        bestPairScore = score;
                        bestV1 = v1;
                    }
                }
            }
            return bestV1;
        }

        // Earlier 1st settlement: combine strong scarce high-pip anchor with realistic remaining complement lookahead
        int picksAhead = Math.Max(0, s.Players.Count - 1 - s.SetupStep);
        int skipCount = Math.Min(picksAhead, Math.Max(0, ranked.Count - 8));
        int poolEnd = Math.Min(ranked.Count, skipCount + 12);

        int topAnchors = Math.Min(16, ranked.Count);
        int bestAnchor = ranked[0].Vid;
        double bestCombined = double.NegativeInfinity;

        for (int i = 0; i < topAnchors; i++)
        {
            int v1 = ranked[i].Vid;
            double anchor = ranked[i].Score;
            var adj1 = s.Vertices[v1].AdjacentVertexIds;

            double bestComp = double.NegativeInfinity;
            double sumTop3 = 0;
            int countTop3 = 0;

            var compScores = new List<double>(poolEnd - skipCount);
            for (int j = skipCount; j < poolEnd; j++)
            {
                int v2 = ranked[j].Vid;
                if (v2 == v1 || adj1.Contains(v2)) continue;
                compScores.Add(ExpertPositionEvaluator.EvaluateSetupPortfolio(s, seat, v1, v2, true, scarcity));
            }

            if (compScores.Count > 0)
            {
                compScores.Sort((a, b) => b.CompareTo(a));
                bestComp = compScores[0];
                int n = Math.Min(3, compScores.Count);
                for (int k = 0; k < n; k++) sumTop3 += compScores[k];
                countTop3 = n;
            }
            else
            {
                bestComp = anchor * 1.5;
                sumTop3 = bestComp;
                countTop3 = 1;
            }

            double avgTop3 = sumTop3 / countTop3;
            double combined = anchor * 1.0 + (bestComp * 0.4 + avgTop3 * 0.6) * 0.25
                              + rng.NextDouble() * 1e-4;
            if (combined > bestCombined)
            {
                bestCombined = combined;
                bestAnchor = v1;
            }
        }

        return bestAnchor;
    }

    public static int PickSetupRoad(GameState s, int seat, Random rng)
    {
        var newSettle = s.Vertices.First(v =>
            v.OwnerSeat == seat && !v.AdjacentEdgeIds.Any(aid => s.Edges[aid].OwnerSeat == seat));
        var edges = CatanEngine.GetValidRoadEdges(s, seat, newSettle.Id);
        if (edges.Count == 1) return edges[0];

        var scarcity = ExpertPositionEvaluator.ComputeBoardResourceScarcity(s);
        var myPips = new int[5];
        var otherOwnVertices = new List<Vertex>();
        foreach (var v in s.Vertices)
        {
            if (v.OwnerSeat != seat) continue;
            if (v.Id != newSettle.Id) otherOwnVertices.Add(v);
            foreach (var hid in v.AdjacentHexIds)
            {
                var r = CatanEngine.TerrainToResource(s.Hexes[hid].Terrain);
                if (r != null) myPips[(int)r.Value] += Pips(s.Hexes[hid].NumberToken);
            }
        }

        double bestScore = double.NegativeInfinity;
        int bestEdge = edges[0];

        foreach (int eid in edges)
        {
            var e = s.Edges[eid];
            int midV = e.VertexA == newSettle.Id ? e.VertexB : e.VertexA;
            double score = ScoreSetupRoadCorridor(s, seat, newSettle.Id, midV, myPips, otherOwnVertices, scarcity)
                           + rng.NextDouble() * 1e-4;
            if (score > bestScore)
            {
                bestScore = score;
                bestEdge = eid;
            }
        }

        return bestEdge;
    }

    private static double ScoreSetupRoadCorridor(
        GameState s,
        int seat,
        int originV,
        int midV,
        int[] myPips,
        List<Vertex> otherOwnVertices,
        double[] scarcity)
    {
        var midVert = s.Vertices[midV];
        double best1Hop = 0;
        double second1Hop = 0;
        double best2Hop = 0;

        foreach (int hop1 in midVert.AdjacentVertexIds)
        {
            if (hop1 == originV) continue;

            if (CatanEngine.DistanceRuleOk(s, hop1))
            {
                double val = ScoreCorridorTargetVertex(s, seat, hop1, myPips, scarcity);
                if (val > best1Hop)
                {
                    second1Hop = best1Hop;
                    best1Hop = val;
                }
                else if (val > second1Hop)
                {
                    second1Hop = val;
                }
            }

            // Cannot extend road past an opponent settlement/city
            var h1Vert = s.Vertices[hop1];
            if (h1Vert.OwnerSeat != null && h1Vert.OwnerSeat != seat) continue;

            foreach (int hop2 in h1Vert.AdjacentVertexIds)
            {
                if (hop2 == midV || hop2 == originV) continue;
                if (!CatanEngine.DistanceRuleOk(s, hop2)) continue;
                double val = ScoreCorridorTargetVertex(s, seat, hop2, myPips, scarcity);
                if (val > best2Hop) best2Hop = val;
            }
        }

        // Subtle bonus for heading toward our other settlement (future Longest Road connection)
        double connectBonus = 0;
        if (otherOwnVertices.Count > 0)
        {
            var origin = s.Vertices[originV];
            double bestGain = 0;
            foreach (var target in otherOwnVertices)
            {
                double dx0 = target.X - origin.X;
                double dy0 = target.Y - origin.Y;
                double dBefore = Math.Sqrt(dx0 * dx0 + dy0 * dy0);
                double dx1 = target.X - midVert.X;
                double dy1 = target.Y - midVert.Y;
                double dAfter = Math.Sqrt(dx1 * dx1 + dy1 * dy1);
                if (dAfter < dBefore)
                {
                    double gain = (dBefore - dAfter) / Math.Max(1.0, dBefore);
                    if (gain > bestGain) bestGain = gain;
                }
            }
            connectBonus = bestGain * 2.2;
        }

        // Penalize completely dead-end edge pointing off into the sea
        double deadEndPenalty = (best1Hop <= 0 && best2Hop <= 0) ? -8.0 : 0.0;

        // Interior flexibility slightly preferred on ties
        double mobilityBonus = midVert.AdjacentVertexIds.Count == 3 ? 0.5 : 0.0;

        return best1Hop * 1.0 + second1Hop * 0.15 + best2Hop * 0.45 + connectBonus + mobilityBonus + deadEndPenalty;
    }

    private static double ScoreCorridorTargetVertex(
        GameState s,
        int seat,
        int vertexId,
        int[] myPips,
        double[] scarcity)
    {
        var v = s.Vertices[vertexId];
        double score = ExpertPositionEvaluator.EvaluateSingleSetupVertex(s, seat, vertexId, scarcity);

        // Missing-resource coverage bonus
        foreach (var hid in v.AdjacentHexIds)
        {
            var r = CatanEngine.TerrainToResource(s.Hexes[hid].Terrain);
            if (r != null && myPips[(int)r.Value] == 0)
                score += Pips(s.Hexes[hid].NumberToken) * 0.45;
        }

        // Matching port bonus
        if (v.Harbor != null)
        {
            if (v.Harbor == HarborType.Any3To1)
            {
                score += 2.2;
            }
            else
            {
                int resIdx = v.Harbor.Value switch
                {
                    HarborType.Lumber => (int)ResourceType.Lumber,
                    HarborType.Brick => (int)ResourceType.Brick,
                    HarborType.Wool => (int)ResourceType.Wool,
                    HarborType.Grain => (int)ResourceType.Grain,
                    HarborType.Ore => (int)ResourceType.Ore,
                    _ => -1
                };
                if (resIdx >= 0 && myPips[resIdx] >= 4) score += 3.5;
                else score += 1.4;
            }
        }

        // Blocking / racing bonus if an opponent road or building is already adjacent to target
        bool oppContested = v.AdjacentEdgeIds.Any(eid =>
        {
            var owner = s.Edges[eid].OwnerSeat;
            return owner != null && owner != seat;
        }) || v.AdjacentVertexIds.Any(av =>
        {
            var avVert = s.Vertices[av];
            return avVert.AdjacentEdgeIds.Any(eid =>
            {
                var owner = s.Edges[eid].OwnerSeat;
                return owner != null && owner != seat;
            });
        });

        if (oppContested) score += 1.8;

        return score;
    }

    // -------------------------------------------------------------------------
    // 2. Pre-Roll Knight, Robber & Steal
    // -------------------------------------------------------------------------

    public static GameActionRequest PickRollOrPreKnight(GameState s, int seat, Random rng)
    {
        var bot = s.Players[seat];
        bool knightReady = !s.PlayedDevCardThisTurn &&
                           bot.DevCards.Any(d => d.Type == DevCardType.Knight && d.BoughtOnTurn < s.TurnNumber);

        if (knightReady && s.Hexes.Count > 1)
        {
            int maxOtherKnights = 0;
            int maxOtherVp = 0;
            foreach (var p in s.Players)
            {
                if (p.Seat == seat) continue;
                if (p.PlayedKnights > maxOtherKnights) maxOtherKnights = p.PlayedKnights;
                int vp = CatanEngine.GetPublicVp(s, p.Seat);
                if (vp > maxOtherVp) maxOtherVp = vp;
            }

            bool claimsLargestArmy = s.LargestArmySeat != seat &&
                                     bot.PlayedKnights + 1 >= Math.Max(3, maxOtherKnights + 1);

            // (a) Instant win by claiming Largest Army
            if (claimsLargestArmy && CatanEngine.GetTotalVp(s, seat) + 2 >= 10)
                return new GameActionRequest { Type = "PlayDevCard", DevCard = DevCardType.Knight };

            // (b) Robber blocks any own hex with pips >= 2 or City
            var rHex = s.Hexes[s.RobberHexId];
            int rPips = Pips(rHex.NumberToken);
            bool blocksOwnHighValue = rHex.VertexIds.Any(vid =>
            {
                var v = s.Vertices[vid];
                return v.OwnerSeat == seat && (rPips >= 2 || v.IsCity);
            });

            if (blocksOwnHighValue)
                return new GameActionRequest { Type = "PlayDevCard", DevCard = DevCardType.Knight };

            // (c) Claims Largest Army outright
            if (claimsLargestArmy)
                return new GameActionRequest { Type = "PlayDevCard", DevCard = DevCardType.Knight };

            // (d) Opponent has >= 8 public VP and robber move has high impact (> 6)
            if (maxOtherVp >= 8)
            {
                double bestRobberScore = double.NegativeInfinity;
                foreach (var h in s.Hexes)
                {
                    if (h.Id == s.RobberHexId) continue;
                    double sc = ExpertPositionEvaluator.ScoreRobberHex(s, seat, h.Id);
                    if (sc > bestRobberScore) bestRobberScore = sc;
                }
                if (bestRobberScore > 6.0)
                    return new GameActionRequest { Type = "PlayDevCard", DevCard = DevCardType.Knight };
            }
        }

        return new GameActionRequest { Type = "RollDice" };
    }

    public static int PickRobberHex(GameState s, int seat, Random rng)
    {
        int bestHex = -1;
        double bestScore = double.NegativeInfinity;
        foreach (var h in s.Hexes)
        {
            if (h.Id == s.RobberHexId) continue;
            double score = ExpertPositionEvaluator.ScoreRobberHex(s, seat, h.Id) + rng.NextDouble() * 1e-4;
            if (score > bestScore)
            {
                bestScore = score;
                bestHex = h.Id;
            }
        }
        return bestHex >= 0 ? bestHex : s.Hexes.First(h => h.Id != s.RobberHexId).Id;
    }

    public static int PickStealTarget(GameState s, int seat, Random rng)
    {
        if (s.StealCandidateSeats.Count == 1) return s.StealCandidateSeats[0];

        int bestSeat = s.StealCandidateSeats[0];
        double bestScore = double.NegativeInfinity;
        foreach (int target in s.StealCandidateSeats)
        {
            double score = ExpertPositionEvaluator.ScoreStealTarget(s, seat, target) + rng.NextDouble() * 1e-4;
            if (score > bestScore)
            {
                bestScore = score;
                bestSeat = target;
            }
        }
        return bestSeat;
    }

    // -------------------------------------------------------------------------
    // 3. Exact Combinatorial Discard
    // -------------------------------------------------------------------------

    public static GameActionRequest BuildDiscardAction(GameState s, int seat, Random rng)
    {
        var p = s.Players[seat];
        int total = p.TotalCards;
        int need = total / 2;
        int targetKeep = total - need;

        var hand = new int[5];
        for (int r = 0; r < 5; r++)
            hand[r] = p.Hand[(ResourceType)r];

        var suffixMax = new int[6];
        for (int r = 4; r >= 0; r--)
            suffixMax[r] = suffixMax[r + 1] + hand[r];

        var current = new int[5];
        var bestKept = new int[5];
        double bestScore = double.NegativeInfinity;

        void Enumerate(int res, int remaining)
        {
            if (res == 4)
            {
                if (remaining < 0 || remaining > hand[4]) return;
                current[4] = remaining;
                double sc = ExpertPositionEvaluator.EvaluateKeptHand(s, seat, current);
                if (sc > bestScore)
                {
                    bestScore = sc;
                    Array.Copy(current, bestKept, 5);
                }
                return;
            }

            int minTake = Math.Max(0, remaining - suffixMax[res + 1]);
            int maxTake = Math.Min(hand[res], remaining);
            for (int take = minTake; take <= maxTake; take++)
            {
                current[res] = take;
                Enumerate(res + 1, remaining - take);
            }
        }

        Enumerate(0, targetKeep);

        var discardDict = new Dictionary<ResourceType, int>(5);
        for (int r = 0; r < 5; r++)
            discardDict[(ResourceType)r] = hand[r] - bestKept[r];

        return new GameActionRequest { Type = "Discard", Resources = discardDict };
    }

    // -------------------------------------------------------------------------
    // 4. Expansion / RoadBuilding Joint 2-Road Search
    // -------------------------------------------------------------------------

    public static int PickExpansionRoad(GameState s, int seat, Random rng)
    {
        var root = ExpertSimState.FromGameState(s, seat);
        var validEdges = root.GetValidRoadEdges();
        if (validEdges.Count == 1) return validEdges[0];

        bool isFree = s.Phase == GamePhase.RoadBuilding;

        if (isFree && s.FreeRoadsRemaining >= 2 && root.RemainingRoads >= 2)
        {
            var top1 = RankStrategicRoadEdges(root, validEdges, 8);
            int bestE1 = top1[0];
            double bestScore = double.NegativeInfinity;

            foreach (int e1 in top1)
            {
                var sim1 = root.Clone();
                if (!sim1.TryBuildRoad(e1, free: true)) continue;

                if (sim1.GetMyTotalVp() >= 10)
                    return e1;

                var valid2 = sim1.GetValidRoadEdges();
                if (valid2.Count == 0 || sim1.RemainingRoads <= 0)
                {
                    double sc1 = ExpertPositionEvaluator.EvaluatePosition(sim1);
                    if (sc1 > bestScore)
                    {
                        bestScore = sc1;
                        bestE1 = e1;
                    }
                    continue;
                }

                var top2 = RankStrategicRoadEdges(sim1, valid2, 8);
                foreach (int e2 in top2)
                {
                    var sim2 = sim1.Clone();
                    if (!sim2.TryBuildRoad(e2, free: true)) continue;
                    double sc2 = ExpertPositionEvaluator.EvaluatePosition(sim2);
                    if (sc2 > bestScore)
                    {
                        bestScore = sc2;
                        bestE1 = e1;
                    }
                }
            }

            return bestE1;
        }

        int bestEdge = validEdges[0];
        double bestEval = double.NegativeInfinity;
        foreach (int eid in validEdges)
        {
            var sim = root.Clone();
            if (!sim.TryBuildRoad(eid, free: isFree)) continue;
            double sc = ExpertPositionEvaluator.EvaluatePosition(sim) + ScoreRoadEdgeHeuristic(root, eid) * 0.005;
            if (sc > bestEval)
            {
                bestEval = sc;
                bestEdge = eid;
            }
        }
        return bestEdge;
    }

    // -------------------------------------------------------------------------
    // 5. Main Turn Multi-Step Beam Search
    // -------------------------------------------------------------------------

    public static GameActionRequest PickMainTurnAction(GameState s, int seat, Random rng)
    {
        // Step 0: Resolve own active trade offer
        var myOffer = s.ActiveTrades.FirstOrDefault(t => t.FromSeat == seat);
        if (myOffer != null)
            return ResolveOwnTradeOffer(s, seat, myOffer);

        // Step 1: Build simulation root and baseline evaluation
        var root = ExpertSimState.FromGameState(s, seat);
        double baseline = ExpertPositionEvaluator.EvaluatePosition(root);
        var oppEst = ExpertPositionEvaluator.EstimateOpponentResourceCountsPublic(s, seat);

        // Step 2: Multi-step beam search (depth 5, beam 10, <= 450 expanded nodes)
        BeamNode? bestNode = null;
        double bestEffectiveScore = baseline;

        BeamNode? bestNonLoopNode = null;
        double bestNonLoopScore = baseline;

        var beam = new List<BeamNode>(BeamWidth);
        var visited = new HashSet<ulong>();
        int expanded = 0;

        void ConsiderCandidate(BeamNode node)
        {
            double eff = node.Eval - node.Depth * 0.01;
            if (eff > bestEffectiveScore)
            {
                bestEffectiveScore = eff;
                bestNode = node;
            }

            if (!IsLoopingMaritimeFirstAction(root, node))
            {
                if (eff > bestNonLoopScore)
                {
                    bestNonLoopScore = eff;
                    bestNonLoopNode = node;
                }
            }
        }

        // Seed depth 1 from root
        var rootChildren = ExpandNode(s, root, null, 0, oppEst, visited);
        expanded++;
        foreach (var child in rootChildren)
        {
            ConsiderCandidate(child);
            if (child.Eval >= InstantWinThreshold)
                return child.FirstAction;
        }

        beam = SelectBeam(rootChildren, BeamWidth);

        for (int depth = 1; depth < MaxBeamDepth && beam.Count > 0 && expanded < MaxExpandedNodes; depth++)
        {
            var nextLevel = new List<BeamNode>(BeamWidth * 8);

            foreach (var parent in beam)
            {
                if (expanded >= MaxExpandedNodes) break;
                if (parent.Eval >= InstantWinThreshold) continue;

                var children = ExpandNode(s, parent.Sim, parent.FirstAction, parent.Depth, oppEst, visited, parent.HasBuildDevOrWin);
                expanded++;

                foreach (var child in children)
                {
                    ConsiderCandidate(child);
                    if (child.Eval >= InstantWinThreshold)
                        return child.FirstAction;
                    nextLevel.Add(child);
                }
            }

            beam = SelectBeam(nextLevel, BeamWidth);
        }

        // Pick best verified action against anti-loop guard
        if (bestNode != null && bestNode.Eval > baseline + MinActionGain && !IsLoopingMaritimeFirstAction(root, bestNode))
            return bestNode.FirstAction;

        if (bestNonLoopNode != null && bestNonLoopNode.Eval > baseline + MinActionGain)
            return bestNonLoopNode.FirstAction;

        // Step 3: Consider smart trade proposal when ending turn
        if (!s.BotProposedTradeThisTurn && s.ActiveTrades.Count == 0)
        {
            var proposal = ConsiderSmartTradeProposal(s, seat, root, baseline);
            if (proposal != null) return proposal;
        }

        return new GameActionRequest { Type = "EndTurn" };
    }

    private static GameActionRequest ResolveOwnTradeOffer(GameState s, int seat, TradeOffer myOffer)
    {
        var acceptedSeats = myOffer.Responses
            .Where(kv => kv.Value == true)
            .Select(kv => kv.Key)
            .ToList();

        if (acceptedSeats.Count > 0)
        {
            bool winsImmediately = TradeWinsImmediately(s, seat, myOffer);

            var allowed = acceptedSeats
                .Where(accSeat => winsImmediately || CatanEngine.GetPublicVp(s, accSeat) < 8)
                .OrderBy(accSeat => ExpertPositionEvaluator.ComputeOpponentThreat(s, seat, accSeat))
                .ToList();

            if (allowed.Count > 0)
                return new GameActionRequest { Type = "ExecuteTrade", OfferId = myOffer.Id, TargetSeat = allowed[0] };

            // Only forbidden 8+ VP leader(s) accepted: wait if any non-leader is still pending
            bool hasPendingNonLeader = myOffer.Responses.Any(kv =>
                kv.Value == null && CatanEngine.GetPublicVp(s, kv.Key) < 8);
            if (hasPendingNonLeader)
                return new GameActionRequest { Type = "WAIT_TRADE" };

            return new GameActionRequest { Type = "CancelTrade", OfferId = myOffer.Id };
        }

        if (myOffer.Responses.Values.All(v => v == false))
            return new GameActionRequest { Type = "CancelTrade", OfferId = myOffer.Id };

        return new GameActionRequest { Type = "WAIT_TRADE" };
    }

    private static bool TradeWinsImmediately(GameState s, int seat, TradeOffer offer)
    {
        var sim = ExpertSimState.FromGameState(s, seat);
        if (sim.GetMyTotalVp() >= 10) return true;

        foreach (var (r, q) in offer.Give)
        {
            if (sim.MyHand[(int)r] < q) return false;
            sim.MyHand[(int)r] -= q;
        }
        foreach (var (r, q) in offer.Want)
            sim.MyHand[(int)r] += q;

        if (sim.CanAfford(CatanEngine.CityCost) && sim.GetValidCityVertices().Count > 0)
        {
            if (sim.GetMyTotalVp() + 1 >= 10) return true;
        }
        if (sim.CanAfford(CatanEngine.SettlementCost))
        {
            var settles = sim.GetValidBuildSettlementVertices();
            if (settles.Count > 0 && sim.GetMyTotalVp() + 1 >= 10) return true;
        }
        if (sim.CanAfford(CatanEngine.RoadCost) && sim.LongestRoadSeat != seat)
        {
            foreach (int eid in sim.GetValidRoadEdges())
            {
                var rSim = sim.Clone();
                if (rSim.TryBuildRoad(eid) && rSim.GetMyTotalVp() >= 10)
                    return true;
            }
        }
        return false;
    }

    private static bool IsLoopingMaritimeFirstAction(ExpertSimState root, BeamNode node)
    {
        if (node.FirstAction.Type != "MaritimeTrade") return false;
        if (node.HasBuildDevOrWin) return false;

        int rootTotal = root.MyHandTotal();
        int nodeTotal = node.Sim.MyHandTotal();

        // Strictly reduces hand count from >= 8 cards (discard relief)
        if (rootTotal >= 8 && nodeTotal < rootTotal) return false;

        // Strictly improves goal proximity with a smaller hand total
        if (nodeTotal < rootTotal && MinGoalMissing(node.Sim) < MinGoalMissing(root)) return false;

        return true;
    }

    private static int MinGoalMissing(ExpertSimState sim)
    {
        int best = int.MaxValue;
        if (sim.RemainingCities > 0 && sim.GetValidCityVertices().Count > 0)
            best = Math.Min(best, MissingForCost(sim.MyHand, CatanEngine.CityCost));
        if (sim.RemainingSettlements > 0 && sim.GetValidBuildSettlementVertices().Count > 0)
            best = Math.Min(best, MissingForCost(sim.MyHand, CatanEngine.SettlementCost));
        if (sim.DevDeckCount > 0)
            best = Math.Min(best, MissingForCost(sim.MyHand, CatanEngine.DevCardCost));
        if (sim.RemainingRoads > 0 && sim.GetValidRoadEdges().Count > 0)
            best = Math.Min(best, MissingForCost(sim.MyHand, CatanEngine.RoadCost));
        return best;
    }

    private static List<BeamNode> SelectBeam(List<BeamNode> candidates, int width)
    {
        if (candidates.Count <= width) return candidates;
        candidates.Sort((a, b) => (b.Eval - b.Depth * 0.01).CompareTo(a.Eval - a.Depth * 0.01));
        return candidates.GetRange(0, width);
    }

    private static List<BeamNode> ExpandNode(
        GameState s,
        ExpertSimState sim,
        GameActionRequest? rootAction,
        int parentDepth,
        int[] oppEst,
        HashSet<ulong> visited,
        bool parentHasBuildDevOrWin = false)
    {
        var children = new List<BeamNode>(20);
        int nextDepth = parentDepth + 1;

        void TryAdd(ExpertSimState nextSim, GameActionRequest action, bool isBuildDevOrWin)
        {
            double eval = ExpertPositionEvaluator.EvaluatePosition(nextSim);
            bool wins = eval >= InstantWinThreshold;
            ulong hash = ComputeSimHash(nextSim);
            if (!wins && !visited.Add(hash)) return;

            children.Add(new BeamNode(
                nextSim,
                rootAction ?? action,
                nextDepth,
                eval,
                parentHasBuildDevOrWin || isBuildDevOrWin || wins));
        }

        // 1. BuildCity: top 3 valid city vertices
        if (sim.CanAfford(CatanEngine.CityCost) && sim.RemainingCities > 0)
        {
            var cities = sim.GetValidCityVertices();
            if (cities.Count > 0)
            {
                var topCities = RankCityVertices(sim, cities, 3);
                foreach (int vid in topCities)
                {
                    var next = sim.Clone();
                    if (!next.TryBuildCity(vid)) continue;
                    TryAdd(next, new GameActionRequest { Type = "BuildCity", VertexId = vid }, true);
                }
            }
        }

        // 2. BuildSettlement: top 3 valid settlement vertices
        if (sim.CanAfford(CatanEngine.SettlementCost) && sim.RemainingSettlements > 0)
        {
            var settles = sim.GetValidBuildSettlementVertices();
            if (settles.Count > 0)
            {
                var topSettles = RankSettlementVertices(sim, settles, 3);
                foreach (int vid in topSettles)
                {
                    var next = sim.Clone();
                    if (!next.TryBuildSettlement(vid)) continue;
                    TryAdd(next, new GameActionRequest { Type = "BuildSettlement", VertexId = vid }, true);
                }
            }
        }

        // 3. BuildRoad: top 5 strategic edges at root, top 3 at deeper plies to preserve City/Settlement combo slots
        if (sim.CanAfford(CatanEngine.RoadCost) && sim.RemainingRoads > 0)
        {
            var roads = sim.GetValidRoadEdges();
            if (roads.Count > 0)
            {
                int roadLimit = parentDepth == 0 ? 5 : 3;
                var topRoads = RankStrategicRoadEdges(sim, roads, roadLimit);
                foreach (int eid in topRoads)
                {
                    var next = sim.Clone();
                    if (!next.TryBuildRoad(eid, free: false)) continue;
                    TryAdd(next, new GameActionRequest { Type = "BuildRoad", EdgeId = eid }, true);
                }
            }
        }

        // 4. BuyDevCard
        if (sim.CanAfford(CatanEngine.DevCardCost) && sim.DevDeckCount > 0)
        {
            var next = sim.Clone();
            if (next.TryBuyDevCard())
                TryAdd(next, new GameActionRequest { Type = "BuyDevCard" }, true);
        }

        // 5. PlayDevCard (max 1 per turn)
        if (!sim.PlayedDevCardThisTurn)
        {
            // YearOfPlenty: top 5 synergy pairs targeting missing resources (checking bank stock!)
            if (sim.MyPlayableYearOfPlenty > 0 && sim.Bank.Sum() > 0)
            {
                var pairs = GenerateYearOfPlentyPairs(sim, 5);
                foreach (var (r1, r2) in pairs)
                {
                    var next = sim.Clone();
                    if (!next.TryPlayYearOfPlenty(r1, r2)) continue;
                    TryAdd(next, new GameActionRequest
                    {
                        Type = "PlayDevCard",
                        DevCard = DevCardType.YearOfPlenty,
                        Resource1 = r1,
                        Resource2 = r2
                    }, true);
                }
            }

            // Monopoly: top 2 resources from public opponent estimate (est >= 2, or >= 1 at 9 VP)
            if (sim.MyPlayableMonopoly > 0)
            {
                int threshold = sim.GetMyTotalVp() >= 9 ? 1 : 2;
                var monoTargets = new List<(int Res, int Est)>(5);
                for (int r = 0; r < 5; r++)
                {
                    if (oppEst[r] >= threshold)
                        monoTargets.Add((r, oppEst[r]));
                }
                monoTargets.Sort((a, b) => b.Est.CompareTo(a.Est));
                int monoLimit = Math.Min(2, monoTargets.Count);
                for (int i = 0; i < monoLimit; i++)
                {
                    var (mRes, mEst) = monoTargets[i];
                    var next = sim.Clone();
                    if (next.TryPlayMonopoly((ResourceType)mRes, mEst))
                    {
                        TryAdd(next, new GameActionRequest
                        {
                            Type = "PlayDevCard",
                            DevCard = DevCardType.Monopoly,
                            Resource1 = (ResourceType)mRes
                        }, true);
                    }
                }
            }

            // RoadBuilding: joint 2-road search maximizing EvaluatePosition
            if (sim.MyPlayableRoadBuilding > 0 && sim.RemainingRoads > 0)
            {
                var rbEdges = sim.GetValidRoadEdges();
                if (rbEdges.Count > 0)
                {
                    var next = SimulateBestRoadBuilding(sim, rbEdges);
                    if (next != null)
                    {
                        TryAdd(next, new GameActionRequest
                        {
                            Type = "PlayDevCard",
                            DevCard = DevCardType.RoadBuilding
                        }, true);
                    }
                }
            }

            // Knight: move robber to best hex (ScoreRobberHex), evaluate claiming Largest Army / blocking leader / unblocking self
            if (sim.MyPlayableKnights > 0 && s.Hexes.Count > 1)
            {
                int bestHex = -1;
                double bestRobScore = double.NegativeInfinity;
                foreach (var h in s.Hexes)
                {
                    if (h.Id == sim.RobberHexId) continue;
                    double sc = ExpertPositionEvaluator.ScoreRobberHex(s, sim.Seat, h.Id);
                    if (sc > bestRobScore)
                    {
                        bestRobScore = sc;
                        bestHex = h.Id;
                    }
                }
                if (bestHex >= 0)
                {
                    bool hasCards = s.Hexes[bestHex].VertexIds.Any(vid =>
                    {
                        var owner = sim.VertexOwner[vid];
                        return owner >= 0 && owner != sim.Seat && s.Players[owner].TotalCards > 0;
                    });
                    var next = sim.Clone();
                    if (next.TryPlayKnight(bestHex, hasCards))
                    {
                        TryAdd(next, new GameActionRequest
                        {
                            Type = "PlayDevCard",
                            DevCard = DevCardType.Knight
                        }, true);
                    }
                }
            }
        }

        // 6. MaritimeTrade (pruned, anti-cycle, max 3 per turn)
        if (sim.MaritimeTradesDone < 3)
        {
            var rates = sim.GetMyPortRates();
            int neededMask = ComputeNeededResourceMask(sim);
            bool consolidatingHighHand = sim.MyHandTotal() >= 8;

            for (int give = 0; give < 5; give++)
            {
                if ((sim.BoughtResMask & (1 << give)) != 0) continue;
                int rate = rates[give];
                if (sim.MyHand[give] < rate) continue;

                for (int recv = 0; recv < 5; recv++)
                {
                    if (recv == give) continue;
                    if ((sim.SoldResMask & (1 << recv)) != 0) continue;
                    if (sim.Bank[recv] <= 0) continue;

                    bool neededByBuild = (neededMask & (1 << recv)) != 0;
                    if (!neededByBuild && !consolidatingHighHand) continue;

                    var next = sim.Clone();
                    if (!next.TryMaritimeTrade((ResourceType)give, (ResourceType)recv)) continue;
                    TryAdd(next, new GameActionRequest
                    {
                        Type = "MaritimeTrade",
                        GiveResource = (ResourceType)give,
                        ReceiveResource = (ResourceType)recv
                    }, false);
                }
            }
        }

        return children;
    }

    private static ExpertSimState? SimulateBestRoadBuilding(ExpertSimState sim, List<int> validEdges)
    {
        if (sim.MyPlayableRoadBuilding <= 0 || sim.RemainingRoads <= 0 || validEdges.Count == 0)
            return null;

        var baseSim = sim.Clone();
        baseSim.MyPlayableRoadBuilding--;
        baseSim.PlayedDevCardThisTurn = true;

        var top1 = RankStrategicRoadEdges(baseSim, validEdges, 6);
        ExpertSimState? bestState = null;
        double bestEval = double.NegativeInfinity;

        foreach (int e1 in top1)
        {
            var s1 = baseSim.Clone();
            if (!s1.TryBuildRoad(e1, free: true)) continue;

            if (s1.GetMyTotalVp() >= 10 || s1.RemainingRoads <= 0)
            {
                double sc = ExpertPositionEvaluator.EvaluatePosition(s1);
                if (sc > bestEval)
                {
                    bestEval = sc;
                    bestState = s1;
                }
                if (sc >= InstantWinThreshold) return bestState;
                continue;
            }

            var valid2 = s1.GetValidRoadEdges();
            if (valid2.Count == 0)
            {
                double sc = ExpertPositionEvaluator.EvaluatePosition(s1);
                if (sc > bestEval)
                {
                    bestEval = sc;
                    bestState = s1;
                }
                continue;
            }

            var top2 = RankStrategicRoadEdges(s1, valid2, 6);
            foreach (int e2 in top2)
            {
                var s2 = s1.Clone();
                if (!s2.TryBuildRoad(e2, free: true)) continue;
                double sc = ExpertPositionEvaluator.EvaluatePosition(s2);
                if (sc > bestEval)
                {
                    bestEval = sc;
                    bestState = s2;
                }
                if (sc >= InstantWinThreshold) return bestState;
            }
        }

        return bestState;
    }

    private static List<(ResourceType R1, ResourceType R2)> GenerateYearOfPlentyPairs(ExpertSimState sim, int limit)
    {
        var scores = new int[5];
        void AddNeeds(Dictionary<ResourceType, int> cost, int weight)
        {
            foreach (var (r, req) in cost)
            {
                int miss = req - sim.MyHand[(int)r];
                if (miss > 0) scores[(int)r] += miss * weight;
            }
        }

        if (sim.RemainingCities > 0 && sim.GetValidCityVertices().Count > 0)
            AddNeeds(CatanEngine.CityCost, 10);
        if (sim.RemainingSettlements > 0 && sim.GetValidBuildSettlementVertices().Count > 0)
            AddNeeds(CatanEngine.SettlementCost, 9);
        if (sim.DevDeckCount > 0)
            AddNeeds(CatanEngine.DevCardCost, 6);
        if (sim.RemainingRoads > 0 && sim.GetValidRoadEdges().Count > 0)
            AddNeeds(CatanEngine.RoadCost, 5);

        // Slight baseline preference for Ore/Grain
        scores[(int)ResourceType.Ore] += 3;
        scores[(int)ResourceType.Grain] += 3;
        scores[(int)ResourceType.Brick] += 1;
        scores[(int)ResourceType.Lumber] += 1;

        var candidates = new List<(ResourceType R1, ResourceType R2, double Score)>(15);
        int bankTotal = sim.Bank.Sum();

        for (int r1 = 0; r1 < 5; r1++)
        {
            if (sim.Bank[r1] <= 0) continue;
            for (int r2 = r1; r2 < 5; r2++)
            {
                if (bankTotal >= 2)
                {
                    bool legal = r1 == r2 ? sim.Bank[r1] >= 2 : sim.Bank[r2] >= 1;
                    if (!legal) continue;
                }
                else
                {
                    // Single card left in bank: emit single canonical pair (r1, r1)
                    if (r1 != r2) continue;
                }

                double pairScore = scores[r1] + scores[r2];

                // Synergy bonus if this exact pair unlocks an immediate high-value build!
                int[] test = [sim.MyHand[0], sim.MyHand[1], sim.MyHand[2], sim.MyHand[3], sim.MyHand[4]];
                test[r1]++;
                if (bankTotal >= 2 || r1 == r2)
                    test[r2]++;

                if (sim.RemainingCities > 0 && sim.GetValidCityVertices().Count > 0 && CanAffordArray(test, CatanEngine.CityCost))
                    pairScore += 35;
                if (sim.RemainingSettlements > 0 && sim.GetValidBuildSettlementVertices().Count > 0 && CanAffordArray(test, CatanEngine.SettlementCost))
                    pairScore += 30;
                if (sim.DevDeckCount > 0 && CanAffordArray(test, CatanEngine.DevCardCost))
                    pairScore += 12;
                if (sim.RemainingRoads > 0 && sim.GetValidRoadEdges().Count > 0 && CanAffordArray(test, CatanEngine.RoadCost))
                    pairScore += 8;

                candidates.Add(((ResourceType)r1, (ResourceType)r2, pairScore));
            }
        }

        candidates.Sort((a, b) => b.Score.CompareTo(a.Score));
        int take = Math.Min(limit, candidates.Count);
        var result = new List<(ResourceType R1, ResourceType R2)>(take);
        for (int i = 0; i < take; i++)
            result.Add((candidates[i].R1, candidates[i].R2));
        return result;
    }

    private static int ComputeNeededResourceMask(ExpertSimState sim)
    {
        int mask = 0;
        void Mark(Dictionary<ResourceType, int> cost)
        {
            foreach (var (r, req) in cost)
            {
                if (sim.MyHand[(int)r] < req)
                    mask |= 1 << (int)r;
            }
        }

        if (sim.RemainingCities > 0 && sim.GetValidCityVertices().Count > 0)
            Mark(CatanEngine.CityCost);
        if (sim.RemainingSettlements > 0 && sim.GetValidBuildSettlementVertices().Count > 0)
            Mark(CatanEngine.SettlementCost);
        if (sim.DevDeckCount > 0)
            Mark(CatanEngine.DevCardCost);
        if (sim.RemainingRoads > 0 && sim.GetValidRoadEdges().Count > 0)
            Mark(CatanEngine.RoadCost);
        return mask;
    }

    private static int MissingForCost(int[] hand, Dictionary<ResourceType, int> cost)
    {
        int missing = 0;
        foreach (var (r, req) in cost)
        {
            int have = hand[(int)r];
            if (have < req) missing += req - have;
        }
        return missing;
    }

    private static bool CanAffordArray(int[] hand, Dictionary<ResourceType, int> cost)
    {
        foreach (var (r, req) in cost)
            if (hand[(int)r] < req) return false;
        return true;
    }

    // -------------------------------------------------------------------------
    // 6. Smart Trade Proposals
    // -------------------------------------------------------------------------

    private static GameActionRequest? ConsiderSmartTradeProposal(GameState s, int seat, ExpertSimState root, double baseline)
    {
        bool anyOpponentWithCards = false;
        bool anyNonLeaderWithCards = false;
        foreach (var p in s.Players)
        {
            if (p.Seat == seat || p.TotalCards <= 0) continue;
            anyOpponentWithCards = true;
            if (CatanEngine.GetPublicVp(s, p.Seat) < 8) anyNonLeaderWithCards = true;
        }
        if (!anyOpponentWithCards) return null;

        bool canProposeTwoForOne = root.MyHandTotal() >= 7 ||
                                  (root.RemainingCities > 0 && root.GetValidCityVertices().Count > 0 && MissingForCost(root.MyHand, CatanEngine.CityCost) == 1) ||
                                  root.GetMyTotalVp() >= 9;

        bool canCity = root.RemainingCities > 0 && root.GetValidCityVertices().Count > 0;
        bool canSettle = root.RemainingSettlements > 0 && root.GetValidBuildSettlementVertices().Count > 0;
        bool canRoad = root.RemainingRoads > 0 && root.GetValidRoadEdges().Count > 0;
        bool canDev = root.DevDeckCount > 0;

        double bestGain = 0;
        ResourceType? bestGive = null;
        int bestGiveQty = 1;
        ResourceType? bestWant = null;

        for (int want = 0; want < 5; want++)
        {
            // Check if want is actually missing for at least one legal build
            bool wantedByCity = canCity && CatanEngine.CityCost.TryGetValue((ResourceType)want, out int cReq) && root.MyHand[want] < cReq;
            bool wantedBySettle = canSettle && CatanEngine.SettlementCost.TryGetValue((ResourceType)want, out int sReq) && root.MyHand[want] < sReq;
            bool wantedByRoad = canRoad && CatanEngine.RoadCost.TryGetValue((ResourceType)want, out int rReq) && root.MyHand[want] < rReq;
            bool wantedByDev = canDev && CatanEngine.DevCardCost.TryGetValue((ResourceType)want, out int dReq) && root.MyHand[want] < dReq;

            if (!wantedByCity && !wantedBySettle && !wantedByRoad && !wantedByDev) continue;

            for (int give = 0; give < 5; give++)
            {
                if (give == want) continue;
                int maxQty = canProposeTwoForOne && root.MyHand[give] >= 2 ? 2 : 1;

                for (int qty = 1; qty <= maxQty; qty++)
                {
                    if (root.MyHand[give] < qty) continue;
                    // Avoid offering away precious City Grain/Ore when we still lack a City unless clearly surplus
                    if (canCity && (give == (int)ResourceType.Grain || give == (int)ResourceType.Ore))
                    {
                        int reserve = give == (int)ResourceType.Grain ? 2 : 3;
                        if (root.MyHand[give] - qty < reserve && root.GetMyTotalVp() < 9) continue;
                    }

                    var sim = root.Clone();
                    sim.MyHand[give] -= qty;
                    sim.MyHand[want] += 1;

                    // Don't propose trades to leaders unless executing gives an instant win
                    var (postEval, unlocksHighValue, instantWin) = EvaluateBestOnePlyBuild(sim);
                    if (!instantWin && !anyNonLeaderWithCards) continue;

                    double gain = postEval - baseline;
                    bool unlocks8PlusRelief = root.MyHandTotal() >= 8 && sim.MyHandTotal() < root.MyHandTotal() && gain >= 3.0;
                    if (!instantWin && !unlocksHighValue && !unlocks8PlusRelief) continue;

                    // Prefer 1-for-1 over 2-for-1 on similar gains
                    double adjusted = gain - (qty - 1) * 1.5;
                    if (adjusted > bestGain)
                    {
                        bestGain = adjusted;
                        bestGive = (ResourceType)give;
                        bestGiveQty = qty;
                        bestWant = (ResourceType)want;
                    }
                }
            }
        }

        if (bestGive != null && bestWant != null && bestGain > 0.5)
        {
            return new GameActionRequest
            {
                Type = "OfferTrade",
                Give = new Dictionary<ResourceType, int> { [bestGive.Value] = bestGiveQty },
                Want = new Dictionary<ResourceType, int> { [bestWant.Value] = 1 }
            };
        }

        return null;
    }

    private static (double BestEval, bool UnlocksHighValue, bool InstantWin) EvaluateBestOnePlyBuild(ExpertSimState sim)
    {
        double bestEval = ExpertPositionEvaluator.EvaluatePosition(sim);
        bool unlocksHighValue = false;
        bool instantWin = bestEval >= InstantWinThreshold;

        if (sim.CanAfford(CatanEngine.CityCost) && sim.RemainingCities > 0)
        {
            foreach (int vid in RankCityVertices(sim, sim.GetValidCityVertices(), 2))
            {
                var c = sim.Clone();
                if (!c.TryBuildCity(vid)) continue;
                double sc = ExpertPositionEvaluator.EvaluatePosition(c);
                if (sc >= InstantWinThreshold) instantWin = true;
                unlocksHighValue = true;
                if (sc > bestEval) bestEval = sc;
            }
        }

        if (sim.CanAfford(CatanEngine.SettlementCost) && sim.RemainingSettlements > 0)
        {
            foreach (int vid in RankSettlementVertices(sim, sim.GetValidBuildSettlementVertices(), 2))
            {
                var c = sim.Clone();
                if (!c.TryBuildSettlement(vid)) continue;
                double sc = ExpertPositionEvaluator.EvaluatePosition(c);
                if (sc >= InstantWinThreshold) instantWin = true;
                unlocksHighValue = true;
                if (sc > bestEval) bestEval = sc;
            }
        }

        if (sim.CanAfford(CatanEngine.RoadCost) && sim.RemainingRoads > 0)
        {
            foreach (int eid in RankStrategicRoadEdges(sim, sim.GetValidRoadEdges(), 2))
            {
                var c = sim.Clone();
                if (!c.TryBuildRoad(eid)) continue;
                double sc = ExpertPositionEvaluator.EvaluatePosition(c);
                if (sc >= InstantWinThreshold)
                {
                    instantWin = true;
                    unlocksHighValue = true;
                }
                if (sc > bestEval) bestEval = sc;
            }
        }

        if (sim.CanAfford(CatanEngine.DevCardCost) && sim.DevDeckCount > 0)
        {
            var c = sim.Clone();
            if (c.TryBuyDevCard())
            {
                double sc = ExpertPositionEvaluator.EvaluatePosition(c);
                if (sc >= InstantWinThreshold) instantWin = true;
                if (sc > bestEval) bestEval = sc;
            }
        }

        return (bestEval, unlocksHighValue, instantWin);
    }

    // -------------------------------------------------------------------------
    // 7. Incoming Trade Evaluation (Strict Leader Embargo & 1-Ply Lookahead)
    // -------------------------------------------------------------------------

    public static bool EvaluateTrade(GameState s, int seat, TradeOffer offer, Random rng)
    {
        var bot = s.Players[seat];
        foreach (var (res, qty) in offer.Want)
        {
            if (bot.Hand[res] < qty) return false;
        }

        int giveCount = offer.Give.Values.Sum();
        int wantCount = offer.Want.Values.Sum();

        var before = ExpertSimState.FromGameState(s, seat);
        var after = before.Clone();
        foreach (var (r, q) in offer.Want) after.MyHand[(int)r] -= q;
        foreach (var (r, q) in offer.Give) after.MyHand[(int)r] += q;

        bool beforeCanCity = before.RemainingCities > 0 && before.GetValidCityVertices().Count > 0 && before.CanAfford(CatanEngine.CityCost);
        bool afterCanCity = after.RemainingCities > 0 && after.GetValidCityVertices().Count > 0 && after.CanAfford(CatanEngine.CityCost);
        bool beforeCanSettle = before.RemainingSettlements > 0 && before.GetValidBuildSettlementVertices().Count > 0 && before.CanAfford(CatanEngine.SettlementCost);
        bool afterCanSettle = after.RemainingSettlements > 0 && after.GetValidBuildSettlementVertices().Count > 0 && after.CanAfford(CatanEngine.SettlementCost);
        bool completesCityOrSettle = (afterCanCity && !beforeCanCity) || (afterCanSettle && !beforeCanSettle);

        var (beforeBest, _, beforeWins) = EvaluateBestOnePlyBuild(before);
        var (afterBest, _, afterWins) = EvaluateBestOnePlyBuild(after);
        bool winsForMe = afterWins && !beforeWins;
        double myGain = afterBest - beforeBest;

        int offererVp = CatanEngine.GetPublicVp(s, offer.FromSeat);

        // Strict leader embargo
        if (offererVp >= 8)
            return winsForMe || (completesCityOrSettle && giveCount >= wantCount + 2 && offererVp < 9);

        if (offererVp == 7)
            return winsForMe
                   || (completesCityOrSettle && giveCount >= wantCount && myGain >= 3.0)
                   || (myGain >= 5.5 && giveCount >= wantCount);

        if (winsForMe) return true;

        if (offererVp == 6)
            return (completesCityOrSettle && giveCount >= wantCount && myGain > 0)
                   || (myGain >= 2.6 && giveCount >= wantCount);

        if (completesCityOrSettle && wantCount <= giveCount + 1 && myGain > 0)
            return true;

        bool givingScarceOreOrGrain = (offer.Want.TryGetValue(ResourceType.Ore, out int oreW) && oreW > 0) ||
                                      (offer.Want.TryGetValue(ResourceType.Grain, out int grainW) && grainW > 0);

        if (giveCount > wantCount && myGain > 0)
            return true;

        if (givingScarceOreOrGrain)
            return myGain > 4.0 && giveCount >= wantCount;

        return myGain > 1.2 && giveCount >= wantCount;
    }

    // -------------------------------------------------------------------------
    // 8. Candidate Ranking & Hashing Helpers
    // -------------------------------------------------------------------------

    private static List<int> RankCityVertices(ExpertSimState sim, List<int> vertices, int limit)
    {
        if (vertices.Count <= limit) return vertices;
        var s = sim.Source;
        return vertices
            .OrderByDescending(vid =>
            {
                double score = 0;
                foreach (int hid in s.Vertices[vid].AdjacentHexIds)
                {
                    int pips = Pips(s.Hexes[hid].NumberToken);
                    if (hid == sim.RobberHexId) score += pips * 0.45;
                    else score += pips;
                }
                return score;
            })
            .Take(limit)
            .ToList();
    }

    private static List<int> RankSettlementVertices(ExpertSimState sim, List<int> vertices, int limit)
    {
        if (vertices.Count <= limit) return vertices;
        var s = sim.Source;
        return vertices
            .OrderByDescending(vid =>
            {
                var v = s.Vertices[vid];
                double score = 0;
                int resMask = 0;
                foreach (int hid in v.AdjacentHexIds)
                {
                    var h = s.Hexes[hid];
                    int pips = Pips(h.NumberToken);
                    score += hid == sim.RobberHexId ? pips * 0.5 : pips;
                    var r = CatanEngine.TerrainToResource(h.Terrain);
                    if (r != null) resMask |= 1 << (int)r.Value;
                }
                score += System.Numerics.BitOperations.PopCount((uint)resMask) * 0.8;
                if (v.Harbor != null) score += 2.2;

                // Bonus for cutting an opponent road chain
                int oppEdgeCount = 0;
                foreach (int eid in v.AdjacentEdgeIds)
                {
                    var owner = sim.EdgeOwner[eid];
                    if (owner >= 0 && owner != sim.Seat) oppEdgeCount++;
                }
                if (oppEdgeCount >= 2) score += 6.0;
                return score;
            })
            .Take(limit)
            .ToList();
    }

    private static List<int> RankStrategicRoadEdges(ExpertSimState sim, List<int> edges, int limit)
    {
        if (edges.Count <= limit) return edges;
        return edges
            .OrderByDescending(eid => ScoreRoadEdgeHeuristic(sim, eid))
            .Take(limit)
            .ToList();
    }

    private static double ScoreRoadEdgeHeuristic(ExpertSimState sim, int edgeId)
    {
        var s = sim.Source;
        var e = s.Edges[edgeId];
        double score = 0;

        int maxOtherLongest = 0;
        for (int p = 0; p < sim.PlayerCount; p++)
        {
            if (p != sim.Seat && sim.LongestRoadLengths[p] > maxOtherLongest)
                maxOtherLongest = sim.LongestRoadLengths[p];
        }

        // Longest road potential: extending own open frontier
        bool touchesOwnEdgeA = s.Vertices[e.VertexA].AdjacentEdgeIds.Any(aid => aid != edgeId && sim.EdgeOwner[aid] == sim.Seat);
        bool touchesOwnEdgeB = s.Vertices[e.VertexB].AdjacentEdgeIds.Any(aid => aid != edgeId && sim.EdgeOwner[aid] == sim.Seat);
        if (touchesOwnEdgeA ^ touchesOwnEdgeB)
        {
            int myLen = sim.LongestRoadLengths[sim.Seat];
            if (sim.LongestRoadSeat != sim.Seat && myLen + 1 >= Math.Max(5, maxOtherLongest + 1))
                score += 10.0;
            else if (sim.LongestRoadSeat != sim.Seat && myLen + 2 >= Math.Max(5, maxOtherLongest + 1))
                score += 4.5;
            else if (sim.LongestRoadSeat == sim.Seat && myLen <= maxOtherLongest + 2)
                score += 3.5;
            else
                score += 1.0;
        }
        else if (touchesOwnEdgeA && touchesOwnEdgeB)
        {
            // Connects two road branches into one longer chain!
            score += 6.0;
        }

        // Unlocking settlement spots (0-hop immediate or 1-hop ahead)
        double bestSpot = 0;
        foreach (int vid in new[] { e.VertexA, e.VertexB })
        {
            if (sim.DistanceRuleOk(vid))
            {
                double val = s.Vertices[vid].AdjacentHexIds.Sum(h => Pips(s.Hexes[h].NumberToken)) + 6.0;
                if (s.Vertices[vid].Harbor != null) val += 2.8;
                if (val > bestSpot) bestSpot = val;
            }
            else if (sim.VertexOwner[vid] < 0 || sim.VertexOwner[vid] == sim.Seat)
            {
                foreach (int av in s.Vertices[vid].AdjacentVertexIds)
                {
                    if (!sim.DistanceRuleOk(av)) continue;
                    double val = s.Vertices[av].AdjacentHexIds.Sum(h => Pips(s.Hexes[h].NumberToken)) * 0.7;
                    if (s.Vertices[av].Harbor != null) val += 1.8;
                    if (val > bestSpot) bestSpot = val;
                }
            }

            // Slight blocking bonus if contesting opponent road frontier
            if (s.Vertices[vid].AdjacentEdgeIds.Any(aid => sim.EdgeOwner[aid] >= 0 && sim.EdgeOwner[aid] != sim.Seat))
                score += 1.5;
        }

        return score + bestSpot;
    }

    private static ulong ComputeSimHash(ExpertSimState sim)
    {
        unchecked
        {
            ulong h = 14695981039346656037UL;
            void Mix(long v)
            {
                h ^= (ulong)v;
                h *= 1099511628211UL;
            }

            for (int r = 0; r < 5; r++) Mix(sim.MyHand[r]);
            Mix(sim.RemainingRoads);
            Mix(sim.RemainingSettlements);
            Mix(sim.RemainingCities);
            Mix(sim.DevDeckCount);
            Mix(sim.PlayedDevCardThisTurn ? 1 : 0);
            Mix(sim.MyPlayedKnights);
            Mix(sim.MyPlayableKnights);
            Mix(sim.MyPlayableRoadBuilding);
            Mix(sim.MyPlayableYearOfPlenty);
            Mix(sim.MyPlayableMonopoly);
            Mix(sim.FreshDevCardsBought);
            Mix(sim.RobberHexId);
            Mix(sim.LongestRoadSeat ?? -1);
            Mix(sim.LargestArmySeat ?? -1);
            Mix(sim.MaritimeTradesDone);
            Mix(sim.BoughtResMask);
            Mix(sim.SoldResMask);

            // Include changed board topology for our seat
            for (int i = 0; i < sim.VertexOwner.Length; i++)
            {
                if (sim.VertexOwner[i] == sim.Seat)
                    Mix((i << 2) | (sim.VertexIsCity[i] ? 3 : 1));
            }
            for (int i = 0; i < sim.EdgeOwner.Length; i++)
            {
                if (sim.EdgeOwner[i] == sim.Seat)
                    Mix(i + 1000);
            }

            return h;
        }
    }
}
