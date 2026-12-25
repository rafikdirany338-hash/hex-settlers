import React, { useState, useEffect } from 'react';
import { apiFetch } from '../api.js';
import { getThemeMode, setThemeMode } from '../theme.js';
import {
    CrownIcon,
    PieceIcon,
    CopyIcon,
    CheckIcon,
    UsersIcon,
    KeyIcon,
    EyeIcon,
    EyeOffIcon,
    LinkIcon,
    ShieldIcon,
    PathIcon,
    SwordIcon,
    SunIcon,
    MoonIcon
} from './Icons.jsx';

function botTierLabel(diff) {
    if (diff === 'Easy') return 'Rookie';
    if (diff === 'Medium') return 'Intermediate';
    if (diff === 'Hard') return 'Expert';
    return diff;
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

export default function LobbyView({
    user, hub, lobby, publicLobbies, queueStatus, friendsData, refreshFriends, onAccountUpdated
}) {
    const [maxPlayers, setMaxPlayers] = useState(4);
    const [isPrivate, setIsPrivate] = useState(false);
    const [roomName, setRoomName] = useState('');
    const [botDiff, setBotDiff] = useState('Medium');
    const [friendInput, setFriendInput] = useState('');
    const [friendMsg, setFriendMsg] = useState('');
    const [mobileTab, setMobileTab] = useState('play'); // play | friends | profile | account
    const [desktopTab, setDesktopTab] = useState('hall'); // hall | profile | account
    const [copiedCode, setCopiedCode] = useState(false);
    const [copiedLink, setCopiedLink] = useState(false);

    // Career Profile & Match History
    const [profile, setProfile] = useState(null);
    const [profileLoaded, setProfileLoaded] = useState(false);

    // Appearance mode
    const [themeMode, setThemeModeState] = useState(() => getThemeMode());
    useEffect(() => {
        const sync = () => setThemeModeState(getThemeMode());
        window.addEventListener('hexsettlers-theme-change', sync);
        return () => window.removeEventListener('hexsettlers-theme-change', sync);
    }, []);

    // Account: Change Username state
    const [newUsername, setNewUsername] = useState(user.username || '');
    const [usernameBusy, setUsernameBusy] = useState(false);
    const [usernameErr, setUsernameErr] = useState('');
    const [usernameMsg, setUsernameMsg] = useState('');

    // Account: Change Password state (new password entered twice + email OTP)
    const [pwdStep, setPwdStep] = useState('form'); // form | verify
    const [newPassword, setNewPassword] = useState('');
    const [confirmPassword, setConfirmPassword] = useState('');
    const [pwdCode, setPwdCode] = useState('');
    const [pwdBusy, setPwdBusy] = useState(false);
    const [pwdErr, setPwdErr] = useState('');
    const [pwdMsg, setPwdMsg] = useState('');

    useEffect(() => {
        if (desktopTab === 'profile' || mobileTab === 'profile') {
            apiFetch('/api/profile')
                .then((data) => {
                    if (data && typeof data === 'object') setProfile(data);
                })
                .catch(() => {})
                .finally(() => setProfileLoaded(true));
        }
    }, [desktopTab, mobileTab]);

    async function addFriend(e) {
        e.preventDefault();
        setFriendMsg('');
        try {
            const res = await apiFetch('/api/friends/request', {
                method: 'POST',
                body: JSON.stringify({ identifier: friendInput })
            });
            setFriendInput('');
            setFriendMsg(res.message);
            refreshFriends();
        } catch (ex) {
            setFriendMsg(ex.message);
        }
    }

    async function acceptFriend(id) {
        await apiFetch(`/api/friends/${id}/accept`, { method: 'POST' });
        refreshFriends();
    }

    async function removeFriend(id) {
        await apiFetch(`/api/friends/${id}`, { method: 'DELETE' });
        refreshFriends();
    }

    function copyRoomCode() {
        if (!lobby?.lobbyId) return;
        navigator.clipboard?.writeText(lobby.lobbyId).catch(() => {});
        setCopiedCode(true);
        setTimeout(() => setCopiedCode(false), 1800);
    }

    function copyInviteLink() {
        if (!lobby?.lobbyId) return;
        const url = `${window.location.origin}/?join=${lobby.lobbyId}`;
        navigator.clipboard?.writeText(url).catch(() => {});
        setCopiedLink(true);
        setTimeout(() => setCopiedLink(false), 1800);
    }

    async function handleSaveUsername(e) {
        e.preventDefault();
        setUsernameErr('');
        setUsernameMsg('');
        const cleaned = newUsername.trim();
        if (cleaned.length < 3 || cleaned.length > 24) {
            setUsernameErr('Username must be between 3 and 24 characters.');
            return;
        }
        setUsernameBusy(true);
        try {
            const res = await apiFetch('/api/auth/change-username', {
                method: 'POST',
                body: JSON.stringify({ newUsername: cleaned })
            });
            setNewUsername(res.user.username);
            setUsernameMsg(res.message || 'Username updated successfully.');
            onAccountUpdated?.(res.user, res.token, true);
        } catch (ex) {
            setUsernameErr(ex.message);
        } finally {
            setUsernameBusy(false);
        }
    }

    async function handleRequestPasswordCode(e) {
        if (e) e.preventDefault();
        setPwdErr('');
        setPwdMsg('');
        if (newPassword.length < 8) {
            setPwdErr('New password must be at least 8 characters.');
            return;
        }
        if (newPassword !== confirmPassword) {
            setPwdErr('Passwords do not match.');
            return;
        }
        setPwdBusy(true);
        try {
            const res = await apiFetch('/api/auth/change-password/request', {
                method: 'POST'
            });
            setPwdCode('');
            setPwdStep('verify');
            setPwdMsg(res.message || '6-digit verification code sent to your email.');
        } catch (ex) {
            setPwdErr(ex.message);
        } finally {
            setPwdBusy(false);
        }
    }

    async function handleConfirmPasswordChange(e) {
        e.preventDefault();
        setPwdErr('');
        setPwdMsg('');
        if (pwdCode.trim().length < 6) {
            setPwdErr('Enter the full 6-digit verification code.');
            return;
        }
        setPwdBusy(true);
        try {
            const res = await apiFetch('/api/auth/change-password/confirm', {
                method: 'POST',
                body: JSON.stringify({
                    code: pwdCode.trim(),
                    newPassword,
                    confirmPassword
                })
            });
            setNewPassword('');
            setConfirmPassword('');
            setPwdCode('');
            setPwdStep('form');
            setPwdMsg(res.message || 'Password updated successfully.');
            onAccountUpdated?.(res.user, res.token, true);
        } catch (ex) {
            setPwdErr(ex.message);
        } finally {
            setPwdBusy(false);
        }
    }

    const incomingCount = friendsData.incoming.length;

    const stats = profile?.stats || {
        wins: user.wins ?? 0,
        gamesPlayed: user.gamesPlayed ?? 0,
        currentWinStreak: 0,
        bestWinStreak: 0,
        totalVpEarned: 0,
        totalSettlementsBuilt: 0,
        totalCitiesBuilt: 0,
        totalRoadsBuilt: 0,
        totalKnightsPlayed: 0,
        longestRoadAwards: 0,
        largestArmyAwards: 0,
        memberSinceUtc: null
    };
    const recentMatches = Array.isArray(profile?.recentMatches) ? profile.recentMatches : [];
    const friendsRanking = Array.isArray(profile?.friendsRanking) ? profile.friendsRanking : [];
    const userInitial = (user.username || '?').trim().charAt(0).toUpperCase();
    const memberSinceLabel = stats.memberSinceUtc
        ? new Date(stats.memberSinceUtc).toLocaleDateString(undefined, { month: 'short', year: 'numeric' })
        : null;

    const profilePanel = (
        <div className="profile-stack">
            <section className="parchment-panel profile-hero-card">
                <div className="profile-hero-top">
                    <div className="profile-identity">
                        <div className="profile-avatar" aria-hidden="true">{userInitial}</div>
                        <div className="profile-identity-text">
                            <h2 className="panel-heading">{user.username}</h2>
                            <span className="muted-ink">
                                {memberSinceLabel ? `Settler since ${memberSinceLabel}` : 'Island Settler'}
                            </span>
                        </div>
                    </div>
                    <div className="profile-headline-pills">
                        <span className="profile-pill"><strong>{stats.wins}</strong> Wins</span>
                        <span className="profile-pill"><strong>{stats.gamesPlayed}</strong> Matches</span>
                        <span className={`profile-pill ${stats.currentWinStreak >= 2 ? 'streak-hot' : ''}`}>
                            <strong>{stats.currentWinStreak}</strong> Streak
                        </span>
                        <span className="profile-pill">Best <strong>{stats.bestWinStreak}</strong></span>
                    </div>
                </div>

                <div className="career-stats-grid" aria-label="Career Totals">
                    <div className="career-stat-tile">
                        <span className="career-stat-icon"><ShieldIcon size={18} fill="#f3c64f" /></span>
                        <strong className="career-stat-val">{stats.totalVpEarned}</strong>
                        <span className="career-stat-lbl">Total VP</span>
                    </div>
                    <div className="career-stat-tile">
                        <span className="career-stat-icon"><PieceIcon type="city" color="#c98316" size={18} /></span>
                        <strong className="career-stat-val">{stats.totalCitiesBuilt}</strong>
                        <span className="career-stat-lbl">Cities</span>
                    </div>
                    <div className="career-stat-tile">
                        <span className="career-stat-icon"><PieceIcon type="settlement" color="#2e9e63" size={18} /></span>
                        <strong className="career-stat-val">{stats.totalSettlementsBuilt}</strong>
                        <span className="career-stat-lbl">Settlements</span>
                    </div>
                    <div className="career-stat-tile">
                        <span className="career-stat-icon"><PieceIcon type="road" color="#b83227" size={18} /></span>
                        <strong className="career-stat-val">{stats.totalRoadsBuilt}</strong>
                        <span className="career-stat-lbl">Roads Built</span>
                    </div>
                    <div className="career-stat-tile">
                        <span className="career-stat-icon"><PathIcon size={17} /></span>
                        <strong className="career-stat-val">{stats.longestRoadAwards}</strong>
                        <span className="career-stat-lbl">Longest Road</span>
                    </div>
                    <div className="career-stat-tile">
                        <span className="career-stat-icon"><SwordIcon size={17} /></span>
                        <strong className="career-stat-val">{stats.largestArmyAwards}</strong>
                        <span className="career-stat-lbl">Largest Force</span>
                        <span className="career-stat-sub">{stats.totalKnightsPlayed} knights</span>
                    </div>
                </div>
            </section>

            <div className="lobby-account-grid">
                <section className="parchment-panel">
                    <div className="panel-header-bar compact">
                        <h2 className="panel-heading sm">Match History</h2>
                        <span className="muted-ink">
                            {recentMatches.length > 0 ? `Last ${recentMatches.length} matches` : 'Personal log'}
                        </span>
                    </div>
                    {!profileLoaded ? (
                        <div className="lobby-empty-line">Loading your chronicle…</div>
                    ) : recentMatches.length === 0 ? (
                        <div className="lobby-empty-line">
                            Finish a match to start recording your island chronicle.
                        </div>
                    ) : (
                        <div className="match-history-list">
                            {recentMatches.map((m) => (
                                <div key={m.id} className={`match-history-row ${m.won ? 'won' : 'lost'}`}>
                                    <div className="match-row-top">
                                        <div className="match-row-left">
                                            <span className={`result-pill ${m.won ? 'won' : 'lost'}`}>
                                                {m.won ? 'Victory' : 'Defeat'}
                                            </span>
                                            <span className="match-placement">#{m.placement}</span>
                                            <strong className="match-vp">{m.victoryPoints} VP</strong>
                                        </div>
                                        <span className="muted-ink match-date">
                                            {new Date(m.finishedAtUtc).toLocaleDateString()}
                                        </span>
                                    </div>
                                    <div className="match-row-sub">
                                        {!m.won && <span>Won by <strong>{m.winnerName}</strong> • </span>}
                                        <span>{m.playerCount}P • {m.turnCount} turns</span>
                                    </div>
                                    <div className="match-chips">
                                        <span className="match-chip">{m.citiesBuilt} Cities</span>
                                        <span className="match-chip">{m.settlementsBuilt} Settle</span>
                                        <span className="match-chip">{m.roadsBuilt} Roads</span>
                                        {m.hadLongestRoad && (
                                            <span className="match-chip award">Longest Road</span>
                                        )}
                                        {m.hadLargestArmy && (
                                            <span className="match-chip award">Largest Force</span>
                                        )}
                                    </div>
                                </div>
                            ))}
                        </div>
                    )}
                </section>

                <section className="parchment-panel">
                    <div className="panel-header-bar compact">
                        <h2 className="panel-heading sm">Friends Circle</h2>
                        <span className="muted-ink">You &amp; your friends</span>
                    </div>
                    {!profileLoaded ? (
                        <div className="lobby-empty-line">Loading friends circle…</div>
                    ) : (
                        <>
                            <div className="rank-list">
                                {friendsRanking.map((p, idx) => (
                                    <div key={p.id} className={`rank-row ${p.isMe ? 'is-me' : ''}`}>
                                        <span className="rank-left">
                                            <span className="rank-pos">#{idx + 1}</span>
                                            <strong>{p.username}</strong>
                                            {p.isMe && <span className="you-tag">You</span>}
                                        </span>
                                        <span className="rank-stats">
                                            <strong>{p.wins}W</strong>
                                            <span className="muted-ink">{p.gamesPlayed}G</span>
                                            {p.bestWinStreak >= 2 && (
                                                <span className="match-chip award">Best {p.bestWinStreak}</span>
                                            )}
                                        </span>
                                    </div>
                                ))}
                            </div>
                            {friendsRanking.length <= 1 && (
                                <div className="lobby-empty-line" style={{ marginTop: '0.5rem' }}>
                                    Add friends to compare your island records.
                                </div>
                            )}
                        </>
                    )}
                </section>
            </div>
        </div>
    );

    const accountPanel = (
        <div className="lobby-account-grid">
            <section className="parchment-panel">
                <div className="panel-header-bar compact">
                    <div>
                        <h2 className="panel-heading sm">Change Username</h2>
                        <span className="muted-ink">Updates immediately — no email code required.</span>
                    </div>
                </div>
                <form className="form-stack" onSubmit={handleSaveUsername}>
                    <div className="account-current-row">
                        <span className="field-label">Current Username</span>
                        <strong>{user.username}</strong>
                    </div>
                    <label className="auth-field">
                        <span>New Username</span>
                        <input
                            className="parchment-input"
                            placeholder="3–24 characters"
                            autoComplete="username"
                            value={newUsername}
                            onChange={(e) => setNewUsername(e.target.value)}
                            maxLength={24}
                            required
                        />
                    </label>
                    <button type="submit" className="btn-amber full" disabled={usernameBusy || newUsername.trim() === user.username}>
                        {usernameBusy ? 'Saving…' : 'Save Username'}
                    </button>
                    {usernameErr && <div className="banner-err" role="alert">{usernameErr}</div>}
                    {usernameMsg && <div className="banner-ok" role="status">{usernameMsg}</div>}
                </form>
            </section>

            <section className="parchment-panel">
                <div className="panel-header-bar compact">
                    <div>
                        <h2 className="panel-heading sm">Change Password</h2>
                        <span className="muted-ink">Enter your new password twice and confirm via email.</span>
                    </div>
                </div>

                {pwdStep === 'form' ? (
                    <form className="form-stack" onSubmit={handleRequestPasswordCode}>
                        <div className="account-current-row">
                            <span className="field-label">Verification Email</span>
                            <strong>{user.email}</strong>
                        </div>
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
                        <button type="submit" className="btn-amber full" disabled={pwdBusy}>
                            <KeyIcon size={15} />
                            <span>{pwdBusy ? 'Sending Code…' : 'Send Verification Code'}</span>
                        </button>
                    </form>
                ) : (
                    <form className="form-stack" onSubmit={handleConfirmPasswordChange}>
                        <p className="muted-ink" style={{ margin: 0, textAlign: 'center' }}>
                            Enter the 6-digit code sent to <strong>{user.email}</strong>.
                        </p>
                        <input
                            className="parchment-input otp-input"
                            placeholder="000000"
                            inputMode="numeric"
                            autoComplete="one-time-code"
                            maxLength={6}
                            value={pwdCode}
                            onChange={(e) => setPwdCode(e.target.value.replace(/\D/g, '').slice(0, 6))}
                            required
                        />
                        <button type="submit" className="btn-amber full" disabled={pwdBusy || pwdCode.length < 6}>
                            {pwdBusy ? 'Updating…' : 'Confirm Password Change'}
                        </button>
                        <div className="spread">
                            <button type="button" className="wood-btn sm" disabled={pwdBusy} onClick={() => handleRequestPasswordCode(null)}>
                                Resend Code
                            </button>
                            <button type="button" className="wood-btn sm" disabled={pwdBusy} onClick={() => { setPwdStep('form'); setPwdErr(''); setPwdMsg(''); }}>
                                Back
                            </button>
                        </div>
                    </form>
                )}

                {pwdErr && <div className="banner-err" role="alert">{pwdErr}</div>}
                {pwdMsg && <div className="banner-ok" role="status">{pwdMsg}</div>}
            </section>

            <section className="parchment-panel account-appearance-card">
                <div className="panel-header-bar compact">
                    <div>
                        <h2 className="panel-heading sm">Appearance</h2>
                        <span className="muted-ink">Match your device theme or pick Light or Dark mode.</span>
                    </div>
                </div>
                <div className="theme-segmented" role="radiogroup" aria-label="Color theme">
                    {[
                        { id: 'system', label: 'System' },
                        { id: 'light', label: 'Light', icon: <SunIcon size={14} /> },
                        { id: 'dark', label: 'Dark', icon: <MoonIcon size={14} /> }
                    ].map((opt) => (
                        <button
                            key={opt.id}
                            type="button"
                            role="radio"
                            aria-checked={themeMode === opt.id}
                            className={`theme-seg-btn ${themeMode === opt.id ? 'active' : ''}`}
                            onClick={() => setThemeMode(opt.id)}
                        >
                            {opt.icon}
                            <span>{opt.label}</span>
                        </button>
                    ))}
                </div>
            </section>
        </div>
    );

    return (
        <div className="lobby-stage">
            {/* Clean Desktop Top Switcher */}
            <div className="lobby-desktop-tabs" role="tablist" aria-label="Harbor sections">
                <button
                    type="button"
                    role="tab"
                    aria-selected={desktopTab === 'hall'}
                    className={desktopTab === 'hall' ? 'active' : ''}
                    onClick={() => setDesktopTab('hall')}
                >
                    <PieceIcon type="settlement" color={desktopTab === 'hall' ? '#f2cf70' : '#94a3b8'} size={15} />
                    <span>Play</span>
                </button>
                <button
                    type="button"
                    role="tab"
                    aria-selected={desktopTab === 'profile'}
                    className={desktopTab === 'profile' ? 'active' : ''}
                    onClick={() => setDesktopTab('profile')}
                >
                    <ShieldIcon size={15} fill={desktopTab === 'profile' ? '#f2cf70' : '#94a3b8'} />
                    <span>Profile</span>
                </button>
                <button
                    type="button"
                    role="tab"
                    aria-selected={desktopTab === 'account'}
                    className={desktopTab === 'account' ? 'active' : ''}
                    onClick={() => { setDesktopTab('account'); setNewUsername(user.username || ''); }}
                >
                    <KeyIcon size={15} />
                    <span>Account</span>
                </button>
            </div>

            {/* Clean Mobile 4-Way Segmented Bar */}
            <div className="lobby-mobile-tabs four" role="tablist" aria-label="Lobby sections">
                <button
                    type="button"
                    role="tab"
                    aria-selected={mobileTab === 'play'}
                    className={mobileTab === 'play' ? 'active' : ''}
                    onClick={() => setMobileTab('play')}
                >
                    <span>Play</span>
                </button>
                <button
                    type="button"
                    role="tab"
                    aria-selected={mobileTab === 'friends'}
                    className={mobileTab === 'friends' ? 'active' : ''}
                    onClick={() => setMobileTab('friends')}
                >
                    <span>Friends</span>
                    {incomingCount > 0 && <span className="tab-count-badge">{incomingCount}</span>}
                </button>
                <button
                    type="button"
                    role="tab"
                    aria-selected={mobileTab === 'profile'}
                    className={mobileTab === 'profile' ? 'active' : ''}
                    onClick={() => setMobileTab('profile')}
                >
                    <span>Profile</span>
                </button>
                <button
                    type="button"
                    role="tab"
                    aria-selected={mobileTab === 'account'}
                    className={mobileTab === 'account' ? 'active' : ''}
                    onClick={() => { setMobileTab('account'); setNewUsername(user.username || ''); }}
                >
                    <span>Account</span>
                </button>
            </div>

            {desktopTab === 'profile' && <div className="lobby-desktop-account">{profilePanel}</div>}
            {desktopTab === 'account' && <div className="lobby-desktop-account">{accountPanel}</div>}
            {mobileTab === 'profile' && <div className="lobby-mobile-account">{profilePanel}</div>}
            {mobileTab === 'account' && <div className="lobby-mobile-account">{accountPanel}</div>}

            <div className={`lobby-container desktop-tab-${desktopTab} mobile-tab-${mobileTab}`}>
                {/* Main Play Panel (calm, divider-separated, zero box clutter) */}
                <section className="parchment-panel lobby-play-col">
                    <div className="lobby-calm-header">
                        <h2 className="panel-heading">Play</h2>
                        <span className="lobby-stat-line">
                            {user.wins} Wins • {user.gamesPlayed} Games
                        </span>
                    </div>

                    {lobby ? (
                        <div className="active-room-card">
                            <div className="spread">
                                <div className="room-meta-col">
                                    <h3 className="room-title">{lobby.name}</h3>
                                    <div className="room-code-row">
                                        <span className="muted-ink">
                                            {lobby.isPrivate ? 'Private' : 'Public'} • {lobby.slots.length}/{lobby.maxPlayers} seated
                                        </span>
                                        <button type="button" className="code-copy-pill" onClick={copyRoomCode} title="Copy room code">
                                            <span>{lobby.lobbyId}</span>
                                            {copiedCode ? <CheckIcon size={12} /> : <CopyIcon size={12} />}
                                        </button>
                                        <button type="button" className="code-copy-pill" onClick={copyInviteLink} title="Copy shareable invite link">
                                            {copiedLink ? <CheckIcon size={12} /> : <LinkIcon size={12} />}
                                            <span>{copiedLink ? 'Copied Link' : 'Invite Link'}</span>
                                        </button>
                                    </div>
                                </div>
                            </div>

                            <div className="seat-grid">
                                {Array.from({ length: lobby.maxPlayers }).map((_, idx) => {
                                    const s = lobby.slots[idx];
                                    const seatColors = ['#c94030', '#2b6cb0', '#d68910', '#2d7a4f'];
                                    return s ? (
                                        <div key={idx} className="seat-plaque filled">
                                            <span className="row" style={{ flexWrap: 'nowrap' }}>
                                                <PieceIcon type="settlement" color={seatColors[idx % seatColors.length]} size={20} />
                                                <div>
                                                    <strong className="seat-name">
                                                        {s.name} {idx === 0 && <CrownIcon size={13} />}
                                                    </strong>
                                                    <div className="seat-role">
                                                        {s.isBot ? `${botTierLabel(s.botDifficulty)} AI` : idx === 0 ? 'Host' : 'Player'}
                                                    </div>
                                                </div>
                                            </span>
                                            {lobby.hostUserId === user.id && idx > 0 && (
                                                <button type="button" className="wood-btn sm" onClick={() => hub.invoke('RemoveSlot', lobby.lobbyId, idx)}>Remove</button>
                                            )}
                                        </div>
                                    ) : (
                                        <div key={idx} className="seat-plaque empty">
                                            <span>Open Seat #{idx + 1}</span>
                                        </div>
                                    );
                                })}
                            </div>

                            {lobby.hostUserId === user.id && lobby.slots.length < lobby.maxPlayers && (
                                <div className="bot-add-bar">
                                    <select className="parchment-select" value={botDiff} onChange={(e) => setBotDiff(e.target.value)}>
                                        <option value="Easy">Rookie Bot</option>
                                        <option value="Medium">Intermediate Bot</option>
                                        <option value="Hard">Expert Bot</option>
                                    </select>
                                    <button type="button" className="wood-btn" onClick={() => hub.invoke('AddBot', lobby.lobbyId, botDiff)}>
                                        + Add Bot
                                    </button>
                                </div>
                            )}

                            <div className="spread" style={{ marginTop: '0.25rem' }}>
                                <button type="button" className="btn-ruby" onClick={() => hub.invoke('LeaveLobby', lobby.lobbyId)}>Leave</button>
                                {lobby.hostUserId === user.id && (
                                    <button
                                        type="button"
                                        className="btn-amber lg"
                                        disabled={lobby.slots.length < 2}
                                        onClick={() => hub.invoke('StartLobby', lobby.lobbyId)}
                                    >
                                        Start Match
                                    </button>
                                )}
                            </div>
                        </div>
                    ) : (
                        <>
                            {/* Section 1: Quick Match */}
                            <div className="lobby-section">
                                <div className="section-title">Quick Match</div>
                                {queueStatus.inQueue ? (
                                    <div className="queue-banner">
                                        <span className="queue-spinner" />
                                        <div style={{ flex: 1 }}>
                                            <strong>Finding {queueStatus.playerCount}P match…</strong>
                                            <div className="muted-ink">{queueStatus.queueSize}/{queueStatus.playerCount} ready</div>
                                        </div>
                                        <button type="button" className="btn-ruby sm" onClick={() => hub.invoke('LeaveMatchmaking')}>Cancel</button>
                                    </div>
                                ) : (
                                    <div className="mode-card-grid">
                                        {[
                                            { n: 2, title: '2P Duel', desc: 'Fast head-to-head' },
                                            { n: 3, title: '3P Classic', desc: 'Balanced table' },
                                            { n: 4, title: '4P Classic', desc: 'Full island match' }
                                        ].map(({ n, title, desc }) => (
                                            <button key={n} type="button" className="mode-tile" onClick={() => hub.invoke('JoinMatchmaking', n)}>
                                                <div className="mode-tile-top">
                                                    <span className="mode-badge">{n}P</span>
                                                    <PieceIcon type={n === 4 ? 'city' : 'settlement'} color={n === 2 ? '#b44c27' : n === 3 ? '#2d6a4f' : '#c98a12'} size={20} />
                                                </div>
                                                <strong>{title}</strong>
                                                <span>{desc}</span>
                                            </button>
                                        ))}
                                    </div>
                                )}
                            </div>

                            {/* Section 2: Host Custom Table */}
                            <div className="lobby-section">
                                <div className="section-title">Custom Table</div>
                                <div className="create-table-row">
                                    <input
                                        className="parchment-input"
                                        placeholder="Table name (optional)"
                                        value={roomName}
                                        onChange={(e) => setRoomName(e.target.value)}
                                        style={{ flex: 1, minWidth: 150 }}
                                    />
                                    <select className="parchment-select" value={maxPlayers} onChange={(e) => setMaxPlayers(Number(e.target.value))}>
                                        <option value={2}>2P</option>
                                        <option value={3}>3P</option>
                                        <option value={4}>4P</option>
                                    </select>
                                    <label className="check-pill">
                                        <input type="checkbox" checked={isPrivate} onChange={(e) => setIsPrivate(e.target.checked)} />
                                        <span>Private</span>
                                    </label>
                                    <button type="button" className="btn-amber" onClick={() => hub.invoke('CreateLobby', maxPlayers, isPrivate, roomName || null)}>
                                        Create
                                    </button>
                                </div>
                            </div>

                            {/* Section 3: Open Tables */}
                            <div className="lobby-section">
                                <div className="spread">
                                    <div className="section-title">Open Tables</div>
                                    {publicLobbies.length > 0 && <span className="muted-ink">{publicLobbies.length} live</span>}
                                </div>
                                {publicLobbies.length === 0 ? (
                                    <div className="lobby-empty-line">No open public tables right now.</div>
                                ) : (
                                    <div className="drawer-stack">
                                        {publicLobbies.map((l) => (
                                            <div key={l.lobbyId} className="table-row">
                                                <div>
                                                    <strong>{l.name}</strong>
                                                    <div className="muted-ink">{l.slots.length}/{l.maxPlayers} seated</div>
                                                </div>
                                                <button type="button" className="btn-emerald sm" onClick={() => hub.invoke('JoinLobby', l.lobbyId)}>Join</button>
                                            </div>
                                        ))}
                                    </div>
                                )}
                            </div>
                        </>
                    )}
                </section>

                {/* Calm Friends Sidebar */}
                <aside className="parchment-panel lobby-friends-col">
                    <div className="lobby-calm-header">
                        <h3 className="panel-heading sm">Friends</h3>
                        <span className="lobby-stat-line">{friendsData.friends.length}</span>
                    </div>

                    <form className="row" onSubmit={addFriend} style={{ flexWrap: 'nowrap', gap: '0.4rem' }}>
                        <input
                            className="parchment-input"
                            placeholder="Username or email"
                            value={friendInput}
                            onChange={(e) => setFriendInput(e.target.value)}
                            style={{ flex: 1, minWidth: 0 }}
                            required
                        />
                        <button className="btn-amber sm">Add</button>
                    </form>
                    {friendMsg && <div className="muted-ink">{friendMsg}</div>}

                    {friendsData.incoming.length > 0 && (
                        <div className="lobby-section">
                            <div className="section-title">Requests ({friendsData.incoming.length})</div>
                            {friendsData.incoming.map((f) => (
                                <div key={f.friendshipId} className="table-row">
                                    <strong>{f.username}</strong>
                                    <div className="row" style={{ gap: '0.35rem' }}>
                                        <button type="button" className="btn-emerald sm" onClick={() => acceptFriend(f.friendshipId)}>Accept</button>
                                        <button type="button" className="wood-btn sm" onClick={() => removeFriend(f.friendshipId)}>Decline</button>
                                    </div>
                                </div>
                            ))}
                        </div>
                    )}

                    <div className="drawer-stack">
                        {friendsData.friends.length === 0 ? (
                            <div className="lobby-empty-line">Add friends to invite them to your table.</div>
                        ) : (
                            friendsData.friends.map((f) => (
                                <div key={f.friendshipId} className="table-row">
                                    <span className="row" style={{ gap: '0.45rem' }}>
                                        <span className={`online-gem ${f.online ? 'on' : 'off'}`} />
                                        <strong>{f.username}</strong>
                                    </span>
                                    <div className="row" style={{ gap: '0.35rem' }}>
                                        {lobby && f.online && (
                                            <button type="button" className="btn-amber sm" onClick={() => hub.invoke('InviteFriend', lobby.lobbyId, f.userId)}>Invite</button>
                                        )}
                                        <button type="button" className="wood-btn sm" onClick={() => removeFriend(f.friendshipId)}>Remove</button>
                                    </div>
                                </div>
                            ))
                        )}
                    </div>

                    {friendsData.outgoing.length > 0 && (
                        <div className="lobby-section">
                            <div className="section-title">Sent</div>
                            {friendsData.outgoing.map((f) => (
                                <div key={f.friendshipId} className="table-row">
                                    <span className="muted-ink">{f.username}</span>
                                    <button type="button" className="wood-btn sm" onClick={() => removeFriend(f.friendshipId)}>Cancel</button>
                                </div>
                            ))}
                        </div>
                    )}
                </aside>
            </div>
        </div>
    );
}
