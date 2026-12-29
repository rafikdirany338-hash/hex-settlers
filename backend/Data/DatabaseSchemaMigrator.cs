using System.Data;
using HexSettlers.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace HexSettlers.Api.Data;

public static class DatabaseSchemaMigrator
{
    public static async Task EnsureSchemaAndMigrateAsync(
        AppDbContext db,
        IPiiCryptoService crypto,
        ILogger logger,
        CancellationToken ct = default)
    {
        if (db.Database.IsSqlite())
        {
            await EnsureSqliteSchemaAsync(db, ct);
        }
        else if (db.Database.IsNpgsql())
        {
            await EnsurePostgresSchemaAsync(db, ct);
        }

        await BackfillAndEncryptLegacyRowsAsync(db, crypto, logger, ct);
        await EnsureIndexesAsync(db, ct);
    }

    private static async Task EnsureSqliteSchemaAsync(AppDbContext db, CancellationToken ct)
    {
        var userCols = await GetSqliteColumnsAsync(db, "Users", ct);
        if (!userCols.Contains("EmailHash"))
            await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN "EmailHash" TEXT NOT NULL DEFAULT '';""", ct);
        if (!userCols.Contains("UsernameHash"))
            await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN "UsernameHash" TEXT NOT NULL DEFAULT '';""", ct);
        if (!userCols.Contains("SecurityStamp"))
            await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN "SecurityStamp" TEXT NOT NULL DEFAULT '';""", ct);
        if (!userCols.Contains("IsGuest"))
            await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN "IsGuest" INTEGER NOT NULL DEFAULT 0;""", ct);
        if (!userCols.Contains("CurrentWinStreak"))
            await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN "CurrentWinStreak" INTEGER NOT NULL DEFAULT 0;""", ct);
        if (!userCols.Contains("BestWinStreak"))
            await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN "BestWinStreak" INTEGER NOT NULL DEFAULT 0;""", ct);
        if (!userCols.Contains("TotalVpEarned"))
            await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN "TotalVpEarned" INTEGER NOT NULL DEFAULT 0;""", ct);
        if (!userCols.Contains("TotalSettlementsBuilt"))
            await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN "TotalSettlementsBuilt" INTEGER NOT NULL DEFAULT 0;""", ct);
        if (!userCols.Contains("TotalCitiesBuilt"))
            await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN "TotalCitiesBuilt" INTEGER NOT NULL DEFAULT 0;""", ct);
        if (!userCols.Contains("TotalRoadsBuilt"))
            await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN "TotalRoadsBuilt" INTEGER NOT NULL DEFAULT 0;""", ct);
        if (!userCols.Contains("TotalKnightsPlayed"))
            await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN "TotalKnightsPlayed" INTEGER NOT NULL DEFAULT 0;""", ct);
        if (!userCols.Contains("LongestRoadAwards"))
            await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN "LongestRoadAwards" INTEGER NOT NULL DEFAULT 0;""", ct);
        if (!userCols.Contains("LargestArmyAwards"))
            await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN "LargestArmyAwards" INTEGER NOT NULL DEFAULT 0;""", ct);

        var pendingCols = await GetSqliteColumnsAsync(db, "PendingRegistrations", ct);
        if (!pendingCols.Contains("EmailHash"))
            await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "PendingRegistrations" ADD COLUMN "EmailHash" TEXT NOT NULL DEFAULT '';""", ct);
        if (!pendingCols.Contains("UsernameHash"))
            await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "PendingRegistrations" ADD COLUMN "UsernameHash" TEXT NOT NULL DEFAULT '';""", ct);

        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS "PasswordResetRequests" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_PasswordResetRequests" PRIMARY KEY AUTOINCREMENT,
                "UserId" INTEGER NOT NULL,
                "EmailHash" TEXT NOT NULL,
                "CodeHash" TEXT NOT NULL,
                "ExpiresAtUtc" TEXT NOT NULL,
                "Attempts" INTEGER NOT NULL,
                "LastSentAtUtc" TEXT NOT NULL,
                CONSTRAINT "FK_PasswordResetRequests_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
            );
            """, ct);

        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS "UserMatchEntries" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_UserMatchEntries" PRIMARY KEY AUTOINCREMENT,
                "UserId" INTEGER NOT NULL,
                "GameId" TEXT NOT NULL,
                "Won" INTEGER NOT NULL,
                "Placement" INTEGER NOT NULL,
                "VictoryPoints" INTEGER NOT NULL,
                "WinnerName" TEXT NOT NULL,
                "PlayerCount" INTEGER NOT NULL,
                "TurnCount" INTEGER NOT NULL,
                "SettlementsBuilt" INTEGER NOT NULL,
                "CitiesBuilt" INTEGER NOT NULL,
                "RoadsBuilt" INTEGER NOT NULL,
                "KnightsPlayed" INTEGER NOT NULL,
                "HadLongestRoad" INTEGER NOT NULL,
                "HadLargestArmy" INTEGER NOT NULL,
                "FinishedAtUtc" TEXT NOT NULL,
                CONSTRAINT "FK_UserMatchEntries_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
            );
            """, ct);

        // Clean up legacy MatchRecords column without triggering error logs on fresh SQLite DBs
        var matchCols = await GetSqliteColumnsAsync(db, "MatchRecords", ct);
        if (matchCols.Contains("WasTwoPlayerVariant"))
            await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "MatchRecords" DROP COLUMN "WasTwoPlayerVariant";""", ct);

        // Drop legacy plaintext unique indexes if present (replaced by blind-index unique indexes)
        await db.Database.ExecuteSqlRawAsync("""DROP INDEX IF EXISTS "IX_Users_Email";""", ct);
        await db.Database.ExecuteSqlRawAsync("""DROP INDEX IF EXISTS "IX_Users_Username";""", ct);
        await db.Database.ExecuteSqlRawAsync("""DROP INDEX IF EXISTS "IX_PendingRegistrations_Email";""", ct);
        await db.Database.ExecuteSqlRawAsync("""DROP INDEX IF EXISTS "IX_PendingRegistrations_Username";""", ct);
    }

    private static async Task EnsurePostgresSchemaAsync(AppDbContext db, CancellationToken ct)
    {
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "EmailHash" text NOT NULL DEFAULT '';""", ct);
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "UsernameHash" text NOT NULL DEFAULT '';""", ct);
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "SecurityStamp" text NOT NULL DEFAULT '';""", ct);
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "IsGuest" boolean NOT NULL DEFAULT false;""", ct);
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "CurrentWinStreak" integer NOT NULL DEFAULT 0;""", ct);
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "BestWinStreak" integer NOT NULL DEFAULT 0;""", ct);
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "TotalVpEarned" integer NOT NULL DEFAULT 0;""", ct);
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "TotalSettlementsBuilt" integer NOT NULL DEFAULT 0;""", ct);
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "TotalCitiesBuilt" integer NOT NULL DEFAULT 0;""", ct);
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "TotalRoadsBuilt" integer NOT NULL DEFAULT 0;""", ct);
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "TotalKnightsPlayed" integer NOT NULL DEFAULT 0;""", ct);
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "LongestRoadAwards" integer NOT NULL DEFAULT 0;""", ct);
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "Users" ADD COLUMN IF NOT EXISTS "LargestArmyAwards" integer NOT NULL DEFAULT 0;""", ct);

        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "PendingRegistrations" ADD COLUMN IF NOT EXISTS "EmailHash" text NOT NULL DEFAULT '';""", ct);
        await db.Database.ExecuteSqlRawAsync("""ALTER TABLE "PendingRegistrations" ADD COLUMN IF NOT EXISTS "UsernameHash" text NOT NULL DEFAULT '';""", ct);

        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS "PasswordResetRequests" (
                "Id" integer GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
                "UserId" integer NOT NULL REFERENCES "Users"("Id") ON DELETE CASCADE,
                "EmailHash" text NOT NULL,
                "CodeHash" text NOT NULL,
                "ExpiresAtUtc" timestamp with time zone NOT NULL,
                "Attempts" integer NOT NULL,
                "LastSentAtUtc" timestamp with time zone NOT NULL
            );
            """, ct);

        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS "UserMatchEntries" (
                "Id" integer GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
                "UserId" integer NOT NULL REFERENCES "Users"("Id") ON DELETE CASCADE,
                "GameId" text NOT NULL,
                "Won" boolean NOT NULL,
                "Placement" integer NOT NULL,
                "VictoryPoints" integer NOT NULL,
                "WinnerName" text NOT NULL,
                "PlayerCount" integer NOT NULL,
                "TurnCount" integer NOT NULL,
                "SettlementsBuilt" integer NOT NULL,
                "CitiesBuilt" integer NOT NULL,
                "RoadsBuilt" integer NOT NULL,
                "KnightsPlayed" integer NOT NULL,
                "HadLongestRoad" boolean NOT NULL,
                "HadLargestArmy" boolean NOT NULL,
                "FinishedAtUtc" timestamp with time zone NOT NULL
            );
            """, ct);

        await db.Database.ExecuteSqlRawAsync("""DROP INDEX IF EXISTS "IX_Users_Email";""", ct);
        await db.Database.ExecuteSqlRawAsync("""DROP INDEX IF EXISTS "IX_Users_Username";""", ct);
        await db.Database.ExecuteSqlRawAsync("""DROP INDEX IF EXISTS "IX_PendingRegistrations_Email";""", ct);
        await db.Database.ExecuteSqlRawAsync("""DROP INDEX IF EXISTS "IX_PendingRegistrations_Username";""", ct);
    }

    private static async Task<HashSet<string>> GetSqliteColumnsAsync(AppDbContext db, string tableName, CancellationToken ct)
    {
        var cols = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var conn = db.Database.GetDbConnection();
        bool shouldClose = conn.State != ConnectionState.Open;
        if (shouldClose)
            await conn.OpenAsync(ct);

        try
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = $"""PRAGMA table_info("{tableName}");""";
            await using var reader = await cmd.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                cols.Add(reader.GetString(1));
            }
        }
        finally
        {
            if (shouldClose)
                await conn.CloseAsync();
        }

        return cols;
    }

    private static async Task BackfillAndEncryptLegacyRowsAsync(
        AppDbContext db,
        IPiiCryptoService crypto,
        ILogger logger,
        CancellationToken ct)
    {
        int migratedUsers = 0;
        var users = await db.Users
            .Where(u => !u.Email.StartsWith("enc:v1:") ||
                        !u.Username.StartsWith("enc:v1:") ||
                        u.EmailHash == "" ||
                        u.UsernameHash == "" ||
                        u.SecurityStamp == "")
            .ToListAsync(ct);

        foreach (var u in users)
        {
            var plainEmail = crypto.Decrypt(u.Email).Trim().ToLowerInvariant();
            var plainUsername = crypto.Decrypt(u.Username).Trim();
            u.EmailHash = crypto.ComputeEmailHash(plainEmail);
            u.UsernameHash = crypto.ComputeUsernameHash(plainUsername);
            u.Email = crypto.Encrypt(plainEmail);
            u.Username = crypto.Encrypt(plainUsername);
            if (string.IsNullOrWhiteSpace(u.SecurityStamp))
                u.SecurityStamp = Guid.NewGuid().ToString("N");
            migratedUsers++;
        }

        int migratedPendings = 0;
        var pendings = await db.PendingRegistrations
            .Where(p => !p.Email.StartsWith("enc:v1:") ||
                        !p.Username.StartsWith("enc:v1:") ||
                        p.EmailHash == "" ||
                        p.UsernameHash == "")
            .ToListAsync(ct);

        foreach (var p in pendings)
        {
            var plainEmail = crypto.Decrypt(p.Email).Trim().ToLowerInvariant();
            var plainUsername = crypto.Decrypt(p.Username).Trim();
            p.EmailHash = crypto.ComputeEmailHash(plainEmail);
            p.UsernameHash = crypto.ComputeUsernameHash(plainUsername);
            p.Email = crypto.Encrypt(plainEmail);
            p.Username = crypto.Encrypt(plainUsername);
            migratedPendings++;
        }

        int migratedMatches = 0;
        var matches = await db.MatchRecords
            .Where(m => m.WinnerName != "" && !m.WinnerName.StartsWith("enc:v1:"))
            .ToListAsync(ct);

        foreach (var m in matches)
        {
            m.WinnerName = crypto.Encrypt(m.WinnerName);
            migratedMatches++;
        }

        if (migratedUsers > 0 || migratedPendings > 0 || migratedMatches > 0)
        {
            await db.SaveChangesAsync(ct);
            logger.LogInformation(
                "Encrypted legacy database rows: {Users} users, {Pendings} pending registrations, {Matches} match records.",
                migratedUsers, migratedPendings, migratedMatches);
        }
    }

    private static async Task EnsureIndexesAsync(AppDbContext db, CancellationToken ct)
    {
        await db.Database.ExecuteSqlRawAsync("""CREATE UNIQUE INDEX IF NOT EXISTS "IX_Users_EmailHash" ON "Users" ("EmailHash");""", ct);
        await db.Database.ExecuteSqlRawAsync("""CREATE UNIQUE INDEX IF NOT EXISTS "IX_Users_UsernameHash" ON "Users" ("UsernameHash");""", ct);
        await db.Database.ExecuteSqlRawAsync("""CREATE UNIQUE INDEX IF NOT EXISTS "IX_PendingRegistrations_EmailHash" ON "PendingRegistrations" ("EmailHash");""", ct);
        await db.Database.ExecuteSqlRawAsync("""CREATE UNIQUE INDEX IF NOT EXISTS "IX_PendingRegistrations_UsernameHash" ON "PendingRegistrations" ("UsernameHash");""", ct);
        await db.Database.ExecuteSqlRawAsync("""CREATE UNIQUE INDEX IF NOT EXISTS "IX_PasswordResetRequests_UserId" ON "PasswordResetRequests" ("UserId");""", ct);
        await db.Database.ExecuteSqlRawAsync("""CREATE INDEX IF NOT EXISTS "IX_PasswordResetRequests_EmailHash" ON "PasswordResetRequests" ("EmailHash");""", ct);
        await db.Database.ExecuteSqlRawAsync("""CREATE INDEX IF NOT EXISTS "IX_UserMatchEntries_UserId_FinishedAtUtc" ON "UserMatchEntries" ("UserId", "FinishedAtUtc");""", ct);
    }
}
