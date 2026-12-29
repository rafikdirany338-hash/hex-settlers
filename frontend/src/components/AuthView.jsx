import React, { useState, useEffect } from 'react';
import { apiFetch } from '../api.js';
import { getResolvedTheme, toggleTheme } from '../theme.js';
import {
    CrestLogo,
    ResourceIcon,
    EyeIcon,
    EyeOffIcon,
    KeyIcon,
    DiceIcon,
    SunIcon,
    MoonIcon
} from './Icons.jsx';
import './auth-title.css';

const TITLE_STARS = [
    { left: 6, top: 8, size: 2, duration: 4.1, delay: -0.9, bright: false },
    { left: 11, top: 21, size: 2.8, duration: 5.5, delay: -2.4, bright: true },
    { left: 16, top: 12, size: 1.8, duration: 3.7, delay: -0.3, bright: false },
    { left: 21, top: 31, size: 2.1, duration: 4.8, delay: -3.1, bright: false },
    { left: 26, top: 7, size: 2, duration: 5.2, delay: -1.6, bright: false },
    { left: 32, top: 19, size: 2.8, duration: 5.9, delay: -2.2, bright: true },
    { left: 37, top: 11, size: 1.8, duration: 4.3, delay: -0.7, bright: false },
    { left: 42, top: 27, size: 2, duration: 4.6, delay: -3.4, bright: false },
    { left: 48, top: 8, size: 2.2, duration: 5.1, delay: -1.8, bright: false },
    { left: 54, top: 16, size: 1.9, duration: 3.9, delay: -2.7, bright: false },
    { left: 60, top: 6, size: 2.7, duration: 5.7, delay: -0.6, bright: true },
    { left: 65, top: 24, size: 2, duration: 4.4, delay: -3.0, bright: false },
    { left: 71, top: 11, size: 1.8, duration: 4.9, delay: -1.3, bright: false },
    { left: 77, top: 19, size: 2.4, duration: 5.3, delay: -2.1, bright: false },
    { left: 83, top: 9, size: 2.9, duration: 6.0, delay: -0.8, bright: true },
    { left: 88, top: 28, size: 2, duration: 4.2, delay: -3.6, bright: false },
    { left: 93, top: 15, size: 1.8, duration: 3.8, delay: -1.9, bright: false },
    { left: 8, top: 38, size: 1.8, duration: 4.7, delay: -2.8, bright: false },
    { left: 19, top: 44, size: 2, duration: 5.0, delay: -0.5, bright: false },
    { left: 34, top: 39, size: 1.8, duration: 4.0, delay: -1.5, bright: false },
    { left: 58, top: 35, size: 2.1, duration: 4.6, delay: -2.9, bright: false },
    { left: 73, top: 41, size: 2, duration: 5.4, delay: -1.1, bright: false },
    { left: 86, top: 43, size: 1.8, duration: 4.1, delay: -2.3, bright: false },
    { left: 95, top: 33, size: 2.2, duration: 4.9, delay: -0.4, bright: false }
];

