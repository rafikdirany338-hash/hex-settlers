namespace HexSettlers.Api.Game;

public static class BoardGenerator
{
    private const double HexSize = 54.0;
    private const double Sqrt3 = 1.7320508075688772;
    private const double HarborOffset = 36.0;

    // Pointy-top radius-2 island in counter-clockwise ring order
    private static readonly (int Q, int R)[] OuterRing =
    [
        (0, -2), (-1, -1), (-2, 0), (-2, 1), (-2, 2), (-1, 2),
        (0, 2), (1, 1), (2, 0), (2, -1), (2, -2), (1, -2)
    ];

    private static readonly (int Q, int R)[] MiddleRing =
    [
        (0, -1), (-1, 0), (-1, 1), (0, 1), (1, 0), (1, -1)
    ];

    // Standard base Catan A-R spiral sequence
    private static readonly int[] SpiralTokens =
    [
        5, 2, 6, 3, 8, 10, 9, 12, 11, 4, 8, 10, 9, 4, 5, 6, 3, 11
    ];

    private static readonly int[] OuterCornerIndices = [0, 2, 4, 6, 8, 10];
    private static readonly int[] HarborEdgeGaps = [3, 3, 4, 3, 3, 4, 3, 3, 4]; // Sums to 30 coastal edges

    private static readonly TerrainType[] ResourceTerrains =
    [
        TerrainType.Forest, TerrainType.Fields, TerrainType.Pasture,
        TerrainType.Hills, TerrainType.Mountains
    ];

    // Pre-verified balanced fallback for cornerPick=0 CCW with Desert locked at center (0, 0).
    // 0 adjacent Hills/Mountains, max 1 same-terrain neighbor on 4-tile terrains,
    // max one 6/8 per resource, pips: Lumber=14, Grain=13, Wool=11, Brick=11, Ore=9.
    private static readonly TerrainType[] FallbackRingTerrains =
    [
        TerrainType.Fields,    // 0: (0,-2)  5
        TerrainType.Mountains, // 1: (-1,-1) 2
        TerrainType.Hills,     // 2: (-2,0)  6 (hot Brick)
        TerrainType.Fields,    // 3: (-2,1)  3
        TerrainType.Mountains, // 4: (-2,2)  8 (hot Ore)
        TerrainType.Pasture,   // 5: (-1,2)  10
        TerrainType.Forest,    // 6: (0,2)   9
        TerrainType.Pasture,   // 7: (1,1)   12
        TerrainType.Hills,     // 8: (2,0)   11
        TerrainType.Mountains, // 9: (2,-1)  4
        TerrainType.Forest,    // 10: (2,-2) 8 (hot Lumber)
        TerrainType.Pasture,   // 11: (1,-2) 10
        TerrainType.Hills,     // 12: (0,-1) 9
        TerrainType.Forest,    // 13: (-1,0) 4
        TerrainType.Pasture,   // 14: (-1,1) 5
        TerrainType.Fields,    // 15: (0,1)  6 (hot Grain)
        TerrainType.Forest,    // 16: (1,0)  3
        TerrainType.Fields     // 17: (1,-1) 11
    ];

