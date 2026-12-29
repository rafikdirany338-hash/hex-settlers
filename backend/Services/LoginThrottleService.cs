using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;

namespace HexSettlers.Api.Services;

public sealed class LoginThrottleService
{
    public const int MaxFailedAttempts = 5;
    public static readonly TimeSpan LockoutWindow = TimeSpan.FromMinutes(15);

    private readonly ConcurrentDictionary<string, Queue<DateTime>> _attempts = new(StringComparer.Ordinal);
    private readonly Func<DateTime> _utcNow;

    [ActivatorUtilitiesConstructor]
    public LoginThrottleService() : this(() => DateTime.UtcNow)
    {
    }

    public LoginThrottleService(Func<DateTime> utcNow)
    {
        _utcNow = utcNow ?? throw new ArgumentNullException(nameof(utcNow));
    }

    public bool IsLockedOut(string key, out int retryAfterSeconds)
    {
        retryAfterSeconds = 0;
        if (string.IsNullOrWhiteSpace(key))
            return false;

        if (!_attempts.TryGetValue(key, out var queue))
            return false;

        var now = _utcNow();
        var cutoff = now - LockoutWindow;

        lock (queue)
        {
            while (queue.Count > 0 && queue.Peek() <= cutoff)
                queue.Dequeue();

            if (queue.Count < MaxFailedAttempts)
                return false;

            var oldestRelevant = queue.ElementAt(queue.Count - MaxFailedAttempts);
            var unlockAt = oldestRelevant + LockoutWindow;
            retryAfterSeconds = Math.Max(1, (int)Math.Ceiling((unlockAt - now).TotalSeconds));
            return true;
        }
    }

    public int RecordFailure(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return MaxFailedAttempts;

        var now = _utcNow();
        var cutoff = now - LockoutWindow;

        if (_attempts.Count > 5_000)
        {
            foreach (var kv in _attempts)
            {
                lock (kv.Value)
                {
                    while (kv.Value.Count > 0 && kv.Value.Peek() <= cutoff)
                        kv.Value.Dequeue();
                    if (kv.Value.Count == 0)
                        _attempts.TryRemove(kv.Key, out _);
                }
            }
        }

        var queue = _attempts.GetOrAdd(key, _ => new Queue<DateTime>());
        lock (queue)
        {
            while (queue.Count > 0 && queue.Peek() <= cutoff)
                queue.Dequeue();
            queue.Enqueue(now);
            return Math.Max(0, MaxFailedAttempts - queue.Count);
        }
    }

    public void Clear(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return;
        _attempts.TryRemove(key, out _);
    }
}
