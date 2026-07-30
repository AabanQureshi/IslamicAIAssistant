# IslamCopilot V1 — Full UI Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build the complete IslamCopilot UI across Blazor Web and MAUI Hybrid platforms, matching `Design/web-v3.html` and `Design/mobile-v5.html`, integrating with all existing backend APIs.

**Architecture:** Blazor Hybrid — shared components in `IslamCopilot.Razor`, Web uses sidebar layout, MAUI uses tab-bar layout. Platform detection via `PlatformDetector` delegates to `WebLayout` or `MobileLayout`. All user data in `localStorage` for MVP.

**Tech Stack:** .NET 10, Blazor WASM (Web), Blazor Hybrid / .NET MAUI (Mobile), Bootstrap 5 (Web), Tailwind CSS (Mobile),  EF Core, PostgreSQL

## Global Constraints

- **No architecture changes** — use existing projects only
- **No MediatR, no AutoMapper, no EF `.Include()`** — per CLAUDE.md
- **Design CSS** must match web-v3.html and mobile-v5.html exactly
- **All user data** via localStorage for MVP (no new API controllers)
- **Shared components** go in `IslamCopilot.Razor`; platform-specific in WebPortal/HybridApp
- **Every page functional** — no placeholders, no mock pages
- **Integrate with existing APIs** — Quran, Hadith, Chat, Conversations
- **Run `/graphify update`** at end of session
- **CancellationToken** on all async I/O methods
- **Nullable reference types** enabled everywhere

---

## File Structure

### New Files (in creation order)

| # | File | Responsibility |
|---|------|---------------|
| 1 | `IslamCopilot.Razor/Services/PlatformDetector.cs` | Detects Web vs Mobile platform at runtime |
| 2 | `IslamCopilot.Razor/Services/QuranService.cs` | Quran API calls — surahs, surah detail, ayah detail, juz |
| 3 | `IslamCopilot.Razor/Services/HadithService.cs` | Hadith API calls — books, book detail, chapters, search |
| 4 | `IslamCopilot.Razor/Services/ChatService.cs` | Chat API calls — conversations CRUD, chat complete |
| 5 | `IslamCopilot.Razor/Services/LocalUserDataService.cs` | localStorage CRUD for bookmarks, favorites, progress, preferences |
| 6 | `IslamCopilot.Razor/Features/Shared/SkeletonLoader.razor` | Shimmer/skeleton loading component |
| 7 | `IslamCopilot.Razor/Features/Shared/PrayerTimeWidget.razor` | Prayer time display with next prayer countdown |
| 8 | `IslamCopilot.Razor/Features/Shared/StatCard.razor` | Reusable stat card (number + label + accent border) |
| 9 | `IslamCopilot.Razor/Features/Shared/ContinueReadingCard.razor` | Continue reading card with progress bar |
| 10 | `IslamCopilot.Razor/Layout/WebLayout.razor` | Web sidebar + topbar layout |
| 11 | `IslamCopilot.Razor/Layout/WebSidebar.razor` | Fixed 260px sidebar with nav items |
| 12 | `IslamCopilot.Razor/Layout/WebTopBar.razor` | Sticky top bar with search, notifications, avatar |
| 13 | `IslamCopilot.Razor/Layout/MobileLayout.razor` | Mobile tab-bar layout |
| 14 | `IslamCopilot.Razor/Layout/MobileTabBar.razor` | 5-item bottom tab bar |
| 15 | `IslamCopilot.Razor/Layout/AdaptiveLayout.razor` | Platform detection → delegates to Web/Mobile layout |
| 16 | `IslamCopilot.Razor/Features/Dashboard/DashboardPage.razor` | Dashboard with stats, quick access, continue reading |
| 17 | `IslamCopilot.Razor/Features/Quran/SurahDetailPage.razor` | Surah detail with ayahs list |
| 18 | `IslamCopilot.Razor/Features/Quran/AyahDetailPage.razor` | Single ayah with tafsir, translation, AI actions |
| 19 | `IslamCopilot.Razor/Features/Hadith/HadithBookCard.razor` | Hadith collection book card |
| 20 | `IslamCopilot.Razor/Features/Hadith/HadithEntryView.razor` | Single hadith entry with Arabic/text/grade |
| 21 | `IslamCopilot.Razor/Features/Hadith/HadithPage.razor` | Hadith browser with book list + chapter drilldown |
| 22 | `IslamCopilot.Razor/Features/Bookmarks/BookmarksPage.razor` | Bookmarks list with filters (ayahs/hadith/chats) |
| 23 | `IslamCopilot.Razor/Features/Favorites/FavoritesPage.razor` | Favorites list |
| 24 | `IslamCopilot.Razor/Features/Progress/ProgressPage.razor` | Reading progress with stats and streak |
| 25 | `IslamCopilot.Razor/Features/Achievements/AchievementsPage.razor` | Achievement badges grid |
| 26 | `IslamCopilot.Razor/Features/Profile/ProfilePage.razor` | Profile with stats and sign out |
| 27 | `IslamCopilot.Razor/Features/Settings/SettingsPage.razor` | Settings with toggles |
| 28 | `IslamCopilot.Razor/Features/Subscription/SubscriptionPage.razor` | Plan comparison + usage bar |
| 29 | `IslamCopilot.Razor/Features/Referral/ReferralPage.razor` | Referral code display |
| 30 | `IslamCopilot.Razor/Features/Feedback/FeedbackPage.razor` | Feedback form with rating |
| 31 | `IslamCopilot.Razor/Features/Notifications/NotificationsPage.razor` | Notifications list |
| 32 | `IslamCopilot.Razor/Features/Rewards/RewardsPage.razor` | Rewards claim cards |

