namespace HexSettlers.Api.Game;

public enum ResourceType { Lumber, Brick, Wool, Grain, Ore }
public enum TerrainType { Forest, Hills, Pasture, Fields, Mountains, Desert }
public enum HarborType { Any3To1, Lumber, Brick, Wool, Grain, Ore }
public enum DevCardType { Knight, VictoryPoint, RoadBuilding, YearOfPlenty, Monopoly }
public enum BotDifficulty { Easy, Medium, Hard }

public enum GamePhase
{
    SetupRollOrder,
    SetupSettlement,
    SetupRoad,
    RollDice,
    Discard,
    MoveRobber,
    Steal,
    MainTurn,
    RoadBuilding,
    GameOver
}

public record Point2D(double X, double Y);
public record ResourcePayout(int VertexId, int HexId, int Seat, ResourceType Resource, int Amount);
public record OrderRollResult(int Seat, int Die1, int Die2, int Total, int Sequence);

public class HexTile
{
    public int Id { get; set; }
    public int Q { get; set; }
    public int R { get; set; }
    public double CenterX { get; set; }
    public double CenterY { get; set; }
    public TerrainType Terrain { get; set; }
    public int NumberToken { get; set; } // 0 for desert
    public List<Point2D> Polygon { get; set; } = [];
    public List<int> VertexIds { get; set; } = [];
    public List<int> NeighborHexIds { get; set; } = [];
}

public class Vertex
{
    public int Id { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public List<int> AdjacentHexIds { get; set; } = [];
    public List<int> AdjacentVertexIds { get; set; } = [];
    public List<int> AdjacentEdgeIds { get; set; } = [];
    public HarborType? Harbor { get; set; }
    public int? OwnerSeat { get; set; } // 0..3 for players
    public bool IsCity { get; set; }
}

public class Edge
{
    public int Id { get; set; }
    public int VertexA { get; set; }
    public int VertexB { get; set; }
    public List<int> AdjacentHexIds { get; set; } = [];
    public int? OwnerSeat { get; set; } // 0..3 for players
}

public class Harbor
{
    public int Id { get; set; }
    public int EdgeId { get; set; }
    public int VertexA { get; set; }
    public int VertexB { get; set; }
    public HarborType Type { get; set; }
    public double BadgeX { get; set; }
    public double BadgeY { get; set; }
}

public class DevCardInstance
{
    public DevCardType Type { get; set; }
    public int BoughtOnTurn { get; set; }
}

public class PlayerState
{
    public int Seat { get; set; }
    public int? UserId { get; set; }
    public string Name { get; set; } = "";
    public string Color { get; set; } = "";
    public string AvatarId { get; set; } = "captain";
    public bool IsBot { get; set; }
    public BotDifficulty BotDifficulty { get; set; } = BotDifficulty.Medium;

    public Dictionary<ResourceType, int> Hand { get; set; } = new()
    {
        [ResourceType.Lumber] = 0,
        [ResourceType.Brick] = 0,
        [ResourceType.Wool] = 0,
        [ResourceType.Grain] = 0,
        [ResourceType.Ore] = 0
    };

    public List<DevCardInstance> DevCards { get; set; } = [];
    public int PlayedKnights { get; set; }
    public int RemainingRoads { get; set; } = 15;
    public int RemainingSettlements { get; set; } = 5;
    public int RemainingCities { get; set; } = 4;
    public int LongestRoadLength { get; set; }

    public int TotalCards => Hand.Values.Sum();
}

public class TradeOffer
{
    public int Id { get; set; }
    public int FromSeat { get; set; }
    public Dictionary<ResourceType, int> Give { get; set; } = new();
    public Dictionary<ResourceType, int> Want { get; set; } = new();
    public Dictionary<int, bool?> Responses { get; set; } = new(); // null=pending, true=accept, false=reject
}

public class GameActionEvent
{
    public int Sequence { get; set; }
    public int Seat { get; set; }
    public string PlayerName { get; set; } = "";
    public string PlayerColor { get; set; } = "";
    public string Kind { get; set; } = "";
    public string Summary { get; set; } = "";
    public int? VertexId { get; set; }
    public int? EdgeId { get; set; }
    public int? HexId { get; set; }
    public int VpDelta { get; set; }
}

public class GameState
{
    public string GameId { get; set; } = "";
    public List<HexTile> Hexes { get; set; } = [];
    public List<Vertex> Vertices { get; set; } = [];
    public List<Edge> Edges { get; set; } = [];
    public List<Harbor> Harbors { get; set; } = [];
    public List<PlayerState> Players { get; set; } = [];

    public Dictionary<ResourceType, int> Bank { get; set; } = new()
    {
        [ResourceType.Lumber] = 19,
        [ResourceType.Brick] = 19,
        [ResourceType.Wool] = 19,
        [ResourceType.Grain] = 19,
        [ResourceType.Ore] = 19
    };

    public List<DevCardType> DevDeck { get; set; } = [];
    public int RobberHexId { get; set; }
    public GamePhase Phase { get; set; } = GamePhase.SetupSettlement;
    public GamePhase PhaseAfterRobber { get; set; } = GamePhase.MainTurn;
    public GamePhase PhaseAfterRoadBuilding { get; set; } = GamePhase.MainTurn;