    public static void Generate(GameState state, Random rng)
    {
        state.Hexes.Clear();
        state.Vertices.Clear();
        state.Edges.Clear();
        state.Harbors.Clear();

        var pool = new List<TerrainType>(18)
        {
            TerrainType.Forest, TerrainType.Forest, TerrainType.Forest, TerrainType.Forest,
            TerrainType.Pasture, TerrainType.Pasture, TerrainType.Pasture, TerrainType.Pasture,
            TerrainType.Fields, TerrainType.Fields, TerrainType.Fields, TerrainType.Fields,
            TerrainType.Hills, TerrainType.Hills, TerrainType.Hills,
            TerrainType.Mountains, TerrainType.Mountains, TerrainType.Mountains
        };

        List<(int Q, int R)>? bestCoords = null;
        TerrainType[]? bestTerrains = null;
        double bestScore = double.MaxValue;
        int validCount = 0;

        for (int attempt = 0; attempt < 600 && (validCount < 10 || attempt < 60); attempt++)
        {
            int cornerPick = rng.Next(OuterCornerIndices.Length);
            bool ccw = rng.Next(2) == 0;
            var coords = BuildRingCoords(cornerPick, ccw);

            Shuffle(pool, rng);
            if (!IsBalancedRing(coords, pool, out double score)) continue;

            validCount++;
            if (score < bestScore)
            {
                bestScore = score;
                bestCoords = coords;
                bestTerrains = [.. pool];
            }
        }

        // Guaranteed balanced fallback (always keeps Desert + Robber at center (0, 0))
        if (bestCoords == null || bestTerrains == null)
        {
            bestCoords = BuildRingCoords(cornerPick: 0, ccw: true);
            bestTerrains = [.. FallbackRingTerrains];
        }

        // Append center Desert hex at index 18 (Q = 0, R = 0)
        var orderedCoords = new List<(int Q, int R)>(bestCoords) { (0, 0) };
        var terrains = new List<TerrainType>(bestTerrains) { TerrainType.Desert };
        int[] assignedTokens = new int[19];
        for (int i = 0; i < 18; i++) assignedTokens[i] = SpiralTokens[i];
        assignedTokens[18] = 0;

        var edgeByPair = new Dictionary<(int, int), Edge>();

        int GetOrAddVertex(double x, double y)
        {
            for (int i = 0; i < state.Vertices.Count; i++)
            {
                var v = state.Vertices[i];
                if (Math.Abs(v.X - x) < 1.5 && Math.Abs(v.Y - y) < 1.5)
                    return v.Id;
            }
            var created = new Vertex
            {
                Id = state.Vertices.Count,
                X = Math.Round(x, 2),
                Y = Math.Round(y, 2)
            };
            state.Vertices.Add(created);
            return created.Id;
        }

        for (int i = 0; i < 19; i++)
        {
            var (q, r) = orderedCoords[i];
            double cx = HexSize * (Sqrt3 * q + (Sqrt3 / 2.0) * r);
            double cy = HexSize * (1.5 * r);

            var hex = new HexTile
            {
                Id = i,
                Q = q,
                R = r,
                CenterX = Math.Round(cx, 2),
                CenterY = Math.Round(cy, 2),
                Terrain = terrains[i],
                NumberToken = assignedTokens[i]
            };

            if (hex.Q == 0 && hex.R == 0)
                state.RobberHexId = hex.Id;

            for (int c = 0; c < 6; c++)
            {
                double angleRad = (60.0 * c - 30.0) * Math.PI / 180.0;
                double vx = cx + HexSize * Math.Cos(angleRad);
                double vy = cy + HexSize * Math.Sin(angleRad);
                hex.Polygon.Add(new Point2D(Math.Round(vx, 2), Math.Round(vy, 2)));

                int vId = GetOrAddVertex(vx, vy);
                hex.VertexIds.Add(vId);
                if (!state.Vertices[vId].AdjacentHexIds.Contains(hex.Id))
                    state.Vertices[vId].AdjacentHexIds.Add(hex.Id);
            }

            for (int c = 0; c < 6; c++)
            {
                int a = hex.VertexIds[c];
                int b = hex.VertexIds[(c + 1) % 6];
                var key = a < b ? (a, b) : (b, a);

                if (!edgeByPair.TryGetValue(key, out var edge))
                {
                    edge = new Edge
                    {
                        Id = state.Edges.Count,
                        VertexA = key.Item1,
                        VertexB = key.Item2
                    };
                    state.Edges.Add(edge);
                    edgeByPair[key] = edge;

                    var va = state.Vertices[key.Item1];
                    var vb = state.Vertices[key.Item2];
                    va.AdjacentEdgeIds.Add(edge.Id);
                    vb.AdjacentEdgeIds.Add(edge.Id);
                    va.AdjacentVertexIds.Add(vb.Id);
                    vb.AdjacentVertexIds.Add(va.Id);
                }

                if (!edge.AdjacentHexIds.Contains(hex.Id))
                    edge.AdjacentHexIds.Add(hex.Id);
            }

            state.Hexes.Add(hex);
        }

        // Populate NeighborHexIds from shared edges
        foreach (var e in state.Edges.Where(e => e.AdjacentHexIds.Count == 2))
        {
            int h0 = e.AdjacentHexIds[0];
            int h1 = e.AdjacentHexIds[1];
            if (!state.Hexes[h0].NeighborHexIds.Contains(h1)) state.Hexes[h0].NeighborHexIds.Add(h1);
            if (!state.Hexes[h1].NeighborHexIds.Contains(h0)) state.Hexes[h1].NeighborHexIds.Add(h0);
        }

        PlaceHarbors(state, rng);
    }

