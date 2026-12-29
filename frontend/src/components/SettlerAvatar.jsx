import React, { useEffect, useId, useState } from 'react';

export const CHARACTERS = [
    { id: 'captain', name: 'Captain', title: 'Explorer', gender: 'male' },
    { id: 'merchant', name: 'Merchant', title: 'Trader', gender: 'male' },
    { id: 'navigator', name: 'Navigator', title: 'Wayfarer', gender: 'female' },
    { id: 'artisan', name: 'Artisan', title: 'Builder', gender: 'female' }
];

const VALID_CHARACTER_IDS = new Set(CHARACTERS.map((c) => c.id));

// Per-portrait art-directed framing inside circular HUD & hexagonal tabletop medallions
const PORTRAIT_FRAMING = {
    captain: {
        hex: { x: 7, y: 22.5, size: 96 },
        circle: { x: -1, y: -2.5, size: 66 }
    },
    merchant: {
        hex: { x: 8, y: 26.5, size: 94 },
        circle: { x: -1, y: 0.5, size: 66 }
    },
    navigator: {
        hex: { x: 7, y: 24.0, size: 96 },
        circle: { x: -1, y: -1.5, size: 66 }
    },
    artisan: {
        hex: { x: 9, y: 27.0, size: 92 },
        circle: { x: 0, y: 0, size: 64 }
    },
    bot: {
        hex: { x: 7.5, y: 25.5, size: 95 },
        circle: { x: -0.5, y: -0.5, size: 65 }
    }
};

const SEAT_PALETTES = [
    {
        coat: '#c94030',
        coatLight: '#e35d4b',
        coatDark: '#8c281d',
        trim: '#f2cf70',
        hat: '#4a2518',
        hatLight: '#6b3826',
        scarf: '#e6b85c',
        skin: '#e8bfa0',
        skinLight: '#f6dac4',
        skinShadow: '#cc9b78',
        bgTop: '#5c231c',
        bgBottom: '#261111'
    },
    {
        coat: '#2563eb',
        coatLight: '#4f86f7',
        coatDark: '#1a429e',
        trim: '#dbeafe',
        hat: '#1e293b',
        hatLight: '#334155',
        scarf: '#93c5fd',
        skin: '#c68c65',
        skinLight: '#daa682',
        skinShadow: '#a36b47',
        bgTop: '#1d3c73',
        bgBottom: '#0e1b33'
    },
    {
        coat: '#d97706',
        coatLight: '#f29b29',
        coatDark: '#9a5204',
        trim: '#fef3c7',
        hat: '#3d2817',
        hatLight: '#5c3e26',
        scarf: '#fde68a',
        skin: '#f0cdb0',
        skinLight: '#fce3cd',
        skinShadow: '#d4a986',
        bgTop: '#633c12',
        bgBottom: '#261708'
    },
    {
        coat: '#1f8a52',
        coatLight: '#32ab6b',
        coatDark: '#145c36',
        trim: '#d1fae5',
        hat: '#26332a',
        hatLight: '#3c5042',
        scarf: '#6ee7b7',
        skin: '#b57b52',
        skinLight: '#ca936c',
        skinShadow: '#915c38',
        bgTop: '#174d33',
        bgBottom: '#0b2218'
    }
];

// Pointy-top hex medallion vertices centered at (55, 73)
const HEX_OUTER = '55,22.5 98.7,47.8 98.7,98.2 55,123.5 11.3,98.2 11.3,47.8';
const HEX_GROOVE = '55,26.5 95.3,49.8 95.3,96.2 55,119.5 14.7,96.2 14.7,49.8';
const HEX_SEAT = '55,29.0 93.1,51.0 93.1,95.0 55,117.0 16.9,95.0 16.9,51.0';
const HEX_INNER = '55,32.2 90.3,52.6 90.3,93.4 55,113.8 19.7,93.4 19.7,52.6';
const HEX_RIVETS = [
    [55, 25.0],
    [96.6, 49.0],
    [96.6, 97.0],
    [55, 121.0],
    [13.4, 97.0],
    [13.4, 49.0]
];

function resolvePalette(seatIndex) {
    const n = Number.isFinite(seatIndex) ? Math.trunc(seatIndex) : 0;
    const idx = ((n % SEAT_PALETTES.length) + SEAT_PALETTES.length) % SEAT_PALETTES.length;
    return { pal: SEAT_PALETTES[idx], safeIndex: idx };
}

function resolveCharacterId(avatarId, safeIndex) {
    if (avatarId && VALID_CHARACTER_IDS.has(avatarId)) return avatarId;
    return CHARACTERS[safeIndex % CHARACTERS.length].id;
}

function resolveBotTier(botDifficulty) {
    if (botDifficulty === 'Hard' || botDifficulty === 2) {
        return { color: '#f59e0b', glow: '#fde68a', pips: 3 };
    }
    if (botDifficulty === 'Easy' || botDifficulty === 0) {
        return { color: '#60a5fa', glow: '#bfdbfe', pips: 1 };
    }
    return { color: '#34d399', glow: '#a7f3d0', pips: 2 };
}