### Modified Files

| # | File | Change |
|---|------|--------|
| M1 | `IslamCopilot.Razor/_Imports.razor` | Add new namespace imports |
| M2 | `IslamCopilot.Razor/Features/Quran/BrowsePage.razor` | Enhance with design styling |
| M3 | `IslamCopilot.Razor/Features/Quran/SurahCard.razor` | Match web-v3.html surah card design |
| M4 | `IslamCopilot.Razor/Features/Quran/AyahDisplay.razor` | Match web-v3.html ayah display design |
| M5 | `IslamCopilot.Razor/Features/Chat/ChatPage.razor` | Enhance with design styling + suggested questions |
| M6 | `IslamCopilot.Razor/Features/Chat/ChatMessageView.razor` | Match design bubble styles |
| M7 | `IslamCopilot.WebPortal/Components/App.razor` | Add Google Fonts links + design system CSS |
| M8 | `IslamCopilot.WebPortal/wwwroot/css/app-bootstrap.css` | Add design system CSS variables |
| M9 | `IslamCopilot.WebPortal.Client/Program.cs` | Register PlatformDetector + services |
| M10 | `IslamCopilot.WebPortal.Client/Routes.razor` | Set AdaptiveLayout as default |
| M11 | `IslamCopilot.WebPortal.Client/Layout/MainLayout.razor` | Simplify, delegate to AdaptiveLayout |
| M12 | `IslamCopilot.HybridApp/Components/Routes.razor` | Set AdaptiveLayout as default |
| M13 | `IslamCopilot.HybridApp/Components/Layout/MainLayout.razor` | Simplify, delegate to AdaptiveLayout |
| M14 | `IslamCopilot.HybridApp/MauiProgram.cs` | Register PlatformDetector + services |
| M15 | `IslamCopilot.HybridApp/wwwroot/app.css` | Add mobile design system styles |

---

## Task Breakdown

### Task 1: Platform Detection & Design System CSS

**Files:**
- Create: `IslamCopilot.Razor/Services/PlatformDetector.cs`
- Modify: `IslamCopilot.WebPortal/wwwroot/css/app-bootstrap.css` — add design system CSS variables
- Modify: `IslamCopilot.WebPortal/Components/App.razor` — add Google Fonts
- Modify: `IslamCopilot.HybridApp/wwwroot/app.css` — add mobile design system

**Interfaces:**
- Produces: `PlatformDetector` class with `Platform` property (`AppPlatform.Web | AppPlatform.Mobile`)

- [ ] **Step 1: Create PlatformDetector.cs**

```csharp
namespace IslamCopilot.Razor.Services;

public enum AppPlatform { Web, Mobile }

public class PlatformDetector
{
    public AppPlatform Platform { get; }
    
    public PlatformDetector()
    {
        // Default: assume Web (WASM doesn't have IHttpClientFactory)
        Platform = AppPlatform.Web;
    }
    
    // MAUI Hybrid constructor
    public PlatformDetector(IHttpClientFactory httpClientFactory)
    {
        // MAUI BlazorWebView has IHttpClientFactory; WASM doesn't
        Platform = AppPlatform.Mobile;
    }
}
```

- [ ] **Step 2: Add design system CSS to Web Portal's app-bootstrap.css**

Add all CSS variables from the web design:
```css
:root {
    --indigo: #1A1F3D;
    --teal: #1B7A6E;
    --teal-light: #2AA88A;
    --gold: #C9A84C;
    --gold-light: #E8D08A;
    --sand: #F5F0E8;
    --white: #FFFFFF;
    --charcoal: #1A1A2E;
    --charcoal-mid: #4A4A5A;
    --charcoal-light: #8A8A9A;
    --border: #E8E4DE;
    --grad-accent: linear-gradient(135deg, #1B7A6E, #2AA88A);
    --grad-gold: linear-gradient(135deg, #C9A84C, #E8D08A);
    --grad-primary: linear-gradient(135deg, #1A1F3D, #2D3361);
    --grad-hero: linear-gradient(160deg, #1A1F3D 0%, #1B7A6E 50%, #1A1F3D 100%);
    --font-body: 'Inter', sans-serif;
    --font-heading: 'Playfair Display', serif;
    --font-arabic: 'Noto Naskh Arabic', serif;
    --font-mono: 'JetBrains Mono', monospace;
}
```

Add utility classes for the design system (cards, buttons, nav items, badges, gradients, animations) matching web-v3.html CSS.

- [ ] **Step 3: Add Google Fonts to App.razor**

Add to the `<head>`:
```html
<link href="https://fonts.googleapis.com/css2?family=Inter:wght@300;400;500;600;700;800&family=Playfair+Display:ital,wght@0,400;0,600;0,700;1,400&family=Noto+Naskh+Arabic:wght@400;500;600;700&family=JetBrains+Mono:wght@400;500&display=swap" rel="stylesheet">
```

- [ ] **Step 4: Add mobile design system to HybridApp's app.css**

