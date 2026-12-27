import React, { useState, useRef, useEffect } from 'react';
import { RES_META } from '../api.js';
import { ResourceIcon } from './Icons.jsx';
import './board-fx.css';

const DUST_VECTORS = [
    [15, -6],
    [9, -14],
    [-9, -14],
    [-15, -6],
    [-11, 10],
    [11, 10]
];

const COMPASS_TICKS = Array.from({ length: 24 }, (_, i) => i * 15);

const HARBOR_RATIO = {
    Any3To1: '3:1',
    Lumber: '2:1',
    Brick: '2:1',
    Wool: '2:1',
    Grain: '2:1',
    Ore: '2:1'
};

const OWNER_COLOR = (players, seat) =>
    players.find((p) => p.seat === seat)?.color || '#f8fafc';

function expandPolygon(poly, cx, cy, scale) {
    return poly.map((p) => `${(cx + (p.x - cx) * scale).toFixed(1)},${(cy + (p.y - cy) * scale).toFixed(1)}`).join(' ');
}

function TerrainArt({ terrain, cx, cy, id }) {
    const t = `translate(${cx.toFixed(1)}, ${cy.toFixed(1)})`;
    const flip = id % 2 === 0 ? 1 : -1;

    if (terrain === 'Forest') {
        return (
            <g transform={t}>
                <g transform={`scale(${flip}, 1)`}>
                    <ellipse cx="-24" cy="14" rx="16" ry="7" fill="#14432a" opacity="0.55" />
                    <ellipse cx="22" cy="18" rx="17" ry="7" fill="#14432a" opacity="0.55" />
                    <ellipse cx="0" cy="-14" rx="18" ry="8" fill="#14432a" opacity="0.45" />
                    {[[-26, -12, 0.85], [24, -10, 0.9], [-2, -26, 0.8]].map(([x, y, s], i) => (
                        <g key={i} transform={`translate(${x},${y}) scale(${s})`}>
                            <rect x="-2" y="14" width="4" height="7" fill="#4f3018" />
                            <polygon points="0,-16 12,2 6,2 14,15 -14,15 -6,2 -12,2" fill="#1d5f3a" stroke="#103620" strokeWidth="1.2" strokeLinejoin="round" />
                            <polygon points="0,-16 6,2 0,2 0,15 -14,15 -6,2 -12,2" fill="#2e8353" opacity="0.55" />
                        </g>
                    ))}
                    {[[-22, 18, 0.95], [24, 16, 0.92]].map(([x, y, s], i) => (
                        <g key={`f${i}`} transform={`translate(${x},${y}) scale(${s})`}>
                            <rect x="-2" y="13" width="4" height="6" fill="#4a2b14" />
                            <polygon points="0,-14 11,2 5,2 13,14 -13,14 -5,2 -11,2" fill="#236f45" stroke="#103620" strokeWidth="1.2" strokeLinejoin="round" />
                            <polygon points="0,-14 0,14 -13,14 -5,2 -11,2" fill="#3fa368" opacity="0.45" />
                        </g>
                    ))}
                </g>
            </g>
        );
    }

    if (terrain === 'Hills') {
        return (
            <g transform={t}>
                <g transform={`scale(${flip}, 1)`}>
                    <path d="M-56,12 Q-30,-22 -6,-10 T38,-18 L60,10 Z" fill="#9e3d1d" opacity="0.85" />
                    <path d="M-54,22 L-30,-14 Q-16,-24 -2,-10 L18,22 Z" fill="#c95b31" stroke="#6c270f" strokeWidth="1.1" />
                    <path d="M-30,-14 Q-20,-18 -14,-10 L-4,22 L-30,22 Z" fill="#df7a4f" opacity="0.45" />
                    <path d="M-40,10 Q-22,2 -6,12" fill="none" stroke="#852e12" strokeWidth="1.6" strokeLinecap="round" opacity="0.6" />
                    <path d="M-4,34 L22,-2 Q36,-10 52,18 L48,40 Z" fill="#b44a24" stroke="#6c270f" strokeWidth="1.1" />
                    <path d="M8,22 Q24,10 42,20" fill="none" stroke="#f0a07a" strokeWidth="1.5" strokeLinecap="round" opacity="0.45" />
                    <g transform="translate(-26, 22)" stroke="#5c210b" strokeWidth="0.9">
                        <rect x="-8" y="0" width="8" height="4.5" fill="#d96b43" />
                        <rect x="0" y="0" width="8" height="4.5" fill="#a8401e" />
                        <rect x="-4" y="-4.5" width="8" height="4.5" fill="#eb8a61" />
                    </g>
                </g>
            </g>
        );
    }

    if (terrain === 'Pasture') {
        return (
            <g transform={t}>
                <path d="M-60,8 Q-20,-18 20,2 T62,-6 L62,56 L-60,56 Z" fill="#77ae36" opacity="0.7" />
                <path d="M-60,26 Q-10,6 30,24 T62,18 L62,56 L-60,56 Z" fill="#639627" opacity="0.55" />
                {[[-30, -14], [18, -22], [32, 8], [-12, 32]].map(([x, y], i) => (
                    <path key={i} d={`M${x - 4},${y} Q${x - 2},${y - 6} ${x},${y} Q${x + 2},${y - 7} ${x + 4},${y}`} fill="none" stroke="#426b17" strokeWidth="1.4" strokeLinecap="round" />
                ))}
                {[[-24, 18, 0.95], [24, -10, 0.85], [26, 24, 0.72]].map(([x, y, s], i) => (
                    <g key={`sh${i}`} transform={`translate(${x},${y}) scale(${s})`}>
                        <ellipse cx="0" cy="4" rx="7.5" ry="2.5" fill="#3a6012" opacity="0.45" />
                        <circle cx="-4" cy="0" r="3.6" fill="#f8faf3" stroke="#4a3728" strokeWidth="0.8" />
                        <circle cx="0" cy="-2.2" r="4" fill="#ffffff" stroke="#4a3728" strokeWidth="0.8" />
                        <circle cx="4" cy="0" r="3.4" fill="#f1f5eb" stroke="#4a3728" strokeWidth="0.8" />
                        <ellipse cx="-6.5" cy="0.5" rx="2.3" ry="1.9" fill="#4a3728" />
                    </g>
                ))}
            </g>
        );
    }

    if (terrain === 'Fields') {
        return (
            <g transform={t}>
                <g transform={`rotate(${flip === 1 ? -14 : 14})`}>
                    {[-44, -28, -12, 4, 20, 36].map((y, i) => (
                        <rect key={i} x="-65" y={y} width="130" height="8" rx="4" fill={i % 2 === 0 ? '#c48f18' : '#f1c74f'} opacity="0.55" />
                    ))}
                </g>
                {[[-26, -14], [24, -18], [-28, 22], [26, 22]].map(([x, y], i) => (
                    <g key={i} transform={`translate(${x},${y})`} stroke="#7a5106" strokeWidth="1.1" strokeLinecap="round">
                        <line x1="0" y1="8" x2="-4" y2="-6" />
                        <line x1="0" y1="8" x2="0" y2="-9" />
                        <line x1="0" y1="8" x2="4" y2="-6" />
                        <ellipse cx="-4.5" cy="-6" rx="2" ry="3.6" transform="rotate(-22 -4.5 -6)" fill="#fae078" />
                        <ellipse cx="0" cy="-9" rx="2.1" ry="3.8" fill="#ffe78f" />
                        <ellipse cx="4.5" cy="-6" rx="2" ry="3.6" transform="rotate(22 4.5 -6)" fill="#f0be41" />
                    </g>
                ))}
            </g>
        );
    }

    if (terrain === 'Mountains') {
        return (
            <g transform={t}>
                <g transform={`scale(${flip}, 1)`}>
                    <polygon points="10,-36 48,20 -26,20" fill="#5b6b7d" stroke="#2d3845" strokeWidth="1.2" strokeLinejoin="round" />
                    <polygon points="10,-36 22,-18 14,-15 8,-20 2,-14 -4,-18" fill="#f1f5f9" />
                    <polygon points="10,-36 48,20 10,20" fill="#3a4757" opacity="0.45" />
                    <polygon points="-24,-22 10,30 -56,30" fill="#6d7e91" stroke="#2d3845" strokeWidth="1.2" strokeLinejoin="round" />
                    <polygon points="-24,-22 -14,-7 -20,-4 -26,-9 -32,-4 -35,-7" fill="#f8fafc" />
                    <polygon points="-24,-22 10,30 -24,30" fill="#3a4757" opacity="0.4" />
                    <polygon points="24,-4 52,34 -6,34" fill="#4f5f71" stroke="#2d3845" strokeWidth="1.1" strokeLinejoin="round" />
                    <polygon points="24,-4 33,9 26,12 20,7 15,10" fill="#e2e8f0" />
                    <polygon points="-20,26 -14,20 -10,27 -16,32" fill="#94a3b8" stroke="#1e293b" strokeWidth="0.9" />
                </g>
            </g>
        );
    }

    return (
        <g transform={t}>
            <path d="M-60,4 Q-20,-18 16,-4 T60,-12 L60,55 L-60,55 Z" fill="#d9b578" opacity="0.65" />
            <path d="M-60,26 Q-12,8 22,22 T60,12 L60,55 L-60,55 Z" fill="#c9a05d" opacity="0.55" />
            <path d="M-38,14 Q-10,6 18,16" fill="none" stroke="#f3dfb6" strokeWidth="1.6" opacity="0.6" />
            <g transform="translate(-28, -4)" stroke="#1e4425" strokeWidth="1.1" strokeLinecap="round">
                <path d="M0,12 V-6" stroke="#36753e" strokeWidth="4.2" />
                <path d="M0,3 H-6 V-2" fill="none" stroke="#36753e" strokeWidth="2.8" />
                <path d="M0,0 H6 V-4" fill="none" stroke="#36753e" strokeWidth="2.8" />
            </g>
            <g transform="translate(26, 22)">
                <path d="M0,8 Q-3,-4 -1,-10" fill="none" stroke="#6f4720" strokeWidth="2.6" strokeLinecap="round" />
                <path d="M-1,-10 Q-10,-12 -12,-5" fill="none" stroke="#3c7f3b" strokeWidth="2.2" strokeLinecap="round" />
                <path d="M-1,-10 Q7,-14 11,-6" fill="none" stroke="#4f994a" strokeWidth="2.2" strokeLinecap="round" />
                <path d="M-1,-10 Q-5,-17 3,-17" fill="none" stroke="#4f994a" strokeWidth="2" strokeLinecap="round" />
            </g>
        </g>
    );
}

