import React from 'react';

export const CHARACTERS = [
    { id: 'captain', name: 'Captain', title: 'Explorer', gender: 'male' },
    { id: 'merchant', name: 'Merchant', title: 'Trader', gender: 'male' },
    { id: 'navigator', name: 'Navigator', title: 'Wayfarer', gender: 'female' },
    { id: 'artisan', name: 'Artisan', title: 'Builder', gender: 'female' }
];

const SEAT_PALETTES = [
    { coat: '#c94030', coatDark: '#8c281d', trim: '#f2cf70', hat: '#4a2518', scarf: '#e6b85c', skin: '#e8bfa0' },
    { coat: '#2563eb', coatDark: '#1a429e', trim: '#dbeafe', hat: '#1e293b', scarf: '#93c5fd', skin: '#c68c65' },
    { coat: '#d97706', coatDark: '#9a5204', trim: '#fef3c7', hat: '#3d2817', scarf: '#fde68a', skin: '#f0cdb0' },
    { coat: '#1f8a52', coatDark: '#145c36', trim: '#d1fae5', hat: '#26332a', scarf: '#6ee7b7', skin: '#b57b52' }
];

function renderCharacterArt(characterId, pal, isLeader) {
    if (characterId === 'merchant') {
        // Male 2: Noble Trader with feathered beret, goatee, quilted vest & gold medallion
        return (
            <>
                {/* Boots & legs */}
                <rect x="38" y="114" width="13" height="27" rx="5" fill="#2c2420" stroke="#1b140d" strokeWidth="2.2" />
                <rect x="59" y="114" width="13" height="27" rx="5" fill="#2c2420" stroke="#1b140d" strokeWidth="2.2" />
                <path d="M34 136 Q34 132 42 132 H51 V145 H34 Z" fill="#52321e" stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
                <path d="M59 132 H68 Q76 132 76 136 V145 H59 Z" fill="#52321e" stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
                {/* Arms with puffy sleeves */}
                <path d="M29 66 C18 71 16 90 21 107 L32 105 C30 92 31 82 35 76 Z" fill="#f3ead8" stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
                <path d="M81 66 C92 71 94 90 89 107 L78 105 C80 92 79 82 75 76 Z" fill="#f3ead8" stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
                <circle cx="25" cy="108" r="5" fill={pal.skin} stroke="#1b140d" strokeWidth="1.8" />
                <circle cx="85" cy="108" r="5" fill={pal.skin} stroke="#1b140d" strokeWidth="1.8" />
                {/* Noble tunic + quilted vest */}
                <path d="M33 64 L77 64 L80 116 C64 120 46 120 30 116 Z" fill={pal.coatDark} stroke="#1b140d" strokeWidth="2.2" strokeLinejoin="round" />
                <path d="M35 64 L75 64 L74 102 L36 102 Z" fill={pal.coat} stroke="#1b140d" strokeWidth="2" strokeLinejoin="round" />
                {/* Gold chain & medallion */}
                <path d="M40 65 Q55 83 70 65" fill="none" stroke="#f2cf70" strokeWidth="2.6" strokeLinecap="round" />
                <circle cx="55" cy="81" r="4.5" fill="#f2cf70" stroke="#3b2416" strokeWidth="1.5" />
                {/* Trade satchel strap & belt */}
                <line x1="36" y1="65" x2="73" y2="104" stroke="#5c3a1d" strokeWidth="4" />
                <rect x="65" y="100" width="14" height="14" rx="3" fill="#7c4a21" stroke="#1b140d" strokeWidth="1.8" />
                <rect x="31" y="96" width="48" height="7" rx="2" fill="#3a2314" stroke="#1b140d" strokeWidth="1.8" />
                <rect x="49" y="95" width="12" height="9" rx="2" fill="#f2cf70" stroke="#3b2416" strokeWidth="1.6" />
                {/* Head */}
                <circle cx="55" cy="42" r="18" fill={pal.skin} stroke="#1b140d" strokeWidth="2.2" />
                {/* Short dark hair + trimmed goatee */}
                <path d="M37 38 C37 26 73 26 73 38 C68 33 42 33 37 38 Z" fill="#2d1f18" />
                <path d="M47 54 Q55 62 63 54 Q59 57 55 57 Q51 57 47 54 Z" fill="#2d1f18" />
                {/* Eyes & grin */}
                <circle cx="48.5" cy="42" r="2.2" fill="#1b140d" />
                <circle cx="61.5" cy="42" r="2.2" fill="#1b140d" />
                <path d="M49 49 Q55 53.5 61 49" fill="none" stroke="#6b3e2e" strokeWidth="1.8" strokeLinecap="round" />
                {/* Beret cap */}
                <path d="M33 31 C33 17 72 13 78 27 C80 31 74 35 66 34 C53 31 41 33 33 31 Z" fill={pal.coat} stroke="#1b140d" strokeWidth="2.2" strokeLinejoin="round" />
                <path d="M72 22 Q86 12 84 4 Q76 11 70 20 Z" fill={isLeader ? '#f2cf70' : pal.trim} stroke="#3b2416" strokeWidth="1.5" strokeLinejoin="round" />
            </>
        );
    }

    if (characterId === 'navigator') {
        // Female 1: Wayfarer with long flowing dark hair, coastal gown & oak staff
        return (
            <>
                {/* Wayfarer staff */}
                <line x1="20" y1="22" x2="29" y2="144" stroke="#5b3a1e" strokeWidth="4.6" strokeLinecap="round" />
                <circle cx="19" cy="19" r="5" fill={isLeader ? '#f2cf70' : '#93c5fd'} stroke="#2a1a0d" strokeWidth="1.8" />
                {/* Flowing back hair */}
                <path d="M34 38 C28 56 26 78 33 98 L77 98 C84 78 82 56 76 38 Z" fill="#1f1716" stroke="#140d0c" strokeWidth="2" />
                {/* Shoes */}
                <ellipse cx="44" cy="141" rx="8" ry="5" fill="#4a2c1a" stroke="#1b140d" strokeWidth="2" />
                <ellipse cx="66" cy="141" rx="8" ry="5" fill="#4a2c1a" stroke="#1b140d" strokeWidth="2" />
                {/* Arms with cream sleeves */}
                <path d="M32 68 C24 76 23 93 26 106 L34 105 C33 93 34 83 37 77 Z" fill="#f5ead4" stroke="#1b140d" strokeWidth="2" strokeLinejoin="round" />
                <path d="M78 68 C86 76 87 93 84 106 L76 105 C77 93 76 83 73 77 Z" fill="#f5ead4" stroke="#1b140d" strokeWidth="2" strokeLinejoin="round" />
                <circle cx="29" cy="107" r="4.6" fill={pal.skin} stroke="#1b140d" strokeWidth="1.7" />
                <circle cx="81" cy="107" r="4.6" fill={pal.skin} stroke="#1b140d" strokeWidth="1.7" />
                {/* Fitted coastal dress */}
                <path d="M37 64 L73 64 L71 89 L84 139 Q55 144 26 139 L39 89 Z" fill={pal.coat} stroke="#1b140d" strokeWidth="2.2" strokeLinejoin="round" />
                {/* Dress gold hem & waist sash */}
                <path d="M29 131 Q55 135 81 131" fill="none" stroke={pal.trim} strokeWidth="4.2" strokeLinecap="round" />
                <rect x="37" y="84" width="36" height="6.5" rx="2" fill={pal.trim} stroke="#3b2416" strokeWidth="1.6" />
                <circle cx="55" cy="87.2" r="4" fill="#f2cf70" stroke="#3b2416" strokeWidth="1.5" />
                {/* Collar & compass pendant */}
                <path d="M41 64 Q55 75 69 64" fill="none" stroke={pal.trim} strokeWidth="2.4" strokeLinecap="round" />
                <circle cx="55" cy="73" r="3.2" fill="#f2cf70" stroke="#3b2416" strokeWidth="1.3" />
                {/* Head */}
                <circle cx="55" cy="42" r="17.5" fill={pal.skin} stroke="#1b140d" strokeWidth="2.2" />
                {/* Side-swept dark bangs */}
                <path d="M37 40 C37 22 73 22 73 40 C66 30 48 28 37 40 Z" fill="#1f1716" />
                {/* Eyes, lashes & smile */}
                <circle cx="48.5" cy="42.5" r="2.2" fill="#1b140d" />
                <circle cx="61.5" cy="42.5" r="2.2" fill="#1b140d" />
                <path d="M49.5 50 Q55 54 60.5 50" fill="none" stroke="#8a4438" strokeWidth="1.8" strokeLinecap="round" />
                {/* Hairband / circlet */}
                <path d="M39 33 Q55 26 71 33" fill="none" stroke="#f2cf70" strokeWidth="2.6" strokeLinecap="round" />
                {isLeader && <polygon points="55,22 59,28 55,31 51,28" fill="#f2cf70" stroke="#3b2416" strokeWidth="1.2" />}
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
                <circle cx="75.5" cy="92" r="3" fill="#f2cf70" stroke="#3b2416" strokeWidth="1.3" />
                {/* Shoes */}
                <ellipse cx="44" cy="141" rx="8" ry="5" fill="#3a2314" stroke="#1b140d" strokeWidth="2" />
                <ellipse cx="66" cy="141" rx="8" ry="5" fill="#3a2314" stroke="#1b140d" strokeWidth="2" />
                {/* Arms */}
                <path d="M31 68 C22 76 21 93 25 106 L34 105 C32 93 33 83 36 77 Z" fill={pal.coatDark} stroke="#1b140d" strokeWidth="2" strokeLinejoin="round" />
                <path d="M79 68 C88 76 89 93 85 106 L76 105 C78 93 77 83 74 77 Z" fill={pal.coatDark} stroke="#1b140d" strokeWidth="2" strokeLinejoin="round" />
                <circle cx="29" cy="107" r="4.6" fill={pal.skin} stroke="#1b140d" strokeWidth="1.7" />
                <circle cx="81" cy="107" r="4.6" fill={pal.skin} stroke="#1b140d" strokeWidth="1.7" />
                {/* Layered robe/gown */}
                <path d="M36 64 L74 64 L73 91 L85 139 Q55 144 25 139 L37 91 Z" fill={pal.coat} stroke="#1b140d" strokeWidth="2.2" strokeLinejoin="round" />
                {/* Vertical cream center panel */}
                <path d="M48 64 L62 64 L66 139 L44 139 Z" fill={pal.trim} opacity="0.9" stroke="#1b140d" strokeWidth="1.3" />
                {/* Shoulder mantle */}
                <path d="M31 66 Q55 82 79 66 L76 59 Q55 68 34 59 Z" fill={pal.coatDark} stroke="#1b140d" strokeWidth="2" strokeLinejoin="round" />
                {/* Belt & golden hex clasp */}
                <rect x="36" y="88" width="38" height="6.5" rx="2" fill="#3a2314" stroke="#1b140d" strokeWidth="1.7" />
                <polygon points="55,85 61,88.5 61,94 55,97.5 49,94 49,88.5" fill="#f2cf70" stroke="#3b2416" strokeWidth="1.4" />
                {/* Head */}
                <circle cx="55" cy="42" r="17.5" fill={pal.skin} stroke="#1b140d" strokeWidth="2.2" />
                {/* Auburn hair crown */}
                <path d="M37 40 C37 21 73 21 73 40 C68 30 58 28 55 33 C52 28 42 30 37 40 Z" fill="#7c341d" />
                {/* Eyes & smile */}
                <circle cx="48.5" cy="42.5" r="2.2" fill="#1b140d" />
                <circle cx="61.5" cy="42.5" r="2.2" fill="#1b140d" />
                <path d="M49.5 50 Q55 54 60.5 50" fill="none" stroke="#8a4438" strokeWidth="1.8" strokeLinecap="round" />
                {/* Golden circlet */}
                <path d="M38.5 34 Q55 28 71.5 34" fill="none" stroke="#f2cf70" strokeWidth="3" strokeLinecap="round" />
                <circle cx="55" cy="29.5" r={isLeader ? 4 : 3} fill={isLeader ? '#fde047' : '#f2cf70'} stroke="#3b2416" strokeWidth="1.4" />
            </>
        );
    }

    // Male 1 (default): Captain Explorer with wide-brim hat, beard, cloak & brass buckle
    return (
        <>
            {isLeader && (
                <g>
                    <line x1="21" y1="20" x2="29" y2="144" stroke="#4a2e16" strokeWidth="5" strokeLinecap="round" />
                    <circle cx="20" cy="18" r="5" fill="#f2cf70" stroke="#3b2416" strokeWidth="1.8" />
                </g>
            )}
            {/* Boots & legs */}
            <rect x="37" y="114" width="14" height="27" rx="5" fill="#3a2f2a" stroke="#1b140d" strokeWidth="2.2" />
            <rect x="59" y="114" width="14" height="27" rx="5" fill="#3a2f2a" stroke="#1b140d" strokeWidth="2.2" />
            <path d="M33 136 Q33 132 41 132 H51 V145 H33 Q30 142 33 136 Z" fill="#4a2c1a" stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
            <path d="M59 132 H69 Q77 132 77 136 Q80 142 77 145 H59 Z" fill="#4a2c1a" stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
            {/* Cape back */}
            <path d="M32 64 Q55 58 78 64 L85 118 Q55 126 25 118 Z" fill={pal.coatDark} stroke="#1b140d" strokeWidth="2.2" strokeLinejoin="round" />
            {/* Arms */}
            <path d="M29 68 C19 72 17 92 21 108 L31 106 C30 92 31 82 35 76 Z" fill={pal.coat} stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
            <path d="M81 68 C91 72 93 92 89 108 L79 106 C80 92 79 82 75 76 Z" fill={pal.coat} stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
            <circle cx="25" cy="109" r="5" fill={pal.skin} stroke="#1b140d" strokeWidth="1.8" />
            <circle cx="85" cy="109" r="5" fill={pal.skin} stroke="#1b140d" strokeWidth="1.8" />
            {/* Coat / Tunic */}
            <path d="M32 64 L78 64 L81 116 C64 121 46 121 29 116 Z" fill={pal.coat} stroke="#1b140d" strokeWidth="2.3" strokeLinejoin="round" />
            <rect x="49" y="64" width="12" height="53" fill={pal.trim} opacity="0.92" />
            <line x1="55" y1="64" x2="55" y2="117" stroke="#1b140d" strokeWidth="1.5" opacity="0.4" />
            {/* Belt + brass buckle */}
            <rect x="30" y="96" width="50" height="8" rx="2" fill="#3a2314" stroke="#1b140d" strokeWidth="1.9" />
            <rect x="49" y="95" width="12" height="10" rx="2" fill="#f2cf70" stroke="#3b2416" strokeWidth="1.8" />
            {/* Scarf / Collar */}
            <path d="M36 60 Q55 72 74 60 L72 68 Q55 80 38 68 Z" fill={pal.scarf} stroke="#1b140d" strokeWidth="1.8" strokeLinejoin="round" />
            {/* Head */}
            <circle cx="55" cy="42" r="18" fill={pal.skin} stroke="#1b140d" strokeWidth="2.2" />
            {/* Explorer beard */}
            <path d="M39 46 C39 60 71 60 71 46 C66 52 44 52 39 46 Z" fill="#6b341a" stroke="#2d140a" strokeWidth="1.4" />
            {/* Eyes & warm smile */}
            <circle cx="48.5" cy="42" r="2.2" fill="#1b140d" />
            <circle cx="61.5" cy="42" r="2.2" fill="#1b140d" />
            <path d="M49 50 Q55 54 61 50" fill="none" stroke="#f5e1cf" strokeWidth="1.5" strokeLinecap="round" opacity="0.7" />
            {/* Explorer Hat */}
            <path d="M29 34 Q55 24 81 34 Q83 37 78 39 Q55 31 32 39 Q27 37 29 34 Z" fill={pal.hat} stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
            <path d="M37 32 C37 16 73 16 73 32 Z" fill={pal.hat} stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
            <path d="M38 29 Q55 24 72 29" fill="none" stroke={pal.trim} strokeWidth="3.4" strokeLinecap="round" />
            {isLeader && (
                <path d="M70 25 Q82 14 78 5 Q70 12 68 23 Z" fill="#f2cf70" stroke="#3b2416" strokeWidth="1.6" strokeLinejoin="round" />
            )}
        </>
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
    const pal = SEAT_PALETTES[seatIndex % SEAT_PALETTES.length];
    const resolvedId = avatarId || CHARACTERS[seatIndex % CHARACTERS.length].id;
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
        const tierColor = botDifficulty === 'Hard' || botDifficulty === 2
            ? '#f59e0b'
            : botDifficulty === 'Easy' || botDifficulty === 0
                ? '#60a5fa'
                : '#34d399';
        return (
            <svg width={size} height={height} viewBox="0 0 110 162" className="settler-svg is-bot" aria-hidden="true">
                <ellipse cx="55" cy="146" rx="34" ry="9" fill="rgba(4, 14, 24, 0.42)" />
                <rect x="38" y="114" width="13" height="28" rx="4" fill="#334155" stroke="#0f172a" strokeWidth="2.2" />
                <rect x="59" y="114" width="13" height="28" rx="4" fill="#334155" stroke="#0f172a" strokeWidth="2.2" />
                <rect x="35" y="136" width="18" height="10" rx="4" fill="#1e293b" stroke="#0f172a" strokeWidth="2" />
                <rect x="57" y="136" width="18" height="10" rx="4" fill="#1e293b" stroke="#0f172a" strokeWidth="2" />
                <rect x="17" y="72" width="13" height="36" rx="6" fill="#475569" stroke="#0f172a" strokeWidth="2.2" />
                <rect x="80" y="72" width="13" height="36" rx="6" fill="#475569" stroke="#0f172a" strokeWidth="2.2" />
                <rect x="29" y="64" width="52" height="54" rx="11" fill="#475569" stroke="#0f172a" strokeWidth="2.4" />
                <rect x="34" y="69" width="42" height="44" rx="7" fill="#334155" stroke="#c99a3b" strokeWidth="1.5" />
                <polygon points="55,78 67,85 67,99 55,106 43,99 43,85" fill="#0f172a" stroke="#f2cf70" strokeWidth="1.8" />
                <circle cx="55" cy="92" r="5.5" fill={tierColor} />
                <rect x="47" y="54" width="16" height="12" rx="3" fill="#64748b" stroke="#0f172a" strokeWidth="2" />
                <line x1="55" y1="12" x2="55" y2="23" stroke="#c99a3b" strokeWidth="3" strokeLinecap="round" />
                <circle cx="55" cy="10" r="4.5" fill={tierColor} stroke="#0f172a" strokeWidth="1.6" />
                <rect x="32" y="23" width="46" height="34" rx="10" fill="#64748b" stroke="#0f172a" strokeWidth="2.4" />
                <rect x="38" y="32" width="34" height="14" rx="5" fill="#0f172a" stroke="#c99a3b" strokeWidth="1.4" />
                <circle cx="47" cy="39" r="3.4" fill={tierColor} />
                <circle cx="63" cy="39" r="3.4" fill={tierColor} />
                <rect x="27" y="35" width="6" height="10" rx="2" fill="#c99a3b" stroke="#0f172a" strokeWidth="1.6" />
                <rect x="77" y="35" width="6" height="10" rx="2" fill="#c99a3b" stroke="#0f172a" strokeWidth="1.6" />
            </svg>
        );
    }

    return (
        <svg width={size} height={height} viewBox="0 0 110 162" className="settler-svg" aria-hidden="true">
            <ellipse cx="55" cy="146" rx="34" ry="9" fill="rgba(4, 14, 24, 0.42)" />
            {renderCharacterArt(resolvedId, pal, isLeader)}
        </svg>
    );
}
