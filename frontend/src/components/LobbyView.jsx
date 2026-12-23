import React, { useState } from 'react';
import { apiFetch } from '../api.js';
import { CrownIcon, ShieldIcon, PieceIcon } from './Icons.jsx';

export default function LobbyView({
    user, hub, lobby, publicLobbies, queueStatus, friendsData, refreshFriends
}) {
    const [maxPlayers, setMaxPlayers] = useState(4);
    const [isPrivate, setIsPrivate] = useState(false);
    const [roomName, setRoomName] = useState('');
    const [botDiff, setBotDiff] = useState('Medium');
    const [friendInput, setFriendInput] = useState('');
    const [friendMsg, setFriendMsg] = useState('');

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

    const winRate = user.gamesPlayed > 0 ? Math.round((user.wins / user.gamesPlayed) * 100) : 0;

    return (
        <div className="lobby-stage">
            <div className="lobby-container">
                {/* Main Tabletop Hall */}
                <section className="parchment-panel">
                    <div className="panel-header-bar">
                        <div>
                            <h2 className="panel-heading">Harbor Hall</h2>
                            <span className="muted-ink">Choose a quick match or host a custom island table</span>
                        </div>
                        <div className="profile-stat-strip">
                            <span className="stat-chip"><CrownIcon size={14} /> <strong>{user.wins}</strong> Wins</span>
                            <span className="stat-chip"><ShieldIcon size={14} fill="#b68652" /> <strong>{user.gamesPlayed}</strong> Games</span>
                            <span className="stat-chip accent">{winRate}%</span>
                        </div>
                    </div>

                    {/* Active Lobby Room */}
                    {lobby ? (
                        <div className="active-room-card">
                            <div className="spread">
                                <div>
                                    <h3 className="room-title">{lobby.name}</h3>
                                    <div className="muted-ink">
                                        {lobby.isPrivate ? 'Private Table' : 'Public Table'} • Code: <strong>{lobby.lobbyId}</strong> • {lobby.slots.length}/{lobby.maxPlayers} seated
                                    </div>
                                </div>
                                <span className={`visibility-pill ${lobby.isPrivate ? 'private' : 'public'}`}>
                                    {lobby.isPrivate ? 'Private' : 'Public'}
                                </span>
                            </div>

                            <div className="seat-grid">
                                {Array.from({ length: lobby.maxPlayers }).map((_, idx) => {
                                    const s = lobby.slots[idx];
                                    const seatColors = ['#c94030', '#2b6cb0', '#d68910', '#2d7a4f'];
                                    return s ? (
                                        <div key={idx} className="seat-plaque filled">
                                            <span className="row">
                                                <PieceIcon type="settlement" color={seatColors[idx % seatColors.length]} size={20} />
                                                <div>
                                                    <strong className="seat-name">
                                                        {s.name} {idx === 0 && <CrownIcon size={13} />}
                                                    </strong>
                                                    <div className="seat-role">
                                                        {s.isBot ? `${s.botDifficulty} AI` : idx === 0 ? 'Table Host' : 'Player'}
                                                    </div>
                                                </div>
                                            </span>
                                            {lobby.hostUserId === user.id && idx > 0 && (
                                                <button className="wood-btn sm" onClick={() => hub.invoke('RemoveSlot', lobby.lobbyId, idx)}>Remove</button>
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
                                        <option value="Easy">Easy Bot</option>
                                        <option value="Medium">Medium Bot</option>
                                        <option value="Hard">Hard Bot</option>
                                    </select>
                                    <button className="wood-btn" onClick={() => hub.invoke('AddBot', lobby.lobbyId, botDiff)}>
                                        + Add Bot Seat
                                    </button>
                                </div>
                            )}

                            <div className="spread" style={{ marginTop: '0.35rem' }}>
                                <button className="btn-ruby" onClick={() => hub.invoke('LeaveLobby', lobby.lobbyId)}>Leave Table</button>
                                {lobby.hostUserId === user.id && (
                                    <button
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
                            {/* Quick Matchmaking Cards */}
                            <div className="parchment-subcard">
                                <div className="section-title">Quick Matchmaking</div>
                                {queueStatus.inQueue ? (
                                    <div className="queue-banner">
                                        <span className="queue-spinner" />
                                        <div style={{ flex: 1 }}>
                                            <strong>Searching {queueStatus.playerCount}-player match…</strong>
                                            <div className="muted-ink">{queueStatus.queueSize}/{queueStatus.playerCount} players ready</div>
                                        </div>
                                        <button className="btn-ruby sm" onClick={() => hub.invoke('LeaveMatchmaking')}>Cancel</button>
                                    </div>
                                ) : (
                                    <div className="mode-card-grid">
                                        {[
                                            { n: 2, title: '2P Duel', desc: 'Fast two-player island duel' },
                                            { n: 3, title: '3P Classic', desc: 'Balanced three-way island race' },
                                            { n: 4, title: '4P Classic', desc: 'Full bustling island table' }
                                        ].map(({ n, title, desc }) => (
                                            <button key={n} type="button" className="mode-tile" onClick={() => hub.invoke('JoinMatchmaking', n)}>
                                                <div className="mode-tile-top">
                                                    <span className="mode-badge">{n}P</span>
                                                    <PieceIcon type={n === 4 ? 'city' : 'settlement'} color={n === 2 ? '#b44c27' : n === 3 ? '#2d6a4f' : '#c98a12'} size={24} />
                                                </div>
                                                <strong>{title}</strong>
                                                <span>{desc}</span>
                                            </button>
                                        ))}
                                    </div>
                                )}
                            </div>

                            {/* Create Custom Table */}
                            <div className="parchment-subcard">
                                <div className="section-title">Host a Custom Table</div>
                                <div className="create-table-row">
                                    <input
                                        className="parchment-input"
                                        placeholder="Table name (optional)"
                                        value={roomName}
                                        onChange={(e) => setRoomName(e.target.value)}
                                        style={{ flex: 1, minWidth: 160 }}
                                    />
                                    <select className="parchment-select" value={maxPlayers} onChange={(e) => setMaxPlayers(Number(e.target.value))}>
                                        <option value={2}>2 Players</option>
                                        <option value={3}>3 Players</option>
                                        <option value={4}>4 Players</option>
                                    </select>
                                    <label className="check-pill">
                                        <input type="checkbox" checked={isPrivate} onChange={(e) => setIsPrivate(e.target.checked)} />
                                        <span>Private</span>
                                    </label>
                                    <button className="btn-amber" onClick={() => hub.invoke('CreateLobby', maxPlayers, isPrivate, roomName || null)}>
                                        Create Table
                                    </button>
                                </div>
                            </div>

                            {/* Open Public Tables */}
                            <div className="parchment-subcard">
                                <div className="spread">
                                    <div className="section-title">Open Public Tables</div>
                                    <span className="muted-ink">{publicLobbies.length} active</span>
                                </div>
                                {publicLobbies.length === 0 ? (
                                    <div className="empty-state">No open public tables right now — host one above or jump into matchmaking.</div>
                                ) : (
                                    <div className="drawer-stack">
                                        {publicLobbies.map((l) => (
                                            <div key={l.lobbyId} className="table-row">
                                                <div>
                                                    <strong>{l.name}</strong>
                                                    <div className="muted-ink">{l.slots.length}/{l.maxPlayers} players seated</div>
                                                </div>
                                                <button className="btn-emerald sm" onClick={() => hub.invoke('JoinLobby', l.lobbyId)}>Join Table</button>
                                            </div>
                                        ))}
                                    </div>
                                )}
                            </div>
                        </>
                    )}
                </section>

                {/* Friends Scroll Sidebar */}
                <aside className="parchment-panel">
                    <div className="panel-header-bar compact">
                        <h3 className="panel-heading sm">Friends ({friendsData.friends.length})</h3>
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
                        <div className="parchment-subcard">
                            <div className="section-title">Incoming Requests</div>
                            {friendsData.incoming.map((f) => (
                                <div key={f.friendshipId} className="table-row">
                                    <strong>{f.username}</strong>
                                    <div className="row" style={{ gap: '0.35rem' }}>
                                        <button className="btn-emerald sm" onClick={() => acceptFriend(f.friendshipId)}>Accept</button>
                                        <button className="wood-btn sm" onClick={() => removeFriend(f.friendshipId)}>Decline</button>
                                    </div>
                                </div>
                            ))}
                        </div>
                    )}

                    <div className="drawer-stack">
                        {friendsData.friends.length === 0 && (
                            <div className="empty-state">Add friends by username or email to invite them to your table.</div>
                        )}
                        {friendsData.friends.map((f) => (
                            <div key={f.friendshipId} className="table-row">
                                <span className="row" style={{ gap: '0.45rem' }}>
                                    <span className={`online-gem ${f.online ? 'on' : 'off'}`} />
                                    <strong>{f.username}</strong>
                                </span>
                                <div className="row" style={{ gap: '0.35rem' }}>
                                    {lobby && f.online && (
                                        <button className="btn-amber sm" onClick={() => hub.invoke('InviteFriend', lobby.lobbyId, f.userId)}>Invite</button>
                                    )}
                                    <button className="wood-btn sm" onClick={() => removeFriend(f.friendshipId)}>Remove</button>
                                </div>
                            </div>
                        ))}
                    </div>

                    {friendsData.outgoing.length > 0 && (
                        <div className="parchment-subcard">
                            <div className="section-title">Sent Requests</div>
                            {friendsData.outgoing.map((f) => (
                                <div key={f.friendshipId} className="table-row">
                                    <span className="muted-ink">{f.username} (pending)</span>
                                    <button className="wood-btn sm" onClick={() => removeFriend(f.friendshipId)}>Cancel</button>
                                </div>
                            ))}
                        </div>
                    )}
                </aside>
            </div>
        </div>
    );
}