function targetLabel(kind) {
    if (kind === 'hex') return 'Bandit';
    if (kind === 'city') return 'City';
    if (kind === 'edge') return 'Road';
    return 'Settlement';
}

function phaseInstruction(game, buildMode, isMyTurn, pending) {
    if (pending) {
        return `Tap ${targetLabel(pending.kind)} again to confirm`;
    }
    if (game.phase === 'GameOver') return 'Match complete';
    if (game.phase === 'Discard') {
        const discardSeats = game.pendingDiscardSeats || [];
        if (discardSeats.includes(game.mySeat))
            return 'Bandit rolled! Discard cards';
        const names = discardSeats
            .map((st) => game.players.find((p) => p.seat === st)?.name)
            .filter(Boolean)
            .join(', ');
        return names ? `Waiting for ${names} to discard…` : 'Waiting for discards…';
    }
    if (!isMyTurn) {
        const cur = game.players.find((p) => p.seat === game.currentSeat)?.name || 'Opponent';
        return `${cur}'s turn`;
    }
    switch (game.phase) {
        case 'SetupSettlement': return 'Tap a corner to preview settlement';
        case 'SetupRoad': return 'Tap an edge to preview road';
        case 'RollDice': return 'Roll the dice';
        case 'MoveRobber': return 'Tap a tile to move the bandit';
        case 'Steal': return 'Choose a rival to steal from';
        case 'RoadBuilding': return `Place ${game.freeRoadsRemaining} free road${game.freeRoadsRemaining === 1 ? '' : 's'}`;
        case 'MainTurn':
            if (buildMode === 'road') return 'Tap an edge to preview Road';
            if (buildMode === 'settlement') return 'Tap a corner to preview Settlement';
            if (buildMode === 'city') return 'Tap a settlement to preview City';
            return 'Build, trade, or end turn';
        default: return game.phase;
    }
}

