using IslamCopilot.AI.Models.Enums;
using System.Collections.Concurrent;

namespace IslamCopilot.AI.Retrieval;

/// <summary>
/// Thread-safe in-memory cache for alias resolution results.
/// Keyed by (normalized alias value, source type).
/// Survives for the lifetime of the host.
/// </summary>
public sealed class AliasCache
{
    private readonly ConcurrentDictionary<(string Value, EmbeddingSourceType SourceType), string?> _cache = new();

    public bool TryGet(string value, EmbeddingSourceType sourceType, out string? resolvedName)
    {
        var key = (value.Trim().ToLowerInvariant(), sourceType);
        return _cache.TryGetValue(key, out resolvedName);
    }

    public void Store(string value, EmbeddingSourceType sourceType, string? resolvedName)
    {
        var key = (value.Trim().ToLowerInvariant(), sourceType);
        _cache[key] = resolvedName;
    }

    public int Count => _cache.Count;
}
