import React from 'react';

export function ResourceIcon({ type, size = 24, className = '' }) {
    const props = { width: size, height: size, viewBox: '0 0 32 32', className, 'aria-hidden': true };
    switch (type) {
        case 'Lumber':
            return (
                <svg {...props}>
                    <g stroke="#1b140d" strokeWidth="1.7" strokeLinejoin="round" strokeLinecap="round">
                        <path d="M16 3.5 L25.5 16 H20 L27.5 24.5 H4.5 L12 16 H6.5 Z" fill="#34a062" />
                        <path d="M16 3.5 L21.5 16 H16 Z" fill="#52c482" opacity="0.68" />
                        <rect x="13.5" y="24.5" width="5" height="4.5" rx="1" fill="#8b542b" />
                    </g>
                </svg>
            );
        case 'Brick':
            return (
                <svg {...props}>
                    <g stroke="#1b140d" strokeWidth="1.65" strokeLinejoin="round">
                        <rect x="3.5" y="17" width="12.5" height="8.5" rx="1.4" fill="#d95f34" />
                        <rect x="16" y="17" width="12.5" height="8.5" rx="1.4" fill="#bf4820" />
                        <rect x="9.5" y="8.5" width="13" height="8.5" rx="1.4" fill="#eb7749" />
                        <line x1="11.5" y1="11.2" x2="20" y2="11.2" stroke="#ffd2be" strokeWidth="1.4" />
                    </g>
                </svg>
            );
        case 'Wool':
            return (
                <svg {...props}>
                    <g stroke="#2d2219" strokeWidth="1.65" strokeLinejoin="round">
                        <circle cx="11" cy="17" r="5.2" fill="#f8fafc" />
                        <circle cx="16.5" cy="12.8" r="5.7" fill="#ffffff" />
                        <circle cx="22.2" cy="17" r="4.9" fill="#eef2f6" />
                        <circle cx="16" cy="20.2" r="5.3" fill="#ffffff" />
                        <rect x="11" y="22.5" width="2.6" height="5.2" rx="1" fill="#3a2a1e" />
                        <rect x="19" y="22.5" width="2.6" height="5.2" rx="1" fill="#3a2a1e" />
                        <ellipse cx="9" cy="17.5" rx="3.5" ry="3" fill="#3a2a1e" />
                        <circle cx="8" cy="16.7" r="0.95" fill="#ffffff" stroke="none" />
                    </g>
                </svg>
            );
        case 'Grain':
            return (
                <svg {...props}>
                    <g stroke="#4a3108" strokeWidth="1.45" strokeLinejoin="round" strokeLinecap="round">
                        <path d="M16 28.5 Q16 17 16 6" fill="none" stroke="#9a6708" strokeWidth="2.2" />
                        <ellipse cx="12.5" cy="10" rx="2.8" ry="4.6" transform="rotate(-32 12.5 10)" fill="#f7cf4e" />
                        <ellipse cx="19.5" cy="10" rx="2.8" ry="4.6" transform="rotate(32 19.5 10)" fill="#eab308" />
                        <ellipse cx="12" cy="16" rx="2.9" ry="4.7" transform="rotate(-34 12 16)" fill="#fde068" />
                        <ellipse cx="20" cy="16" rx="2.9" ry="4.7" transform="rotate(34 20 16)" fill="#f2bf24" />
                        <ellipse cx="12.5" cy="21.5" rx="2.6" ry="4.1" transform="rotate(-36 12.5 21.5)" fill="#f7cf4e" />
                        <ellipse cx="19.5" cy="21.5" rx="2.6" ry="4.1" transform="rotate(36 19.5 21.5)" fill="#e3a914" />
                        <ellipse cx="16" cy="5.5" rx="2.3" ry="3.9" fill="#fef08a" />
                    </g>
                </svg>
            );
        case 'Ore':
            return (
                <svg {...props}>
                    <g stroke="#1b2430" strokeWidth="1.65" strokeLinejoin="round">
                        <polygon points="16,3.5 27.5,13 24.2,25.5 7.8,25.5 4.5,13" fill="#8296ab" />
                        <polygon points="16,3.5 21.2,14 16,25.5 10.8,14" fill="#a9bdd1" />
                        <polygon points="16,3.5 27.5,13 21.2,14" fill="#d3e0ec" />
                        <polygon points="4.5,13 10.8,14 16,25.5 7.8,25.5" fill="#5e7187" />
                    </g>
                </svg>
            );
        default:
            return (
                <svg {...props}>
                    <g stroke="#2a1b10" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" fill="none">
                        <circle cx="16" cy="9" r="3" fill="#e6c46d" />
                        <path d="M16 12 V26" />
                        <path d="M10 15 H22" />
                        <path d="M7 20 C7 25 11.5 27 16 27 C20.5 27 25 25 25 20" />
                    </g>
                </svg>
            );
    }
}