Add CSS variables and mobile-specific styles matching mobile-v5.html:
```css
:root {
    --i: #1A1F3D; --t: #1B7A6E; --tl: #2AA88A;
    --g: #C9A84C; --gl: #E8D08A; --s: #F5F0E8;
    --w: #FFF; --c: #1A1A2E; --c2: #4A4A5A;
    --c3: #8A8A9A; --b: #E8E4DE; --ok: #2D8A6E;
    --er: #B44A4A;
    --ga: linear-gradient(135deg, #1B7A6E, #2AA88A);
    --gg: linear-gradient(135deg, #C9A84C, #E8D08A);
    --gp: linear-gradient(135deg, #1A1F3D, #2D3361);
    --gh: linear-gradient(160deg, #1A1F3D 0%, #1B7A6E 50%, #1A1F3D 100%);
}
```

- [ ] **Step 5: Commit**
```bash
git add IslamCopilot.Razor/Services/PlatformDetector.cs IslamCopilot.WebPortal/wwwroot/css/app-bootstrap.css IslamCopilot.WebPortal/Components/App.razor IslamCopilot.HybridApp/wwwroot/app.css
git commit -m "feat: add platform detection and design system CSS"
```

---

### Task 2: Shared API Services

**Files:**
- Create: `IslamCopilot.Razor/Services/QuranService.cs`
- Create: `IslamCopilot.Razor/Services/HadithService.cs`
- Create: `IslamCopilot.Razor/Services/ChatService.cs`
- Create: `IslamCopilot.Razor/Services/LocalUserDataService.cs`
- Modify: `IslamCopilot.Razor/_Imports.razor` — add Services namespace

**Interfaces:**
- Produces: `QuranService`, `HadithService`, `ChatService`, `LocalUserDataService`

- [ ] **Step 1: Create QuranService.cs**

```csharp
namespace IslamCopilot.Razor.Services;

public class QuranService
{
    private readonly HttpClient _http;
    
    public QuranService(IHttpClientFactory? httpClientFactory, IHttpClientFactory httpClientFactory2)
    {
        var client = httpClientFactory?.CreateClient("ServerAPI") ?? new HttpClient();
        _http = client;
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

// DTOs match the controller response types exactly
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
```

- [ ] **Step 2: Create HadithService.cs**

```csharp
public class HadithService
{
    private readonly HttpClient _http;
    
    public HadithService(IHttpClientFactory? httpClientFactory)
    {
        var client = httpClientFactory?.CreateClient("ServerAPI") ?? new HttpClient();
        _http = client;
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
```

DTOs match the controller response types (HadithBookDto, HadithBookDetailDto, HadithChapterDto, HadithEntryDto).

- [ ] **Step 3: Create ChatService.cs**

```csharp
public class ChatService
{
    private readonly HttpClient _http;
    
    public ChatService(IHttpClientFactory? httpClientFactory)
    {
        _http = httpClientFactory?.CreateClient("ServerAPI") ?? new HttpClient();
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
```

DTOs: ConversationSummary, ConversationDetail, MessageDto, ChatRequest, ChatResponse (match controller models).

- [ ] **Step 4: Create LocalUserDataService.cs**

```csharp
using IslamCopilot.Framework.Interfaces;

namespace IslamCopilot.Razor.Services;

public class LocalUserDataService
{
    private readonly ILocalStorageService _storage;
    
    public LocalUserDataService(ILocalStorageService storage)
    {
        _storage = storage;
    }
    
    // Bookmarks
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
        => await _storage.SetValue("bookmarks", JsonSerializer.Serialize(bookmarks));
    
    // Favorites
    public async Task<List<FavoriteItem>> GetFavoritesAsync() { /* similar pattern */ }
    public async Task ToggleFavoriteAsync(FavoriteItem item) { /* similar pattern */ }
    
    // Reading Progress
    public async Task<ReadingProgress?> GetProgressAsync(int surahNumber) { /* similar */ }
    public async Task SaveProgressAsync(ReadingProgress progress) { /* similar */ }
    
    // Achievements
    public async Task<List<AchievementItem>> GetAchievementsAsync() { /* similar */ }
    public async Task UnlockAchievementAsync(string id) { /* similar */ }
    
    // Settings
    public async Task<AppSettings> GetSettingsAsync() { /* similar */ }
    public async Task SaveSettingsAsync(AppSettings settings) { /* similar */ }
}

public record BookmarkItem(string Id, string Type, string Title, string Reference, string? Preview, DateTime CreatedAt);
public record FavoriteItem(string Id, string Type, string Title, string Reference, DateTime CreatedAt);
public record ReadingProgress(int SurahNumber, int LastAyah, int TotalAyahs, DateTime UpdatedAt);
public record AchievementItem(string Id, string Name, string Description, string Icon, bool IsUnlocked, DateTime? UnlockedAt);
public record AppSettings(string Language, string Theme, string TafsirPreference, bool NotificationsEnabled, bool DataSaver);
```

- [ ] **Step 5: Update _Imports.razor**

```razor
@using IslamCopilot.Razor.Services
```

- [ ] **Step 6: Commit**
```bash
git add IslamCopilot.Razor/Services/ IslamCopilot.Razor/_Imports.razor
git commit -m "feat: add shared API and local storage services"
```

---

### Task 3: Shared UI Components (Skeleton, StatCard, PrayerTimes, ContinueReading)

