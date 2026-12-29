import React, { useEffect, useMemo, useState } from 'react';
import {
    CrestLogo,
    CrownIcon,
    TrophyIcon,
    ShieldIcon,
    PathIcon,
    SwordIcon,
    PieceIcon,
    ClockIcon,
    RefreshIcon,
    EyeIcon,
    LogOutIcon,
    VolumeOnIcon,
    VolumeOffIcon,
    SunIcon,
    MoonIcon,
    UserPlusIcon
} from './Icons.jsx';
import { isMuted, toggleMute, playVictory, playDefeat } from '../sound.js';
import { getResolvedTheme, toggleTheme } from '../theme.js';
import SettlerAvatar, { SettlerPortrait } from './SettlerAvatar.jsx';
import './podium-fx.css';

const fanfarePlayedGames = new Set();

const CONFETTI_PIECES = [
    { x: '6%', delay: '0s', dur: '3.2s', rot: '260deg', col: '#f2cf70' },
    { x: '12%', delay: '0.35s', dur: '3.6s', rot: '-220deg', col: '#d4463a' },
    { x: '18%', delay: '0.15s', dur: '3.0s', rot: '310deg', col: '#2e9e63' },
    { x: '24%', delay: '0.5s', dur: '3.9s', rot: '-180deg', col: '#fbf7ef' },
    { x: '30%', delay: '0.08s', dur: '3.4s', rot: '240deg', col: '#f2c357' },
    { x: '36%', delay: '0.42s', dur: '3.1s', rot: '-290deg', col: '#c98316' },
    { x: '42%', delay: '0.22s', dur: '3.7s', rot: '200deg', col: '#f2cf70' },
    { x: '48%', delay: '0.6s', dur: '3.3s', rot: '-250deg', col: '#d4463a' },
    { x: '54%', delay: '0.12s', dur: '3.8s', rot: '280deg', col: '#fbf7ef' },
    { x: '60%', delay: '0.46s', dur: '3.2s', rot: '-210deg', col: '#2e9e63' },
    { x: '66%', delay: '0.28s', dur: '3.5s', rot: '300deg', col: '#f2c357' },
    { x: '72%', delay: '0.05s', dur: '4.0s', rot: '-260deg', col: '#c98316' },
    { x: '78%', delay: '0.38s', dur: '3.1s', rot: '230deg', col: '#f2cf70' },
    { x: '84%', delay: '0.18s', dur: '3.6s', rot: '-280deg', col: '#d4463a' },
    { x: '90%', delay: '0.55s', dur: '3.3s', rot: '190deg', col: '#2e9e63' },
    { x: '94%', delay: '0.25s', dur: '3.9s', rot: '-240deg', col: '#fbf7ef' },
    { x: '27%', delay: '0.68s', dur: '3.4s', rot: '220deg', col: '#f2cf70' },
    { x: '75%', delay: '0.62s', dur: '3.5s', rot: '-200deg', col: '#f2c357' }
];

function totalVp(p) {
    return p?.privateVp ?? p?.publicVp ?? 0;
}

function roadsBuilt(p) {
    return Math.max(0, 15 - (p?.remainingRoads ?? 15));
}

function botTierLabel(diff) {
    if (diff === 0 || diff === 'Easy') return 'Rookie';
    if (diff === 1 || diff === 'Medium') return 'Intermediate';
    if (diff === 2 || diff === 'Hard') return 'Expert';
    return 'Bot';
}

function rankOrdinal(rank) {
    if (rank === 1) return '1ST';
    if (rank === 2) return '2ND';
    if (rank === 3) return '3RD';
    return `${rank}TH`;
}

