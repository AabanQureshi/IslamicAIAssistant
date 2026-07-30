using System.Text.Json;
using IslamCopilot.Framework.Interfaces;

namespace IslamCopilot.Razor.Services;

public class LocalUserDataService
{
    private readonly ILocalStorageService _storage;

    public LocalUserDataService(ILocalStorageService storage)
    {
        _storage = storage;
    }

    // ===== Bookmarks =====

    public async Task<List<BookmarkItem>> GetBookmarksAsync()
    {
        var json = await _storage.GetValue("bookmarks");
        return string.IsNullOrEmpty(json) ? [] : JsonSerializer.Deserialize<List<BookmarkItem>>(json) ?? [];
    }

    public async Task AddBookmarkAsync(BookmarkItem item)
    {
        var bookmarks = await GetBookmarksAsync();
        bookmarks.Insert(0, item);
        await SaveBookmarksAsync(bookmarks);
    }

    public async Task RemoveBookmarkAsync(string id)
    {
        var bookmarks = await GetBookmarksAsync();
        bookmarks.RemoveAll(b => b.Id == id);
        await SaveBookmarksAsync(bookmarks);
    }

    public async Task<bool> IsBookmarkedAsync(string id)
    {
        var bookmarks = await GetBookmarksAsync();
        return bookmarks.Any(b => b.Id == id);
    }

    private async Task SaveBookmarksAsync(List<BookmarkItem> bookmarks)
        => await _storage.SetValue(JsonSerializer.Serialize(bookmarks), "bookmarks");

    // ===== Favorites =====

    public async Task<List<FavoriteItem>> GetFavoritesAsync()
    {
        var json = await _storage.GetValue("favorites");
        return string.IsNullOrEmpty(json) ? [] : JsonSerializer.Deserialize<List<FavoriteItem>>(json) ?? [];
    }

    public async Task ToggleFavoriteAsync(FavoriteItem item)
    {
        var favorites = await GetFavoritesAsync();
        var existing = favorites.FindIndex(f => f.Id == item.Id);
        if (existing >= 0)
            favorites.RemoveAt(existing);
        else
            favorites.Insert(0, item);
        await _storage.SetValue(JsonSerializer.Serialize(favorites), "favorites");
    }

    public async Task<bool> IsFavoriteAsync(string id)
    {
        var favorites = await GetFavoritesAsync();
        return favorites.Any(f => f.Id == id);
    }

    // ===== Reading Progress =====

    public async Task<ReadingProgress?> GetProgressAsync(int surahNumber)
    {
        var json = await _storage.GetValue($"progress_{surahNumber}");
        return string.IsNullOrEmpty(json) ? null : JsonSerializer.Deserialize<ReadingProgress>(json);
    }

    public async Task SaveProgressAsync(ReadingProgress progress)
    {
        await _storage.SetValue(JsonSerializer.Serialize(progress), $"progress_{progress.SurahNumber}");
    }

    public async Task<List<ReadingProgress>> GetAllProgressAsync()
    {
        var lastRead = await _storage.GetValue("last_read_surah");
        if (string.IsNullOrEmpty(lastRead)) return [];
        var progress = JsonSerializer.Deserialize<ReadingProgress>(lastRead);
        return progress is not null ? [progress] : [];
    }

    public async Task<int> GetStreakAsync()
    {
        var json = await _storage.GetValue("streak");
        return string.IsNullOrEmpty(json) ? 0 : JsonSerializer.Deserialize<int>(json);
    }

    public async Task SetStreakAsync(int streak)
        => await _storage.SetValue(JsonSerializer.Serialize(streak), "streak");

    // ===== Achievements =====

    public async Task<List<AchievementItem>> GetAchievementsAsync()
    {
        var json = await _storage.GetValue("achievements");
        return string.IsNullOrEmpty(json) ? [] : JsonSerializer.Deserialize<List<AchievementItem>>(json) ?? [];
    }

    public async Task UnlockAchievementAsync(string id)
    {
        var achievements = await GetAchievementsAsync();
        var ach = achievements.Find(a => a.Id == id);
        if (ach is not null)
        {
            ach.IsUnlocked = true;
            ach.UnlockedAt = DateTime.UtcNow;
            await _storage.SetValue(JsonSerializer.Serialize(achievements), "achievements");
        }
    }

    // ===== Settings =====

    public async Task<AppSettings> GetSettingsAsync()
    {
        var json = await _storage.GetValue("settings");
        return string.IsNullOrEmpty(json)
            ? new AppSettings()
            : JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
    }

    public async Task SaveSettingsAsync(AppSettings settings)
        => await _storage.SetValue(JsonSerializer.Serialize(settings), "settings");

    // ===== Notifications =====

    public async Task<List<NotificationItem>> GetNotificationsAsync()
    {
        var json = await _storage.GetValue("notifications");
        return string.IsNullOrEmpty(json) ? [] : JsonSerializer.Deserialize<List<NotificationItem>>(json) ?? [];
    }

    public async Task AddNotificationAsync(NotificationItem item)
    {
        var notifications = await GetNotificationsAsync();
        notifications.Insert(0, item);
        await _storage.SetValue(JsonSerializer.Serialize(notifications), "notifications");
    }

    // ===== Referral =====

    public async Task<string> GetReferralCodeAsync()
    {
        var code = await _storage.GetValue("referral_code");
        if (!string.IsNullOrEmpty(code)) return code;
        var newCode = $"ISLM{Random.Shared.Next(1000, 9999)}";
        await _storage.SetValue(newCode, "referral_code");
        return newCode;
    }

    public async Task<int> GetReferralCountAsync()
    {
        var json = await _storage.GetValue("referral_count");
        return string.IsNullOrEmpty(json) ? 0 : JsonSerializer.Deserialize<int>(json);
    }

    // ===== Rewards =====

    public async Task<List<RewardItem>> GetRewardsAsync()
    {
        var json = await _storage.GetValue("rewards");
        return string.IsNullOrEmpty(json)
            ? GetDefaultRewards()
            : JsonSerializer.Deserialize<List<RewardItem>>(json) ?? GetDefaultRewards();
    }

    public async Task ClaimRewardAsync(string id)
    {
        var rewards = await GetRewardsAsync();
        var reward = rewards.Find(r => r.Id == id);
        if (reward is not null)
        {
            reward.IsClaimed = true;
            await _storage.SetValue(JsonSerializer.Serialize(rewards), "rewards");
        }
    }

    private static List<RewardItem> GetDefaultRewards() =>
    [
        new() { Id = "welcome", Title = "Welcome Bonus", Description = "+50 credits", Icon = "🏆", IsClaimed = false },
        new() { Id = "streak7", Title = "7-Day Streak", Description = "+100 credits", Icon = "🔥", IsClaimed = false },
        new() { Id = "streak30", Title = "30-Day Streak", Description = "+500 credits", Icon = "💪", IsClaimed = false },
        new() { Id = "surahs10", Title = "10 Surahs", Description = "+200 credits", Icon = "📖", IsClaimed = false },
    ];
}

public class NotificationItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Type { get; set; } = "info";
    public string AccentColor { get; set; } = "var(--teal)";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string TimeAgo { get; set; } = string.Empty;
}

public class RewardItem
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public string AccentColor { get; set; } = "var(--gold)";
    public bool IsClaimed { get; set; }
}