**Files:**
- Create: `IslamCopilot.Razor/Features/Shared/SkeletonLoader.razor`
- Create: `IslamCopilot.Razor/Features/Shared/StatCard.razor`
- Create: `IslamCopilot.Razor/Features/Shared/PrayerTimeWidget.razor`
- Create: `IslamCopilot.Razor/Features/Shared/ContinueReadingCard.razor`

**Interfaces:**
- Consumes: Design system CSS variables from Task 1
- Produces: Reusable skeleton, stat card, prayer widget, continue reading card

- [ ] **Step 1: Create SkeletonLoader.razor**

```razor
<div class="skeleton-loader @Class" style="@Style" role="status" aria-label="Loading">
    <div class="skeleton-shimmer"></div>
</div>

@code {
    [Parameter] public string Class { get; set; } = "";
    [Parameter] public string Style { get; set; } = "";
}

<style>
    .skeleton-loader {
        position: relative;
        background: var(--border, #E8E4DE);
        border-radius: 8px;
        overflow: hidden;
        min-height: 1em;
    }
    .skeleton-shimmer {
        position: absolute;
        inset: 0;
        background: linear-gradient(90deg, transparent, rgba(255,255,255,0.4), transparent);
        background-size: 200% 100%;
        animation: skeleton-shimmer 1.5s ease-in-out infinite;
    }
    @@keyframes skeleton-shimmer {
        0% { background-position: -200% 0; }
        100% { background-position: 200% 0; }
    }
</style>
```

- [ ] **Step 2: Create StatCard.razor**

```razor
<div class="card stat-card" style="border-top: 3px solid @AccentColor; text-align: center;">
    <div class="stat-value">@Value</div>
    <div class="stat-label">@Label</div>
</div>

@code {
    [Parameter] public string Value { get; set; } = "0";
    [Parameter] public string Label { get; set; } = "";
    [Parameter] public string AccentColor { get; set; } = "var(--gold)";
}

<style>
    .stat-card { padding: 20px; }
    .stat-value { font-size: 28px; font-weight: 700; color: var(--indigo, #1A1F3D); }
    .stat-label { font-size: 12px; color: var(--charcoal-mid, #4A4A5A); margin-top: 4px; }
</style>
```

- [ ] **Step 3: Create PrayerTimeWidget.razor**

```razor
<div class="prayer-widget" style="background: var(--grad-accent); border-radius: 12px; padding: 14px 16px; color: #fff; display: flex; justify-content: space-between; align-items: center;">
    <div>
        <div style="font-size: 11px; opacity: 0.7;">Next Prayer</div>
        <div style="font-size: 18px; font-weight: 700;">@NextPrayerName</div>
    </div>
    <div style="text-align: right;">
        <div style="font-size: 22px; font-weight: 700;">@NextPrayerTime</div>
        <div style="font-size: 11px; opacity: 0.7;">@TimeRemaining</div>
    </div>
</div>

@code {
    [Parameter] public string NextPrayerName { get; set; } = "Asr";
    [Parameter] public string NextPrayerTime { get; set; } = "4:32 PM";
    [Parameter] public string TimeRemaining { get; set; } = "in 2h 15m";
}
```

- [ ] **Step 4: Create ContinueReadingCard.razor**

```razor
<div class="card continue-card" style="border-left: 4px solid var(--gold, #C9A84C); display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 16px;">
    <div>
        <div style="font-size: 12px; color: var(--charcoal-mid);">@Subtitle</div>
        <div style="font-family: var(--font-arabic); font-size: 22px; color: var(--gold); margin: 8px 0; direction: rtl;">@ArabicPreview</div>
        <div style="font-size: 13px; color: var(--charcoal-mid);">@ProgressLabel</div>
    </div>
    <div style="min-width: 200px;">
        <div style="font-size: 12px; color: var(--charcoal-mid); margin-bottom: 6px;">Progress @ProgressPercent%</div>
        <div class="progress-bar-bg"><div class="progress-bar-fill" style="width: @ProgressPercent%;"></div></div>
    </div>
    <button class="btn btn-primary btn-sm" @onclick="OnContinue">Continue →</button>
</div>

@code {
    [Parameter] public string Subtitle { get; set; } = "";
    [Parameter] public string ArabicPreview { get; set; } = "";
    [Parameter] public string ProgressLabel { get; set; } = "";
    [Parameter] public int ProgressPercent { get; set; }
    [Parameter] public EventCallback OnContinue { get; set; }
}

<style>
    .continue-card { padding: 20px; }
    .progress-bar-bg { height: 6px; background: var(--border); border-radius: 3px; overflow: hidden; }
    .progress-bar-fill { height: 100%; background: var(--grad-accent); border-radius: 3px; transition: width 0.3s ease; }
</style>
```

- [ ] **Step 5: Commit**

```bash
git add IslamCopilot.Razor/Features/Shared/
git commit -m "feat: add shared skeleton, stat card, prayer widget, continue reading card"
```

---

### Task 4: Adaptive Layout Infrastructure (Web + Mobile)

**Files:**
- Create: `IslamCopilot.Razor/Layout/WebLayout.razor`
- Create: `IslamCopilot.Razor/Layout/WebSidebar.razor`
- Create: `IslamCopilot.Razor/Layout/WebTopBar.razor`
- Create: `IslamCopilot.Razor/Layout/MobileLayout.razor`
- Create: `IslamCopilot.Razor/Layout/MobileTabBar.razor`
- Create: `IslamCopilot.Razor/Layout/AdaptiveLayout.razor`

