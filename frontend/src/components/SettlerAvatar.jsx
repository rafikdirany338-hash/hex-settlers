import React, { useId } from 'react';
import {
    CHARACTERS,
    FIGURINE_CLOAKS,
    FIGURINE_TONES,
    FIGURINE_HAIR_COLORS,
    parseAvatarSpec
} from '../avatarSpec.js';

export { CHARACTERS };

const SEAT_PALETTES = [
    {
        light: '#e56250',
        main: '#c94030',
        dark: '#7f2116',
        trim: '#f5d277',
        scarf: '#eab85a',
        bgTop: '#5f251e',
        bgBottom: '#261010',
        gem: '#ef4444'
    },
    {
        light: '#5a8ef7',
        main: '#2563eb',
        dark: '#17388a',
        trim: '#dbeafe',
        scarf: '#93c5fd',
        bgTop: '#1d3c73',
        bgBottom: '#0e1b33',
        gem: '#3b82f6'
    },
    {
        light: '#f5a336',
        main: '#d97706',
        dark: '#8d4803',
        trim: '#fef3c7',
        scarf: '#fcd77c',
        bgTop: '#633c12',
        bgBottom: '#261708',
        gem: '#f59e0b'
    },
    {
        light: '#39b372',
        main: '#1f8a52',
        dark: '#125331',
        trim: '#d1fae5',
        scarf: '#77e2ab',
        bgTop: '#174d33',
        bgBottom: '#0b2218',
        gem: '#22c55e'
    }
];

const ARCHETYPE_DEFAULTS = {
    captain: {
        hair: '#5c311b',
        hairLight: '#8a5030',
        skin: { light: '#f6dac4', main: '#e6b896', shadow: '#c28e69' },
        hatColor: '#45281c',
        hatLight: '#6b422e',
        hatDark: '#23130c'
    },
    merchant: {
        hair: '#322219',
        hairLight: '#593e2e',
        skin: { light: '#e8bc9a', main: '#cf956c', shadow: '#a66f49' },
        hatColor: '#5c2c24',
        hatLight: '#844237',
        hatDark: '#2e1510'
    },
    navigator: {
        hair: '#1f181c',
        hairLight: '#453742',
        skin: { light: '#fce3cd', main: '#ecc4a4', shadow: '#c89874' },
        hatColor: '#253147',
        hatLight: '#3f5273',
        hatDark: '#121926'
    },
    artisan: {
        hair: '#7e371f',
        hairLight: '#ad5331',
        skin: { light: '#dca884', main: '#bc8159', shadow: '#905d3a' },
        hatColor: '#364538',
        hatLight: '#526855',
        hatDark: '#1c241d'
    }
};

function resolveSeatPalette(seatIndex) {
    const n = Number.isFinite(seatIndex) ? Math.trunc(seatIndex) : 0;
    const idx = ((n % SEAT_PALETTES.length) + SEAT_PALETTES.length) % SEAT_PALETTES.length;
    return { seatPal: SEAT_PALETTES[idx], safeIndex: idx };
}

function resolveMaterialPalette(spec, seatPal) {
    const arch = ARCHETYPE_DEFAULTS[spec.base] || ARCHETYPE_DEFAULTS.captain;
    const cloakOpt = FIGURINE_CLOAKS.find((c) => c.id === spec.cloak) || FIGURINE_CLOAKS[0];
    const toneOpt = FIGURINE_TONES.find((t) => t.id === spec.tone) || FIGURINE_TONES[0];
    const hairOpt = FIGURINE_HAIR_COLORS.find((h) => h.id === spec.hair) || FIGURINE_HAIR_COLORS[0];

    const cloak = cloakOpt.main ? cloakOpt : seatPal;
    const customSkin = toneOpt.main ? toneOpt : arch.skin;

    if (spec.finish === 'wood') {
        return {
            isCarved: true,
            stroke: '#2c170b',
            strokeSoft: '#4f2c16',
            coatLight: '#c8955c',
            coat: '#9b6434',
            coatDark: '#5d371a',
            trim: '#eed289',
            scarf: '#b98249',
            skinLight: '#f0d4a4',
            skin: '#d7af74',
            skinShadow: '#a77842',
            hair: '#5a3218',
            hairLight: '#7c4926',
            hatLight: '#b37b46',
            hat: '#7e4e26',
            hatDark: '#472811',
            boots: '#4d2d16',
            pants: '#6b4222',
            leather: '#4d2d16',
            sleeveLight: '#e3be8a',
            sleeve: '#c7995f',
            sleeveDark: '#926738',
            eye: '#26140a',
            eyeHighlight: '#f7e5be',
            blush: 'rgba(130, 72, 32, 0.22)',
            mouth: '#5a331a',
            metalLight: '#fff0be',
            metal: '#e0ad4a',
            metalDark: '#8c5d16',
            rim: 'rgba(255, 232, 184, 0.42)',
            plinthTop: '#9c6839',
            plinthMid: '#683f1f',
            plinthBot: '#39210e',
            plinthRim: '#e8bd5c',
            bgTop: '#4e3522',
            bgBottom: '#21150c',
            grainOpacity: 0.22
        };
    }

    if (spec.finish === 'bronze') {
        return {
            isCarved: true,
            stroke: '#221810',
            strokeSoft: '#3d2f22',
            coatLight: '#cfa064',
            coat: '#956838',
            coatDark: '#4f3821',
            trim: '#fce19a',
            scarf: '#b5844a',
            skinLight: '#f2cc8f',
            skin: '#c99754',
            skinShadow: '#855c2e',
            hair: '#4a3a2c',
            hairLight: '#705840',
            hatLight: '#c49354',
            hat: '#7d5730',
            hatDark: '#3f2e1d',
            boots: '#3b3328',
            pants: '#58442e',
            leather: '#3b2c1d',
            sleeveLight: '#dfb577',
            sleeve: '#aa7a42',
            sleeveDark: '#694926',
            eye: '#1c1510',
            eyeHighlight: '#fff4cf',
            blush: 'rgba(65, 118, 98, 0.16)',
            mouth: '#4a311c',
            metalLight: '#fff6cc',
            metal: '#ecc15f',
            metalDark: '#875714',
            rim: 'rgba(255, 239, 188, 0.56)',
            plinthTop: '#7a6345',
            plinthMid: '#4c3f2e',
            plinthBot: '#25211a',
            plinthRim: '#f1c764',
            bgTop: '#453b2d',
            bgBottom: '#1c1914',
            grainOpacity: 0
        };
    }

    if (spec.finish === 'ivory') {
        return {
            isCarved: true,
            stroke: '#3c3128',
            strokeSoft: '#6a5b4d',
            coatLight: '#fffdf7',
            coat: '#e6dbc8',
            coatDark: '#b9aa92',
            trim: '#ecc358',
            scarf: '#dfd2bc',
            skinLight: '#ffffff',
            skin: '#f2e8d8',
            skinShadow: '#c7b8a2',
            hair: '#c9baa2',
            hairLight: '#e5dac7',
            hatLight: '#fffdf7',
            hat: '#dfd3bf',
            hatDark: '#a89882',
            boots: '#a99982',
            pants: '#d4c8b4',
            leather: '#b5842a',
            sleeveLight: '#ffffff',
            sleeve: '#eee5d5',
            sleeveDark: '#c9bba5',
            eye: '#3c3024',
            eyeHighlight: '#ffffff',
            blush: 'rgba(205, 165, 130, 0.18)',
            mouth: '#7b6856',
            metalLight: '#fff7d4',
            metal: '#f1c453',
            metalDark: '#a37117',
            rim: 'rgba(255, 255, 255, 0.72)',
            plinthTop: '#4b5563',
            plinthMid: '#262d38',
            plinthBot: '#12161d',
            plinthRim: '#f4cd68',
            bgTop: '#404856',
            bgBottom: '#1a1f27',
            grainOpacity: 0
        };
    }

    // Default: hand-painted miniature resin
    return {
        isCarved: false,
        stroke: '#1d140f',
        strokeSoft: '#3d2a20',
        coatLight: cloak.light,
        coat: cloak.main,
        coatDark: cloak.dark,
        trim: cloak.trim,
        scarf: cloak.scarf,
        skinLight: customSkin.light,
        skin: customSkin.main,
        skinShadow: customSkin.shadow,
        hair: hairOpt.hair || arch.hair,
        hairLight: hairOpt.hairLight || arch.hairLight,
        hatLight: arch.hatLight,
        hat: arch.hatColor,
        hatDark: arch.hatDark,
        boots: '#472d1c',
        pants: '#3a302b',
        leather: '#452817',
        sleeveLight: '#fffaf0',
        sleeve: '#ede0ca',
        sleeveDark: '#c4b196',
        eye: '#1c140e',
        eyeHighlight: '#ffffff',
        blush: 'rgba(218, 108, 92, 0.24)',
        mouth: '#7c4133',
        metalLight: '#fff5c8',
        metal: '#ecc15e',
        metalDark: '#9e6817',
        rim: 'rgba(255, 249, 232, 0.34)',
        plinthTop: '#5e412c',
        plinthMid: '#3a2518',
        plinthBot: '#1d120b',
        plinthRim: '#e9bf5d',
        bgTop: cloak.bgTop || seatPal.bgTop,
        bgBottom: cloak.bgBottom || seatPal.bgBottom,
        grainOpacity: 0
    };
}

