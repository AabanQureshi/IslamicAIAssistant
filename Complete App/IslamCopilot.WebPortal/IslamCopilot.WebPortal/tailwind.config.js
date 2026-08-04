/** @type {import('tailwindcss').Config} */
module.exports = {
  darkMode: 'class',
  content: [
    "./Components/**/*.{razor,html,js}",
    "./wwwroot/**/*.{html,js}",
    "../IslamCopilot.WebPortal.Client/**/*.{razor,html,js}",
    "../../IslamCopilot.Platform/**/*.{razor,html,js}",
    "./Styles/**/*.css"
  ],
  theme: {
    extend: {
      colors: {
        // ── Brand palette (from design/web-uiux.html + web-landing page.html) ──
        indigo: {
          DEFAULT: '#1A1F3D',
          mid: '#2D3361',
        },
        teal: {
          DEFAULT: '#1B7A6E',
          light: '#2AA88A',
        },
        gold: {
          DEFAULT: '#C9A84C',
          light: '#E8D08A',
        },
        sand: {
          DEFAULT: '#F5F0E8',
          light: '#FAF7F2',
        },
        charcoal: {
          DEFAULT: '#1A1A2E',
          mid: '#4A4A5A',
          light: '#8A8A9A',
        },
        danger: {
          DEFAULT: '#B44A4A',
        },
        success: {
          DEFAULT: '#2D8A6E',
        },
        borderlight: {
          DEFAULT: '#E8E4DE',
        },
        // ── Semantic aliases ──
        primary: {
          DEFAULT: '#1B7A6E',
          light: '#2AA88A',
          dark: '#156A5F',
        },
        accent: {
          DEFAULT: '#C9A84C',
          light: '#E8D08A',
        },
        surface: {
          DEFAULT: '#FFFFFF',
          sunken: '#F5F0E8',
        },
        'sidebar-bg': '#1A1F3D',
      },
      fontFamily: {
        sans: ['Inter', 'ui-sans-serif', 'system-ui', 'sans-serif'],
        display: ['"Playfair Display"', 'Georgia', 'serif'],
        arabic: ['"Noto Naskh Arabic"', 'Amiri', 'serif'],
        mono: ['"JetBrains Mono"', 'ui-monospace', 'Consolas', 'monospace'],
      },
      boxShadow: {
        'card-hover': '0 4px 12px rgba(26,31,61,0.06)',
        'glow': '0 0 24px rgba(42,168,138,0.30)',
        'popover': '0 8px 24px rgba(26,31,61,0.12)',
      },
      borderRadius: {
        xl: '20px',
        '2xl': '28px',
      },
    },
  },
  plugins: [
    require('@tailwindcss/forms'),
    require('@tailwindcss/typography'),
    require('@tailwindcss/aspect-ratio'),
  ],
}