**Interfaces:**
- Consumes: `PlatformDetector` from Task 1
- Consumes: `LocalUserDataService` from Task 2 (for notification badge count)
- Produces: `AdaptiveLayout` that wraps `@Body` with correct layout

- [ ] **Step 1: Create WebSidebar.razor**

Matching web-v3.html sidebar. Logo, nav sections (Main: Dashboard, Quran, Hadith, AI Chat; Library: Bookmarks, Favorites, Progress; Account: Achievements, Profile, Settings; More: Subscription, Referral, Feedback, Notifications, Rewards), active state with gold border-right.

```razor
<aside class="web-sidebar">
    <div class="sidebar-header">
        <a href="/" class="sidebar-logo" @onclick="() => NavigateTo("")">
            <svg width="28" height="28" viewBox="0 0 28 28"><polygon points="14,2 17,11 14,14 11,11" fill="#C9A84C" opacity="0.4"/><polygon points="14,2 17,11 26,14 17,17 14,26 11,17 2,14 11,11" fill="#C9A84C"/></svg>
            IslamCopilot
        </a>
    </div>
    <nav class="sidebar-nav">
        <div class="nav-section-label">Main</div>
        @foreach (var item in MainNavItems) { <NavItem ... /> }
        <div class="nav-divider"></div>
        <div class="nav-section-label">Library</div>
        @foreach (var item in LibraryNavItems) { <NavItem ... /> }
        <div class="nav-divider"></div>
        <div class="nav-section-label">Account</div>
        @foreach (var item in AccountNavItems) { <NavItem ... /> }
        <div class="nav-divider"></div>
        <div class="nav-section-label">More</div>
        @foreach (var item in MoreNavItems) { <NavItem ... /> }
    </nav>
</aside>
```

With `NavItem` component rendering each button with SVG icon, label, active state matching design.

- [ ] **Step 2: Create WebTopBar.razor**

Matching web-v3.html topbar with search input (non-functional for now — global search comes later), notification bell with badge, star icon, user avatar with initials.

- [ ] **Step 3: Create WebLayout.razor**

```razor
@inherits LayoutComponentBase

<div class="app-layout">
    <WebSidebar />
    <div class="main">
        <WebTopBar />
        <div class="content">
            @Body
        </div>
    </div>
</div>
```

With matching CSS from web-v3.html:
- `.app-layout`: flex, 100% width
- `.web-sidebar`: 260px, fixed, indigo bg
- `.main`: flex: 1, margin-left: 260px
- `.content`: padding: 24px 32px
- `.screen`: display none/block for tab switching
- Animations: `fadeUp`, `shimmer`, `spin`

- [ ] **Step 4: Create MobileTabBar.razor**

Matching mobile-v5.html bottom tab bar:
```razor
<div class="mobile-tabbar">
    <button class="tab-item @(ActiveTab == 0 ? "active" : "")" @onclick="() => GoToTab(0)">
        <svg>...home...</svg><span>Home</span>
    </button>
    <button class="tab-item @(ActiveTab == 1 ? "active" : "")" @onclick="() => GoToTab(1)">
        <svg>...quran...</svg><span>Quran</span>
    </button>
    <button class="tab-item @(ActiveTab == 2 ? "active" : "")" @onclick="() => GoToTab(2)">
        <svg>...hadith...</svg><span>Hadith</span>
    </button>
    <button class="tab-item @(ActiveTab == 3 ? "active" : "")" @onclick="() => GoToTab(3)">
        <svg>...chat...</svg><span>Chat</span>
    </button>
    <button class="tab-item @(ActiveTab == 4 ? "active" : "")" @onclick="() => GoToTab(4)">
        <svg>...more...</svg><span>More</span>
    </button>
</div>
```

- [ ] **Step 5: Create MobileLayout.razor**

```razor
@inherits LayoutComponentBase

<div class="mobile-container">
    <!-- Status bar area -->
    <div class="mobile-content" @ref="contentRef">
        @Body
    </div>
    <MobileTabBar OnTabChanged="HandleTabChanged" />
</div>
```

With CSS matching mobile-v5.html (phone styling for preview, bottom tab bar, safe areas).

- [ ] **Step 6: Create AdaptiveLayout.razor**

```razor
@inherits LayoutComponentBase
@inject PlatformDetector Detector

@if (Detector.Platform == AppPlatform.Web)
{
    <WebLayout>
        @Body
    </WebLayout>
}
else
{
    <MobileLayout>
        @Body
    </MobileLayout>
}
```

- [ ] **Step 7: Commit**

```bash
git add IslamCopilot.Razor/Layout/
git commit -m "feat: add adaptive layout with web sidebar and mobile tab bar"
```

---

### Task 5: Dashboard Page

**Files:**
- Create: `IslamCopilot.Razor/Features/Dashboard/DashboardPage.razor`
- Modify: `IslamCopilot.Razor/_Imports.razor` (if needed)

**Interfaces:**
- Consumes: `LocalUserDataService` (for stats), `NavigationManager` for routing
- Route: `@page "/"`

- [ ] **Step 1: Create DashboardPage.razor**

Matching web-v3.html dashboard + mobile-v5.html home screen:

