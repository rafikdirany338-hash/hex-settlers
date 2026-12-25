import React from 'react';

const SEAT_PALETTES = [
    { coat: '#c94030', coatDark: '#8c281d', trim: '#f2cf70', hat: '#4a2518', scarf: '#e6b85c', skin: '#e8bfa0' },
    { coat: '#2563eb', coatDark: '#1a429e', trim: '#dbeafe', hat: '#1e293b', scarf: '#93c5fd', skin: '#c68c65' },
    { coat: '#d97706', coatDark: '#9a5204', trim: '#fef3c7', hat: '#3d2817', scarf: '#fde68a', skin: '#f0cdb0' },
    { coat: '#1f8a52', coatDark: '#145c36', trim: '#d1fae5', hat: '#26332a', scarf: '#6ee7b7', skin: '#b57b52' }
];

export default function SettlerAvatar({
    seatIndex = 0,
    isBot = false,
    botDifficulty = 'Medium',
    isEmpty = false,
    isPending = false,
    isLeader = false,
    size = 112
}) {
    const pal = SEAT_PALETTES[seatIndex % SEAT_PALETTES.length];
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
                {/* Legs */}
                <rect x="38" y="114" width="13" height="28" rx="4" fill="#334155" stroke="#0f172a" strokeWidth="2.2" />
                <rect x="59" y="114" width="13" height="28" rx="4" fill="#334155" stroke="#0f172a" strokeWidth="2.2" />
                <rect x="35" y="136" width="18" height="10" rx="4" fill="#1e293b" stroke="#0f172a" strokeWidth="2" />
                <rect x="57" y="136" width="18" height="10" rx="4" fill="#1e293b" stroke="#0f172a" strokeWidth="2" />
                {/* Arms */}
                <rect x="17" y="72" width="13" height="36" rx="6" fill="#475569" stroke="#0f172a" strokeWidth="2.2" />
                <rect x="80" y="72" width="13" height="36" rx="6" fill="#475569" stroke="#0f172a" strokeWidth="2.2" />
                {/* Torso */}
                <rect x="29" y="64" width="52" height="54" rx="11" fill="#475569" stroke="#0f172a" strokeWidth="2.4" />
                <rect x="34" y="69" width="42" height="44" rx="7" fill="#334155" stroke="#c99a3b" strokeWidth="1.5" />
                {/* Chest core */}
                <polygon points="55,78 67,85 67,99 55,106 43,99 43,85" fill="#0f172a" stroke="#f2cf70" strokeWidth="1.8" />
                <circle cx="55" cy="92" r="5.5" fill={tierColor} />
                {/* Neck */}
                <rect x="47" y="54" width="16" height="12" rx="3" fill="#64748b" stroke="#0f172a" strokeWidth="2" />
                {/* Head */}
                <line x1="55" y1="12" x2="55" y2="23" stroke="#c99a3b" strokeWidth="3" strokeLinecap="round" />
                <circle cx="55" cy="10" r="4.5" fill={tierColor} stroke="#0f172a" strokeWidth="1.6" />
                <rect x="32" y="23" width="46" height="34" rx="10" fill="#64748b" stroke="#0f172a" strokeWidth="2.4" />
                <rect x="38" y="32" width="34" height="14" rx="5" fill="#0f172a" stroke="#c99a3b" strokeWidth="1.4" />
                <circle cx="47" cy="39" r="3.4" fill={tierColor} />
                <circle cx="63" cy="39" r="3.4" fill={tierColor} />
                {/* Side bolts */}
                <rect x="27" y="35" width="6" height="10" rx="2" fill="#c99a3b" stroke="#0f172a" strokeWidth="1.6" />
                <rect x="77" y="35" width="6" height="10" rx="2" fill="#c99a3b" stroke="#0f172a" strokeWidth="1.6" />
            </svg>
        );
    }

    return (
        <svg width={size} height={height} viewBox="0 0 110 162" className="settler-svg" aria-hidden="true">
            {/* Ground shadow */}
            <ellipse cx="55" cy="146" rx="34" ry="9" fill="rgba(4, 14, 24, 0.42)" />
            {/* Traveler staff behind leader */}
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
            {/* Tunic center trim */}
            <rect x="49" y="64" width="12" height="53" fill={pal.trim} opacity="0.92" />
            <line x1="55" y1="64" x2="55" y2="117" stroke="#1b140d" strokeWidth="1.5" opacity="0.4" />
            {/* Belt + brass buckle */}
            <rect x="30" y="96" width="50" height="8" rx="2" fill="#3a2314" stroke="#1b140d" strokeWidth="1.9" />
            <rect x="49" y="95" width="12" height="10" rx="2" fill="#f2cf70" stroke="#3b2416" strokeWidth="1.8" />
            {/* Scarf / Collar */}
            <path d="M36 60 Q55 72 74 60 L72 68 Q55 80 38 68 Z" fill={pal.scarf} stroke="#1b140d" strokeWidth="1.8" strokeLinejoin="round" />
            {/* Head */}
            <circle cx="55" cy="42" r="18" fill={pal.skin} stroke="#1b140d" strokeWidth="2.2" />
            {/* Eyes & warm smile */}
            <circle cx="48.5" cy="42" r="2.2" fill="#1b140d" />
            <circle cx="61.5" cy="42" r="2.2" fill="#1b140d" />
            <path d="M49 50 Q55 54.5 61 50" fill="none" stroke="#6b3e2e" strokeWidth="1.9" strokeLinecap="round" />
            {/* Explorer Hat */}
            <path d="M29 34 Q55 24 81 34 Q83 37 78 39 Q55 31 32 39 Q27 37 29 34 Z" fill={pal.hat} stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
            <path d="M37 32 C37 16 73 16 73 32 Z" fill={pal.hat} stroke="#1b140d" strokeWidth="2.1" strokeLinejoin="round" />
            <path d="M38 29 Q55 24 72 29" fill="none" stroke={pal.trim} strokeWidth="3.4" strokeLinecap="round" />
            {/* Leader feather */}
            {isLeader && (
                <path d="M70 25 Q82 14 78 5 Q70 12 68 23 Z" fill="#f2cf70" stroke="#3b2416" strokeWidth="1.6" strokeLinejoin="round" />
            )}
        </svg>
    );
}
