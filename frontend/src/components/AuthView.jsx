import React, { useState } from 'react';
import { apiFetch } from '../api.js';
import { CrestLogo, ResourceIcon } from './Icons.jsx';

function DecorativeMiniBoard() {
    return (
        <svg className="auth-ocean-art" viewBox="-260 -200 520 400" preserveAspectRatio="xMidYMid slice" aria-hidden="true">
            <g opacity="0.14" stroke="#d9f4fb" fill="none">
                <circle cx="0" cy="0" r="190" strokeDasharray="10 12" />
                <circle cx="0" cy="0" r="245" />
            </g>
            {/* Subtle decorative distant hex islands */}
            <g transform="translate(-175, -95) rotate(-8)" opacity="0.22">
                <polygon points="0,-38 33,-19 33,19 0,38 -33,19 -33,-19" fill="#3c8d55" stroke="#ebd4a2" strokeWidth="4" />
                <polygon points="33,-19 66,-38 99,-19 99,19 66,38 33,19" fill="#f6d260" stroke="#ebd4a2" strokeWidth="4" />
                <polygon points="0,38 33,19 66,38 66,76 33,95 0,76" fill="#da7647" stroke="#ebd4a2" strokeWidth="4" />
            </g>
            <g transform="translate(135, 65) rotate(12)" opacity="0.2">
                <polygon points="0,-36 31,-18 31,18 0,36 -31,18 -31,-18" fill="#94a3b8" stroke="#ebd4a2" strokeWidth="4" />
                <polygon points="31,18 62,0 93,18 93,54 62,72 31,54" fill="#a9d35b" stroke="#ebd4a2" strokeWidth="4" />
            </g>
            {/* Gentle wave arcs */}
            <g stroke="#bae6fd" strokeWidth="2" fill="none" strokeLinecap="round" opacity="0.22">
                <path d="M-210,120 Q-190,110 -170,120 T-130,120" />
                <path d="M120,-130 Q140,-140 160,-130 T200,-130" />
                <path d="M-120,160 Q-100,152 -80,160 T-40,160" />
                <path d="M150,155 Q170,145 190,155 T230,155" />
            </g>
        </svg>
    );
}

export default function AuthView({ onAuthenticated }) {
    const [mode, setMode] = useState('login'); // login | register | verify
    const [identifier, setIdentifier] = useState('');
    const [email, setEmail] = useState('');
    const [username, setUsername] = useState('');
    const [password, setPassword] = useState('');
    const [code, setCode] = useState('');
    const [msg, setMsg] = useState('');
    const [err, setErr] = useState('');
    const [busy, setBusy] = useState(false);

    async function handleLogin(e) {
        e.preventDefault();
        setErr(''); setMsg(''); setBusy(true);
        try {
            const res = await apiFetch('/api/auth/login', {
                method: 'POST',
                body: JSON.stringify({ identifier, password })
            });
            onAuthenticated(res.user);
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
            onAuthenticated(res.user);
        } catch (ex) {
            setErr(ex.message);
        } finally { setBusy(false); }
    }

    async function handleResend() {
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

    return (
        <div className="auth-stage">
            <DecorativeMiniBoard />
            <div className="auth-card">
                <div className="auth-hero">
                    <CrestLogo size={54} />
                    <div>
                        <h1 className="brand-wordmark">HexSettlers</h1>
                        <p className="auth-subtitle">2D Island Strategy • Online Tabletop</p>
                    </div>
                </div>

                <div className="auth-res-strip" aria-hidden="true">
                    {['Lumber', 'Brick', 'Wool', 'Grain', 'Ore'].map((r) => (
                        <span key={r} className="auth-res-dot"><ResourceIcon type={r} size={20} /></span>
                    ))}
                </div>

                {mode !== 'verify' && (
                    <div className="auth-tabs">
                        <button type="button" className={mode === 'login' ? 'active' : ''} onClick={() => { setMode('login'); setErr(''); setMsg(''); }}>Log In</button>
                        <button type="button" className={mode === 'register' ? 'active' : ''} onClick={() => { setMode('register'); setErr(''); setMsg(''); }}>Create Account</button>
                    </div>
                )}

                {mode === 'login' && (
                    <form className="form-stack" onSubmit={handleLogin}>
                        <label className="auth-field">
                            <span>Username or Email</span>
                            <input className="parchment-input" placeholder="explorer@island.local" value={identifier} onChange={(e) => setIdentifier(e.target.value)} required />
                        </label>
                        <label className="auth-field">
                            <span>Password</span>
                            <input className="parchment-input" type="password" placeholder="••••••••" value={password} onChange={(e) => setPassword(e.target.value)} required />
                        </label>
                        <button className="btn-amber full lg" disabled={busy}>Enter Harbor</button>
                    </form>
                )}

                {mode === 'register' && (
                    <form className="form-stack" onSubmit={handleRegister}>
                        <label className="auth-field">
                            <span>Email Address</span>
                            <input className="parchment-input" type="email" placeholder="you@example.com" value={email} onChange={(e) => setEmail(e.target.value)} required />
                        </label>
                        <label className="auth-field">
                            <span>Username</span>
                            <input className="parchment-input" placeholder="3–24 characters" value={username} onChange={(e) => setUsername(e.target.value)} required />
                        </label>
                        <label className="auth-field">
                            <span>Password</span>
                            <input className="parchment-input" type="password" placeholder="Minimum 8 characters" value={password} onChange={(e) => setPassword(e.target.value)} required />
                        </label>
                        <button className="btn-amber full lg" disabled={busy}>Send 6-Digit Verification Code</button>
                        <span className="muted-ink" style={{ textAlign: 'center', fontSize: '0.8rem' }}>
                            Your account is created only after verifying the code.
                        </span>
                    </form>
                )}

                {mode === 'verify' && (
                    <form className="form-stack" onSubmit={handleVerify}>
                        <p className="muted-ink" style={{ margin: 0, textAlign: 'center' }}>
                            Enter the 6-digit code sent to <strong>{email}</strong>.
                        </p>
                        <input
                            className="parchment-input otp-input"
                            placeholder="000000"
                            maxLength={6}
                            value={code}
                            onChange={(e) => setCode(e.target.value)}
                            required
                        />
                        <button className="btn-amber full lg" disabled={busy}>Verify & Create Account</button>
                        <div className="spread">
                            <button type="button" className="wood-btn sm" disabled={busy} onClick={handleResend}>Resend Code</button>
                            <button type="button" className="wood-btn sm" onClick={() => setMode('register')}>Back</button>
                        </div>
                    </form>
                )}

                {err && <div className="banner-err">{err}</div>}
                {msg && <div className="banner-ok">{msg}</div>}
            </div>
        </div>
    );
}
