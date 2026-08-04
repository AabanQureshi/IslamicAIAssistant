using StackExchange.Redis;
using System.Threading.RateLimiting;

namespace IslamCopilot.WebAPI.Infrastructure;

/// <summary>
/// Distributed sliding-window rate limiter backed by Redis (sorted-set per partition).
/// Atomic via a single Lua script: prune expired entries, then add-or-reject.
///
/// ponytail: on exhaustion this waits (bounded retry) instead of a true distributed
/// queue — fine for request throttling; revisit with a Redis queue if throughput demands.
/// </summary>
public sealed class RedisSlidingWindowRateLimiter : RateLimiter
{
    private const string Script = """
        local key = KEYS[1]
        local now = tonumber(ARGV[1])
        local windowMs = tonumber(ARGV[2])
        local limit = tonumber(ARGV[3])
        local member = ARGV[4]
        redis.call('ZREMRANGEBYSCORE', key, 0, now - windowMs)
        local count = redis.call('ZCARD', key)
        if count < limit then
            redis.call('ZADD', key, now, member)
            redis.call('PEXPIRE', key, windowMs)
            return 1
        end
        return 0
        """;

    private readonly IConnectionMultiplexer _redis;
    private readonly string _keyPrefix;
    private readonly TimeSpan _window;
    private readonly int _permitLimit;
    private readonly TimeSpan _retryDelay;
    private readonly TimeSpan _maxWait;

    public RedisSlidingWindowRateLimiter(
        IConnectionMultiplexer redis,
        string partitionKey,
        TimeSpan window,
        int permitLimit,
        TimeSpan? retryDelay = null)
    {
        _redis = redis;
        _keyPrefix = $"rl:{partitionKey}";
        _window = window;
        _permitLimit = permitLimit;
        _retryDelay = retryDelay ?? TimeSpan.FromMilliseconds(100);
        _maxWait = TimeSpan.FromMilliseconds(1200); // bounded transient wait
    }

    public override TimeSpan? IdleDuration => null;

    public override RateLimiterStatistics? GetStatistics() => null;

    protected override RateLimitLease AttemptAcquireCore(int permitCount)
        => TryAcquire(permitCount) ? new AcquiredLease() : RejectedLease.Instance;

    protected override async ValueTask<RateLimitLease> AcquireAsyncCore(int permitCount, CancellationToken cancellationToken)
    {
        var deadline = DateTimeOffset.UtcNow + _maxWait;
        while (true)
        {
            if (TryAcquire(permitCount))
                return new AcquiredLease();

            if (DateTimeOffset.UtcNow >= deadline || cancellationToken.IsCancellationRequested)
                return RejectedLease.Instance;

            await Task.Delay(_retryDelay, cancellationToken);
        }
    }

    private bool TryAcquire(int permitCount)
    {
        if (permitCount > _permitLimit)
            return false;

        var db = _redis.GetDatabase();
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var member = $"{now}:{Guid.NewGuid():N}";

        var result = (long)db.ScriptEvaluate(Script, new RedisKey[] { _keyPrefix }, new RedisValue[]
        {
            now,
            (long)_window.TotalMilliseconds,
            _permitLimit,
            member
        });

        return result == 1;
    }

    private sealed class AcquiredLease : RateLimitLease
    {
        public override bool IsAcquired => true;
        public override IEnumerable<string> MetadataNames => [];
        public override bool TryGetMetadata(string metadataName, out object? metadata)
        {
            metadata = null;
            return false;
        }
    }

    private sealed class RejectedLease : RateLimitLease
    {
        public static readonly RejectedLease Instance = new();
        public override bool IsAcquired => false;
        public override IEnumerable<string> MetadataNames => [];
        public override bool TryGetMetadata(string metadataName, out object? metadata)
        {
            metadata = null;
            return false;
        }
    }
}
