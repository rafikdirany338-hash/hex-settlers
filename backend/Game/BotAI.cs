namespace HexSettlers.Api.Game;

public static class BotAI
{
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

        // Handle pending bot turn-order rolls
        if (s.Phase == GamePhase.SetupRollOrder)
        {
            foreach (var p in s.Players)
            {
                if (p.IsBot && !s.OrderRolls.ContainsKey(p.Seat))
                    return (p.Seat, new GameActionRequest { Type = "RollForOrder" });
            }
            return null;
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
            GamePhase.RollDice => PickRollOrPreKnight(s, seat, bot.BotDifficulty, rng),
            GamePhase.MoveRobber => new GameActionRequest
            {
                Type = "MoveRobber",
                HexId = PickRobberHex(s, seat, bot.BotDifficulty, rng)
            },
            GamePhase.Steal => new GameActionRequest
            {
                Type = "Steal",
                TargetSeat = PickStealTarget(s, seat, bot.BotDifficulty, rng)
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

    public static GameActionRequest? ChooseFallbackActionForSeat(GameState s, int seat, Random rng)
    {
        if (s.Phase == GamePhase.GameOver) return null;
        if (s.Phase == GamePhase.SetupRollOrder)
        {
            return !s.OrderRolls.ContainsKey(seat)
                ? new GameActionRequest { Type = "RollForOrder" }
                : null;
        }
        if (s.Phase == GamePhase.Discard)
        {
            return s.PendingDiscardSeats.Contains(seat)
                ? BuildDiscardAction(s, seat, rng)
                : null;
        }
        if (s.CurrentSeat != seat) return null;

        return s.Phase switch
        {
            GamePhase.SetupSettlement => new GameActionRequest
            {
                Type = "PlaceSetupSettlement",
                VertexId = IntermediateBotStrategy.PickSetupVertex(s, seat, rng)
            },
            GamePhase.SetupRoad => new GameActionRequest
            {
                Type = "PlaceSetupRoad",
                EdgeId = IntermediateBotStrategy.PickSetupRoad(s, seat, rng)
            },
            GamePhase.RollDice => new GameActionRequest { Type = "RollDice" },
            GamePhase.MoveRobber => new GameActionRequest
            {
                Type = "MoveRobber",
                HexId = IntermediateBotStrategy.PickRobberHex(s, seat, rng)
            },
            GamePhase.Steal => new GameActionRequest
            {
                Type = "Steal",
                TargetSeat = IntermediateBotStrategy.PickStealTarget(s, seat, rng)
            },
            GamePhase.RoadBuilding => new GameActionRequest
            {
                Type = "BuildRoadBuilding",
                EdgeId = IntermediateBotStrategy.PickExpansionRoad(s, seat, rng)
            },
            GamePhase.MainTurn => new GameActionRequest { Type = "EndTurn" },
            _ => null
        };
    }

    private static int PickSetupVertex(GameState s, int seat, BotDifficulty diff, Random rng) => diff switch
    {
        BotDifficulty.Easy => RookieBotStrategy.PickSetupVertex(s, seat, rng),
        BotDifficulty.Hard => ExpertBotStrategy.PickSetupVertex(s, seat, rng),
        _ => IntermediateBotStrategy.PickSetupVertex(s, seat, rng)
    };

    private static int PickSetupRoad(GameState s, int seat, BotDifficulty diff, Random rng) => diff switch
    {
        BotDifficulty.Easy => RookieBotStrategy.PickSetupRoad(s, seat, rng),
        BotDifficulty.Hard => ExpertBotStrategy.PickSetupRoad(s, seat, rng),
        _ => IntermediateBotStrategy.PickSetupRoad(s, seat, rng)
    };

    private static GameActionRequest PickRollOrPreKnight(GameState s, int seat, BotDifficulty diff, Random rng) => diff switch
    {
        BotDifficulty.Easy => RookieBotStrategy.PickRollOrPreKnight(s, seat, rng),
        BotDifficulty.Hard => ExpertBotStrategy.PickRollOrPreKnight(s, seat, rng),
        _ => IntermediateBotStrategy.PickRollOrPreKnight(s, seat, rng)
    };

    private static int PickRobberHex(GameState s, int seat, BotDifficulty diff, Random rng) => diff switch
    {
        BotDifficulty.Easy => RookieBotStrategy.PickRobberHex(s, seat, rng),
        BotDifficulty.Hard => ExpertBotStrategy.PickRobberHex(s, seat, rng),
        _ => IntermediateBotStrategy.PickRobberHex(s, seat, rng)
    };

    private static int PickStealTarget(GameState s, int seat, BotDifficulty diff, Random rng) => diff switch
    {
        BotDifficulty.Easy => RookieBotStrategy.PickStealTarget(s, seat, rng),
        BotDifficulty.Hard => ExpertBotStrategy.PickStealTarget(s, seat, rng),
        _ => IntermediateBotStrategy.PickStealTarget(s, seat, rng)
    };

    private static GameActionRequest BuildDiscardAction(GameState s, int seat, Random rng) => s.Players[seat].BotDifficulty switch
    {
        BotDifficulty.Easy => RookieBotStrategy.BuildDiscardAction(s, seat, rng),
        BotDifficulty.Hard => ExpertBotStrategy.BuildDiscardAction(s, seat, rng),
        _ => IntermediateBotStrategy.BuildDiscardAction(s, seat, rng)
    };

    private static int PickExpansionRoad(GameState s, int seat, BotDifficulty diff, Random rng) => diff switch
    {
        BotDifficulty.Easy => RookieBotStrategy.PickExpansionRoad(s, seat, rng),
        BotDifficulty.Hard => ExpertBotStrategy.PickExpansionRoad(s, seat, rng),
        _ => IntermediateBotStrategy.PickExpansionRoad(s, seat, rng)
    };

    private static GameActionRequest PickMainTurnAction(GameState s, int seat, BotDifficulty diff, Random rng) => diff switch
    {
        BotDifficulty.Easy => RookieBotStrategy.PickMainTurnAction(s, seat, rng),
        BotDifficulty.Hard => ExpertBotStrategy.PickMainTurnAction(s, seat, rng),
        _ => IntermediateBotStrategy.PickMainTurnAction(s, seat, rng)
    };

    private static bool EvaluateTrade(GameState s, int seat, TradeOffer offer, Random rng) => s.Players[seat].BotDifficulty switch
    {
        BotDifficulty.Easy => RookieBotStrategy.EvaluateTrade(s, seat, offer, rng),
        BotDifficulty.Hard => ExpertBotStrategy.EvaluateTrade(s, seat, offer, rng),
        _ => IntermediateBotStrategy.EvaluateTrade(s, seat, offer, rng)
    };
}