function resolveBotTier(botDifficulty) {
    if (botDifficulty === 'Hard' || botDifficulty === 2) {
        return {
            key: 'hard',
            pips: 3,
            armorLight: '#475569',
            armorMid: '#1e293b',
            armorDark: '#0b1120',
            trimLight: '#fff6cc',
            trimMid: '#f5b832',
            trimDark: '#9c630c',
            visor: '#f59e0b',
            visorGlow: '#fef08a',
            plinthTop: '#334155',
            plinthMid: '#1e293b',
            plinthBot: '#090f1d'
        };
    }
    if (botDifficulty === 'Easy' || botDifficulty === 0) {
        return {
            key: 'easy',
            pips: 1,
            armorLight: '#cbd5e1',
            armorMid: '#7e8fa3',
            armorDark: '#3f4f63',
            trimLight: '#fff3c4',
            trimMid: '#d9b15f',
            trimDark: '#876424',
            visor: '#38bdf8',
            visorGlow: '#bae6fd',
            plinthTop: '#64748b',
            plinthMid: '#3f4d60',
            plinthBot: '#1e293b'
        };
    }
    return {
        key: 'medium',
        pips: 2,
        armorLight: '#d89b6e',
        armorMid: '#9a603a',
        armorDark: '#4f2f1c',
        trimLight: '#fff2c2',
        trimMid: '#eab354',
        trimDark: '#8f5e16',
        visor: '#10b981',
        visorGlow: '#a7f3d0',
        plinthTop: '#6b4730',
        plinthMid: '#432c1d',
        plinthBot: '#21150e'
    };
}

function renderMaterialDefs(uid, mat, seatPal, tier) {
    return (
        <defs>
            <linearGradient id={`${uid}-coat`} x1="12%" y1="4%" x2="88%" y2="96%">
                <stop offset="0%" stopColor={mat.coatLight} />
                <stop offset="48%" stopColor={mat.coat} />
                <stop offset="100%" stopColor={mat.coatDark} />
            </linearGradient>
            <linearGradient id={`${uid}-coat-side`} x1="0%" y1="0%" x2="100%" y2="100%">
                <stop offset="0%" stopColor={mat.coat} />
                <stop offset="100%" stopColor={mat.coatDark} />
            </linearGradient>
            <linearGradient id={`${uid}-sleeve`} x1="10%" y1="0%" x2="90%" y2="100%">
                <stop offset="0%" stopColor={mat.sleeveLight} />
                <stop offset="55%" stopColor={mat.sleeve} />
                <stop offset="100%" stopColor={mat.sleeveDark} />
            </linearGradient>
            <radialGradient id={`${uid}-skin`} cx="35%" cy="30%" r="68%">
                <stop offset="0%" stopColor={mat.skinLight} />
                <stop offset="58%" stopColor={mat.skin} />
                <stop offset="100%" stopColor={mat.skinShadow} />
            </radialGradient>
            <linearGradient id={`${uid}-hair`} x1="15%" y1="0%" x2="85%" y2="100%">
                <stop offset="0%" stopColor={mat.hairLight} />
                <stop offset="55%" stopColor={mat.hair} />
                <stop offset="100%" stopColor={mat.stroke} />
            </linearGradient>
            <linearGradient id={`${uid}-hat`} x1="15%" y1="0%" x2="85%" y2="100%">
                <stop offset="0%" stopColor={mat.hatLight} />
                <stop offset="52%" stopColor={mat.hat} />
                <stop offset="100%" stopColor={mat.hatDark} />
            </linearGradient>
            <linearGradient id={`${uid}-metal`} x1="10%" y1="0%" x2="90%" y2="100%">
                <stop offset="0%" stopColor={mat.metalLight} />
                <stop offset="46%" stopColor={mat.metal} />
                <stop offset="100%" stopColor={mat.metalDark} />
            </linearGradient>
            <linearGradient id={`${uid}-seat`} x1="0%" y1="0%" x2="100%" y2="100%">
                <stop offset="0%" stopColor={seatPal.light} />
                <stop offset="50%" stopColor={seatPal.main} />
                <stop offset="100%" stopColor={seatPal.dark} />
            </linearGradient>
            <linearGradient id={`${uid}-plinth`} x1="0%" y1="0%" x2="100%" y2="0%">
                <stop offset="0%" stopColor={mat.plinthBot} />
                <stop offset="28%" stopColor={mat.plinthTop} />
                <stop offset="52%" stopColor={mat.plinthMid} />
                <stop offset="80%" stopColor={mat.plinthTop} />
                <stop offset="100%" stopColor={mat.plinthBot} />
            </linearGradient>
            <radialGradient id={`${uid}-plinth-top`} cx="40%" cy="35%" r="65%">
                <stop offset="0%" stopColor={mat.plinthTop} />
                <stop offset="100%" stopColor={mat.plinthBot} />
            </radialGradient>
            <radialGradient id={`${uid}-lantern-glow`} cx="50%" cy="50%" r="50%">
                <stop offset="0%" stopColor="#fff7c2" stopOpacity="0.95" />
                <stop offset="42%" stopColor="#f59e0b" stopOpacity="0.52" />
                <stop offset="100%" stopColor="#f59e0b" stopOpacity="0" />
            </radialGradient>
            <radialGradient id={`${uid}-portrait-bg`} cx="36%" cy="28%" r="74%">
                <stop offset="0%" stopColor={mat.bgTop} />
                <stop offset="62%" stopColor={mat.bgBottom} />
                <stop offset="100%" stopColor="#090c12" />
            </radialGradient>
            <radialGradient id={`${uid}-leader-aura`} cx="50%" cy="48%" r="52%">
                <stop offset="20%" stopColor="#fde68a" stopOpacity="0.55" />
                <stop offset="62%" stopColor="#d99316" stopOpacity="0.22" />
                <stop offset="100%" stopColor="#d99316" stopOpacity="0" />
            </radialGradient>
            <linearGradient id={`${uid}-bot-armor`} x1="12%" y1="4%" x2="88%" y2="96%">
                <stop offset="0%" stopColor={tier.armorLight} />
                <stop offset="50%" stopColor={tier.armorMid} />
                <stop offset="100%" stopColor={tier.armorDark} />
            </linearGradient>
            <linearGradient id={`${uid}-bot-trim`} x1="10%" y1="0%" x2="90%" y2="100%">
                <stop offset="0%" stopColor={tier.trimLight} />
                <stop offset="50%" stopColor={tier.trimMid} />
                <stop offset="100%" stopColor={tier.trimDark} />
            </linearGradient>
            <radialGradient id={`${uid}-bot-visor`} cx="35%" cy="32%" r="68%">
                <stop offset="0%" stopColor="#ffffff" stopOpacity="0.95" />
                <stop offset="38%" stopColor={tier.visorGlow} />
                <stop offset="72%" stopColor={tier.visor} />
                <stop offset="100%" stopColor="#0b1120" />
            </radialGradient>
            <linearGradient id={`${uid}-bot-plinth`} x1="0%" y1="0%" x2="100%" y2="0%">
                <stop offset="0%" stopColor={tier.plinthBot} />
                <stop offset="32%" stopColor={tier.plinthTop} />
                <stop offset="58%" stopColor={tier.plinthMid} />
                <stop offset="84%" stopColor={tier.plinthTop} />
                <stop offset="100%" stopColor={tier.plinthBot} />
            </linearGradient>
            <radialGradient id={`${uid}-vignette`} cx="50%" cy="46%" r="58%">
                <stop offset="60%" stopColor="#000000" stopOpacity="0" />
                <stop offset="100%" stopColor="#070a10" stopOpacity="0.44" />
            </radialGradient>
        </defs>
    );
}

