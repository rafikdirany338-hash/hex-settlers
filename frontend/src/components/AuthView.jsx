import React, { useState } from 'react';
import { apiFetch } from '../api.js';
import { CrestLogo, ResourceIcon, EyeIcon, EyeOffIcon, KeyIcon } from './Icons.jsx';

function DecorativeMiniBoard() {
    return (
        <svg className="auth-ocean-art" viewBox="-320 -240 640 480" preserveAspectRatio="xMidYMid slice" aria-hidden="true">
            <g opacity="0.12" stroke="#d8ecff" fill="none">
                <circle cx="0" cy="0" r="195" strokeDasharray="8 12" />
                <circle cx="0" cy="0" r="270" strokeWidth="0.8" />
                <circle cx="0" cy="0" r="345" strokeDasharray="3 10" opacity="0.5" />
            </g>
            <g transform="translate(-235, -120) rotate(-10)" opacity="0.16">
                <polygon points="0,-42 36,-21 36,21 0,42 -36,21 -36,-21" fill="#3c8d55" stroke="#e4c686" strokeWidth="2.5" />
                <polygon points="36,-21 72,-42 108,-21 108,21 72,42 36,21" fill="#e5b842" stroke="#e4c686" strokeWidth="2.5" />
                <polygon points="0,42 36,21 72,42 72,84 36,105 0,84" fill="#c96236" stroke="#e4c686" strokeWidth="2.5" />
            </g>
            <g transform="translate(170, 75) rotate(11)" opacity="0.15">
                <polygon points="0,-38 33,-19 33,19 0,38 -33,19 -33,-19" fill="#64748b" stroke="#e4c686" strokeWidth="2.5" />
                <polygon points="33,19 66,0 99,19 99,57 66,76 33,57" fill="#7cb342" stroke="#e4c686" strokeWidth="2.5" />
            </g>
            <g stroke="#9ad5ea" strokeWidth="1.5" fill="none" strokeLinecap="round" opacity="0.16">
                <path d="M-240,145 Q-220,137 -200,145 T-160,145" />
                <path d="M150,-150 Q170,-158 190,-150 T230,-150" />
                <path d="M-125,185 Q-105,178 -85,185 T-45,185" />
                <path d="M180,175 Q200,167 220,175 T260,175" />
            </g>
        </svg>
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

export default function AuthView({ onAuthenticated }) {
    const [mode, setMode] = useState('login'); // login | register | verify | forgot | reset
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

    function switchMode(next) {
        setErr('');
        setMsg('');
        setMode(next);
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
        <div className="auth-stage">
            <DecorativeMiniBoard />
            <div className="auth-card">
                <div className="auth-hero">
                    <CrestLogo size={50} />
                    <div>
                        <h1 className="brand-wordmark">HexSettlers</h1>
                        <p className="auth-subtitle">Island Strategy • Online Tabletop</p>
                    </div>
                </div>

                <div className="auth-res-strip" aria-hidden="true">
                    {['Lumber', 'Brick', 'Wool', 'Grain', 'Ore'].map((r) => (
                        <span key={r} className="auth-res-dot"><ResourceIcon type={r} size={18} /></span>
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
                        >
                            Sign In
                        </button>
                        <button
                            type="button"
                            role="tab"
                            aria-selected={mode === 'register'}
                            className={mode === 'register' ? 'active' : ''}
                            onClick={() => switchMode('register')}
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
                        <button className="btn-amber full lg" disabled={busy}>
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
                        <button className="btn-amber full lg" disabled={busy}>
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
                        <button className="btn-amber full lg" disabled={busy || code.length < 6}>
                            {busy ? 'Verifying…' : 'Verify & Create Account'}
                        </button>
                        <div className="spread">
                            <button type="button" className="wood-btn sm" disabled={busy} onClick={handleResendVerify}>Resend Code</button>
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
                        <button className="btn-amber full lg" disabled={busy}>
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
                        <button className="btn-amber full lg" disabled={busy || code.length < 6}>
                            {busy ? 'Updating…' : 'Update Password & Sign In'}
                        </button>
                        <div className="spread">
                            <button type="button" className="wood-btn sm" disabled={busy} onClick={handleResendReset}>Resend Code</button>
                            <button type="button" className="wood-btn sm" onClick={() => switchMode('login')}>Back to Sign In</button>
                        </div>
                    </form>
                )}

                {err && <div className="banner-err" role="alert">{err}</div>}
                {msg && <div className="banner-ok" role="status">{msg}</div>}
            </div>
        </div>
    );
}
