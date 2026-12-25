const THEME_KEY = 'hexsettlers_theme';
const VALID_MODES = new Set(['system', 'light', 'dark']);

function readSystemPrefersDark() {
    if (typeof window === 'undefined' || typeof window.matchMedia !== 'function') {
        return false;
    }
    return window.matchMedia('(prefers-color-scheme: dark)').matches;
}

export function getThemeMode() {
    if (typeof window === 'undefined') return 'system';
    try {
        const stored = window.localStorage.getItem(THEME_KEY);
        if (stored && VALID_MODES.has(stored)) return stored;
    } catch { /* ignore */ }
    return 'system';
}

export function getResolvedTheme(mode = getThemeMode()) {
    if (mode === 'dark') return 'dark';
    if (mode === 'light') return 'light';
    return readSystemPrefersDark() ? 'dark' : 'light';
}

function updateMetaTag(name, content) {
    if (typeof document === 'undefined') return;
    const tag = document.querySelector(`meta[name="${name}"]`);
    if (tag) tag.setAttribute('content', content);
}

export function applyThemeMode(mode = getThemeMode()) {
    if (typeof document === 'undefined') return;
    const safeMode = VALID_MODES.has(mode) ? mode : 'system';
    const root = document.documentElement;

    if (safeMode === 'light' || safeMode === 'dark') {
        root.dataset.theme = safeMode;
        updateMetaTag('color-scheme', safeMode);
    } else {
        delete root.dataset.theme;
        updateMetaTag('color-scheme', 'light dark');
    }

    const resolved = getResolvedTheme(safeMode);
    updateMetaTag('theme-color', resolved === 'dark' ? '#0d1520' : '#0d1b28');

    if (typeof window !== 'undefined') {
        window.dispatchEvent(new CustomEvent('hexsettlers-theme-change', { detail: safeMode }));
    }
}

export function setThemeMode(mode) {
    const safeMode = VALID_MODES.has(mode) ? mode : 'system';
    try {
        window.localStorage.setItem(THEME_KEY, safeMode);
    } catch { /* ignore */ }
    applyThemeMode(safeMode);
}

export function toggleTheme() {
    const next = getResolvedTheme() === 'dark' ? 'light' : 'dark';
    setThemeMode(next);
    return next;
}

export function initTheme() {
    applyThemeMode(getThemeMode());
}
