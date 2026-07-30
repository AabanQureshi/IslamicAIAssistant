using System.Net.Http.Json;

namespace IslamCopilot.Razor.Services;

// ===== Quran DTOs =====

public class SurahDto
{
    public int Id { get; set; }
    public int Number { get; set; }
    public string? NameArabic { get; set; }
    public string? NameEnglish { get; set; }
    public string? NameTransliteration { get; set; }
    public string? RevelationType { get; set; }
    public int? TotalAyahs { get; set; }
}

public class SurahDetailDto : SurahDto
{
    public int? RevelationOrder { get; set; }
    public int? Rukus { get; set; }
    public List<AyahDto> Ayahs { get; set; } = [];
}

public class AyahDto
{
    public long Id { get; set; }
    public int Number { get; set; }
    public string? Arabic { get; set; }
    public string? Translation { get; set; }
    public int? SurahNumber { get; set; }
    public string? SurahName { get; set; }
    public int? JuzNumber { get; set; }
    public int? HizbQuarter { get; set; }
}

public class AyahDetailDto
{
    public long Id { get; set; }
    public int? SurahNumber { get; set; }
    public string? SurahName { get; set; }
    public int AyahNumber { get; set; }
    public string? Arabic { get; set; }
    public string? Translation { get; set; }
    public string? Tafsir { get; set; }
    public int JuzNumber { get; set; }
    public int? Manzil { get; set; }
    public int RukuNumber { get; set; }
    public int HizbQuarter { get; set; }
    public bool Sajda { get; set; }
    public string? SajdaType { get; set; }
}

// ===== Hadith DTOs =====

public class HadithBookDto
{
    public int Id { get; set; }
    public string? BookName { get; set; }
    public string? WriterName { get; set; }
    public string? WriterDeath { get; set; }
    public int? HadithsCount { get; set; }
    public int? ChaptersCount { get; set; }
    public string? Slug { get; set; }
}

public class HadithBookDetailDto : HadithBookDto
{
    public List<HadithChapterDto> Chapters { get; set; } = [];
}

public class HadithChapterDto
{
    public int Id { get; set; }
    public int? ChapterNumber { get; set; }
    public string? TitleEnglish { get; set; }
    public string? TitleArabic { get; set; }
}

public class HadithEntryDto
{
    public long Id { get; set; }
    public string? HadithNumber { get; set; }
    public string? NarratorEnglish { get; set; }
    public string? TextEnglish { get; set; }
    public string? TextArabic { get; set; }
    public string? Grade { get; set; }
    public string? BookName { get; set; }
}

// ===== Chat DTOs =====

public class ConversationSummary
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Topic { get; set; }
    public int MessageCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public bool IsArchived { get; set; }
}

