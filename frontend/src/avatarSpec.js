export const CHARACTERS = [
    {
        id: 'captain',
        name: 'Captain',
        title: 'Explorer',
        gender: 'male',
        defaultHatLabel: 'Explorer Hat',
        defaultPropLabel: 'Brass Spyglass'
    },
    {
        id: 'merchant',
        name: 'Merchant',
        title: 'Trader',
        gender: 'male',
        defaultHatLabel: 'Guild Cap',
        defaultPropLabel: 'Guild Satchel'
    },
    {
        id: 'navigator',
        name: 'Navigator',
        title: 'Wayfarer',
        gender: 'female',
        defaultHatLabel: 'Gilded Circlet',
        defaultPropLabel: 'Brass Astrolabe'
    },
    {
        id: 'artisan',
        name: 'Artisan',
        title: 'Builder',
        gender: 'female',
        defaultHatLabel: 'Jewel Band',
        defaultPropLabel: 'Builder Mallet'
    }
];

export const FIGURINE_FINISHES = [
    {
        id: 'painted',
        label: 'Painted Mini',
        shortLabel: 'Painted',
        swatch: 'linear-gradient(135deg, #e5b78a 0%, #c94030 55%, #4a2c1a 100%)'
    },
    {
        id: 'wood',
        label: 'Carved Wood',
        shortLabel: 'Wood',
        swatch: 'linear-gradient(135deg, #e4be86 0%, #a9703c 55%, #5b3719 100%)'
    },
    {
        id: 'bronze',
        label: 'Antique Bronze',
        shortLabel: 'Bronze',
        swatch: 'linear-gradient(135deg, #f3cd85 0%, #a97134 52%, #3f3829 100%)'
    },
    {
        id: 'ivory',
        label: 'Gilded Ivory',
        shortLabel: 'Ivory',
        swatch: 'linear-gradient(135deg, #fffaf0 0%, #dfd2b7 56%, #c69a33 100%)'
    }
];

export const FIGURINE_CLOAKS = [
    {
        id: 'seat',
        label: 'Match Seat',
        swatch: 'conic-gradient(from 0deg, #c94030 0 25%, #2563eb 25% 50%, #d97706 50% 75%, #1f8a52 75% 100%)',
        light: null,
        main: null,
        dark: null,
        trim: null,
        scarf: null
    },
    {
        id: 'crimson',
        label: 'Crimson',
        swatch: '#c94030',
        light: '#e56250',
        main: '#c94030',
        dark: '#7f2116',
        trim: '#f5d277',
        scarf: '#eab85a'
    },
    {
        id: 'cobalt',
        label: 'Cobalt',
        swatch: '#2563eb',
        light: '#5a8ef7',
        main: '#2563eb',
        dark: '#17388a',
        trim: '#e0edff',
        scarf: '#93c5fd'
    },
    {
        id: 'emerald',
        label: 'Emerald',
        swatch: '#1f8a52',
        light: '#39b372',
        main: '#1f8a52',
        dark: '#125331',
        trim: '#f0e2a8',
        scarf: '#77e2ab'
    },
    {
        id: 'ochre',
        label: 'Ochre',
        swatch: '#d97706',
        light: '#f5a336',
        main: '#d97706',
        dark: '#8d4803',
        trim: '#fef3c7',
        scarf: '#fcd77c'
    },
    {
        id: 'plum',
        label: 'Plum',
        swatch: '#7e3b8d',
        light: '#a85cb8',
        main: '#7e3b8d',
        dark: '#4c1e58',
        trim: '#f2cf70',
        scarf: '#d8b4fe'
    },
    {
        id: 'obsidian',
        label: 'Obsidian',
        swatch: '#334155',
        light: '#55657d',
        main: '#334155',
        dark: '#141c28',
        trim: '#f2cf70',
        scarf: '#cbd5e1'
    }
];

export const FIGURINE_HATS = [
    { id: 'default', label: 'Signature' },
    { id: 'tricorn', label: 'Seafarer Hat' },
    { id: 'beret', label: 'Plumed Beret' },
    { id: 'crown', label: 'Circlet Crown' },
    { id: 'hood', label: 'Traveler Hood' },
    { id: 'none', label: 'Uncovered' }
];