    private static List<(int Q, int R)> BuildRingCoords(int cornerPick, bool ccw)
    {
        int outerShift = OuterCornerIndices[cornerPick];
        var coords = new List<(int Q, int R)>(18);
        if (ccw)
        {
            for (int i = 0; i < 12; i++) coords.Add(OuterRing[(outerShift + i) % 12]);
            for (int i = 0; i < 6; i++) coords.Add(MiddleRing[(cornerPick + i) % 6]);
        }
        else
        {
            for (int i = 0; i < 12; i++) coords.Add(OuterRing[(outerShift - i + 12) % 12]);
            for (int i = 0; i < 6; i++) coords.Add(MiddleRing[(cornerPick - i + 6) % 6]);
        }
        return coords;
    }

    private static int Pips(int token) => token switch
    {
        2 or 12 => 1,
        3 or 11 => 2,
        4 or 10 => 3,
        5 or 9 => 4,
        6 or 8 => 5,
        _ => 0
    };

    private static int HexDist((int Q, int R) a, (int Q, int R) b)
    {
        int dq = a.Q - b.Q;
        int dr = a.R - b.R;
        int ds = (-a.Q - a.R) - (-b.Q - b.R);
        return (Math.Abs(dq) + Math.Abs(dr) + Math.Abs(ds)) / 2;
    }

    private static bool IsBalancedRing(List<(int Q, int R)> coords, List<TerrainType> terrains, out double score)
    {
        score = 0;

        // Track per-resource pip sums and hot (6/8) counts
        var pipSum = new Dictionary<TerrainType, int>();
        var hotCount = new Dictionary<TerrainType, int>();
        foreach (var t in ResourceTerrains)
        {
            pipSum[t] = 0;
            hotCount[t] = 0;
        }

        for (int i = 0; i < 18; i++)
        {
            var t = terrains[i];
            int tok = SpiralTokens[i];
            pipSum[t] += Pips(tok);
            if (tok is 6 or 8)
            {
                hotCount[t]++;
                // At most one 6 or 8 per resource
                if (hotCount[t] > 1) return false;
            }
        }

        // Per-resource pip balance
        foreach (var t in ResourceTerrains)
        {
            bool isFourTile = t is TerrainType.Forest or TerrainType.Fields or TerrainType.Pasture;
            int minPips = isFourTile ? 10 : 7;
            int maxPips = isFourTile ? 16 : 13;
            int p = pipSum[t];
            if (p < minPips || p > maxPips) return false;

            int prefMin = isFourTile ? 11 : 8;
            int prefMax = isFourTile ? 15 : 12;
            if (p < prefMin || p > prefMax) score += 10;

            double target = isFourTile ? 12.89 : 9.67;
            double diff = p - target;
            score += diff * diff;
        }

        // Adjacency rules: no adjacent 6/8, no adjacent identical numbers, anti-clumping
        var sameTerrainNeighbors = new int[18];
        for (int i = 0; i < 18; i++)
        {
            for (int j = i + 1; j < 18; j++)
            {
                if (HexDist(coords[i], coords[j]) != 1) continue;

                // No adjacent 6/8
                if ((SpiralTokens[i] is 6 or 8) && (SpiralTokens[j] is 6 or 8))
                    return false;

                // No adjacent identical numbers
                if (SpiralTokens[i] == SpiralTokens[j])
                    return false;

                // Terrain anti-clumping
                if (terrains[i] == terrains[j])
                {
                    if (terrains[i] is TerrainType.Hills or TerrainType.Mountains)
                        return false;

                    sameTerrainNeighbors[i]++;
                    sameTerrainNeighbors[j]++;
                    if (sameTerrainNeighbors[i] >= 2 || sameTerrainNeighbors[j] >= 2)
                        return false;

                    score += 12;
                }
            }
        }

        return true;
    }

    private static TerrainType? HarborToTerrain(HarborType h) => h switch
    {
        HarborType.Lumber => TerrainType.Forest,
        HarborType.Brick => TerrainType.Hills,
        HarborType.Wool => TerrainType.Pasture,
        HarborType.Grain => TerrainType.Fields,
        HarborType.Ore => TerrainType.Mountains,
        _ => null
    };