function renderPlinth(uid, mat, seatPal, isBot, tier) {
    const bodyFill = isBot ? `url(#${uid}-bot-plinth)` : `url(#${uid}-plinth)`;
    const rimFill = isBot ? `url(#${uid}-bot-trim)` : `url(#${uid}-metal)`;
    const strokeCol = isBot ? '#0b1120' : mat.stroke;

    return (
        <g>
            {/* Ground contact shadow */}
            <ellipse cx="55" cy="149.5" rx="37" ry="8.8" fill="rgba(4, 12, 20, 0.44)" />

            {/* Lower flared plinth rim */}
            <path
                d="M 19 141.5 C 19 149.5 91 149.5 91 141.5 L 87 135 C 87 142 23 142 23 135 Z"
                fill={bodyFill}
                stroke={strokeCol}
                strokeWidth="1.9"
                strokeLinejoin="round"
            />
            {/* Mid plinth cylinder */}
            <path
                d="M 24 135.5 C 24 142.4 86 142.4 86 135.5 L 84 128 C 84 134 26 134 26 128 Z"
                fill={bodyFill}
                stroke={strokeCol}
                strokeWidth="1.8"
                strokeLinejoin="round"
            />
            {/* Top flat disc where figurine stands */}
            <ellipse cx="55" cy="128" rx="29" ry="7.4" fill={isBot ? tier.plinthTop : `url(#${uid}-plinth-top)`} stroke={strokeCol} strokeWidth="1.6" />

            {/* Seat-color enamel collar ring */}
            <ellipse cx="55" cy="133.5" rx="30" ry="6.7" fill="none" stroke={`url(#${uid}-seat)`} strokeWidth="3.1" opacity="0.96" />

            {/* Brass bottom bevel highlight */}
            <path
                d="M 21 142.8 C 30 148.6 80 148.6 89 142.8"
                fill="none"
                stroke={rimFill}
                strokeWidth="2.0"
                strokeLinecap="round"
            />
            <path
                d="M 28 128.4 C 37 132.4 73 132.4 82 128.4"
                fill="none"
                stroke="rgba(255,252,235,0.28)"
                strokeWidth="1.2"
                strokeLinecap="round"
            />

            {/* Front beveled brass nameplate plaque with seat-color enamel gem */}
            <g>
                <rect x="44" y="137.2" width="22" height="7.6" rx="3.4" fill="#17120e" stroke={rimFill} strokeWidth="1.4" />
                {isBot ? (
                    (tier.pips === 1 ? [0] : tier.pips === 2 ? [-4.5, 4.5] : [-6.2, 0, 6.2]).map((dx, i) => (
                        <circle key={i} cx={55 + dx} cy="141" r="2.0" fill={tier.visor} stroke="#0b1120" strokeWidth="0.6" />
                    ))
                ) : (
                    <>
                        <circle cx="55" cy="141" r="2.45" fill={seatPal.gem} stroke="#231407" strokeWidth="0.7" />
                        <circle cx="54.2" cy="140.2" r="0.75" fill="#ffffff" opacity="0.82" />
                    </>
                )}
            </g>
        </g>
    );
}

function renderLeaderCrown(uid, mat, seatPal) {
    return (
        <g>
            <path
                d="M 41 18.2 L 43.8 8.4 L 50 13.5 L 55 5.4 L 60 13.5 L 66.2 8.4 L 69 18.2 Q 55 21.4 41 18.2 Z"
                fill={`url(#${uid}-metal)`}
                stroke={mat.stroke}
                strokeWidth="1.5"
                strokeLinejoin="round"
            />
            <circle cx="43.8" cy="7.9" r="1.65" fill="#fff7cc" stroke={mat.stroke} strokeWidth="0.8" />
            <circle cx="55" cy="4.9" r="2.0" fill="#fff7cc" stroke={mat.stroke} strokeWidth="0.8" />
            <circle cx="66.2" cy="7.9" r="1.65" fill="#fff7cc" stroke={mat.stroke} strokeWidth="0.8" />
            <circle cx="55" cy="14.5" r="1.8" fill={seatPal.gem} stroke={mat.stroke} strokeWidth="0.7" />
        </g>
    );
}

function renderHeadBackHair(base, uid, mat, hat) {
    if (base === 'navigator') {
        return (
            <g>
                <path
                    d="M 33 42 C 27 59 26 78 32 95 L 78 95 C 84 78 83 59 77 42 Z"
                    fill={`url(#${uid}-hair)`}
                    stroke={mat.stroke}
                    strokeWidth="2.0"
                    strokeLinejoin="round"
                />
                {hat === 'none' && (
                    <path d="M 34 48 C 31 62 32 76 35 86" fill="none" stroke={mat.rim} strokeWidth="1.5" strokeLinecap="round" opacity="0.5" />
                )}
            </g>
        );
    }
    if (base === 'artisan') {
        return (
            <g>
                <path
                    d="M 36 41 C 32 54 31 69 34 83 L 76 83 C 79 69 78 54 74 41 Z"
                    fill={`url(#${uid}-hair)`}
                    stroke={mat.stroke}
                    strokeWidth="2.0"
                    strokeLinejoin="round"
                />
                {/* Sculpted side braid with brass clasp */}
                <path
                    d="M 71 53 Q 82 67 77 91 Q 73 95 70 90 Q 73 72 67 57 Z"
                    fill={`url(#${uid}-hair)`}
                    stroke={mat.stroke}
                    strokeWidth="1.8"
                    strokeLinejoin="round"
                />
                <ellipse cx="73.8" cy="89" rx="3.2" ry="2.2" fill={`url(#${uid}-metal)`} stroke={mat.stroke} strokeWidth="1.1" />
            </g>
        );
    }
    return null;
}

function renderFace(base, uid, mat) {
    const isFemale = base === 'navigator' || base === 'artisan';
    return (
        <g>
            {/* Sculpted ears */}
            <ellipse cx="37.5" cy="48.5" rx="3.0" ry="4.1" fill={mat.skinShadow} stroke={mat.stroke} strokeWidth="1.6" />
            <ellipse cx="72.5" cy="48.5" rx="3.0" ry="4.1" fill={mat.skinShadow} stroke={mat.stroke} strokeWidth="1.6" />

            {/* Neck shadow */}
            <rect x="48.5" y="61" width="13" height="8" rx="3.5" fill={mat.skinShadow} stroke={mat.stroke} strokeWidth="1.6" />

            {/* Sculpted rounded miniature head */}
            <ellipse cx="55" cy="47.5" rx={isFemale ? 17.2 : 17.8} ry={isFemale ? 17.0 : 17.6} fill={`url(#${uid}-skin)`} stroke={mat.stroke} strokeWidth="2.2" />

            {/* Studio rim highlight on left cheek/temple */}
            <path
                d="M 41.2 40 C 39.2 45 39.4 51 42.2 56"
                fill="none"
                stroke={mat.rim}
                strokeWidth="2.2"
                strokeLinecap="round"
                opacity="0.7"
            />

            {/* Soft cheek warmth */}
            <ellipse cx="44.8" cy="52" rx="3.1" ry="1.7" fill={mat.blush} />
            <ellipse cx="65.2" cy="52" rx="3.1" ry="1.7" fill={mat.blush} />

            {/* Archetype hair fringe */}
            {base === 'captain' && (
                <path d="M 38 44 C 38 30 72 30 72 44 C 66 38 44 38 38 44 Z" fill={`url(#${uid}-hair)`} stroke={mat.stroke} strokeWidth="1.4" />
            )}
            {base === 'merchant' && (
                <path d="M 38 44 C 39 30 71 30 72 44 C 67 38.5 43 38.5 38 44 Z" fill={`url(#${uid}-hair)`} stroke={mat.stroke} strokeWidth="1.4" />
            )}
            {base === 'navigator' && (
                <path d="M 37.5 45 C 37.5 27.5 72.5 27.5 72.5 45 C 66.5 35.5 48.5 33.5 37.5 45 Z" fill={`url(#${uid}-hair)`} stroke={mat.stroke} strokeWidth="1.4" />
            )}
            {base === 'artisan' && (
                <path d="M 37.5 45 C 37.5 27 72.5 27 72.5 45 C 67.5 35.5 58 34 55 38.5 C 52 34 42.5 35.5 37.5 45 Z" fill={`url(#${uid}-hair)`} stroke={mat.stroke} strokeWidth="1.4" />
            )}

            {/* Facial hair for male figurines */}
            {base === 'captain' && (
                <path
                    d="M 40.2 50 C 39.8 64.5 70.2 64.5 69.8 50 C 65 55.5 45 55.5 40.2 50 Z"
                    fill={`url(#${uid}-hair)`}
                    stroke={mat.stroke}
                    strokeWidth="1.5"
                    strokeLinejoin="round"
                />
            )}
            {base === 'merchant' && (
                <path
                    d="M 47.5 58.2 Q 55 66.5 62.5 58.2 Q 58.8 60.8 55 60.8 Q 51.2 60.8 47.5 58.2 Z"
                    fill={`url(#${uid}-hair)`}
                    stroke={mat.stroke}
                    strokeWidth="1.4"
                    strokeLinejoin="round"
                />
            )}

            {/* Sculpted nose bridge */}
            <path d="M 55 47.5 Q 56.6 50.6 54.4 51.5" fill="none" stroke={mat.skinShadow} strokeWidth="1.5" strokeLinecap="round" />

            {/* Eyebrows */}
            <path d="M 44.8 43.2 Q 48.2 41.6 51.5 43.2" fill="none" stroke={mat.hair} strokeWidth={isFemale ? 1.5 : 1.9} strokeLinecap="round" />
            <path d="M 58.5 43.2 Q 61.8 41.6 65.2 43.2" fill="none" stroke={mat.hair} strokeWidth={isFemale ? 1.5 : 1.9} strokeLinecap="round" />

            {/* Painted eyes with crisp specular catchlight */}
            <circle cx="48.5" cy="47.2" r="2.3" fill={mat.eye} />
            <circle cx="61.5" cy="47.2" r="2.3" fill={mat.eye} />
            <circle cx="47.8" cy="46.4" r="0.8" fill={mat.eyeHighlight} opacity="0.92" />
            <circle cx="60.8" cy="46.4" r="0.8" fill={mat.eyeHighlight} opacity="0.92" />

            {/* Smile */}
            <path
                d="M 49.4 55.2 Q 55 59.0 60.6 55.2"
                fill="none"
                stroke={base === 'captain' ? (mat.isCarved ? mat.metalLight : '#f5dfd0') : mat.mouth}
                strokeWidth="1.65"
                strokeLinecap="round"
                opacity={base === 'captain' ? 0.85 : 1}
            />
        </g>
    );
}