public class ConversationDetail
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Topic { get; set; }
    public List<MessageDto> Messages { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class MessageDto
{
    public Guid Id { get; set; }
    public string Role { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class ChatResponse
{
    public string Response { get; set; } = string.Empty;
    public string Intent { get; set; } = string.Empty;
    public string Operation { get; set; } = string.Empty;
    public string Telemetry { get; set; } = string.Empty;
}

// ===== Local Storage Models =====

public class BookmarkItem
{
    public string Id { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // "ayah", "hadith", "chat"
    public string Title { get; set; } = string.Empty;
    public string Reference { get; set; } = string.Empty;
    public string? Preview { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class FavoriteItem
{
    public string Id { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Reference { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class ReadingProgress
{
    public int SurahNumber { get; set; }
    public string SurahName { get; set; } = string.Empty;
    public int LastAyah { get; set; }
    public int TotalAyahs { get; set; }
    public string? ArabicPreview { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public class AchievementItem
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public bool IsUnlocked { get; set; }
    public DateTime? UnlockedAt { get; set; }
}

public class AppSettings
{
    public string Language { get; set; } = "en";
    public string Theme { get; set; } = "light";
    public string TafsirPreference { get; set; } = "ibn-kathir";
    public bool NotificationsEnabled { get; set; } = true;
    public bool DataSaver { get; set; }
}

// ===== Services =====

public class QuranService
{
    private readonly HttpClient _http;

    public QuranService(HttpClient http)
    {
        _http = http;
    }

    public async Task<List<SurahDto>> GetSurahsAsync(CancellationToken ct = default)
        => await _http.GetFromJsonAsync<List<SurahDto>>("api/quran/surahs", ct) ?? [];

    public async Task<SurahDetailDto?> GetSurahAsync(int number, string lang = "en", CancellationToken ct = default)
        => await _http.GetFromJsonAsync<SurahDetailDto>($"api/quran/surahs/{number}?language={lang}", ct);

    public async Task<AyahDetailDto?> GetAyahAsync(int surahNumber, int ayahNumber, string lang = "en", CancellationToken ct = default)
        => await _http.GetFromJsonAsync<AyahDetailDto>($"api/quran/surahs/{surahNumber}/ayahs/{ayahNumber}?language={lang}", ct);

    public async Task<List<AyahDto>> GetJuzAsync(int juzNumber, string lang = "en", CancellationToken ct = default)
        => await _http.GetFromJsonAsync<List<AyahDto>>($"api/quran/juz/{juzNumber}?language={lang}", ct) ?? [];
}

public class HadithService
{
    private readonly HttpClient _http;

    public HadithService(HttpClient http)
    {
        _http = http;
    }

    public async Task<List<HadithBookDto>> GetBooksAsync(CancellationToken ct = default)
        => await _http.GetFromJsonAsync<List<HadithBookDto>>("api/hadith/books", ct) ?? [];

    public async Task<HadithBookDetailDto?> GetBookAsync(int id, CancellationToken ct = default)
        => await _http.GetFromJsonAsync<HadithBookDetailDto>($"api/hadith/books/{id}", ct);

    public async Task<List<HadithEntryDto>> GetChapterAsync(int bookId, int chapterNumber, CancellationToken ct = default)
        => await _http.GetFromJsonAsync<List<HadithEntryDto>>($"api/hadith/books/{bookId}/chapters/{chapterNumber}", ct) ?? [];

    public async Task<List<HadithEntryDto>> SearchAsync(string? q, int? bookId = null, int skip = 0, int take = 20, CancellationToken ct = default)
    {
        var query = $"api/hadith/search?q={Uri.EscapeDataString(q ?? "")}&skip={skip}&take={take}";
        if (bookId.HasValue) query += $"&bookId={bookId}";
        return await _http.GetFromJsonAsync<List<HadithEntryDto>>(query, ct) ?? [];
    }
}

public class ChatService
{
    private readonly HttpClient _http;

    public ChatService(HttpClient http)
    {
        _http = http;
    }

    public async Task<List<ConversationSummary>> GetConversationsAsync(string? userId = null, CancellationToken ct = default)
    {
        var url = "api/conversations";
        if (!string.IsNullOrWhiteSpace(userId)) url += $"?userId={userId}";
        return await _http.GetFromJsonAsync<List<ConversationSummary>>(url, ct) ?? [];
    }

    public async Task<ConversationDetail?> GetConversationAsync(Guid id, CancellationToken ct = default)
        => await _http.GetFromJsonAsync<ConversationDetail>($"api/conversations/{id}", ct);

    public async Task<ConversationSummary?> CreateConversationAsync(string userId, string? title, string? topic = null, CancellationToken ct = default)
    {
        var response = await _http.PostAsJsonAsync("api/conversations", new { userId, title, topic }, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ConversationSummary>(cancellationToken: ct);
    }

    public async Task DeleteConversationAsync(Guid id, CancellationToken ct = default)
        => await _http.DeleteAsync($"api/conversations/{id}", ct);

    public async Task<string> ChatCompleteAsync(Guid conversationId, string message, CancellationToken ct = default)
    {
        var response = await _http.PostAsJsonAsync($"api/chat/{conversationId}/complete", new { message }, ct);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<ChatResponse>(cancellationToken: ct);
        return result?.Response ?? "No response";
    }
}