function TitleVistaBackdrop() {
    return (
        <div className="title-vista-backdrop" aria-hidden="true">
            <svg className="title-sky-compass" viewBox="-260 -260 520 520">
                <g fill="none" stroke="#fff6de">
                    <circle cx="0" cy="0" r="165" strokeWidth="1" strokeDasharray="6 10" />
                    <circle cx="0" cy="0" r="228" strokeWidth="0.9" />
                    <circle cx="0" cy="0" r="252" strokeWidth="0.7" strokeDasharray="2 9" opacity="0.7" />
                    <line x1="-242" y1="0" x2="242" y2="0" strokeWidth="0.6" opacity="0.45" />
                    <line x1="0" y1="-242" x2="0" y2="242" strokeWidth="0.6" opacity="0.45" />
                </g>
            </svg>

            <div className="title-celestial" />

            <div className="title-clouds">
                <svg className="title-cloud title-cloud-1" viewBox="0 0 220 74">
                    <path d="M24 58 H194 C206 58 214 50 214 40 C214 31 206 23 195 23 C192 10 179 2 164 4 C155 -2 140 -1 131 8 C122 3 108 5 101 14 C91 8 76 10 68 20 C56 17 44 24 41 35 C27 35 16 44 16 52 C16 56 19 58 24 58 Z" />
                </svg>
                <svg className="title-cloud title-cloud-2" viewBox="0 0 180 60">
                    <path d="M18 48 H160 C170 48 176 42 176 34 C176 26 169 20 159 20 C155 10 144 4 132 7 C124 2 111 4 104 12 C94 8 81 12 75 21 C63 18 52 24 48 33 C36 32 25 38 22 45 C20 47 19 48 18 48 Z" />
                </svg>
                <svg className="title-cloud title-cloud-3" viewBox="0 0 240 78">
                    <path d="M24 62 H214 C226 62 234 54 234 44 C234 34 226 27 214 27 C208 13 193 6 177 9 C167 2 152 3 142 12 C131 7 116 10 108 20 C96 14 81 17 72 28 C58 25 44 33 39 45 C26 45 16 52 16 58 C16 61 19 62 24 62 Z" />
                </svg>
                <svg className="title-cloud title-cloud-4" viewBox="0 0 160 54">
                    <path d="M14 44 H144 C152 44 157 38 157 31 C157 24 151 19 143 19 C139 9 128 4 117 7 C109 3 97 5 91 13 C82 9 70 13 65 21 C54 19 44 25 41 34 C30 33 20 38 14 44 Z" />
                </svg>
            </div>

            <div className="title-stars">
                {TITLE_STARS.map((s, idx) => (
                    <span
                        key={idx}
                        className={`title-star ${s.bright ? 'is-bright' : ''}`}
                        style={{
                            left: `${s.left}%`,
                            top: `${s.top}%`,
                            '--star-size': `${s.size}px`,
                            '--twinkle-dur': `${s.duration}s`,
                            '--twinkle-delay': `${s.delay}s`
                        }}
                    />
                ))}
            </div>

            <svg className="title-headlands-svg" viewBox="0 0 1440 220" preserveAspectRatio="none">
                <path
                    className="title-peak-far"
                    d="M0 220 L0 158 Q130 112 270 146 Q410 176 540 168 L540 220 Z"
                />
                <path
                    className="title-peak-far"
                    d="M880 220 L880 172 Q1030 120 1190 138 Q1320 152 1440 124 L1440 220 Z"
                />
                <path
                    className="title-peak-near"
                    d="M0 220 L0 178 Q115 144 235 172 Q335 194 425 220 Z"
                />
                <path
                    className="title-peak-near"
                    d="M1015 220 Q1145 176 1270 160 Q1365 148 1440 166 L1440 220 Z"
                />
                {/* Distant coastal lighthouse on right headland */}
                <g transform="translate(1278, 128)">
                    <polygon className="title-lighthouse" points="4,36 8,8 14,8 18,36" />
                    <rect className="title-lighthouse" x="6" y="4" width="10" height="4" rx="1" />
                    <polygon className="title-lighthouse" points="11,0 5,4 17,4" />
                    <circle className="title-beacon" cx="11" cy="6" r="4.5" />
                </g>
            </svg>

            <div className="title-sail-track">
                <svg className="title-sail-svg" viewBox="0 0 80 54">
                    <rect x="38" y="8" width="2.2" height="31" className="title-sail-hull" />
                    <path d="M40 10 Q56 18 54 34 L40 34 Z" className="title-sail-main" />
                    <path d="M37.5 14 Q25 22 25 34 L37.5 34 Z" className="title-sail-jib" />
                    <polygon points="38,8 29,11 38,13.5" className="title-sail-flag" />
                    <path d="M16 37 L64 37 L57 44 L23 44 Z" className="title-sail-hull" />
                </svg>
            </div>

            <div className="title-water-glint" />

            <div className="title-waves">
                <div className="title-wave-layer title-wave-back">
                    <svg viewBox="0 0 1440 140" preserveAspectRatio="none">
                        <path
                            className="title-wave-fill-back"
                            d="M0 44 Q120 20 240 44 T480 44 T720 44 T960 44 T1200 44 T1440 44 L1440 140 L0 140 Z"
                        />
                        <path
                            className="title-wave-crest"
                            fill="none"
                            strokeWidth="2"
                            d="M0 44 Q120 20 240 44 T480 44 T720 44 T960 44 T1200 44 T1440 44"
                        />
                    </svg>
                </div>
                <div className="title-wave-layer title-wave-mid">
                    <svg viewBox="0 0 1440 140" preserveAspectRatio="none">
                        <path
                            className="title-wave-fill-mid"
                            d="M0 54 Q144 26 288 54 T576 54 T864 54 T1152 54 T1440 54 L1440 140 L0 140 Z"
                        />
                        <path
                            className="title-wave-crest"
                            fill="none"
                            strokeWidth="1.8"
                            d="M0 54 Q144 26 288 54 T576 54 T864 54 T1152 54 T1440 54"
                        />
                    </svg>
                </div>
                <div className="title-wave-layer title-wave-front">
                    <svg viewBox="0 0 1440 140" preserveAspectRatio="none">
                        <path
                            className="title-wave-fill-front"
                            d="M0 64 Q180 34 360 64 T720 64 T1080 64 T1440 64 L1440 140 L0 140 Z"
                        />
                    </svg>
                </div>
            </div>
        </div>
    );
}

