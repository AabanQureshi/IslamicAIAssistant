# IslamCopilot V1 — UI Implementation Design

## Overview

Implement the full MVP V1 UI for IslamCopilot across Blazor Web (WASM) and MAUI Hybrid (BlazorWebView) platforms, sharing as much UI code as possible through `IslamCopilot.Platform\IslamCopilot.Razor` while allowing platform-specific layout wrappers.

**Design files**: `Design/web-v3.html` (web sidebar layout), `Design/mobile-v5.html` (phone UI with auth/onboarding/tabs)

---

## 1. Design System

Extracted from the HTML designs as the single source of truth:

### Colors
| Token | Value | Usage |
|-------|-------|-------|
| `--indigo` | `#1A1F3D` | Primary dark, sidebar bg, headings |
| `--teal` | `#1B7A6E` | Primary accent, buttons, active states |
| `--teal-light` | `#2AA88A` | Teal gradient endpoint |
| `--gold` | `#C9A84C` | Secondary accent, highlights, Arabic text |
| `--gold-light` | `#E8D08A` | Gold gradient endpoint |
| `--sand` | `#F5F0E8` | Page background |
| `--white` | `#FFFFFF` | Cards, surfaces |
| `--charcoal` | `#1A1A2E` | Body text |
| `--charcoal-mid` | `#4A4A5A` | Secondary text |
| `--charcoal-light` | `#8A8A9A` | Placeholder, tertiary |
| `--border` | `#E8E4DE` | Borders, dividers |

### Gradients
- `--grad-accent`: `linear-gradient(135deg, #1B7A6E, #2AA88A)` — buttons, avatars, progress
- `--grad-gold`: `linear-gradient(135deg, #C9A84C, #E8D08A)` — premium badges, gold CTAs
- `--grad-primary`: `linear-gradient(135deg, #1A1F3D, #2D3361)` — mobile onboarding cards
- `--grad-hero`: `linear-gradient(160deg, #1A1F3D 0%, #1B7A6E 50%, #1A1F3D 100%)` — splash screen

### Typography
| Family | Usage |
|--------|-------|
| `Inter` (300–800) | Body, UI elements, navigation |
| `Playfair Display` (400, 600, 700) | Headings, logo |
| `Noto Naskh Arabic` (400–700) | Arabic Quran/Hadith text |
| `JetBrains Mono` (400, 500) | Code, referral codes, citations |

### Spacing
- 4px grid system (4, 8, 12, 16, 20, 24, 28, 32, 36, 40, 48, 64)
- Card padding: 16px/20px
- Content padding: 24px 32px (web), 16px 20px (mobile)

### Effects
- Card radius: 12px, border: 1px solid `--border`
- Card hover: `box-shadow: 0 4px 12px rgba(26,31,61,0.06)`
- Button radius: 8px
- Animation: `fadeUp` (opacity + translateY 12px, 300ms)

---

## 2. Architecture: Hybrid Shared Components

The UX Pro Max rule says **Hybrid first** — the same Blazor components render on both Web and MAUI.

```
IslamCopilot.Platform/
├── IslamCopilot.Razor/               # Shared UI components (BOTH platforms)
│   ├── Features/
│   │   ├── Shared/                   # LoadingState, ErrorAlert, EmptyState
│   │   ├── Auth/                     # Auth forms (shared logic)
│   │   ├── Dashboard/               # Dashboard widgets
│   │   ├── Quran/                   # BrowsePage, SurahCard, AyahDisplay, SurahDetail
│   │   ├── Hadith/                  # Hadith pages
│   │   ├── Chat/                    # ChatPage, ChatInput, ChatMessageView
│   │   ├── Bookmarks/              # Bookmark management
│   │   ├── Favorites/              # Favorites
│   │   ├── Progress/              # Reading progress
│   │   ├── Achievements/          # Achievements grid
│   │   ├── Profile/              # Profile page
│   │   ├── Settings/             # Settings page
│   │   ├── Subscription/         # Subscription/plans
│   │   ├── Referral/             # Referral code
│   │   ├── Feedback/             # Feedback form
│   │   ├── Notifications/        # Notifications list
│   │   └── Rewards/              # Rewards cards
│   ├── Layout/
│   │   ├── WebLayout.razor         # Web sidebar layout
│   │   ├── MobileLayout.razor      # Mobile tab-bar layout
│   │   └── AdaptiveLayout.razor    # Detects platform, delegates
│   └── Services/
│       ├── PlatformDetector.cs      # Detects Web vs Mobile
│       └── LocalStorageService.cs   # Already in Client.Shared
├── IslamCopilot.Client.Shared/     # Shared services (HttpClient, extensions)
└── IslamCopilot.ServiceContracts/  # DTOs, models
```