function renderHat(base, hatOpt, uid, mat, seatPal) {
    const resolvedHat = hatOpt === 'default'
        ? (base === 'captain' ? 'explorer' : base === 'merchant' ? 'guildcap' : base === 'navigator' ? 'circlet' : 'band')
        : hatOpt;

    if (resolvedHat === 'none') return null;

    // Captain's Signature Explorer Hat: classic rounded wide-brimmed pioneer silhouette
    if (resolvedHat === 'explorer') {
        return (
            <g>
                <path
                    d="M 27.5 39.5 Q 55 28.5 82.5 39.5 Q 84.5 42.6 79 44.2 Q 55 35.8 31 44.2 Q 25.5 42.6 27.5 39.5 Z"
                    fill={`url(#${uid}-hat)`}
                    stroke={mat.stroke}
                    strokeWidth="2.1"
                    strokeLinejoin="round"
                />
                <path
                    d="M 36.5 37.5 C 36.5 21 73.5 21 73.5 37.5 Z"
                    fill={`url(#${uid}-hat)`}
                    stroke={mat.stroke}
                    strokeWidth="2.1"
                    strokeLinejoin="round"
                />
                <path d="M 37.8 34.4 Q 55 28.8 72.2 34.4" fill="none" stroke={`url(#${uid}-metal)`} strokeWidth="3.2" strokeLinecap="round" />
                <path d="M 43 27 Q 55 22.8 66 27" fill="none" stroke={mat.rim} strokeWidth="1.7" strokeLinecap="round" opacity="0.6" />
                <circle cx="55" cy="31.8" r="2.2" fill={seatPal.gem} stroke={mat.stroke} strokeWidth="0.9" />
            </g>
        );
    }

    // Seafarer Hat: cocked naval tricorn with upturned folded brim, gold piping, rosette & plume
    if (resolvedHat === 'tricorn') {
        return (
            <g>
                {/* Small side plume tucked behind left cocked brim */}
                <path
                    d="M 36 27.5 Q 24 17 29.5 10.5 Q 34 15.5 38.5 25.5 Z"
                    fill={mat.trim}
                    stroke={mat.stroke}
                    strokeWidth="1.5"
                    strokeLinejoin="round"
                />
                {/* Rear rounded tricorn crown peeking inside upturned brim */}
                <path
                    d="M 38.5 34.5 C 39.5 21 70.5 21 71.5 34.5 Z"
                    fill={mat.hatDark}
                    stroke={mat.stroke}
                    strokeWidth="1.9"
                    strokeLinejoin="round"
                />
                {/* Dramatic upturned M-arched cocked naval brim */}
                <path
                    d="M 24.5 30.5 C 29 22.5 41 25.5 55 19.2 C 69 25.5 81 22.5 85.5 30.5 Q 83.2 42.2 71.5 40.5 Q 55 37.8 38.5 40.5 Q 26.8 42.2 24.5 30.5 Z"
                    fill={`url(#${uid}-hat)`}
                    stroke={mat.stroke}
                    strokeWidth="2.1"
                    strokeLinejoin="round"
                />
                {/* Gilded brass trim piping along top cocked contour */}
                <path
                    d="M 27.2 29.8 C 31.8 24.8 42.2 27.6 55 21.6 C 67.8 27.6 78.2 24.8 82.8 29.8"
                    fill="none"
                    stroke={`url(#${uid}-metal)`}
                    strokeWidth="2.3"
                    strokeLinecap="round"
                    strokeLinejoin="round"
                />
                <path d="M 31 37 Q 55 33.4 79 37" fill="none" stroke={mat.rim} strokeWidth="1.3" strokeLinecap="round" opacity="0.45" />
                {/* Side brass cockade rosette & seat-color jewel */}
                <circle cx="40.5" cy="31.2" r="4.1" fill={`url(#${uid}-metal)`} stroke={mat.stroke} strokeWidth="1.2" />
                <circle cx="40.5" cy="31.2" r="1.9" fill={seatPal.gem} stroke={mat.stroke} strokeWidth="0.7" />
            </g>
        );
    }

    // Merchant's Signature Guild Cap: structured flat-top Renaissance cap with upturned cuff & brooch
    if (resolvedHat === 'guildcap') {
        return (
            <g>
                {/* Flat-top structured crown */}
                <path
                    d="M 34.5 34.5 L 36.5 23.5 Q 55 20.5 73.5 23.5 L 75.5 34.5 Z"
                    fill={`url(#${uid}-coat)`}
                    stroke={mat.stroke}
                    strokeWidth="2.0"
                    strokeLinejoin="round"
                />
                <path d="M 38.5 25.5 Q 55 23.2 71.5 25.5" fill="none" stroke={mat.rim} strokeWidth="1.5" strokeLinecap="round" opacity="0.52" />
                {/* Upturned fur/trim cuff band */}
                <path
                    d="M 32.5 34.5 C 32.5 29.8 40 31.2 55 30.2 C 70 31.2 77.5 29.8 77.5 34.5 C 77.5 40.5 67 41.2 55 39.2 C 43 41.2 32.5 40.5 32.5 34.5 Z"
                    fill={mat.trim}
                    stroke={mat.stroke}
                    strokeWidth="1.9"
                    strokeLinejoin="round"
                />
                {/* Center gilded guild brooch */}
                <polygon points="55,27.8 59.4,32.2 55,36.6 50.6,32.2" fill={`url(#${uid}-metal)`} stroke={mat.stroke} strokeWidth="1.2" />
                <circle cx="55" cy="32.2" r="1.7" fill={seatPal.gem} />
            </g>
        );
    }

    if (resolvedHat === 'beret') {
        return (
            <g>
                <path
                    d="M 32.5 36.2 C 32.5 21.5 72.5 17 79 31.5 C 81.2 36.5 74.5 40.5 66 39.2 C 53 36.5 41 38.6 32.5 36.2 Z"
                    fill={`url(#${uid}-coat)`}
                    stroke={mat.stroke}
                    strokeWidth="2.1"
                    strokeLinejoin="round"
                />
                <path d="M 39.5 30 Q 54 22.5 69 27.5" fill="none" stroke={mat.rim} strokeWidth="1.9" strokeLinecap="round" opacity="0.6" />
                <path d="M 73 27.5 Q 87.5 16.5 85.2 9.2 Q 77.2 16 70.6 25.5 Z" fill={mat.trim} stroke={mat.stroke} strokeWidth="1.6" strokeLinejoin="round" />
                <circle cx="71.5" cy="27.2" r="3.0" fill={`url(#${uid}-metal)`} stroke={mat.stroke} strokeWidth="1.1" />
            </g>
        );
    }

    if (resolvedHat === 'crown') {
        return (
            <g>
                <path
                    d="M 37.5 37.8 L 39.5 23.8 L 48 30.8 L 55 19.6 L 62 30.8 L 70.5 23.8 L 72.5 37.8 Q 55 41.2 37.5 37.8 Z"
                    fill={`url(#${uid}-metal)`}
                    stroke={mat.stroke}
                    strokeWidth="1.9"
                    strokeLinejoin="round"
                />
                <path d="M 41 36 Q 55 38.5 69 36" fill="none" stroke={mat.metalDark} strokeWidth="1.1" />
                <circle cx="39.5" cy="23" r="1.9" fill="#fff7cc" stroke={mat.stroke} strokeWidth="0.9" />
                <circle cx="55" cy="18.8" r="2.4" fill="#fff7cc" stroke={mat.stroke} strokeWidth="0.9" />
                <circle cx="70.5" cy="23" r="1.9" fill="#fff7cc" stroke={mat.stroke} strokeWidth="0.9" />
                <circle cx="55" cy="33.5" r="2.4" fill={seatPal.gem} stroke={mat.stroke} strokeWidth="0.85" />
            </g>
        );
    }

    if (resolvedHat === 'hood') {
        return (
            <g>
                <path
                    d="M 30 58 C 28 34 40 22 55 22 C 70 22 82 34 80 58 L 73 56 C 74 42 66 32.5 55 32.5 C 44 32.5 36 42 37 56 Z"
                    fill={`url(#${uid}-coat-side)`}
                    stroke={mat.stroke}
                    strokeWidth="2.1"
                    strokeLinejoin="round"
                />
                <path
                    d="M 34 49 C 35 34 44 26 55 26 C 66 26 75 34 76 49"
                    fill="none"
                    stroke={mat.trim}
                    strokeWidth="2.1"
                    strokeLinecap="round"
                    opacity="0.86"
                />
                <path
                    d="M 33.5 39 C 36 30.5 44.5 24.8 54 24.2"
                    fill="none"
                    stroke={mat.rim}
                    strokeWidth="1.7"
                    strokeLinecap="round"
                    opacity="0.58"
                />
            </g>
        );
    }

    if (resolvedHat === 'circlet') {
        return (
            <g>
                <path d="M 38.5 38.5 Q 55 31.2 71.5 38.5" fill="none" stroke={`url(#${uid}-metal)`} strokeWidth="2.8" strokeLinecap="round" />
                <polygon points="55,27.8 58.6,33.5 55,37.2 51.4,33.5" fill={seatPal.gem} stroke={mat.stroke} strokeWidth="1.05" />
                <circle cx="54.2" cy="31.8" r="0.8" fill="#ffffff" opacity="0.85" />
            </g>
        );
    }

    // Artisan jewel band
    return (
        <g>
            <path d="M 38.2 39.2 Q 55 33.0 71.8 39.2" fill="none" stroke={`url(#${uid}-metal)`} strokeWidth="3.2" strokeLinecap="round" />
            <circle cx="55" cy="34.8" r="3.2" fill={`url(#${uid}-metal)`} stroke={mat.stroke} strokeWidth="1.15" />
            <circle cx="55" cy="34.8" r="1.7" fill={seatPal.gem} />
        </g>
    );
}