export function PieceIcon({ type, color = '#d97706', size = 22 }) {
    const props = { width: size, height: size, viewBox: '0 0 28 28', 'aria-hidden': true };
    if (type === 'road') {
        return (
            <svg {...props}>
                <g transform="rotate(-32 14 14)">
                    <rect x="3" y="10.5" width="22" height="7" rx="2.2" fill={color} stroke="#24160b" strokeWidth="2" />
                    <line x1="6" y1="12.6" x2="22" y2="12.6" stroke="#ffffff" strokeOpacity="0.45" strokeWidth="1.4" strokeLinecap="round" />
                </g>
            </svg>
        );
    }
    if (type === 'settlement') {
        return (
            <svg {...props}>
                <polygon points="14,3 24,12 24,24 4,24 4,12" fill={color} stroke="#24160b" strokeWidth="2" strokeLinejoin="round" />
                <polygon points="14,3 24,12 14,12" fill="#000" opacity="0.16" />
                <rect x="11.5" y="16" width="5" height="8" rx="1" fill="#24160b" opacity="0.35" />
            </svg>
        );
    }
    if (type === 'city') {
        return (
            <svg {...props}>
                <polygon points="3,24 3,13 11,13 11,6 18,2 25,6 25,24" fill={color} stroke="#24160b" strokeWidth="2" strokeLinejoin="round" />
                <polygon points="18,2 25,6 25,24 18,24" fill="#000" opacity="0.18" />
                <rect x="14" y="17" width="4.5" height="7" rx="1" fill="#24160b" opacity="0.35" />
            </svg>
        );
    }
    if (type === 'dev') {
        return (
            <svg {...props}>
                <rect x="5" y="3" width="18" height="22" rx="3" fill="#e9d29c" stroke="#2a1a0d" strokeWidth="2" />
                <rect x="8" y="6" width="12" height="16" rx="1.5" fill="#7c2d12" opacity="0.18" stroke="#92632b" strokeWidth="1.1" />
                <circle cx="14" cy="14" r="3.6" fill="#c89b3c" stroke="#2a1a0d" strokeWidth="1.2" />
            </svg>
        );
    }
    return null;
}

const PIP_POS = {
    1: [[16, 16]],
    2: [[9.5, 9.5], [22.5, 22.5]],
    3: [[9.5, 9.5], [16, 16], [22.5, 22.5]],
    4: [[9.5, 9.5], [22.5, 9.5], [9.5, 22.5], [22.5, 22.5]],
    5: [[9.5, 9.5], [22.5, 9.5], [16, 16], [9.5, 22.5], [22.5, 22.5]],
    6: [[9.5, 8.5], [22.5, 8.5], [9.5, 16], [22.5, 16], [9.5, 23.5], [22.5, 23.5]]
};

export function DieFace({ value = 1, size = 34, hot = false }) {
    const pips = PIP_POS[value] || PIP_POS[1];
    return (
        <svg width={size} height={size} viewBox="0 0 32 32" className="die-svg" aria-label={`Die ${value}`}>
            <rect x="2" y="2" width="28" height="28" rx="6" fill="#fffaf0" stroke={hot ? '#b91c1c' : '#5e4228'} strokeWidth="2.2" />
            <rect x="4" y="4" width="24" height="24" rx="4.5" fill="none" stroke="#e3cfa9" strokeWidth="1" />
            {pips.map(([cx, cy], i) => (
                <circle key={i} cx={cx} cy={cy} r="2.7" fill={hot ? '#b91c1c' : '#2a1b10'} />
            ))}
        </svg>
    );
}

