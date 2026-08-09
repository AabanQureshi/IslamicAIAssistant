# UI + Auth Audit — 2026-08-04

Consolidated report from four parallel subagent audits (auth flow, WebPortal UI/UX, MAUI app, WebAPI<>UI contract alignment). Prioritized. All findings verified against source by the audit agents; the auth+Program.cs items below were re-verified by me directly.

## Context that matters

- The app runs as a **self-contained Blazor Web App** (`IslamCopilot.WebPortal`). Pages inject `ServiceContracts` interfaces and resolve **in-process `ServerDataService` implementations** — they do NOT call the WebAPI over HTTP. The JWT WebAPI is a separate, currently **latent** host (see §4).
- Identity uses **cookie auth** on the WebPortal (Identity `ApplicationScheme`). JWT on the WebAPI.
- Render mode is gated in `App.razor`: `HttpContext.AcceptsInteractiveRouting() ? InteractiveAuto : null`. Identity pages (`/Account/*`) that use `SignInManager`/`HttpContext` **must stay static SSR**.

---

## 1. AUTH — BROKEN (blocking)

| # | Issue | Location | Impact |
|---|-------|----------|--------|
| A1 | `app.MapAdditionalIdentityEndpoints()` is **commented out** | `IslamCopilot.WebPortal/IslamCopilot.WebPortal/Program.cs:134` (dev tree) | Every Identity **POST endpoint** the UI renders 404s: Google login (`Account/PerformExternalLogin`), `Account/Logout`, confirmation callbacks. Google login is dead even when configured. **Highest-leverage one-line fix.** |
| A2 | Missing `builder.Services.AddAuthorization()` | `WebPortal/Program.cs` (only `AddCascadingAuthenticationState` + `AddAuthentication` + `AddIdentityCore` are present) | `AuthorizeRouteView` (client `Routes.razor:3`) resolves `IAuthorizationService` for any `[Authorize]` page → runtime "No service for type 'IAuthorizationService'" on first protected navigation. |
| A3 | Register dead-end: no `Register.razor` | `Login.razor:49` links `Account/Register`; nothing implements it | `RequireConfirmedAccount = true` (`Program.cs:66`) makes registration mandatory for login → **a new user cannot create an account at all.** |
| A4 | Missing Identity pages referenced/redirected but absent | `Login.razor:46/49/52/101/107` | `Account/ForgotPassword`, `Account/Register`, `Account/ResendEmailConfirmation`, `Account/LoginWith2fa`, `Account/Lockout` — all 404. Only `Login.razor` exists under `Components/Account/Pages/`. |
| A5 | No logout, no login affordance in the **live** layout | `Layout/Sidebar.razor:37-47` (Authorized-only), `TopBar.razor` | The only logout lives in dead `NavMenu.razor:59`. An anonymous user on the app sees **no login entry point**; an authed user **cannot sign out**. |
| A6 | Email sender is a **logging stub** | `WebPortal/Program.cs:73-77` → `LoggingEmailSender` | Confirm/reset emails never delivered → registration and password-reset are non-functional even after pages exist. Needs real SMTP config or a dev-link sender. |
| A7 | Login page has no `[ExcludeFromInteractiveRouting]` | `Login.razor` | `SignInManager`+`HttpContext` only valid under static SSR. Latent: any future `AcceptsInteractiveRouting()` path change breaks login with NRE. All Identity pages should be pinned static. |
| A8 | Lockout disabled | `Login.razor:92` `lockoutOnFailure: false` | No brute-force/credential-stuffing threshold. Security gap. |
| A9 | Login page is **Bootstrap**, rest of app is **Tailwind** | `Login.razor`, `StatusMessage.razor`, `ExternalLoginPicker.razor` | Visual mismatch — auth area looks like a template, not the product. |