function renderBody(base, uid, mat, seatPal, portraitMode) {
    if (base === 'merchant') {
        return (
            <g>
                {!portraitMode && (
                    <>
                        <rect x="39" y="108" width="12.5" height="19" rx="4" fill={mat.pants} stroke={mat.stroke} strokeWidth="2.0" />
                        <rect x="58.5" y="108" width="12.5" height="19" rx="4" fill={mat.pants} stroke={mat.stroke} strokeWidth="2.0" />
                        <path d="M 34.5 123 Q 34.5 119 42 119 H 51.5 V 128.5 H 34.5 Z" fill={mat.boots} stroke={mat.stroke} strokeWidth="1.9" strokeLinejoin="round" />
                        <path d="M 58.5 119 H 68 Q 75.5 119 75.5 123 V 128.5 H 58.5 Z" fill={mat.boots} stroke={mat.stroke} strokeWidth="1.9" strokeLinejoin="round" />
                    </>
                )}
                {/* Billowing sleeves */}
                <path d="M 30 68 C 19 74 17 92 22 106 L 32 104 C 31 92 32 82 36 77 Z" fill={`url(#${uid}-sleeve)`} stroke={mat.stroke} strokeWidth="2.0" strokeLinejoin="round" />
                <path d="M 80 68 C 91 74 93 92 88 106 L 78 104 C 79 92 78 82 74 77 Z" fill={`url(#${uid}-sleeve)`} stroke={mat.stroke} strokeWidth="2.0" strokeLinejoin="round" />
                {!portraitMode && (
                    <>
                        <circle cx="26" cy="107" r="4.8" fill={`url(#${uid}-skin)`} stroke={mat.stroke} strokeWidth="1.7" />
                        <circle cx="84" cy="107" r="4.8" fill={`url(#${uid}-skin)`} stroke={mat.stroke} strokeWidth="1.7" />
                    </>
                )}
                {/* Renaissance guild doublet */}
                <path d="M 33.5 66 L 76.5 66 L 79.5 112 C 63 116 47 116 30.5 112 Z" fill={`url(#${uid}-coat-side)`} stroke={mat.stroke} strokeWidth="2.2" strokeLinejoin="round" />
                <path d="M 35.5 66 L 74.5 66 L 73.5 98 L 36.5 98 Z" fill={`url(#${uid}-coat)`} stroke={mat.stroke} strokeWidth="1.9" strokeLinejoin="round" />
                {/* Fur / cream mantle collar */}
                <path d="M 32 66 Q 55 77 78 66 L 76 61.5 Q 55 69.5 34 61.5 Z" fill={mat.trim} stroke={mat.stroke} strokeWidth="1.7" strokeLinejoin="round" />
                {/* Chain of office */}
                <path d="M 41 68.5 Q 55 86 69 68.5" fill="none" stroke={`url(#${uid}-metal)`} strokeWidth="2.8" strokeLinecap="round" />
                <circle cx="55" cy="83.5" r="4.4" fill={`url(#${uid}-metal)`} stroke={mat.stroke} strokeWidth="1.4" />
                <circle cx="55" cy="83.5" r="1.9" fill={seatPal.gem} />
                {/* Rim gleam */}
                <path d="M 38.5 70 L 38.5 96" stroke={mat.rim} strokeWidth="2.0" strokeLinecap="round" opacity="0.55" />
                {!portraitMode && (
                    <>
                        <rect x="31.5" y="94.5" width="47" height="7" rx="2" fill={mat.leather} stroke={mat.stroke} strokeWidth="1.7" />
                        <rect x="49.5" y="93.5" width="11" height="9" rx="2" fill={`url(#${uid}-metal)`} stroke={mat.stroke} strokeWidth="1.4" />
                    </>
                )}
            </g>
        );
    }

    if (base === 'navigator') {
        return (
            <g>
                {/* Flowing sleeves */}
                <path d="M 33 70 C 24 77 23 93 26.5 105 L 34.5 104 C 33.5 92 34.5 83 38 78 Z" fill={`url(#${uid}-sleeve)`} stroke={mat.stroke} strokeWidth="1.9" strokeLinejoin="round" />
                <path d="M 77 70 C 86 77 87 93 83.5 105 L 75.5 104 C 76.5 92 75.5 83 72 78 Z" fill={`url(#${uid}-sleeve)`} stroke={mat.stroke} strokeWidth="1.9" strokeLinejoin="round" />
                {!portraitMode && (
                    <>
                        <circle cx="29.5" cy="105.5" r="4.5" fill={`url(#${uid}-skin)`} stroke={mat.stroke} strokeWidth="1.6" />
                        <circle cx="80.5" cy="105.5" r="4.5" fill={`url(#${uid}-skin)`} stroke={mat.stroke} strokeWidth="1.6" />
                    </>
                )}
                {/* Sculpted flowing dress/cloak */}
                <path d="M 37 66 L 73 66 L 71 89 L 83 127 Q 55 132 27 127 L 39 89 Z" fill={`url(#${uid}-coat)`} stroke={mat.stroke} strokeWidth="2.1" strokeLinejoin="round" />
                <path d="M 42 68 L 49 68 L 42 124 L 33 123 Z" fill={mat.rim} opacity="0.28" />
                {/* High sash & compass clasp */}
                <path d="M 40.5 66.5 Q 55 78 69.5 66.5" fill="none" stroke={mat.trim} strokeWidth="2.8" strokeLinecap="round" />
                <circle cx="55" cy="75.5" r="3.6" fill={`url(#${uid}-metal)`} stroke={mat.stroke} strokeWidth="1.3" />
                <circle cx="55" cy="75.5" r="1.4" fill={seatPal.gem} />
                {!portraitMode && (
                    <>
                        <rect x="37" y="85" width="36" height="6.2" rx="2" fill={mat.trim} stroke={mat.stroke} strokeWidth="1.5" />
                        <circle cx="55" cy="88.1" r="3.9" fill={`url(#${uid}-metal)`} stroke={mat.stroke} strokeWidth="1.4" />
                        <path d="M 30 120.5 Q 55 124.5 80 120.5" fill="none" stroke={mat.trim} strokeWidth="3.2" strokeLinecap="round" />
                    </>
                )}
            </g>
        );
    }

    if (base === 'artisan') {
        return (
            <g>
                {/* Sleeves */}
                <path d="M 32 70 C 23 77 22 93 25.5 105 L 34.5 104 C 33 92 34 83 37 78 Z" fill={`url(#${uid}-coat-side)`} stroke={mat.stroke} strokeWidth="1.9" strokeLinejoin="round" />
                <path d="M 78 70 C 87 77 88 93 84.5 105 L 75.5 104 C 77 92 76 83 73 78 Z" fill={`url(#${uid}-coat-side)`} stroke={mat.stroke} strokeWidth="1.9" strokeLinejoin="round" />
                {!portraitMode && (
                    <>
                        <circle cx="29.5" cy="105.5" r="4.5" fill={`url(#${uid}-skin)`} stroke={mat.stroke} strokeWidth="1.6" />
                        <circle cx="80.5" cy="105.5" r="4.5" fill={`url(#${uid}-skin)`} stroke={mat.stroke} strokeWidth="1.6" />
                    </>
                )}
                {/* Sculpted apron dress */}
                <path d="M 36 66 L 74 66 L 73 91 L 84 127 Q 55 132 26 127 L 37 91 Z" fill={`url(#${uid}-coat)`} stroke={mat.stroke} strokeWidth="2.1" strokeLinejoin="round" />
                <path d="M 48 66 L 62 66 L 65.5 127 L 44.5 127 Z" fill={mat.trim} stroke={mat.stroke} strokeWidth="1.35" opacity="0.94" />
                {/* Shoulder capelet */}
                <path d="M 32 68 Q 55 83 78 68 L 75 61.5 Q 55 70 35 61.5 Z" fill={`url(#${uid}-coat-side)`} stroke={mat.stroke} strokeWidth="1.9" strokeLinejoin="round" />
                <path d="M 38 66 Q 55 74 72 66" fill="none" stroke={mat.rim} strokeWidth="1.4" strokeLinecap="round" opacity="0.55" />
                {!portraitMode && (
                    <>
                        <rect x="36.5" y="88" width="37" height="6.2" rx="2" fill={mat.leather} stroke={mat.stroke} strokeWidth="1.6" />
                        <polygon points="55,84.5 60.8,88 60.8,93.8 55,97.2 49.2,93.8 49.2,88" fill={`url(#${uid}-metal)`} stroke={mat.stroke} strokeWidth="1.35" />
                        <circle cx="55" cy="90.8" r="1.6" fill={seatPal.gem} />
                    </>
                )}
            </g>
        );
    }

    // Captain greatcoat
    return (
        <g>
            {!portraitMode && (
                <>
                    <rect x="38" y="108" width="13" height="19" rx="4" fill={mat.pants} stroke={mat.stroke} strokeWidth="2.0" />
                    <rect x="59" y="108" width="13" height="19" rx="4" fill={mat.pants} stroke={mat.stroke} strokeWidth="2.0" />
                    <path d="M 33.5 123 Q 33.5 119 41.5 119 H 51.5 V 128.5 H 33.5 Z" fill={mat.boots} stroke={mat.stroke} strokeWidth="1.9" strokeLinejoin="round" />
                    <path d="M 58.5 119 H 68.5 Q 76.5 119 76.5 123 V 128.5 H 58.5 Z" fill={mat.boots} stroke={mat.stroke} strokeWidth="1.9" strokeLinejoin="round" />
                    <path d="M 32 67 Q 55 61 78 67 L 84 114 Q 55 121 26 114 Z" fill={`url(#${uid}-coat-side)`} stroke={mat.stroke} strokeWidth="2.1" strokeLinejoin="round" />
                </>
            )}
            <path d="M 30 69 C 20 74 18 92 22 106 L 32 104 C 31 92 32 82 36 77 Z" fill={`url(#${uid}-coat)`} stroke={mat.stroke} strokeWidth="2.0" strokeLinejoin="round" />
            <path d="M 80 69 C 90 74 92 92 88 106 L 78 104 C 79 92 78 82 74 77 Z" fill={`url(#${uid}-coat)`} stroke={mat.stroke} strokeWidth="2.0" strokeLinejoin="round" />
            {!portraitMode && (
                <>
                    <circle cx="26" cy="107" r="4.8" fill={`url(#${uid}-skin)`} stroke={mat.stroke} strokeWidth="1.7" />
                    <circle cx="84" cy="107" r="4.8" fill={`url(#${uid}-skin)`} stroke={mat.stroke} strokeWidth="1.7" />
                </>
            )}
            <path d="M 33 66 L 77 66 L 80 112 C 63 117 47 117 30 112 Z" fill={`url(#${uid}-coat)`} stroke={mat.stroke} strokeWidth="2.2" strokeLinejoin="round" />
            <rect x="49.5" y="66" width="11" height="47" fill={mat.trim} opacity="0.94" />
            <line x1="55" y1="66" x2="55" y2="113" stroke={mat.stroke} strokeWidth="1.4" opacity="0.4" />
            <path d="M 36.5 68.5 L 34.5 109" stroke={mat.rim} strokeWidth="2.2" strokeLinecap="round" opacity="0.55" />
            <path d="M 36 62 Q 55 74 74 62 L 72 69.5 Q 55 81 38 69.5 Z" fill={mat.scarf} stroke={mat.stroke} strokeWidth="1.8" strokeLinejoin="round" />
            {!portraitMode && (
                <>
                    <rect x="31" y="94" width="48" height="7.5" rx="2" fill={mat.leather} stroke={mat.stroke} strokeWidth="1.8" />
                    <rect x="49" y="93" width="12" height="9.5" rx="2" fill={`url(#${uid}-metal)`} stroke={mat.stroke} strokeWidth="1.6" />
                </>
            )}
        </g>
    );
}

