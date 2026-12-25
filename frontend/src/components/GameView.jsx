import React, { useState, useEffect, useRef } from 'react';
import { RESOURCES, RES_META, DEV_META, BUILD_COSTS, canAfford, sumResources } from '../api.js';
import { getResolvedTheme, toggleTheme } from '../theme.js';
import {
    isMuted,
    toggleMute,
    playDiceRoll,
    playBuild,
    playResourceGain,
    playYourTurn,
    playTradePing,
    playChatPing
} from '../sound.js';
import HexBoard from './HexBoard.jsx';
import {
    ResourceIcon,
    PieceIcon,
    DieFace,
    CrestLogo,
    ShieldIcon,
    CrownIcon,
    SwordIcon,
    PathIcon,
    CardBackIcon,
    DevCardIcon,
    CostPips,
    DesktopIcon,
    MobileIcon,
    PanelIcon,
    LogOutIcon,
    VolumeOnIcon,
    VolumeOffIcon,
    HelpIcon,
    ClockIcon,
    TrophyIcon,
    SunIcon,
    MoonIcon,
    DiceIcon
} from './Icons.jsx';

const EMPTY_RES = () => ({ Lumber: 0, Brick: 0, Wool: 0, Grain: 0, Ore: 0 });
const DEFAULT_GIVE_RES = 'Lumber';
const DEFAULT_RECV_RES = 'Ore';

function ResourceStepper({ map, onChange, maxMap, maxTotal = null, label, showOwned = false }) {
    const curTotal = sumResources(map);
    const displayOwned = showOwned && Boolean(maxMap);
    return (
        <div className="stepper-block">
            {label && <div className="field-label">{label}</div>}
            <div className="stepper-grid">
                {RESOURCES.map((r) => {
                    const val = map[r] ?? 0;
                    const max = maxMap ? (maxMap[r] ?? 0) : 12;
                    const zeroOwned = displayOwned && max === 0;
                    const capReached = maxTotal !== null && curTotal >= maxTotal;
                    return (
                        <div
                            key={r}
                            className={`stepper-card ${val > 0 ? 'has-val' : ''} ${zeroOwned ? 'zero-owned' : ''}`}
                            style={{ '--res-col': RES_META[r].color }}
                        >
                            <ResourceIcon type={r} size={22} />
                            <span className="stepper-name">{RES_META[r].label}</span>
                            {displayOwned && (
                                <span className={`stepper-owned ${max === 0 ? 'empty' : ''}`}>
                                    Have {max}
                                </span>
                            )}
                            <div className="stepper-ctrl">
                                <button type="button" disabled={val <= 0} onClick={() => onChange({ ...map, [r]: Math.max(0, val - 1) })}>−</button>
                                <strong>{val}</strong>
                                <button type="button" disabled={val >= max || capReached} onClick={() => onChange({ ...map, [r]: Math.min(max, val + 1) })}>+</button>
                            </div>
                        </div>
                    );
                })}
            </div>
        </div>
    );
}

function isNarrowViewport() {
    return typeof window !== 'undefined' && window.innerWidth <= 960;
}

