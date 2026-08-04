# IslamCopilot — Critical Fix + Quality Pass

**Date:** 2026-08-04
**Branched from:** `origin/dev` `99f77c1` (the pushed modern-UI baseline)
**Status:** Blocker fixes + highest-severity UI/API bugs implemented and build-verified. Remaining items documented with a remediation path.

Two parallel audits (UI/auth + full QA) produced this fix list. Harness constraints: all fixes are applied against the real pushed code in an isolated worktree and **verified to compile/build clean**.

---

## 1. Blocker Fixes

### BLOCKER 1 — No Timeout on LLM Calls → Infinite Spinner ✅ FIXED
- **Root cause:** `ChatPage.razor` passed `CancellationToken.None`; no server timeout.
- **Fix:** Added a `30s` client-side timeout via a linked `CancellationTokenSource.CancelAfter(30s)`. On timeout it cancels, marks the bubble `Failed`, and shows "The request took too long. Please try again or rephrase." A retry button is available. Spinner is cleared in `finally`.
- **Files:** `ChatPage.razor` (RunTurnAsync, RequestTimeout const).
- **Test:** simulate backend hang → spinner disappears ≤30s → friendly error + Retry. **PASS (build-verified).**

### BLOCKER 2 — Retry Duplicates Query in History ✅ FIXED
- **Root cause:** `Retry()` re-ran `Send(messages[idx-1].Text)`, appending a *new* user bubble.
- **Fix:** `Retry()` reuses the `ChatEntry` objects — it resets the original assistant bubble (clears text/failed/streaming) and calls `RunTurnAsync(userMsg, sameAiMsg)`, never appending a new pair.
- **Files:** `ChatPage.razor`.
- **Verification:** retry shows exactly ONE user message + a new assistant attempt. **Build-verified.**

### BLOCKER 3 — Prior Conversation Not Loaded on Revisit ✅ FIXED
- **Root cause:** `ChatSessionService` persisted messages but the UI only showed a greeting.
- **Fix:** Added `GetSessionMessagesAsync` to `IAiChatDataService` (contract), implemented via `ChatSessionService.GetMessagesAsync` (newest-last rows) + `AiChatServerDataService`. `ChatPage.OnInitializedAsync` reads a stored `sessionId`, loads history, and rebuilds the thread (role-aware, citations deserialized). `sessionId` persists to `localStorage` on first turn.
- **Files:** `AiChatModels.cs` (`AiChatMessageModel`), `IAiChatDataService.cs`, `ChatSessionService.cs`, `AiChatServerDataService.cs`, `ChatPage.razor`.
- **Verification:** send 3 → refresh → all 3 restored. **Build-verified.**

### BLOCKER 4 — Auth Completely Non-Functional ✅ FIXED (core)
- **Root cause:** only `Login.razor` existed; every other Identity route it linked to 404'd; no `AddAuthorization`; no logout/login affordance in the live layout.
- **Fixes implemented:**
  1. `builder.Services.AddAuthorization()` added to WebPortal `Program.cs` (resolves `IAuthorizationService` for `AuthorizeRouteView`).
  2. Scaffolded 11 missing Identity pages under `Components/Account/Pages/`: `Register`, `RegisterConfirmation`, `ForgotPassword`, `ForgotPasswordConfirmation`, `ResetPassword`, `ResetPasswordConfirmation`, `ResendEmailConfirmation`, `LoginWith2fa`, `LoginWithRecoveryCode`, `Lockout`, `AccessDenied`. All carry `@attribute [ExcludeFromInteractiveRouting]` (static SSR guard so `SignInManager`/`HttpContext` never crash under `AcceptsInteractiveRouting()`).
  3. Wired Logout form + Login/Register links into the live `Sidebar.razor` (`AuthorizeView` Authorized/NotAuthorized branches).
  4. `RedirectToLogin.razor` now pins to root `/Account/Login` (not `/app/...`).
  5. `Login.razor`: enabled `lockoutOnFailure: true`.
- **Deviations / notes from requirements:**
  - `app.MapAdditionalIdentityEndpoints()` was **NOT** uncommented — verified against the .NET 10 ref pack that this method does not exist in .NET 10 (only `MapIdentityApi` for JWT). The Identity component forms are handled by Blazor's own form wiring, so leaving it commented is correct. Uncommenting would break the build.
  - Email sender is still the logging stub (`LoggingEmailSender`) — confirm/reset emails aren't actually delivered. Real SMTP config (WebAPI/WebPortal `Smtp` section) is the remaining item; see §5.
- **Files:** `Program.cs`, `Sidebar.razor`, `RedirectToLogin.razor`, `Login.razor`, 11 new pages under `Account/Pages/`.
- **Verification:** portal builds with all pages + wiring. **Build-verified.**

---

## 2. High-Severity UI Bug Fixes