function renderWoodGrain(uid, mat) {
    if (!mat.grainOpacity) return null;
    return (
        <g opacity={mat.grainOpacity} fill="none" stroke="#3c200d" strokeWidth="1.05" strokeLinecap="round">
            <path d="M 41 72 Q 44 88 39 108" />
            <path d="M 62 72 Q 66 88 61 108" />
            <path d="M 46 39 Q 55 41 64 39" />
            <path d="M 43 52 Q 55 54 67 52" />
            <path d="M 32 135 Q 55 139 78 135" />
        </g>
    );
}

function renderProp(base, propOpt, uid, mat, seatPal) {
    const resolved = propOpt === 'default'
        ? (base === 'captain' ? 'spyglass' : base === 'merchant' ? 'satchel' : base === 'navigator' ? 'astrolabe' : 'mallet')
        : propOpt;

    if (resolved === 'none') return null;

    // Navigator's Signature Astrolabe: golden celestial rings with seat-gem star core
    if (resolved === 'astrolabe') {
        return (
            <g transform="translate(23, 98)">
                <circle cx="0" cy="0" r="12" fill={`url(#${uid}-lantern-glow)`} opacity="0.55" />
                {/* Suspension ring */}
                <circle cx="0" cy="-12" r="2.5" fill="none" stroke={`url(#${uid}-metal)`} strokeWidth="1.8" />
                {/* Outer & tilted inner brass celestial rings */}
                <circle cx="0" cy="0" r="9.4" fill="rgba(18, 28, 44, 0.35)" stroke={`url(#${uid}-metal)`} strokeWidth="2.4" />
                <ellipse cx="0" cy="0" rx="9.0" ry="4.2" transform="rotate(-32)" fill="none" stroke={`url(#${uid}-metal)`} strokeWidth="1.5" />
                <ellipse cx="0" cy="0" rx="9.0" ry="4.2" transform="rotate(32)" fill="none" stroke={`url(#${uid}-metal)`} strokeWidth="1.2" opacity="0.85" />
                {/* Central star pin & seat gem */}
                <circle cx="0" cy="0" r="3.1" fill={seatPal.gem} stroke={mat.stroke} strokeWidth="1.0" />
                <circle cx="-0.9" cy="-0.9" r="0.95" fill="#ffffff" opacity="0.88" />
                <circle cx="0" cy="0" r="9.4" fill="none" stroke={mat.stroke} strokeWidth="0.9" />
            </g>
        );
    }

    if (resolved === 'spyglass') {
        return (
            <g transform="translate(84, 98) rotate(-32)">
                <rect x="-3.2" y="-14" width="6.4" height="24" rx="2" fill={`url(#${uid}-metal)`} stroke={mat.stroke} strokeWidth="1.5" />
                <rect x="-4.4" y="-18" width="8.8" height="6" rx="1.5" fill={mat.leather} stroke={mat.stroke} strokeWidth="1.4" />
                <line x1="-2.2" y1="-10" x2="2.2" y2="-10" stroke={mat.stroke} strokeWidth="1.1" />
                <line x1="-2.2" y1="2" x2="2.2" y2="2" stroke={mat.stroke} strokeWidth="1.1" />
            </g>
        );
    }

    if (resolved === 'satchel') {
        return (
            <g>
                <line x1="36" y1="68" x2="72" y2="103" stroke={mat.leather} strokeWidth="3.8" strokeLinecap="round" />
                <rect x="65" y="96" width="15" height="14" rx="3.2" fill={mat.isCarved ? `url(#${uid}-coat-side)` : '#7e4d25'} stroke={mat.stroke} strokeWidth="1.8" />
                <path d="M 65 101 Q 72.5 105.5 80 101" fill="none" stroke={`url(#${uid}-metal)`} strokeWidth="1.6" />
                <circle cx="72.5" cy="103.8" r="1.8" fill={`url(#${uid}-metal)`} stroke={mat.stroke} strokeWidth="0.9" />
            </g>
        );
    }

    if (resolved === 'mallet') {
        return (
            <g transform="translate(85, 92) rotate(14)">
                <line x1="0" y1="-16" x2="0" y2="24" stroke="#6c4423" strokeWidth="4.2" strokeLinecap="round" />
                <line x1="0" y1="-16" x2="0" y2="24" stroke={mat.stroke} strokeWidth="1.2" strokeLinecap="round" opacity="0.5" />
                <rect x="-10" y="-23" width="20" height="11" rx="2.8" fill={`url(#${uid}-metal)`} stroke={mat.stroke} strokeWidth="1.7" />
                <rect x="-3" y="-23" width="6" height="11" fill={mat.metalDark} opacity="0.35" />
            </g>
        );
    }

    if (resolved === 'staff') {
        return (
            <g>
                <line x1="21" y1="26" x2="27" y2="132" stroke={mat.leather} strokeWidth="4.8" strokeLinecap="round" />
                <line x1="20.4" y1="28" x2="25.2" y2="112" stroke={mat.rim} strokeWidth="1.3" strokeLinecap="round" opacity="0.55" />
                <circle cx="20.4" cy="22" r="5.5" fill={`url(#${uid}-metal)`} stroke={mat.stroke} strokeWidth="1.6" />
                <circle cx="20.4" cy="22" r="3.1" fill={seatPal.gem} />
                <circle cx="19.1" cy="20.6" r="1.0" fill="#ffffff" opacity="0.88" />
            </g>
        );
    }

    if (resolved === 'lantern') {
        return (
            <g>
                <line x1="23" y1="104" x2="23" y2="85" stroke={mat.metal} strokeWidth="1.8" strokeLinecap="round" />
                <circle cx="21" cy="96" r="15" fill={`url(#${uid}-lantern-glow)`} />
                <path d="M 15.5 89 H 26.5 L 25 84 H 17 Z" fill={`url(#${uid}-metal)`} stroke={mat.stroke} strokeWidth="1.4" strokeLinejoin="round" />
                <rect x="16" y="89" width="10" height="13" rx="2.2" fill="#fff3b0" stroke={mat.stroke} strokeWidth="1.5" />
                <line x1="21" y1="89" x2="21" y2="102" stroke={mat.stroke} strokeWidth="1.0" opacity="0.45" />
                <rect x="14.5" y="102" width="13" height="3.2" rx="1.2" fill={`url(#${uid}-metal)`} stroke={mat.stroke} strokeWidth="1.3" />
            </g>
        );
    }

    if (resolved === 'banner') {
        return (
            <g>
                <line x1="88" y1="16" x2="85" y2="132" stroke={`url(#${uid}-metal)`} strokeWidth="3.8" strokeLinecap="round" />
                <circle cx="88" cy="14" r="3.2" fill={`url(#${uid}-metal)`} stroke={mat.stroke} strokeWidth="1.2" />
                <path
                    d="M 87.5 18 L 106 23 L 101 30 L 106 37 L 87 38 Z"
                    fill={`url(#${uid}-coat)`}
                    stroke={mat.stroke}
                    strokeWidth="1.7"
                    strokeLinejoin="round"
                />
                <polygon points="94.5,24 97.8,26 97.8,29.8 94.5,31.8 91.2,29.8 91.2,26" fill={`url(#${uid}-metal)`} stroke={mat.stroke} strokeWidth="0.9" />
            </g>
        );
    }

    // Heraldic kite shield with gold hex emblem
    return (
        <g transform="translate(8, 1)">
            <path
                d="M 67 84 H 88 V 99 C 88 109 82 115 77.5 118 C 73 115 67 109 67 99 Z"
                fill={`url(#${uid}-coat)`}
                stroke={`url(#${uid}-metal)`}
                strokeWidth="2.8"
                strokeLinejoin="round"
            />
            <path
                d="M 67 84 H 88 V 99 C 88 109 82 115 77.5 118 C 73 115 67 109 67 99 Z"
                fill="none"
                stroke={mat.stroke}
                strokeWidth="1.2"
                strokeLinejoin="round"
            />
            <polygon points="77.5,93 83,96.2 83,102.6 77.5,105.8 72,102.6 72,96.2" fill={`url(#${uid}-metal)`} stroke={mat.stroke} strokeWidth="1.0" />
        </g>
    );
}