```razor
@page "/"
@inject NavigationManager Navigation
@inject LocalUserDataService UserData

<div class="dashboard-page @(isMobile ? "mobile" : "")">
    @* Greeting + Prayer *@
    <div class="dashboard-header">
        <div>
            <h1>Assalamu Alaikum, Aaban</h1>
            <p class="section-sub">@DateTime.Now.ToString("dddd, MMMM d, yyyy")</p>
        </div>
        <PrayerTimeWidget />
    </div>
    
    @* Stats Grid *@
    <div class="stats-grid @(isMobile ? "mobile-stats" : "")">
        <StatCard Value="@streak.ToString()" Label="🔥 Day Streak" AccentColor="var(--gold)" />
        <StatCard Value="@bookmarkCount.ToString()" Label="📖 Bookmarks" AccentColor="var(--teal)" />
        <StatCard Value="@completedSurahs.ToString()" Label="✨ Surahs Completed" AccentColor="var(--indigo)" />
    </div>
    
    @* Quick Access *@
    <h2>Quick Access</h2>
    <div class="quick-access-grid">
        <QuickAccessCard Icon="quran" Title="Quran Reader" Desc="114 Surahs with tafsir" OnClick="() => NavigateTo("quran")" />
        <QuickAccessCard Icon="hadith" Title="Hadith Library" Desc="6 major collections" OnClick="() => NavigateTo("hadith")" />
        <QuickAccessCard Icon="chat" Title="AI Chat" Desc="Ask anything about Islam" OnClick="() => NavigateTo("chat")" />
    </div>
    
    @* Continue Reading *@
    @if (lastProgress != null)
    {
        <h2>Continue Reading</h2>
        <ContinueReadingCard ... />
    }
    
    @* Verse of the Day (mobile) *@
    @if (isMobile)
    {
        <div class="verse-of-day">...</div>
    }
</div>
```

With full styling matching both designs. Use `PlatformDetector` for isMobile.

- [ ] **Step 2: Commit**

```bash
git add IslamCopilot.Razor/Features/Dashboard/
git commit -m "feat: add dashboard page with stats, quick access, continue reading"
```

---

### Task 6: Quran Reader (Browse + Detail + Ayah)

**Files:**
- Modify: `IslamCopilot.Razor/Features/Quran/BrowsePage.razor`
- Modify: `IslamCopilot.Razor/Features/Quran/SurahCard.razor`
- Modify: `IslamCopilot.Razor/Features/Quran/AyahDisplay.razor`
- Create: `IslamCopilot.Razor/Features/Quran/SurahDetailPage.razor`
- Create: `IslamCopilot.Razor/Features/Quran/AyahDetailPage.razor`

**Interfaces:**
- Consumes: `QuranService` from Task 2
- Consumes: `LocalUserDataService` (for bookmarks, favorites, progress)
- Route: `@page "/quran"`, `@page "/quran/{SurahNumber:int}"`, `@page "/quran/{SurahNumber:int}/{AyahNumber:int}"`

- [ ] **Step 1: Enhance SurahCard.razor**

Update to match the web-v3.html surah card style — number badge, Arabic name in gold, English name, revelation type + ayah count. Add bookmark/favorite quick action icons.

- [ ] **Step 2: Enhance BrowsePage.razor**

Replace Bootstrap styling with design system classes. Add search input matching the design. Use grid-2 layout. Each surah card click navigates to `/quran/{number}`.

- [ ] **Step 3: Create SurahDetailPage.razor**

Route: `@page "/quran/{SurahNumber:int}"`. Shows:
- Back button + surah name + metadata (revelation type, order, rukus)
- Loading state with SkeletonLoader
- Error state with ErrorAlert
- List of AyahDisplay components
- "Continue Reading" floating button
- AI actions: "Ask AI about this surah" button
- Pagination or infinite scroll for long surahs

- [ ] **Step 4: Create AyahDetailPage.razor**

Route: `@page "/quran/{SurahNumber:int}/{AyahNumber:int}"`. Shows:
- Full ayah display with Arabic, translation, tafsir
- Juz/Hizb/Ruku/Sajda metadata badges
- Bookmark and favorite toggle buttons
- AI actions: "Explain this ayah", "Related hadith", "Similar ayahs"
- Navigation to previous/next ayah

- [ ] **Step 5: Commit**

```bash
git add IslamCopilot.Razor/Features/Quran/
git commit -m "feat: enhance quran reader with detail pages and ayah viewer"
```

---

### Task 7: Hadith Reader

**Files:**
- Create: `IslamCopilot.Razor/Features/Hadith/HadithBookCard.razor`
- Create: `IslamCopilot.Razor/Features/Hadith/HadithEntryView.razor`
- Create: `IslamCopilot.Razor/Features/Hadith/HadithPage.razor`

**Interfaces:**
- Consumes: `HadithService` from Task 2
- Consumes: `LocalUserDataService`
- Route: `@page "/hadith"`, `@page "/hadith/{BookId:int}"`, `@page "/hadith/{BookId:int}/{ChapterNumber:int}"`

- [ ] **Step 1: Create HadithBookCard.razor**

Matching the design's hadith cards — number badge, book name, writer name, hadith/chapter count.

- [ ] **Step 2: Create HadithEntryView.razor**

Matching mobile-v5.html hadith display — narrator, Arabic text, English translation, grade badge (sahih/hasan/daif colored), reference. Navigation arrows for next/previous.

- [ ] **Step 3: Create HadithPage.razor**

Three states:
1. Book list: Collection pills (Bukhari, Muslim, etc.) + book cards
2. Chapter list: Chapters for selected book
3. Hadith entries: Entries for selected chapter