function renderSharedDefs(uid, pal, tierColor) {
    return (
        <defs>
            <linearGradient id={`${uid}-coat`} x1="0%" y1="0%" x2="100%" y2="100%">
                <stop offset="0%" stopColor={pal.coatLight} />
                <stop offset="52%" stopColor={pal.coat} />
                <stop offset="100%" stopColor={pal.coatDark} />
            </linearGradient>
            <linearGradient id={`${uid}-coat-dark`} x1="0%" y1="0%" x2="0%" y2="100%">
                <stop offset="0%" stopColor={pal.coat} />
                <stop offset="100%" stopColor={pal.coatDark} />
            </linearGradient>
            <radialGradient id={`${uid}-skin`} cx="36%" cy="32%" r="68%">
                <stop offset="0%" stopColor={pal.skinLight} />
                <stop offset="58%" stopColor={pal.skin} />
                <stop offset="100%" stopColor={pal.skinShadow} />
            </radialGradient>
            <linearGradient id={`${uid}-gold`} x1="0%" y1="0%" x2="100%" y2="100%">
                <stop offset="0%" stopColor="#fff3bd" />
                <stop offset="48%" stopColor="#f2cf70" />
                <stop offset="100%" stopColor="#b87e1c" />
            </linearGradient>
            <linearGradient id={`${uid}-hat`} x1="20%" y1="0%" x2="80%" y2="100%">
                <stop offset="0%" stopColor={pal.hatLight} />
                <stop offset="55%" stopColor={pal.hat} />
                <stop offset="100%" stopColor="#1b120c" />
            </linearGradient>
            <linearGradient id={`${uid}-cream`} x1="0%" y1="0%" x2="100%" y2="100%">
                <stop offset="0%" stopColor="#fffbf2" />
                <stop offset="100%" stopColor="#dfd1b7" />
            </linearGradient>
            <linearGradient id={`${uid}-steel`} x1="15%" y1="0%" x2="85%" y2="100%">
                <stop offset="0%" stopColor="#94a3b8" />
                <stop offset="48%" stopColor="#64748b" />
                <stop offset="100%" stopColor="#334155" />
            </linearGradient>
            <linearGradient id={`${uid}-steel-dark`} x1="0%" y1="0%" x2="0%" y2="100%">
                <stop offset="0%" stopColor="#475569" />
                <stop offset="100%" stopColor="#1e293b" />
            </linearGradient>
            <radialGradient id={`${uid}-led`} cx="35%" cy="35%" r="65%">
                <stop offset="0%" stopColor="#ffffff" stopOpacity="0.92" />
                <stop offset="40%" stopColor={tierColor} />
                <stop offset="100%" stopColor={tierColor} stopOpacity="0.85" />
            </radialGradient>
            <radialGradient id={`${uid}-portrait-bg`} cx="38%" cy="28%" r="74%">
                <stop offset="0%" stopColor={pal.coatLight} stopOpacity="0.52" />
                <stop offset="46%" stopColor={pal.bgTop} />
                <stop offset="100%" stopColor={pal.bgBottom} />
            </radialGradient>
            <radialGradient id={`${uid}-bot-bg`} cx="38%" cy="28%" r="74%">
                <stop offset="0%" stopColor="#334155" />
                <stop offset="56%" stopColor="#1e293b" />
                <stop offset="100%" stopColor="#0f172a" />
            </radialGradient>
            <linearGradient id={`${uid}-brass-rim`} x1="0%" y1="0%" x2="100%" y2="100%">
                <stop offset="0%" stopColor="#fff4c4" />
                <stop offset="28%" stopColor="#ecc363" />
                <stop offset="62%" stopColor="#b2781e" />
                <stop offset="84%" stopColor="#7d4f12" />
                <stop offset="100%" stopColor="#f3d482" />
            </linearGradient>
            <linearGradient id={`${uid}-brass-bevel`} x1="12%" y1="4%" x2="88%" y2="96%">
                <stop offset="0%" stopColor="#fff7d6" />
                <stop offset="24%" stopColor="#e8bd5c" />
                <stop offset="54%" stopColor="#a8701d" />
                <stop offset="82%" stopColor="#6e4410" />
                <stop offset="100%" stopColor="#e2b454" />
            </linearGradient>
            <linearGradient id={`${uid}-walnut`} x1="0%" y1="0%" x2="100%" y2="100%">
                <stop offset="0%" stopColor="#4c3322" />
                <stop offset="48%" stopColor="#2f1e14" />
                <stop offset="100%" stopColor="#19100b" />
            </linearGradient>
            <radialGradient id={`${uid}-vignette`} cx="50%" cy="46%" r="56%">
                <stop offset="62%" stopColor="#000000" stopOpacity="0" />
                <stop offset="100%" stopColor="#0b0e14" stopOpacity="0.42" />
            </radialGradient>
            <linearGradient id={`${uid}-glass-glint`} x1="10%" y1="5%" x2="65%" y2="60%">
                <stop offset="0%" stopColor="#fffbeb" stopOpacity="0.22" />
                <stop offset="42%" stopColor="#fffbeb" stopOpacity="0.04" />
                <stop offset="100%" stopColor="#fffbeb" stopOpacity="0" />
            </linearGradient>
            <radialGradient id={`${uid}-leader-aura`} cx="50%" cy="48%" r="52%">
                <stop offset="25%" stopColor="#fde68a" stopOpacity="0.52" />
                <stop offset="62%" stopColor="#d99316" stopOpacity="0.22" />
                <stop offset="100%" stopColor="#d99316" stopOpacity="0" />
            </radialGradient>
        </defs>
    );
}