function renderBotFigurine(uid, tier, portraitMode) {
    const gemOffsets = tier.pips === 1 ? [0] : tier.pips === 2 ? [-6.5, 6.5] : [-10.5, 0, 10.5];

    return (
        <g>
            {!portraitMode && (
                <>
                    {/* Articulated legs */}
                    <rect x="39" y="109" width="12.5" height="19" rx="4" fill={`url(#${uid}-bot-armor)`} stroke="#0b1120" strokeWidth="2.1" />
                    <rect x="58.5" y="109" width="12.5" height="19" rx="4" fill={`url(#${uid}-bot-armor)`} stroke="#0b1120" strokeWidth="2.1" />
                    <rect x="35.5" y="121" width="17.5" height="8" rx="3.5" fill={tier.armorDark} stroke="#0b1120" strokeWidth="1.9" />
                    <rect x="57" y="121" width="17.5" height="8" rx="3.5" fill={tier.armorDark} stroke="#0b1120" strokeWidth="1.9" />

                    {/* Clockwork arms */}
                    <rect x="17" y="72" width="13.5" height="32" rx="6.2" fill={`url(#${uid}-bot-armor)`} stroke="#0b1120" strokeWidth="2.1" />
                    <rect x="79.5" y="72" width="13.5" height="32" rx="6.2" fill={`url(#${uid}-bot-armor)`} stroke="#0b1120" strokeWidth="2.1" />
                    <circle cx="23.7" cy="107" r="4.8" fill={`url(#${uid}-bot-trim)`} stroke="#0b1120" strokeWidth="1.7" />
                    <circle cx="86.3" cy="107" r="4.8" fill={`url(#${uid}-bot-trim)`} stroke="#0b1120" strokeWidth="1.7" />
                </>
            )}

            {/* Tier pauldrons for Intermediate & Expert */}
            {tier.pips >= 2 && (
                <g>
                    <path d="M 21 75 Q 24 61 36 66 L 34 80 Z" fill={`url(#${uid}-bot-trim)`} stroke="#0b1120" strokeWidth="1.8" strokeLinejoin="round" />
                    <path d="M 89 75 Q 86 61 74 66 L 76 80 Z" fill={`url(#${uid}-bot-trim)`} stroke="#0b1120" strokeWidth="1.8" strokeLinejoin="round" />
                </g>
            )}

            {/* Sculpted brass-rimmed automaton torso */}
            <rect x="30" y="65" width="50" height="48" rx="11" fill={`url(#${uid}-bot-armor)`} stroke="#0b1120" strokeWidth="2.3" />
            <rect x="35.5" y="70.5" width="39" height="37" rx="7" fill={tier.armorDark} stroke={`url(#${uid}-bot-trim)`} strokeWidth="1.7" />

            {/* Hexagonal core & glowing tier gems */}
            <polygon points="55,76.5 67.5,83.8 67.5,95.2 55,102.5 42.5,95.2 42.5,83.8" fill="#0f172a" stroke={`url(#${uid}-bot-trim)`} strokeWidth="1.5" />
            {gemOffsets.map((dx, i) => (
                <g key={i}>
                    <circle cx={55 + dx} cy="89.5" r="4.4" fill={tier.visorGlow} opacity="0.25" />
                    <circle cx={55 + dx} cy="89.5" r="3.1" fill={`url(#${uid}-bot-visor)`} stroke="#0b1120" strokeWidth="0.9" />
                </g>
            ))}

            {/* Neck ring */}
            <rect x="46.5" y="55" width="17" height="12" rx="3" fill={`url(#${uid}-bot-trim)`} stroke="#0b1120" strokeWidth="1.9" />

            {/* Head finial crest by tier */}
            {tier.key === 'hard' ? (
                <g>
                    <path d="M 40 27 L 43 14 L 50 21 L 55 10 L 60 21 L 67 14 L 70 27 Z" fill={`url(#${uid}-bot-trim)`} stroke="#0b1120" strokeWidth="1.8" strokeLinejoin="round" />
                    <circle cx="55" cy="9.5" r="3.2" fill={`url(#${uid}-bot-visor)`} stroke="#0b1120" strokeWidth="1.2" />
                </g>
            ) : tier.key === 'medium' ? (
                <g>
                    <line x1="55" y1="15" x2="55" y2="26" stroke={`url(#${uid}-bot-trim)`} strokeWidth="3.2" strokeLinecap="round" />
                    <circle cx="55" cy="13.5" r="4.2" fill={`url(#${uid}-bot-visor)`} stroke="#0b1120" strokeWidth="1.5" />
                </g>
            ) : (
                <g>
                    <path d="M 45 26 C 45 18 65 18 65 26 Z" fill={`url(#${uid}-bot-trim)`} stroke="#0b1120" strokeWidth="1.8" />
                </g>
            )}

            {/* Automaton head & glowing lens visor */}
            <rect x="33" y="26" width="44" height="32" rx="10" fill={`url(#${uid}-bot-armor)`} stroke="#0b1120" strokeWidth="2.3" />
            <path d="M 39 29 H 71" stroke="rgba(255,255,255,0.34)" strokeWidth="2.0" strokeLinecap="round" />
            <rect x="38.5" y="34.5" width="33" height="14" rx="5.2" fill="#0b1120" stroke={`url(#${uid}-bot-trim)`} strokeWidth="1.5" />
            <circle cx="47.2" cy="41.5" r="3.4" fill={`url(#${uid}-bot-visor)`} />
            <circle cx="62.8" cy="41.5" r="3.4" fill={`url(#${uid}-bot-visor)`} />
            {/* Ear gear bolts */}
            <rect x="27.5" y="37" width="6" height="10" rx="2" fill={`url(#${uid}-bot-trim)`} stroke="#0b1120" strokeWidth="1.6" />
            <rect x="76.5" y="37" width="6" height="10" rx="2" fill={`url(#${uid}-bot-trim)`} stroke="#0b1120" strokeWidth="1.6" />
        </g>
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
    const { seatPal, safeIndex } = resolveSeatPalette(seatIndex);
    const spec = parseAvatarSpec(avatarId, safeIndex);
    const mat = resolveMaterialPalette(spec, seatPal);
    const tier = resolveBotTier(botDifficulty);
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
            {renderMaterialDefs(uid, mat, seatPal, tier)}
            <defs>
                <clipPath id={`${uid}-clip`}>
                    <circle cx="32" cy="32" r="25.6" />
                </clipPath>
            </defs>

            {/* Medallion disc backdrop */}
            <circle cx="32" cy="32" r="29" fill={`url(#${uid}-portrait-bg)`} />

            {/* Live sculpted figurine bust */}
            <g clipPath={`url(#${uid}-clip)`}>
                {isBot ? (
                    <g transform="translate(32, 34.5) scale(0.84) translate(-55, -43)">
                        {renderBotFigurine(uid, tier, true)}
                    </g>
                ) : (
                    <g transform="translate(32, 35) scale(0.88) translate(-55, -50)">
                        {renderHeadBackHair(spec.base, uid, mat, spec.hat)}
                        {renderBody(spec.base, uid, mat, seatPal, true)}
                        {renderFace(spec.base, uid, mat)}
                        {renderHat(spec.base, spec.hat, uid, mat, seatPal)}
                        {renderWoodGrain(uid, mat)}
                    </g>
                )}
                <circle cx="32" cy="32" r="25.6" fill={`url(#${uid}-vignette)`} />
            </g>

            {/* Player seat-color enamel ring */}
            <circle cx="32" cy="32" r="27.2" fill="none" stroke={`url(#${uid}-seat)`} strokeWidth="3.0" />

            {/* Antique brass bezel rim */}
            <circle cx="32" cy="32" r="29.9" fill="none" stroke={isBot ? `url(#${uid}-bot-trim)` : `url(#${uid}-metal)`} strokeWidth="2.5" />
            <circle cx="32" cy="32" r="31.1" fill="none" stroke="rgba(18, 12, 6, 0.5)" strokeWidth="0.8" />
            <path d="M 13.5 13.5 A 26.5 26.5 0 0 1 46.5 9.8" fill="none" stroke="rgba(255,252,235,0.52)" strokeWidth="1.2" strokeLinecap="round" />

            {/* Bot difficulty jewel pip */}
            {isBot && (
                <g>
                    <circle cx="52.5" cy="52.5" r="7.2" fill="#0f172a" stroke={`url(#${uid}-bot-trim)`} strokeWidth="1.8" />
                    <circle cx="52.5" cy="52.5" r="3.9" fill={`url(#${uid}-bot-visor)`} />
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
    const { seatPal, safeIndex } = resolveSeatPalette(seatIndex);
    const spec = parseAvatarSpec(avatarId, safeIndex);
    const mat = resolveMaterialPalette(spec, seatPal);
    const tier = resolveBotTier(botDifficulty);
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
                    <circle cx="55" cy="46" r="17" />
                    <path d="M 28 126 C 28 86 36 66 55 66 C 74 66 82 86 82 126 Z" />
                    <ellipse cx="55" cy="133" rx="28" ry="7" />
                </g>
            </svg>
        );
    }

    return (
        <svg
            width={size}
            height={height}
            viewBox="0 0 110 162"
            className={`settler-svg is-figurine ${isBot ? 'is-bot' : ''} ${isLeader ? 'is-leader' : ''}`}
            aria-hidden="true"
        >
            {renderMaterialDefs(uid, mat, seatPal, tier)}

            {/* Leader warm radial aura */}
            {isLeader && (
                <circle
                    cx="55"
                    cy="76"
                    r="54"
                    fill={`url(#${uid}-leader-aura)`}
                    className="settler-leader-aura"
                />
            )}

            {/* Turned tabletop plinth base */}
            {renderPlinth(uid, mat, seatPal, isBot, tier)}

            {/* Sculpted figurine */}
            {isBot ? (
                renderBotFigurine(uid, tier, false)
            ) : (
                <g>
                    {renderHeadBackHair(spec.base, uid, mat, spec.hat)}
                    {renderBody(spec.base, uid, mat, seatPal, false)}
                    {renderFace(spec.base, uid, mat)}
                    {renderHat(spec.base, spec.hat, uid, mat, seatPal)}
                    {renderWoodGrain(uid, mat)}
                    {renderProp(spec.base, spec.prop, uid, mat, seatPal)}
                </g>
            )}

            {/* Party Leader / 1st Place floating miniature crown */}
            {isLeader && renderLeaderCrown(uid, mat, seatPal)}
        </svg>
    );
}
