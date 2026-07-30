using System.Collections.Concurrent;
using IslamCopilot.Framework.Interfaces;

namespace IslamCopilot.WebPortal.Services;

/// <summary>
/// In-memory implementation of ILocalStorageService for server-side InteractiveServer rendering.
/// In InteractiveServer mode, each circuit has its own scope, so this works per-connection.
/// Note: state is lost on page refresh — the WASM client's LocalStorageService handles persistence.
/// </summary>
public class MemoryLocalStorageService : ILocalStorageService
{
    private readonly ConcurrentDictionary<string, string> _store = new();

    public Task<string?> GetValue(string key)
        => Task.FromResult(_store.TryGetValue(key, out var value) ? value : null);

    public Task SetValue(string value, string key)
    {
        _store[key] = value;
        return Task.CompletedTask;
    }

    public Task RemoveValue(string key)
    {
        _store.TryRemove(key, out _);
        return Task.CompletedTask;
    }
}