export const FIGURINE_PROPS = [
    { id: 'default', label: 'Signature' },
    { id: 'staff', label: 'Compass Staff' },
    { id: 'lantern', label: 'Harbor Lantern' },
    { id: 'banner', label: 'Guild Pennant' },
    { id: 'shield', label: 'Heraldic Shield' },
    { id: 'none', label: 'None' }
];

export const FIGURINE_TONES = [
    {
        id: 'auto',
        label: 'Default',
        swatch: 'linear-gradient(135deg, #f3d6be 0%, #c68c65 55%, #8a5634 100%)',
        light: null,
        main: null,
        shadow: null
    },
    {
        id: 'fair',
        label: 'Fair',
        swatch: '#f2cfb5',
        light: '#fde7d4',
        main: '#ecc1a2',
        shadow: '#ca9a7a'
    },
    {
        id: 'warm',
        label: 'Warm',
        swatch: '#e1b18c',
        light: '#f4cfb1',
        main: '#dda77e',
        shadow: '#b87f57'
    },
    {
        id: 'tan',
        label: 'Tan',
        swatch: '#c0875f',
        light: '#d8a37c',
        main: '#be8359',
        shadow: '#945f3a'
    },
    {
        id: 'deep',
        label: 'Deep',
        swatch: '#895638',
        light: '#aa704d',
        main: '#845032',
        shadow: '#5d341d'
    }
];

export const FIGURINE_HAIR_COLORS = [
    {
        id: 'auto',
        label: 'Default',
        swatch: 'linear-gradient(135deg, #f2cf78 0%, #8b361e 48%, #1c181d 100%)',
        hair: null,
        hairLight: null
    },
    {
        id: 'raven',
        label: 'Raven',
        swatch: '#1c181d',
        hair: '#1c181d',
        hairLight: '#433a48'
    },
    {
        id: 'chestnut',
        label: 'Chestnut',
        swatch: '#5c311b',
        hair: '#5c311b',
        hairLight: '#8a5030'
    },
    {
        id: 'auburn',
        label: 'Auburn',
        swatch: '#8b361e',
        hair: '#8b361e',
        hairLight: '#bd5634'
    },
    {
        id: 'golden',
        label: 'Golden',
        swatch: '#cfa048',
        hair: '#cfa048',
        hairLight: '#f2cf78'
    },
    {
        id: 'silver',
        label: 'Silver',
        swatch: '#b8c1cc',
        hair: '#b8c1cc',
        hairLight: '#e8eef5'
    },
    {
        id: 'indigo',
        label: 'Indigo',
        swatch: '#2a3c70',
        hair: '#2a3c70',
        hairLight: '#526db8'
    }
];

export const DEFAULT_SPEC = Object.freeze({
    base: 'captain',
    finish: 'painted',
    cloak: 'seat',
    hat: 'default',
    prop: 'default',
    tone: 'auto',
    hair: 'auto'
});

const VALID_BASES = new Set(CHARACTERS.map((c) => c.id));
const VALID_FINISHES = new Set(FIGURINE_FINISHES.map((f) => f.id));
const VALID_CLOAKS = new Set(FIGURINE_CLOAKS.map((c) => c.id));
const VALID_HATS = new Set(FIGURINE_HATS.map((h) => h.id));
const VALID_PROPS = new Set(FIGURINE_PROPS.map((p) => p.id));
const VALID_TONES = new Set(FIGURINE_TONES.map((t) => t.id));
const VALID_HAIR_COLORS = new Set(FIGURINE_HAIR_COLORS.map((h) => h.id));

function fallbackBase(fallbackSeatIndex = 0) {
    const n = Number.isFinite(fallbackSeatIndex) ? Math.trunc(fallbackSeatIndex) : 0;
    const idx = ((n % CHARACTERS.length) + CHARACTERS.length) % CHARACTERS.length;
    return CHARACTERS[idx].id;
}