function renderCharacterArt(characterId, pal, isLeader, uid, portraitMode = false) {
    const coatFill = `url(#${uid}-coat)`;
    const coatDarkFill = `url(#${uid}-coat-dark)`;
    const skinFill = `url(#${uid}-skin)`;
    const goldFill = `url(#${uid}-gold)`;
    const hatFill = `url(#${uid}-hat)`;
    const creamFill = `url(#${uid}-cream)`;

    if (characterId === 'merchant') {
        return (
            <>
                {!portraitMode && (
                    <>
                        <rect x="38" y="114" width="13" height="27" rx="5" fill="#2c2420" stroke="#1b140d" strokeWidth="2.2" />
                        <rect x="59" y="114" width="13" height="27" rx="5" fill="#2c2420" stroke="#1b140d" strokeWidth="2.2" />
                        <path d="M34 136 Q34 132 42 132 H51 V145 H34 Z" fill="#52321e" stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
                        <path d="M59 132 H68 Q76 132 76 136 V145 H59 Z" fill="#52321e" stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
                        <path d="M37 136 H47" stroke="rgba(255, 240, 210, 0.25)" strokeWidth="1.4" strokeLinecap="round" />
                        <path d="M63 136 H73" stroke="rgba(255, 240, 210, 0.25)" strokeWidth="1.4" strokeLinecap="round" />
                    </>
                )}
                <path d="M29 66 C18 71 16 90 21 107 L32 105 C30 92 31 82 35 76 Z" fill={creamFill} stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
                <path d="M81 66 C92 71 94 90 89 107 L78 105 C80 92 79 82 75 76 Z" fill={creamFill} stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
                {!portraitMode && (
                    <>
                        <circle cx="25" cy="108" r="5" fill={skinFill} stroke="#1b140d" strokeWidth="1.8" />
                        <circle cx="85" cy="108" r="5" fill={skinFill} stroke="#1b140d" strokeWidth="1.8" />
                    </>
                )}
                <path d="M33 64 L77 64 L80 116 C64 120 46 120 30 116 Z" fill={coatDarkFill} stroke="#1b140d" strokeWidth="2.2" strokeLinejoin="round" />
                <path d="M35 64 L75 64 L74 102 L36 102 Z" fill={coatFill} stroke="#1b140d" strokeWidth="2" strokeLinejoin="round" />
                <path d="M38 66 L48 66 L46 95 L38 95 Z" fill="rgba(255, 255, 255, 0.12)" />
                <path d="M40 65 Q55 83 70 65" fill="none" stroke={goldFill} strokeWidth="2.7" strokeLinecap="round" />
                <circle cx="55" cy="81" r="4.6" fill={goldFill} stroke="#3b2416" strokeWidth="1.5" />
                <circle cx="53.8" cy="79.8" r="1.2" fill="#fff9db" opacity="0.85" />
                <line x1="36" y1="65" x2="73" y2="104" stroke="#5c3a1d" strokeWidth="4" />
                {!portraitMode && (
                    <>
                        <rect x="65" y="100" width="14" height="14" rx="3" fill="#7c4a21" stroke="#1b140d" strokeWidth="1.8" />
                        <rect x="31" y="96" width="48" height="7" rx="2" fill="#3a2314" stroke="#1b140d" strokeWidth="1.8" />
                        <rect x="49" y="95" width="12" height="9" rx="2" fill={goldFill} stroke="#3b2416" strokeWidth="1.6" />
                    </>
                )}
                <ellipse cx="55" cy="62" rx="7" ry="4" fill={pal.skinShadow} />
                <circle cx="55" cy="42" r="18" fill={skinFill} stroke="#1b140d" strokeWidth="2.2" />
                <ellipse cx="44" cy="46.5" rx="3.2" ry="1.8" fill="rgba(216, 102, 82, 0.22)" />
                <ellipse cx="66" cy="46.5" rx="3.2" ry="1.8" fill="rgba(216, 102, 82, 0.22)" />
                <path d="M37 38 C37 26 73 26 73 38 C68 33 42 33 37 38 Z" fill="#2d1f18" />
                <path d="M47 54 Q55 62 63 54 Q59 57 55 57 Q51 57 47 54 Z" fill="#2d1f18" />
                <path d="M45 38 Q48.5 36.4 52 38" fill="none" stroke="#2d1f18" strokeWidth="1.5" strokeLinecap="round" />
                <path d="M58 38 Q61.5 36.4 65 38" fill="none" stroke="#2d1f18" strokeWidth="1.5" strokeLinecap="round" />
                <circle cx="48.5" cy="42" r="2.25" fill="#1b140d" />
                <circle cx="61.5" cy="42" r="2.25" fill="#1b140d" />
                <circle cx="47.8" cy="41.2" r="0.75" fill="#ffffff" opacity="0.9" />
                <circle cx="60.8" cy="41.2" r="0.75" fill="#ffffff" opacity="0.9" />
                <path d="M49 49 Q55 53.5 61 49" fill="none" stroke="#6b3e2e" strokeWidth="1.8" strokeLinecap="round" />
                <path d="M33 31 C33 17 72 13 78 27 C80 31 74 35 66 34 C53 31 41 33 33 31 Z" fill={coatFill} stroke="#1b140d" strokeWidth="2.2" strokeLinejoin="round" />
                <path d="M40 25 Q54 18 68 23" fill="none" stroke="rgba(255, 255, 255, 0.24)" strokeWidth="2" strokeLinecap="round" />
                <path d="M72 22 Q86 12 84 4 Q76 11 70 20 Z" fill={isLeader ? goldFill : pal.trim} stroke="#3b2416" strokeWidth="1.5" strokeLinejoin="round" />
            </>
        );
    }

    if (characterId === 'navigator') {
        return (
            <>
                {!portraitMode && (
                    <>
                        <line x1="20" y1="22" x2="29" y2="144" stroke="#5b3a1e" strokeWidth="4.6" strokeLinecap="round" />
                        <line x1="19.5" y1="24" x2="26.5" y2="115" stroke="rgba(255, 232, 190, 0.22)" strokeWidth="1.4" strokeLinecap="round" />
                        <circle cx="19" cy="19" r="5" fill={isLeader ? goldFill : '#93c5fd'} stroke="#2a1a0d" strokeWidth="1.8" />
                        <circle cx="17.5" cy="17.4" r="1.4" fill="#ffffff" opacity="0.85" />
                    </>
                )}
                <path d="M34 38 C28 56 26 78 33 98 L77 98 C84 78 82 56 76 38 Z" fill="#1f1716" stroke="#140d0c" strokeWidth="2" />
                <path d="M36 48 C32 62 32 76 35 88" fill="none" stroke="rgba(160, 145, 190, 0.2)" strokeWidth="2" strokeLinecap="round" />
                {!portraitMode && (
                    <>
                        <ellipse cx="44" cy="141" rx="8" ry="5" fill="#4a2c1a" stroke="#1b140d" strokeWidth="2" />
                        <ellipse cx="66" cy="141" rx="8" ry="5" fill="#4a2c1a" stroke="#1b140d" strokeWidth="2" />
                    </>
                )}
                <path d="M32 68 C24 76 23 93 26 106 L34 105 C33 93 34 83 37 77 Z" fill={creamFill} stroke="#1b140d" strokeWidth="2" strokeLinejoin="round" />
                <path d="M78 68 C86 76 87 93 84 106 L76 105 C77 93 76 83 73 77 Z" fill={creamFill} stroke="#1b140d" strokeWidth="2" strokeLinejoin="round" />
                {!portraitMode && (
                    <>
                        <circle cx="29" cy="107" r="4.6" fill={skinFill} stroke="#1b140d" strokeWidth="1.7" />
                        <circle cx="81" cy="107" r="4.6" fill={skinFill} stroke="#1b140d" strokeWidth="1.7" />
                    </>
                )}
                <path d="M37 64 L73 64 L71 89 L84 139 Q55 144 26 139 L39 89 Z" fill={coatFill} stroke="#1b140d" strokeWidth="2.2" strokeLinejoin="round" />
                <path d="M43 66 L51 66 L44 136 L34 135 Z" fill="rgba(255, 255, 255, 0.11)" />
                {!portraitMode && (
                    <>
                        <path d="M29 131 Q55 135 81 131" fill="none" stroke={pal.trim} strokeWidth="4.2" strokeLinecap="round" />
                        <rect x="37" y="84" width="36" height="6.5" rx="2" fill={pal.trim} stroke="#3b2416" strokeWidth="1.6" />
                        <circle cx="55" cy="87.2" r="4" fill={goldFill} stroke="#3b2416" strokeWidth="1.5" />
                    </>
                )}
                <path d="M41 64 Q55 75 69 64" fill="none" stroke={pal.trim} strokeWidth="2.4" strokeLinecap="round" />
                <circle cx="55" cy="73" r="3.4" fill={goldFill} stroke="#3b2416" strokeWidth="1.3" />
                <circle cx="54.2" cy="72" r="0.9" fill="#fff9db" opacity="0.85" />
                <ellipse cx="55" cy="61" rx="6.5" ry="3.8" fill={pal.skinShadow} />
                <circle cx="55" cy="42" r="17.5" fill={skinFill} stroke="#1b140d" strokeWidth="2.2" />
                <ellipse cx="44" cy="46.5" rx="3.2" ry="1.8" fill="rgba(222, 108, 92, 0.24)" />
                <ellipse cx="66" cy="46.5" rx="3.2" ry="1.8" fill="rgba(222, 108, 92, 0.24)" />
                <path d="M37 40 C37 22 73 22 73 40 C66 30 48 28 37 40 Z" fill="#1f1716" />
                <path d="M44 27 Q55 23 65 27" fill="none" stroke="rgba(210, 220, 255, 0.22)" strokeWidth="1.8" strokeLinecap="round" />
                <circle cx="48.5" cy="42.5" r="2.25" fill="#1b140d" />
                <circle cx="61.5" cy="42.5" r="2.25" fill="#1b140d" />
                <circle cx="47.8" cy="41.7" r="0.75" fill="#ffffff" opacity="0.9" />
                <circle cx="60.8" cy="41.7" r="0.75" fill="#ffffff" opacity="0.9" />
                <path d="M49.5 50 Q55 54 60.5 50" fill="none" stroke="#8a4438" strokeWidth="1.8" strokeLinecap="round" />
                <path d="M39 33 Q55 26 71 33" fill="none" stroke={goldFill} strokeWidth="2.7" strokeLinecap="round" />
                {isLeader && <polygon points="55,22 59,28 55,31 51,28" fill={goldFill} stroke="#3b2416" strokeWidth="1.2" />}
            </>
        );
    }

    if (characterId === 'artisan') {
        return (
            <>
                <path d="M36 38 C32 54 30 72 34 86 L76 86 C80 72 78 54 74 38 Z" fill="#7c341d" stroke="#2d1209" strokeWidth="2" />
                <path d="M72 52 Q83 68 78 92 Q74 96 71 91 Q74 72 67 56 Z" fill="#8f3d22" stroke="#2d1209" strokeWidth="1.8" />
                <path d="M73 61 Q78 70 75 84" fill="none" stroke="rgba(255, 195, 145, 0.28)" strokeWidth="1.6" strokeLinecap="round" />
                {!portraitMode && (
                    <>
                        <circle cx="75.5" cy="92" r="3" fill={goldFill} stroke="#3b2416" strokeWidth="1.3" />
                        <ellipse cx="44" cy="141" rx="8" ry="5" fill="#3a2314" stroke="#1b140d" strokeWidth="2" />
                        <ellipse cx="66" cy="141" rx="8" ry="5" fill="#3a2314" stroke="#1b140d" strokeWidth="2" />
                    </>
                )}
                <path d="M31 68 C22 76 21 93 25 106 L34 105 C32 93 33 83 36 77 Z" fill={coatDarkFill} stroke="#1b140d" strokeWidth="2" strokeLinejoin="round" />
                <path d="M79 68 C88 76 89 93 85 106 L76 105 C78 93 77 83 74 77 Z" fill={coatDarkFill} stroke="#1b140d" strokeWidth="2" strokeLinejoin="round" />
                {!portraitMode && (
                    <>
                        <circle cx="29" cy="107" r="4.6" fill={skinFill} stroke="#1b140d" strokeWidth="1.7" />
                        <circle cx="81" cy="107" r="4.6" fill={skinFill} stroke="#1b140d" strokeWidth="1.7" />
                    </>
                )}
                <path d="M36 64 L74 64 L73 91 L85 139 Q55 144 25 139 L37 91 Z" fill={coatFill} stroke="#1b140d" strokeWidth="2.2" strokeLinejoin="round" />
                <path d="M48 64 L62 64 L66 139 L44 139 Z" fill={pal.trim} opacity="0.92" stroke="#1b140d" strokeWidth="1.3" />
                <path d="M31 66 Q55 82 79 66 L76 59 Q55 68 34 59 Z" fill={coatDarkFill} stroke="#1b140d" strokeWidth="2" strokeLinejoin="round" />
                <path d="M36 63 Q55 72 74 63" fill="none" stroke="rgba(255, 240, 200, 0.25)" strokeWidth="1.4" strokeLinecap="round" />
                {!portraitMode && (
                    <>
                        <rect x="36" y="88" width="38" height="6.5" rx="2" fill="#3a2314" stroke="#1b140d" strokeWidth="1.7" />
                        <polygon points="55,85 61,88.5 61,94 55,97.5 49,94 49,88.5" fill={goldFill} stroke="#3b2416" strokeWidth="1.4" />
                    </>
                )}
                <ellipse cx="55" cy="61" rx="6.5" ry="3.8" fill={pal.skinShadow} />
                <circle cx="55" cy="42" r="17.5" fill={skinFill} stroke="#1b140d" strokeWidth="2.2" />
                <ellipse cx="44" cy="46.5" rx="3.2" ry="1.8" fill="rgba(222, 108, 92, 0.24)" />
                <ellipse cx="66" cy="46.5" rx="3.2" ry="1.8" fill="rgba(222, 108, 92, 0.24)" />
                <path d="M37 40 C37 21 73 21 73 40 C68 30 58 28 55 33 C52 28 42 30 37 40 Z" fill="#7c341d" />
                <path d="M43 26 Q55 22 67 26" fill="none" stroke="rgba(255, 198, 145, 0.34)" strokeWidth="1.8" strokeLinecap="round" />
                <circle cx="48.5" cy="42.5" r="2.25" fill="#1b140d" />
                <circle cx="61.5" cy="42.5" r="2.25" fill="#1b140d" />
                <circle cx="47.8" cy="41.7" r="0.75" fill="#ffffff" opacity="0.9" />
                <circle cx="60.8" cy="41.7" r="0.75" fill="#ffffff" opacity="0.9" />
                <path d="M49.5 50 Q55 54 60.5 50" fill="none" stroke="#8a4438" strokeWidth="1.8" strokeLinecap="round" />
                <path d="M38.5 34 Q55 28 71.5 34" fill="none" stroke={goldFill} strokeWidth="3" strokeLinecap="round" />
                <circle cx="55" cy="29.5" r={isLeader ? 4 : 3.2} fill={isLeader ? '#fde047' : goldFill} stroke="#3b2416" strokeWidth="1.4" />
                <circle cx="54" cy="28.6" r="0.9" fill="#ffffff" opacity="0.85" />
            </>
        );
    }

    return (
        <>
            {isLeader && !portraitMode && (
                <g>
                    <line x1="21" y1="20" x2="29" y2="144" stroke="#4a2e16" strokeWidth="5" strokeLinecap="round" />
                    <line x1="20.5" y1="22" x2="27" y2="118" stroke="rgba(255, 232, 190, 0.22)" strokeWidth="1.4" strokeLinecap="round" />
                    <circle cx="20" cy="18" r="5" fill={goldFill} stroke="#3b2416" strokeWidth="1.8" />
                    <circle cx="18.6" cy="16.5" r="1.4" fill="#fffdf2" opacity="0.85" />
                </g>
            )}
            {!portraitMode && (
                <>
                    <rect x="37" y="114" width="14" height="27" rx="5" fill="#3a2f2a" stroke="#1b140d" strokeWidth="2.2" />
                    <rect x="59" y="114" width="14" height="27" rx="5" fill="#3a2f2a" stroke="#1b140d" strokeWidth="2.2" />
                    <path d="M33 136 Q33 132 41 132 H51 V145 H33 Q30 142 33 136 Z" fill="#4a2c1a" stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
                    <path d="M59 132 H69 Q77 132 77 136 Q80 142 77 145 H59 Z" fill="#4a2c1a" stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
                    <path d="M36 136 H47" stroke="rgba(255, 240, 210, 0.24)" strokeWidth="1.4" strokeLinecap="round" />
                    <path d="M63 136 H74" stroke="rgba(255, 240, 210, 0.24)" strokeWidth="1.4" strokeLinecap="round" />
                    <path d="M32 64 Q55 58 78 64 L85 118 Q55 126 25 118 Z" fill={coatDarkFill} stroke="#1b140d" strokeWidth="2.2" strokeLinejoin="round" />
                </>
            )}
            <path d="M29 68 C19 72 17 92 21 108 L31 106 C30 92 31 82 35 76 Z" fill={coatFill} stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
            <path d="M81 68 C91 72 93 92 89 108 L79 106 C80 92 79 82 75 76 Z" fill={coatFill} stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
            {!portraitMode && (
                <>
                    <circle cx="25" cy="109" r="5" fill={skinFill} stroke="#1b140d" strokeWidth="1.8" />
                    <circle cx="85" cy="109" r="5" fill={skinFill} stroke="#1b140d" strokeWidth="1.8" />
                </>
            )}
            <path d="M32 64 L78 64 L81 116 C64 121 46 121 29 116 Z" fill={coatFill} stroke="#1b140d" strokeWidth="2.3" strokeLinejoin="round" />
            <path d="M35 66 L46 66 L44 114 L33 113 Z" fill="rgba(255, 255, 255, 0.1)" />
            <rect x="49" y="64" width="12" height="53" fill={pal.trim} opacity="0.92" />
            <line x1="55" y1="64" x2="55" y2="117" stroke="#1b140d" strokeWidth="1.5" opacity="0.4" />
            {!portraitMode && (
                <>
                    <rect x="30" y="96" width="50" height="8" rx="2" fill="#3a2314" stroke="#1b140d" strokeWidth="1.9" />
                    <rect x="49" y="95" width="12" height="10" rx="2" fill={goldFill} stroke="#3b2416" strokeWidth="1.8" />
                </>
            )}
            <path d="M36 60 Q55 72 74 60 L72 68 Q55 80 38 68 Z" fill={pal.scarf} stroke="#1b140d" strokeWidth="1.8" strokeLinejoin="round" />
            <path d="M40 64 Q55 72 70 64" fill="none" stroke="rgba(255, 255, 255, 0.28)" strokeWidth="1.4" strokeLinecap="round" />
            <circle cx="55" cy="42" r="18" fill={skinFill} stroke="#1b140d" strokeWidth="2.2" />
            <ellipse cx="44" cy="45.5" rx="3" ry="1.6" fill="rgba(216, 102, 82, 0.2)" />
            <ellipse cx="66" cy="45.5" rx="3" ry="1.6" fill="rgba(216, 102, 82, 0.2)" />
            <path d="M39 46 C39 60 71 60 71 46 C66 52 44 52 39 46 Z" fill="#6b341a" stroke="#2d140a" strokeWidth="1.4" />
            <path d="M45 53 Q55 57.5 65 53" fill="none" stroke="rgba(205, 130, 82, 0.28)" strokeWidth="1.5" strokeLinecap="round" />
            <path d="M45 38.2 Q48.5 36.8 52 38.2" fill="none" stroke="#4a2310" strokeWidth="1.5" strokeLinecap="round" />
            <path d="M58 38.2 Q61.5 36.8 65 38.2" fill="none" stroke="#4a2310" strokeWidth="1.5" strokeLinecap="round" />
            <circle cx="48.5" cy="42" r="2.25" fill="#1b140d" />
            <circle cx="61.5" cy="42" r="2.25" fill="#1b140d" />
            <circle cx="47.8" cy="41.2" r="0.75" fill="#ffffff" opacity="0.9" />
            <circle cx="60.8" cy="41.2" r="0.75" fill="#ffffff" opacity="0.9" />
            <path d="M49 50 Q55 54 61 50" fill="none" stroke="#f5e1cf" strokeWidth="1.5" strokeLinecap="round" opacity="0.75" />
            <path d="M29 34 Q55 24 81 34 Q83 37 78 39 Q55 31 32 39 Q27 37 29 34 Z" fill={hatFill} stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
            <path d="M37 32 C37 16 73 16 73 32 Z" fill={hatFill} stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
            <path d="M43 22 Q55 18 66 22" fill="none" stroke="rgba(255, 236, 200, 0.2)" strokeWidth="1.8" strokeLinecap="round" />
            <path d="M38 29 Q55 24 72 29" fill="none" stroke={pal.trim} strokeWidth="3.4" strokeLinecap="round" />
            {isLeader && (
                <path d="M70 25 Q82 14 78 5 Q70 12 68 23 Z" fill={goldFill} stroke="#3b2416" strokeWidth="1.6" strokeLinejoin="round" />
            )}
        </>
    );
}

