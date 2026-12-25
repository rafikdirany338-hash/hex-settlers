using System.Collections.Concurrent;
using HexSettlers.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace HexSettlers.Api.Services;

public sealed class SecurityStampCache
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromSeconds(30);
    private readonly ConcurrentDictionary<int, (string Stamp, DateTime ExpiresUtc)> _cache = new();

    public async Task<string?> GetCurrentStampAsync(int userId, AppDbContext db, CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;
        if (_cache.TryGetValue(userId, out var entry) && entry.ExpiresUtc > now)
            return entry.Stamp;

        var dbStamp = await db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.SecurityStamp)
            .FirstOrDefaultAsync(ct);

        if (dbStamp == null)
        {
            _cache.TryRemove(userId, out _);
            return null;
        }

        if (_cache.Count > 5_000)
        {
            foreach (var kv in _cache)
            {
                if (kv.Value.ExpiresUtc <= now)
                    _cache.TryRemove(kv.Key, out _);
            }
        }

        _cache[userId] = (dbStamp, now.Add(CacheTtl));
        return dbStamp;
    }

    public void Set(int userId, string stamp)
    {
        _cache[userId] = (stamp, DateTime.UtcNow.Add(CacheTtl));
    }

    public void Invalidate(int userId)
    {
        _cache.TryRemove(userId, out _);
    }
}