export default function ScoreboardView({ game, user, onRematch, onLeave, onViewBoard, onCreateAccount }) {
    const [muted, setMutedState] = useState(() => isMuted());
    const [resolvedTheme, setResolvedTheme] = useState(() => getResolvedTheme());
    const [rematching, setRematching] = useState(false);

    useEffect(() => {
        const sync = () => setResolvedTheme(getResolvedTheme());
        window.addEventListener('hexsettlers-theme-change', sync);
        return () => window.removeEventListener('hexsettlers-theme-change', sync);
    }, []);

    const ranked = useMemo(() => {
        return [...(game?.players || [])].sort((a, b) => {
            if (a.seat === game.winnerSeat) return -1;
            if (b.seat === game.winnerSeat) return 1;
            const vpDiff = totalVp(b) - totalVp(a);
            if (vpDiff !== 0) return vpDiff;
            const cityDiff = (b.cityCount ?? 0) - (a.cityCount ?? 0);
            if (cityDiff !== 0) return cityDiff;
            const settleDiff = (b.settlementCount ?? 0) - (a.settlementCount ?? 0);
            if (settleDiff !== 0) return settleDiff;
            return (b.longestRoadLength ?? 0) - (a.longestRoadLength ?? 0);
        });
    }, [game?.players, game?.winnerSeat]);

    const winner = ranked[0];
    const isWinner = game.winnerSeat === game.mySeat;
    const myRank = ranked.findIndex((p) => p.seat === game.mySeat) + 1;
    const myPlayer = ranked.find((p) => p.seat === game.mySeat);

    useEffect(() => {
        setRematching(false);
    }, [game.gameId]);

    useEffect(() => {
        if (!game?.gameId || fanfarePlayedGames.has(game.gameId)) return;
        fanfarePlayedGames.add(game.gameId);
        if (isWinner) {
            playVictory();
        } else {
            playDefeat();
        }
    }, [game?.gameId, isWinner]);

    function handleRematchClick() {
        if (!onRematch || rematching) return;
        setRematching(true);
        onRematch();
        setTimeout(() => setRematching(false), 4000);
    }

    const lrPlayer = game.players.find((p) => p.seat === game.longestRoadSeat);
    const laPlayer = game.players.find((p) => p.seat === game.largestArmySeat);
    const masterBuilder = ranked.reduce((best, p) => {
        const count = (p.settlementCount ?? 0) + (p.cityCount ?? 0) + roadsBuilt(p);
        if (!best || count > best.count) return { player: p, count };
        return best;
    }, null);

    // Podium visual order: 2nd, 1st, 3rd for 3+ players; 1st, 2nd for 2 players
    const podiumSlots = ranked.length >= 3
        ? [
            { player: ranked[1], rank: 2 },
            { player: ranked[0], rank: 1 },
            { player: ranked[2], rank: 3 }
        ]
        : ranked.map((player, idx) => ({ player, rank: idx + 1 }));

    const fourthPlace = ranked.length > 3 ? ranked.slice(3) : [];

    return (
        <div className="scoreboard-page">
            {isWinner && (
                <div className="confetti-layer" aria-hidden="true">
                    {CONFETTI_PIECES.map((c, idx) => (
                        <span
                            key={idx}
                            className="confetti-piece"
                            style={{
                                '--x': c.x,
                                '--delay': c.delay,
                                '--dur': c.dur,
                                '--rot': c.rot,
                                '--col': c.col
                            }}
                        />
                    ))}
                </div>
            )}

            <header className="scoreboard-topbar">
                <div className="scoreboard-topbar-left">
                    <CrestLogo size={30} />
                    <span className="brand-wordmark sm">HexSettlers</span>
                    <span className="scoreboard-tag">Match Results</span>
                </div>
                <div className="scoreboard-topbar-right">
                    <button
                        type="button"
                        className="wood-btn sm icon-only-btn"
                        onClick={toggleTheme}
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
                    <button type="button" className="wood-btn sm" onClick={onLeave}>
                        <LogOutIcon size={14} />
                        <span className="hide-xs">Return to Lobby</span>
                    </button>
                </div>
            </header>

            <main className="scoreboard-main">
                <section className={`scoreboard-hero ${isWinner ? 'is-winner' : ''}`}>
                    <div className="scoreboard-crest-ring">
                        {isWinner ? <CrownIcon size={44} /> : <TrophyIcon size={38} />}
                    </div>
                    <span className="scoreboard-kicker">
                        {isWinner ? 'Victory • Island Conquered' : 'Match Complete'}
                    </span>
                    <h1 className="scoreboard-title">
                        {isWinner ? 'You Claimed the Island!' : `${winner?.name || 'Settler'} Wins!`}
                    </h1>
                    <p className="scoreboard-subtitle">
                        {isWinner
                            ? `1st Place • ${totalVp(winner)} Victory Points • ${game.turnNumber} Turns`
                            : `You placed #${myRank} with ${totalVp(myPlayer)} VP • ${game.turnNumber} Turns`}
                    </p>
                </section>

                <section className={`podium-stage ${ranked.length < 3 ? 'podium-two' : ''}`} aria-label="Winner Podium">
                    {podiumSlots.map(({ player: p, rank }) => {
                        const hasLR = game.longestRoadSeat === p.seat;
                        const hasLA = game.largestArmySeat === p.seat;
                        const vpCards = p.vpCardCount ?? 0;
                        return (
                            <div key={p.seat} className={`podium-slot place-${rank}`}>
                                <div className="podium-top">
                                    <div className="podium-identity">
                                        <div className="podium-name-wrap">
                                            <span className="color-dot podium-seat-dot" style={{ background: p.color }} />
                                            <span className="podium-player-name">{p.name}</span>
                                            {p.isMe && <span className="podium-role-tag is-me">You</span>}
                                            {!p.isMe && p.isBot && (
                                                <span className="podium-role-tag">{botTierLabel(p.botDifficulty)}</span>
                                            )}
                                        </div>
                                        <div className="podium-vp-pill">
                                            <ShieldIcon size={14} fill="#f3c64f" />
                                            <span>{totalVp(p)} VP</span>
                                        </div>
                                    </div>
                                    <div className="podium-avatar-stage">
                                        {rank === 1 && (
                                            <span className="podium-crown" aria-hidden="true">
                                                <CrownIcon size={28} />
                                            </span>
                                        )}
                                        <SettlerAvatar
                                            avatarId={p.avatarId}
                                            seatIndex={p.seat}
                                            isBot={p.isBot}
                                            botDifficulty={p.botDifficulty}
                                            isLeader={rank === 1}
                                            size={rank === 1 ? 86 : 70}
                                        />
                                    </div>
                                </div>
                                <div className="podium-pedestal">
                                    <span className="podium-rank-label">{rankOrdinal(rank)}</span>
                                    {(hasLR || hasLA || vpCards > 0) && (
                                        <div className="podium-awards">
                                            {hasLR && <span className="podium-award-chip">Longest Road +2</span>}
                                            {hasLA && <span className="podium-award-chip">Largest Force +2</span>}
                                            {vpCards > 0 && <span className="podium-award-chip">Honor +{vpCards}</span>}
                                        </div>
                                    )}
                                </div>
                            </div>
                        );
                    })}
                </section>

                {fourthPlace.length > 0 && (
                    <div className="podium-fourth-list">
                        {fourthPlace.map((p, i) => {
                            const hasLR = game.longestRoadSeat === p.seat;
                            const hasLA = game.largestArmySeat === p.seat;
                            const vpCards = p.vpCardCount ?? 0;
                            return (
                                <div key={p.seat} className="podium-fourth-strip">
                                    <div className="podium-fourth-left">
                                        <span className="podium-fourth-rank">#{i + 4}</span>
                                        <span className="scoreboard-portrait-wrap" style={{ '--seat-color': p.color }}>
                                            <SettlerPortrait
                                                avatarId={p.avatarId}
                                                seatIndex={p.seat}
                                                isBot={p.isBot}
                                                botDifficulty={p.botDifficulty}
                                                size={32}
                                                className="scoreboard-portrait"
                                            />
                                            <span className="color-dot scoreboard-seat-dot" style={{ background: p.color }} />
                                        </span>
                                        <strong>{p.name}</strong>
                                        {p.isMe && <span className="podium-role-tag is-me">You</span>}
                                        {!p.isMe && p.isBot && (
                                            <span className="podium-role-tag">{botTierLabel(p.botDifficulty)}</span>
                                        )}
                                    </div>
                                    <div className="podium-fourth-right">
                                        {hasLR && <span className="podium-award-chip subtle">LR +2</span>}
                                        {hasLA && <span className="podium-award-chip subtle">LF +2</span>}
                                        {vpCards > 0 && <span className="podium-award-chip subtle">Honor +{vpCards}</span>}
                                        <span className="vp-badge">
                                            <ShieldIcon size={13} fill="#f3c64f" />
                                            <span>{totalVp(p)} VP</span>
                                        </span>
                                    </div>
                                </div>
                            );
                        })}
                    </div>
                )}

                <section className="scoreboard-actions">
                    {onRematch && (
                        <button
                            type="button"
                            className="btn-amber scoreboard-btn-lg"
                            disabled={rematching}
                            onClick={handleRematchClick}
                        >
                            <RefreshIcon size={16} />
                            <span>{rematching ? 'Starting Rematch…' : 'Play Again'}</span>
                        </button>
                    )}
                    {onViewBoard && (
                        <button type="button" className="wood-btn scoreboard-btn-sec" onClick={onViewBoard}>
                            <EyeIcon size={15} />
                            <span>View Final Board</span>
                        </button>
                    )}
                    <button type="button" className="wood-btn scoreboard-btn-sec" onClick={onLeave}>
                        <LogOutIcon size={15} />
                        <span>Return to Lobby</span>
                    </button>
                </section>

                {user?.isGuest && onCreateAccount && (
                    <section className="podium-guest-banner" aria-label="Save Your Career Stats">
                        <div className="podium-guest-copy">
                            <span className="podium-guest-emblem" aria-hidden="true">
                                <CrownIcon size={20} />
                            </span>
                            <p className="podium-guest-text">
                                <strong>Playing as Guest</strong> — Create a free account to save your career stats, earn medals, and play with friends!
                            </p>
                        </div>
                        <button
                            type="button"
                            className="btn-amber podium-guest-cta"
                            onClick={onCreateAccount}
                        >
                            <UserPlusIcon size={16} />
                            <span>Create Free Account</span>
                        </button>
                    </section>
                )}

                <section className="scoreboard-highlights" aria-label="Match Highlights">
                    <div className="highlight-card">
                        <span className="highlight-icon"><PathIcon size={18} /></span>
                        <div className="highlight-body">
                            <span className="highlight-label">Longest Road</span>
                            <strong>{lrPlayer ? lrPlayer.name : 'Unclaimed'}</strong>
                            <span className="highlight-meta">
                                {lrPlayer ? `${lrPlayer.longestRoadLength ?? 0} roads` : 'Min. 5 connected'}
                            </span>
                        </div>
                    </div>

                    <div className="highlight-card">
                        <span className="highlight-icon"><SwordIcon size={18} /></span>
                        <div className="highlight-body">
                            <span className="highlight-label">Largest Force</span>
                            <strong>{laPlayer ? laPlayer.name : 'Unclaimed'}</strong>
                            <span className="highlight-meta">
                                {laPlayer ? `${laPlayer.playedKnights ?? 0} knights` : 'Min. 3 knights'}
                            </span>
                        </div>
                    </div>

                    <div className="highlight-card">
                        <span className="highlight-icon">
                            <PieceIcon type="city" color={masterBuilder?.player?.color || '#c98316'} size={18} />
                        </span>
                        <div className="highlight-body">
                            <span className="highlight-label">Master Builder</span>
                            <strong>{masterBuilder?.player?.name || '—'}</strong>
                            <span className="highlight-meta">
                                {masterBuilder ? `${masterBuilder.count} built` : 'No pieces'}
                            </span>
                        </div>
                    </div>

                    <div className="highlight-card">
                        <span className="highlight-icon"><ClockIcon size={17} /></span>
                        <div className="highlight-body">
                            <span className="highlight-label">Match Length</span>
                            <strong>{game.turnNumber} Turns</strong>
                            <span className="highlight-meta">{game.players.length} Settlers</span>
                        </div>
                    </div>
                </section>

                <section className="parchment-panel scoreboard-breakdown-card">
                    <div className="panel-header-bar compact">
                        <h2 className="panel-heading sm">Score Breakdown</h2>
                        <span className="muted-ink">All hidden Honor cards revealed</span>
                    </div>

                    <div className="score-table" role="table" aria-label="Detailed Score Breakdown">
                        <div className="score-row score-head" role="row">
                            <span role="columnheader">Rank</span>
                            <span role="columnheader">Player</span>
                            <span role="columnheader">Settle</span>
                            <span role="columnheader">Cities</span>
                            <span role="columnheader">Roads</span>
                            <span role="columnheader">Knights</span>
                            <span role="columnheader">Honor</span>
                            <span role="columnheader" className="align-right">Total</span>
                        </div>
                        {ranked.map((p, idx) => {
                            const hasLR = game.longestRoadSeat === p.seat;
                            const hasLA = game.largestArmySeat === p.seat;
                            const builtRoads = roadsBuilt(p);
                            return (
                                <div
                                    key={p.seat}
                                    className={`score-row ${idx === 0 ? 'is-leader' : ''} ${p.isMe ? 'is-me' : ''}`}
                                    role="row"
                                >
                                    <span className="score-cell score-rank" role="cell">#{idx + 1}</span>
                                    <span className="score-cell score-player" role="cell">
                                        <span className="scoreboard-portrait-wrap sm" style={{ '--seat-color': p.color }}>
                                            <SettlerPortrait
                                                avatarId={p.avatarId}
                                                seatIndex={p.seat}
                                                isBot={p.isBot}
                                                botDifficulty={p.botDifficulty}
                                                size={28}
                                                className="scoreboard-portrait"
                                            />
                                            <span className="color-dot scoreboard-seat-dot" style={{ background: p.color }} />
                                        </span>
                                        <strong>{p.name}</strong>
                                        {p.isMe && <span className="you-tag">You</span>}
                                        {!p.isMe && p.isBot && (
                                            <span className="score-bot-tag">{botTierLabel(p.botDifficulty)}</span>
                                        )}
                                    </span>
                                    <span className="score-cell score-num" data-label="Settle" role="cell">
                                        {p.settlementCount ?? 0}
                                    </span>
                                    <span className="score-cell score-num" data-label="Cities" role="cell">
                                        {p.cityCount ?? 0}
                                    </span>
                                    <span className="score-cell score-num" data-label="Roads" role="cell">
                                        <span>{builtRoads}</span>
                                        {hasLR && <span className="score-bonus-chip">LR +2</span>}
                                    </span>
                                    <span className="score-cell score-num" data-label="Knights" role="cell">
                                        <span>{p.playedKnights ?? 0}</span>
                                        {hasLA && <span className="score-bonus-chip">LF +2</span>}
                                    </span>
                                    <span className="score-cell score-num" data-label="Honor" role="cell">
                                        {p.vpCardCount ?? 0}
                                    </span>
                                    <span className="score-cell score-total align-right" data-label="Total" role="cell">
                                        <span className="vp-badge">
                                            <ShieldIcon size={13} fill="#f3c64f" />
                                            <span>{totalVp(p)} VP</span>
                                        </span>
                                    </span>
                                </div>
                            );
                        })}
                    </div>
                </section>
            </main>
        </div>
    );
}
