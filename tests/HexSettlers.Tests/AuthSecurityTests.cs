using System.Text.Json;
using System.Text.Json.Serialization;
using HexSettlers.Api.Data;
using HexSettlers.Api.Game;
using HexSettlers.Api.Hubs;
using HexSettlers.Api.Services;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace HexSettlers.Tests;

public class AuthSecurityTests
{
    private sealed class StubHostEnvironment(string environmentName) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = environmentName;
        public string ApplicationName { get; set; } = "HexSettlers.Api";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static PiiCryptoService CreateCrypto(Dictionary<string, string?>? overrides = null, string? env = null)
    {
        var values = overrides ?? new Dictionary<string, string?>
        {
            ["Security:EncryptionKey"] = "A_STRONG_TEST_ENCRYPTION_KEY_AT_LEAST_32_CHARS_LONG!",
            ["Jwt:Key"] = "A_STRONG_TEST_JWT_KEY_THAT_IS_AT_LEAST_32_CHARS_LONG!"
        };
        var cfg = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        return new PiiCryptoService(cfg, new StubHostEnvironment(env ?? Environments.Production), NullLogger<PiiCryptoService>.Instance);
    }

    [Fact]
    public void EncryptDecrypt_RoundTripsWithUniqueNoncesAndPrefix()
    {
        var crypto = CreateCrypto();
        const string email = "player@example.com";

        var enc1 = crypto.Encrypt(email);
        var enc2 = crypto.Encrypt(email);

        Assert.StartsWith("enc:v1:", enc1, StringComparison.Ordinal);
        Assert.StartsWith("enc:v1:", enc2, StringComparison.Ordinal);
        Assert.NotEqual(enc1, enc2);
        Assert.DoesNotContain(email, enc1, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(email, crypto.Decrypt(enc1));
        Assert.Equal(email, crypto.Decrypt(enc2));
        Assert.Equal(enc1, crypto.Encrypt(enc1)); // Idempotent if already encrypted
    }

    [Fact]
    public void Decrypt_LegacyPlaintext_PassesThroughGracefully()
    {
        var crypto = CreateCrypto();
        Assert.Equal("legacy@example.com", crypto.Decrypt("legacy@example.com"));
        Assert.Equal("", crypto.Decrypt(""));
        Assert.Equal("", crypto.Encrypt(""));
    }

    [Fact]
    public void BlindIndexes_AreDeterministicAndCaseInsensitive_AndDistinctPerField()
    {
        var crypto = CreateCrypto();

        var e1 = crypto.ComputeEmailHash("Player@Example.com");
        var e2 = crypto.ComputeEmailHash("  player@example.com ");
        var u1 = crypto.ComputeUsernameHash("SettlerOne");
        var u2 = crypto.ComputeUsernameHash(" settlerone ");
        var sameAsEmail = crypto.ComputeUsernameHash("player@example.com");

        Assert.Equal(e1, e2);
        Assert.Equal(u1, u2);
        Assert.NotEqual(e1, sameAsEmail);
    }

    [Fact]
    public void HashOtp_IsScopeBoundAndDeterministic()
    {
        var crypto = CreateCrypto();
        var verifyHashA = crypto.HashOtp("123456", "verify:userA");
        var verifyHashB = crypto.HashOtp("123456", "verify:userB");
        var resetHashA = crypto.HashOtp("123456", "reset:userA");

        Assert.Equal(verifyHashA, crypto.HashOtp(" 123456 ", "verify:userA"));
        Assert.NotEqual(verifyHashA, verifyHashB);
        Assert.NotEqual(verifyHashA, resetHashA);
    }

    [Fact]
    public void Constructor_RejectsWeakOrPlaceholderKeyInProduction()
    {
        Assert.Throws<InvalidOperationException>(() => CreateCrypto(new()
        {
            ["Security:EncryptionKey"] = "too-short"
        }, Environments.Production));

        Assert.Throws<InvalidOperationException>(() => CreateCrypto(new()
        {
            ["Security:EncryptionKey"] = "DEV_ONLY_PLACEHOLDER_KEY_THAT_IS_OVER_32_CHARS!"
        }, Environments.Production));
    }

    [Fact]
    public async Task DatabaseSchemaMigrator_UpgradesLegacySqliteDbAndIsIdempotent()
    {
        await using var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();

        // Simulate legacy database schema before EmailHash, UsernameHash, SecurityStamp & PasswordResetRequests
        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                CREATE TABLE "Users" (
                    "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                    "Email" TEXT NOT NULL,
                    "Username" TEXT NOT NULL,
                    "PasswordHash" TEXT NOT NULL,
                    "Wins" INTEGER NOT NULL,
                    "GamesPlayed" INTEGER NOT NULL,
                    "CreatedAtUtc" TEXT NOT NULL
                );
                CREATE UNIQUE INDEX "IX_Users_Email" ON "Users" ("Email");
                CREATE UNIQUE INDEX "IX_Users_Username" ON "Users" ("Username");

                CREATE TABLE "PendingRegistrations" (
                    "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                    "Email" TEXT NOT NULL,
                    "Username" TEXT NOT NULL,
                    "PasswordHash" TEXT NOT NULL,
                    "CodeHash" TEXT NOT NULL,
                    "ExpiresAtUtc" TEXT NOT NULL,
                    "Attempts" INTEGER NOT NULL,
                    "LastSentAtUtc" TEXT NOT NULL
                );
                CREATE UNIQUE INDEX "IX_PendingRegistrations_Email" ON "PendingRegistrations" ("Email");
                CREATE UNIQUE INDEX "IX_PendingRegistrations_Username" ON "PendingRegistrations" ("Username");

                CREATE TABLE "Friendships" (
                    "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                    "RequesterId" INTEGER NOT NULL,
                    "AddresseeId" INTEGER NOT NULL,
                    "Status" INTEGER NOT NULL,
                    "CreatedAtUtc" TEXT NOT NULL
                );

                CREATE TABLE "MatchRecords" (
                    "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                    "GameId" TEXT NOT NULL,
                    "WinnerUserId" INTEGER NULL,
                    "WinnerName" TEXT NOT NULL,
                    "PlayerCount" INTEGER NOT NULL,
                    "FinishedAtUtc" TEXT NOT NULL
                );

                INSERT INTO "Users" ("Email", "Username", "PasswordHash", "Wins", "GamesPlayed", "CreatedAtUtc")
                VALUES ('alice@example.com', 'Alice', 'bcrypt-hash-placeholder', 3, 5, '2026-01-01T00:00:00Z');

                INSERT INTO "PendingRegistrations" ("Email", "Username", "PasswordHash", "CodeHash", "ExpiresAtUtc", "Attempts", "LastSentAtUtc")
                VALUES ('bob@example.com', 'Bob', 'bcrypt-hash-2', 'code-hash', '2027-01-01T00:00:00Z', 0, '2026-01-01T00:00:00Z');

                INSERT INTO "MatchRecords" ("GameId", "WinnerUserId", "WinnerName", "PlayerCount", "FinishedAtUtc")
                VALUES ('game-1', 1, 'Alice', 4, '2026-01-02T00:00:00Z');
                """;
            await cmd.ExecuteNonQueryAsync();
        }

        var opts = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var crypto = CreateCrypto();

        await using (var db = new AppDbContext(opts))
        {
            await DatabaseSchemaMigrator.EnsureSchemaAndMigrateAsync(db, crypto, NullLogger.Instance);
            // Second pass must be completely idempotent
            await DatabaseSchemaMigrator.EnsureSchemaAndMigrateAsync(db, crypto, NullLogger.Instance);

            var user = await db.Users.SingleAsync();
            Assert.StartsWith("enc:v1:", user.Email, StringComparison.Ordinal);
            Assert.StartsWith("enc:v1:", user.Username, StringComparison.Ordinal);
            Assert.DoesNotContain("alice@example.com", user.Email, StringComparison.OrdinalIgnoreCase);
            Assert.Equal("alice@example.com", crypto.Decrypt(user.Email));
            Assert.Equal("Alice", crypto.Decrypt(user.Username));
            Assert.Equal(crypto.ComputeEmailHash("alice@example.com"), user.EmailHash);
            Assert.Equal(crypto.ComputeUsernameHash("Alice"), user.UsernameHash);
            Assert.False(string.IsNullOrWhiteSpace(user.SecurityStamp));
            Assert.False(user.IsGuest);

            var pending = await db.PendingRegistrations.SingleAsync();
            Assert.StartsWith("enc:v1:", pending.Email, StringComparison.Ordinal);
            Assert.Equal("bob@example.com", crypto.Decrypt(pending.Email));
            Assert.Equal(crypto.ComputeEmailHash("bob@example.com"), pending.EmailHash);

            var match = await db.MatchRecords.SingleAsync();
            Assert.StartsWith("enc:v1:", match.WinnerName, StringComparison.Ordinal);
            Assert.Equal("Alice", crypto.Decrypt(match.WinnerName));

            // PasswordResetRequests table exists and supports CRUD
            db.PasswordResetRequests.Add(new PasswordResetRequest
            {
                UserId = user.Id,
                EmailHash = user.EmailHash,
                CodeHash = crypto.HashOtp("999111", $"reset:{user.Id}"),
                ExpiresAtUtc = DateTime.UtcNow.AddMinutes(10),
                LastSentAtUtc = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
            Assert.Equal(1, await db.PasswordResetRequests.CountAsync());

            // New Users career columns and UserMatchEntries table exist and support CRUD
            user.CurrentWinStreak = 2;
            user.BestWinStreak = 3;
            user.TotalVpEarned = 28;
            user.TotalSettlementsBuilt = 9;
            user.TotalCitiesBuilt = 4;
            user.TotalRoadsBuilt = 21;
            user.TotalKnightsPlayed = 5;
            user.LongestRoadAwards = 1;
            user.LargestArmyAwards = 1;

            db.UserMatchEntries.Add(new UserMatchEntry
            {
                UserId = user.Id,
                GameId = "game-profile-test",
                Won = true,
                Placement = 1,
                VictoryPoints = 10,
                WinnerName = crypto.Encrypt("Alice"),
                PlayerCount = 4,
                TurnCount = 19,
                SettlementsBuilt = 3,
                CitiesBuilt = 2,
                RoadsBuilt = 8,
                KnightsPlayed = 3,
                HadLongestRoad = true,
                HadLargestArmy = true
            });
            await db.SaveChangesAsync();

            var entry = await db.UserMatchEntries.SingleAsync();
            Assert.True(entry.Won);
            Assert.Equal(10, entry.VictoryPoints);
            Assert.Equal("Alice", crypto.Decrypt(entry.WinnerName));
        }
    }

    [Fact]
    public void OfferTrade_SignalRStringEnumJson_DeserializesAndAppliesCleanly()
    {
        var opts = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        opts.Converters.Add(new JsonStringEnumConverter());

        const string json = """{"type":"OfferTrade","give":{"Lumber":1},"want":{"Ore":1}}""";
        var req = JsonSerializer.Deserialize<GameActionRequest>(json, opts);

        Assert.NotNull(req);
        Assert.Equal("OfferTrade", req!.Type);
        Assert.Equal(1, req.Give![ResourceType.Lumber]);
        Assert.Equal(1, req.Want![ResourceType.Ore]);

        var rng = new Random(42);
        var state = CatanEngine.CreateGame("trade-json-test",
        [
            (1, "Player", false, BotDifficulty.Medium),
            (null, "Bot", true, BotDifficulty.Medium)
        ], rng);
        state.Phase = GamePhase.MainTurn;
        state.CurrentSeat = 0;
        state.Players[0].Hand[ResourceType.Lumber] = 2;
        state.Players[1].Hand[ResourceType.Ore] = 2;

        var result = CatanEngine.ApplyAction(state, 0, req, rng);
        Assert.True(result.Ok);
        Assert.Single(state.ActiveTrades);
    }

    [Fact]
    public async Task SecurityStampCache_CachesAndInvalidatesImmediately()
    {
        await using var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();
        var opts = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var crypto = CreateCrypto();
        await using var db = new AppDbContext(opts);
        await db.Database.EnsureCreatedAsync();

        var user = new User
        {
            Email = crypto.Encrypt("stamp@example.com"),
            EmailHash = crypto.ComputeEmailHash("stamp@example.com"),
            Username = crypto.Encrypt("StampUser"),
            UsernameHash = crypto.ComputeUsernameHash("StampUser"),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("StrongPass1!", 4),
            SecurityStamp = "stamp-v1"
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        var cache = new SecurityStampCache();
        Assert.Equal("stamp-v1", await cache.GetCurrentStampAsync(user.Id, db));

        // Update DB directly — cache still returns v1 until invalidated or set
        user.SecurityStamp = "stamp-v2";
        await db.SaveChangesAsync();
        Assert.Equal("stamp-v1", await cache.GetCurrentStampAsync(user.Id, db));

        cache.Invalidate(user.Id);
        Assert.Equal("stamp-v2", await cache.GetCurrentStampAsync(user.Id, db));
    }

    [Fact]
    public void GameManager_CreateLobby_CapsLengthAndStripsControlChars()
    {
        var gm = new GameManager(null!, null!, CreateCrypto(), NullLogger<GameManager>.Instance);
        var rawName = "My\u0007\nLobby " + new string('A', 100);
        var (ok, err, room, _, _) = gm.CreateLobby(101, "HostUser", 4, false, rawName);

        Assert.True(ok, err);
        Assert.NotNull(room);
        Assert.True(room!.Name.Length <= 40);
        Assert.DoesNotContain('\n', room.Name);
        Assert.DoesNotContain('\u0007', room.Name);
    }

    [Fact]
    public void GameManager_CheckUserRateLimit_EnforcesWindowCap()
    {
        var gm = new GameManager(null!, null!, CreateCrypto(), NullLogger<GameManager>.Instance);
        Assert.True(gm.CheckUserRateLimit(7, "chat", 2, TimeSpan.FromSeconds(30)));
        Assert.True(gm.CheckUserRateLimit(7, "chat", 2, TimeSpan.FromSeconds(30)));
        Assert.False(gm.CheckUserRateLimit(7, "chat", 2, TimeSpan.FromSeconds(30)));
        // Separate user/bucket is unaffected
        Assert.True(gm.CheckUserRateLimit(8, "chat", 2, TimeSpan.FromSeconds(30)));
        Assert.True(gm.CheckUserRateLimit(7, "invite", 2, TimeSpan.FromSeconds(30)));
    }

    [Fact]
    public void GameManager_RevokeStaleSessions_AbortsOnlyMismatchedStamps()
    {
        var gm = new GameManager(null!, null!, CreateCrypto(), NullLogger<GameManager>.Instance);
        bool oldAborted = false;
        bool freshAborted = false;

        gm.TrackConnection(42, "conn-old", "old-stamp", () => oldAborted = true);
        gm.TrackConnection(42, "conn-fresh", "new-stamp", () => freshAborted = true);

        gm.RevokeStaleSessions(42, "new-stamp");

        Assert.True(oldAborted);
        Assert.False(freshAborted);
        Assert.True(gm.IsOnline(42));
    }

    [Fact]
    public void GameManager_IsUserInLobby_ChecksActualMembership()
    {
        var gm = new GameManager(null!, null!, CreateCrypto(), NullLogger<GameManager>.Instance);
        var (ok, _, room, _, _) = gm.CreateLobby(10, "Alice", 4, true, "Private Table");
        Assert.True(ok);
        Assert.NotNull(room);

        Assert.True(gm.IsUserInLobby(room!.LobbyId, 10, out _));
        Assert.False(gm.IsUserInLobby(room.LobbyId, 99, out _));
    }

    [Fact]
    public void GameManager_EnsurePartyForUser_CreatesPrivate4PAndReuses()
    {
        var gm = new GameManager(null!, null!, CreateCrypto(), NullLogger<GameManager>.Instance);
        var (ok1, err1, party, created1) = gm.EnsurePartyForUser(21, "Captain");
        Assert.True(ok1, err1);
        Assert.True(created1);
        Assert.NotNull(party);
        Assert.True(party!.IsPrivate);
        Assert.Equal(4, party.MaxPlayers);

        var (ok2, _, reused, created2) = gm.EnsurePartyForUser(21, "Captain");
        Assert.True(ok2);
        Assert.False(created2);
        Assert.Equal(party.LobbyId, reused!.LobbyId);
    }

    [Fact]
    public void GameManager_PendingInvites_RecordCancelAndClearOnJoin()
    {
        var gm = new GameManager(null!, null!, CreateCrypto(), NullLogger<GameManager>.Instance);
        var (_, _, party, _) = gm.EnsurePartyForUser(30, "Host");

        var (recOk, _, recRoom) = gm.RecordPendingInvite(party!.LobbyId, 31, "Friend");
        Assert.True(recOk);
        Assert.Single(recRoom!.PendingInvites);

        // Non-host cannot cancel invite
        var (nonHostOk, _) = gm.CancelPendingInvite(party.LobbyId, 99, 31);
        Assert.False(nonHostOk);

        // Joining clears pending invite automatically
        var (joinOk, _, joined, _, _) = gm.JoinLobby(party.LobbyId, 31, "Friend");
        Assert.True(joinOk);
        Assert.Empty(joined!.PendingInvites);
        Assert.Equal(2, joined.Slots.Count);

        // Host can cancel pending invite
        gm.RecordPendingInvite(party.LobbyId, 32, "Friend2");
        var (hostCancelOk, afterCancel) = gm.CancelPendingInvite(party.LobbyId, 30, 32);
        Assert.True(hostCancelOk);
        Assert.Empty(afterCancel!.PendingInvites);
    }

    [Fact]
    public void GameManager_UpdateLobbySettings_EnforcesHostAndPlayerCountFloor()
    {
        var gm = new GameManager(null!, null!, CreateCrypto(), NullLogger<GameManager>.Instance);
        var (_, _, party, _) = gm.EnsurePartyForUser(40, "Leader");
        gm.JoinLobby(party!.LobbyId, 41, "Mate1");
        gm.JoinLobby(party.LobbyId, 42, "Mate2");

        var (badOk, _, _) = gm.UpdateLobbySettings(party.LobbyId, 41, 4, false, "Hijacked");
        Assert.False(badOk);

        // Cannot shrink below 3 seated players
        var (ok, err, updated) = gm.UpdateLobbySettings(party.LobbyId, 40, 2, false, "Public Island");
        Assert.True(ok, err);
        Assert.False(updated!.IsPrivate);
        Assert.Equal(3, updated.MaxPlayers);
        Assert.Equal("Public Island", updated.Name);
    }

    [Fact]
    public void GameManager_Avatars_AreUniquePerPartyAndEnforcedOnChange()
    {
        var gm = new GameManager(null!, null!, CreateCrypto(), NullLogger<GameManager>.Instance);
        var (_, _, party, _) = gm.EnsurePartyForUser(50, "P1");
        gm.JoinLobby(party!.LobbyId, 51, "P2");
        gm.JoinLobby(party.LobbyId, 52, "P3");
        var (_, _, full, _, _) = gm.JoinLobby(party.LobbyId, 53, "P4");

        // All 4 human players automatically receive distinct characters
        var avatars = full!.Slots.Select(s => s.AvatarId).ToList();
        Assert.Equal(4, avatars.Distinct().Count());

        // P2 cannot pick P1's avatar
        var p1Avatar = full.Slots[0].AvatarId;
        var (badOk, _, _) = gm.SetUserAvatar(51, p1Avatar);
        Assert.False(badOk);

        // P2 can switch to an unused avatar after P3 leaves
        var p3Avatar = full.Slots[2].AvatarId;
        gm.LeaveLobby(party.LobbyId, 52);
        var (ok, err, updated) = gm.SetUserAvatar(51, p3Avatar);
        Assert.True(ok, err);
        Assert.Equal(p3Avatar, updated!.Slots.First(s => s.UserId == 51).AvatarId);
    }

    [Fact]
    public async Task GameManager_CustomizedAvatarSpec_ValidatesPersistsAndEnforcesBaseUniqueness()
    {
        var gm = new GameManager(new NoOpHubContext(), null!, CreateCrypto(), NullLogger<GameManager>.Instance);

        // Reject invalid tokens, extra parts, oversized strings, and XSS payloads
        Assert.False(GameManager.TryNormalizeAvatarId("captain:plastic:seat:default:default:auto", out _, out _));
        Assert.False(GameManager.TryNormalizeAvatarId("captain:wood:cobalt:crown:lantern:warm:extra", out _, out _));
        Assert.False(GameManager.TryNormalizeAvatarId("captain:wood:cobalt", out _, out _));
        Assert.False(GameManager.TryNormalizeAvatarId("<script>alert(1)</script>", out _, out _));
        Assert.False(GameManager.TryNormalizeAvatarId(new string('a', 65), out _, out _));

        // All-default 6-part spec normalizes to plain base ID
        Assert.True(GameManager.TryNormalizeAvatarId("merchant:painted:seat:default:default:auto", out var defNorm, out var defBase));
        Assert.Equal("merchant", defNorm);
        Assert.Equal("merchant", defBase);

        // Valid custom spec persists in party & quick solo game
        const string p1Custom = "captain:bronze:crimson:tricorn:banner:auto";
        const string p2Preferred = "captain:wood:cobalt:crown:lantern:warm";

        var (s1, _, _) = gm.SetUserAvatar(60, "captain");
        Assert.True(s1);
        var (_, _, party, _) = gm.EnsurePartyForUser(60, "Host");

        // P1 can customize their own already-selected base archetype
        var (custOk, custErr, custRoom) = gm.SetUserAvatar(60, p1Custom);
        Assert.True(custOk, custErr);
        Assert.Equal(p1Custom, custRoom!.Slots.First(s => s.UserId == 60).AvatarId);

        // P2 joins preferring captain with custom suffix -> gets next free base AND keeps custom suffix
        var (s2, _, _) = gm.SetUserAvatar(61, p2Preferred);
        Assert.True(s2);
        var (_, _, joined, _, _) = gm.JoinLobby(party!.LobbyId, 61, "GuestP2");
        var p2Slot = joined!.Slots.First(s => s.UserId == 61);
        Assert.NotEqual("captain", GameManager.GetBaseAvatar(p2Slot.AvatarId));
        Assert.EndsWith(":wood:cobalt:crown:lantern:warm", p2Slot.AvatarId);

        // P2 cannot switch to P1's base archetype even with different customization
        var (stealOk, _, _) = gm.SetUserAvatar(61, "captain:ivory:emerald:crown:staff:fair");
        Assert.False(stealOk);

        // Quick solo game preserves full custom spec on human player
        var (soloSetOk, _, _) = gm.SetUserAvatar(62, p2Preferred);
        Assert.True(soloSetOk);
        var (launchOk, launchErr, gameId, _, _) = await gm.LaunchQuickSoloBotGameAsync(62, "SoloCustom");
        Assert.True(launchOk, launchErr);
        try
        {
            Assert.True(gm.Games.TryGetValue(gameId!, out var session));
            var human = Assert.Single(session!.State.Players, p => !p.IsBot);
            Assert.Equal(p2Preferred, human.AvatarId);
        }
        finally
        {
            await gm.LeaveActiveGameAsync(gameId!, 62);
        }
    }

    [Fact]
    public async Task GameManager_HairColorAvatarSpec_ValidatesNormalizesAndPersists()
    {
        var gm = new GameManager(new NoOpHubContext(), null!, CreateCrypto(), NullLogger<GameManager>.Instance);

        // Reject invalid hair color token, 8-part spec, and oversized (>80 char) strings
        Assert.False(GameManager.TryNormalizeAvatarId("navigator:painted:cobalt:crown:lantern:warm:neonpink", out _, out _));
        Assert.False(GameManager.TryNormalizeAvatarId("navigator:painted:cobalt:crown:lantern:warm:golden:extra", out _, out _));
        Assert.False(GameManager.TryNormalizeAvatarId(new string('a', 81), out _, out _));

        // 7-part spec with hair=auto normalizes cleanly to 6-part (or plain base if all default)
        Assert.True(GameManager.TryNormalizeAvatarId("navigator:painted:cobalt:crown:lantern:warm:auto", out var autoNorm6, out var autoBase6));
        Assert.Equal("navigator:painted:cobalt:crown:lantern:warm", autoNorm6);
        Assert.Equal("navigator", autoBase6);

        Assert.True(GameManager.TryNormalizeAvatarId("artisan:painted:seat:default:default:auto:auto", out var autoNormBase, out var autoBaseOnly));
        Assert.Equal("artisan", autoNormBase);
        Assert.Equal("artisan", autoBaseOnly);

        // 7-part spec with non-default hair persists in SetUserAvatar, preserves suffix on base collision, and persists in quick solo game
        const string hairSpec = "navigator:painted:cobalt:crown:lantern:warm:golden";
        Assert.True(GameManager.TryNormalizeAvatarId(hairSpec, out var hairNorm, out var hairBase));
        Assert.Equal(hairSpec, hairNorm);
        Assert.Equal("navigator", hairBase);

        var (hostSetOk, _, _) = gm.SetUserAvatar(80, "navigator");
        Assert.True(hostSetOk);
        var (_, _, party, _) = gm.EnsurePartyForUser(80, "HostNav");

        var (p1CustOk, p1CustErr, p1CustRoom) = gm.SetUserAvatar(80, hairSpec);
        Assert.True(p1CustOk, p1CustErr);
        Assert.Equal(hairSpec, p1CustRoom!.Slots.First(s => s.UserId == 80).AvatarId);

        // P2 joins preferring navigator with golden hair -> gets different base AND keeps full custom+hair suffix
        var (p2SetOk, _, _) = gm.SetUserAvatar(81, hairSpec);
        Assert.True(p2SetOk);
        var (_, _, joined, _, _) = gm.JoinLobby(party!.LobbyId, 81, "GuestHair");
        var p2Slot = joined!.Slots.First(s => s.UserId == 81);
        Assert.NotEqual("navigator", GameManager.GetBaseAvatar(p2Slot.AvatarId));
        Assert.EndsWith(":painted:cobalt:crown:lantern:warm:golden", p2Slot.AvatarId);

        // Quick solo game preserves full 7-part hair color spec on human player
        var (soloSetOk, _, _) = gm.SetUserAvatar(82, hairSpec);
        Assert.True(soloSetOk);
        var (launchOk, launchErr, gameId, _, _) = await gm.LaunchQuickSoloBotGameAsync(82, "SoloHair");
        Assert.True(launchOk, launchErr);
        try
        {
            Assert.True(gm.Games.TryGetValue(gameId!, out var session));
            var human = Assert.Single(session!.State.Players, p => !p.IsBot);
            Assert.Equal(hairSpec, human.AvatarId);
        }
        finally
        {
            await gm.LeaveActiveGameAsync(gameId!, 82);
        }
    }

    [Fact]
    public void LoginThrottleService_AllowsFourAttempts_LocksOutOnFifth_AndClearsCleanly()
    {
        var now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        var throttle = new LoginThrottleService(() => now);
        const string key = "account-hash-1";

        Assert.False(throttle.IsLockedOut(key, out var initialRetry));
        Assert.Equal(0, initialRetry);

        // Attempts 1..4 decrement remaining count and stay unlocked
        Assert.Equal(4, throttle.RecordFailure(key));
        Assert.False(throttle.IsLockedOut(key, out _));

        Assert.Equal(3, throttle.RecordFailure(key));
        Assert.False(throttle.IsLockedOut(key, out _));

        Assert.Equal(2, throttle.RecordFailure(key));
        Assert.False(throttle.IsLockedOut(key, out _));

        Assert.Equal(1, throttle.RecordFailure(key));
        Assert.False(throttle.IsLockedOut(key, out _));

        // 5th attempt hits max and locks out for the 15-minute window
        Assert.Equal(0, throttle.RecordFailure(key));
        Assert.True(throttle.IsLockedOut(key, out var retryAfter));
        Assert.Equal(900, retryAfter);

        // Unrelated account key stays unlocked
        Assert.False(throttle.IsLockedOut("other-account", out _));

        // Sliding window unlocks once oldest failure ages past 15 minutes
        now = now.AddMinutes(15);
        Assert.False(throttle.IsLockedOut(key, out _));

        // Re-lock and confirm Clear resets immediately
        for (int i = 0; i < LoginThrottleService.MaxFailedAttempts; i++)
            throttle.RecordFailure(key);
        Assert.True(throttle.IsLockedOut(key, out _));

        throttle.Clear(key);
        Assert.False(throttle.IsLockedOut(key, out var clearedRetry));
        Assert.Equal(0, clearedRetry);
    }

    [Fact]
    public async Task DatabaseSchemaMigrator_AddsIsGuestColumnOnLegacySqliteDb()
    {
        await using var conn = new SqliteConnection("Data Source=:memory:");
        await conn.OpenAsync();

        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = """
                CREATE TABLE "Users" (
                    "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                    "Email" TEXT NOT NULL,
                    "Username" TEXT NOT NULL,
                    "PasswordHash" TEXT NOT NULL,
                    "Wins" INTEGER NOT NULL,
                    "GamesPlayed" INTEGER NOT NULL,
                    "CreatedAtUtc" TEXT NOT NULL
                );
                CREATE TABLE "PendingRegistrations" (
                    "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                    "Email" TEXT NOT NULL,
                    "Username" TEXT NOT NULL,
                    "PasswordHash" TEXT NOT NULL,
                    "CodeHash" TEXT NOT NULL,
                    "ExpiresAtUtc" TEXT NOT NULL,
                    "Attempts" INTEGER NOT NULL,
                    "LastSentAtUtc" TEXT NOT NULL
                );
                CREATE TABLE "Friendships" (
                    "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                    "RequesterId" INTEGER NOT NULL,
                    "AddresseeId" INTEGER NOT NULL,
                    "Status" INTEGER NOT NULL,
                    "CreatedAtUtc" TEXT NOT NULL
                );
                CREATE TABLE "MatchRecords" (
                    "Id" INTEGER NOT NULL PRIMARY KEY AUTOINCREMENT,
                    "GameId" TEXT NOT NULL,
                    "WinnerUserId" INTEGER NULL,
                    "WinnerName" TEXT NOT NULL,
                    "PlayerCount" INTEGER NOT NULL,
                    "FinishedAtUtc" TEXT NOT NULL
                );
                INSERT INTO "Users" ("Email", "Username", "PasswordHash", "Wins", "GamesPlayed", "CreatedAtUtc")
                VALUES ('legacy@example.com', 'LegacyUser', 'hash', 0, 0, '2026-01-01T00:00:00Z');
                """;
            await cmd.ExecuteNonQueryAsync();
        }

        var opts = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        var crypto = CreateCrypto();

        await using var db = new AppDbContext(opts);
        await DatabaseSchemaMigrator.EnsureSchemaAndMigrateAsync(db, crypto, NullLogger.Instance);
        await DatabaseSchemaMigrator.EnsureSchemaAndMigrateAsync(db, crypto, NullLogger.Instance);

        var legacy = await db.Users.SingleAsync();
        Assert.False(legacy.IsGuest);

        var guest = new User
        {
            Email = crypto.Encrypt("guest-test@guest.local"),
            EmailHash = crypto.ComputeEmailHash("guest-test@guest.local"),
            Username = crypto.Encrypt("Guest-AB12"),
            UsernameHash = crypto.ComputeUsernameHash("Guest-AB12"),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("ephemeral", 4),
            SecurityStamp = Guid.NewGuid().ToString("N"),
            IsGuest = true
        };
        db.Users.Add(guest);
        await db.SaveChangesAsync();

        var reloaded = await db.Users.AsNoTracking().SingleAsync(u => u.Id == guest.Id);
        Assert.True(reloaded.IsGuest);
    }

    private sealed class NoOpClientProxy : IClientProxy
    {
        public Task SendCoreAsync(string method, object?[] args, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private sealed class NoOpHubClients : IHubClients
    {
        private static readonly IClientProxy Proxy = new NoOpClientProxy();
        public IClientProxy All => Proxy;
        public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => Proxy;
        public IClientProxy Client(string connectionId) => Proxy;
        public IClientProxy Clients(IReadOnlyList<string> connectionIds) => Proxy;
        public IClientProxy Group(string groupName) => Proxy;
        public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => Proxy;
        public IClientProxy Groups(IReadOnlyList<string> groupNames) => Proxy;
        public IClientProxy User(string userId) => Proxy;
        public IClientProxy Users(IReadOnlyList<string> userIds) => Proxy;
    }

    private sealed class NoOpHubContext : IHubContext<GameHub>
    {
        public IHubClients Clients { get; } = new NoOpHubClients();
        public IGroupManager Groups => throw new NotImplementedException();
    }

    [Fact]
    public async Task GameManager_LaunchQuickSoloBotGameAsync_Launches4PWithSelectedAvatar()
    {
        var gm = new GameManager(new NoOpHubContext(), null!, CreateCrypto(), NullLogger<GameManager>.Instance);
        var (avatarOk, _, _) = gm.SetUserAvatar(77, "navigator");
        Assert.True(avatarOk);

        var (ok, err, gameId, _, _) = await gm.LaunchQuickSoloBotGameAsync(77, "Guest-77AA");
        Assert.True(ok, err);
        Assert.False(string.IsNullOrWhiteSpace(gameId));
        Assert.True(gm.HasActiveGame(77));

        try
        {
            Assert.True(gm.Games.TryGetValue(gameId!, out var session));
            Assert.Equal(4, session!.State.Players.Count);

            var human = Assert.Single(session.State.Players, p => !p.IsBot);
            Assert.Equal(77, human.UserId);
            Assert.Equal("Guest-77AA", human.Name);
            Assert.Equal("navigator", human.AvatarId);

            var bots = session.State.Players.Where(p => p.IsBot).ToList();
            Assert.Equal(3, bots.Count);
            Assert.Single(bots, b => b.BotDifficulty == BotDifficulty.Easy);
            Assert.Equal(2, bots.Count(b => b.BotDifficulty == BotDifficulty.Medium));

            // Second launch while already in an active game is rejected
            var (dupOk, _, _, _, _) = await gm.LaunchQuickSoloBotGameAsync(77, "Guest-77AA");
            Assert.False(dupOk);
        }
        finally
        {
            await gm.LeaveActiveGameAsync(gameId!, 77);
        }
    }
}
