import React, { useEffect, useState, useCallback, useRef } from 'react';
import { apiFetch, createHubConnection, setAuthToken, clearAuthToken } from './api.js';
import AuthView from './components/AuthView.jsx';
import LobbyView from './components/LobbyView.jsx';
import GameView from './components/GameView.jsx';
import ScoreboardView from './components/ScoreboardView.jsx';
import { CrestLogo, RefreshIcon, LogOutIcon, SunIcon, MoonIcon } from './components/Icons.jsx';
import { getThemeMode, getResolvedTheme, applyThemeMode, toggleTheme } from './theme.js';

function isAuthError(err) {
    const status = err?.status ?? err?.statusCode;
    if (status === 401) return true;
    const msg = String(err?.message || '');
    return /\b401\b|unauthorized/i.test(msg);
}

export default function App() {
    const [authChecked, setAuthChecked] = useState(false);
    const [authInitialMode, setAuthInitialMode] = useState('login'); // 'login' | 'register'
    const [user, setUser] = useState(null);
    const [hub, setHub] = useState(null);
    const [connPhase, setConnPhase] = useState('connecting'); // connecting | waking | error | connected
    const [connError, setConnError] = useState('');
    const [connRetryNonce, setConnRetryNonce] = useState(0);
    const [lobby, setLobby] = useState(null);
    const [publicLobbies, setPublicLobbies] = useState([]);
    const [queueStatus, setQueueStatus] = useState({ inQueue: false, playerCount: 0, queueSize: 0 });
    const [friendsData, setFriendsData] = useState({ friends: [], incoming: [], outgoing: [] });
    const [invite, setInvite] = useState(null);
    const [game, setGame] = useState(null);
    const [inspectBoard, setInspectBoard] = useState(false);
    const [chat, setChat] = useState([]);
    const [toast, setToast] = useState('');
    const [resolvedTheme, setResolvedTheme] = useState(() => getResolvedTheme());
    const pendingJoinRef = useRef('');
    const pendingQuickBotRef = useRef(false);
    const lastGameIdRef = useRef(null);

    useEffect(() => {
        const sync = () => setResolvedTheme(getResolvedTheme());
        const onMedia = () => {
            if (getThemeMode() === 'system') applyThemeMode('system');
            sync();
        };
        window.addEventListener('hexsettlers-theme-change', sync);
        const mq = typeof window.matchMedia === 'function'
            ? window.matchMedia('(prefers-color-scheme: dark)')
            : null;
        mq?.addEventListener?.('change', onMedia);
        return () => {
            window.removeEventListener('hexsettlers-theme-change', sync);
            mq?.removeEventListener?.('change', onMedia);
        };
    }, []);

    // Capture ?join=LOBBY_CODE from shareable invite links
    useEffect(() => {
        try {
            const params = new URLSearchParams(window.location.search);
            const code = (params.get('join') || '').trim();
            if (code) {
                pendingJoinRef.current = code;
                params.delete('join');
                const nextSearch = params.toString();
                const cleanUrl = window.location.pathname + (nextSearch ? `?${nextSearch}` : '') + window.location.hash;
                window.history.replaceState({}, '', cleanUrl);
            }
        } catch { /* ignore */ }
    }, []);

    const showToast = useCallback((msg) => {
        setToast(msg);
        setTimeout(() => setToast((cur) => (cur === msg ? '' : cur)), 4200);
    }, []);

    const refreshFriends = useCallback(async () => {
        try { setFriendsData(await apiFetch('/api/friends')); } catch { /* ignore */ }
    }, []);

    // Probe session (Bearer token or HttpOnly cookie) once on mount
    useEffect(() => {
        let active = true;
        (async () => {
            try {
                const me = await apiFetch('/api/auth/me');
                if (active) setUser(me);
            } catch (err) {
                if (err?.status === 401) clearAuthToken();
                if (active) setUser(null);
            } finally {
                if (active) setAuthChecked(true);
            }
        })();
        return () => { active = false; };
    }, []);

    // Connect SignalR hub whenever a user is authenticated (with cold-start waking UX & retries)
    const userId = user?.id ?? null;
    useEffect(() => {
        if (!userId) {
            setHub(null);
            setConnPhase('connecting');
            setConnError('');
            return;
        }
        let active = true;
        let conn;
        let wakeTimer;

        setHub(null);
        setConnPhase('connecting');
        setConnError('');

        wakeTimer = setTimeout(() => {
            if (active) setConnPhase((cur) => (cur === 'connecting' ? 'waking' : cur));
        }, 4500);

        const retryDelays = [0, 2500, 5000];

        (async () => {
            try {
                await refreshFriends();
            } catch { /* ignore non-blocking friends error */ }
            if (!active) return;

            for (let attempt = 0; attempt < retryDelays.length; attempt++) {
                if (!active) return;
                if (retryDelays[attempt] > 0) {
                    await new Promise((r) => setTimeout(r, retryDelays[attempt]));
                    if (!active) return;
                }

                conn = createHubConnection();
                conn.on('Error', (msg) => showToast(msg));
                conn.on('LobbyUpdated', (room) => setLobby(room));
                conn.on('LobbiesUpdated', (list) => setPublicLobbies(list || []));
                conn.on('QueueStatus', (qs) => setQueueStatus(qs));
                conn.on('GameInvite', (inv) => setInvite(inv));
                conn.on('FriendsUpdated', () => refreshFriends());
                conn.on('PresenceChanged', () => refreshFriends());
                conn.on('ChatMessage', (msg) => setChat((prev) => [...prev.slice(-60), msg]));
                conn.on('GameStateUpdated', (view) => {
                    if (!view || view.phase !== 'GameOver' || view.gameId !== lastGameIdRef.current) {
                        setInspectBoard(false);
                    }
                    lastGameIdRef.current = view?.gameId ?? null;
                    setGame(view);
                    if (view) {
                        setInvite(null);
                        setLobby(null);
                    }
                });
                conn.onreconnecting(() => {
                    if (active) showToast('Reconnecting to island server…');
                });
                conn.onreconnected(() => {
                    if (active) {
                        showToast('Reconnected!');
                        refreshFriends();
                    }
                });
                conn.onclose((err) => {
                    if (!active) return;
                    if (err && isAuthError(err)) {
                        pendingQuickBotRef.current = false;
                        clearAuthToken();
                        setUser(null);
                        setHub(null);
                        showToast('Your session expired. Please sign in again.');
                        return;
                    }
                    if (err) {
                        setHub(null);
                        setConnPhase('error');
                        setConnError('Lost connection to the island server.');
                    }
                });

                try {
                    await conn.start();
                    if (!active) {
                        conn.stop().catch(() => {});
                        return;
                    }
                    clearTimeout(wakeTimer);
                    setConnPhase('connected');
                    setConnError('');
                    if (pendingQuickBotRef.current) {
                        pendingQuickBotRef.current = false;
                        await conn.invoke('StartQuickBotMatch').catch((err) => {
                            showToast(err?.message || 'Could not launch quick bot match.');
                        });
                        if (!active) {
                            conn.stop().catch(() => {});
                            return;
                        }
                    } else if (pendingJoinRef.current) {
                        const code = pendingJoinRef.current;
                        pendingJoinRef.current = '';
                        conn.invoke('JoinLobby', code).catch(() => {});
                    }
                    setHub(conn);
                    return;
                } catch (err) {
                    conn.stop().catch(() => {});
                    conn = null;
                    if (!active) return;

                    if (isAuthError(err)) {
                        clearTimeout(wakeTimer);
                        pendingQuickBotRef.current = false;
                        clearAuthToken();
                        setUser(null);
                        setHub(null);
                        setConnPhase('connecting');
                        showToast('Your session expired. Please sign in again.');
                        return;
                    }

                    if (attempt === retryDelays.length - 1) {
                        clearTimeout(wakeTimer);
                        setConnPhase('error');
                        setConnError(
                            'Could not reach the island server. Check your internet connection or try again in a moment.'
                        );
                    }
                }
            }
        })();

        return () => {
            active = false;
            clearTimeout(wakeTimer);
            if (conn) conn.stop().catch(() => {});
        };
    }, [userId, connRetryNonce, refreshFriends, showToast]);

    const handleAuthenticated = useCallback((newUser, token) => {
        if (token) setAuthToken(token);
        setConnPhase('connecting');
        setConnError('');
        setUser(newUser);
        setAuthChecked(true);
    }, []);

    const handlePlayAsGuest = useCallback(async () => {
        const res = await apiFetch('/api/auth/guest', { method: 'POST' });
        pendingQuickBotRef.current = true;
        setAuthInitialMode('login');
        handleAuthenticated(res.user, res.token);
    }, [handleAuthenticated]);

    function handleAccountUpdated(updatedUser, token, reconnectHub = false) {
        if (token) setAuthToken(token);
        if (updatedUser) setUser(updatedUser);
        if (reconnectHub) {
            setConnRetryNonce((n) => n + 1);
        }
    }

    function retryConnection() {
        setConnPhase('connecting');
        setConnError('');
        setConnRetryNonce((n) => n + 1);
    }

    const logout = useCallback((nextAuthMode = 'login') => {
        pendingQuickBotRef.current = false;
        clearAuthToken();
        apiFetch('/api/auth/logout', { method: 'POST' }).catch(() => { /* ignore */ });
        setAuthInitialMode(nextAuthMode === 'register' ? 'register' : 'login');
        setUser(null);
        setGame(null);
        setInspectBoard(false);
        lastGameIdRef.current = null;
        setLobby(null);
        setChat([]);
        setInvite(null);
        setQueueStatus({ inQueue: false, playerCount: 0, queueSize: 0 });
        setConnPhase('connecting');
        setConnError('');
        if (hub) hub.stop().catch(() => {});
        setHub(null);
    }, [hub]);

    const handleUpgradeGuest = useCallback(() => {
        logout('register');
    }, [logout]);

    const handleRematch = useCallback(() => {
        if (!game || !hub) return;
        setChat([]);
        setInspectBoard(false);
        hub.invoke('RematchGame', game.gameId).catch((err) => showToast(err?.message || 'Unable to start rematch.'));
    }, [game, hub, showToast]);

    const handleLeaveGame = useCallback(() => {
        if (game && hub) hub.invoke('LeaveActiveGame', game.gameId);
        setGame(null);
        setInspectBoard(false);
        lastGameIdRef.current = null;
        setChat([]);
        apiFetch('/api/auth/me').then(setUser).catch(() => {});
    }, [game, hub]);

    if (!authChecked) {
        return (
            <div className="app-shell">
                <div className="auth-stage">
                    <div className="connecting-card">
                        <CrestLogo size={46} />
                        <strong>Loading HexSettlers…</strong>
                        <span className="connecting-spinner" aria-hidden="true" />
                    </div>
                </div>
            </div>
        );
    }

    if (!user || !hub) {
        return (
            <div className="app-shell">
                {user ? (
                    <div className="auth-stage">
                        <div className="connecting-card">
                            <CrestLogo size={48} />
                            {connPhase === 'error' ? (
                                <>
                                    <strong>Connection Interrupted</strong>
                                    <p className="connecting-sub">{connError}</p>
                                    <div className="connecting-actions">
                                        <button type="button" className="btn-amber" onClick={retryConnection}>
                                            <RefreshIcon size={15} /> Retry Connection
                                        </button>
                                        <button type="button" className="wood-btn" onClick={logout}>
                                            <LogOutIcon size={15} /> Sign Out
                                        </button>
                                    </div>
                                </>
                            ) : (
                                <>
                                    <strong>
                                        {pendingQuickBotRef.current
                                            ? 'Preparing your island match…'
                                            : 'Connecting to island server…'}
                                    </strong>
                                    <span className="connecting-spinner" aria-hidden="true" />
                                    {connPhase === 'waking' && (
                                        <p className="connecting-sub">
                                            Waking up island server — free hosting can take 20–40s on cold start.
                                        </p>
                                    )}
                                    <div className="connecting-actions">
                                        <button type="button" className="wood-btn sm" onClick={logout}>
                                            <LogOutIcon size={14} /> Sign Out
                                        </button>
                                    </div>
                                </>
                            )}
                        </div>
                    </div>
                ) : (
                    <AuthView
                        onAuthenticated={handleAuthenticated}
                        onPlayAsGuest={handlePlayAsGuest}
                        initialMode={authInitialMode}
                        resolvedTheme={resolvedTheme}
                        onToggleTheme={toggleTheme}
                    />
                )}
                {toast && <div className="toast-bar">{toast}</div>}
            </div>
        );
    }

    return (
        <div className="app-shell">
            {game ? (
                game.phase === 'GameOver' && !inspectBoard ? (
                    <ScoreboardView
                        game={game}
                        user={user}
                        onRematch={handleRematch}
                        onLeave={handleLeaveGame}
                        onViewBoard={() => setInspectBoard(true)}
                        onCreateAccount={user?.isGuest ? handleUpgradeGuest : null}
                    />
                ) : (
                    <GameView
                        game={game}
                        user={user}
                        hub={hub}
                        chat={chat}
                        onError={showToast}
                        onRematch={handleRematch}
                        onLeave={handleLeaveGame}
                        onShowScoreboard={game.phase === 'GameOver' ? () => setInspectBoard(false) : null}
                    />
                )
            ) : (
                <LobbyView
                    user={user}
                    hub={hub}
                    lobby={lobby}
                    publicLobbies={publicLobbies}
                    queueStatus={queueStatus}
                    friendsData={friendsData}
                    refreshFriends={refreshFriends}
                    onAccountUpdated={handleAccountUpdated}
                    onCreateAccount={user?.isGuest ? handleUpgradeGuest : null}
                    onLogout={logout}
                    resolvedTheme={resolvedTheme}
                    onToggleTheme={toggleTheme}
                    invite={invite}
                    onAcceptInvite={() => {
                        if (invite) hub.invoke('JoinLobby', invite.lobbyId).catch(() => {});
                        setInvite(null);
                    }}
                    onDismissInvite={() => setInvite(null)}
                />
            )}

            {toast && <div className="toast-bar">{toast}</div>}
        </div>
    );
}
