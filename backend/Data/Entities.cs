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
    public int Wins { get; set; }
    public int GamesPlayed { get; set; }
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