    private static void PlaceHarbors(GameState state, Random rng)
    {
        var coastalEdges = state.Edges.Where(e => e.AdjacentHexIds.Count == 1).ToList();
        if (coastalEdges.Count == 0) return;

        // Walk coastal perimeter in rotational order
        var ring = new List<Edge>(coastalEdges.Count);
        var used = new HashSet<int>();
        var current = coastalEdges[0];
        ring.Add(current);
        used.Add(current.Id);
        int currVert = current.VertexB;

        while (ring.Count < coastalEdges.Count)
        {
            var next = coastalEdges.FirstOrDefault(e =>
                !used.Contains(e.Id) && (e.VertexA == currVert || e.VertexB == currVert));
            if (next == null) break;
            ring.Add(next);
            used.Add(next.Id);
            currVert = next.VertexA == currVert ? next.VertexB : next.VertexA;
        }

        var dockEdges = new List<Edge>(9);
        int idx = rng.Next(ring.Count);
        for (int i = 0; i < 9; i++)
        {
            dockEdges.Add(ring[idx % ring.Count]);
            idx += HarborEdgeGaps[i];
        }

        var baseHarbors = new List<HarborType>
        {
            HarborType.Any3To1, HarborType.Any3To1, HarborType.Any3To1, HarborType.Any3To1,
            HarborType.Lumber, HarborType.Brick, HarborType.Wool, HarborType.Grain, HarborType.Ore
        };

        List<HarborType> ScoreHarbors(List<HarborType> candidate, out bool hasHotSelfPort, out int score)
        {
            hasHotSelfPort = false;
            score = 0;
            for (int i = 0; i < 9; i++)
            {
                var terrain = HarborToTerrain(candidate[i]);
                if (terrain == null) continue;

                var edge = dockEdges[i];
                var va = state.Vertices[edge.VertexA];
                var vb = state.Vertices[edge.VertexB];
                var touching = va.AdjacentHexIds.Union(vb.AdjacentHexIds).ToList();

                bool touchesHot = touching.Any(hid =>
                    state.Hexes[hid].Terrain == terrain && state.Hexes[hid].NumberToken is 6 or 8);
                bool touchesAny = touching.Any(hid =>
                    state.Hexes[hid].Terrain == terrain);
                bool nearNeighbor = state.Hexes[edge.AdjacentHexIds[0]].NeighborHexIds.Any(nid =>
                    state.Hexes[nid].Terrain == terrain);

                if (touchesHot)
                {
                    hasHotSelfPort = true;
                    score -= 20;
                }
                else if (touchesAny)
                {
                    score += 4;
                }
                else if (nearNeighbor)
                {
                    score += 2;
                }
            }
            return candidate;
        }

        List<HarborType>? bestAssignment = null;
        bool bestHasHot = true;
        int bestScore = int.MinValue;

        void Consider(List<HarborType> candidate)
        {
            ScoreHarbors(candidate, out bool hasHot, out int s);
            if (bestAssignment == null ||
                (!hasHot && bestHasHot) ||
                (hasHot == bestHasHot && s > bestScore))
            {
                bestHasHot = hasHot;
                bestScore = s;
                bestAssignment = [.. candidate];
            }
        }

        // Try 40 random shuffles
        var work = new List<HarborType>(baseHarbors);
        for (int attempt = 0; attempt < 40; attempt++)
        {
            Shuffle(work, rng);
            Consider(work);
        }

        // Guarantee cyclic shifts are checked as well (protects even constant/mocked RNG)
        if (bestHasHot)
        {
            for (int shift = 0; shift < 9; shift++)
            {
                var shifted = new List<HarborType>(9);
                for (int i = 0; i < 9; i++) shifted.Add(baseHarbors[(i + shift) % 9]);
                Consider(shifted);
            }
        }

        var chosen = bestAssignment ?? baseHarbors;
        for (int i = 0; i < chosen.Count; i++)
        {
            var edge = dockEdges[i];
            var va = state.Vertices[edge.VertexA];
            var vb = state.Vertices[edge.VertexB];
            var adjHex = state.Hexes[edge.AdjacentHexIds[0]];

            double mx = (va.X + vb.X) / 2.0;
            double my = (va.Y + vb.Y) / 2.0;
            double dx = mx - adjHex.CenterX;
            double dy = my - adjHex.CenterY;
            double len = Math.Max(0.001, Math.Sqrt(dx * dx + dy * dy));

            var type = chosen[i];
            va.Harbor = type;
            vb.Harbor = type;

            state.Harbors.Add(new Harbor
            {
                Id = i,
                EdgeId = edge.Id,
                VertexA = va.Id,
                VertexB = vb.Id,
                Type = type,
                BadgeX = Math.Round(mx + (dx / len) * HarborOffset, 2),
                BadgeY = Math.Round(my + (dy / len) * HarborOffset, 2)
            });
        }
    }

    public static void Shuffle<T>(List<T> list, Random rng)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
