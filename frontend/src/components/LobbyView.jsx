import React, { useState, useEffect } from 'react';
import { apiFetch } from '../api.js';
import { isMuted, toggleMute, isAmbienceOn, toggleAmbience } from '../sound.js';
import { BOARD_THEMES, getBoardTheme, setBoardTheme } from '../boardTheme.js';
import SettlerAvatar, { SettlerPortrait } from './SettlerAvatar.jsx';
import {
    CHARACTERS,
    FIGURINE_FINISHES,
    FIGURINE_CLOAKS,
    FIGURINE_HATS,
    FIGURINE_PROPS,
    FIGURINE_TONES,
    FIGURINE_HAIR_COLORS,
    DEFAULT_SPEC,
    parseAvatarSpec,
    serializeAvatarSpec,
    normalizeAvatarId,
    getBaseAvatarId,
    randomizeAvatarSpec
} from '../avatarSpec.js';
import './hub-fx.css';
import {
    CrestLogo,
    CrownIcon,
    PieceIcon,
    ResourceIcon,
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
    MoonIcon,
    VolumeOnIcon,
    VolumeOffIcon,
    LogOutIcon,
    BookIcon,
    UserPlusIcon,
    DiceIcon,
    ArrowLeftIcon,
    TrophyIcon
} from './Icons.jsx';

const HUB_STARS = [
    { left: 6, top: 10, size: 2, duration: 4.2, delay: -1.1, bright: false },
    { left: 12, top: 24, size: 2.8, duration: 5.4, delay: -2.8, bright: true },
    { left: 17, top: 14, size: 1.8, duration: 3.8, delay: -0.4, bright: false },
    { left: 22, top: 34, size: 2.2, duration: 4.9, delay: -3.2, bright: false },
    { left: 27, top: 8, size: 2, duration: 5.1, delay: -1.7, bright: false },
    { left: 31, top: 22, size: 1.8, duration: 3.6, delay: -2.1, bright: false },
    { left: 36, top: 13, size: 3, duration: 5.8, delay: -0.8, bright: true },
    { left: 41, top: 29, size: 1.8, duration: 4.4, delay: -3.5, bright: false },
    { left: 46, top: 9, size: 2, duration: 4.7, delay: -1.9, bright: false },
    { left: 52, top: 18, size: 2.2, duration: 5.2, delay: -2.6, bright: false },
    { left: 57, top: 7, size: 1.8, duration: 3.9, delay: -0.5, bright: false },
    { left: 62, top: 26, size: 2.8, duration: 5.6, delay: -3.1, bright: true },
    { left: 67, top: 12, size: 2, duration: 4.1, delay: -1.4, bright: false },
    { left: 73, top: 21, size: 1.8, duration: 4.8, delay: -2.3, bright: false },
    { left: 78, top: 9, size: 2.4, duration: 5.3, delay: -0.9, bright: false },
    { left: 83, top: 31, size: 2, duration: 4.3, delay: -3.7, bright: false },
    { left: 88, top: 15, size: 3, duration: 6.1, delay: -1.8, bright: true },
    { left: 93, top: 25, size: 1.8, duration: 3.7, delay: -2.9, bright: false },
    { left: 9, top: 41, size: 1.8, duration: 4.6, delay: -0.6, bright: false },
    { left: 24, top: 46, size: 2, duration: 5.0, delay: -2.4, bright: false },
    { left: 39, top: 40, size: 1.8, duration: 4.0, delay: -1.2, bright: false },
    { left: 55, top: 36, size: 2, duration: 4.5, delay: -3.0, bright: false },
    { left: 71, top: 42, size: 2.2, duration: 5.5, delay: -1.5, bright: false },
    { left: 85, top: 45, size: 1.8, duration: 4.1, delay: -2.0, bright: false }
];

function botTierLabel(diff) {
    if (diff === 'Easy' || diff === 0) return 'Rookie';
    if (diff === 'Medium' || diff === 1) return 'Intermediate';
    if (diff === 'Hard' || diff === 2) return 'Expert';
    return diff;
}

function MusicNoteIcon({ size = 14 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.1" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <path d="M9 18V5l12-2v13" />
            <circle cx="6" cy="18" r="3" />
            <circle cx="18" cy="16" r="3" />
        </svg>
    );
}

function MedalEmblem({ kind, earned }) {
    const accent = earned ? '#f2cf70' : '#94a3b8';
    switch (kind) {
        case 'trophy':
            return <TrophyIcon size={18} />;
        case 'crown':
            return <CrownIcon size={18} />;
        case 'road':
            return <PathIcon size={18} />;
        case 'sword':
            return <SwordIcon size={18} />;
        case 'city':
            return <PieceIcon type="city" color={earned ? '#d98a18' : '#7a8798'} size={18} />;
        case 'highway':
            return <PieceIcon type="road" color={earned ? '#c95628' : '#7a8798'} size={18} />;
        case 'flame':
            return (
                <svg width={18} height={18} viewBox="0 0 24 24" fill="none" aria-hidden="true">
                    <path
                        d="M12.3 2.5c.8 3.1-1.3 4.9-2.2 6.4-.8 1.3-.8 2.8.2 3.8.5-1.1 1.6-1.9 2.5-2.8 1.9 1.6 3.7 3.7 3.7 6.3a4.7 4.7 0 0 1-9.4 0c0-3.2 2.4-6.3 5.2-13.7Z"
                        fill={earned ? '#f59e0b' : 'none'}
                        stroke={earned ? '#78350f' : 'currentColor'}
                        strokeWidth="1.8"
                        strokeLinejoin="round"
                    />
                </svg>
            );
        default:
            return (
                <svg width={18} height={18} viewBox="0 0 24 24" fill="none" aria-hidden="true">
                    <circle cx="12" cy="12" r="8.5" stroke={earned ? '#78480a' : 'currentColor'} strokeWidth="1.7" fill={earned ? 'rgba(242, 207, 112, 0.25)' : 'none'} />
                    <polygon points="12,6 14.2,10.5 19,12 14.2,13.5 12,18 9.8,13.5 5,12 9.8,10.5" fill={accent} stroke={earned ? '#5c3406' : 'currentColor'} strokeWidth="1.2" strokeLinejoin="round" />
                </svg>
            );
    }
}