function FloatingIslandCrest() {
    return (
        <div className="title-island-crest-wrap" aria-hidden="true">
            <div className="title-island-aura" />
            <svg className="title-island-crest" viewBox="0 0 240 116" fill="none">
                <defs>
                    <linearGradient id="titleIslandBrass" x1="0" y1="0" x2="1" y2="1">
                        <stop offset="0%" stopColor="#fce494" />
                        <stop offset="50%" stopColor="#d99d2e" />
                        <stop offset="100%" stopColor="#9c6614" />
                    </linearGradient>
                    <linearGradient id="titleIslandSea" x1="0" y1="0" x2="0" y2="1">
                        <stop offset="0%" stopColor="#2687a6" />
                        <stop offset="100%" stopColor="#0f4761" />
                    </linearGradient>
                    <linearGradient id="titleIslandShore" x1="0" y1="0" x2="0" y2="1">
                        <stop offset="0%" stopColor="#ecd092" />
                        <stop offset="100%" stopColor="#b88c49" />
                    </linearGradient>
                </defs>

                {/* Brass compass ring crest behind the miniature hex island */}
                <ellipse cx="120" cy="64" rx="102" ry="38" stroke="url(#titleIslandBrass)" strokeWidth="1.5" strokeDasharray="5 6" opacity="0.72" />
                <ellipse cx="120" cy="66" rx="88" ry="31" fill="url(#titleIslandSea)" stroke="url(#titleIslandBrass)" strokeWidth="2.2" />

                {/* 3D sandy island plinth */}
                <polygon
                    points="56,64 88,46 152,46 184,64 152,88 88,88"
                    fill="#8a622a"
                />
                <polygon
                    points="56,59 88,41 152,41 184,59 152,82 88,82"
                    fill="url(#titleIslandShore)"
                    stroke="#5a3b14"
                    strokeWidth="1.4"
                    strokeLinejoin="round"
                />

                {/* Top-left Forest Hex */}
                <polygon
                    points="88,42 108,32 128,42 128,58 108,68 88,58"
                    fill="#2f7d4e"
                    stroke="#ecd294"
                    strokeWidth="1.4"
                    strokeLinejoin="round"
                />
                {/* Tiny pines */}
                <polygon points="103,40 109,50 97,50" fill="#1b5333" />
                <polygon points="113,38 119,49 107,49" fill="#236640" />
                <polygon points="108,44 114,55 102,55" fill="#164228" />

                {/* Top-right Ore Mountain Hex */}
                <polygon
                    points="128,42 148,32 168,42 168,58 148,68 128,58"
                    fill="#67798e"
                    stroke="#ecd294"
                    strokeWidth="1.4"
                    strokeLinejoin="round"
                />
                {/* Mountain peak + snow cap */}
                <polygon points="148,26 161,52 135,52" fill="#4b5a6b" stroke="#2c3744" strokeWidth="1" strokeLinejoin="round" />
                <polygon points="148,26 154,37 148,35 142,37" fill="#f8fafc" />

                {/* Far-left Brick Hills Hex */}
                <polygon
                    points="62,56 82,46 102,56 102,70 82,80 62,70"
                    fill="#c8643a"
                    stroke="#ecd294"
                    strokeWidth="1.4"
                    strokeLinejoin="round"
                />
                <path d="M70 67 Q82 55 94 67" fill="#9c4220" opacity="0.55" />

                {/* Far-right Wool Pasture Hex */}
                <polygon
                    points="138,56 158,46 178,56 178,70 158,80 138,70"
                    fill="#79ab38"
                    stroke="#ecd294"
                    strokeWidth="1.4"
                    strokeLinejoin="round"
                />
                <circle cx="154" cy="62" r="3" fill="#ffffff" />
                <circle cx="163" cy="65" r="2.6" fill="#f8fafc" />

                {/* Center-front Golden Grain Hex */}
                <polygon
                    points="100,56 120,46 140,56 140,72 120,82 100,72"
                    fill="#e2b13c"
                    stroke="#fff0be"
                    strokeWidth="1.6"
                    strokeLinejoin="round"
                />

                {/* Golden road connecting settlement to harbor */}
                <path d="M120 62 L136 72 L152 72" stroke="#f5d477" strokeWidth="3" strokeLinecap="round" strokeLinejoin="round" />
                <path d="M120 62 L136 72 L152 72" stroke="#8a4b10" strokeWidth="1" strokeLinecap="round" strokeLinejoin="round" />

                {/* Hero miniature red-roofed settlement crest */}
                <g transform="translate(107, 42)">
                    <polygon points="13,2 25,12 25,24 1,24 1,12" fill="#c43b2e" stroke="#3b2012" strokeWidth="1.6" strokeLinejoin="round" />
                    <polygon points="13,2 25,12 13,12" fill="#e55a47" />
                    <rect x="10" y="16" width="6" height="8" rx="1" fill="#fde6aa" />
                </g>

                {/* Tiny harbor sail at bottom right */}
                <g transform="translate(168, 74)">
                    <path d="M8 2 L14 11 L8 11 Z" fill="#fff8e7" />
                    <path d="M3 12 L17 12 L14 15 L6 15 Z" fill="#5c3a1d" />
                </g>

                {/* Subtle brass sparkles */}
                <g className="title-island-sparkle" fill="#fff4c4">
                    <path d="M44 36 L46 41 L51 43 L46 45 L44 50 L42 45 L37 43 L42 41 Z" />
                </g>
                <g className="title-island-sparkle delay-2" fill="#fce08b">
                    <path d="M196 32 L197.8 36.2 L202 38 L197.8 39.8 L196 44 L194.2 39.8 L190 38 L194.2 36.2 Z" />
                </g>
            </svg>
        </div>
    );
}