export default function GameView({ game, hub, chat, onLeave, onRematch, onError, onShowScoreboard }) {
    const [tab, setTab] = useState('trade'); // trade | dev | log
    const [isViewportMobile, setIsViewportMobile] = useState(() => isNarrowViewport());
    const [previewMobile, setPreviewMobile] = useState(false);
    const isMobile = isViewportMobile || previewMobile;
    const [drawerOpen, setDrawerOpen] = useState(() => !isNarrowViewport());
    const [buildMode, setBuildMode] = useState(null); // null | road | settlement | city
    const [giveRes, setGiveRes] = useState(DEFAULT_GIVE_RES);
    const [recvRes, setRecvRes] = useState(DEFAULT_RECV_RES);
    const [offerGive, setOfferGive] = useState(EMPTY_RES);
    const [offerWant, setOfferWant] = useState(EMPTY_RES);
    const [yop1, setYop1] = useState('Ore');
    const [yop2, setYop2] = useState('Grain');
    const [monoRes, setMonoRes] = useState('Ore');
    const [discardMap, setDiscardMap] = useState(EMPTY_RES);
    const [chatText, setChatText] = useState('');
    const [hasUnreadChat, setHasUnreadChat] = useState(false);
    const lastSeenChatLenRef = useRef(chat.length);
    const [acting, setActing] = useState(false);
    const [handPops, setHandPops] = useState(null);
    const [actionFeed, setActionFeed] = useState(null);
    const [vpPop, setVpPop] = useState(null);
    const [dicePop, setDicePop] = useState(false);
    const [muted, setMutedState] = useState(() => isMuted());
    const [resolvedTheme, setResolvedTheme] = useState(() => getResolvedTheme());

    useEffect(() => {
        const sync = () => setResolvedTheme(getResolvedTheme());
        window.addEventListener('hexsettlers-theme-change', sync);
        return () => window.removeEventListener('hexsettlers-theme-change', sync);
    }, []);
    const [showRules, setShowRules] = useState(false);
    const [secondsLeft, setSecondsLeft] = useState(null);
    const lastSeqRef = useRef(game.rollSequence || 0);
    const lastActionSeqRef = useRef(game.lastAction?.sequence || 0);
    const lastSeatRef = useRef(game.currentSeat);
    const lastTradeIdsRef = useRef(new Set((game.activeTrades || []).map((t) => t.id)));
    const lastPhaseRef = useRef(game.phase);

    const me = game.players.find((p) => p.seat === game.mySeat);
    const isViewingChat = drawerOpen && tab === 'log';

    useEffect(() => {
        if (isViewingChat) {
            setHasUnreadChat(false);
            lastSeenChatLenRef.current = chat.length;
            return;
        }
        if (chat.length < lastSeenChatLenRef.current) {
            lastSeenChatLenRef.current = chat.length;
            setHasUnreadChat(false);
            return;
        }
        if (chat.length > lastSeenChatLenRef.current) {
            const newMsgs = chat.slice(lastSeenChatLenRef.current);
            if (newMsgs.some((m) => !me?.name || m.from !== me.name)) {
                setHasUnreadChat(true);
                playChatPing();
            }
            lastSeenChatLenRef.current = chat.length;
        }
    }, [chat, isViewingChat, me?.name]);
    const current = game.players.find((p) => p.seat === game.currentSeat);
    const isMyTurn = game.currentSeat === game.mySeat;
    const myHand = me?.hand || EMPTY_RES();
    const myColor = me?.color || '#d97706';
    const orderRollsBySeat = Object.fromEntries((game.orderRolls || []).map((r) => [r.seat, r]));
    const myOrderRoll = orderRollsBySeat[game.mySeat] || null;
    const needOrderRoll = game.phase === 'SetupRollOrder' && !myOrderRoll;
    const needDiscard = game.phase === 'Discard' && game.pendingDiscardSeats.includes(game.mySeat);
    const discardRequired = me ? Math.floor(me.resourceCount / 2) : 0;
    const discardTotal = sumResources(discardMap);
    const lastSum = game.lastDie1 > 0 ? game.lastDie1 + game.lastDie2 : 0;

    useEffect(() => {
        function handleResize() {
            setIsViewportMobile(isNarrowViewport());
        }
        window.addEventListener('resize', handleResize);
        return () => window.removeEventListener('resize', handleResize);
    }, []);

    // Always start each Discard prompt cleanly at zero
    useEffect(() => {
        if (needDiscard) setDiscardMap(EMPTY_RES());
    }, [needDiscard, game.gameId, game.rollSequence]);

    // Trigger subtle +N gain pop on your resource cards when a new roll pays out
    useEffect(() => {
        const seq = game.rollSequence || 0;
        if (seq <= lastSeqRef.current) {
            lastSeqRef.current = seq;
            return;
        }
        lastSeqRef.current = seq;
        setDicePop(true);
        playDiceRoll();
        const diceTimer = setTimeout(() => setDicePop(false), 650);
        const gains = {};
        (game.lastPayouts || []).forEach((p) => {
            if (p.seat === game.mySeat && p.amount > 0) {
                gains[p.resource] = (gains[p.resource] || 0) + p.amount;
            }
        });
        let popTimer;
        if (Object.keys(gains).length > 0) {
            playResourceGain();
            setHandPops({ seq, gains });
            popTimer = setTimeout(() => setHandPops((cur) => (cur?.seq === seq ? null : cur)), 1900);
        }
        return () => {
            clearTimeout(diceTimer);
            if (popTimer) clearTimeout(popTimer);
        };
    }, [game.rollSequence, game.lastPayouts, game.mySeat]);

    // Show non-blocking Move Feed pill and VP gain flash whenever any player acts
    useEffect(() => {
        const la = game.lastAction;
        if (!la || la.sequence <= lastActionSeqRef.current) {
            if (la) lastActionSeqRef.current = la.sequence;
            return;
        }
        lastActionSeqRef.current = la.sequence;

        let feedTimer;
        let vpTimer;
        if (la.kind !== 'EndTurn') {
            setActionFeed(la);
            feedTimer = setTimeout(() => setActionFeed((cur) => (cur?.sequence === la.sequence ? null : cur)), 3200);
        }
        if (['PlaceSetupSettlement', 'PlaceSetupRoad', 'BuildSettlement', 'BuildCity', 'BuildRoad', 'BuildRoadBuilding'].includes(la.kind)) {
            playBuild();
        }
        if (la.vpDelta > 0) {
            setVpPop({ sequence: la.sequence, seat: la.seat, delta: la.vpDelta });
            vpTimer = setTimeout(() => setVpPop((cur) => (cur?.sequence === la.sequence ? null : cur)), 2700);
        }
        return () => {
            if (feedTimer) clearTimeout(feedTimer);
            if (vpTimer) clearTimeout(vpTimer);
        };
    }, [game.lastAction]);

    // Live AFK turn countdown from server UTC deadline
    useEffect(() => {
        if (!game.turnDeadlineUtc || game.phase === 'GameOver') {
            setSecondsLeft(null);
            return;
        }
        const update = () => {
            const ms = Date.parse(game.turnDeadlineUtc) - Date.now();
            setSecondsLeft(Math.max(0, Math.ceil(ms / 1000)));
        };
        update();
        const id = setInterval(update, 500);
        return () => clearInterval(id);
    }, [game.turnDeadlineUtc, game.phase]);

    // Turn start chime & trade ping
    useEffect(() => {
        if (game.currentSeat !== lastSeatRef.current) {
            lastSeatRef.current = game.currentSeat;
            if (game.currentSeat === game.mySeat && game.phase !== 'GameOver') {
                playYourTurn();
            }
        }
    }, [game.currentSeat, game.mySeat, game.phase]);

    useEffect(() => {
        const curIds = new Set((game.activeTrades || []).map((t) => t.id));
        const hasNewIncoming = (game.activeTrades || []).some(
            (t) => !lastTradeIdsRef.current.has(t.id) && t.fromSeat !== game.mySeat
        );
        lastTradeIdsRef.current = curIds;
        if (hasNewIncoming) playTradePing();
    }, [game.activeTrades, game.mySeat]);

    useEffect(() => {
        lastPhaseRef.current = game.phase;
    }, [game.phase]);

    function handleCounterTrade(offer) {
        const nextGive = EMPTY_RES();
        const nextWant = EMPTY_RES();
        for (const r of RESOURCES) {
            const wantedBySender = offer.want?.[r] ?? 0;
            const offeredBySender = offer.give?.[r] ?? 0;
            nextGive[r] = Math.min(myHand[r] ?? 0, wantedBySender);
            nextWant[r] = offeredBySender;
        }
        setOfferGive(nextGive);
        setOfferWant(nextWant);
        setTab('trade');
        setDrawerOpen(true);
    }

    function formatTimer(sec) {
        const m = Math.floor(sec / 60);
        const s = sec % 60;
        return `${m}:${String(s).padStart(2, '0')}`;
    }

    function toggleMobilePreview() {
        setPreviewMobile((prev) => {
            const next = !prev;
            setDrawerOpen(!next);
            return next;
        });
    }

    function resetTradeSelections() {
        setOfferGive(EMPTY_RES());
        setOfferWant(EMPTY_RES());
        setGiveRes(DEFAULT_GIVE_RES);
        setRecvRes(DEFAULT_RECV_RES);
    }

    // Reset trade selections whenever turn, phase, or active player changes
    useEffect(() => {
        resetTradeSelections();
    }, [game.turnNumber, game.phase, game.currentSeat]);

    // Clamp offerGive counts if player's hand shrinks (e.g. after building/stealing)
    useEffect(() => {
        const hand = game.players.find((p) => p.seat === game.mySeat)?.hand;
        if (!hand) return;
        setOfferGive((prev) => {
            let changed = false;
            const next = { ...prev };
            for (const r of RESOURCES) {
                const max = hand[r] ?? 0;
                if ((next[r] ?? 0) > max) {
                    next[r] = max;
                    changed = true;
                }
            }
            return changed ? next : prev;
        });
    }, [me?.hand, game.players, game.mySeat]);

    async function act(action) {
        if (acting) return false;
        setActing(true);
        try {
            await hub.invoke('PerformAction', game.gameId, action);
            return true;
        } catch (err) {
            onError?.(err?.message || 'Action failed.');
            return false;
        } finally {
            setActing(false);
        }
    }

    function openDrawerTab(nextTab) {
        if (drawerOpen && tab === nextTab && isMobile) {
            setDrawerOpen(false);
        } else {
            setTab(nextTab);
            setDrawerOpen(true);
        }
    }

    function handleVertex(vertexId, isCityClick) {
        if (game.phase === 'SetupSettlement') act({ type: 'PlaceSetupSettlement', vertexId });
        else if (isCityClick) { act({ type: 'BuildCity', vertexId }); setBuildMode(null); }
        else { act({ type: 'BuildSettlement', vertexId }); setBuildMode(null); }
    }

    function handleEdge(edgeId) {
        if (game.phase === 'SetupRoad') act({ type: 'PlaceSetupRoad', edgeId });
        else if (game.phase === 'RoadBuilding') act({ type: 'BuildRoadBuilding', edgeId });
        else { act({ type: 'BuildRoad', edgeId }); setBuildMode(null); }
    }

    function handleHex(hexId) {
        if (game.phase === 'MoveRobber') act({ type: 'MoveRobber', hexId });
    }

    function submitDiscard() {
        act({ type: 'Discard', resources: discardMap });
        setDiscardMap(EMPTY_RES());
    }

    async function sendOffer() {
        const give = Object.fromEntries(Object.entries(offerGive).filter(([, v]) => v > 0));
        const want = Object.fromEntries(Object.entries(offerWant).filter(([, v]) => v > 0));
        const ok = await act({ type: 'OfferTrade', give, want });
        if (ok) resetTradeSelections();
    }

    function sendChat(e) {
        e.preventDefault();
        if (!chatText.trim()) return;
        hub.invoke('SendChat', game.gameId, chatText);
        setChatText('');
    }

    const playableCounts = {};
    const totalDevCounts = {};
    (me?.devCards || []).forEach((d) => {
        totalDevCounts[d.type] = (totalDevCounts[d.type] || 0) + 1;
        if (d.type !== 'VictoryPoint' && d.boughtOnTurn < game.turnNumber) {
            playableCounts[d.type] = (playableCounts[d.type] || 0) + 1;
        }
    });

    const canBuildPhase = isMyTurn && game.phase === 'MainTurn';
    const canPlayDevPhase = isMyTurn && !game.playedDevCardThisTurn && (game.phase === 'RollDice' || game.phase === 'MainTurn');
    const bankRate = me?.bestPortRates?.[giveRes] ?? 4;
    const canMaritime = canBuildPhase && (myHand[giveRes] ?? 0) >= bankRate && (game.bank?.[recvRes] ?? 0) > 0 && giveRes !== recvRes;
    const offerGiveSum = sumResources(offerGive);
    const offerWantSum = sumResources(offerWant);
    const offerHasOverlap = RESOURCES.some((r) => (offerGive[r] ?? 0) > 0 && (offerWant[r] ?? 0) > 0);

    const drawerContent = (
        <>
            <div className="drawer-tabs">
                <button type="button" className={tab === 'trade' ? 'active' : ''} onClick={() => setTab('trade')}>Trade</button>
                <button type="button" className={tab === 'dev' ? 'active' : ''} onClick={() => setTab('dev')}>
                    Cards {me?.devCardCount ? `(${me.devCardCount})` : ''}
                </button>
                <button
                    type="button"
                    className={`chat-btn-wrap ${tab === 'log' ? 'active' : ''}`}
                    onClick={() => setTab('log')}
                >
                    Chat
                    {hasUnreadChat && <span className="chat-unread-dot" aria-label="Unread messages" />}
                </button>
                {isMobile && (
                    <button type="button" className="sheet-close-btn" onClick={() => setDrawerOpen(false)} aria-label="Close panel">
                        ✕
                    </button>
                )}
            </div>

            <div className="drawer-body">
                {tab === 'trade' && (
                    <div className="drawer-stack">
                        <section className="parchment-section">
                            <div className="section-title">Maritime & Bank Swap</div>
                            <div className="bank-rate-note">
                                Give <strong>{bankRate}</strong> {giveRes} for <strong>1</strong> {recvRes}
                            </div>
                            <div className="field-label">You Give</div>
                            <div className="icon-picker-row">
                                {RESOURCES.map((r) => {
                                    const rate = me?.bestPortRates?.[r] ?? 4;
                                    return (
                                        <button
                                            type="button"
                                            key={r}
                                            className={`icon-pick ${giveRes === r ? 'selected' : ''}`}
                                            onClick={() => setGiveRes(r)}
                                            title={`${r} (${rate}:1)`}
                                        >
                                            <ResourceIcon type={r} size={22} />
                                            <span className="pick-badge">{rate}:1</span>
                                        </button>
                                    );
                                })}
                            </div>
                            <div className="field-label">You Receive (Bank stock)</div>
                            <div className="icon-picker-row">
                                {RESOURCES.map((r) => (
                                    <button
                                        type="button"
                                        key={r}
                                        className={`icon-pick ${recvRes === r ? 'selected' : ''}`}
                                        onClick={() => setRecvRes(r)}
                                        title={`${r} (Bank: ${game.bank?.[r] ?? 0})`}
                                    >
                                        <ResourceIcon type={r} size={22} />
                                        <span className="pick-badge bank">{game.bank?.[r] ?? 0}</span>
                                    </button>
                                ))}
                            </div>
                            <button
                                type="button"
                                className="btn-amber full"
                                disabled={!canMaritime || acting}
                                onClick={async () => {
                                    const ok = await act({ type: 'MaritimeTrade', giveResource: giveRes, receiveResource: recvRes });
                                    if (ok) resetTradeSelections();
                                }}
                            >
                                Swap {bankRate} {giveRes} → 1 {recvRes}
                            </button>
                        </section>

                        <section className="parchment-section">
                            <div className="section-title">Offer Player Trade</div>
                            <ResourceStepper label="Give" map={offerGive} onChange={setOfferGive} maxMap={myHand} showOwned />
                            <ResourceStepper label="Want" map={offerWant} onChange={setOfferWant} />
                            {offerHasOverlap && (
                                <div className="muted-ink" style={{ color: '#8f1d14', fontSize: '0.76rem' }}>
                                    Remove overlapping resources from Give or Want.
                                </div>
                            )}
                            {!isMyTurn && (
                                <div className="muted-ink" style={{ fontSize: '0.76rem' }}>
                                    Trade offers can be posted on your turn.
                                </div>
                            )}
                            {isMyTurn && game.phase === 'RollDice' && (
                                <div className="muted-ink" style={{ fontSize: '0.76rem' }}>
                                    Roll the dice before trading.
                                </div>
                            )}
                            <button
                                type="button"
                                className="btn-emerald full"
                                disabled={!canBuildPhase || offerGiveSum === 0 || offerWantSum === 0 || offerHasOverlap || acting}
                                onClick={() => { sendOffer(); if (isMobile) setDrawerOpen(false); }}
                            >
                                Post Trade Offer
                            </button>
                        </section>
                    </div>
                )}

                {tab === 'dev' && (
                    <div className="drawer-stack">
                        <div className="section-title">Development Hand ({me?.devCardCount ?? 0})</div>
                        {['Knight', 'RoadBuilding', 'YearOfPlenty', 'Monopoly', 'VictoryPoint'].map((type) => {
                            const meta = DEV_META[type];
                            const owned = totalDevCounts[type] || 0;
                            const playable = playableCounts[type] || 0;
                            const isFresh = owned > playable && type !== 'VictoryPoint';
                            const disabled = !canPlayDevPhase || playable === 0 || type === 'VictoryPoint' || acting;
                            return (
                                <div key={type} className={`dev-card-item ${owned > 0 ? 'owned' : 'empty'}`} style={{ '--dev-col': meta.color }}>
                                    <div className="dev-card-top">
                                        <div>
                                            <strong>{meta.label}</strong>
                                            <p className="dev-card-desc">{meta.desc}</p>
                                        </div>
                                        <span className="dev-count-pill">×{owned}</span>
                                    </div>

                                    {type === 'YearOfPlenty' && owned > 0 && (
                                        <div className="row" style={{ gap: '0.35rem' }}>
                                            <select className="parchment-select" value={yop1} onChange={(e) => setYop1(e.target.value)}>
                                                {RESOURCES.map((r) => <option key={r}>{r}</option>)}
                                            </select>
                                            <select className="parchment-select" value={yop2} onChange={(e) => setYop2(e.target.value)}>
                                                {RESOURCES.map((r) => <option key={r}>{r}</option>)}
                                            </select>
                                        </div>
                                    )}

                                    {type === 'Monopoly' && owned > 0 && (
                                        <select className="parchment-select" value={monoRes} onChange={(e) => setMonoRes(e.target.value)}>
                                            {RESOURCES.map((r) => <option key={r}>{r}</option>)}
                                        </select>
                                    )}

                                    {type !== 'VictoryPoint' && owned > 0 && (
                                        <button
                                            type="button"
                                            className="btn-amber sm full"
                                            disabled={disabled}
                                            onClick={() => {
                                                if (type === 'YearOfPlenty') act({ type: 'PlayDevCard', devCard: 'YearOfPlenty', resource1: yop1, resource2: yop2 });
                                                else if (type === 'Monopoly') act({ type: 'PlayDevCard', devCard: 'Monopoly', resource1: monoRes });
                                                else act({ type: 'PlayDevCard', devCard: type });
                                                if (isMobile) setDrawerOpen(false);
                                            }}
                                        >
                                            {isFresh && playable === 0 ? 'Ready Next Turn' : `Play ${meta.label}`}
                                        </button>
                                    )}
                                </div>
                            );
                        })}
                    </div>
                )}

                {tab === 'log' && (
                    <div className="drawer-stack log-tab">
                        <section className="parchment-section">
                            <div className="section-title">Table Chat</div>
                            <div className="parchment-chat">
                                {chat.length === 0 && <div className="muted-ink">No messages yet.</div>}
                                {chat.map((c, i) => (
                                    <div key={i} className="chat-entry"><strong>{c.from}:</strong> {c.text}</div>
                                ))}
                            </div>
                            <form className="row" onSubmit={sendChat} style={{ gap: '0.35rem', flexWrap: 'nowrap' }}>
                                <input className="parchment-input" value={chatText} onChange={(e) => setChatText(e.target.value)} placeholder="Write a message…" style={{ flex: 1, minWidth: 0 }} />
                                <button className="btn-amber sm">Send</button>
                            </form>
                        </section>
                        <section className="parchment-section grow">
                            <div className="section-title">Chronicle</div>
                            <div className="parchment-log">
                                {game.logs.slice(-40).reverse().map((l, i) => (
                                    <div key={i} className="log-entry">{l}</div>
                                ))}
                            </div>
                        </section>
                    </div>
                )}
            </div>
        </>
    );

    const gameShell = (
        <div className={`tabletop-shell ${isMobile ? 'is-mobile drawer-closed' : (drawerOpen ? 'drawer-open' : 'drawer-closed')}`}>
            {/* Slim Carved Wood Top HUD */}
            <header className="game-topbar">
                <div className="game-topbar-left">
                    <CrestLogo size={28} />
                    <div className="topbar-title-group">
                        <span className="brand-wordmark sm">HexSettlers</span>
                        <span className="topbar-meta">T{game.turnNumber} • {game.phase}</span>
                    </div>
                </div>

                {/* Center Dice Tray */}
                <div className={`dice-tray ${dicePop ? 'dice-pop' : ''}`}>
                    {game.lastDie1 > 0 ? (
                        <>
                            <DieFace value={game.lastDie1} size={28} hot={lastSum === 7} />
                            <DieFace value={game.lastDie2} size={28} hot={lastSum === 7} />
                            <span className={`dice-sum ${lastSum === 7 ? 'hot' : ''}`}>{lastSum}</span>
                        </>
                    ) : (
                        <span className="dice-waiting">—</span>
                    )}
                </div>

                <div className="game-topbar-right">
                    {secondsLeft !== null && (
                        <span
                            className={`hud-chip timer-chip ${secondsLeft <= 8 ? 'danger' : secondsLeft <= 15 ? 'warn' : ''}`}
                            title="Time remaining on current turn"
                        >
                            <ClockIcon size={13} />
                            <strong>{formatTimer(secondsLeft)}</strong>
                        </span>
                    )}
                    <span className="hud-chip desktop-only" title="Development cards remaining in deck">
                        <DevCardIcon size={14} /> <strong>{game.devDeckCount}</strong>
                    </span>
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
                    <button
                        type="button"
                        className="wood-btn sm icon-only-btn"
                        onClick={() => setShowRules(true)}
                        title="Quick rules & build costs"
                        aria-label="Quick rules"
                    >
                        <HelpIcon size={14} />
                    </button>
                    {!isViewportMobile && (
                        <button
                            type="button"
                            className={`wood-btn sm ${previewMobile ? 'preview-active' : ''}`}
                            onClick={toggleMobilePreview}
                            title={previewMobile ? 'Switch back to desktop view' : 'Preview mobile layout'}
                        >
                            {previewMobile ? <><DesktopIcon size={14} /><span>Desktop</span></> : <><MobileIcon size={14} /><span>Mobile</span></>}
                        </button>
                    )}
                    {!isMobile && (
                        <button
                            type="button"
                            className="wood-btn sm chat-btn-wrap"
                            onClick={() => setDrawerOpen((v) => !v)}
                            title={drawerOpen ? 'Hide side panel' : 'Show side panel'}
                        >
                            <PanelIcon size={14} />
                            <span>{drawerOpen ? 'Hide' : 'Panel'}</span>
                            {!drawerOpen && hasUnreadChat && <span className="chat-unread-dot" aria-label="Unread messages" />}
                        </button>
                    )}
                    <button type="button" className="wood-btn sm danger-outline" onClick={onLeave} title="Leave match">
                        <LogOutIcon size={14} />
                        <span className="hide-xs">Exit</span>
                    </button>
                </div>
            </header>

            {/* Main Playfield */}
            <div className="tabletop-stage">
                {/* Player Banner Rail */}
                <aside className="player-rail" aria-label="Players">
                    {game.players.map((p) => {
                        const active = p.seat === game.currentSeat;
                        const hasLR = game.longestRoadSeat === p.seat;
                        const hasLA = game.largestArmySeat === p.seat;
                        const vp = p.privateVp ?? p.publicVp;
                        const hasVpPop = vpPop && vpPop.seat === p.seat;
                        return (
                            <div
                                key={p.seat}
                                className={`player-banner ${active ? 'active-turn' : ''} ${hasVpPop ? 'vp-flash' : ''}`}
                                style={{ '--p-col': p.color, position: 'relative' }}
                            >
                                {hasVpPop && (
                                    <span key={`vppop-${vpPop.sequence}`} className="vp-gain-pop">
                                        +{vpPop.delta} VP
                                    </span>
                                )}
                                <div className="player-banner-accent" />
                                <div className="player-banner-main">
                                    <div className="player-banner-top">
                                        <span className="player-name">
                                            {p.name} {p.isMe && <span className="you-tag">YOU</span>}
                                        </span>
                                        <span className="vp-badge" title="Victory Points">
                                            <ShieldIcon size={14} fill="#f3c64f" />
                                            <span>{vp}</span>
                                        </span>
                                    </div>
                                    <div className="player-stats">
                                        <span className="pstat" title="Resource cards held">
                                            <CardBackIcon size={12} />
                                            <strong>{p.resourceCount}</strong>
                                        </span>
                                        <span className="pstat dev" title="Development cards held">
                                            <DevCardIcon size={12} />
                                            <strong>{p.devCardCount ?? 0}</strong>
                                        </span>
                                        <span className={`pstat road ${hasLR ? 'awarded' : ''}`} title={hasLR ? 'Longest Road Holder (+2 VP)' : 'Longest Road length'}>
                                            <PathIcon size={12} />
                                            <strong>{p.longestRoadLength ?? 0}</strong>
                                        </span>
                                        <span className={`pstat knight ${hasLA ? 'awarded' : ''}`} title={hasLA ? 'Largest Force Holder (+2 VP)' : 'Knights played'}>
                                            <SwordIcon size={12} />
                                            <strong>{p.playedKnights ?? 0}</strong>
                                        </span>
                                    </div>
                                </div>
                            </div>
                        );
                    })}
                </aside>

                {/* Center Ocean & Illustrated 2D Hex Board */}
                <main className="board-stage">
                    {game.phase === 'GameOver' && onShowScoreboard && (
                        <div className="final-board-bar" role="status">
                            <span className="final-board-label">
                                <TrophyIcon size={15} />
                                <span>
                                    Final Board — <strong>{game.players.find((p) => p.seat === game.winnerSeat)?.name}</strong> Won
                                </span>
                            </span>
                            <div className="final-board-actions">
                                <button type="button" className="btn-amber sm" onClick={onShowScoreboard}>
                                    Back to Scoreboard
                                </button>
                                {onRematch && (
                                    <button type="button" className="wood-btn sm" onClick={onRematch}>
                                        Play Again
                                    </button>
                                )}
                            </div>
                        </div>
                    )}
                    {actionFeed && (
                        <div
                            key={`feed-${actionFeed.sequence}`}
                            className={`move-feed-pill ${actionFeed.vpDelta > 0 ? 'vp-event' : ''}`}
                            role="status"
                            aria-live="polite"
                        >
                            <span className="color-dot" style={{ background: actionFeed.playerColor }} />
                            <strong>{actionFeed.playerName}</strong>
                            <span>{actionFeed.summary}</span>
                        </div>
                    )}
                    {game.activeTrades.length > 0 && (
                        <div className="floating-trades">
                            {game.activeTrades.map((t) => {
                                const fromPlayer = game.players.find((p) => p.seat === t.fromSeat);
                                const fmt = (obj) => Object.entries(obj).filter(([, v]) => v > 0);
                                const myResp = t.responses[game.mySeat];
                                return (
                                    <div key={t.id} className="trade-offer-card">
                                        <div className="trade-offer-head">
                                            <span className="color-dot" style={{ background: fromPlayer?.color }} />
                                            <strong>{fromPlayer?.name}</strong> offers trade
                                        </div>
                                        <div className="trade-offer-body">
                                            <div className="trade-mini-group">
                                                <span className="mini-tag">Give</span>
                                                {fmt(t.give).map(([r, v]) => (
                                                    <span key={r} className="trade-mini-chip"><ResourceIcon type={r} size={14} /> {v}</span>
                                                ))}
                                            </div>
                                            <span className="trade-arrow">⇄</span>
                                            <div className="trade-mini-group">
                                                <span className="mini-tag">Want</span>
                                                {fmt(t.want).map(([r, v]) => (
                                                    <span key={r} className="trade-mini-chip"><ResourceIcon type={r} size={14} /> {v}</span>
                                                ))}
                                            </div>
                                        </div>
                                        {t.fromSeat === game.mySeat ? (
                                            <div className="row" style={{ gap: '0.35rem' }}>
                                                {Object.entries(t.responses).map(([seatStr, ok]) => {
                                                    const pName = game.players.find((p) => p.seat === Number(seatStr))?.name;
                                                    if (ok === true) {
                                                        return (
                                                            <button
                                                                key={seatStr}
                                                                className="btn-amber sm"
                                                                disabled={acting}
                                                                onClick={async () => {
                                                                    const done = await act({ type: 'ExecuteTrade', offerId: t.id, targetSeat: Number(seatStr) });
                                                                    if (done) resetTradeSelections();
                                                                }}
                                                            >
                                                                Swap w/ {pName}
                                                            </button>
                                                        );
                                                    }
                                                    return (
                                                        <span key={seatStr} className={`trade-resp-pill ${ok === false ? 'declined' : 'pending'}`}>
                                                            {pName}: {ok === false ? 'Declined' : 'Pending'}
                                                        </span>
                                                    );
                                                })}
                                                <button
                                                    className="wood-btn sm"
                                                    disabled={acting}
                                                    onClick={async () => {
                                                        const done = await act({ type: 'CancelTrade', offerId: t.id });
                                                        if (done) resetTradeSelections();
                                                    }}
                                                >
                                                    {Object.values(t.responses).length > 0 && Object.values(t.responses).every((v) => v === false) ? 'Dismiss' : 'Cancel'}
                                                </button>
                                            </div>
                                        ) : (
                                            myResp == null ? (
                                                <div className="row" style={{ gap: '0.35rem' }}>
                                                    <button className="btn-emerald sm" disabled={acting} onClick={() => act({ type: 'RespondTrade', offerId: t.id, accept: true })}>Accept</button>
                                                    <button className="wood-btn sm" disabled={acting} onClick={() => handleCounterTrade(t)}>Counter</button>
                                                    <button className="wood-btn sm" disabled={acting} onClick={() => act({ type: 'RespondTrade', offerId: t.id, accept: false })}>Decline</button>
                                                </div>
                                            ) : (
                                                <span className={`trade-resp-pill ${myResp ? 'accepted' : 'declined'}`}>
                                                    You {myResp ? 'accepted' : 'declined'}
                                                </span>
                                            )
                                        )}
                                    </div>
                                );
                            })}
                        </div>
                    )}

                    <HexBoard
                        game={game}
                        buildMode={buildMode}
                        onVertexClick={handleVertex}
                        onEdgeClick={handleEdge}
                        onHexClick={handleHex}
                    />
                </main>

                {/* Desktop Right Parchment Drawer */}
                {!isMobile && drawerOpen && (
                    <aside className="parchment-drawer">
                        {drawerContent}
                    </aside>
                )}
            </div>

            {/* Mobile Slide-Up Bottom Sheet Drawer */}
            {isMobile && drawerOpen && (
                <div className="sheet-backdrop" onClick={() => setDrawerOpen(false)}>
                    <aside className="parchment-sheet" onClick={(e) => e.stopPropagation()}>
                        <div className="sheet-grabber" />
                        {drawerContent}
                    </aside>
                </div>
            )}

            {/* Bottom Tabletop Action Dock */}
            <footer className="bottom-dock">
                {/* Resource Hand */}
                <div className="hand-cards" aria-label="Your resources">
                    {RESOURCES.map((r) => {
                        const qty = myHand[r] ?? 0;
                        const meta = RES_META[r];
                        const popQty = handPops?.gains?.[r] || 0;
                        return (
                            <div
                                key={r}
                                className={`res-card ${qty > 0 ? 'has-cards' : 'empty-card'}`}
                                style={{ '--rc-main': meta.color, '--rc-light': meta.light, '--rc-bg': meta.bg, position: 'relative' }}
                                title={`${meta.label}: ${qty}`}
                            >
                                {popQty > 0 && (
                                    <span key={`${handPops.seq}-${r}`} className="hand-gain-pop">+{popQty}</span>
                                )}
                                <div className="res-card-top">
                                    <span className="res-card-name">{meta.label}</span>
                                    <span className="res-card-qty">{qty}</span>
                                </div>
                                <div className="res-card-art">
                                    <ResourceIcon type={r} size={isMobile ? 24 : 30} />
                                </div>
                            </div>
                        );
                    })}
                </div>

                {/* Build & Action Controls */}
                <div className="action-dock">
                    <div className="build-buttons">
                        <button
                            type="button"
                            className={`build-btn ${buildMode === 'road' ? 'selected' : ''} ${canBuildPhase && canAfford(myHand, BUILD_COSTS.road) ? 'affordable' : ''}`}
                            disabled={!canBuildPhase || acting}
                            onClick={() => setBuildMode((m) => (m === 'road' ? null : 'road'))}
                            title="Build Road (1 Lumber, 1 Brick)"
                        >
                            <PieceIcon type="road" color={myColor} size={20} />
                            <span className="build-label">Road <em>({me?.remainingRoads})</em></span>
                            <CostPips cost={BUILD_COSTS.road} hand={myHand} />
                        </button>

                        <button
                            type="button"
                            className={`build-btn ${buildMode === 'settlement' ? 'selected' : ''} ${canBuildPhase && canAfford(myHand, BUILD_COSTS.settlement) ? 'affordable' : ''}`}
                            disabled={!canBuildPhase || acting}
                            onClick={() => setBuildMode((m) => (m === 'settlement' ? null : 'settlement'))}
                            title="Build Settlement (1 Lumber, 1 Brick, 1 Wool, 1 Grain)"
                        >
                            <PieceIcon type="settlement" color={myColor} size={20} />
                            <span className="build-label">Settle <em>({me?.remainingSettlements})</em></span>
                            <CostPips cost={BUILD_COSTS.settlement} hand={myHand} />
                        </button>

                        <button
                            type="button"
                            className={`build-btn ${buildMode === 'city' ? 'selected' : ''} ${canBuildPhase && canAfford(myHand, BUILD_COSTS.city) ? 'affordable' : ''}`}
                            disabled={!canBuildPhase || acting}
                            onClick={() => setBuildMode((m) => (m === 'city' ? null : 'city'))}
                            title="Upgrade to City (2 Grain, 3 Ore)"
                        >
                            <PieceIcon type="city" color={myColor} size={20} />
                            <span className="build-label">City <em>({me?.remainingCities})</em></span>
                            <CostPips cost={BUILD_COSTS.city} hand={myHand} />
                        </button>

                        <button
                            type="button"
                            className={`build-btn ${canBuildPhase && canAfford(myHand, BUILD_COSTS.dev) ? 'affordable' : ''}`}
                            disabled={!canBuildPhase || acting}
                            onClick={() => act({ type: 'BuyDevCard' })}
                            title="Buy Development Card (1 Wool, 1 Grain, 1 Ore)"
                        >
                            <PieceIcon type="dev" size={20} />
                            <span className="build-label">Buy <em>({game.devDeckCount})</em></span>
                            <CostPips cost={BUILD_COSTS.dev} hand={myHand} />
                        </button>
                    </div>

                    {/* Mobile quick drawer pills + Primary Turn Button */}
                    <div className="dock-right-row">
                        {isMobile && (
                            <div className="mobile-sheet-pills">
                                <button type="button" className={drawerOpen && tab === 'trade' ? 'active' : ''} onClick={() => openDrawerTab('trade')}>Trade</button>
                                <button type="button" className={drawerOpen && tab === 'dev' ? 'active' : ''} onClick={() => openDrawerTab('dev')}>Cards{me?.devCardCount ? ` (${me.devCardCount})` : ''}</button>
                                <button
                                    type="button"
                                    className={`chat-btn-wrap ${drawerOpen && tab === 'log' ? 'active' : ''}`}
                                    onClick={() => openDrawerTab('log')}
                                >
                                    Chat
                                    {hasUnreadChat && <span className="chat-unread-dot" aria-label="Unread messages" />}
                                </button>
                            </div>
                        )}

                        {needOrderRoll ? (
                            <button type="button" className="primary-turn-btn roll" disabled={acting} onClick={() => act({ type: 'RollForOrder' })}>
                                <DiceIcon size={20} />
                                <span>Roll</span>
                            </button>
                        ) : isMyTurn && game.phase === 'RollDice' ? (
                            <button type="button" className="primary-turn-btn roll" disabled={acting} onClick={() => act({ type: 'RollDice' })}>
                                <DieFace value={game.lastDie1 || 6} size={24} />
                                <span>Roll</span>
                            </button>
                        ) : isMyTurn && game.phase === 'MainTurn' ? (
                            <button type="button" className="primary-turn-btn end" disabled={acting} onClick={() => { setBuildMode(null); act({ type: 'EndTurn' }); }}>
                                <span>End Turn</span>
                                <span className="turn-arrow">→</span>
                            </button>
                        ) : (
                            <div className="waiting-turn-pill">
                                <span>{current?.name || 'Waiting'}</span>
                                <em>{isMyTurn ? game.phase : 'Acting…'}</em>
                            </div>
                        )}
                    </div>
                </div>
            </footer>

            {/* Roll for Turn Order Modal */}
            {game.phase === 'SetupRollOrder' && (
                <div className="modal-backdrop">
                    <div className="modal-card parchment-modal order-roll-modal">
                        <div className="modal-title-row">
                            <DiceIcon size={22} />
                            <h3>Roll for Turn Order</h3>
                        </div>
                        <p className="discard-summary">
                            Highest roll places the first settlement and road. Ties are decided <strong>first-come, first-served</strong>.
                        </p>
                        <div className="order-roll-list">
                            {[...game.players]
                                .sort((a, b) => {
                                    const ra = orderRollsBySeat[a.seat];
                                    const rb = orderRollsBySeat[b.seat];
                                    if (ra && !rb) return -1;
                                    if (!ra && rb) return 1;
                                    if (!ra && !rb) return a.seat - b.seat;
                                    if (rb.total !== ra.total) return rb.total - ra.total;
                                    return ra.sequence - rb.sequence;
                                })
                                .map((p) => {
                                    const r = orderRollsBySeat[p.seat];
                                    return (
                                        <div key={p.seat} className={`order-roll-row ${p.isMe ? 'is-me' : ''} ${r ? 'rolled' : ''}`}>
                                            <span className="row" style={{ gap: '0.45rem', flexWrap: 'nowrap', minWidth: 0 }}>
                                                <span className="color-dot lg" style={{ background: p.color }} />
                                                <strong className="order-roll-name">{p.name}</strong>
                                                {p.isMe && <span className="you-tag">You</span>}
                                            </span>
                                            {r ? (
                                                <span className="order-roll-result">
                                                    <span className="order-roll-dice">
                                                        <DieFace value={r.die1} size={22} />
                                                        <DieFace value={r.die2} size={22} />
                                                    </span>
                                                    <strong className="order-roll-total">{r.total}</strong>
                                                    <span className="order-roll-seq" title="Roll order (used to break ties)">#{r.sequence}</span>
                                                </span>
                                            ) : (
                                                <span className="muted-ink">Waiting…</span>
                                            )}
                                        </div>
                                    );
                                })}
                        </div>
                        {needOrderRoll ? (
                            <button
                                type="button"
                                className="btn-amber full scoreboard-btn-lg"
                                disabled={acting}
                                onClick={() => act({ type: 'RollForOrder' })}
                            >
                                <DiceIcon size={18} />
                                <span>Roll Dice</span>
                            </button>
                        ) : (
                            <div className="queue-banner" style={{ justifyContent: 'center' }}>
                                <span className="queue-spinner" aria-hidden="true" />
                                <span>You rolled <strong>{myOrderRoll?.total}</strong>! Waiting for remaining players…</span>
                            </div>
                        )}
                    </div>
                </div>
            )}

            {/* Discard Modal */}
            {needDiscard && (
                <div className="modal-backdrop">
                    <div className="modal-card parchment-modal">
                        <div className="modal-title-row">
                            <CrownIcon size={22} />
                            <h3>Bandit Rolled 7 — Discard {discardRequired}</h3>
                        </div>
                        <p className="discard-summary">
                            You hold <strong>{me?.resourceCount ?? 0}</strong> cards. Choose <strong>{discardRequired}</strong> to discard ({discardTotal} / {discardRequired} selected).
                        </p>
                        <ResourceStepper map={discardMap} onChange={setDiscardMap} maxMap={myHand} maxTotal={discardRequired} showOwned />
                        <div className="discard-actions">
                            <button
                                type="button"
                                className="wood-btn"
                                onClick={() => setDiscardMap(EMPTY_RES())}
                                disabled={discardTotal === 0 || acting}
                            >
                                Clear
                            </button>
                            <button
                                type="button"
                                className="btn-amber"
                                style={{ flex: 1 }}
                                onClick={submitDiscard}
                                disabled={discardTotal !== discardRequired || acting}
                            >
                                Confirm Discard ({discardTotal} / {discardRequired})
                            </button>
                        </div>
                    </div>
                </div>
            )}

            {/* Steal Target Modal */}
            {isMyTurn && game.phase === 'Steal' && (
                <div className="modal-backdrop">
                    <div className="modal-card parchment-modal">
                        <div className="modal-title-row">
                            <SwordIcon size={22} />
                            <h3>Take 1 Card From a Rival</h3>
                        </div>
                        <div className="drawer-stack">
                            {game.stealCandidateSeats.map((s) => {
                                const p = game.players.find((x) => x.seat === s);
                                return (
                                    <button key={s} type="button" className="steal-target-btn" disabled={acting} onClick={() => act({ type: 'Steal', targetSeat: s })}>
                                        <span className="row">
                                            <span className="color-dot lg" style={{ background: p?.color }} />
                                            <strong>{p?.name}</strong>
                                        </span>
                                        <span className="hud-chip dark"><CardBackIcon size={13} /> {p?.resourceCount}</span>
                                    </button>
                                );
                            })}
                        </div>
                    </div>
                </div>
            )}

            {/* Quick Rules & Costs Modal */}
            {showRules && (
                <div className="modal-backdrop" onClick={() => setShowRules(false)}>
                    <div className="modal-card parchment-modal rules-modal" onClick={(e) => e.stopPropagation()}>
                        <div className="spread">
                            <div className="modal-title-row">
                                <HelpIcon size={20} />
                                <h3>Quick Rules</h3>
                            </div>
                            <button type="button" className="wood-btn sm" onClick={() => setShowRules(false)}>Close</button>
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
                            <div><strong>Awards:</strong> Longest Road (5+ connected roads) = <strong>+2 VP</strong>. Largest Force (3+ Knights) = <strong>+2 VP</strong>.</div>
                            <div><strong>Bandit (7):</strong> Anyone holding more than 7 cards discards half. Move the Bandit to block a tile and steal 1 card.</div>
                            <div><strong>Trading:</strong> Bank swaps are 4:1 (3:1 or 2:1 at harbors). Player trades can be accepted, countered, or declined.</div>
                        </div>
                    </div>
                </div>
            )}
        </div>
    );

    if (previewMobile && !isViewportMobile) {
        return (
            <div className="mobile-preview-stage">
                <div className="mobile-preview-frame">
                    {gameShell}
                </div>
            </div>
        );
    }

    return gameShell;
}