export function CrestLogo({ size = 38 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 44 44" aria-hidden="true">
            <defs>
                <linearGradient id="hsCrestGrad" x1="0" y1="0" x2="0" y2="1">
                    <stop offset="0%" stopColor="#f5d477" />
                    <stop offset="100%" stopColor="#b98324" />
                </linearGradient>
            </defs>
            <polygon points="22,2 40,12 40,32 22,42 4,32 4,12" fill="url(#hsCrestGrad)" stroke="#3b2416" strokeWidth="2.6" strokeLinejoin="round" />
            <polygon points="22,6 36,14 36,30 22,38 8,30 8,14" fill="#187796" stroke="#5c3a1d" strokeWidth="1.4" />
            <path d="M8,28 Q16,22 22,25 T36,27 L36,30 L22,38 L8,30 Z" fill="#d9a441" />
            <polygon points="22,12 31,20 31,29 13,29 13,20" fill="#a83226" stroke="#3b2416" strokeWidth="1.6" strokeLinejoin="round" />
            <polygon points="22,12 31,20 22,20" fill="#cf4a3a" />
            <rect x="20" y="22.5" width="4" height="6.5" rx="0.8" fill="#f7e4b6" />
        </svg>
    );
}

export function ShieldIcon({ size = 16, fill = '#f2cc6a' }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" aria-hidden="true">
            <path d="M12 2L4 5.5V11.8C4 16.9 7.4 21 12 22.5C16.6 21 20 16.9 20 11.8V5.5L12 2Z" fill={fill} stroke="#2a1b10" strokeWidth="1.9" strokeLinejoin="round" />
        </svg>
    );
}

export function CrownIcon({ size = 16 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" aria-hidden="true">
            <path d="M3 18L5 7L10 12L12 5L14 12L19 7L21 18H3Z" fill="#f3c64f" stroke="#3b2416" strokeWidth="1.8" strokeLinejoin="round" />
            <rect x="3" y="18" width="18" height="3" rx="1" fill="#d89d24" stroke="#3b2416" strokeWidth="1.5" />
        </svg>
    );
}

export function SwordIcon({ size = 15 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" aria-hidden="true">
            <g stroke="#2a1b10" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round">
                <path d="M18.5 3.5L14 5L6 13L11 18L19 10L20.5 5.5L18.5 3.5Z" fill="#cbd5e1" />
                <path d="M5 12L12 19" stroke="#92632b" strokeWidth="2.4" />
                <path d="M4 20L7.5 16.5" stroke="#5c3a1d" strokeWidth="2.6" />
            </g>
        </svg>
    );
}

export function PathIcon({ size = 15 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" aria-hidden="true">
            <path d="M4 18C7 18 7 6 12 6C17 6 17 18 20 18" fill="none" stroke="#2a1b10" strokeWidth="4.6" strokeLinecap="round" />
            <path d="M4 18C7 18 7 6 12 6C17 6 17 18 20 18" fill="none" stroke="#f3c64f" strokeWidth="2.4" strokeLinecap="round" />
        </svg>
    );
}

export function CardBackIcon({ size = 15 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 20 24" aria-hidden="true">
            <rect x="2" y="2" width="16" height="20" rx="2.5" fill="#f3e2be" stroke="#3b2416" strokeWidth="1.8" />
            <rect x="4.8" y="4.8" width="10.4" height="14.4" rx="1" fill="#b44c27" opacity="0.28" stroke="#92632b" strokeWidth="1" />
        </svg>
    );
}

export function DevCardIcon({ size = 15 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 20 24" aria-hidden="true">
            <rect x="2" y="2" width="16" height="20" rx="2.5" fill="#6b4c8a" stroke="#24160b" strokeWidth="1.8" />
            <rect x="4.5" y="4.5" width="11" height="15" rx="1.2" fill="#8b6ab0" stroke="#f2cf70" strokeWidth="1" />
            <circle cx="10" cy="12" r="2.8" fill="#f2cf70" />
        </svg>
    );
}

export function CostPips({ cost, hand }) {
    return (
        <span className="cost-pips">
            {Object.entries(cost).map(([res, qty]) => {
                const ok = !hand || (hand[res] ?? 0) >= qty;
                return (
                    <span
                        key={res}
                        className={`cost-pip ${ok ? '' : 'missing'}`}
                        title={`${qty} ${res}`}
                        style={{ '--pip-col': res === 'Lumber' ? '#2d6a4f' : res === 'Brick' ? '#b44c27' : res === 'Wool' ? '#6b9d28' : res === 'Grain' ? '#c98a12' : '#516072' }}
                    >
                        {qty > 1 ? qty : ''}
                    </span>
                );
            })}
        </span>
    );
}