function PasswordInput({ value, onChange, placeholder, autoComplete, required = true }) {
    const [show, setShow] = useState(false);
    return (
        <div className="password-wrap">
            <input
                className="parchment-input"
                type={show ? 'text' : 'password'}
                placeholder={placeholder}
                autoComplete={autoComplete}
                value={value}
                onChange={onChange}
                required={required}
            />
            <button
                type="button"
                className="pw-toggle"
                onClick={() => setShow((s) => !s)}
                aria-label={show ? 'Hide password' : 'Show password'}
                tabIndex={-1}
            >
                {show ? <EyeOffIcon size={17} /> : <EyeIcon size={17} />}
            </button>
        </div>
    );
}

export default function AuthView({
    onAuthenticated,
    onPlayAsGuest,
    initialMode = 'login',
    resolvedTheme,
    onToggleTheme
}) {
    const [mode, setMode] = useState(() => (initialMode === 'register' ? 'register' : 'login'));
    const [identifier, setIdentifier] = useState('');
    const [email, setEmail] = useState('');
    const [username, setUsername] = useState('');
    const [password, setPassword] = useState('');
    const [newPassword, setNewPassword] = useState('');
    const [confirmPassword, setConfirmPassword] = useState('');
    const [code, setCode] = useState('');
    const [msg, setMsg] = useState('');
    const [err, setErr] = useState('');
    const [busy, setBusy] = useState(false);
    const [guestBusy, setGuestBusy] = useState(false);
    const [localTheme, setLocalTheme] = useState(() => resolvedTheme || getResolvedTheme());

    useEffect(() => {
        if (initialMode === 'register' || initialMode === 'login') {
            setMode(initialMode);
            setErr('');
            setMsg('');
        }
    }, [initialMode]);

    useEffect(() => {
        if (resolvedTheme) {
            setLocalTheme(resolvedTheme);
            return undefined;
        }
        const sync = () => setLocalTheme(getResolvedTheme());
        window.addEventListener('hexsettlers-theme-change', sync);
        return () => window.removeEventListener('hexsettlers-theme-change', sync);
    }, [resolvedTheme]);

    const activeTheme = resolvedTheme || localTheme;
    const handleThemeClick = onToggleTheme || (() => setLocalTheme(toggleTheme()));
    const anyBusy = busy || guestBusy;

    function switchMode(next) {
        setErr('');
        setMsg('');
        setMode(next);
    }

    async function handleGuestClick() {
        if (!onPlayAsGuest || anyBusy) return;
        setErr('');
        setMsg('');
        setGuestBusy(true);
        try {
            await onPlayAsGuest();
        } catch (ex) {
            setErr(ex?.message || 'Unable to launch guest match. Please try again.');
            setGuestBusy(false);
        }
    }

    async function handleLogin(e) {
        e.preventDefault();
        setErr(''); setMsg(''); setBusy(true);
        try {
            const res = await apiFetch('/api/auth/login', {
                method: 'POST',
                body: JSON.stringify({ identifier, password })
            });
            onAuthenticated(res.user, res.token);
        } catch (ex) {
            setErr(ex.message || 'Invalid credentials.');
        } finally { setBusy(false); }
    }

    async function handleRegister(e) {
        e.preventDefault();
        setErr(''); setMsg(''); setBusy(true);
        try {
            const res = await apiFetch('/api/auth/register', {
                method: 'POST',
                body: JSON.stringify({ email, username, password })
            });
            setCode('');
            setMsg(res.message);
            setMode('verify');
        } catch (ex) {
            setErr(ex.message);
        } finally { setBusy(false); }
    }

    async function handleVerify(e) {
        e.preventDefault();
        setErr(''); setMsg(''); setBusy(true);
        try {
            const res = await apiFetch('/api/auth/verify', {
                method: 'POST',
                body: JSON.stringify({ email, code })
            });
            onAuthenticated(res.user, res.token);
        } catch (ex) {
            setErr(ex.message);
        } finally { setBusy(false); }
    }

    async function handleResendVerify() {
        setErr(''); setMsg(''); setBusy(true);
        try {
            const res = await apiFetch('/api/auth/resend', {
                method: 'POST',
                body: JSON.stringify({ email })
            });
            setMsg(res.message);
        } catch (ex) {
            setErr(ex.message);
        } finally { setBusy(false); }
    }

    async function handleForgot(e) {
        e.preventDefault();
        setErr(''); setMsg(''); setBusy(true);
        try {
            const res = await apiFetch('/api/auth/forgot-password', {
                method: 'POST',
                body: JSON.stringify({ identifier })
            });
            setCode('');
            setMsg(res.message);
            setMode('reset');
        } catch (ex) {
            setErr(ex.message);
        } finally { setBusy(false); }
    }

    async function handleResendReset() {
        setErr(''); setMsg(''); setBusy(true);
        try {
            const res = await apiFetch('/api/auth/forgot-password', {
                method: 'POST',
                body: JSON.stringify({ identifier })
            });
            setMsg(res.message);
        } catch (ex) {
            setErr(ex.message);
        } finally { setBusy(false); }
    }

    async function handleReset(e) {
        e.preventDefault();
        setErr(''); setMsg('');
        if (newPassword !== confirmPassword) {
            setErr('Passwords do not match.');
            return;
        }
        if (newPassword.length < 8) {
            setErr('New password must be at least 8 characters.');
            return;
        }
        setBusy(true);
        try {
            const res = await apiFetch('/api/auth/reset-password', {
                method: 'POST',
                body: JSON.stringify({ identifier, code, newPassword })
            });
            onAuthenticated(res.user, res.token);
        } catch (ex) {
            setErr(ex.message);
        } finally { setBusy(false); }
    }

    const showMainTabs = mode === 'login' || mode === 'register';

    return (
        <div className="auth-stage title-stage">
            <TitleVistaBackdrop />

            <button
                type="button"
                className="title-theme-btn"
                onClick={handleThemeClick}
                title={activeTheme === 'dark' ? 'Switch to sunlit day mode' : 'Switch to moonlit dark mode'}
                aria-label={activeTheme === 'dark' ? 'Switch to light mode' : 'Switch to dark mode'}
            >
                {activeTheme === 'dark' ? <SunIcon size={17} /> : <MoonIcon size={17} />}
            </button>

            <div className="title-stack">
                <FloatingIslandCrest />

                <div className="auth-card title-auth-card">
                    <div className="auth-hero">
                        <CrestLogo size={46} />
                        <div>
                            <h1 className="brand-wordmark">HexSettlers</h1>
                            <p className="auth-subtitle">Island Strategy • Online Tabletop</p>
                        </div>
                    </div>

                    <div className="auth-res-strip" aria-hidden="true">
                        {['Lumber', 'Brick', 'Wool', 'Grain', 'Ore'].map((r) => (
                            <span key={r} className="auth-res-dot"><ResourceIcon type={r} size={17} /></span>
                        ))}
                    </div>

                    {showMainTabs && (
                        <div className="auth-tabs" role="tablist">
                            <button
                                type="button"
                                role="tab"
                                aria-selected={mode === 'login'}
                                className={mode === 'login' ? 'active' : ''}
                                onClick={() => switchMode('login')}
                                disabled={anyBusy}
                            >
                                Sign In
                            </button>
                            <button
                                type="button"
                                role="tab"
                                aria-selected={mode === 'register'}
                                className={mode === 'register' ? 'active' : ''}
                                onClick={() => switchMode('register')}
                                disabled={anyBusy}
                            >
                                Create Account
                            </button>
                        </div>
                    )}

                    {mode === 'login' && (
                        <form className="form-stack" onSubmit={handleLogin}>
                            <label className="auth-field">
                                <span>Username or Email</span>
                                <input
                                    className="parchment-input"
                                    placeholder="explorer@island.com"
                                    autoComplete="username"
                                    value={identifier}
                                    onChange={(e) => setIdentifier(e.target.value)}
                                    required
                                />
                            </label>
                            <label className="auth-field">
                                <span className="auth-label-row">
                                    <span>Password</span>
                                    <button
                                        type="button"
                                        className="auth-link-btn"
                                        onClick={() => switchMode('forgot')}
                                    >
                                        Forgot password?
                                    </button>
                                </span>
                                <PasswordInput
                                    placeholder="Enter your password"
                                    autoComplete="current-password"
                                    value={password}
                                    onChange={(e) => setPassword(e.target.value)}
                                />
                            </label>
                            <button className="btn-amber full lg" disabled={anyBusy}>
                                {busy ? 'Signing In…' : 'Enter Harbor'}
                            </button>
                        </form>
                    )}

                    {mode === 'register' && (
                        <form className="form-stack" onSubmit={handleRegister}>
                            <label className="auth-field">
                                <span>Email Address</span>
                                <input
                                    className="parchment-input"
                                    type="email"
                                    placeholder="you@example.com"
                                    autoComplete="email"
                                    value={email}
                                    onChange={(e) => setEmail(e.target.value)}
                                    required
                                />
                            </label>
                            <label className="auth-field">
                                <span>Username</span>
                                <input
                                    className="parchment-input"
                                    placeholder="3–24 characters"
                                    autoComplete="username"
                                    value={username}
                                    onChange={(e) => setUsername(e.target.value)}
                                    required
                                />
                            </label>
                            <label className="auth-field">
                                <span>Password</span>
                                <PasswordInput
                                    placeholder="Minimum 8 characters"
                                    autoComplete="new-password"
                                    value={password}
                                    onChange={(e) => setPassword(e.target.value)}
                                />
                            </label>
                            <button className="btn-amber full lg" disabled={anyBusy}>
                                {busy ? 'Sending Code…' : 'Send 6-Digit Verification Code'}
                            </button>
                            <span className="muted-ink" style={{ textAlign: 'center', fontSize: '0.78rem' }}>
                                Your account is created only after email verification.
                            </span>
                        </form>
                    )}

                    {mode === 'verify' && (
                        <form className="form-stack" onSubmit={handleVerify}>
                            <div className="auth-step-heading">
                                <strong>Verify Your Email</strong>
                                <span className="muted-ink">
                                    Enter the 6-digit code sent to <strong>{email}</strong>.
                                </span>
                            </div>
                            <input
                                className="parchment-input otp-input"
                                placeholder="000000"
                                inputMode="numeric"
                                autoComplete="one-time-code"
                                maxLength={6}
                                value={code}
                                onChange={(e) => setCode(e.target.value.replace(/\D/g, '').slice(0, 6))}
                                required
                            />
                            <button className="btn-amber full lg" disabled={anyBusy || code.length < 6}>
                                {busy ? 'Verifying…' : 'Verify & Create Account'}
                            </button>
                            <div className="spread">
                                <button type="button" className="wood-btn sm" disabled={anyBusy} onClick={handleResendVerify}>Resend Code</button>
                                <button type="button" className="wood-btn sm" onClick={() => switchMode('register')}>Back</button>
                            </div>
                        </form>
                    )}

                    {mode === 'forgot' && (
                        <form className="form-stack" onSubmit={handleForgot}>
                            <div className="auth-step-heading">
                                <span className="auth-step-icon"><KeyIcon size={18} /></span>
                                <strong>Reset Your Password</strong>
                                <span className="muted-ink">
                                    Enter your account email or username and we&apos;ll send a 6-digit reset code.
                                </span>
                            </div>
                            <label className="auth-field">
                                <span>Email or Username</span>
                                <input
                                    className="parchment-input"
                                    placeholder="you@example.com or username"
                                    autoComplete="username"
                                    value={identifier}
                                    onChange={(e) => setIdentifier(e.target.value)}
                                    required
                                />
                            </label>
                            <button className="btn-amber full lg" disabled={anyBusy}>
                                {busy ? 'Sending Code…' : 'Send Reset Code'}
                            </button>
                            <button type="button" className="wood-btn full sm" onClick={() => switchMode('login')}>
                                Back to Sign In
                            </button>
                        </form>
                    )}

                    {mode === 'reset' && (
                        <form className="form-stack" onSubmit={handleReset}>
                            <div className="auth-step-heading">
                                <strong>Choose a New Password</strong>
                                <span className="muted-ink">
                                    Enter the 6-digit code sent for <strong>{identifier}</strong>.
                                </span>
                            </div>
                            <label className="auth-field">
                                <span>6-Digit Reset Code</span>
                                <input
                                    className="parchment-input otp-input"
                                    placeholder="000000"
                                    inputMode="numeric"
                                    autoComplete="one-time-code"
                                    maxLength={6}
                                    value={code}
                                    onChange={(e) => setCode(e.target.value.replace(/\D/g, '').slice(0, 6))}
                                    required
                                />
                            </label>
                            <label className="auth-field">
                                <span>New Password</span>
                                <PasswordInput
                                    placeholder="Minimum 8 characters"
                                    autoComplete="new-password"
                                    value={newPassword}
                                    onChange={(e) => setNewPassword(e.target.value)}
                                />
                            </label>
                            <label className="auth-field">
                                <span>Confirm New Password</span>
                                <PasswordInput
                                    placeholder="Re-enter new password"
                                    autoComplete="new-password"
                                    value={confirmPassword}
                                    onChange={(e) => setConfirmPassword(e.target.value)}
                                />
                            </label>
                            <button className="btn-amber full lg" disabled={anyBusy || code.length < 6}>
                                {busy ? 'Updating…' : 'Update Password & Sign In'}
                            </button>
                            <div className="spread">
                                <button type="button" className="wood-btn sm" disabled={anyBusy} onClick={handleResendReset}>Resend Code</button>
                                <button type="button" className="wood-btn sm" onClick={() => switchMode('login')}>Back to Sign In</button>
                            </div>
                        </form>
                    )}

                    {showMainTabs && onPlayAsGuest && (
                        <div className="title-guest-section">
                            <div className="title-guest-divider">
                                <span>or jump straight in</span>
                            </div>
                            <button
                                type="button"
                                className="title-guest-btn"
                                disabled={anyBusy}
                                onClick={handleGuestClick}
                            >
                                <span className="title-guest-btn-icon" aria-hidden="true">
                                    <DiceIcon size={18} />
                                </span>
                                <span>{guestBusy ? 'Launching Solo Match…' : 'Play as Guest vs Bots'}</span>
                            </button>
                            <p className="title-guest-caption">
                                Try a full match instantly — no signup required
                            </p>
                        </div>
                    )}

                    {err && <div className="banner-err" role="alert">{err}</div>}
                    {msg && <div className="banner-ok" role="status">{msg}</div>}
                </div>
            </div>
        </div>
    );
}
