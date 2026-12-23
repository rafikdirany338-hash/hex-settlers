import React, { useEffect, useState, useCallback } from 'react';
import { apiFetch, createHubConnection } from './api.js';
import AuthView from './components/AuthView.jsx';
import LobbyView from './components/LobbyView.jsx';
import GameView from './components/GameView.jsx';
import { CrestLogo } from './components/Icons.jsx';

export default function App() {
    const [authChecked, setAuthChecked] = useState(false);
    const [user, setUser] = useState(null);
    const [hub, setHub] = useState(null);
    const [lobby, setLobby] = useState(null);
    const [publicLobbies, setPublicLobbies] = useState([]);
    const [queueStatus, setQueueStatus] = useState({ inQueue: false, playerCount: 0, queueSize: 0 });
    const [friendsData, setFriendsData] = useState({ friends: [], incoming: [], outgoing: [] });
    const [invite, setInvite] = useState(null);
    const [game, setGame] = useState(null);
    const [chat, setChat] = useState([]);
    const [toast, setToast] = useState('');

    const showToast = useCallback((msg) => {
        setToast(msg);
        setTimeout(() => setToast((cur) => (cur === msg ? '' : cur)), 3800);
    }, []);

    const refreshFriends = useCallback(async () => {
        try { setFriendsData(await apiFetch('/api/friends')); } catch { /* ignore */ }
    }, []);

    // Probe HttpOnly session cookie once on mount
    useEffect(() => {
        let active = true;
        (async () => {
            try {
                const me = await apiFetch('/api/auth/me');
                if (active) setUser(me);
            } catch {
                if (active) setUser(null);
            } finally {
                if (active) setAuthChecked(true);
            }
        })();
        return () => { active = false; };
    }, []);

    // Connect SignalR hub whenever a user is authenticated
    const userId = user?.id ?? null;
    useEffect(() => {
        if (!userId) {
            setHub(null);
            return;
        }
        let active = true;
        let conn;

        (async () => {
            try {
                await refreshFriends();
                if (!active) return;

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
                    setGame(view);
                    if (view) {
                        setInvite(null);
                        setLobby(null);
                    }
                });

                await conn.start();
                if (active) setHub(conn);
            } catch {
                if (active) showToast('Unable to connect to real-time server.');
            }
        })();

        return () => {
            active = false;
            if (conn) conn.stop();
        };
    }, [userId, refreshFriends, showToast]);

    function handleAuthenticated(newUser) {
        setUser(newUser);
        setAuthChecked(true);
    }

    function logout() {
        apiFetch('/api/auth/logout', { method: 'POST' }).catch(() => { /* ignore */ });
        setUser(null);
        setGame(null);
        setLobby(null);
        setChat([]);
        setInvite(null);
        setQueueStatus({ inQueue: false, playerCount: 0, queueSize: 0 });
        if (hub) hub.stop();
        setHub(null);
    }

    if (!authChecked) {
        return (
            <div className="app-shell">
                <div className="auth-stage">
                    <div className="connecting-card">
                        <CrestLogo size={42} />
                        <strong>Loading…</strong>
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
                            <CrestLogo size={42} />
                            <strong>Connecting to island server…</strong>
                        </div>
                    </div>
                ) : (
                    <AuthView onAuthenticated={handleAuthenticated} />
                )}
            </div>
        );
    }

    return (
        <div className="app-shell">
            {/* Show main wood topbar in Lobby; GameView renders its own integrated tabletop bar */}
            {!game && (
                <header className="lobby-topbar">
                    <div className="row" style={{ gap: '0.6rem' }}>
                        <CrestLogo size={34} />
                        <span className="brand-wordmark sm">HexSettlers</span>
                    </div>
                    <div className="row" style={{ gap: '0.6rem' }}>
                        <span className="topbar-user">{user.username}</span>
                        <button className="wood-btn sm" onClick={logout}>Log Out</button>
                    </div>
                </header>
            )}

            {invite && !game && (
                <div className="invite-banner">
                    <span>
                        <strong>{invite.fromUsername}</strong> invited you to <strong>{invite.lobbyName}</strong> ({invite.maxPlayers}P)
                    </span>
                    <div className="row" style={{ gap: '0.45rem' }}>
                        <button className="btn-amber sm" onClick={() => { hub.invoke('JoinLobby', invite.lobbyId); setInvite(null); }}>Join Table</button>
                        <button className="wood-btn sm" onClick={() => setInvite(null)}>Dismiss</button>
                    </div>
                </div>
            )}

            {game ? (
                <GameView
                    game={game}
                    hub={hub}
                    chat={chat}
                    onLeave={() => { hub.invoke('LeaveActiveGame', game.gameId); setGame(null); setChat([]); apiFetch('/api/auth/me').then(setUser).catch(() => {}); }}
                />
            ) : (
                <LobbyView
                    user={user}
                    hub={hub}
                    lobby={lobby}
                    publicLobbies={publicLobbies}
                    queueStatus={queueStatus}
                    friendsData={friendsData}
                    refreshFriends={refreshFriends}
                />
            )}

            {toast && <div className="toast-bar">{toast}</div>}
        </div>
    );
}
