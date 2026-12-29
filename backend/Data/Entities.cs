namespace HexSettlers.Api.Data;

public class User
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public string EmailHash { get; set; } = "";
    public string Username { get; set; } = "";
    public string UsernameHash { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");
    public bool IsGuest { get; set; }
    public int Wins { get; set; }
    public int GamesPlayed { get; set; }
    public int CurrentWinStreak { get; set; }
    public int BestWinStreak { get; set; }
    public int TotalVpEarned { get; set; }
    public int TotalSettlementsBuilt { get; set; }
    public int TotalCitiesBuilt { get; set; }
    public int TotalRoadsBuilt { get; set; }
    public int TotalKnightsPlayed { get; set; }
    public int LongestRoadAwards { get; set; }
    public int LargestArmyAwards { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class PendingRegistration
{
    public int Id { get; set; }
    public string Email { get; set; } = "";
    public string EmailHash { get; set; } = "";
    public string Username { get; set; } = "";
    public string UsernameHash { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string CodeHash { get; set; } = "";
    public DateTime ExpiresAtUtc { get; set; }
    public int Attempts { get; set; }
    public DateTime LastSentAtUtc { get; set; }
}

public class PasswordResetRequest
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string EmailHash { get; set; } = "";
    public string CodeHash { get; set; } = "";
    public DateTime ExpiresAtUtc { get; set; }
    public int Attempts { get; set; }
    public DateTime LastSentAtUtc { get; set; }
}

public enum FriendshipStatus { Pending, Accepted }

public class Friendship
{
    public int Id { get; set; }
    public int RequesterId { get; set; }
    public int AddresseeId { get; set; }
    public FriendshipStatus Status { get; set; } = FriendshipStatus.Pending;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public class MatchRecord
{
    public int Id { get; set; }
    public string GameId { get; set; } = "";
    public int? WinnerUserId { get; set; }
    public string WinnerName { get; set; } = "";
    public int PlayerCount { get; set; }
    public DateTime FinishedAtUtc { get; set; } = DateTime.UtcNow;
}

public class UserMatchEntry
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string GameId { get; set; } = "";
    public bool Won { get; set; }
    public int Placement { get; set; }
    public int VictoryPoints { get; set; }
    public string WinnerName { get; set; } = "";
    public int PlayerCount { get; set; }
    public int TurnCount { get; set; }
    public int SettlementsBuilt { get; set; }
    public int CitiesBuilt { get; set; }
    public int RoadsBuilt { get; set; }
    public int KnightsPlayed { get; set; }
    public bool HadLongestRoad { get; set; }
    public bool HadLargestArmy { get; set; }
    public DateTime FinishedAtUtc { get; set; } = DateTime.UtcNow;
}