    public int SetupStep { get; set; }
    public int CurrentSeat { get; set; }
    public int TurnNumber { get; set; } = 1;
    public int LastDie1 { get; set; }
    public int LastDie2 { get; set; }
    public int RollSequence { get; set; }
    public List<ResourcePayout> LastPayouts { get; set; } = [];

    public bool PlayedDevCardThisTurn { get; set; }
    public int FreeRoadsRemaining { get; set; }

    public List<int> PendingDiscardSeats { get; set; } = [];
    public List<int> StealCandidateSeats { get; set; } = [];
    public Dictionary<int, OrderRollResult> OrderRolls { get; set; } = new();
    public int OrderRollCounter { get; set; }
    public int? LongestRoadSeat { get; set; }
    public int? LargestArmySeat { get; set; }
    public int? WinnerSeat { get; set; }

    public int NextTradeOfferId { get; set; } = 1;
    public List<TradeOffer> ActiveTrades { get; set; } = [];
    public int ActionSequence { get; set; }
    public GameActionEvent? LastAction { get; set; }
    public DateTime? TurnDeadlineUtc { get; set; }
    public bool BotProposedTradeThisTurn { get; set; }
    public List<string> Logs { get; set; } = [];

    public void AddLog(string msg)
    {
        Logs.Add($"[T{TurnNumber}] {msg}");
        if (Logs.Count > 120) Logs.RemoveAt(0);
    }
}

public class GameActionRequest
{
    public string Type { get; set; } = "";
    public int? VertexId { get; set; }
    public int? EdgeId { get; set; }
    public int? HexId { get; set; }
    public int? TargetSeat { get; set; }
    public Dictionary<ResourceType, int>? Resources { get; set; }
    public Dictionary<ResourceType, int>? Give { get; set; }
    public Dictionary<ResourceType, int>? Want { get; set; }
    public ResourceType? GiveResource { get; set; }
    public ResourceType? ReceiveResource { get; set; }
    public ResourceType? Resource1 { get; set; }
    public ResourceType? Resource2 { get; set; }
    public DevCardType? DevCard { get; set; }
    public int? OfferId { get; set; }
    public bool? Accept { get; set; }
}

public class ClientPlayerView
{
    public int Seat { get; set; }
    public int? UserId { get; set; }
    public string Name { get; set; } = "";
    public string Color { get; set; } = "";
    public string AvatarId { get; set; } = "captain";
    public bool IsBot { get; set; }
    public BotDifficulty BotDifficulty { get; set; }
    public bool IsMe { get; set; }
    public int ResourceCount { get; set; }
    public Dictionary<ResourceType, int>? Hand { get; set; }
    public int DevCardCount { get; set; }
    public List<DevCardInstance>? DevCards { get; set; }
    public int PlayedKnights { get; set; }
    public int RemainingRoads { get; set; }
    public int RemainingSettlements { get; set; }
    public int RemainingCities { get; set; }
    public int LongestRoadLength { get; set; }
    public int PublicVp { get; set; }
    public int? PrivateVp { get; set; }
    public int SettlementCount { get; set; }
    public int CityCount { get; set; }
    public int? VpCardCount { get; set; }
    public Dictionary<ResourceType, int>? BestPortRates { get; set; }
}

public class ClientGameView
{
    public string GameId { get; set; } = "";
    public int MySeat { get; set; }
    public List<HexTile> Hexes { get; set; } = [];
    public List<Vertex> Vertices { get; set; } = [];
    public List<Edge> Edges { get; set; } = [];
    public List<Harbor> Harbors { get; set; } = [];
    public List<ClientPlayerView> Players { get; set; } = [];
    public Dictionary<ResourceType, int> Bank { get; set; } = new();
    public int DevDeckCount { get; set; }
    public int RobberHexId { get; set; }
    public GamePhase Phase { get; set; }
    public int CurrentSeat { get; set; }
    public int TurnNumber { get; set; }
    public int LastDie1 { get; set; }
    public int LastDie2 { get; set; }
    public int RollSequence { get; set; }
    public List<ResourcePayout> LastPayouts { get; set; } = [];
    public bool PlayedDevCardThisTurn { get; set; }
    public int FreeRoadsRemaining { get; set; }
    public List<int> PendingDiscardSeats { get; set; } = [];
    public List<int> StealCandidateSeats { get; set; } = [];
    public List<OrderRollResult> OrderRolls { get; set; } = [];
    public int? LongestRoadSeat { get; set; }
    public int? LargestArmySeat { get; set; }
    public int? WinnerSeat { get; set; }
    public List<TradeOffer> ActiveTrades { get; set; } = [];
    public GameActionEvent? LastAction { get; set; }
    public DateTime? TurnDeadlineUtc { get; set; }
    public List<string> Logs { get; set; } = [];
    public List<int> ValidVertexIds { get; set; } = [];
    public List<int> ValidEdgeIds { get; set; } = [];
    public List<int> ValidCityVertexIds { get; set; } = [];
    public List<int> ValidRobberHexIds { get; set; } = [];
}

public record ActionResult(bool Ok, string? Error = null);