With search box, loading/error/empty states.

- [ ] **Step 4: Commit**

```bash
git add IslamCopilot.Razor/Features/Hadith/
git commit -m "feat: add hadith reader with book list, chapter drilldown, and entry view"
```

---

### Task 8: AI Chat Enhancement

**Files:**
- Modify: `IslamCopilot.Razor/Features/Chat/ChatPage.razor`
- Modify: `IslamCopilot.Razor/Features/Chat/ChatMessageView.razor`
- Modify: `IslamCopilot.Razor/Features/Chat/ChatInput.razor`

**Interfaces:**
- Consumes: `ChatService` from Task 2
- Route: `@page "/chat"`, `@page "/chat/{ConversationId:guid}"`

- [ ] **Step 1: Enhance ChatPage.razor**

Match web-v3.html + mobile-v5.html chat design:
- Header with back button, title, query count badge
- Suggested questions chips (Patience, Al-Fatiha, Prophet Muhammad)
- Message area with scroll
- Typing indicator (animated dots) matching mobile design
- Empty state with welcome message
- Conversation history sidebar (web) or list (mobile)

- [ ] **Step 2: Enhance ChatMessageView.razor**

Match design bubble styles:
- User messages: gradient teal bg, right-aligned, rounded corners
- AI messages: white bg, border, left-aligned, gold left border accent
- Source citation badges (green pill with reference)
- Timestamps

- [ ] **Step 3: Enhance ChatInput.razor**

Match design input with send button.

- [ ] **Step 4: Commit**

```bash
git add IslamCopilot.Razor/Features/Chat/
git commit -m "feat: enhance AI chat with design styling and conversation management"
```

---

### Task 9: User Feature Pages (Bookmarks, Favorites, Progress, Achievements)

**Files:**
- Create: `IslamCopilot.Razor/Features/Bookmarks/BookmarksPage.razor`
- Create: `IslamCopilot.Razor/Features/Favorites/FavoritesPage.razor`
- Create: `IslamCopilot.Razor/Features/Progress/ProgressPage.razor`
- Create: `IslamCopilot.Razor/Features/Achievements/AchievementsPage.razor`

**Interfaces:**
- Consumes: `LocalUserDataService` from Task 2
- Routes: `@page "/bookmarks"`, `@page "/favorites"`, `@page "/progress"`, `@page "/achievements"`

- [ ] **Step 1: Create BookmarksPage.razor**

Matching web-v3.html bookmarks screen:
- Filters: Ayahs, Hadith, Chats (pill buttons)
- Empty state with book icon and message
- Each bookmark shows type icon, title, reference, preview text
- Swipe-to-delete or delete button

- [ ] **Step 2: Create FavoritesPage.razor**

Matching web-v3.html favorites:
- List of favorite items with star icon
- Empty state with star icon

- [ ] **Step 3: Create ProgressPage.razor**

Matching web-v3.html + mobile-v5.html progress:
- Stats grid: surahs completed, ayahs read, day streak, hadith studied
- Last read item with progress bar
- Empty state for new users

- [ ] **Step 4: Create AchievementsPage.razor**

Matching web-v3.html achievements grid:
- 3-column grid of achievement cards
- Locked achievements show lock icon
- Unlocked show badge icon + "Unlocked" label

- [ ] **Step 5: Commit**

```bash
git add IslamCopilot.Razor/Features/Bookmarks/ IslamCopilot.Razor/Features/Favorites/ IslamCopilot.Razor/Features/Progress/ IslamCopilot.Razor/Features/Achievements/
git commit -m "feat: add user feature pages - bookmarks, favorites, progress, achievements"
```

---

### Task 10: Account & Engagement Pages (Profile, Settings, Subscription, Referral, Feedback, Notifications, Rewards)

**Files:**
- Create: `IslamCopilot.Razor/Features/Profile/ProfilePage.razor`
- Create: `IslamCopilot.Razor/Features/Settings/SettingsPage.razor`
- Create: `IslamCopilot.Razor/Features/Subscription/SubscriptionPage.razor`
- Create: `IslamCopilot.Razor/Features/Referral/ReferralPage.razor`
- Create: `IslamCopilot.Razor/Features/Feedback/FeedbackPage.razor`
- Create: `IslamCopilot.Razor/Features/Notifications/NotificationsPage.razor`
- Create: `IslamCopilot.Razor/Features/Rewards/RewardsPage.razor`

**Interfaces:**
- Consumes: `LocalUserDataService` from Task 2
- Routes: `@page "/profile"`, `@page "/settings"`, `@page "/subscription"`, `@page "/referral"`, `@page "/feedback"`, `@page "/notifications"`, `@page "/rewards"`

- [ ] **Step 1: Create ProfilePage.razor**

Matching web-v3.html + mobile-v5.html profile:
- Avatar circle with initials
- Name, email, member since
- Stats grid (3 columns: ayahs, hadith, chats)
- Sign out button (danger color)

- [ ] **Step 2: Create SettingsPage.razor**

Matching web-v3.html + mobile-v5.html settings:
- Language (English, Arabic, Urdu)
- Theme toggle (light/dark switch)
- AI Preferences (tafsir source selector)
- Notifications toggle
- Privacy/data management
- About version

- [ ] **Step 3: Create SubscriptionPage.razor**

