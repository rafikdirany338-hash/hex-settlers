const BOARD_THEME_KEY = 'hexsettlers_board_theme';

export const BOARD_THEMES = [
    { id: 'sunlit', name: 'Sunlit Coast', swatch: '#14607c' },
    { id: 'autumn', name: 'Golden Autumn', swatch: '#9a4a18' },
    { id: 'moonlit', name: 'Moonlit Harbor', swatch: '#1c2b4a' },
    { id: 'winter', name: 'Winter Frost', swatch: '#356c8c' }
];

const VALID_THEME_IDS = new Set(BOARD_THEMES.map((t) => t.id));

export function getBoardTheme() {
    if (typeof window === 'undefined') return 'sunlit';
    try {
        const stored = window.localStorage.getItem(BOARD_THEME_KEY);
        if (stored && VALID_THEME_IDS.has(stored)) return stored;
    } catch { /* ignore storage errors */ }
    return 'sunlit';
}

export function setBoardTheme(id) {
    const validId = VALID_THEME_IDS.has(id) ? id : 'sunlit';
    if (typeof window !== 'undefined') {
        try {
            window.localStorage.setItem(BOARD_THEME_KEY, validId);
        } catch { /* ignore storage errors */ }
        window.dispatchEvent(new CustomEvent('hexsettlers-board-theme-change', { detail: validId }));
    }
    return validId;
}