### Platform Detection

A simple `PlatformDetector` service determines the rendering context:

```csharp
public enum AppPlatform { Web, Mobile }
public class PlatformDetector
{
    public AppPlatform Platform { get; }
    public PlatformDetector(IHttpClientFactory? httpFactory = null)
    {
        // MAUI Hybrid has IHttpClientFactory, WASM doesn't
        Platform = httpFactory is not null ? AppPlatform.Mobile : AppPlatform.Web;
    }
}
```

Registered differently per project:
- **Web**: `builder.Services.AddSingleton(new PlatformDetector(null))` → `AppPlatform.Web`
- **MAUI**: `builder.Services.AddSingleton<PlatformDetector>()` → resolves `IHttpClientFactory` → `AppPlatform.Mobile`

The `AdaptiveLayout.razor` component uses this to render `WebLayout` or `MobileLayout`.

### Routing

Web routes (WASM): `@page "/"`, `@page "/quran"`, `@page "/hadith"`, `@page "/chat"`, etc.
Mobile routes: same routes, rendered inside `MobileLayout` with tab bar.

---

## 3. Web Portal — Layout Design (matches web-v3.html)

### Structure
```
┌─────────────────────────────────────────────┐
│  Sidebar (260px, fixed)  │ TopBar (sticky)  │
│                          ├──────────────────┤
│  Logo: IslamCopilot      │ Search + Icons   │
│  ───────                 │                  │
│  MAIN                    │ Content Area     │
│  ▸ Dashboard             │ (scrollable)     │
│  ▸ Quran                │                  │
│  ▸ Hadith               │                  │
│  ▸ AI Chat              │  Screen pages    │
│  ───────                 │  render here     │
│  LIBRARY                 │                  │
│  ▸ Bookmarks            │                  │
│  ▸ Favorites            │                  │
│  ▸ Progress             │                  │
│  ───────                 │                  │
│  ACCOUNT                 │                  │
│  ▸ Achievements         │                  │
│  ▸ Profile              │                  │
│  ▸ Settings             │                  │
│  ───────                 │                  │
│  MORE                    │                  │
│  ▸ Subscription         │                  │
│  ▸ Referral             │                  │
│  ▸ Feedback             │                  │
│  ▸ Notifications        │                  │
│  ▸ Rewards              │                  │
└─────────────────────────────────────────────┘
```

### Navigation
- Sidebar items navigate to routes via `NavigationManager.NavigateTo()`
- Active item highlighted with gold accent (`border-right: 3px solid #C9A84C`)
- TopBar: global search, notification bell (with badge), rewards icon, user avatar

### Page: Dashboard (`/`)
- Greeting + prayer time widget
- 3 stat cards (day streak, bookmarks, surahs completed)
- Quick access grid (Quran, Hadith, AI Chat)
- Continue Reading card with progress bar

### Page: Quran (`/quran`)
- Back button + title
- Search input for surahs
- Grid of 114 surah cards (number, Arabic name, English name, revelation type, ayah count)
- Click → Surah detail view with ayahs list + pagination

### Page: Hadith (`/hadith`)
- Back button + title
- Collection filter pills (Bukhari, Muslim, Tirmidhi, Abu Dawud, Nasai, Ibn Majah)
- Book cards grid
- Click → Chapter list → Hadith entries

### Page: AI Chat (`/chat`)
- Back button + title + query count
- Suggested questions chips
- Message area (user bubbles teal-right, AI bubbles white-left with gold border)
- Chat input with send button