### WHAT MUST BE BUILT (auth, ordered)
1. Uncomment `MapAdditionalIdentityEndpoints()`; add `AddAuthorization()`.
2. Scaffold Identity pages in `Components/Account/Pages/`: `Register`, `RegisterConfirmation`, `ForgotPassword`, `ForgotPasswordConfirmation`, `ResetPassword`, `ResetPasswordConfirmation`, `ResendEmailConfirmation`, `LoginWith2fa`, `LoginWithRecoveryCode`, `Lockout`, `AccessDenied`. Each `@attribute [ExcludeFromInteractiveRouting]`, static SSR pattern (mirror `Login.razor`).
3. Wire Logout form + Login/Register links into the live `Sidebar.razor` (`Authorized`/`NotAuthorized`), delete dead `NavMenu.razor` usage.
4. Restyle the auth pages to the Tailwind design system (tokens: `bg-sand`, `text-charcoal`, `bg-indigo`, teal accent, `font-display`).
5. Wire a real `IEmailSender` (SMTP) or a dev echo-link sender so confirm/reset work.
6. Consider `lockoutOnFailure: true` + a CAPTCHA note.

---

## 2. WebPortal UI — HIGH-SEVERITY BUGS

Verified by reading layout + pages. Design token system is genuinely strong (indigo/teal/gold/sand, Playfair+Inter+Noto Naskh, `rounded-xl/2xl`, `prefers-reduced-motion`, global `:focus-visible`). Dragged down by wiring gaps:

| # | Issue | Location | Severity |
|---|-------|----------|----------|
| U1 | **Mobile nav is unreachable.** `TopBar` hamburger calls `OnToggleMenu`, `MainLayout` renders `<Sidebar/>`/`<TopBar/>` with **no callbacks**; `Sidebar.Open` is never set; `-translate-x-full` vs `translate-x-0` Tailwind conflict means drawer rarely shows | `MainLayout.razor:4-7`, `TopBar.razor:3-4`, `Sidebar.razor:1,51-53` | CRITICAL |
| U2 | Chat stream scrolls the **page**, not the panel: `ScrollToBottom()` uses `window.scrollTo` while `scrollContainer` ref is captured but unused | `ChatPage.razor:20,69,140-144` | CRITICAL |
| U3 | Bookmarks tabs are **decorative**: `SetTab` reloads all bookmarks regardless of filter | `Bookmarks.razor:53,75` | HIGH |
| U4 | Subscription "Upgrade" `PlanCard` rendered without `OnAction` → CTA does nothing | `Subscription.razor:19-25` | HIGH |
| U5 | `@onkeydown:preventDefault="true"` unconditional → **Tab key trapped** in chat composer | `ChatComposer.razor:7-8` | HIGH (a11y) |
| U6 | Theme toggle toggles `documentElement.classList` but **zero `dark:` variants exist** → fake control | `Settings.razor:23-27` | HIGH |
| U7 | Gold-on-white text fails contrast: `arabic-gold` (#C9A84C) ≈ 2.27:1 (large-text 3:1 fails); citation text 2.2:1 | `QuranReader.razor:34`, `SurahCard.razor:7`, `HadithCard.razor:15`, `CitationChip.razor:2` | HIGH (a11y) |
| U8 | Dashboard "Continue Reading" card is **fabricated**: hardcoded `" اقرأ"`, `Percent=35`, no ordering | `Dashboard.razor:104-110` | HIGH |
| U9 | Landing claims "All 16 Features", renders **6** cards | `Landing.razor:82,86-105` | MEDIUM |
| U10 | 4 of 6 `SettingRow`s have no `OnClick` but always render chevron+button → dead-end affordance | `Settings.razor:8-14` | MEDIUM |
| U11 | Newsletter form fully non-functional (no bind, no handler) | `Landing.razor:233-237` | MEDIUM |
| U12 | Bare `catch { }` conflates API error with "no results" empty state | `QuranIndex.razor:46`, `HadithReader.razor:45`, `QuranReader.razor:73` | MEDIUM |
| U13 | `Favorites.razor:32` renders raw `@f.SourceId` as the title | MEDIUM |
| U14 | `Progress.razor:69` `.Max()` throws on empty list | LOW |
| U15 | `RedirectToLogin.razor:6` builds a **relative** `Account/Login` — can resolve to `/app/Account/Login` and 404 | LOW but user-visible |
| U16 | `Avatar` `aria-label` on `div` without `role`; `AppModal` no focus trap/initial focus | LOW (a11y) |
| U17 | Hamburger uses `IconName="home"` (no menu icon in catalog) | `TopBar.razor:5` | LOW |
| U18 | Hardcoded `"AR"` avatar initials, `fill="#C9A84C"` inline instead of tokens | `Sidebar.razor:5`, `TopBar.razor:13`, `Landing.razor:13` | LOW |
| U19 | `ProgressBar.razor:8` `class="h-@Height"` — purged by Tailwind JIT if literal not present | LOW |
| U20 | Dead weight: `NavMenu.razor` (unreferenced), `Auth.razor` demo page, `Home.razor` shim | LOW |
| U21 | `Feedback.razor:41-47` no error handling/loading on submit; bare-number rating | MEDIUM |

**Top 5 to fix before launch:** mobile nav reachability → chat scroll → bookmark tabs → subscription CTA → composer keyboard trap.

---

## 3. MAUI APP — TEMPLATE, NOT A PRODUCT

`IslamCopilot.MauiNativeApp` is the **untouched .NET MAUI template**:

- **C1.** Only `Home` + `About` (dotnet-bot images, "Cute dot net bot"). No Islamic content, no chat, no auth.
- **C2.** Backend client infra registered but **never used**: `AddClientSideFeatureServices()` is empty; `MainViewModel` is parameterless; `HttpTokenClient`/`LocalStorageService` orphaned.
- **C3.** `Framework/ListingBaseMaui.cs:204` navigates to `"//signin"` on 401 — **route does not exist** → guaranteed unhandled crash on first 401.
- **H1.** Hardcoded `https://localhost:7202` base URL, identical in DEBUG/RELEASE; unreachable from Android emulator (`10.0.2.2`) / device.
- **H2.** `BeforeSaveAsync()` invoked twice (`FormBaseMaui.cs:199,201`).
- **H3.** `FormBaseMaui`/`ListingBaseMaui` orphaned dead code (Products slice deleted), wrong namespace.
- **M1.** `AppShellFlyout` 100% dead code; tabs shell has no Settings/Logout.
- **M5.** Stock template palette (#512BD4), not an Islamic identity. Dark mode correct via `AppThemeBinding`.
- **M6.** Dark-mode Button text #512BD4 on Gray600 ≈ 2.9:1 — fails AA.

**Needs:** signin/register pages (fixes C3), Dashboard (from `/api/stats`), Quran reader (`/api/knowledge/*`), Hadith browser, streaming chat (`/api/ai/chat` SSE), search, Settings/Profile, and wiring (`AddClientSideFeatureServices`, DI for pages, platform-aware base URL, single shell choice, delete dead code). This is a full rebuild track, not a patch.

---

## 4. WebAPI — LATENT / WILL CRASH ON FIRST REAL USE

The WebAPI host (`IslamCopilot.WebAPI`) is not what the Blazor UI uses (UI is in-process services), but as a deployable service:

- **E.** `app.UseCors("client-origins")` is unconditional but the policy is only registered when `Cors:AllowedOrigins` is non-empty (it's `[]` in dev) → **`InvalidOperationException` on every request**, including `/health`. The whole API is down.
- **F.** `Jwt:Key` not configured in any appsettings (env/secrets only) → API won't start without it.
- **B.** `HttpTokenClient` throws `InvalidCastException` for any POST/PUT/DELETE returning a non-primitive (every controller DTO) — a landmine if a client ever wires to it.
- **I.** WebPortal-hosted controllers run **without** `UseAuthentication`/`UseAuthorization`/rate-limiter → `[Authorize(Policy="Premium")]` AI endpoints are enforced as anonymous on the portal origin.

---

## Recommended order of work

1. **Auth** (§1: 1→6) — makes the product usable: sign up, log in, log out, reset.
2. **Top-5 UI bugs** (§2 U1–U5).
3. **Rest of §2** (contrast, dead controls, states).
4. **WebAPI** (§4 E, F) — register the CORS policy defensively; document `Jwt:Key`.
5. **MAUI** (§3) — separate full-build track.