export function DesktopIcon({ size = 15 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <rect x="2" y="3" width="20" height="14" rx="2" />
            <line x1="8" y1="21" x2="16" y2="21" />
            <line x1="12" y1="17" x2="12" y2="21" />
        </svg>
    );
}

export function MobileIcon({ size = 15 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <rect x="6" y="2" width="12" height="20" rx="2.5" />
            <line x1="12" y1="18" x2="12.01" y2="18" strokeWidth="2.6" />
        </svg>
    );
}

export function EyeIcon({ size = 17 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <path d="M2.062 12.348a1 1 0 0 1 0-.696 10.75 10.75 0 0 1 19.876 0 1 1 0 0 1 0 .696 10.75 10.75 0 0 1-19.876 0" />
            <circle cx="12" cy="12" r="3" />
        </svg>
    );
}

export function EyeOffIcon({ size = 17 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <path d="M10.733 5.076a10.744 10.744 0 0 1 11.205 6.575 1 1 0 0 1 0 .696 10.747 10.747 0 0 1-1.444 2.49" />
            <path d="M14.084 14.158a3 3 0 0 1-4.242-4.242" />
            <path d="M17.479 17.499a10.75 10.75 0 0 1-15.417-5.151 1 1 0 0 1 0-.696 10.75 10.75 0 0 1 4.446-5.143" />
            <path d="m2 2 20 20" />
        </svg>
    );
}

export function CopyIcon({ size = 14 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <rect x="9" y="9" width="13" height="13" rx="2" />
            <path d="M5 15H4a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h9a2 2 0 0 1 2 2v1" />
        </svg>
    );
}

export function CheckIcon({ size = 14 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.6" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <polyline points="20 6 9 17 4 12" />
        </svg>
    );
}

export function RefreshIcon({ size = 15 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <path d="M21 12a9 9 0 1 1-9-9c2.52 0 4.93 1 6.74 2.74L21 8" />
            <path d="M21 3v5h-5" />
        </svg>
    );
}

export function LogOutIcon({ size = 15 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <path d="M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4" />
            <polyline points="16 17 21 12 16 7" />
            <line x1="21" y1="12" x2="9" y2="12" />
        </svg>
    );
}

export function PanelIcon({ size = 15 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <rect x="3" y="3" width="18" height="18" rx="2" />
            <line x1="15" y1="3" x2="15" y2="21" />
        </svg>
    );
}

export function UsersIcon({ size = 15 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2" />
            <circle cx="9" cy="7" r="4" />
            <path d="M22 21v-2a4 4 0 0 0-3-3.87" />
            <path d="M16 3.13a4 4 0 0 1 0 7.75" />
        </svg>
    );
}

export function KeyIcon({ size = 15 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <circle cx="7.5" cy="15.5" r="5.5" />
            <path d="m21 2-9.6 9.6" />
            <path d="m15.5 7.5 3 3L22 7l-3-3" />
        </svg>
    );
}

export function VolumeOnIcon({ size = 15 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <polygon points="11 5 6 9 2 9 2 15 6 15 11 19 11 5" />
            <path d="M15.54 8.46a5 5 0 0 1 0 7.07" />
            <path d="M19.07 4.93a10 10 0 0 1 0 14.14" />
        </svg>
    );
}

export function VolumeOffIcon({ size = 15 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <polygon points="11 5 6 9 2 9 2 15 6 15 11 19 11 5" />
            <line x1="22" y1="9" x2="16" y2="15" />
            <line x1="16" y1="9" x2="22" y2="15" />
        </svg>
    );
}

export function HelpIcon({ size = 15 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <circle cx="12" cy="12" r="10" />
            <path d="M9.09 9a3 3 0 0 1 5.83 1c0 2-3 3-3 3" />
            <line x1="12" y1="17" x2="12.01" y2="17" strokeWidth="2.6" />
        </svg>
    );
}