function renderBotArt(uid, tierColor, portraitMode = false) {
    const steelFill = `url(#${uid}-steel)`;
    const steelDarkFill = `url(#${uid}-steel-dark)`;
    const goldFill = `url(#${uid}-gold)`;
    const ledFill = `url(#${uid}-led)`;

    return (
        <>
            {!portraitMode && (
                <>
                    <rect x="38" y="114" width="13" height="28" rx="4" fill={steelDarkFill} stroke="#0f172a" strokeWidth="2.2" />
                    <rect x="59" y="114" width="13" height="28" rx="4" fill={steelDarkFill} stroke="#0f172a" strokeWidth="2.2" />
                    <rect x="35" y="136" width="18" height="10" rx="4" fill="#1e293b" stroke="#0f172a" strokeWidth="2" />
                    <rect x="57" y="136" width="18" height="10" rx="4" fill="#1e293b" stroke="#0f172a" strokeWidth="2" />
                    <rect x="17" y="72" width="13" height="36" rx="6" fill={steelFill} stroke="#0f172a" strokeWidth="2.2" />
                    <rect x="80" y="72" width="13" height="36" rx="6" fill={steelFill} stroke="#0f172a" strokeWidth="2.2" />
                </>
            )}
            <rect x="29" y="64" width="52" height="54" rx="11" fill={steelFill} stroke="#0f172a" strokeWidth="2.4" />
            <rect x="34" y="69" width="42" height="44" rx="7" fill={steelDarkFill} stroke={goldFill} strokeWidth="1.5" />
            {!portraitMode && (
                <>
                    <polygon points="55,78 67,85 67,99 55,106 43,99 43,85" fill="#0f172a" stroke={goldFill} strokeWidth="1.8" />
                    <circle cx="55" cy="92" r="5.5" fill={ledFill} />
                </>
            )}
            <rect x="47" y="54" width="16" height="12" rx="3" fill={steelFill} stroke="#0f172a" strokeWidth="2" />
            <line x1="55" y1="12" x2="55" y2="23" stroke={goldFill} strokeWidth="3" strokeLinecap="round" />
            <circle cx="55" cy="10" r="4.5" fill={ledFill} stroke="#0f172a" strokeWidth="1.6" />
            <rect x="32" y="23" width="46" height="34" rx="10" fill={steelFill} stroke="#0f172a" strokeWidth="2.4" />
            <path d="M38 26 H72" stroke="rgba(255, 255, 255, 0.34)" strokeWidth="2" strokeLinecap="round" />
            <rect x="38" y="32" width="34" height="14" rx="5" fill="#0f172a" stroke={goldFill} strokeWidth="1.5" />
            <circle cx="47" cy="39" r="3.5" fill={ledFill} />
            <circle cx="63" cy="39" r="3.5" fill={ledFill} />
            <rect x="27" y="35" width="6" height="10" rx="2" fill={goldFill} stroke="#0f172a" strokeWidth="1.6" />
            <rect x="77" y="35" width="6" height="10" rx="2" fill={goldFill} stroke="#0f172a" strokeWidth="1.6" />
        </>
    );
}