export function parseAvatarSpec(avatarId, fallbackSeatIndex = 0) {
    const fb = fallbackBase(fallbackSeatIndex);
    if (typeof avatarId !== 'string' || !avatarId.trim()) {
        return { ...DEFAULT_SPEC, base: fb };
    }

    const trimmed = avatarId.trim().toLowerCase();
    if (!trimmed.includes(':')) {
        return {
            ...DEFAULT_SPEC,
            base: VALID_BASES.has(trimmed) ? trimmed : fb
        };
    }

    const parts = trimmed.split(':');
    if (parts.length !== 6 && parts.length !== 7) {
        const candidateBase = parts[0];
        return {
            ...DEFAULT_SPEC,
            base: VALID_BASES.has(candidateBase) ? candidateBase : fb
        };
    }

    const [pBase, pFinish, pCloak, pHat, pProp, pTone, pHair] = parts;
    return {
        base: VALID_BASES.has(pBase) ? pBase : fb,
        finish: VALID_FINISHES.has(pFinish) ? pFinish : DEFAULT_SPEC.finish,
        cloak: VALID_CLOAKS.has(pCloak) ? pCloak : DEFAULT_SPEC.cloak,
        hat: VALID_HATS.has(pHat) ? pHat : DEFAULT_SPEC.hat,
        prop: VALID_PROPS.has(pProp) ? pProp : DEFAULT_SPEC.prop,
        tone: VALID_TONES.has(pTone) ? pTone : DEFAULT_SPEC.tone,
        hair: VALID_HAIR_COLORS.has(pHair) ? pHair : DEFAULT_SPEC.hair
    };
}

export function serializeAvatarSpec(spec) {
    const safe = {
        base: VALID_BASES.has(spec?.base) ? spec.base : DEFAULT_SPEC.base,
        finish: VALID_FINISHES.has(spec?.finish) ? spec.finish : DEFAULT_SPEC.finish,
        cloak: VALID_CLOAKS.has(spec?.cloak) ? spec.cloak : DEFAULT_SPEC.cloak,
        hat: VALID_HATS.has(spec?.hat) ? spec.hat : DEFAULT_SPEC.hat,
        prop: VALID_PROPS.has(spec?.prop) ? spec.prop : DEFAULT_SPEC.prop,
        tone: VALID_TONES.has(spec?.tone) ? spec.tone : DEFAULT_SPEC.tone,
        hair: VALID_HAIR_COLORS.has(spec?.hair) ? spec.hair : DEFAULT_SPEC.hair
    };

    if (
        safe.finish === 'painted' &&
        safe.cloak === 'seat' &&
        safe.hat === 'default' &&
        safe.prop === 'default' &&
        safe.tone === 'auto' &&
        safe.hair === 'auto'
    ) {
        return safe.base;
    }

    if (safe.hair === 'auto') {
        return `${safe.base}:${safe.finish}:${safe.cloak}:${safe.hat}:${safe.prop}:${safe.tone}`;
    }

    return `${safe.base}:${safe.finish}:${safe.cloak}:${safe.hat}:${safe.prop}:${safe.tone}:${safe.hair}`;
}

export function normalizeAvatarId(avatarId, fallbackSeatIndex = 0) {
    return serializeAvatarSpec(parseAvatarSpec(avatarId, fallbackSeatIndex));
}

export function getBaseAvatarId(avatarId, fallbackSeatIndex = 0) {
    return parseAvatarSpec(avatarId, fallbackSeatIndex).base;
}

export function randomizeAvatarSpec(base, rng = Math.random) {
    const safeBase = VALID_BASES.has(base) ? base : DEFAULT_SPEC.base;
    const pick = (arr) => arr[Math.floor(rng() * arr.length)].id;
    return {
        base: safeBase,
        finish: pick(FIGURINE_FINISHES),
        cloak: pick(FIGURINE_CLOAKS),
        hat: pick(FIGURINE_HATS),
        prop: pick(FIGURINE_PROPS),
        tone: pick(FIGURINE_TONES),
        hair: pick(FIGURINE_HAIR_COLORS)
    };
}