### Pages: Bookmarks, Favorites, Progress, Achievements, Profile, Settings, Subscription, Referral, Feedback, Notifications, Rewards
- Each matches the corresponding section from web-v3.html
- Shared components for empty states, loading, error handling
- All user data stored in `localStorage` for MVP V1

---

## 4. MAUI Hybrid — Mobile Layout Design (matches mobile-v5.html)

### Structure
```
┌───────────────────┐
│  Dynamic Island   │  (status bar)
├───────────────────┤
│                   │
│  Screen Content   │  (scrollable)
│  (one of 5 tabs) │
│                   │
├───────────────────┤
│  Tab Bar (64px)   │
│ Home│Qrn│Hdth│Chat│More│
└───────────────────┘
```

### Overlay Screens (slide-up panels)
- **Splash** (auto-dismiss 3s) → layered over everything
- **Auth** (Welcome → Sign In → Sign Up → Forgot Password → Reset Sent)
- **Onboarding** (Language → Interests → Level → Notifications → Ready)
- **Sub-screens** (Bookmarks, Favorites, Progress, etc.) — push from right

### Tab Screens
| Tab | Route | Content |
|-----|-------|---------|
| Home | `/` | Greeting, prayer widget, stat cards, quick links, continue reading, verse of day |
| Quran | `/quran` | Surah search + list (same shared component as web) |
| Hadith | `/hadith` | Collection pills + hadith cards (same shared component) |
| Chat | `/chat` | Chat interface (same shared component as web) |
| More | `/more` | 12-item grid: Bookmarks, Favorites, Progress, Achievements, Profile, Settings, Referral, Subscription, Feedback, Notifications, Rewards, Offline |

### Navigation
- 5 bottom tabs with SVG icons
- Active tab: teal color
- Tab content slides horizontally via CSS transform (`translateX(-n*100%)`)
- Deep sub-screens slide in as overlays (the `subSc` overlay pattern)

---

## 5. Implementation Phases

### Phase 1: Foundation
1. Add CSS variables and design tokens to `app.css` (Web) and `tailwind.config.js` (Mobile)
2. Create `WebLayout.razor` — sidebar + topbar matching web-v3.html
3. Create `MobileLayout.razor` — tab bar matching mobile-v5.html
4. Create `AdaptiveLayout.razor` — platform detection + layout delegation
5. Update `Routes.razor` to use adaptive layout
6. Build Dashboard page with stats, prayer times, quick access

### Phase 2: Core Knowledge Screens
1. Enhance Quran reader — surah list → surah detail with ayahs → ayah with tafsir
2. Build Hadith reader — book list → chapters → hadith entries with navigation
3. Enhance AI Chat — conversation history, streaming, suggested questions

### Phase 3: User Features
1. Bookmarks (CRUD via localStorage, shared across platforms)
2. Favorites (same pattern)
3. Reading Progress (track per surah)
4. Achievements (badge grid with lock/unlock state)

### Phase 4: Account & Engagement
1. Profile page with stats
2. Settings (language, theme, toggles)
3. Subscription/plans comparison
4. Referral system
5. Feedback form
6. Notifications list
7. Rewards with claim buttons

### Phase 5: Mobile-Specific Flows
1. Splash screen (auto-dismiss)
2. Auth flow (sign in, sign up, forgot password)
3. Onboarding flow (4 steps)
4. Offline reading (SQLite for mobile)

---

## 6. Data Storage Strategy

| Data Type | Storage | API |
|-----------|---------|-----|
| Quran surahs | API fetch | `GET /api/quran/surahs` |
| Quran ayahs | API fetch | `GET /api/quran/surahs/{n}` |
| Hadith books | API fetch | `GET /api/hadith/books` |
| Hadith entries | API fetch | `GET /api/hadith/books/{id}/chapters/{cn}` |
| Chat responses | API fetch | `POST /api/chat/{id}/complete` |
| Conversations | API fetch | `GET/POST/DELETE /api/conversations` |
| Bookmarks | localStorage | — |
| Favorites | localStorage | — |
| Reading Progress | localStorage | — |
| Achievements | localStorage | — |
| User Preferences | localStorage | — |
| Notifications | localStorage | — |
| Referral data | localStorage | — |
| Rewards | localStorage | — |