export function SettlerPortrait({
    avatarId,
    seatIndex = 0,
    isBot = false,
    botDifficulty = 'Medium',
    size = 32,
    className = ''
}) {
    const rawId = useId();
    const uid = `sp-${rawId.replace(/[^a-zA-Z0-9_-]/g, '')}`;
    const { pal, safeIndex } = resolvePalette(seatIndex);
    const resolvedId = resolveCharacterId(avatarId, safeIndex);
    const tier = resolveBotTier(botDifficulty);
    const artKey = isBot ? 'bot' : resolvedId;
    const portraitSrc = `/art/${artKey}.png`;
    const frame = PORTRAIT_FRAMING[artKey]?.circle || { x: 0, y: 0, size: 64 };
    const [imgFailed, setImgFailed] = useState(false);

    useEffect(() => {
        setImgFailed(false);
    }, [portraitSrc]);

    const classes = className ? `settler-portrait-svg ${className}` : 'settler-portrait-svg';

    return (
        <svg
            width={size}
            height={size}
            viewBox="0 0 64 64"
            className={classes}
            style={{ flexShrink: 0, display: 'inline-block' }}
            aria-hidden="true"
        >
            {renderSharedDefs(uid, pal, tier.color)}
            <defs>
                <clipPath id={`${uid}-clip`}>
                    <circle cx="32" cy="32" r="25.8" />
                </clipPath>
            </defs>

            {/* Circular medallion backdrop tinted with seat palette */}
            <circle cx="32" cy="32" r="29" fill={isBot ? `url(#${uid}-bot-bg)` : `url(#${uid}-portrait-bg)`} />

            {/* Painted 2D portrait with clean vector SVG fallback */}
            <g clipPath={`url(#${uid}-clip)`}>
                {!imgFailed ? (
                    <image
                        href={portraitSrc}
                        x={frame.x}
                        y={frame.y}
                        width={frame.size}
                        height={frame.size}
                        preserveAspectRatio="xMidYMid slice"
                        imageRendering="auto"
                        onError={() => setImgFailed(true)}
                    />
                ) : isBot ? (
                    <g transform="translate(32, 35.5) scale(0.84) translate(-55, -41)">
                        {renderBotArt(uid, tier.color, true)}
                    </g>
                ) : (
                    <g transform="translate(32, 33.5) scale(0.92) translate(-55, -44)">
                        {renderCharacterArt(resolvedId, pal, false, uid, true)}
                    </g>
                )}
                {/* Recessed enamel shadow & subtle varnish highlight */}
                <circle cx="32" cy="32" r="25.8" fill={`url(#${uid}-vignette)`} />
                <circle cx="32" cy="32" r="25.6" fill="none" stroke="rgba(10, 14, 20, 0.36)" strokeWidth="1.8" />
            </g>

            {/* Player seat-color enamel ring */}
            <circle
                cx="32"
                cy="32"
                r="27.2"
                fill="none"
                stroke={`url(#${uid}-coat)`}
                strokeWidth="2.9"
            />

            {/* Handcrafted antique-brass outer rim */}
            <circle cx="32" cy="32" r="29.9" fill="none" stroke={`url(#${uid}-brass-rim)`} strokeWidth="2.6" />
            <circle cx="32" cy="32" r="31.1" fill="none" stroke="rgba(18, 12, 6, 0.48)" strokeWidth="0.8" />
            <path
                d="M 13.5 13.5 A 26.5 26.5 0 0 1 46.5 9.8"
                fill="none"
                stroke="rgba(255, 252, 235, 0.58)"
                strokeWidth="1.2"
                strokeLinecap="round"
            />

            {/* Bot difficulty jewel pip in brass bezel */}
            {isBot && (
                <g>
                    <circle cx="52.5" cy="52.5" r="7.2" fill="#0f172a" stroke={`url(#${uid}-brass-rim)`} strokeWidth="1.8" />
                    <circle cx="52.5" cy="52.5" r="3.9" fill={`url(#${uid}-led)`} />
                </g>
            )}
        </svg>
    );
}

