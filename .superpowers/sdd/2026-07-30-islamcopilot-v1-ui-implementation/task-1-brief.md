# Task 1 Brief: Platform Detection & Design System CSS

## Context
This is the foundation task for IslamCopilot V1 UI. You're setting up the platform detection mechanism and design system CSS variables that all other tasks depend on.

## Requirements

### 1. PlatformDetector service
Create `IslamCopilot.Razor/Services/PlatformDetector.cs`:

```csharp
namespace IslamCopilot.Razor.Services;

public enum AppPlatform { Web, Mobile }

public class PlatformDetector
{
    public AppPlatform Platform { get; }
    
    // Default constructor: Web (WASM doesn't have IHttpClientFactory)
    public PlatformDetector() { Platform = AppPlatform.Web; }
    
    // MAUI has IHttpClientFactory — this constructor overload detects that
    public PlatformDetector(IHttpClientFactory _) { Platform = AppPlatform.Mobile; }
}
```

### 2. Web Portal Design System CSS
Modify `IslamCopilot.WebPortal/wwwroot/css/app-bootstrap.css` — APPEND at the end:

```css
/* ===== IslamCopilot Design System ===== */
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

/* App Layout */
.app-layout { display: flex; width: 100%; min-height: 100vh; }

/* Sidebar */
.web-sidebar { width: 260px; background: var(--indigo); color: #fff; display: flex; flex-direction: column; position: fixed; top: 0; left: 0; bottom: 0; z-index: 100; transition: transform 300ms; }
.sidebar-header { padding: 24px 20px 16px; border-bottom: 1px solid rgba(255,255,255,0.06); }
.sidebar-logo { font-family: 'Playfair Display', serif; font-size: 20px; font-weight: 700; display: flex; align-items: center; gap: 10px; color: #fff; text-decoration: none; }
.sidebar-logo svg { width: 28px; height: 28px; }
.sidebar-nav { flex: 1; overflow-y: auto; padding: 12px 0; }
.nav-item { display: flex; align-items: center; gap: 12px; padding: 10px 20px; color: rgba(255,255,255,0.55); font-size: 14px; font-weight: 500; cursor: pointer; transition: all 200ms; text-decoration: none; border: none; background: none; width: 100%; text-align: left; }
.nav-item:hover { color: rgba(255,255,255,0.85); background: rgba(255,255,255,0.04); }
.nav-item.active { color: #C9A84C; background: rgba(201,168,76,0.08); border-right: 3px solid #C9A84C; }
.nav-item svg { width: 18px; height: 18px; flex-shrink: 0; stroke: currentColor; fill: none; stroke-width: 2; }
.nav-divider { height: 1px; background: rgba(255,255,255,0.06); margin: 8px 20px; }
.nav-section-label { padding: 16px 20px 6px; font-size: 10px; text-transform: uppercase; letter-spacing: 1.2px; color: rgba(255,255,255,0.25); font-weight: 600; }

/* Main Content */
.main { flex: 1; margin-left: 260px; display: flex; flex-direction: column; min-height: 100vh; }
.topbar { display: flex; align-items: center; justify-content: space-between; padding: 16px 32px; background: var(--white); border-bottom: 1px solid var(--border); position: sticky; top: 0; z-index: 50; }
.topbar-left { display: flex; align-items: center; gap: 16px; }
.topbar-right { display: flex; align-items: center; gap: 16px; }
.topbar-search { display: flex; align-items: center; gap: 8px; background: #F5F0E8; border-radius: 8px; padding: 8px 14px; width: 280px; }
.topbar-search input { background: none; border: none; font-size: 13px; color: var(--charcoal); width: 100%; outline: none; }
.topbar-search input::placeholder { color: var(--charcoal-light); }
.topbar-icon { width: 36px; height: 36px; border-radius: 50%; background: #F5F0E8; display: flex; align-items: center; justify-content: center; cursor: pointer; position: relative; border: none; }
.topbar-icon .badge-dot { position: absolute; top: 4px; right: 4px; width: 8px; height: 8px; border-radius: 50%; background: #B44A4A; }
.topbar-avatar { width: 36px; height: 36px; border-radius: 50%; background: var(--grad-accent); display: flex; align-items: center; justify-content: center; color: #fff; font-size: 14px; font-weight: 700; cursor: pointer; }
.content { padding: 24px 32px; flex: 1; }

/* Screen switching */
.screen { display: none; }
.screen.active { display: block; }

/* Animations */
@keyframes fadeUp { from { opacity: 0; transform: translateY(12px); } to { opacity: 1; transform: translateY(0); } }
@keyframes shimmer { 0% { background-position: -200% 0; } 100% { background-position: 200% 0; } }
@keyframes spin { to { transform: rotate(360deg); } }
@media (prefers-reduced-motion: reduce) { *,*::before,*::after { animation-duration: 0.01ms!important; transition-duration: 0.01ms!important; } }

/* Typography */
h1 { font-family: 'Playfair Display', serif; font-size: 28px; font-weight: 700; color: var(--indigo); margin-bottom: 4px; }
h2 { font-family: 'Playfair Display', serif; font-size: 22px; font-weight: 600; color: var(--indigo); margin-bottom: 16px; }
.section-sub { font-size: 13px; color: var(--charcoal-mid); margin-bottom: 24px; }

/* Cards & Buttons */
.card { background: var(--white); border-radius: 12px; border: 1px solid var(--border); padding: 20px; transition: all 200ms; }
.card:hover { box-shadow: 0 4px 12px rgba(26,31,61,0.06); }
.btn { display: inline-flex; align-items: center; gap: 8px; padding: 10px 20px; border-radius: 8px; font-size: 14px; font-weight: 600; cursor: pointer; border: none; transition: all 200ms; text-decoration: none; }
.btn-primary { background: var(--grad-accent); color: #fff; }
.btn-primary:hover { transform: translateY(-1px); box-shadow: 0 4px 12px rgba(27,122,110,0.3); }
.btn-gold { background: var(--grad-gold); color: var(--indigo); }
.btn-gold:hover { transform: translateY(-1px); box-shadow: 0 4px 12px rgba(201,168,76,0.3); }
.btn-outline { background: transparent; border: 1.5px solid var(--border); color: var(--charcoal-mid); }
.btn-outline:hover { border-color: var(--teal); color: var(--teal); }
.btn-sm { padding: 6px 12px; font-size: 12px; }
.grid-2 { display: grid; grid-template-columns: 1fr 1fr; gap: 16px; }
.grid-3 { display: grid; grid-template-columns: 1fr 1fr 1fr; gap: 16px; }
```

### 3. Google Fonts
Modify `IslamCopilot.WebPortal/Components/App.razor` — add inside `<head>` after existing links:

```html
<link href="https://fonts.googleapis.com/css2?family=Inter:wght@300;400;500;600;700;800&family=Playfair+Display:ital,wght@0,400;0,600;0,700;1,400&family=Noto+Naskh+Arabic:wght@400;500;600;700&family=JetBrains+Mono:wght@400;500&display=swap" rel="stylesheet">
```

### 4. Mobile Design System CSS
Modify `IslamCopilot.HybridApp/wwwroot/app.css` — add after existing imports:

```css
/* ===== IslamCopilot Mobile Design System ===== */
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

Also add those Google Fonts to the MAUI Hybrid app's `App.razor` or equivalent head section.

## Report
Write to `.superpowers/sdd/2026-07-30-islamcopilot-v1-ui-implementation/task-1-report.md` with:
- Files created/modified
- Status (DONE / NEEDS_CONTEXT / BLOCKED)
- Any concerns
- Test evidence (build results)