---

## 7. Shared Service Layer

Create API service classes in `IslamCopilot.Client.Shared/Services/`:

```csharp
public class QuranService
{
    private readonly HttpClient _http;
    public Task<List<SurahDto>> GetSurahsAsync();
    public Task<SurahDetailDto> GetSurahAsync(int number, string lang = "en");
    public Task<AyahDetailDto> GetAyahAsync(int surah, int ayah, string lang = "en");
}

public class HadithService
{
    public Task<List<HadithBookDto>> GetBooksAsync();
    public Task<HadithBookDetailDto> GetBookAsync(int id);
    public Task<List<HadithEntryDto>> GetChapterAsync(int bookId, int chapter);
    public Task<List<HadithEntryDto>> SearchAsync(string q, int? bookId = null);
}

public class ChatService
{
    public Task<List<ConversationSummary>> GetConversationsAsync(string? userId = null);
    public Task<ConversationDetail> GetConversationAsync(Guid id);
    public Task<ConversationSummary> CreateConversationAsync(string userId, string? title);
    public Task DeleteConversationAsync(Guid id);
    public Task<string> ChatCompleteAsync(Guid conversationId, string message);
}
```

---

## 8. Files to Create/Modify

### New Shared Components (IslamCopilot.Razor)
- `Features/Dashboard/DashboardPage.razor`
- `Features/Hadith/HadithPage.razor`
- `Features/Hadith/HadithBookCard.razor`
- `Features/Hadith/HadithEntryView.razor`
- `Features/Bookmarks/BookmarksPage.razor`
- `Features/Favorites/FavoritesPage.razor`
- `Features/Progress/ProgressPage.razor`
- `Features/Achievements/AchievementsPage.razor`
- `Features/Profile/ProfilePage.razor`
- `Features/Settings/SettingsPage.razor`
- `Features/Subscription/SubscriptionPage.razor`
- `Features/Referral/ReferralPage.razor`
- `Features/Feedback/FeedbackPage.razor`
- `Features/Notifications/NotificationsPage.razor`
- `Features/Rewards/RewardsPage.razor`
- `Layout/AdaptiveLayout.razor`
- `Layout/WebLayout.razor`
- `Layout/MobileLayout.razor`
- `Layout/NavSidebar.razor`
- `Layout/TopBar.razor`
- `Layout/MobileTabBar.razor`
- `Services/PlatformDetector.cs`
- `Services/QuranService.cs`
- `Services/HadithService.cs`
- `Services/ChatService.cs`
- `Services/LocalBookmarkService.cs`
- `Services/LocalProgressService.cs`

### Modify Existing
- `IslamCopilot.WebPortal.Client/Layout/MainLayout.razor` → use `AdaptiveLayout`
- `IslamCopilot.WebPortal.Client/Routes.razor` → add all routes
- `IslamCopilot.HybridApp/Components/Layout/MainLayout.razor` → use `AdaptiveLayout`
- `IslamCopilot.HybridApp/MauiProgram.cs` → register PlatformDetector
- `IslamCopilot.WebPortal.Client/Program.cs` → register PlatformDetector

### CSS/Styling
- `IslamCopilot.WebPortal/wwwroot/css/app.css` → add design system CSS variables
- `IslamCopilot.HybridApp/Resources/Raw/app.css` → add mobile design system
- `IslamCopilot.HybridApp/tailwind.config.js` → add design system tokens

---

## 9. Key Implementation Decisions

1. **No new project files** — everything goes in existing projects (`IslamCopilot.Razor`, `Client.Shared`, `WebPortal.Client`, `HybridApp`)
2. **Same Blazor components** for both platforms — only the layout wrapper changes
3. **CSS variables** for theming — the web design's CSS is the source of truth; Mobile maps to Tailwind classes
4. **localStorage first** for user data — server API persistence deferred to V2
5. **Splash/auth/onboarding** are mobile-only overlays (not shown on web)
6. **AI Chat already works** — existing `ChatPage` connects to `POST /api/chat/{id}/complete`
7. **Quran already works** — existing `BrowsePage` connects to `GET /api/quran/surahs`