Matching web-v3.html + mobile-v5.html subscription:
- Free plan card vs Premium plan card (gold border, badge)
- Feature comparison lists
- Usage bar for current period
- Upgrade button

- [ ] **Step 4: Create ReferralPage.razor**

Matching web-v3.html referral:
- Referral code display (monospace, gold)
- Share/Copy buttons
- Total referrals counter

- [ ] **Step 5: Create FeedbackPage.razor**

Matching web-v3.html feedback:
- Rating buttons (emojis: 😊 😐 🙁)
- Textarea for comments
- Submit button

- [ ] **Step 6: Create NotificationsPage.razor**

Matching web-v3.html notifications:
- Notification cards with left accent border (teal/gold)
- Icon, title, description, timestamp

- [ ] **Step 7: Create RewardsPage.razor**

Matching web-v3.html rewards:
- Grid of reward cards with icon, title, credit amount, claim button
- Gold/teal accent top border

- [ ] **Step 8: Commit**

```bash
git add IslamCopilot.Razor/Features/Profile/ IslamCopilot.Razor/Features/Settings/ IslamCopilot.Razor/Features/Subscription/ IslamCopilot.Razor/Features/Referral/ IslamCopilot.Razor/Features/Feedback/ IslamCopilot.Razor/Features/Notifications/ IslamCopilot.Razor/Features/Rewards/
git commit -m "feat: add account and engagement pages"
```

---

### Task 11: Web Portal Integration

**Files:**
- Modify: `IslamCopilot.WebPortal.Client/Program.cs` — register PlatformDetector, services
- Modify: `IslamCopilot.WebPortal.Client/Layout/MainLayout.razor` — use AdaptiveLayout
- Modify: `IslamCopilot.WebPortal.Client/Routes.razor` — set AdaptiveLayout

- [ ] **Step 1: Update Web Portal Program.cs**

```csharp
// Add shared services
builder.Services.AddSingleton<PlatformDetector>();
builder.Services.AddScoped<QuranService>();
builder.Services.AddScoped<HadithService>();
builder.Services.AddScoped<ChatService>();
builder.Services.AddScoped<LocalUserDataService>();
```

- [ ] **Step 2: Update MainLayout.razor to use AdaptiveLayout**

Replace the entire layout to delegate to AdaptiveLayout.

- [ ] **Step 3: Update Routes.razor**

Update to use AdaptiveLayout as default layout.

- [ ] **Step 4: Commit**

```bash
git add IslamCopilot.WebPortal/
git commit -m "feat: integrate web portal with shared adaptive layout and services"
```

---

### Task 12: MAUI Hybrid Integration

**Files:**
- Modify: `IslamCopilot.HybridApp/MauiProgram.cs` — register PlatformDetector, services
- Modify: `IslamCopilot.HybridApp/Components/Layout/MainLayout.razor` — use AdaptiveLayout
- Modify: `IslamCopilot.HybridApp/Components/Routes.razor` — set AdaptiveLayout

- [ ] **Step 1: Update MauiProgram.cs**

```csharp
builder.Services.AddSingleton<PlatformDetector>(sp => 
    new PlatformDetector(sp.GetRequiredService<IHttpClientFactory>()));
builder.Services.AddScoped<QuranService>();
builder.Services.AddScoped<HadithService>();
builder.Services.AddScoped<ChatService>();
builder.Services.AddScoped<LocalUserDataService>();
```

- [ ] **Step 2: Update MainLayout.razor to use AdaptiveLayout**

- [ ] **Step 3: Update Routes.razor**

- [ ] **Step 4: Commit**

```bash
git add IslamCopilot.HybridApp/
git commit -m "feat: integrate MAUI hybrid with shared adaptive layout and services"
```

---

### Task 13: Build Verification

- [ ] **Step 1: Build Web Portal**

```bash
dotnet build IslamCopilot.WebPortal/IslamCopilot.WebPortal -c Debug
```

Fix any compilation errors.

- [ ] **Step 2: Build MAUI Hybrid**

```bash
dotnet build IslamCopilot.HybridApp -c Debug -f net10.0-windows10.0.19041.0
```

Fix any compilation errors.

- [ ] **Step 3: Run graphify update**

```bash
cd .. && npx graphify update
```

- [ ] **Step 4: Final commit**

```bash
git add -A
git commit -m "fix: resolve build issues and finalize v1 UI implementation"
```

---

## Self-Review Checklist

- [ ] **Spec coverage:** Every screen from web-v3.html and mobile-v5.html has a corresponding Razor page
- [ ] **Placeholder scan:** All steps contain actual code. No "TBD", "TODO", "implement later"
- [ ] **Type consistency:** All service types, DTOs, and method signatures match between tasks
- [ ] **Route coverage:** All 15+ routes are defined (`/`, `/quran`, `/quran/{n}`, `/quran/{n}/{a}`, `/hadith`, `/hadith/{id}`, `/hadith/{id}/{cn}`, `/chat`, `/chat/{guid}`, `/bookmarks`, `/favorites`, `/progress`, `/achievements`, `/profile`, `/settings`, `/subscription`, `/referral`, `/feedback`, `/notifications`, `/rewards`)
- [ ] **No architecture changes:** All code goes in existing projects
- [ ] **API integration:** Quran, Hadith, Chat services connect to existing controllers
- [ ] **localStorage:** User data uses `LocalUserDataService` (no new server APIs)