export function LinkIcon({ size = 14 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <path d="M10 13a5 5 0 0 0 7.54.54l3-3a5 5 0 0 0-7.07-7.07l-1.72 1.71" />
            <path d="M14 11a5 5 0 0 0-7.54-.54l-3 3a5 5 0 0 0 7.07 7.07l1.71-1.71" />
        </svg>
    );
}

export function TrophyIcon({ size = 15 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <path d="M6 9H4.5a2.5 2.5 0 0 1 0-5H6" />
            <path d="M18 9h1.5a2.5 2.5 0 0 0 0-5H18" />
            <path d="M4 22h16" />
            <path d="M10 14.66V17c0 .55-.47.98-.97 1.21C7.85 18.75 7 20.24 7 22" />
            <path d="M14 14.66V17c0 .55.47.98.97 1.21C16.15 18.75 17 20.24 17 22" />
            <path d="M18 2H6v7a6 6 0 0 0 12 0V2Z" />
        </svg>
    );
}

export function ClockIcon({ size = 14 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.1" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <circle cx="12" cy="12" r="10" />
            <polyline points="12 6 12 12 16 14" />
        </svg>
    );
}

export function SunIcon({ size = 15 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <circle cx="12" cy="12" r="4" />
            <line x1="12" y1="2" x2="12" y2="4" />
            <line x1="12" y1="20" x2="12" y2="22" />
            <line x1="4.93" y1="4.93" x2="6.34" y2="6.34" />
            <line x1="17.66" y1="17.66" x2="19.07" y2="19.07" />
            <line x1="2" y1="12" x2="4" y2="12" />
            <line x1="20" y1="12" x2="22" y2="12" />
            <line x1="4.93" y1="19.07" x2="6.34" y2="17.66" />
            <line x1="17.66" y1="6.34" x2="19.07" y2="4.93" />
        </svg>
    );
}

export function MoonIcon({ size = 15 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <path d="M21 12.79A9 9 0 1 1 11.21 3 7 7 0 0 0 21 12.79z" />
        </svg>
    );
}

export function GearIcon({ size = 16 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <circle cx="12" cy="12" r="3" />
            <path d="M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 1 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 1 1-4 0v-.09a1.65 1.65 0 0 0-1-1.51 1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 1 1-2.83-2.83l.06-.06a1.65 1.65 0 0 0 .33-1.82 1.65 1.65 0 0 0-1.51-1H3a2 2 0 1 1 0-4h.09a1.65 1.65 0 0 0 1.51-1 1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 1 1 2.83-2.83l.06.06a1.65 1.65 0 0 0 1.82.33H9a1.65 1.65 0 0 0 1-1.51V3a2 2 0 1 1 4 0v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 1 1 2.83 2.83l-.06.06a1.65 1.65 0 0 0-.33 1.82V9c.26.6.85 1 1.51 1H21a2 2 0 1 1 0 4h-.09c-.66 0-1.25.4-1.51 1Z" />
        </svg>
    );
}

export function BookIcon({ size = 16 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <path d="M4 19.5A2.5 2.5 0 0 1 6.5 17H20" />
            <path d="M6.5 2H20v20H6.5A2.5 2.5 0 0 1 4 19.5v-15A2.5 2.5 0 0 1 6.5 2z" />
        </svg>
    );
}

export function UserPlusIcon({ size = 16 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <path d="M16 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2" />
            <circle cx="8.5" cy="7" r="4" />
            <line x1="20" y1="8" x2="20" y2="14" />
            <line x1="23" y1="11" x2="17" y2="11" />
        </svg>
    );
}

export function DiceIcon({ size = 17 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.1" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <rect x="3" y="3" width="18" height="18" rx="4" />
            <circle cx="8.5" cy="8.5" r="1" fill="currentColor" />
            <circle cx="15.5" cy="8.5" r="1" fill="currentColor" />
            <circle cx="12" cy="12" r="1" fill="currentColor" />
            <circle cx="8.5" cy="15.5" r="1" fill="currentColor" />
            <circle cx="15.5" cy="15.5" r="1" fill="currentColor" />
        </svg>
    );
}

export function ArrowLeftIcon({ size = 15 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <line x1="19" y1="12" x2="5" y2="12" />
            <polyline points="12 19 5 12 12 5" />
        </svg>
    );
}
