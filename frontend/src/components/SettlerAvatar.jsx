import React, { useId } from 'react';

export const CHARACTERS = [
    { id: 'captain', name: 'Captain', title: 'Explorer', gender: 'male' },
    { id: 'merchant', name: 'Merchant', title: 'Trader', gender: 'male' },
    { id: 'navigator', name: 'Navigator', title: 'Wayfarer', gender: 'female' },
    { id: 'artisan', name: 'Artisan', title: 'Builder', gender: 'female' }
];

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

function resolvePalette(seatIndex) {
    const n = Number.isFinite(seatIndex) ? Math.trunc(seatIndex) : 0;
    const idx = ((n % SEAT_PALETTES.length) + SEAT_PALETTES.length) % SEAT_PALETTES.length;
    return { pal: SEAT_PALETTES[idx], safeIndex: idx };
}

function resolveBotTierColor(botDifficulty) {
    if (botDifficulty === 'Hard' || botDifficulty === 2) return '#f59e0b';
    if (botDifficulty === 'Easy' || botDifficulty === 0) return '#60a5fa';
    return '#34d399';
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
                <stop offset="0%" stopColor="#fff2b8" />
                <stop offset="42%" stopColor="#e6bd5c" />
                <stop offset="76%" stopColor="#b57d24" />
                <stop offset="100%" stopColor="#f5d98a" />
            </linearGradient>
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
        // Male 2: Noble Trader with feathered beret, goatee, quilted vest & gold medallion
        return (
            <>
                {!portraitMode && (
                    <>
                        {/* Boots & legs */}
                        <rect x="38" y="114" width="13" height="27" rx="5" fill="#2c2420" stroke="#1b140d" strokeWidth="2.2" />
                        <rect x="59" y="114" width="13" height="27" rx="5" fill="#2c2420" stroke="#1b140d" strokeWidth="2.2" />
                        <path d="M34 136 Q34 132 42 132 H51 V145 H34 Z" fill="#52321e" stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
                        <path d="M59 132 H68 Q76 132 76 136 V145 H59 Z" fill="#52321e" stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
                        <path d="M37 136 H47" stroke="rgba(255, 240, 210, 0.25)" strokeWidth="1.4" strokeLinecap="round" />
                        <path d="M63 136 H73" stroke="rgba(255, 240, 210, 0.25)" strokeWidth="1.4" strokeLinecap="round" />
                    </>
                )}
                {/* Arms with puffy sleeves */}
                <path d="M29 66 C18 71 16 90 21 107 L32 105 C30 92 31 82 35 76 Z" fill={creamFill} stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
                <path d="M81 66 C92 71 94 90 89 107 L78 105 C80 92 79 82 75 76 Z" fill={creamFill} stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
                {!portraitMode && (
                    <>
                        <circle cx="25" cy="108" r="5" fill={skinFill} stroke="#1b140d" strokeWidth="1.8" />
                        <circle cx="85" cy="108" r="5" fill={skinFill} stroke="#1b140d" strokeWidth="1.8" />
                    </>
                )}
                {/* Noble tunic + quilted vest */}
                <path d="M33 64 L77 64 L80 116 C64 120 46 120 30 116 Z" fill={coatDarkFill} stroke="#1b140d" strokeWidth="2.2" strokeLinejoin="round" />
                <path d="M35 64 L75 64 L74 102 L36 102 Z" fill={coatFill} stroke="#1b140d" strokeWidth="2" strokeLinejoin="round" />
                {/* Subtle sunlit vest highlight */}
                <path d="M38 66 L48 66 L46 95 L38 95 Z" fill="rgba(255, 255, 255, 0.12)" />
                {/* Gold chain & medallion */}
                <path d="M40 65 Q55 83 70 65" fill="none" stroke={goldFill} strokeWidth="2.7" strokeLinecap="round" />
                <circle cx="55" cy="81" r="4.6" fill={goldFill} stroke="#3b2416" strokeWidth="1.5" />
                <circle cx="53.8" cy="79.8" r="1.2" fill="#fff9db" opacity="0.85" />
                {/* Trade satchel strap & belt */}
                <line x1="36" y1="65" x2="73" y2="104" stroke="#5c3a1d" strokeWidth="4" />
                {!portraitMode && (
                    <>
                        <rect x="65" y="100" width="14" height="14" rx="3" fill="#7c4a21" stroke="#1b140d" strokeWidth="1.8" />
                        <rect x="31" y="96" width="48" height="7" rx="2" fill="#3a2314" stroke="#1b140d" strokeWidth="1.8" />
                        <rect x="49" y="95" width="12" height="9" rx="2" fill={goldFill} stroke="#3b2416" strokeWidth="1.6" />
                    </>
                )}
                {/* Neck shadow */}
                <ellipse cx="55" cy="62" rx="7" ry="4" fill={pal.skinShadow} />
                {/* Head */}
                <circle cx="55" cy="42" r="18" fill={skinFill} stroke="#1b140d" strokeWidth="2.2" />
                {/* Warm cheek shading */}
                <ellipse cx="44" cy="46.5" rx="3.2" ry="1.8" fill="rgba(216, 102, 82, 0.22)" />
                <ellipse cx="66" cy="46.5" rx="3.2" ry="1.8" fill="rgba(216, 102, 82, 0.22)" />
                {/* Short dark hair + trimmed goatee */}
                <path d="M37 38 C37 26 73 26 73 38 C68 33 42 33 37 38 Z" fill="#2d1f18" />
                <path d="M47 54 Q55 62 63 54 Q59 57 55 57 Q51 57 47 54 Z" fill="#2d1f18" />
                {/* Eyebrows, eyes & catchlights */}
                <path d="M45 38 Q48.5 36.4 52 38" fill="none" stroke="#2d1f18" strokeWidth="1.5" strokeLinecap="round" />
                <path d="M58 38 Q61.5 36.4 65 38" fill="none" stroke="#2d1f18" strokeWidth="1.5" strokeLinecap="round" />
                <circle cx="48.5" cy="42" r="2.25" fill="#1b140d" />
                <circle cx="61.5" cy="42" r="2.25" fill="#1b140d" />
                <circle cx="47.8" cy="41.2" r="0.75" fill="#ffffff" opacity="0.9" />
                <circle cx="60.8" cy="41.2" r="0.75" fill="#ffffff" opacity="0.9" />
                <path d="M49 49 Q55 53.5 61 49" fill="none" stroke="#6b3e2e" strokeWidth="1.8" strokeLinecap="round" />
                {/* Beret cap */}
                <path d="M33 31 C33 17 72 13 78 27 C80 31 74 35 66 34 C53 31 41 33 33 31 Z" fill={coatFill} stroke="#1b140d" strokeWidth="2.2" strokeLinejoin="round" />
                <path d="M40 25 Q54 18 68 23" fill="none" stroke="rgba(255, 255, 255, 0.24)" strokeWidth="2" strokeLinecap="round" />
                <path d="M72 22 Q86 12 84 4 Q76 11 70 20 Z" fill={isLeader ? goldFill : pal.trim} stroke="#3b2416" strokeWidth="1.5" strokeLinejoin="round" />
            </>
        );
    }

    if (characterId === 'navigator') {
        // Female 1: Wayfarer with long flowing dark hair, coastal gown & oak staff
        return (
            <>
                {!portraitMode && (
                    <>
                        {/* Wayfarer staff */}
                        <line x1="20" y1="22" x2="29" y2="144" stroke="#5b3a1e" strokeWidth="4.6" strokeLinecap="round" />
                        <line x1="19.5" y1="24" x2="26.5" y2="115" stroke="rgba(255, 232, 190, 0.22)" strokeWidth="1.4" strokeLinecap="round" />
                        <circle cx="19" cy="19" r="5" fill={isLeader ? goldFill : '#93c5fd'} stroke="#2a1a0d" strokeWidth="1.8" />
                        <circle cx="17.5" cy="17.4" r="1.4" fill="#ffffff" opacity="0.85" />
                    </>
                )}
                {/* Flowing back hair */}
                <path d="M34 38 C28 56 26 78 33 98 L77 98 C84 78 82 56 76 38 Z" fill="#1f1716" stroke="#140d0c" strokeWidth="2" />
                <path d="M36 48 C32 62 32 76 35 88" fill="none" stroke="rgba(160, 145, 190, 0.2)" strokeWidth="2" strokeLinecap="round" />
                {!portraitMode && (
                    <>
                        {/* Shoes */}
                        <ellipse cx="44" cy="141" rx="8" ry="5" fill="#4a2c1a" stroke="#1b140d" strokeWidth="2" />
                        <ellipse cx="66" cy="141" rx="8" ry="5" fill="#4a2c1a" stroke="#1b140d" strokeWidth="2" />
                    </>
                )}
                {/* Arms with cream sleeves */}
                <path d="M32 68 C24 76 23 93 26 106 L34 105 C33 93 34 83 37 77 Z" fill={creamFill} stroke="#1b140d" strokeWidth="2" strokeLinejoin="round" />
                <path d="M78 68 C86 76 87 93 84 106 L76 105 C77 93 76 83 73 77 Z" fill={creamFill} stroke="#1b140d" strokeWidth="2" strokeLinejoin="round" />
                {!portraitMode && (
                    <>
                        <circle cx="29" cy="107" r="4.6" fill={skinFill} stroke="#1b140d" strokeWidth="1.7" />
                        <circle cx="81" cy="107" r="4.6" fill={skinFill} stroke="#1b140d" strokeWidth="1.7" />
                    </>
                )}
                {/* Fitted coastal dress */}
                <path d="M37 64 L73 64 L71 89 L84 139 Q55 144 26 139 L39 89 Z" fill={coatFill} stroke="#1b140d" strokeWidth="2.2" strokeLinejoin="round" />
                {/* Subtle sunlit gown fold */}
                <path d="M43 66 L51 66 L44 136 L34 135 Z" fill="rgba(255, 255, 255, 0.11)" />
                {!portraitMode && (
                    <>
                        {/* Dress gold hem & waist sash */}
                        <path d="M29 131 Q55 135 81 131" fill="none" stroke={pal.trim} strokeWidth="4.2" strokeLinecap="round" />
                        <rect x="37" y="84" width="36" height="6.5" rx="2" fill={pal.trim} stroke="#3b2416" strokeWidth="1.6" />
                        <circle cx="55" cy="87.2" r="4" fill={goldFill} stroke="#3b2416" strokeWidth="1.5" />
                    </>
                )}
                {/* Collar & compass pendant */}
                <path d="M41 64 Q55 75 69 64" fill="none" stroke={pal.trim} strokeWidth="2.4" strokeLinecap="round" />
                <circle cx="55" cy="73" r="3.4" fill={goldFill} stroke="#3b2416" strokeWidth="1.3" />
                <circle cx="54.2" cy="72" r="0.9" fill="#fff9db" opacity="0.85" />
                {/* Neck shadow */}
                <ellipse cx="55" cy="61" rx="6.5" ry="3.8" fill={pal.skinShadow} />
                {/* Head */}
                <circle cx="55" cy="42" r="17.5" fill={skinFill} stroke="#1b140d" strokeWidth="2.2" />
                {/* Warm cheek blush */}
                <ellipse cx="44" cy="46.5" rx="3.2" ry="1.8" fill="rgba(222, 108, 92, 0.24)" />
                <ellipse cx="66" cy="46.5" rx="3.2" ry="1.8" fill="rgba(222, 108, 92, 0.24)" />
                {/* Side-swept dark bangs */}
                <path d="M37 40 C37 22 73 22 73 40 C66 30 48 28 37 40 Z" fill="#1f1716" />
                <path d="M44 27 Q55 23 65 27" fill="none" stroke="rgba(210, 220, 255, 0.22)" strokeWidth="1.8" strokeLinecap="round" />
                {/* Eyes, subtle lashes & smile */}
                <circle cx="48.5" cy="42.5" r="2.25" fill="#1b140d" />
                <circle cx="61.5" cy="42.5" r="2.25" fill="#1b140d" />
                <circle cx="47.8" cy="41.7" r="0.75" fill="#ffffff" opacity="0.9" />
                <circle cx="60.8" cy="41.7" r="0.75" fill="#ffffff" opacity="0.9" />
                <path d="M49.5 50 Q55 54 60.5 50" fill="none" stroke="#8a4438" strokeWidth="1.8" strokeLinecap="round" />
                {/* Hairband / circlet */}
                <path d="M39 33 Q55 26 71 33" fill="none" stroke={goldFill} strokeWidth="2.7" strokeLinecap="round" />
                {isLeader && <polygon points="55,22 59,28 55,31 51,28" fill={goldFill} stroke="#3b2416" strokeWidth="1.2" />}
            </>
        );
    }

    if (characterId === 'artisan') {
        // Female 2: Builder with braided auburn hair, shoulder mantle, sash & builder emblem
        return (
            <>
                {/* Auburn back hair & side braid */}
                <path d="M36 38 C32 54 30 72 34 86 L76 86 C80 72 78 54 74 38 Z" fill="#7c341d" stroke="#2d1209" strokeWidth="2" />
                <path d="M72 52 Q83 68 78 92 Q74 96 71 91 Q74 72 67 56 Z" fill="#8f3d22" stroke="#2d1209" strokeWidth="1.8" />
                <path d="M73 61 Q78 70 75 84" fill="none" stroke="rgba(255, 195, 145, 0.28)" strokeWidth="1.6" strokeLinecap="round" />
                {!portraitMode && (
                    <>
                        <circle cx="75.5" cy="92" r="3" fill={goldFill} stroke="#3b2416" strokeWidth="1.3" />
                        {/* Shoes */}
                        <ellipse cx="44" cy="141" rx="8" ry="5" fill="#3a2314" stroke="#1b140d" strokeWidth="2" />
                        <ellipse cx="66" cy="141" rx="8" ry="5" fill="#3a2314" stroke="#1b140d" strokeWidth="2" />
                    </>
                )}
                {/* Arms */}
                <path d="M31 68 C22 76 21 93 25 106 L34 105 C32 93 33 83 36 77 Z" fill={coatDarkFill} stroke="#1b140d" strokeWidth="2" strokeLinejoin="round" />
                <path d="M79 68 C88 76 89 93 85 106 L76 105 C78 93 77 83 74 77 Z" fill={coatDarkFill} stroke="#1b140d" strokeWidth="2" strokeLinejoin="round" />
                {!portraitMode && (
                    <>
                        <circle cx="29" cy="107" r="4.6" fill={skinFill} stroke="#1b140d" strokeWidth="1.7" />
                        <circle cx="81" cy="107" r="4.6" fill={skinFill} stroke="#1b140d" strokeWidth="1.7" />
                    </>
                )}
                {/* Layered robe/gown */}
                <path d="M36 64 L74 64 L73 91 L85 139 Q55 144 25 139 L37 91 Z" fill={coatFill} stroke="#1b140d" strokeWidth="2.2" strokeLinejoin="round" />
                {/* Vertical cream center panel */}
                <path d="M48 64 L62 64 L66 139 L44 139 Z" fill={pal.trim} opacity="0.92" stroke="#1b140d" strokeWidth="1.3" />
                {/* Shoulder mantle */}
                <path d="M31 66 Q55 82 79 66 L76 59 Q55 68 34 59 Z" fill={coatDarkFill} stroke="#1b140d" strokeWidth="2" strokeLinejoin="round" />
                <path d="M36 63 Q55 72 74 63" fill="none" stroke="rgba(255, 240, 200, 0.25)" strokeWidth="1.4" strokeLinecap="round" />
                {!portraitMode && (
                    <>
                        {/* Belt & golden hex clasp */}
                        <rect x="36" y="88" width="38" height="6.5" rx="2" fill="#3a2314" stroke="#1b140d" strokeWidth="1.7" />
                        <polygon points="55,85 61,88.5 61,94 55,97.5 49,94 49,88.5" fill={goldFill} stroke="#3b2416" strokeWidth="1.4" />
                    </>
                )}
                {/* Neck shadow */}
                <ellipse cx="55" cy="61" rx="6.5" ry="3.8" fill={pal.skinShadow} />
                {/* Head */}
                <circle cx="55" cy="42" r="17.5" fill={skinFill} stroke="#1b140d" strokeWidth="2.2" />
                {/* Warm cheek blush */}
                <ellipse cx="44" cy="46.5" rx="3.2" ry="1.8" fill="rgba(222, 108, 92, 0.24)" />
                <ellipse cx="66" cy="46.5" rx="3.2" ry="1.8" fill="rgba(222, 108, 92, 0.24)" />
                {/* Auburn hair crown */}
                <path d="M37 40 C37 21 73 21 73 40 C68 30 58 28 55 33 C52 28 42 30 37 40 Z" fill="#7c341d" />
                <path d="M43 26 Q55 22 67 26" fill="none" stroke="rgba(255, 198, 145, 0.34)" strokeWidth="1.8" strokeLinecap="round" />
                {/* Eyes & smile */}
                <circle cx="48.5" cy="42.5" r="2.25" fill="#1b140d" />
                <circle cx="61.5" cy="42.5" r="2.25" fill="#1b140d" />
                <circle cx="47.8" cy="41.7" r="0.75" fill="#ffffff" opacity="0.9" />
                <circle cx="60.8" cy="41.7" r="0.75" fill="#ffffff" opacity="0.9" />
                <path d="M49.5 50 Q55 54 60.5 50" fill="none" stroke="#8a4438" strokeWidth="1.8" strokeLinecap="round" />
                {/* Golden circlet */}
                <path d="M38.5 34 Q55 28 71.5 34" fill="none" stroke={goldFill} strokeWidth="3" strokeLinecap="round" />
                <circle cx="55" cy="29.5" r={isLeader ? 4 : 3.2} fill={isLeader ? '#fde047' : goldFill} stroke="#3b2416" strokeWidth="1.4" />
                <circle cx="54" cy="28.6" r="0.9" fill="#ffffff" opacity="0.85" />
            </>
        );
    }

    // Male 1 (default): Captain Explorer with wide-brim hat, beard, cloak & brass buckle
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
                    {/* Boots & legs */}
                    <rect x="37" y="114" width="14" height="27" rx="5" fill="#3a2f2a" stroke="#1b140d" strokeWidth="2.2" />
                    <rect x="59" y="114" width="14" height="27" rx="5" fill="#3a2f2a" stroke="#1b140d" strokeWidth="2.2" />
                    <path d="M33 136 Q33 132 41 132 H51 V145 H33 Q30 142 33 136 Z" fill="#4a2c1a" stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
                    <path d="M59 132 H69 Q77 132 77 136 Q80 142 77 145 H59 Z" fill="#4a2c1a" stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
                    <path d="M36 136 H47" stroke="rgba(255, 240, 210, 0.24)" strokeWidth="1.4" strokeLinecap="round" />
                    <path d="M63 136 H74" stroke="rgba(255, 240, 210, 0.24)" strokeWidth="1.4" strokeLinecap="round" />
                    {/* Cape back */}
                    <path d="M32 64 Q55 58 78 64 L85 118 Q55 126 25 118 Z" fill={coatDarkFill} stroke="#1b140d" strokeWidth="2.2" strokeLinejoin="round" />
                </>
            )}
            {/* Arms */}
            <path d="M29 68 C19 72 17 92 21 108 L31 106 C30 92 31 82 35 76 Z" fill={coatFill} stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
            <path d="M81 68 C91 72 93 92 89 108 L79 106 C80 92 79 82 75 76 Z" fill={coatFill} stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
            {!portraitMode && (
                <>
                    <circle cx="25" cy="109" r="5" fill={skinFill} stroke="#1b140d" strokeWidth="1.8" />
                    <circle cx="85" cy="109" r="5" fill={skinFill} stroke="#1b140d" strokeWidth="1.8" />
                </>
            )}
            {/* Coat / Tunic */}
            <path d="M32 64 L78 64 L81 116 C64 121 46 121 29 116 Z" fill={coatFill} stroke="#1b140d" strokeWidth="2.3" strokeLinejoin="round" />
            <path d="M35 66 L46 66 L44 114 L33 113 Z" fill="rgba(255, 255, 255, 0.1)" />
            <rect x="49" y="64" width="12" height="53" fill={pal.trim} opacity="0.92" />
            <line x1="55" y1="64" x2="55" y2="117" stroke="#1b140d" strokeWidth="1.5" opacity="0.4" />
            {!portraitMode && (
                <>
                    {/* Belt + brass buckle */}
                    <rect x="30" y="96" width="50" height="8" rx="2" fill="#3a2314" stroke="#1b140d" strokeWidth="1.9" />
                    <rect x="49" y="95" width="12" height="10" rx="2" fill={goldFill} stroke="#3b2416" strokeWidth="1.8" />
                </>
            )}
            {/* Scarf / Collar */}
            <path d="M36 60 Q55 72 74 60 L72 68 Q55 80 38 68 Z" fill={pal.scarf} stroke="#1b140d" strokeWidth="1.8" strokeLinejoin="round" />
            <path d="M40 64 Q55 72 70 64" fill="none" stroke="rgba(255, 255, 255, 0.28)" strokeWidth="1.4" strokeLinecap="round" />
            {/* Head */}
            <circle cx="55" cy="42" r="18" fill={skinFill} stroke="#1b140d" strokeWidth="2.2" />
            {/* Warm cheek shading */}
            <ellipse cx="44" cy="45.5" rx="3" ry="1.6" fill="rgba(216, 102, 82, 0.2)" />
            <ellipse cx="66" cy="45.5" rx="3" ry="1.6" fill="rgba(216, 102, 82, 0.2)" />
            {/* Explorer beard */}
            <path d="M39 46 C39 60 71 60 71 46 C66 52 44 52 39 46 Z" fill="#6b341a" stroke="#2d140a" strokeWidth="1.4" />
            <path d="M45 53 Q55 57.5 65 53" fill="none" stroke="rgba(205, 130, 82, 0.28)" strokeWidth="1.5" strokeLinecap="round" />
            {/* Eyebrows, eyes & warm smile */}
            <path d="M45 38.2 Q48.5 36.8 52 38.2" fill="none" stroke="#4a2310" strokeWidth="1.5" strokeLinecap="round" />
            <path d="M58 38.2 Q61.5 36.8 65 38.2" fill="none" stroke="#4a2310" strokeWidth="1.5" strokeLinecap="round" />
            <circle cx="48.5" cy="42" r="2.25" fill="#1b140d" />
            <circle cx="61.5" cy="42" r="2.25" fill="#1b140d" />
            <circle cx="47.8" cy="41.2" r="0.75" fill="#ffffff" opacity="0.9" />
            <circle cx="60.8" cy="41.2" r="0.75" fill="#ffffff" opacity="0.9" />
            <path d="M49 50 Q55 54 61 50" fill="none" stroke="#f5e1cf" strokeWidth="1.5" strokeLinecap="round" opacity="0.75" />
            {/* Explorer Hat */}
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
    const resolvedId = avatarId || CHARACTERS[safeIndex % CHARACTERS.length].id;
    const tierColor = resolveBotTierColor(botDifficulty);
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
            {renderSharedDefs(uid, pal, tierColor)}
            <defs>
                <clipPath id={`${uid}-clip`}>
                    <circle cx="32" cy="32" r="28" />
                </clipPath>
            </defs>

            {/* Circular badge backdrop tinted with seat palette */}
            <circle cx="32" cy="32" r="29" fill={isBot ? `url(#${uid}-bot-bg)` : `url(#${uid}-portrait-bg)`} />

            {/* Subtle seat-color inner glow for bots so seat identity remains clear */}
            {isBot && (
                <circle
                    cx="32"
                    cy="32"
                    r="27"
                    fill="none"
                    stroke={pal.coat}
                    strokeWidth="3.2"
                    opacity="0.55"
                />
            )}

            {/* Zoomed head-and-shoulders character bust */}
            <g clipPath={`url(#${uid}-clip)`}>
                {isBot ? (
                    <g transform="translate(32, 35.5) scale(0.84) translate(-55, -41)">
                        {renderBotArt(uid, tierColor, true)}
                    </g>
                ) : (
                    <g transform="translate(32, 33.5) scale(0.92) translate(-55, -44)">
                        {renderCharacterArt(resolvedId, pal, false, uid, true)}
                    </g>
                )}
                {/* Soft lower vignette inside circular badge */}
                <circle cx="32" cy="32" r="28" fill="none" stroke="rgba(8, 12, 20, 0.32)" strokeWidth="2.4" />
            </g>

            {/* Crisp brass-rimmed circular medallion frame */}
            <circle cx="32" cy="32" r="29.5" fill="none" stroke={`url(#${uid}-brass-rim)`} strokeWidth="2.8" />
            <path
                d="M 14 14 A 26 26 0 0 1 46 10"
                fill="none"
                stroke="rgba(255, 252, 235, 0.55)"
                strokeWidth="1.2"
                strokeLinecap="round"
            />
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
    const resolvedId = avatarId || CHARACTERS[safeIndex % CHARACTERS.length].id;
    const tierColor = resolveBotTierColor(botDifficulty);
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

    if (isBot) {
        return (
            <svg width={size} height={height} viewBox="0 0 110 162" className="settler-svg is-bot" aria-hidden="true">
                {renderSharedDefs(uid, pal, tierColor)}
                <ellipse cx="55" cy="146" rx="34" ry="9" fill="rgba(4, 14, 24, 0.42)" />
                {renderBotArt(uid, tierColor, false)}
            </svg>
        );
    }

    return (
        <svg width={size} height={height} viewBox="0 0 110 162" className="settler-svg" aria-hidden="true">
            {renderSharedDefs(uid, pal, tierColor)}
            <ellipse cx="55" cy="146" rx="34" ry="9" fill="rgba(4, 14, 24, 0.42)" />
            {renderCharacterArt(resolvedId, pal, isLeader, uid, false)}
        </svg>
    );
}