function GuestCtaBanner({ title, body, onCreateAccount }) {
    return (
        <div className="guest-cta-banner">
            <div className="guest-cta-copy">
                <strong>{title}</strong>
                <p>{body}</p>
            </div>
            {onCreateAccount && (
                <button type="button" className="btn-amber full" onClick={onCreateAccount}>
                    Create Account
                </button>
            )}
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

export default function LobbyView({
    user,
    hub,
    lobby,
    publicLobbies,
    queueStatus,
    friendsData,
    refreshFriends,
    onAccountUpdated,
    onCreateAccount,
    onLogout,
    resolvedTheme,
    onToggleTheme,
    invite,
    onAcceptInvite,
    onDismissInvite
}) {
    const isGuest = Boolean(user?.isGuest);
    const [screen, setScreen] = useState('hub'); // 'hub' | 'play'
    const [activeModal, setActiveModal] = useState(null); // null | 'profile' | 'friends' | 'tables' | 'rules' | 'account' | 'addSlot' | 'character'

    const [maxPlayers, setMaxPlayers] = useState(4);
    const [isPrivate, setIsPrivate] = useState(false);
    const [roomName, setRoomName] = useState('');
    const [joinCode, setJoinCode] = useState('');
    const [friendInput, setFriendInput] = useState('');
    const [friendMsg, setFriendMsg] = useState('');
    const [copiedCode, setCopiedCode] = useState(false);
    const [copiedLink, setCopiedLink] = useState(false);
    const [muted, setMutedState] = useState(() => isMuted());
    const [ambienceOn, setAmbienceState] = useState(() => isAmbienceOn());
    const [boardTheme, setBoardThemeState] = useState(() => getBoardTheme());

    useEffect(() => {
        const syncAmbience = () => setAmbienceState(isAmbienceOn());
        const syncBoard = () => setBoardThemeState(getBoardTheme());
        window.addEventListener('hexsettlers-ambience-change', syncAmbience);
        window.addEventListener('hexsettlers-board-theme-change', syncBoard);
        return () => {
            window.removeEventListener('hexsettlers-ambience-change', syncAmbience);
            window.removeEventListener('hexsettlers-board-theme-change', syncBoard);
        };
    }, []);

    // Career Profile & Match History
    const [profile, setProfile] = useState(null);
    const [profileLoaded, setProfileLoaded] = useState(false);

    // Character selection (persisted locally and synced with server)
    const [selectedAvatar, setSelectedAvatar] = useState(() => {
        try {
            const saved = window.localStorage.getItem('hexsettlers_avatar');
            if (saved) return normalizeAvatarId(saved);
        } catch { /* ignore */ }
        return 'captain';
    });
    const [workshopSpec, setWorkshopSpec] = useState(() => parseAvatarSpec('captain', 0));
    useEffect(() => {
        if (hub && !lobby) {
            hub.invoke('SelectAvatar', selectedAvatar).catch(() => {});
        }
    }, [hub]);

    function openFigurineWorkshop() {
        const myIdx = Math.max(0, slots.findIndex((s) => s.userId === user.id));
        const currentId = slots[myIdx]?.avatarId || selectedAvatar;
        setWorkshopSpec(parseAvatarSpec(currentId, myIdx));
        setActiveModal('character');
    }

    function handleSaveFigurine(spec) {
        const serialized = serializeAvatarSpec(spec);
        setSelectedAvatar(serialized);
        try { window.localStorage.setItem('hexsettlers_avatar', serialized); } catch { /* ignore */ }
        hub.invoke('SelectAvatar', serialized).catch(() => {});
        setActiveModal(null);
    }

    // Account: Change Username state
    const [newUsername, setNewUsername] = useState(user.username || '');
    const [usernameBusy, setUsernameBusy] = useState(false);
    const [usernameErr, setUsernameErr] = useState('');
    const [usernameMsg, setUsernameMsg] = useState('');

    // Account: Change Password state
    const [pwdStep, setPwdStep] = useState('form'); // form | verify
    const [newPassword, setNewPassword] = useState('');
    const [confirmPassword, setConfirmPassword] = useState('');
    const [pwdCode, setPwdCode] = useState('');
    const [pwdBusy, setPwdBusy] = useState(false);
    const [pwdErr, setPwdErr] = useState('');
    const [pwdMsg, setPwdMsg] = useState('');

    // Sync table settings form with active lobby when host
    useEffect(() => {
        if (lobby) {
            setMaxPlayers(lobby.maxPlayers);
            setIsPrivate(Boolean(lobby.isPrivate));
            setRoomName(lobby.name || '');
        }
    }, [lobby?.lobbyId, lobby?.maxPlayers, lobby?.isPrivate, lobby?.name]);

    useEffect(() => {
        if (activeModal === 'profile') {
            apiFetch('/api/profile')
                .then((data) => {
                    if (data && typeof data === 'object') setProfile(data);
                })
                .catch(() => {})
                .finally(() => setProfileLoaded(true));
        }
    }, [activeModal]);

    useEffect(() => {
        if (activeModal === 'account') {
            setNewUsername(user.username || '');
        }
    }, [activeModal, user.username]);

    const isHost = !lobby || lobby.hostUserId === user.id;
    const slots = lobby ? lobby.slots : [{ userId: user.id, name: user.username, isBot: false, botDifficulty: 'Medium' }];
    const pendingInvites = lobby?.pendingInvites || [];
    const maxPartySlots = lobby ? lobby.maxPlayers : 4;
    const incomingCount = friendsData.incoming.length;
    const onlineFriendsCount = friendsData.friends.filter((f) => f.online).length;

    // Build 4-slot party lineup (members + pending invites + open empty slots)
    const lineup = [];
    for (let i = 0; i < slots.length; i++) {
        lineup.push({ kind: 'member', key: `m-${slots[i].userId ?? `bot-${i}`}`, slotIndex: i, slot: slots[i] });
    }
    for (let i = 0; i < pendingInvites.length && lineup.length < maxPartySlots; i++) {
        lineup.push({ kind: 'pending', key: `p-${pendingInvites[i].userId}`, pending: pendingInvites[i] });
    }
    while (lineup.length < maxPartySlots) {
        lineup.push({ kind: 'empty', key: `e-${lineup.length}` });
    }

    // Reorder formation so seat 0 (Party Leader / You) sits prominently near center
    const displayLineup = lineup.length === 4
        ? [lineup[1], lineup[0], lineup[2], lineup[3]]
        : lineup.length === 3
            ? [lineup[1], lineup[0], lineup[2]]
            : lineup;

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

    function copyCode() {
        if (!lobby) return;
        navigator.clipboard?.writeText(lobby.lobbyId).catch(() => {});
        setCopiedCode(true);
        setTimeout(() => setCopiedCode(false), 1800);
    }

    function copyInviteLink() {
        if (!lobby) return;
        const url = `${window.location.origin}${window.location.pathname}?join=${encodeURIComponent(lobby.lobbyId)}`;
        navigator.clipboard?.writeText(url).catch(() => {});
        setCopiedLink(true);
        setTimeout(() => setCopiedLink(false), 1800);
    }

    function handleInviteFriend(friendUserId) {
        hub.invoke('EnsurePartyAndInvite', friendUserId).catch(() => {});
    }

    function handleAddBot(difficulty) {
        if (lobby) {
            hub.invoke('AddBot', lobby.lobbyId, difficulty).catch(() => {});
        } else {
            hub.invoke('EnsurePartyAndAddBot', difficulty).catch(() => {});
        }
    }

    function handleTableSubmit(e) {
        e.preventDefault();
        if (lobby && isHost) {
            hub.invoke('UpdateLobbySettings', lobby.lobbyId, maxPlayers, isPrivate, roomName.trim() || null).catch(() => {});
        } else {
            hub.invoke('CreateLobby', maxPlayers, isPrivate, roomName.trim() || null).catch(() => {});
        }
    }

    function handleJoinByCode(e) {
        e.preventDefault();
        const code = joinCode.trim();
        if (!code) return;
        hub.invoke('JoinLobby', code).catch(() => {});
        setJoinCode('');
        setActiveModal(null);
    }

    async function handleSaveUsername(e) {
        e.preventDefault();
        setUsernameErr('');
        setUsernameMsg('');
        const trimmed = newUsername.trim();
        if (trimmed.length < 3 || trimmed.length > 24) {
            setUsernameErr('Username must be between 3 and 24 characters.');
            return;
        }
        setUsernameBusy(true);
        try {
            const res = await apiFetch('/api/auth/change-username', {
                method: 'POST',
                body: JSON.stringify({ newUsername: trimmed })
            });
            setNewUsername(res.user.username);
            setUsernameMsg(res.message || 'Username updated.');
            onAccountUpdated?.(res.user, res.token, true);
        } catch (ex) {
            setUsernameErr(ex.message);
        } finally {
            setUsernameBusy(false);
        }
    }

    async function handleRequestPasswordCode(e) {
        e?.preventDefault();
        setPwdErr('');
        setPwdMsg('');
        if (newPassword.length < 8 || newPassword.length > 128) {
            setPwdErr('New password must be between 8 and 128 characters.');
            return;
        }
        if (newPassword !== confirmPassword) {
            setPwdErr('Passwords do not match.');
            return;
        }
        setPwdBusy(true);
        try {
            const res = await apiFetch('/api/auth/change-password/request', { method: 'POST' });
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
                body: JSON.stringify({ code: pwdCode.trim(), newPassword, confirmPassword })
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
    const userInitial = (user.username || '?').trim().charAt(0).toUpperCase();
    const memberSinceLabel = stats.memberSinceUtc
        ? new Date(stats.memberSinceUtc).toLocaleDateString(undefined, { month: 'short', year: 'numeric' })
        : null;

    const careerMedals = [
        { id: 'first-victory', name: 'First Victory', desc: 'Win your first match', icon: 'trophy', current: stats.wins ?? 0, target: 1 },
        { id: 'veteran-settler', name: 'Veteran Settler', desc: 'Play 5 matches', icon: 'compass', current: stats.gamesPlayed ?? 0, target: 5 },
        { id: 'island-champion', name: 'Island Champion', desc: 'Claim 5 victories', icon: 'crown', current: stats.wins ?? 0, target: 5 },
        { id: 'hot-streak', name: 'Hot Streak', desc: 'Reach a 3-game win streak', icon: 'flame', current: stats.bestWinStreak ?? 0, target: 3 },
        { id: 'road-baron', name: 'Road Baron', desc: 'Earn the Longest Road award', icon: 'road', current: stats.longestRoadAwards ?? 0, target: 1 },
        { id: 'iron-marshal', name: 'Iron Marshal', desc: 'Earn the Largest Force award', icon: 'sword', current: stats.largestArmyAwards ?? 0, target: 1 },
        { id: 'master-architect', name: 'Master Architect', desc: 'Build 10 Cities', icon: 'city', current: stats.totalCitiesBuilt ?? 0, target: 10 },
        { id: 'highway-builder', name: 'Highway Builder', desc: 'Build 50 Roads', icon: 'highway', current: stats.totalRoadsBuilt ?? 0, target: 50 }
    ].map((m) => ({ ...m, earned: m.current >= m.target }));
    const earnedMedalsCount = careerMedals.filter((m) => m.earned).length;

    const alreadySeatedIds = new Set(slots.filter((s) => s.userId != null).map((s) => s.userId));
    const pendingIds = new Set(pendingInvites.map((p) => p.userId));

    return (
        <div className={`party-hub ${screen === 'play' ? 'is-play-screen' : ''}`}>
            {/* Scenic full-bleed island & ocean vista */}
            <div className="hub-backdrop" aria-hidden="true">
                <div className="hub-stars">
                    {HUB_STARS.map((st, idx) => (
                        <span
                            key={idx}
                            className={`hub-star ${st.bright ? 'is-bright' : ''}`}
                            style={{
                                left: `${st.left}%`,
                                top: `${st.top}%`,
                                '--star-size': `${st.size}px`,
                                '--twinkle-dur': `${st.duration}s`,
                                '--twinkle-delay': `${st.delay}s`
                            }}
                        />
                    ))}
                </div>
                <div className="hub-sun" />
                <div className="hub-clouds">
                    <svg className="hub-cloud hub-cloud-1" viewBox="0 0 220 68" fill="none">
                        <path d="M18 54 C6 54 2 44 10 37 C14 33 21 32 27 33 C31 19 46 11 63 14 C74 4 95 2 110 11 C124 6 144 10 153 23 C166 21 180 28 184 39 C197 39 208 45 206 54 Z" />
                    </svg>
                    <svg className="hub-cloud hub-cloud-2" viewBox="0 0 180 56" fill="none">
                        <path d="M14 45 C5 45 3 37 10 31 C16 26 24 27 30 28 C36 16 52 10 68 15 C81 6 102 8 113 19 C126 17 141 23 146 33 C158 33 168 38 166 45 Z" />
                    </svg>
                    <svg className="hub-cloud hub-cloud-3" viewBox="0 0 240 70" fill="none">
                        <path d="M22 56 C9 56 5 46 14 39 C20 34 29 34 36 35 C42 20 60 12 78 16 C92 5 117 4 134 15 C149 10 170 15 179 28 C194 26 209 33 214 43 C226 43 234 49 231 56 Z" />
                    </svg>
                    <svg className="hub-cloud hub-cloud-4" viewBox="0 0 160 50" fill="none">
                        <path d="M12 40 C4 40 2 33 9 28 C15 24 23 25 28 26 C35 15 50 10 64 15 C76 8 95 10 104 20 C116 19 128 25 132 32 C143 32 150 35 148 40 Z" />
                    </svg>
                </div>
                <div className="hub-water-shimmer" />
                <div className="hub-sailboat-track">
                    <svg className="hub-sailboat-svg" viewBox="0 0 96 74" fill="none">
                        <ellipse className="hub-sail-wake" cx="48" cy="64" rx="30" ry="3" />
                        <path className="hub-sail-flag" d="M47 10 L58 12.5 L47 15 Z" />
                        <rect className="hub-sail-mast" x="45.5" y="10" width="2.4" height="41" rx="1" />
                        <path className="hub-sail-main" d="M45.5 15 C35 24 27 36 25 46 C33 45 40 45.5 45.5 46.5 Z" />
                        <path className="hub-sail-jib" d="M48 18 C61 26 72 36 78 47 C68 46.5 58 46.5 48 47.5 Z" />
                        <path className="hub-sail-hull" d="M17 48 L27 48 L29 51 L78 51 L83 47 L80 54 C75 60 68 62 59 62 L32 62 C23 62 18 57 17 48 Z" />
                        <circle className="hub-sail-lantern" cx="23.5" cy="51.2" r="1.7" />
                    </svg>
                </div>
                <svg className="hub-horizon-svg" viewBox="0 0 1440 420" preserveAspectRatio="none">
                    <path d="M0,255 Q220,165 430,240 T900,235 T1440,210 L1440,420 L0,420 Z" className="hub-hill-far" />
                    <path d="M0,295 Q300,215 620,285 T1220,260 L1440,280 L1440,420 L0,420 Z" className="hub-hill-mid" />
                    <path d="M0,330 Q400,285 720,318 T1440,305 L1440,420 L0,420 Z" className="hub-ground" />
                    <path d="M440,420 L620,312 L820,312 L1000,420 Z" className="hub-road" />
                </svg>
            </div>

            {/* Incoming party invite toast */}
            {invite && (
                <div className="hub-invite-toast" role="alert">
                    <div className="hub-invite-text">
                        <strong>{invite.fromUsername}</strong> invited you to <strong>{invite.lobbyName}</strong> ({invite.maxPlayers}P)
                    </div>
                    <div className="hub-invite-btns">
                        <button type="button" className="btn-amber sm" onClick={onAcceptInvite}>Join Party</button>
                        <button type="button" className="wood-btn sm" onClick={onDismissInvite}>Dismiss</button>
                    </div>
                </div>
            )}

            {/* Top HUD Chrome */}
            <header className="hub-topbar">
                {screen === 'hub' ? (
                    <button
                        type="button"
                        className="hub-profile-btn"
                        onClick={() => setActiveModal('profile')}
                        title="Open Career Profile & Match History"
                    >
                        <span className="hub-profile-hex">
                            <span className="hub-profile-initial">{userInitial}</span>
                            <span className="hub-profile-tag">Profile</span>
                        </span>
                        <span className="hub-profile-meta">
                            <span className="hub-profile-name-row">
                                <strong>{user.username}</strong>
                                {isGuest && <span className="guest-pill">Guest</span>}
                            </span>
                            <span className="hub-profile-wins">{user.wins} Wins • {user.gamesPlayed} Games</span>
                        </span>
                    </button>
                ) : (
                    <button type="button" className="wood-btn sm" onClick={() => setScreen('hub')}>
                        <ArrowLeftIcon size={15} />
                        <span>Back to Party</span>
                    </button>
                )}

                <div className="hub-brand-center">
                    <CrestLogo size={28} />
                    <span className="brand-wordmark sm">HexSettlers</span>
                </div>

                <div className="hub-topbar-right">
                    <button
                        type="button"
                        className="wood-btn sm icon-only-btn"
                        onClick={onToggleTheme}
                        title={resolvedTheme === 'dark' ? 'Switch to light mode' : 'Switch to dark mode'}
                        aria-label={resolvedTheme === 'dark' ? 'Switch to light mode' : 'Switch to dark mode'}
                    >
                        {resolvedTheme === 'dark' ? <SunIcon size={14} /> : <MoonIcon size={14} />}
                    </button>
                    <button
                        type="button"
                        className="wood-btn sm icon-only-btn"
                        onClick={() => setMutedState(toggleMute())}
                        title={muted ? 'Unmute sound effects' : 'Mute sound effects'}
                        aria-label={muted ? 'Unmute sound effects' : 'Mute sound effects'}
                    >
                        {muted ? <VolumeOffIcon size={14} /> : <VolumeOnIcon size={14} />}
                    </button>
                    <button
                        type="button"
                        className={`wood-btn sm icon-only-btn ${ambienceOn && !muted ? 'ambience-active' : ''}`}
                        onClick={() => setAmbienceState(toggleAmbience())}
                        title={ambienceOn ? 'Turn off Harbor Ambience' : 'Turn on Harbor Ambience (ocean waves & harp)'}
                        aria-label={ambienceOn ? 'Turn off Harbor Ambience' : 'Turn on Harbor Ambience'}
                        aria-pressed={ambienceOn}
                    >
                        <MusicNoteIcon size={14} />
                    </button>
                    <button type="button" className="wood-btn sm" onClick={onLogout} title="Log Out">
                        <LogOutIcon size={14} />
                        <span className="hide-xs">Log Out</span>
                    </button>
                </div>
            </header>

            {screen === 'hub' ? (
                <>
                    {/* Left & Right Floating Icon Rails (desktop) */}
                    <nav className="hub-rail hub-rail-left" aria-label="Social">
                        <button type="button" className="hub-rail-btn" onClick={() => setActiveModal('friends')}>
                            <UsersIcon size={20} />
                            <span>Friends</span>
                            {incomingCount > 0 && <span className="hub-badge">{incomingCount}</span>}
                            {incomingCount === 0 && onlineFriendsCount > 0 && (
                                <span className="hub-badge online">{onlineFriendsCount}</span>
                            )}
                        </button>
                        <button type="button" className="hub-rail-btn" onClick={() => setActiveModal('tables')}>
                            <PieceIcon type="settlement" color="#f2cf70" size={20} />
                            <span>Tables</span>
                            {publicLobbies.length > 0 && <span className="hub-badge subtle">{publicLobbies.length}</span>}
                        </button>
                    </nav>

                    <nav className="hub-rail hub-rail-right" aria-label="Info and settings">
                        <button type="button" className="hub-rail-btn" onClick={() => setActiveModal('rules')}>
                            <BookIcon size={20} />
                            <span>Rules</span>
                        </button>
                        <button type="button" className="hub-rail-btn" onClick={() => setActiveModal('account')}>
                            <KeyIcon size={20} />
                            <span>Account</span>
                        </button>
                    </nav>

                    {/* Center Party Lineup Stage */}
                    <main className="hub-stage">
                        {lobby && (
                            <div className="hub-party-chip">
                                <CrownIcon size={14} />
                                <span>{lobby.name}</span>
                                <span className="hub-party-count">{slots.length}/{lobby.maxPlayers}</span>
                                {!isGuest && (
                                    <span className={`hub-party-vis ${lobby.isPrivate ? 'priv' : 'pub'}`}>
                                        {lobby.isPrivate ? 'Private' : 'Public'}
                                    </span>
                                )}
                                {!isGuest && (
                                    <button type="button" className="hub-mini-copy" onClick={copyInviteLink} title="Copy invite link">
                                        {copiedLink ? <CheckIcon size={13} /> : <LinkIcon size={13} />}
                                        <span>{copiedLink ? 'Copied' : 'Invite'}</span>
                                    </button>
                                )}
                            </div>
                        )}

                        <div className={`hub-stage-lineup count-${displayLineup.length}`}>
                            {displayLineup.map((item, idx) => {
                                if (item.kind === 'member') {
                                    const s = item.slot;
                                    const isSeatHost = lobby ? s.userId === lobby.hostUserId : item.slotIndex === 0;
                                    const isMe = s.userId === user.id;
                                    const canRemove = Boolean(lobby && isHost && item.slotIndex > 0 && !isMe);
                                    const roleText = s.isBot
                                        ? `${botTierLabel(s.botDifficulty)} Bot`
                                        : isSeatHost
                                            ? 'Party Leader'
                                            : 'Joined';
                                    return (
                                        <div
                                            key={item.key}
                                            className={`hub-member-slot is-filled hub-slot-${idx} ${isSeatHost ? 'is-leader' : ''} ${s.isBot ? 'is-bot' : ''}`}
                                        >
                                            <div className="hub-nameplate">
                                                <span className="hub-member-name">
                                                    {isSeatHost && <CrownIcon size={13} />}
                                                    <span>{s.name}</span>
                                                </span>
                                                <span className={`hub-member-status ${isSeatHost ? 'leader' : s.isBot ? 'bot' : 'ready'}`}>
                                                    {roleText}
                                                </span>
                                            </div>
                                            <div className="hub-avatar-wrap">
                                                {isMe ? (
                                                    <button
                                                        type="button"
                                                        className="hub-avatar-btn"
                                                        onClick={openFigurineWorkshop}
                                                        title="Customize figurine"
                                                    >
                                                        <SettlerAvatar
                                                            avatarId={s.avatarId || selectedAvatar}
                                                            seatIndex={item.slotIndex}
                                                            isBot={false}
                                                            isLeader={isSeatHost}
                                                            size={isSeatHost ? 124 : 108}
                                                        />
                                                    </button>
                                                ) : (
                                                    <SettlerAvatar
                                                        avatarId={s.avatarId}
                                                        seatIndex={item.slotIndex}
                                                        isBot={s.isBot}
                                                        botDifficulty={s.botDifficulty}
                                                        isLeader={isSeatHost}
                                                        size={isSeatHost ? 124 : 108}
                                                    />
                                                )}
                                            </div>
                                            <div className="hub-slot-footer">
                                                {isMe ? (
                                                    <button
                                                        type="button"
                                                        className="hub-hex-action edit"
                                                        onClick={openFigurineWorkshop}
                                                        title="Customize figurine"
                                                        aria-label="Customize figurine"
                                                    >
                                                        ✎
                                                    </button>
                                                ) : canRemove ? (
                                                    <button
                                                        type="button"
                                                        className="hub-hex-action remove"
                                                        onClick={() => hub.invoke('RemoveSlot', lobby.lobbyId, item.slotIndex)}
                                                        title={`Remove ${s.name}`}
                                                        aria-label={`Remove ${s.name}`}
                                                    >
                                                        ✕
                                                    </button>
                                                ) : (
                                                    <span className="hub-hex-spacer" aria-hidden="true" />
                                                )}
                                            </div>
                                        </div>
                                    );
                                }

                                if (item.kind === 'pending') {
                                    const p = item.pending;
                                    return (
                                        <div key={item.key} className="hub-member-slot is-pending">
                                            <div className="hub-nameplate">
                                                <span className="hub-member-name">{p.username}</span>
                                                <span className="hub-member-status invited">Invited…</span>
                                            </div>
                                            <div className="hub-avatar-wrap">
                                                <SettlerAvatar isPending size={102} />
                                            </div>
                                            <div className="hub-slot-footer">
                                                {isHost && lobby ? (
                                                    <button
                                                        type="button"
                                                        className="hub-hex-action remove"
                                                        onClick={() => hub.invoke('CancelPartyInvite', lobby.lobbyId, p.userId)}
                                                        title={`Cancel invite for ${p.username}`}
                                                        aria-label={`Cancel invite for ${p.username}`}
                                                    >
                                                        ✕
                                                    </button>
                                                ) : (
                                                    <span className="hub-hex-spacer" aria-hidden="true" />
                                                )}
                                            </div>
                                        </div>
                                    );
                                }

                                return (
                                    <div key={item.key} className="hub-member-slot is-empty">
                                        <div className="hub-avatar-wrap">
                                            <SettlerAvatar isEmpty size={100} />
                                        </div>
                                        <div className="hub-slot-footer">
                                            {isHost ? (
                                                <button
                                                    type="button"
                                                    className="hub-hex-action add"
                                                    onClick={() => setActiveModal('addSlot')}
                                                    title="Invite friend or add bot"
                                                    aria-label="Invite friend or add bot"
                                                >
                                                    <UserPlusIcon size={18} />
                                                </button>
                                            ) : (
                                                <span className="hub-hex-spacer" aria-hidden="true" />
                                            )}
                                        </div>
                                    </div>
                                );
                            })}
                        </div>
                    </main>

                    {/* Mobile quick icon strip (replaces side rails on small screens) */}
                    <div className="hub-mobile-rail" aria-label="Menu">
                        <button type="button" className="hub-mobile-rail-btn" onClick={() => setActiveModal('friends')}>
                            <UsersIcon size={18} />
                            <span>Friends</span>
                            {incomingCount > 0 && <span className="hub-badge">{incomingCount}</span>}
                        </button>
                        <button type="button" className="hub-mobile-rail-btn" onClick={() => setActiveModal('tables')}>
                            <PieceIcon type="settlement" color="#f2cf70" size={18} />
                            <span>Tables</span>
                        </button>
                        <button type="button" className="hub-mobile-rail-btn" onClick={() => setActiveModal('rules')}>
                            <BookIcon size={18} />
                            <span>Rules</span>
                        </button>
                        <button type="button" className="hub-mobile-rail-btn" onClick={() => setActiveModal('account')}>
                            <KeyIcon size={18} />
                            <span>Account</span>
                        </button>
                    </div>

                    {/* Bottom Action Bar */}
                    <footer className="hub-bottom-bar">
                        <div className="hub-bottom-left">
                            {lobby && (
                                <button
                                    type="button"
                                    className="hub-leave-btn"
                                    onClick={() => hub.invoke('LeaveLobby', lobby.lobbyId)}
                                >
                                    <span>✕ Leave</span>
                                </button>
                            )}
                        </div>
                        <div className="hub-play-wrap">
                            <button
                                type="button"
                                className="hub-play-cta"
                                onClick={() => setScreen('play')}
                            >
                                <span>PLAY</span>
                                <DiceIcon size={20} />
                            </button>
                        </div>
                    </footer>
                </>
            ) : (
                /* ===== PLAY SETUP SCREEN ===== */
                <main className="play-setup-main">
                    <div className="play-setup-header">
                        <div>
                            <h1 className="play-setup-title">Ready to Settle</h1>
                            <p className="play-setup-sub">
                                {isGuest
                                    ? 'Solo vs Bots — add AI opponents, pick an island season, and start settling!'
                                    : lobby
                                        ? `Party: ${lobby.name} (${slots.length}/${lobby.maxPlayers} players)`
                                        : 'Play solo with bots, open a table for friends, or join a quick match.'}
                            </p>
                        </div>
                        {lobby && !isGuest && (
                            <div className="room-code-row">
                                <button type="button" className="code-copy-pill" onClick={copyCode}>
                                    {copiedCode ? <CheckIcon size={13} /> : <CopyIcon size={13} />}
                                    <span>{copiedCode ? 'Copied' : `Code: ${lobby.lobbyId}`}</span>
                                </button>
                                <button type="button" className="code-copy-pill" onClick={copyInviteLink}>
                                    {copiedLink ? <CheckIcon size={13} /> : <LinkIcon size={13} />}
                                    <span>{copiedLink ? 'Link Copied' : 'Copy Invite Link'}</span>
                                </button>
                            </div>
                        )}
                    </div>

                    {/* Board Season Selector */}
                    <section className="parchment-panel season-selector-panel" aria-label="Board Season">
                        <div className="season-selector-head">
                            <span className="field-label" style={{ margin: 0 }}>Board Season</span>
                            <span className="muted-ink">Choose your island mood before launching</span>
                        </div>
                        <div className="season-pill-row">
                            {BOARD_THEMES.map((t) => {
                                const selected = boardTheme === t.id;
                                return (
                                    <button
                                        key={t.id}
                                        type="button"
                                        className={`hub-season-pill ${selected ? 'active' : ''}`}
                                        onClick={() => {
                                            setBoardTheme(t.id);
                                            setBoardThemeState(t.id);
                                        }}
                                        aria-pressed={selected}
                                    >
                                        <span className="hub-season-swatch" style={{ background: t.swatch }} aria-hidden="true" />
                                        <span>{t.name}</span>
                                    </button>
                                );
                            })}
                        </div>
                    </section>

                    <div className="play-setup-grid">
                        {/* Party Roster & Start */}
                        <section className="parchment-panel">
                            <div className="panel-header-bar compact">
                                <h2 className="panel-heading sm">Your Party</h2>
                                <span className="muted-ink">{slots.length} / {maxPartySlots} seated</span>
                            </div>

                            <div className="play-roster-list">
                                {slots.map((s, i) => {
                                    const isSeatHost = lobby ? s.userId === lobby.hostUserId : i === 0;
                                    const canRemove = Boolean(lobby && isHost && i > 0 && s.userId !== user.id);
                                    return (
                                        <div key={`${s.userId ?? 'bot'}-${i}`} className="rank-row">
                                            <span className="rank-left">
                                                <span className="play-seat-num">{i + 1}</span>
                                                <strong>{s.name}</strong>
                                                {isSeatHost && <span className="you-tag">Host</span>}
                                                {s.isBot && <span className="score-bot-tag">{botTierLabel(s.botDifficulty)} Bot</span>}
                                            </span>
                                            {canRemove && (
                                                <button
                                                    type="button"
                                                    className="wood-btn sm"
                                                    onClick={() => hub.invoke('RemoveSlot', lobby.lobbyId, i)}
                                                >
                                                    Remove
                                                </button>
                                            )}
                                        </div>
                                    );
                                })}
                            </div>

                            {isHost && slots.length < maxPartySlots && (
                                <div className="play-bot-bar">
                                    <span className="field-label">Add AI Bot</span>
                                    <div className="play-bot-btns">
                                        {['Easy', 'Medium', 'Hard'].map((tier) => (
                                            <button
                                                key={tier}
                                                type="button"
                                                className="wood-btn sm"
                                                onClick={() => handleAddBot(tier)}
                                            >
                                                + {botTierLabel(tier)}
                                            </button>
                                        ))}
                                    </div>
                                </div>
                            )}

                            {isHost && !isGuest && (
                                <div className="play-invite-row">
                                    <button type="button" className="wood-btn sm full" onClick={() => setActiveModal('friends')}>
                                        <UsersIcon size={14} />
                                        <span>Invite Friends to Party</span>
                                    </button>
                                </div>
                            )}

                            {isHost ? (
                                <button
                                    type="button"
                                    className="btn-amber full scoreboard-btn-lg"
                                    disabled={!lobby || slots.length < 2}
                                    onClick={() => hub.invoke('StartLobby', lobby.lobbyId)}
                                >
                                    <DiceIcon size={18} />
                                    <span>
                                        {!lobby || slots.length < 2
                                            ? (isGuest ? 'Add a Bot to Start' : 'Add Bot or Friend to Start')
                                            : `Start Match (${slots.length}P)`}
                                    </span>
                                </button>
                            ) : (
                                <div className="queue-banner">
                                    <span className="queue-spinner" aria-hidden="true" />
                                    <span>Waiting for the party leader to start the match…</span>
                                </div>
                            )}
                        </section>

                        {/* Open Table / Public-Private Settings & Quick Match (hidden for Guests) */}
                        {isGuest ? (
                            <section className="parchment-panel">
                                <div className="panel-header-bar compact">
                                    <h2 className="panel-heading sm">Play With Friends Online</h2>
                                    <span className="guest-pill inline">Guest Mode</span>
                                </div>
                                <GuestCtaBanner
                                    title="Unlock Multiplayer & Saved Stats"
                                    body="Guest mode supports full Solo vs Bots matches. Create a free account anytime to host public or private tables, join quick matchmaking, add friends, and keep your medals & career history."
                                    onCreateAccount={onCreateAccount}
                                />
                            </section>
                        ) : (
                            <section className="parchment-panel">
                                <div className="panel-header-bar compact">
                                    <h2 className="panel-heading sm">
                                        {lobby && isHost ? 'Table Settings' : 'Create or Join Table'}
                                    </h2>
                                    <span className="muted-ink">
                                        {isPrivate ? 'Invite / Code only' : 'Open to everyone'}
                                    </span>
                                </div>

                                {isHost ? (
                                    <form className="form-stack" onSubmit={handleTableSubmit}>
                                        <label className="auth-field">
                                            <span>Table Name</span>
                                            <input
                                                className="parchment-input"
                                                maxLength={40}
                                                placeholder={`${user.username}'s Table`}
                                                value={roomName}
                                                onChange={(e) => setRoomName(e.target.value)}
                                            />
                                        </label>
                                        <div className="play-settings-row">
                                            <label className="auth-field" style={{ flex: 1 }}>
                                                <span>Max Players</span>
                                                <select
                                                    className="parchment-select"
                                                    value={maxPlayers}
                                                    onChange={(e) => setMaxPlayers(Number(e.target.value))}
                                                >
                                                    <option value={2} disabled={slots.length > 2}>2 Players</option>
                                                    <option value={3} disabled={slots.length > 3}>3 Players</option>
                                                    <option value={4}>4 Players</option>
                                                </select>
                                            </label>
                                            <label className="check-pill" style={{ alignSelf: 'end', minHeight: 40 }}>
                                                <input
                                                    type="checkbox"
                                                    checked={!isPrivate}
                                                    onChange={(e) => setIsPrivate(!e.target.checked)}
                                                />
                                                <span>Public Table</span>
                                            </label>
                                        </div>
                                        <button type="submit" className="btn-emerald full">
                                            {lobby ? 'Update Table Settings' : 'Open Table'}
                                        </button>
                                    </form>
                                ) : (
                                    <p className="muted-ink" style={{ margin: 0 }}>
                                        Only the party leader can change table visibility and player count.
                                    </p>
                                )}

                                {!lobby && (
                                    <div className="play-quick-section">
                                        <div className="panel-header-bar compact">
                                            <h3 className="section-title" style={{ margin: 0 }}>Quick Matchmaking</h3>
                                        </div>
                                        {queueStatus?.inQueue ? (
                                            <div className="queue-banner">
                                                <span className="queue-spinner" aria-hidden="true" />
                                                <div style={{ flex: 1 }}>
                                                    <strong>Searching for {queueStatus.playerCount}P match…</strong>
                                                    <div className="muted-ink">{queueStatus.queueSize} in queue</div>
                                                </div>
                                                <button type="button" className="wood-btn sm" onClick={() => hub.invoke('LeaveMatchmaking')}>
                                                    Cancel
                                                </button>
                                            </div>
                                        ) : (
                                            <div className="play-bot-btns">
                                                {[2, 3, 4].map((n) => (
                                                    <button
                                                        key={n}
                                                        type="button"
                                                        className="wood-btn sm"
                                                        onClick={() => hub.invoke('JoinMatchmaking', n)}
                                                    >
                                                        Quick {n}P
                                                    </button>
                                                ))}
                                            </div>
                                        )}
                                    </div>
                                )}

                                <div className="play-quick-section">
                                    <button type="button" className="wood-btn sm full" onClick={() => setActiveModal('tables')}>
                                        Browse Open Public Tables ({publicLobbies.length})
                                    </button>
                                </div>
                            </section>
                        )}
                    </div>
                </main>
            )}

            {/* ===== MODALS ===== */}
            {activeModal === 'addSlot' && (
                <div className="modal-backdrop" onClick={() => setActiveModal(null)}>
                    <div className="modal-card parchment-modal" onClick={(e) => e.stopPropagation()}>
                        <div className="spread">
                            <div className="modal-title-row">
                                <UserPlusIcon size={20} />
                                <h3>Add to Party</h3>
                            </div>
                            <button type="button" className="wood-btn sm" onClick={() => setActiveModal(null)}>Close</button>
                        </div>

                        {!isGuest && (
                            <div className="form-stack">
                                <span className="field-label">Invite a Friend</span>
                                {friendsData.friends.length === 0 ? (
                                    <div className="lobby-empty-line">
                                        No friends yet. Open Friends to add someone by username or email.
                                    </div>
                                ) : (
                                    <div className="rank-list">
                                        {friendsData.friends.map((f) => {
                                            const seated = alreadySeatedIds.has(f.userId);
                                            const invited = pendingIds.has(f.userId);
                                            return (
                                                <div key={f.friendshipId} className="rank-row">
                                                    <span className="rank-left">
                                                        <span className={`online-dot ${f.online ? 'on' : ''}`} />
                                                        <strong>{f.username}</strong>
                                                    </span>
                                                    <button
                                                        type="button"
                                                        className={seated || invited ? 'wood-btn sm' : 'btn-amber sm'}
                                                        disabled={seated || invited}
                                                        onClick={() => {
                                                            handleInviteFriend(f.userId);
                                                            setActiveModal(null);
                                                        }}
                                                    >
                                                        {seated ? 'In Party' : invited ? 'Invited' : 'Invite'}
                                                    </button>
                                                </div>
                                            );
                                        })}
                                    </div>
                                )}
                            </div>
                        )}

                        <div className="form-stack" style={isGuest ? undefined : { paddingTop: '0.5rem', borderTop: '1px solid var(--surface-divider)' }}>
                            <span className="field-label">{isGuest ? 'Add an AI Bot' : 'Or Add an AI Bot'}</span>
                            <div className="play-bot-btns">
                                {['Easy', 'Medium', 'Hard'].map((tier) => (
                                    <button
                                        key={tier}
                                        type="button"
                                        className="wood-btn sm"
                                        onClick={() => {
                                            handleAddBot(tier);
                                            setActiveModal(null);
                                        }}
                                    >
                                        + {botTierLabel(tier)}
                                    </button>
                                ))}
                            </div>
                        </div>

                        {isGuest && (
                            <GuestCtaBanner
                                title="Want to invite real friends?"
                                body="Create a free account to add friends and host multiplayer parties."
                                onCreateAccount={onCreateAccount ? () => { setActiveModal(null); onCreateAccount(); } : null}
                            />
                        )}

                        {lobby && !isGuest && (
                            <button type="button" className="wood-btn sm full" onClick={copyInviteLink}>
                                {copiedLink ? <CheckIcon size={14} /> : <LinkIcon size={14} />}
                                <span>{copiedLink ? 'Invite Link Copied!' : 'Copy Party Invite Link'}</span>
                            </button>
                        )}
                    </div>
                </div>
            )}

            {activeModal === 'friends' && (
                <div className="modal-backdrop" onClick={() => setActiveModal(null)}>
                    <div className="modal-card parchment-modal hub-modal-md" onClick={(e) => e.stopPropagation()}>
                        <div className="spread">
                            <div className="modal-title-row">
                                <UsersIcon size={20} />
                                <h3>Friends</h3>
                            </div>
                            <button type="button" className="wood-btn sm" onClick={() => setActiveModal(null)}>Close</button>
                        </div>

                        {isGuest ? (
                            <GuestCtaBanner
                                title="Friends Require an Account"
                                body="Create a free HexSettlers account to add friends, see online status, and send party invites."
                                onCreateAccount={onCreateAccount ? () => { setActiveModal(null); onCreateAccount(); } : null}
                            />
                        ) : (
                            <>
                                <form className="row" onSubmit={addFriend} style={{ gap: '0.45rem', flexWrap: 'nowrap' }}>
                                    <input
                                        className="parchment-input"
                                        style={{ flex: 1, minWidth: 0 }}
                                        placeholder="Add by username or email"
                                        value={friendInput}
                                        onChange={(e) => setFriendInput(e.target.value)}
                                        required
                                    />
                                    <button type="submit" className="btn-amber sm">Add</button>
                                </form>
                                {friendMsg && <div className="muted-ink">{friendMsg}</div>}

                                {friendsData.incoming.length > 0 && (
                                    <div className="form-stack">
                                        <span className="field-label">Requests ({friendsData.incoming.length})</span>
                                        {friendsData.incoming.map((r) => (
                                            <div key={r.friendshipId} className="rank-row">
                                                <strong>{r.username}</strong>
                                                <span className="row" style={{ gap: '0.35rem' }}>
                                                    <button type="button" className="btn-emerald sm" onClick={() => acceptFriend(r.friendshipId)}>Accept</button>
                                                    <button type="button" className="wood-btn sm" onClick={() => removeFriend(r.friendshipId)}>Ignore</button>
                                                </span>
                                            </div>
                                        ))}
                                    </div>
                                )}

                                <div className="form-stack">
                                    <span className="field-label">Your Friends ({friendsData.friends.length})</span>
                                    {friendsData.friends.length === 0 ? (
                                        <div className="lobby-empty-line">No friends added yet.</div>
                                    ) : (
                                        <div className="rank-list">
                                            {friendsData.friends.map((f) => {
                                                const seated = alreadySeatedIds.has(f.userId);
                                                const invited = pendingIds.has(f.userId);
                                                return (
                                                    <div key={f.friendshipId} className="rank-row">
                                                        <span className="rank-left">
                                                            <span className={`online-dot ${f.online ? 'on' : ''}`} />
                                                            <strong>{f.username}</strong>
                                                        </span>
                                                        <span className="row" style={{ gap: '0.35rem' }}>
                                                            <button
                                                                type="button"
                                                                className={seated || invited ? 'wood-btn sm' : 'btn-amber sm'}
                                                                disabled={seated || invited}
                                                                onClick={() => handleInviteFriend(f.userId)}
                                                            >
                                                                {seated ? 'In Party' : invited ? 'Invited' : 'Invite'}
                                                            </button>
                                                            <button
                                                                type="button"
                                                                className="wood-btn sm"
                                                                onClick={() => removeFriend(f.friendshipId)}
                                                                title="Remove friend"
                                                            >
                                                                ✕
                                                            </button>
                                                        </span>
                                                    </div>
                                                );
                                            })}
                                        </div>
                                    )}
                                </div>
                            </>
                        )}
                    </div>
                </div>
            )}

            {activeModal === 'tables' && (
                <div className="modal-backdrop" onClick={() => setActiveModal(null)}>
                    <div className="modal-card parchment-modal hub-modal-md" onClick={(e) => e.stopPropagation()}>
                        <div className="spread">
                            <div className="modal-title-row">
                                <PieceIcon type="settlement" color="#c98316" size={20} />
                                <h3>Open Tables</h3>
                            </div>
                            <button type="button" className="wood-btn sm" onClick={() => setActiveModal(null)}>Close</button>
                        </div>

                        {isGuest ? (
                            <GuestCtaBanner
                                title="Online Tables Require an Account"
                                body="Guests can play unlimited Solo vs Bots matches. Create a free account to browse public tables, enter room codes, and play live multiplayer."
                                onCreateAccount={onCreateAccount ? () => { setActiveModal(null); onCreateAccount(); } : null}
                            />
                        ) : (
                            <>
                                <form className="row" onSubmit={handleJoinByCode} style={{ gap: '0.45rem', flexWrap: 'nowrap' }}>
                                    <input
                                        className="parchment-input"
                                        style={{ flex: 1, minWidth: 0 }}
                                        placeholder="Enter room code"
                                        value={joinCode}
                                        onChange={(e) => setJoinCode(e.target.value)}
                                        required
                                    />
                                    <button type="submit" className="btn-amber sm">Join Code</button>
                                </form>

                                {publicLobbies.length === 0 ? (
                                    <div className="empty-state">No public tables open right now. Click PLAY to open one!</div>
                                ) : (
                                    <div className="rank-list">
                                        {publicLobbies.map((room) => (
                                            <div key={room.lobbyId} className="table-row">
                                                <div>
                                                    <strong>{room.name}</strong>
                                                    <div className="muted-ink">{room.slots.length}/{room.maxPlayers} players • Code: {room.lobbyId}</div>
                                                </div>
                                                <button
                                                    type="button"
                                                    className="btn-amber sm"
                                                    disabled={room.slots.length >= room.maxPlayers || lobby?.lobbyId === room.lobbyId}
                                                    onClick={() => {
                                                        hub.invoke('JoinLobby', room.lobbyId);
                                                        setActiveModal(null);
                                                    }}
                                                >
                                                    {lobby?.lobbyId === room.lobbyId ? 'Joined' : 'Join'}
                                                </button>
                                            </div>
                                        ))}
                                    </div>
                                )}
                            </>
                        )}
                    </div>
                </div>
            )}

            {activeModal === 'profile' && (
                <div className="modal-backdrop" onClick={() => setActiveModal(null)}>
                    <div className="modal-card parchment-modal hub-modal-lg" onClick={(e) => e.stopPropagation()}>
                        <div className="spread">
                            <div className="modal-title-row">
                                <ShieldIcon size={20} fill="#f3c64f" />
                                <h3>Career Profile</h3>
                            </div>
                            <button type="button" className="wood-btn sm" onClick={() => setActiveModal(null)}>Close</button>
                        </div>

                        <div className="profile-hero-top">
                            <div className="profile-identity">
                                <div className="profile-avatar-portrait" aria-hidden="true">
                                    <SettlerPortrait
                                        avatarId={slots[Math.max(0, slots.findIndex((s) => s.userId === user.id))]?.avatarId || selectedAvatar}
                                        seatIndex={Math.max(0, slots.findIndex((s) => s.userId === user.id))}
                                        size={56}
                                    />
                                </div>
                                <div className="profile-identity-text">
                                    <div className="profile-name-row">
                                        <h2 className="panel-heading">{user.username}</h2>
                                        {isGuest && <span className="guest-pill inline">Guest</span>}
                                    </div>
                                    <span className="muted-ink">
                                        {isGuest ? 'Guest Settler Session' : memberSinceLabel ? `Settler since ${memberSinceLabel}` : 'Island Settler'}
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

                        {isGuest && onCreateAccount && (
                            <div className="guest-inline-strip">
                                <span>Create a free account to keep your medals and match chronicle permanently.</span>
                                <button
                                    type="button"
                                    className="btn-amber sm"
                                    onClick={() => { setActiveModal(null); onCreateAccount(); }}
                                >
                                    Create Account
                                </button>
                            </div>
                        )}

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

                        {/* Unlockable Career Medals */}
                        <div className="form-stack">
                            <div className="spread">
                                <span className="field-label">Career Medals</span>
                                <span className="muted-ink">{earnedMedalsCount} / {careerMedals.length} Unlocked</span>
                            </div>
                            <div className="medals-grid" aria-label="Career Medals">
                                {careerMedals.map((m) => {
                                    const clamped = Math.min(m.current, m.target);
                                    const pct = Math.min(100, Math.round((clamped / m.target) * 100));
                                    return (
                                        <div
                                            key={m.id}
                                            className={`medal-card ${m.earned ? 'is-earned' : 'is-locked'}`}
                                            title={`${m.name}: ${m.desc} (${clamped}/${m.target})`}
                                        >
                                            <span className="medal-crest" aria-hidden="true">
                                                <MedalEmblem kind={m.icon} earned={m.earned} />
                                            </span>
                                            <strong className="medal-name">{m.name}</strong>
                                            {m.earned ? (
                                                <span className="medal-status-pill earned">
                                                    <CheckIcon size={10} />
                                                    <span>Earned</span>
                                                </span>
                                            ) : (
                                                <span className="medal-status-pill locked">
                                                    {clamped}/{m.target}
                                                </span>
                                            )}
                                            {!m.earned && (
                                                <span className="medal-progress-track" aria-hidden="true">
                                                    <span className="medal-progress-fill" style={{ width: `${pct}%` }} />
                                                </span>
                                            )}
                                        </div>
                                    );
                                })}
                            </div>
                        </div>

                        <div className="form-stack">
                            <div className="spread">
                                <span className="field-label">Match History</span>
                                <span className="muted-ink">
                                    {recentMatches.length > 0 ? `Last ${recentMatches.length} matches` : 'Personal log'}
                                </span>
                            </div>
                            {!profileLoaded ? (
                                <div className="lobby-empty-line">Loading your chronicle…</div>
                            ) : recentMatches.length === 0 ? (
                                <div className="lobby-empty-line">Finish a match to start recording your island chronicle.</div>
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
                                                {m.hadLongestRoad && <span className="match-chip award">Longest Road</span>}
                                                {m.hadLargestArmy && <span className="match-chip award">Largest Force</span>}
                                            </div>
                                        </div>
                                    ))}
                                </div>
                            )}
                        </div>
                    </div>
                </div>
            )}

            {activeModal === 'rules' && (
                <div className="modal-backdrop" onClick={() => setActiveModal(null)}>
                    <div className="modal-card parchment-modal rules-modal" onClick={(e) => e.stopPropagation()}>
                        <div className="spread">
                            <div className="modal-title-row">
                                <BookIcon size={20} />
                                <h3>Quick Rules</h3>
                            </div>
                            <button type="button" className="wood-btn sm" onClick={() => setActiveModal(null)}>Close</button>
                        </div>

                        <div className="rules-grid">
                            <div className="rules-cost-row">
                                <span className="row" style={{ gap: '0.4rem' }}><PieceIcon type="road" color="#c94030" size={18} /><strong>Road</strong></span>
                                <span className="rules-icons"><ResourceIcon type="Lumber" size={16} /><ResourceIcon type="Brick" size={16} /></span>
                            </div>
                            <div className="rules-cost-row">
                                <span className="row" style={{ gap: '0.4rem' }}><PieceIcon type="settlement" color="#c94030" size={18} /><strong>Settlement</strong> <em>+1 VP</em></span>
                                <span className="rules-icons"><ResourceIcon type="Lumber" size={16} /><ResourceIcon type="Brick" size={16} /><ResourceIcon type="Wool" size={16} /><ResourceIcon type="Grain" size={16} /></span>
                            </div>
                            <div className="rules-cost-row">
                                <span className="row" style={{ gap: '0.4rem' }}><PieceIcon type="city" color="#c94030" size={18} /><strong>City</strong> <em>+2 VP</em></span>
                                <span className="rules-icons"><ResourceIcon type="Grain" size={16} /><ResourceIcon type="Grain" size={16} /><ResourceIcon type="Ore" size={16} /><ResourceIcon type="Ore" size={16} /><ResourceIcon type="Ore" size={16} /></span>
                            </div>
                            <div className="rules-cost-row">
                                <span className="row" style={{ gap: '0.4rem' }}><PieceIcon type="dev" size={18} /><strong>Dev Card</strong></span>
                                <span className="rules-icons"><ResourceIcon type="Wool" size={16} /><ResourceIcon type="Grain" size={16} /><ResourceIcon type="Ore" size={16} /></span>
                            </div>
                        </div>

                        <div className="rules-notes">
                            <div><strong>Goal:</strong> First player to <strong>10 Victory Points</strong> wins.</div>
                            <div><strong>Rolling 7:</strong> Anyone with more than 7 cards discards half, then move the Bandit and steal 1 card.</div>
                            <div><strong>Bonus VP:</strong> Longest Road (5+ connected roads) and Largest Force (3+ knights) each grant <strong>+2 VP</strong>.</div>
                        </div>
                    </div>
                </div>
            )}

            {activeModal === 'character' && (() => {
                const mySlotIdx = Math.max(0, slots.findIndex((s) => s.userId === user.id));
                const draftId = serializeAvatarSpec(workshopSpec);
                const activeArch = CHARACTERS.find((c) => c.id === workshopSpec.base) || CHARACTERS[0];
                const activeFinish = FIGURINE_FINISHES.find((f) => f.id === workshopSpec.finish) || FIGURINE_FINISHES[0];
                const isPainted = workshopSpec.finish === 'painted';
                return (
                    <div className="modal-backdrop" onClick={() => setActiveModal(null)}>
                        <div className="modal-card parchment-modal hub-modal-lg workshop-modal" onClick={(e) => e.stopPropagation()}>
                            <div className="spread">
                                <div className="modal-title-row">
                                    <UsersIcon size={20} />
                                    <h3>Figurine Workshop</h3>
                                </div>
                                <button type="button" className="wood-btn sm" onClick={() => setActiveModal(null)}>Close</button>
                            </div>

                            <div className="figurine-workshop">
                                <div className="workshop-stage">
                                    <div className="workshop-figure-box">
                                        <SettlerAvatar
                                            avatarId={draftId}
                                            seatIndex={mySlotIdx}
                                            isLeader={isHost}
                                            size={156}
                                        />
                                    </div>
                                    <div className="workshop-stage-meta">
                                        <div className="workshop-stage-title">
                                            <strong>{activeArch.name}</strong>
                                            <span>{activeArch.title} • {activeFinish.shortLabel}</span>
                                        </div>
                                        <div className="workshop-token-preview">
                                            <SettlerPortrait avatarId={draftId} seatIndex={mySlotIdx} size={36} />
                                            <span>In-Game Token</span>
                                        </div>
                                        <div className="workshop-quick-actions">
                                            <button
                                                type="button"
                                                className="wood-btn sm"
                                                onClick={() => setWorkshopSpec(randomizeAvatarSpec(workshopSpec.base))}
                                            >
                                                Randomize
                                            </button>
                                            <button
                                                type="button"
                                                className="wood-btn sm"
                                                onClick={() => setWorkshopSpec({ ...DEFAULT_SPEC, base: workshopSpec.base })}
                                            >
                                                Reset
                                            </button>
                                        </div>
                                    </div>
                                </div>

                                <div className="workshop-controls">
                                    <div className="workshop-group">
                                        <div className="workshop-label">Figurine</div>
                                        <div className="workshop-archetype-grid">
                                            {CHARACTERS.map((c) => {
                                                const isSelected = workshopSpec.base === c.id;
                                                const takenBy = slots.find((s) => !s.isBot && s.userId !== user.id && getBaseAvatarId(s.avatarId) === c.id);
                                                return (
                                                    <button
                                                        key={c.id}
                                                        type="button"
                                                        className={`workshop-arch-btn ${isSelected ? 'active' : ''} ${takenBy ? 'taken' : ''}`}
                                                        disabled={Boolean(takenBy)}
                                                        onClick={() => setWorkshopSpec((prev) => ({ ...prev, base: c.id }))}
                                                    >
                                                        <strong>{c.name}</strong>
                                                        <span>{takenBy ? `Taken: ${takenBy.name}` : c.title}</span>
                                                    </button>
                                                );
                                            })}
                                        </div>
                                    </div>

                                    <div className="workshop-group">
                                        <div className="workshop-label">Craft Material</div>
                                        <div className="workshop-pills">
                                            {FIGURINE_FINISHES.map((f) => (
                                                <button
                                                    key={f.id}
                                                    type="button"
                                                    className={`workshop-pill ${workshopSpec.finish === f.id ? 'active' : ''}`}
                                                    onClick={() => setWorkshopSpec((prev) => ({ ...prev, finish: f.id }))}
                                                >
                                                    <span className="workshop-chip-swatch" style={{ background: f.swatch }} aria-hidden="true" />
                                                    <span>{f.shortLabel}</span>
                                                </button>
                                            ))}
                                        </div>
                                    </div>

                                    <div className="workshop-group">
                                        <div className="workshop-label-row">
                                            <span className="workshop-label">Cloak Dye</span>
                                            <span className="workshop-hint">
                                                {isPainted ? 'Plinth & ring always show your seat color' : 'Switch to Painted to apply cloak dye'}
                                            </span>
                                        </div>
                                        <div className={`workshop-swatches ${!isPainted ? 'is-dimmed' : ''}`}>
                                            {FIGURINE_CLOAKS.map((cl) => (
                                                <button
                                                    key={cl.id}
                                                    type="button"
                                                    className={`workshop-swatch-btn ${workshopSpec.cloak === cl.id ? 'active' : ''}`}
                                                    style={{ background: cl.swatch }}
                                                    title={cl.label}
                                                    aria-label={`Cloak dye: ${cl.label}`}
                                                    aria-pressed={workshopSpec.cloak === cl.id}
                                                    onClick={() => setWorkshopSpec((prev) => ({ ...prev, cloak: cl.id }))}
                                                />
                                            ))}
                                        </div>
                                    </div>

                                    <div className="workshop-group">
                                        <div className="workshop-label">Headgear</div>
                                        <div className="workshop-pills">
                                            {FIGURINE_HATS.map((h) => (
                                                <button
                                                    key={h.id}
                                                    type="button"
                                                    className={`workshop-pill ${workshopSpec.hat === h.id ? 'active' : ''}`}
                                                    onClick={() => setWorkshopSpec((prev) => ({ ...prev, hat: h.id }))}
                                                >
                                                    {h.id === 'default' ? activeArch.defaultHatLabel : h.label}
                                                </button>
                                            ))}
                                        </div>
                                    </div>

                                    <div className="workshop-group">
                                        <div className="workshop-label">Accessory</div>
                                        <div className="workshop-pills">
                                            {FIGURINE_PROPS.map((p) => (
                                                <button
                                                    key={p.id}
                                                    type="button"
                                                    className={`workshop-pill ${workshopSpec.prop === p.id ? 'active' : ''}`}
                                                    onClick={() => setWorkshopSpec((prev) => ({ ...prev, prop: p.id }))}
                                                >
                                                    {p.id === 'default' ? activeArch.defaultPropLabel : p.label}
                                                </button>
                                            ))}
                                        </div>
                                    </div>

                                    <div className="workshop-group">
                                        <div className="workshop-label-row">
                                            <span className="workshop-label">Complexion</span>
                                            {!isPainted && <span className="workshop-hint">Painted finish</span>}
                                        </div>
                                        <div className={`workshop-swatches ${!isPainted ? 'is-dimmed' : ''}`}>
                                            {FIGURINE_TONES.map((t) => (
                                                <button
                                                    key={t.id}
                                                    type="button"
                                                    className={`workshop-swatch-btn ${workshopSpec.tone === t.id ? 'active' : ''}`}
                                                    style={{ background: t.swatch }}
                                                    title={t.label}
                                                    aria-label={`Complexion: ${t.label}`}
                                                    aria-pressed={workshopSpec.tone === t.id}
                                                    onClick={() => setWorkshopSpec((prev) => ({ ...prev, tone: t.id }))}
                                                />
                                            ))}
                                        </div>
                                    </div>

                                    <div className="workshop-group">
                                        <div className="workshop-label-row">
                                            <span className="workshop-label">Hair Color</span>
                                            {!isPainted && <span className="workshop-hint">Painted finish</span>}
                                        </div>
                                        <div className={`workshop-swatches ${!isPainted ? 'is-dimmed' : ''}`}>
                                            {FIGURINE_HAIR_COLORS.map((h) => (
                                                <button
                                                    key={h.id}
                                                    type="button"
                                                    className={`workshop-swatch-btn ${workshopSpec.hair === h.id ? 'active' : ''}`}
                                                    style={{ background: h.swatch }}
                                                    title={h.label}
                                                    aria-label={`Hair color: ${h.label}`}
                                                    aria-pressed={workshopSpec.hair === h.id}
                                                    onClick={() => setWorkshopSpec((prev) => ({ ...prev, hair: h.id }))}
                                                />
                                            ))}
                                        </div>
                                    </div>
                                </div>
                            </div>

                            <div className="workshop-footer">
                                <button type="button" className="wood-btn sm" onClick={() => setActiveModal(null)}>
                                    Cancel
                                </button>
                                <button type="button" className="btn-amber" onClick={() => handleSaveFigurine(workshopSpec)}>
                                    Save Figurine
                                </button>
                            </div>
                        </div>
                    </div>
                );
            })()}

            {activeModal === 'account' && (
                <div className="modal-backdrop" onClick={() => setActiveModal(null)}>
                    <div className={`modal-card parchment-modal ${isGuest ? 'hub-modal-md' : 'hub-modal-lg'}`} onClick={(e) => e.stopPropagation()}>
                        <div className="spread">
                            <div className="modal-title-row">
                                <KeyIcon size={20} />
                                <h3>Account</h3>
                            </div>
                            <button type="button" className="wood-btn sm" onClick={() => setActiveModal(null)}>Close</button>
                        </div>

                        {isGuest ? (
                            <GuestCtaBanner
                                title={`Signed in as ${user.username} (Guest)`}
                                body="Create a free account to choose a permanent username, secure your login with email & password, add friends, join online tables, and keep all your career medals."
                                onCreateAccount={onCreateAccount ? () => { setActiveModal(null); onCreateAccount(); } : null}
                            />
                        ) : (
                            <div className="lobby-account-grid">
                                <form className="form-stack" onSubmit={handleSaveUsername}>
                                    <span className="field-label">Change Username</span>
                                    <div className="account-current-row">
                                        <span className="muted-ink">Current</span>
                                        <strong>{user.username}</strong>
                                    </div>
                                    <input
                                        className="parchment-input"
                                        placeholder="New username (3-24 chars)"
                                        value={newUsername}
                                        onChange={(e) => setNewUsername(e.target.value)}
                                        required
                                    />
                                    <button type="submit" className="btn-amber full" disabled={usernameBusy}>
                                        {usernameBusy ? 'Saving…' : 'Save Username'}
                                    </button>
                                    {usernameErr && <div className="banner-err" role="alert">{usernameErr}</div>}
                                    {usernameMsg && <div className="banner-ok" role="status">{usernameMsg}</div>}
                                </form>

                                <div className="form-stack">
                                    <span className="field-label">Change Password</span>
                                    {pwdStep === 'form' ? (
                                        <form className="form-stack" onSubmit={handleRequestPasswordCode}>
                                            <PasswordInput
                                                placeholder="New password (8+ chars)"
                                                autoComplete="new-password"
                                                value={newPassword}
                                                onChange={(e) => setNewPassword(e.target.value)}
                                            />
                                            <PasswordInput
                                                placeholder="Confirm new password"
                                                autoComplete="new-password"
                                                value={confirmPassword}
                                                onChange={(e) => setConfirmPassword(e.target.value)}
                                            />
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
                                </div>
                            </div>
                        )}
                    </div>
                </div>
            )}
        </div>
    );
}