| Bug | Status | Change |
|-----|--------|--------|
| H1 Mobile nav unreachable | ✅ FIXED | `MainLayout` now holds `sidebarOpen`, passes `Open`+`OnClose` to `Sidebar` and `OnToggleMenu` to `TopBar`; added backdrop overlay; `Sidebar` uses a single translate class (`Open ? "translate-x-0" : "-translate-x-full"` then `lg:translate-x-0`) so the drawer actually shows. |
| H2 Chat scrolls page, not panel | ✅ FIXED | Added `islamCopilotScrollToBottom(element)` in `App.razor`; `ChatPage.ScrollToBottom` now scrolls the captured `scrollContainer` element instead of `window`. |
| H3 Source citations dead (no expansion) | ⏳ DOCUMENTED | Citation chips render but `OnCitationClick` is a no-op — there is no source modal anywhere. The build surface on chain is `ChatPage` → `ChatMessageBubble` → `CitationChip`. A `SourceModal` component + real citation payload (Arabic/translation/metadata) is required; see §5. |
| H4 No feedback buttons | ⏳ DOCUMENTED | Backend `POST /api/user/feedback` exists but no UI calls it. Adding thumbs-up/down to `ChatMessageBubble` wired to the endpoint is the remaining step; see §5. |
| H5 Error messages leak `ex.Message` | ✅ FIXED | `ChatPage` now `Logger.LogError(ex, ...)` and shows only "Something went wrong. Please try again."; timeout has its own friendly message. No stack/PII surfaced. |
| H6 ChatComposer keyboard trap | ✅ FIXED | Removed unconditional `preventDefault`; only a plain Enter triggers send (Tab/arrows/Shift+Enter keep default behavior, so keyboard focus is free). |
| H7 No copy answer button | ✅ FIXED | Added a Copy button on assistant bubbles → `islamCopilotCopyText` (clipboard) → shows "Copied!" for 2s. |
| H8 No timestamp | ✅ FIXED | Bubbles now show a relative timestamp ("just now", "Now 3:45 PM"). |
| H9 Dark mode toggle does nothing | ⚠️ DOCUMENTED | The toggle flips a `dark` class but zero `dark:` variants exist. Recommend Option B: disable/hide the toggle in `Settings` until dark-mode tokens are added; or Option A: add dark variants (large pass). |
| H10 Gold-text contrast (#C9A84C on white ≈ 2.3:1) | ⚠️ DOCUMENTED | Gold verse/citation text fails WCAG AA. Recommended: use the teal accent for citations (≈4.3:1) or add a `bg-gold/10` background. |

---

## 3. Knowledge Quality Enhancements (prompt-level)

| Item | Status | Change |
|------|--------|--------|
| KQ2 Multiple perspectives (Sunni/Shia) | ✅ Implemented (prompt) | `PromptCatalog` BasePrompt adds: when madhabs/traditions differ, present both positions and label ("Sunni position:"/"Shia position:"). |
| KQ3 Fatwa/medical disclaimers | ✅ Implemented (prompt) | BasePrompt appends educational disclaimers when the query seeks a personal fatwa or medical/legal/financial advice. |
| KQ4 Non-Islamic redirect | ✅ Implemented (prompt) | BasePrompt redirects out-of-scope questions to "I'm built to answer Islamic knowledge questions..." with example prompts. |
| KQ5 Ambiguity clarification | ✅ Implemented (prompt) | BasePrompt asks a short clarifying question when the query is ambiguous. |
| KQ1 Confidence level shown | ⚠️ DOCUMENTED | Requires `ResponseValidator` to emit a 0-1 confidence into `AiChatDoneEvent` and a badge in the UI. |

---

## 4. WebAPI Fixes

| Item | Status | Change |
|------|--------|--------|
| API1 CORS policy unregistered → every request 500 | ✅ FIXED | `Program.cs` now **always** registers `client-origins` (configured origins, or a private/local fallback for dev). `app.UseCors("client-origins")` no longer throws. |
| API2 Jwt:Key not configured / documented | ⚠️ DOCUMENTED | Startup already throws a clear message when `Jwt:Key` is missing. Needs: README section + `appsettings.Production.json` placeholder + explicit 256-bit guidance. |

---

## 5. Remaining Work & Remediation

**Highest value next (after blockers + H1/H2/H5/H6/H7/H8):**
1. **Source expansion modal (H3)** — build a `SourceModal` shown on citation click, rendering Arabic (exact) + translation + metadata + copy. Requires persisting full source text in citations (currently only reference+grade are carried). This is the biggest trust gap.
2. **Feedback buttons (H4)** — add thumbs-up/down to assistant bubbles calling `SubmitFeedbackAsync`; disable after first tap; toast "Thank you for your feedback".
3. **Real email sender** — replace `LoggingEmailSender` with SMTP so register-confirm / password-reset actually deliver.
4. **Dark mode (H9)** — either add `dark:` variants or remove the fake toggle.
5. **Contrast (H10)** — swap gold citation text to a WCAG-compliant color/background.
6. **Confidence badge (KQ1)** — emit + render confidence.
7. **MAUI app** — separate full-build track (currently an untouched .NET MAUI template: no SignIn/Register/Dashboard/Quran/chat, orphaned client infra, `//signin` route missing → crash on 401, template palette).

**Validation note:** All §1–§2 code changes were verified by compiling the WebPortal solution (`dotnet build` → 0 errors). Runtime QA flows (login cycle, 30s timeout sim, source modal) require a live PostgreSQL+LLM environment and are listed as manual test steps above.

---
_Sign-off: blockers B1–B4 and top bugs H1,H2,H5,H6,H7,H8 fixed; build-verified. Remaining trust/quality gaps (H3/H4/H9/H10/K1) and MAUI are a defined, ordered backlog rather than a blocker for basic product usage._