export default function SettlerAvatar({
    avatarId,
    seatIndex = 0,
    isBot = false,
    botDifficulty = 'Medium',
    isEmpty = false,
    isPending = false,
    isLeader = false,
    size = 112
}) {
    const rawId = useId();
    const uid = `sa-${rawId.replace(/[^a-zA-Z0-9_-]/g, '')}`;
    const { pal, safeIndex } = resolvePalette(seatIndex);
    const resolvedId = resolveCharacterId(avatarId, safeIndex);
    const tier = resolveBotTier(botDifficulty);
    const artKey = isBot ? 'bot' : resolvedId;
    const portraitSrc = `/art/${artKey}.png`;
    const frame = PORTRAIT_FRAMING[artKey]?.hex || { x: 7.5, y: 25, size: 95 };
    const [imgFailed, setImgFailed] = useState(false);

    useEffect(() => {
        setImgFailed(false);
    }, [portraitSrc]);

    const height = Math.round(size * 1.48);

    if (isEmpty) {
        return (
            <svg width={size} height={height} viewBox="0 0 110 162" className="settler-svg is-empty" aria-hidden="true">
                <ellipse cx="55" cy="146" rx="34" ry="9" fill="rgba(4, 14, 24, 0.28)" stroke="rgba(242, 207, 112, 0.35)" strokeWidth="1.5" strokeDasharray="5 4" />
            </svg>
        );
    }

    if (isPending) {
        return (
            <svg width={size} height={height} viewBox="0 0 110 162" className="settler-svg is-pending" aria-hidden="true">
                <ellipse cx="55" cy="146" rx="32" ry="8.5" fill="rgba(4, 14, 24, 0.35)" />
                <g opacity="0.58" fill="#182430" stroke="#f2cf70" strokeWidth="1.5" strokeDasharray="4 3">
                    <circle cx="55" cy="40" r="18" />
                    <path d="M27 122 C27 84 36 64 55 64 C74 64 83 84 83 122 Z" />
                    <rect x="40" y="120" width="12" height="24" rx="4" />
                    <rect x="58" y="120" width="12" height="24" rx="4" />
                </g>
            </svg>
        );
    }

    // Automatic fallback to full-body vector SVG if painted asset fails to load
    if (imgFailed) {
        return (
            <svg
                width={size}
                height={height}
                viewBox="0 0 110 162"
                className={`settler-svg ${isBot ? 'is-bot' : ''}`}
                aria-hidden="true"
            >
                {renderSharedDefs(uid, pal, tier.color)}
                <ellipse cx="55" cy="146" rx="34" ry="9" fill="rgba(4, 14, 24, 0.42)" />
                {isBot ? renderBotArt(uid, tier.color, false) : renderCharacterArt(resolvedId, pal, isLeader, uid, false)}
            </svg>
        );
    }

    const botPipOffsets = tier.pips === 1 ? [0] : tier.pips === 2 ? [-6, 6] : [-10, 0, 10];

    return (
        <svg
            width={size}
            height={height}
            viewBox="0 0 110 162"
            className={`settler-svg is-medallion ${isBot ? 'is-bot' : ''} ${isLeader ? 'is-leader' : ''}`}
            aria-hidden="true"
        >
            {renderSharedDefs(uid, pal, tier.color)}
            <defs>
                <clipPath id={`${uid}-hex-clip`}>
                    <polygon points={HEX_INNER} />
                </clipPath>
            </defs>

            {/* Ground shadow */}
            <ellipse cx="55" cy="147.5" rx="34" ry="8.4" fill="rgba(4, 14, 24, 0.44)" />

            {/* Warm golden halo behind medallion for Party Leader / 1st Place */}
            {isLeader && (
                <circle
                    cx="55"
                    cy="73"
                    r="54"
                    fill={`url(#${uid}-leader-aura)`}
                    className="settler-leader-aura"
                />
            )}

            {/* Turned walnut & brass tabletop standee base */}
            <g>
                <path
                    d="M 24 141.5 Q 55 150.5 86 141.5 L 81 132.5 Q 55 139.5 29 132.5 Z"
                    fill={`url(#${uid}-walnut)`}
                    stroke="#140d08"
                    strokeWidth="1.6"
                    strokeLinejoin="round"
                />
                <path
                    d="M 26 142 Q 55 150 84 142"
                    fill="none"
                    stroke={`url(#${uid}-brass-rim)`}
                    strokeWidth="2.1"
                    strokeLinecap="round"
                />
                {/* Seat-colored velvet collar band */}
                <path
                    d="M 30 133.5 Q 55 140 80 133.5 L 74.5 125.5 Q 55 130.5 35.5 125.5 Z"
                    fill={`url(#${uid}-coat)`}
                    stroke="#1b140d"
                    strokeWidth="1.4"
                    strokeLinejoin="round"
                />
                <path
                    d="M 34 128.5 Q 55 133.5 76 128.5"
                    fill="none"
                    stroke="rgba(255, 250, 232, 0.28)"
                    strokeWidth="1.1"
                    strokeLinecap="round"
                />
                {/* Brass cradle holding lower hex vertex */}
                <path
                    d="M 38 125.5 L 55 117.5 L 72 125.5 Q 55 130 38 125.5 Z"
                    fill={`url(#${uid}-brass-bevel)`}
                    stroke="#2b1908"
                    strokeWidth="1.4"
                    strokeLinejoin="round"
                />
            </g>

            {/* Handcrafted antique-brass hexagonal medallion frame */}
            <polygon
                points={HEX_OUTER}
                fill={`url(#${uid}-brass-bevel)`}
                stroke="#231407"
                strokeWidth="2.1"
                strokeLinejoin="round"
            />
            <polygon
                points={HEX_GROOVE}
                fill="#16120e"
                stroke="rgba(255, 244, 200, 0.28)"
                strokeWidth="0.9"
                strokeLinejoin="round"
            />

            {/* Player seat-color enamel border */}
            <polygon
                points={HEX_SEAT}
                fill={isBot ? `url(#${uid}-bot-bg)` : `url(#${uid}-portrait-bg)`}
                stroke={`url(#${uid}-coat)`}
                strokeWidth="4.6"
                strokeLinejoin="round"
            />

            {/* Hand-painted 2D portrait inside hex bezel */}
            <g clipPath={`url(#${uid}-hex-clip)`}>
                <image
                    href={portraitSrc}
                    x={frame.x}
                    y={frame.y}
                    width={frame.size}
                    height={frame.size}
                    preserveAspectRatio="xMidYMid slice"
                    imageRendering="auto"
                    onError={() => setImgFailed(true)}
                />
                <rect x="13" y="31" width="84" height="84" fill={`url(#${uid}-vignette)`} />
                <polygon points={HEX_INNER} fill={`url(#${uid}-glass-glint)`} />
            </g>

            {/* Inner crisp brass fillet rim */}
            <polygon
                points={HEX_INNER}
                fill="none"
                stroke={`url(#${uid}-brass-rim)`}
                strokeWidth="1.8"
                strokeLinejoin="round"
            />

            {/* Upper-left specular gleam along brass bezel */}
            <polyline
                points="14.2,94.5 14.2,49.4 55,25.6 93.8,48.0"
                fill="none"
                stroke="rgba(255, 252, 232, 0.48)"
                strokeWidth="1.35"
                strokeLinecap="round"
                strokeLinejoin="round"
            />

            {/* 6 corner antique-brass rivets */}
            {HEX_RIVETS.map(([rx, ry], idx) => (
                <g key={idx}>
                    <circle cx={rx} cy={ry} r="2.2" fill="#3a230b" />
                    <circle cx={rx} cy={ry} r="1.55" fill={`url(#${uid}-gold)`} />
                    <circle cx={rx - 0.45} cy={ry - 0.45} r="0.45" fill="#fffdf2" opacity="0.85" />
                </g>
            ))}

            {/* Leader golden crown finial crest */}
            {isLeader && (
                <g>
                    <path
                        d="M 41.5 23.2 L 44.2 12.2 L 50.4 17.8 L 55 8.8 L 59.6 17.8 L 65.8 12.2 L 68.5 23.2 Q 55 26.4 41.5 23.2 Z"
                        fill={`url(#${uid}-gold)`}
                        stroke="#3b2309"
                        strokeWidth="1.55"
                        strokeLinejoin="round"
                    />
                    <path
                        d="M 45.5 21.6 Q 55 23.8 64.5 21.6"
                        fill="none"
                        stroke="#7a4c12"
                        strokeWidth="1.15"
                        strokeLinecap="round"
                    />
                    <circle cx="44.2" cy="11.6" r="1.8" fill="#fff7cc" stroke="#5a360c" strokeWidth="0.9" />
                    <circle cx="55" cy="8.2" r="2.2" fill="#fff7cc" stroke="#5a360c" strokeWidth="0.9" />
                    <circle cx="65.8" cy="11.6" r="1.8" fill="#fff7cc" stroke="#5a360c" strokeWidth="0.9" />
                    <circle cx="55" cy="18.8" r="1.9" fill={pal.coatLight} stroke="#3b2309" strokeWidth="0.8" />
                </g>
            )}

            {/* Bot difficulty jewel crest badge */}
            {isBot && (
                <g>
                    <rect
                        x="35"
                        y="116"
                        width="40"
                        height="14.5"
                        rx="7.25"
                        fill="#0f172a"
                        stroke={`url(#${uid}-brass-rim)`}
                        strokeWidth="1.7"
                    />
                    <rect
                        x="37.2"
                        y="118.2"
                        width="35.6"
                        height="10.1"
                        rx="5"
                        fill="#182334"
                        stroke="rgba(255, 255, 255, 0.1)"
                        strokeWidth="0.8"
                    />
                    {botPipOffsets.map((dx, i) => (
                        <g key={i}>
                            <circle cx={55 + dx} cy="123.25" r="3.4" fill={tier.glow} opacity="0.28" />
                            <circle
                                cx={55 + dx}
                                cy="123.25"
                                r="2.45"
                                fill={`url(#${uid}-led)`}
                                stroke="#09101c"
                                strokeWidth="0.7"
                            />
                        </g>
                    ))}
                </g>
            )}
        </svg>
    );
}