export default function HexBoard({
    game, buildMode, onVertexClick, onEdgeClick, onHexClick
}) {
    const [zoom, setZoom] = useState(1);
    const [pan, setPan] = useState({ x: 0, y: 0 });
    const [pending, setPending] = useState(null); // { kind: 'vertex'|'city'|'edge'|'hex', id: number }
    const [payoutBadges, setPayoutBadges] = useState([]);
    const [rollGlow, setRollGlow] = useState(null); // { seq: number, hexIds: Set<number> }
    const [highlightAction, setHighlightAction] = useState(null);
    const [robberMoveSeq, setRobberMoveSeq] = useState(0);

    const pointersRef = useRef(new Map());
    const capturedRef = useRef(new Set());
    const gestureRef = useRef(null);
    const movedRef = useRef(false);
    const lastSeqRef = useRef(game.rollSequence ?? 0);
    const lastActionSeqRef = useRef(game.lastAction?.sequence ?? 0);
    const prevRobberHexRef = useRef(game.robberHexId);
    const prevGameIdRef = useRef(game.gameId);
    const payoutTimerRef = useRef(null);
    const rollGlowTimerRef = useRef(null);
    const actionTimerRef = useRef(null);

    const maxPanForZoom = (z) => Math.max(60, Math.min(320, Math.round(360 - 345 / z) + 80));
    const clampPan = (p, z) => {
        const m = maxPanForZoom(z);
        return { x: Math.max(-m, Math.min(m, p.x)), y: Math.max(-m, Math.min(m, p.y)) };
    };

    // Clear stale selection whenever turn, phase, or buildMode changes
    useEffect(() => {
        setPending(null);
    }, [game.phase, game.currentSeat, buildMode, game.turnNumber]);

    // Clear pending timeouts on unmount
    useEffect(() => () => {
        if (payoutTimerRef.current) clearTimeout(payoutTimerRef.current);
        if (rollGlowTimerRef.current) clearTimeout(rollGlowTimerRef.current);
        if (actionTimerRef.current) clearTimeout(actionTimerRef.current);
    }, []);

    // Reset transient FX state & tracking refs on rematch / match switch
    useEffect(() => {
        if (prevGameIdRef.current === game.gameId) return;
        prevGameIdRef.current = game.gameId;
        prevRobberHexRef.current = game.robberHexId;
        lastSeqRef.current = game.rollSequence ?? 0;
        lastActionSeqRef.current = game.lastAction?.sequence ?? 0;
        if (payoutTimerRef.current) { clearTimeout(payoutTimerRef.current); payoutTimerRef.current = null; }
        if (rollGlowTimerRef.current) { clearTimeout(rollGlowTimerRef.current); rollGlowTimerRef.current = null; }
        if (actionTimerRef.current) { clearTimeout(actionTimerRef.current); actionTimerRef.current = null; }
        setRobberMoveSeq(0);
        setRollGlow(null);
        setPayoutBadges([]);
        setHighlightAction(null);
    }, [game.gameId]);

    // Track Bandit movement so its landing hop & ripple play on every robber relocation
    useEffect(() => {
        if (game.robberHexId == null) return;
        if (prevRobberHexRef.current == null) {
            prevRobberHexRef.current = game.robberHexId;
            return;
        }
        if (prevRobberHexRef.current !== game.robberHexId) {
            prevRobberHexRef.current = game.robberHexId;
            setRobberMoveSeq((n) => n + 1);
        }
    }, [game.robberHexId]);

    // Highlight newly placed settlement/city/road or moved bandit on the board
    useEffect(() => {
        const act = game.lastAction;
        if (!act) {
            lastActionSeqRef.current = 0;
            setHighlightAction(null);
            return;
        }
        if (act.sequence != null) {
            if (act.sequence <= lastActionSeqRef.current) {
                lastActionSeqRef.current = act.sequence;
                return;
            }
            lastActionSeqRef.current = act.sequence;
        }
        if (act.vertexId == null && act.edgeId == null && act.hexId == null) return;

        if (actionTimerRef.current) clearTimeout(actionTimerRef.current);
        setHighlightAction(act);
        actionTimerRef.current = setTimeout(() => {
            setHighlightAction(null);
            actionTimerRef.current = null;
        }, 2600);
    }, [game.lastAction]);

    // Trigger ~1.4s golden hex pulse glow & ~1.6s floating resource pickup badges on each new dice roll
    useEffect(() => {
        const seq = game.rollSequence ?? 0;
        if (seq <= lastSeqRef.current) {
            if (seq < lastSeqRef.current) lastSeqRef.current = seq;
            return;
        }
        lastSeqRef.current = seq;

        const sum = (game.lastDie1 || 0) + (game.lastDie2 || 0);
        if (rollGlowTimerRef.current) {
            clearTimeout(rollGlowTimerRef.current);
            rollGlowTimerRef.current = null;
        }

        if (sum > 0 && sum !== 7 && game.phase !== 'SetupRollOrder' && game.lastAction?.kind !== 'RollForOrder') {
            const matchingHexIds = new Set(
                game.hexes
                    .filter((h) => h.numberToken === sum && h.id !== game.robberHexId)
                    .map((h) => h.id)
            );
            if (matchingHexIds.size > 0) {
                setRollGlow({ seq, hexIds: matchingHexIds });
                rollGlowTimerRef.current = setTimeout(() => {
                    setRollGlow(null);
                    rollGlowTimerRef.current = null;
                }, 1450);
            } else {
                setRollGlow(null);
            }
        } else {
            setRollGlow(null);
        }

        const list = Array.isArray(game.lastPayouts) ? game.lastPayouts : [];
        if (list.length === 0) return;

        const countsAtAnchor = new Map();
        const next = [];

        list.forEach((p, idx) => {
            const amount = p.amount ?? p.count ?? 0;
            if (!amount || !p.resource) return;

            const v = p.vertexId != null
                ? game.vertices.find((vert) => vert.id === p.vertexId)
                : null;
            const h = p.hexId != null
                ? game.hexes.find((hex) => hex.id === p.hexId)
                : null;

            let baseX = null;
            let baseY = null;
            if (v && h) {
                baseX = v.x * 0.78 + h.centerX * 0.22;
                baseY = v.y * 0.78 + h.centerY * 0.22;
            } else if (v) {
                baseX = v.x;
                baseY = v.y;
            } else if (h) {
                baseX = h.centerX;
                baseY = h.centerY;
            }
            if (baseX === null || baseY === null) return;

            const anchorKey = v ? `v-${v.id}` : `h-${h.id}`;
            const stackIdx = countsAtAnchor.get(anchorKey) || 0;
            countsAtAnchor.set(anchorKey, stackIdx + 1);

            next.push({
                key: `${seq}-${idx}-${anchorKey}-${p.resource}`,
                x: baseX,
                y: baseY - 16 - stackIdx * 24,
                resource: p.resource,
                amount,
                delayMs: Math.min(idx * 55, 220),
                color: p.seat != null ? OWNER_COLOR(game.players, p.seat) : '#facc15'
            });
        });

        if (next.length === 0) return;
        const maxDelay = next.reduce((m, item) => Math.max(m, item.delayMs), 0);
        if (payoutTimerRef.current) clearTimeout(payoutTimerRef.current);
        setPayoutBadges(next);
        payoutTimerRef.current = setTimeout(() => {
            setPayoutBadges([]);
            payoutTimerRef.current = null;
        }, 1660 + maxDelay);
    }, [game.rollSequence, game.lastDie1, game.lastDie2, game.robberHexId, game.phase, game.lastAction?.kind, game.lastPayouts, game.vertices, game.hexes, game.players]);

    const half = 345 / zoom;
    const viewBox = `${(pan.x - half).toFixed(1)} ${(pan.y - half).toFixed(1)} ${(half * 2).toFixed(1)} ${(half * 2).toFixed(1)}`;

    const isMyTurn = game.currentSeat === game.mySeat;
    const myColor = game.players.find((p) => p.seat === game.mySeat)?.color || '#facc15';
    const robberHex = game.hexes.find((h) => h.id === game.robberHexId);
    const robberHasChit = Boolean(robberHex && robberHex.terrain !== 'Desert' && robberHex.numberToken > 0);
    const robberX = robberHex ? robberHex.centerX + (robberHasChit ? 14 : 0) : 0;
    const robberY = robberHex ? robberHex.centerY + (robberHasChit ? -12 : 0) : 0;

    const validVertSet = new Set(
        isMyTurn && (game.phase === 'SetupSettlement' || (game.phase === 'MainTurn' && buildMode === 'settlement'))
            ? game.validVertexIds : []
    );
    const validCitySet = new Set(
        isMyTurn && game.phase === 'MainTurn' && buildMode === 'city'
            ? game.validCityVertexIds : []
    );
    const validEdgeSet = new Set(
        isMyTurn && (game.phase === 'SetupRoad' || game.phase === 'RoadBuilding' || (game.phase === 'MainTurn' && buildMode === 'road'))
            ? game.validEdgeIds : []
    );
    const validHexSet = new Set(
        isMyTurn && game.phase === 'MoveRobber' ? game.validRobberHexIds : []
    );

    function commitPending(target) {
        if (!target) return;
        setPending(null);
        if (target.kind === 'vertex') onVertexClick(target.id, false);
        else if (target.kind === 'city') onVertexClick(target.id, true);
        else if (target.kind === 'edge') onEdgeClick(target.id);
        else if (target.kind === 'hex') onHexClick(target.id);
    }

    function handleTargetTap(kind, id, ev) {
        if (ev) ev.stopPropagation();
        if (movedRef.current) return; // Ignore accidental tap at end of drag
        if (pending && pending.kind === kind && pending.id === id) {
            commitPending(pending);
        } else {
            setPending({ kind, id });
        }
    }

    function onWheel(e) {
        e.preventDefault();
        const delta = e.deltaY < 0 ? 0.14 : -0.14;
        setZoom((z) => {
            const nz = Math.max(0.75, Math.min(2.4, +(z + delta).toFixed(2)));
            setPan((p) => clampPan(p, nz));
            return nz;
        });
    }

    function pointerDistance(a, b) {
        return Math.hypot(a.x - b.x, a.y - b.y);
    }

    function onPointerDown(e) {
        pointersRef.current.set(e.pointerId, { x: e.clientX, y: e.clientY });
        movedRef.current = false;

        if (pointersRef.current.size === 1) {
            gestureRef.current = {
                mode: 'pan',
                startX: e.clientX,
                startY: e.clientY,
                px: pan.x,
                py: pan.y
            };
            const hitInteractive = e.target?.closest?.('[data-board-target]');
            if (!hitInteractive && !capturedRef.current.has(e.pointerId)) {
                try {
                    e.currentTarget.setPointerCapture(e.pointerId);
                    capturedRef.current.add(e.pointerId);
                } catch { /* ignore unsupported capture */ }
            }
        } else if (pointersRef.current.size === 2) {
            const [p1, p2] = Array.from(pointersRef.current.values());
            gestureRef.current = {
                mode: 'pinch',
                startDist: Math.max(10, pointerDistance(p1, p2)),
                startZoom: zoom
            };
            movedRef.current = true;
            for (const pid of pointersRef.current.keys()) {
                if (!capturedRef.current.has(pid)) {
                    try {
                        e.currentTarget.setPointerCapture(pid);
                        capturedRef.current.add(pid);
                    } catch { /* ignore unsupported capture */ }
                }
            }
        }
    }

    function onPointerMove(e) {
        if (!pointersRef.current.has(e.pointerId)) return;
        pointersRef.current.set(e.pointerId, { x: e.clientX, y: e.clientY });

        const g = gestureRef.current;
        if (!g) return;

        if (g.mode === 'pinch' && pointersRef.current.size >= 2) {
            const [p1, p2] = Array.from(pointersRef.current.values());
            const dist = pointerDistance(p1, p2);
            const nextZoom = Math.max(0.75, Math.min(2.4, +(g.startZoom * (dist / g.startDist)).toFixed(2)));
            setZoom(nextZoom);
            setPan((p) => clampPan(p, nextZoom));
            movedRef.current = true;
            return;
        }

        if (g.mode === 'pan' && pointersRef.current.size === 1) {
            const rawDx = e.clientX - g.startX;
            const rawDy = e.clientY - g.startY;
            if (Math.hypot(rawDx, rawDy) > 6) {
                movedRef.current = true;
                if (!capturedRef.current.has(e.pointerId)) {
                    try {
                        e.currentTarget.setPointerCapture(e.pointerId);
                        capturedRef.current.add(e.pointerId);
                    } catch { /* ignore unsupported capture */ }
                }
            }
            if (!movedRef.current) return;

            const rectW = Math.max(320, e.currentTarget.clientWidth);
            const rectH = Math.max(320, e.currentTarget.clientHeight);
            const scale = (half * 2) / Math.min(rectW, rectH);
            setPan(clampPan({ x: g.px - rawDx * scale, y: g.py - rawDy * scale }, zoom));
        }
    }

    function onPointerUp(e) {
        if (capturedRef.current.has(e.pointerId)) {
            capturedRef.current.delete(e.pointerId);
            try { e.currentTarget.releasePointerCapture(e.pointerId); } catch { /* ignore */ }
        }
        pointersRef.current.delete(e.pointerId);
        if (pointersRef.current.size === 0) {
            gestureRef.current = null;
        } else if (pointersRef.current.size === 1) {
            const [remaining] = Array.from(pointersRef.current.values());
            gestureRef.current = {
                mode: 'pan',
                startX: remaining.x,
                startY: remaining.y,
                px: pan.x,
                py: pan.y
            };
        }
    }

    function onOceanClick() {
        if (!movedRef.current && pending) setPending(null);
    }

    function resetCamera() {
        setZoom(1);
        setPan({ x: 0, y: 0 });
    }

    const hint = phaseInstruction(game, buildMode, isMyTurn, pending);

    return (
        <div
            className="board-pane"
            onWheel={onWheel}
            onPointerDown={onPointerDown}
            onPointerMove={onPointerMove}
            onPointerUp={onPointerUp}
            onPointerCancel={onPointerUp}
            onClick={onOceanClick}
        >
            {/* Subtle ocean phase ribbon */}
            <div className={`phase-ribbon ${isMyTurn ? 'my-turn' : ''} ${pending ? 'confirming' : ''}`}>
                <span className="phase-ribbon-dot" />
                <span>{hint}</span>
            </div>

            {/* Two-tap confirmation bar floating on board bottom */}
            {pending && (
                <div className="confirm-bar" onClick={(e) => e.stopPropagation()} onPointerDown={(e) => e.stopPropagation()}>
                    <button type="button" className="wood-btn sm" onClick={() => setPending(null)}>
                        ✕ Cancel
                    </button>
                    <button type="button" className="btn-emerald sm confirm-pulse" onClick={() => commitPending(pending)}>
                        ✓ Confirm {targetLabel(pending.kind)}
                    </button>
                </div>
            )}

            {/* Camera Controls */}
            <div className="zoom-controls" onPointerDown={(e) => e.stopPropagation()} onClick={(e) => e.stopPropagation()}>
                <button type="button" title="Zoom in" onClick={() => setZoom((z) => { const nz = Math.min(2.4, +(z + 0.25).toFixed(2)); setPan((p) => clampPan(p, nz)); return nz; })}>+</button>
                <button type="button" title="Zoom out" onClick={() => setZoom((z) => { const nz = Math.max(0.75, +(z - 0.25).toFixed(2)); setPan((p) => clampPan(p, nz)); return nz; })}>−</button>
                <button type="button" title="Reset view" onClick={resetCamera}>⌖</button>
            </div>

            <svg className="board-svg" viewBox={viewBox} preserveAspectRatio="xMidYMid meet">
                <defs>
                    <linearGradient id="hexForest" x1="0" y1="0" x2="0" y2="1">
                        <stop offset="0%" stopColor="#3c8d55" />
                        <stop offset="100%" stopColor="#1b5431" />
                    </linearGradient>
                    <linearGradient id="hexHills" x1="0" y1="0" x2="0" y2="1">
                        <stop offset="0%" stopColor="#da7647" />
                        <stop offset="100%" stopColor="#9c3f1d" />
                    </linearGradient>
                    <linearGradient id="hexPasture" x1="0" y1="0" x2="0" y2="1">
                        <stop offset="0%" stopColor="#a9d35b" />
                        <stop offset="100%" stopColor="#6a9e2b" />
                    </linearGradient>
                    <linearGradient id="hexFields" x1="0" y1="0" x2="0" y2="1">
                        <stop offset="0%" stopColor="#f6d260" />
                        <stop offset="100%" stopColor="#c7921a" />
                    </linearGradient>
                    <linearGradient id="hexMountains" x1="0" y1="0" x2="0" y2="1">
                        <stop offset="0%" stopColor="#94a3b8" />
                        <stop offset="100%" stopColor="#4f5f72" />
                    </linearGradient>
                    <linearGradient id="hexDesert" x1="0" y1="0" x2="0" y2="1">
                        <stop offset="0%" stopColor="#f0d9a8" />
                        <stop offset="100%" stopColor="#cfa763" />
                    </linearGradient>
                    <radialGradient id="chitGrad" cx="35%" cy="30%" r="75%">
                        <stop offset="0%" stopColor="#ffffff" />
                        <stop offset="100%" stopColor="#f4ece0" />
                    </radialGradient>
                    <linearGradient id="plinthSideGrad" gradientUnits="userSpaceOnUse" x1="0" y1="-250" x2="0" y2="260">
                        <stop offset="0%" stopColor="#6e4b25" />
                        <stop offset="55%" stopColor="#492e16" />
                        <stop offset="100%" stopColor="#26160a" />
                    </linearGradient>
                    <linearGradient id="plinthRimGrad" gradientUnits="userSpaceOnUse" x1="0" y1="-250" x2="0" y2="260">
                        <stop offset="0%" stopColor="#a87e49" />
                        <stop offset="100%" stopColor="#6a4722" />
                    </linearGradient>
                    <linearGradient id="sandTopGrad" gradientUnits="userSpaceOnUse" x1="0" y1="-245" x2="0" y2="255">
                        <stop offset="0%" stopColor="#f5e4b8" />
                        <stop offset="55%" stopColor="#e7cd95" />
                        <stop offset="100%" stopColor="#d1ad69" />
                    </linearGradient>
                    <radialGradient id="hexGoldGlow" cx="50%" cy="46%" r="60%">
                        <stop offset="0%" stopColor="#fff9c4" stopOpacity="0.56" />
                        <stop offset="58%" stopColor="#facc15" stopOpacity="0.3" />
                        <stop offset="100%" stopColor="#f59e0b" stopOpacity="0.08" />
                    </radialGradient>
                    <mask id="coastalWaveMask" maskUnits="userSpaceOnUse" x="-400" y="-400" width="800" height="800">
                        <rect x="-400" y="-400" width="800" height="800" fill="#ffffff" />
                        {game.hexes.map((h) => (
                            <polygon
                                key={`wm-${h.id}`}
                                points={expandPolygon(h.polygon, h.centerX, h.centerY, 1.215)}
                                fill="#000000"
                            />
                        ))}
                    </mask>
                    <filter id="pieceShadow" x="-40%" y="-40%" width="180%" height="180%">
                        <feDropShadow dx="0" dy="2.2" stdDeviation="1.8" floodColor="#100904" floodOpacity="0.55" />
                    </filter>
                    <filter id="islandGlow" x="-15%" y="-15%" width="130%" height="130%">
                        <feDropShadow dx="0" dy="8" stdDeviation="10" floodColor="#042436" floodOpacity="0.45" />
                    </filter>
                    <filter id="islandElevationShadow" x="-20%" y="-20%" width="140%" height="140%">
                        <feGaussianBlur in="SourceGraphic" stdDeviation="8.5" />
                    </filter>
                    <filter id="hexGoldenBloom" x="-25%" y="-25%" width="150%" height="150%">
                        <feDropShadow dx="0" dy="0" stdDeviation="4.2" floodColor="#fbbf24" floodOpacity="0.78" />
                    </filter>
                    {game.hexes.map((h) => (
                        <clipPath key={`cp-${h.id}`} id={`hex-clip-${h.id}`}>
                            <polygon points={h.polygon.map((p) => `${p.x.toFixed(1)},${p.y.toFixed(1)}`).join(' ')} />
                        </clipPath>
                    ))}
                </defs>

                {/* Decorative Nautical Chart Rings & Drifting Ocean Waves */}
                <g className="ocean-chart-layer" pointerEvents="none">
                    <circle cx="0" cy="0" r="295" fill="none" stroke="#d9f4fb" strokeWidth="1" strokeDasharray="8 10" />
                    <circle cx="0" cy="0" r="326" fill="none" stroke="#d9f4fb" strokeWidth="0.9" />
                    {[0, 45, 90, 135].map((deg) => (
                        <line
                            key={`rhumb-${deg}`}
                            x1="-332"
                            y1="0"
                            x2="332"
                            y2="0"
                            stroke="#d9f4fb"
                            strokeWidth="0.6"
                            opacity="0.32"
                            transform={`rotate(${deg})`}
                        />
                    ))}
                    {[[-275, -170], [260, -195], [-265, 165], [270, 140], [-145, -265], [140, 265], [-195, -225], [205, 225]].map(([wx, wy], idx) => (
                        <path
                            key={idx}
                            className={`ocean-wave-chevron ${idx % 2 === 1 ? 'ocean-wave-chevron--alt' : ''}`}
                            d={`M${wx - 18},${wy} Q${wx - 9},${wy - 5} ${wx},${wy} T${wx + 18},${wy}`}
                            fill="none"
                            stroke="#caf2fa"
                            strokeWidth="1.8"
                            strokeLinecap="round"
                        />
                    ))}
                </g>

                {/* Antique Cartographer Compass Rose Watermark (Lower-Left Ocean Corner) */}
                <g className="compass-rose-watermark" transform="translate(-266, 248) scale(0.76)" pointerEvents="none">
                    <circle r="44" fill="none" stroke="#f0d8a8" strokeWidth="1.25" />
                    <circle r="38" fill="none" stroke="#f0d8a8" strokeWidth="0.85" />
                    <circle r="32" fill="none" stroke="#d8b97c" strokeWidth="0.8" strokeDasharray="2.5 3.5" />
                    {COMPASS_TICKS.map((deg) => {
                        const major = deg % 90 === 0;
                        const mid = deg % 45 === 0;
                        const inner = major ? 35 : mid ? 37.5 : 40;
                        return (
                            <line
                                key={deg}
                                x1="0"
                                y1={-44}
                                x2="0"
                                y2={-inner}
                                stroke="#f0d8a8"
                                strokeWidth={major ? 1.4 : mid ? 1.05 : 0.7}
                                transform={`rotate(${deg})`}
                            />
                        );
                    })}
                    {/* Intercardinal points (NE, SE, SW, NW) */}
                    {[45, 135, 225, 315].map((deg) => (
                        <g key={`ic-${deg}`} transform={`rotate(${deg})`}>
                            <polygon points="0,-29 3.6,-5.5 0,0" fill="#e9cf98" opacity="0.85" />
                            <polygon points="0,-29 -3.6,-5.5 0,0" fill="#a88446" opacity="0.85" />
                        </g>
                    ))}
                    {/* Major cardinal points (N, E, S, W) with engraved light/shadow facets */}
                    {[0, 90, 180, 270].map((deg) => (
                        <g key={`card-${deg}`} transform={`rotate(${deg})`}>
                            <polygon points="0,-43 6.2,-7.5 0,0" fill="#f7e4b6" />
                            <polygon points="0,-43 -6.2,-7.5 0,0" fill="#b48d4a" />
                        </g>
                    ))}
                    <circle r="6" fill="#0d2b3d" stroke="#f0d8a8" strokeWidth="1.3" />
                    <circle r="2.6" fill="#f7e4b6" />
                    <text y="-49" textAnchor="middle" fontSize="11.5" fontWeight="800" fill="#f8ecd2" fontFamily="Cinzel, Georgia, serif">N</text>
                    <text x="51" y="4" textAnchor="middle" fontSize="9.5" fontWeight="700" fill="#e9cf98" fontFamily="Cinzel, Georgia, serif">E</text>
                    <text y="57" textAnchor="middle" fontSize="9.5" fontWeight="700" fill="#e9cf98" fontFamily="Cinzel, Georgia, serif">S</text>
                    <text x="-52" y="4" textAnchor="middle" fontSize="9.5" fontWeight="700" fill="#e9cf98" fontFamily="Cinzel, Georgia, serif">W</text>
                </g>

                {/* Animated Coastal Wave Rings & Shallow Reef Halo */}
                <g className="coastal-wave-ring coastal-wave-ring--a" mask="url(#coastalWaveMask)" pointerEvents="none">
                    {game.hexes.map((h) => (
                        <polygon
                            key={`wave-a-${h.id}`}
                            points={expandPolygon(h.polygon, h.centerX, h.centerY, 1.255)}
                            fill="var(--fx-wave-stroke)"
                        />
                    ))}
                </g>
                <g className="coastal-wave-ring coastal-wave-ring--b" mask="url(#coastalWaveMask)" pointerEvents="none">
                    {game.hexes.map((h) => (
                        <polygon
                            key={`wave-b-${h.id}`}
                            points={expandPolygon(h.polygon, h.centerX, h.centerY, 1.245)}
                            fill="var(--fx-wave-stroke)"
                        />
                    ))}
                </g>
                <g className="coastal-reef-halo" filter="url(#islandGlow)" pointerEvents="none">
                    {game.hexes.map((h) => (
                        <polygon key={`foam-${h.id}`} points={expandPolygon(h.polygon, h.centerX, h.centerY, 1.18)} fill="#7fd8e8" />
                    ))}
                </g>

                {/* 2.5D Carved-Board Elevation Shadow & Bevel Plinth */}
                <g className="island-elevation-shadow" transform="translate(0, 15)" filter="url(#islandElevationShadow)" pointerEvents="none">
                    {game.hexes.map((h) => (
                        <polygon key={`elev-shadow-${h.id}`} points={expandPolygon(h.polygon, h.centerX, h.centerY, 1.11)} fill="#02111c" />
                    ))}
                </g>
                <g transform="translate(0, 9.5)" pointerEvents="none">
                    {game.hexes.map((h) => (
                        <polygon
                            key={`plinth-base-${h.id}`}
                            points={expandPolygon(h.polygon, h.centerX, h.centerY, 1.102)}
                            fill="#1f1208"
                        />
                    ))}
                </g>
                <g transform="translate(0, 8.2)" pointerEvents="none">
                    {game.hexes.map((h) => (
                        <polygon
                            key={`plinth-side-${h.id}`}
                            points={expandPolygon(h.polygon, h.centerX, h.centerY, 1.095)}
                            fill="url(#plinthSideGrad)"
                        />
                    ))}
                </g>
                <g transform="translate(0, 3.8)" pointerEvents="none">
                    {game.hexes.map((h) => (
                        <polygon
                            key={`plinth-rim-${h.id}`}
                            points={expandPolygon(h.polygon, h.centerX, h.centerY, 1.092)}
                            fill="url(#plinthRimGrad)"
                        />
                    ))}
                </g>
                <g pointerEvents="none">
                    {game.hexes.map((h) => (
                        <polygon
                            key={`sand-edge-${h.id}`}
                            points={expandPolygon(h.polygon, h.centerX, h.centerY, 1.095)}
                            fill="#a17840"
                        />
                    ))}
                </g>
                <g pointerEvents="none">
                    {game.hexes.map((h) => (
                        <polygon
                            key={`sand-${h.id}`}
                            points={expandPolygon(h.polygon, h.centerX, h.centerY, 1.087)}
                            fill="url(#sandTopGrad)"
                        />
                    ))}
                </g>
                <g transform="translate(0, 2.2)" opacity="0.34" pointerEvents="none">
                    {game.hexes.map((h) => (
                        <polygon key={`hex-bed-${h.id}`} points={expandPolygon(h.polygon, h.centerX, h.centerY, 1.015)} fill="#2a180b" />
                    ))}
                </g>

                {/* Harbors */}
                {game.harbors.map((hb) => {
                    const va = game.vertices[hb.vertexA];
                    const vb = game.vertices[hb.vertexB];
                    const isGeneric = hb.type === 'Any3To1';
                    const ringCol = isGeneric ? '#c89b3c' : (RES_META[hb.type]?.color || '#c89b3c');
                    return (
                        <g key={hb.id} className="harbor-group">
                            <line x1={va.x} y1={va.y} x2={hb.badgeX} y2={hb.badgeY} stroke="#3b2416" strokeWidth="7" strokeLinecap="round" />
                            <line x1={va.x} y1={va.y} x2={hb.badgeX} y2={hb.badgeY} stroke="#b68652" strokeWidth="3.8" strokeLinecap="round" strokeDasharray="5 3" />
                            <line x1={vb.x} y1={vb.y} x2={hb.badgeX} y2={hb.badgeY} stroke="#3b2416" strokeWidth="7" strokeLinecap="round" />
                            <line x1={vb.x} y1={vb.y} x2={hb.badgeX} y2={hb.badgeY} stroke="#b68652" strokeWidth="3.8" strokeLinecap="round" strokeDasharray="5 3" />
                            <g transform={`translate(${hb.badgeX}, ${hb.badgeY})`} filter="url(#pieceShadow)">
                                <circle r="19" fill="#f7ebd2" stroke="#3b2416" strokeWidth="2.4" />
                                <circle r="15.5" fill="none" stroke={ringCol} strokeWidth="2.4" />
                                <g transform="translate(-10, -13)">
                                    <ResourceIcon type={isGeneric ? 'Any' : hb.type} size={20} />
                                </g>
                                <rect x="-13" y="5.5" width="26" height="12" rx="4" fill="#141c24" stroke={ringCol} strokeWidth="1.4" />
                                <text y="14.5" textAnchor="middle" fontSize="9" fontWeight="800" fill="#ffffff" fontFamily="Plus Jakarta Sans, system-ui, sans-serif">
                                    {HARBOR_RATIO[hb.type]}
                                </text>
                            </g>
                        </g>
                    );
                })}

                {/* Terrain Hex Tiles */}
                {game.hexes.map((h) => {
                    const pts = h.polygon.map((p) => `${p.x.toFixed(1)},${p.y.toFixed(1)}`).join(' ');
                    const innerPts = expandPolygon(h.polygon, h.centerX, h.centerY, 0.94);
                    const isHot = h.numberToken === 6 || h.numberToken === 8;
                    const isRollPulsing = Boolean(rollGlow && rollGlow.hexIds.has(h.id));
                    const canRob = validHexSet.has(h.id);
                    const isPendingHex = pending?.kind === 'hex' && pending.id === h.id;
                    const hasChit = h.terrain !== 'Desert' && h.numberToken > 0;
                    const robDx = hasChit ? 14 : 0;
                    const robDy = hasChit ? -12 : 0;
                    const pips = h.numberToken === 2 || h.numberToken === 12 ? 1
                        : h.numberToken === 3 || h.numberToken === 11 ? 2
                            : h.numberToken === 4 || h.numberToken === 10 ? 3
                                : h.numberToken === 5 || h.numberToken === 9 ? 4
                                    : isHot ? 5 : 0;

                    return (
                        <g
                            key={h.id}
                            data-board-target={canRob ? 'true' : undefined}
                            onClick={(ev) => { if (canRob) handleTargetTap('hex', h.id, ev); }}
                            style={{ cursor: canRob ? 'pointer' : 'default' }}
                        >
                            <polygon points={pts} fill={`url(#hex${h.terrain})`} stroke="#4f351e" strokeWidth="2.8" strokeLinejoin="round" />

                            <g clipPath={`url(#hex-clip-${h.id})`}>
                                <TerrainArt terrain={h.terrain} cx={h.centerX} cy={h.centerY} id={h.id} />
                            </g>

                            <polygon points={innerPts} fill="none" stroke="rgba(255,248,225,0.3)" strokeWidth="1.6" strokeLinejoin="round" pointerEvents="none" />

                            {isRollPulsing && (
                                <g key={`roll-glow-${rollGlow.seq}-${h.id}`} className="hex-roll-pulse" pointerEvents="none">
                                    <polygon points={pts} fill="url(#hexGoldGlow)" stroke="none" />
                                    <polygon
                                        points={innerPts}
                                        fill="none"
                                        stroke="#fde047"
                                        strokeWidth="4"
                                        strokeLinejoin="round"
                                        filter="url(#hexGoldenBloom)"
                                    />
                                </g>
                            )}

                            {canRob && !isPendingHex && (
                                <polygon points={innerPts} fill="rgba(250, 204, 21, 0.16)" stroke="#facc15" strokeWidth="3.8" strokeDasharray="8 5" strokeLinejoin="round" className="pulse-target" />
                            )}

                            {isPendingHex && (
                                <polygon points={innerPts} fill="rgba(52, 211, 153, 0.26)" stroke="#34d399" strokeWidth="5" strokeLinejoin="round" />
                            )}

                            {h.numberToken > 0 && (
                                <g transform={`translate(${h.centerX}, ${h.centerY})`}>
                                    {isRollPulsing && (
                                        <circle
                                            key={`chit-ring-${rollGlow.seq}-${h.id}`}
                                            r="22"
                                            fill="none"
                                            stroke="#fde047"
                                            strokeWidth="3.2"
                                            className="chit-roll-ring"
                                            pointerEvents="none"
                                        />
                                    )}
                                    <g
                                        className={isRollPulsing ? 'chit-roll-pop' : undefined}
                                        filter="url(#pieceShadow)"
                                    >
                                        <circle r="21" fill="var(--chit-bg)" stroke={isRollPulsing ? '#f59e0b' : isHot ? 'var(--chit-hot-border)' : 'var(--chit-border)'} strokeWidth={isRollPulsing ? 3.2 : isHot ? 2.5 : 2} />
                                        <circle r="17.5" fill="none" stroke={isRollPulsing ? 'rgba(245, 158, 11, 0.55)' : isHot ? 'var(--chit-hot-ring)' : 'var(--chit-ring)'} strokeWidth="1" />
                                        <text
                                            y="4"
                                            textAnchor="middle"
                                            fontSize={isHot ? '18' : '16.5'}
                                            fontWeight="800"
                                            fontFamily="Plus Jakarta Sans, system-ui, sans-serif"
                                            fill={isHot ? 'var(--chit-hot-text)' : 'var(--chit-text)'}
                                        >
                                            {h.numberToken}
                                        </text>
                                        <text y="13.5" textAnchor="middle" fontSize="9.5" letterSpacing="1" fill={isHot ? 'var(--chit-hot-text)' : 'var(--chit-pip)'}>
                                            {'•'.repeat(pips)}
                                        </text>
                                    </g>
                                </g>
                            )}

                            {/* Ghost Bandit Preview on first tap */}
                            {isPendingHex && (
                                <g transform={`translate(${h.centerX + robDx}, ${h.centerY + robDy})`} opacity="0.82" pointerEvents="none">
                                    <circle r="15" fill="rgba(52, 211, 153, 0.25)" stroke="#34d399" strokeWidth="2.4" className="pulse-target" />
                                    <path d="M-9,10 L-5.5,-3 Q0,-6 5.5,-3 L9,10 Z" fill="#1f2937" stroke="#34d399" strokeWidth="1.8" strokeLinejoin="round" />
                                    <circle cx="0" cy="-8" r="6.2" fill="#1f2937" stroke="#34d399" strokeWidth="1.8" />
                                </g>
                            )}
                        </g>
                    );
                })}

                {/* Roads & clickable Edge targets */}
                {game.edges.map((e) => {
                    const va = game.vertices[e.vertexA];
                    const vb = game.vertices[e.vertexB];
                    const mx = (va.x + vb.x) / 2;
                    const my = (va.y + vb.y) / 2;
                    const dx = (vb.x - va.x) / 2;
                    const dy = (vb.y - va.y) / 2;
                    const clickable = validEdgeSet.has(e.id);
                    const isPendingEdge = pending?.kind === 'edge' && pending.id === e.id;
                    const isNewRoad = highlightAction?.edgeId === e.id;
                    const col = e.ownerSeat !== null ? OWNER_COLOR(game.players, e.ownerSeat) : null;
                    return (
                        <g key={e.id}>
                            {col && (
                                <g transform={`translate(${mx.toFixed(1)}, ${my.toFixed(1)})`}>
                                    {isNewRoad && (
                                        <g key={`road-dust-${highlightAction.sequence ?? e.id}`} pointerEvents="none">
                                            <line
                                                x1={-dx}
                                                y1={-dy}
                                                x2={dx}
                                                y2={dy}
                                                stroke="#fef3c7"
                                                strokeWidth="19"
                                                strokeLinecap="round"
                                                className="road-impact-line"
                                            />
                                            <circle r="11" fill="none" stroke="#fde68a" strokeWidth="2.4" className="piece-impact-ring" />
                                            {DUST_VECTORS.slice(0, 4).map(([vx, vy], idx) => (
                                                <circle
                                                    key={idx}
                                                    r="2.1"
                                                    fill="#f5e6c8"
                                                    className="piece-dust-puff"
                                                    style={{ '--dust-x': `${vx}px`, '--dust-y': `${vy}px` }}
                                                />
                                            ))}
                                        </g>
                                    )}
                                    <g
                                        className={isNewRoad ? 'road-drop-in' : undefined}
                                    >
                                        {/* Offset shadow line instead of SVG objectBoundingBox filter (which hides vertical/horizontal lines!) */}
                                        <line x1={-dx} y1={-dy + 2.2} x2={dx} y2={dy + 2.2} stroke="#100904" strokeOpacity="0.45" strokeWidth="14" strokeLinecap="round" />
                                        <line x1={-dx} y1={-dy} x2={dx} y2={dy} stroke="#23150a" strokeWidth="12.5" strokeLinecap="round" />
                                        <line x1={-dx} y1={-dy} x2={dx} y2={dy} stroke={col} strokeWidth="8" strokeLinecap="round" />
                                        <line x1={-dx} y1={-dy} x2={dx} y2={dy} stroke="#ffffff" strokeOpacity="0.34" strokeWidth="2" strokeLinecap="round" />
                                    </g>
                                </g>
                            )}
                            {clickable && (
                                <g
                                    data-board-target="true"
                                    onClick={(ev) => handleTargetTap('edge', e.id, ev)}
                                    style={{ cursor: 'pointer' }}
                                >
                                    {isPendingEdge ? (
                                        <>
                                            <line x1={va.x} y1={va.y} x2={vb.x} y2={vb.y} stroke="#34d399" strokeWidth="16" strokeLinecap="round" opacity="0.65" className="pulse-target" />
                                            <line x1={va.x} y1={va.y} x2={vb.x} y2={vb.y} stroke="#14231c" strokeWidth="12" strokeLinecap="round" />
                                            <line x1={va.x} y1={va.y} x2={vb.x} y2={vb.y} stroke={myColor} strokeWidth="8" strokeLinecap="round" />
                                        </>
                                    ) : (
                                        <g className="pulse-target">
                                            <line x1={va.x} y1={va.y} x2={vb.x} y2={vb.y} stroke="#3b2416" strokeWidth="12" strokeLinecap="round" opacity="0.55" />
                                            <line x1={va.x} y1={va.y} x2={vb.x} y2={vb.y} stroke="#fde047" strokeWidth="7" strokeLinecap="round" strokeDasharray="8 5" />
                                        </g>
                                    )}
                                    {/* Generous mobile touch hit area */}
                                    <line x1={va.x} y1={va.y} x2={vb.x} y2={vb.y} stroke="transparent" strokeWidth="32" strokeLinecap="round" />
                                </g>
                            )}
                        </g>
                    );
                })}

                {/* Settlements, Cities & clickable Vertex targets */}
                {game.vertices.map((v) => {
                    const clickableSettle = validVertSet.has(v.id);
                    const clickableCity = validCitySet.has(v.id);
                    const kind = clickableCity ? 'city' : 'vertex';
                    const isPendingVert = pending && pending.kind === kind && pending.id === v.id;
                    const isNewPiece = highlightAction?.vertexId === v.id;
                    const col = v.ownerSeat !== null ? OWNER_COLOR(game.players, v.ownerSeat) : null;

                    return (
                        <g key={v.id} transform={`translate(${v.x}, ${v.y})`}>
                            {col && isNewPiece && (
                                <g key={`vert-dust-${highlightAction.sequence ?? v.id}`} pointerEvents="none">
                                    <circle r="11" fill="none" stroke="#fef3c7" strokeWidth="2.6" className="piece-impact-ring" />
                                    <circle r="8.5" fill="none" stroke={col} strokeWidth="2.2" className="piece-impact-ring piece-impact-ring--accent" />
                                    {DUST_VECTORS.map(([vx, vy], idx) => (
                                        <circle
                                            key={idx}
                                            cy="4"
                                            r="2.2"
                                            fill="#f5e6c8"
                                            className="piece-dust-puff"
                                            style={{ '--dust-x': `${vx}px`, '--dust-y': `${vy}px` }}
                                        />
                                    ))}
                                </g>
                            )}
                            {col && !v.isCity && (
                                <g className={isNewPiece ? 'piece-drop-in' : undefined}>
                                    <g filter="url(#pieceShadow)">
                                        <polygon points="0,-13.5 11,-4 11,10.5 -11,10.5 -11,-4" fill={col} stroke="#23150a" strokeWidth="2.3" strokeLinejoin="round" />
                                        <polygon points="0,-13.5 11,-4 0,-4" fill="#000" opacity="0.2" />
                                        <line x1="-8" y1="-3" x2="-1" y2="-9.5" stroke="#fff" strokeOpacity="0.4" strokeWidth="1.5" strokeLinecap="round" />
                                        <rect x="-2.8" y="3" width="5.6" height="7.5" rx="0.8" fill="#23150a" opacity="0.32" />
                                    </g>
                                </g>
                            )}
                            {col && v.isCity && (
                                <g className={isNewPiece ? 'piece-drop-in' : undefined}>
                                    <g filter="url(#pieceShadow)">
                                        <polygon points="-14.5,11.5 -14.5,-2.5 -4,-2.5 -4,-13 5,-20 14,-13 14,11.5" fill={col} stroke="#23150a" strokeWidth="2.4" strokeLinejoin="round" />
                                        <polygon points="5,-20 14,-13 14,11.5 5,11.5" fill="#000" opacity="0.2" />
                                        <line x1="-12" y1="-0.5" x2="-5" y2="-0.5" stroke="#fff" strokeOpacity="0.35" strokeWidth="1.4" />
                                        <rect x="-10" y="3" width="5" height="4.5" rx="0.6" fill="#fef3c7" opacity="0.65" />
                                        <rect x="2.5" y="4" width="5.5" height="7.5" rx="0.8" fill="#23150a" opacity="0.35" />
                                        <circle cx="5" cy="-12" r="2.2" fill="#fef3c7" opacity="0.7" />
                                    </g>
                                </g>
                            )}
                            {(clickableSettle || clickableCity) && (
                                <g
                                    data-board-target="true"
                                    onClick={(ev) => handleTargetTap(kind, v.id, ev)}
                                    style={{ cursor: 'pointer' }}
                                >
                                    {isPendingVert ? (
                                        <>
                                            <circle r={clickableCity ? 23 : 19} fill="rgba(52, 211, 153, 0.35)" stroke="#34d399" strokeWidth="3.2" className="pulse-target" />
                                            {clickableCity ? (
                                                <polygon points="-14.5,11.5 -14.5,-2.5 -4,-2.5 -4,-13 5,-20 14,-13 14,11.5" fill={myColor} stroke="#0f2f21" strokeWidth="2.5" strokeLinejoin="round" />
                                            ) : (
                                                <polygon points="0,-13.5 11,-4 11,10.5 -11,10.5 -11,-4" fill={myColor} stroke="#0f2f21" strokeWidth="2.4" strokeLinejoin="round" />
                                            )}
                                        </>
                                    ) : (
                                        <g className="pulse-target">
                                            <circle r={clickableCity ? 18 : 13} fill="rgba(253, 224, 71, 0.35)" stroke="#fde047" strokeWidth="2.8" />
                                            <circle r={clickableCity ? 9 : 6.5} fill="#fef08a" stroke="#3b2416" strokeWidth="1.6" />
                                        </g>
                                    )}
                                    {/* Generous mobile touch hit area */}
                                    <circle r="27" fill="transparent" />
                                </g>
                            )}
                        </g>
                    );
                })}

                {/* Persistent Bandit/Robber Pawn (smooth CSS transform glide) */}
                {robberHex && (
                    <g
                        className="bandit-pawn-glide"
                        style={{ transform: `translate(${robberX.toFixed(1)}px, ${robberY.toFixed(1)}px)` }}
                        pointerEvents="none"
                    >
                        {robberMoveSeq > 0 && (
                            <circle
                                key={`bandit-land-${robberMoveSeq}`}
                                cy="10"
                                r="11"
                                fill="none"
                                stroke="#f0d27a"
                                strokeWidth="2.2"
                                className="bandit-land-ring"
                            />
                        )}
                        <g
                            key={`bandit-hop-${robberMoveSeq}`}
                            className={robberMoveSeq > 0 ? 'bandit-pawn-hop' : undefined}
                        >
                            <g filter="url(#pieceShadow)">
                                <ellipse cx="0" cy="11" rx="11.5" ry="5" fill="#1b120b" opacity="0.55" />
                                <path d="M-9,10 L-5.5,-3 Q0,-6 5.5,-3 L9,10 Z" fill="#2d2630" stroke="#f0d27a" strokeWidth="1.6" strokeLinejoin="round" />
                                <circle cx="0" cy="-8" r="6.2" fill="#2d2630" stroke="#f0d27a" strokeWidth="1.6" />
                                <circle cx="-1.5" cy="-9.5" r="1.6" fill="#64748b" opacity="0.55" />
                                <circle cx="-1.8" cy="-7.2" r="1.1" fill="#fde047" />
                                <circle cx="2" cy="-7.2" r="1.1" fill="#fde047" />
                            </g>
                        </g>
                    </g>
                )}

                {/* Recent Move Spatial Highlight (non-blocking) */}
                {highlightAction && (
                    <g key={`hl-${highlightAction.sequence}`} pointerEvents="none">
                        {highlightAction.edgeId != null && (() => {
                            const ed = game.edges.find((edge) => edge.id === highlightAction.edgeId);
                            if (!ed) return null;
                            const va = game.vertices[ed.vertexA];
                            const vb = game.vertices[ed.vertexB];
                            return (
                                <line
                                    x1={va.x}
                                    y1={va.y}
                                    x2={vb.x}
                                    y2={vb.y}
                                    stroke={highlightAction.playerColor || '#fde047'}
                                    strokeWidth="18"
                                    strokeLinecap="round"
                                    className="recent-edge-glow"
                                />
                            );
                        })()}
                        {highlightAction.vertexId != null && (() => {
                            const vt = game.vertices.find((vert) => vert.id === highlightAction.vertexId);
                            if (!vt) return null;
                            return (
                                <g transform={`translate(${vt.x}, ${vt.y})`}>
                                    <circle r="22" fill="none" stroke="#fde047" strokeWidth="3.2" className="recent-move-ring" />
                                    <circle r="15" fill="none" stroke={highlightAction.playerColor || '#fde047'} strokeWidth="2.8" className="recent-move-ring delay" />
                                </g>
                            );
                        })()}
                        {highlightAction.hexId != null && (() => {
                            const hx = game.hexes.find((hex) => hex.id === highlightAction.hexId);
                            if (!hx) return null;
                            return (
                                <g transform={`translate(${hx.centerX}, ${hx.centerY})`}>
                                    <circle r="30" fill="none" stroke="#f59e0b" strokeWidth="3.5" className="recent-move-ring" />
                                </g>
                            );
                        })()}
                    </g>
                )}

                {/* Floating Resource Payout Badges (~1.6s rise & fade) */}
                {payoutBadges.length > 0 && (
                    <g className="payout-overlay" pointerEvents="none">
                        {payoutBadges.map((b) => (
                            <g key={b.key} transform={`translate(${b.x.toFixed(1)}, ${b.y.toFixed(1)})`}>
                                <g
                                    className="fx-payout-rise"
                                    style={b.delayMs ? { animationDelay: `${b.delayMs}ms` } : undefined}
                                >
                                    <g filter="url(#pieceShadow)">
                                        <rect
                                            x="-24"
                                            y="-12.5"
                                            width="48"
                                            height="25"
                                            rx="12.5"
                                            fill="var(--fx-badge-bg)"
                                            fillOpacity="0.95"
                                            stroke={b.color}
                                            strokeWidth="2.2"
                                        />
                                        <rect
                                            x="-22.2"
                                            y="-10.7"
                                            width="44.4"
                                            height="21.4"
                                            rx="10.7"
                                            fill="none"
                                            stroke="var(--fx-badge-border-hi)"
                                            strokeWidth="0.9"
                                        />
                                        <g transform="translate(-17.5, -7.5)">
                                            <ResourceIcon type={b.resource} size={15} />
                                        </g>
                                        <text
                                            x="9"
                                            y="4.2"
                                            textAnchor="middle"
                                            fontSize="11.5"
                                            fontWeight="800"
                                            fontFamily="Plus Jakarta Sans, system-ui, sans-serif"
                                            fill={b.amount >= 2 ? 'var(--fx-badge-text-city)' : 'var(--fx-badge-text)'}
                                        >
                                            +{b.amount}
                                        </text>
                                    </g>
                                </g>
                            </g>
                        ))}
                    </g>
                )}
            </svg>
        </div>
    );
}