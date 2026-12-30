import React, { useState, useEffect, useRef, useMemo } from 'react';
import { RESOURCES, RES_META, DEV_META, BUILD_COSTS, canAfford, sumResources } from '../api.js';
import { getResolvedTheme, toggleTheme } from '../theme.js';
import { BOARD_THEMES, getBoardTheme, setBoardTheme } from '../boardTheme.js';
import {
    isMuted,
    toggleMute,
    isAmbienceOn,
    toggleAmbience,
    playDiceRoll,
    playBuild,
    playBuildRoad,
    playBuildSettlement,
    playBuildCity,
    playBandit,
    playAwardHorn,
    playDevCard,
    playResourceGain,
    playYourTurn,
    playTradePing,
    playChatPing
} from '../sound.js';
import HexBoard from './HexBoard.jsx';
import { computeCoachAdvice } from '../settlerCoach.js';
import { SettlerPortrait } from './SettlerAvatar.jsx';
import './game-fx.css';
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
const COACH_KEY = 'hexsettlers_coach';

function MusicNoteIcon({ size = 14 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.1" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <path d="M9 18V5l12-2v13" />
            <circle cx="6" cy="18" r="3" />
            <circle cx="18" cy="16" r="3" />
        </svg>
    );
}

function PaletteSparkleIcon({ size = 14 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <path d="M12 2.5a9.5 9.5 0 0 0 0 19h1.3a2.2 2.2 0 0 0 1.6-3.7 2.2 2.2 0 0 1 1.6-3.7H18a3.5 3.5 0 0 0 3.5-3.5C21.5 5.9 17.2 2.5 12 2.5Z" />
            <circle cx="7.5" cy="10.5" r="1.15" fill="currentColor" stroke="none" />
            <circle cx="11.5" cy="7.5" r="1.15" fill="currentColor" stroke="none" />
            <circle cx="15.8" cy="9.4" r="1.15" fill="currentColor" stroke="none" />
            <circle cx="8.4" cy="14.9" r="1.15" fill="currentColor" stroke="none" />
        </svg>
    );
}

function CoachStarIcon({ size = 14 }) {
    return (
        <svg width={size} height={size} viewBox="0 0 24 24" fill="none" aria-hidden="true">
            <path
                d="M12 2.5 14.7 8.4 21 9.2 16.3 13.6 17.6 19.9 12 16.7 6.4 19.9 7.7 13.6 3 9.2 9.3 8.4 12 2.5Z"
                fill="currentColor"
                stroke="#3b2410"
                strokeWidth="1.4"
                strokeLinejoin="round"
            />
        </svg>
    );
}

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

function prefersReducedMotion() {
    return typeof window !== 'undefined'
        && typeof window.matchMedia === 'function'
        && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
}

function randomDieFace(prev = 0) {
    const face = 1 + Math.floor(Math.random() * 6);
    return face === prev ? ((face % 6) + 1) : face;
}

export default function GameView({ game, user, hub, chat, onLeave, onRematch, onError, onShowScoreboard }) {
    const [tab, setTab] = useState('trade'); // trade | dev | log
    const [isViewportMobile, setIsViewportMobile] = useState(() => isNarrowViewport());
    const [previewMobile, setPreviewMobile] = useState(false);
    const isMobile = isViewportMobile || previewMobile;
    const [drawerOpen, setDrawerOpen] = useState(() => !isNarrowViewport());
    const [buildMode, setBuildMode] = useState(null); // null | road | settlement | city
    const [hoveredBuild, setHoveredBuild] = useState(null); // null | road | settlement | city | dev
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
    const [diceRolling, setDiceRolling] = useState(false);
    const [tumbleDice, setTumbleDice] = useState(null);
    const [bigMoment, setBigMoment] = useState(null);
    const [muted, setMutedState] = useState(() => isMuted());
    const [ambienceOn, setAmbienceState] = useState(() => isAmbienceOn());
    const [boardTheme, setBoardThemeState] = useState(() => getBoardTheme());
    const [optionsOpen, setOptionsOpen] = useState(false);
    const optionsWrapRef = useRef(null);
    const [failedResArt, setFailedResArt] = useState({});
    const [coachOn, setCoachOn] = useState(() => {
        try {
            const saved = window.localStorage.getItem(COACH_KEY);
            if (saved === '1') return true;
            if (saved === '0') return false;
        } catch { /* ignore */ }
        return Boolean(user?.isGuest || (user?.gamesPlayed ?? 0) === 0);
    });
    const [resolvedTheme, setResolvedTheme] = useState(() => getResolvedTheme());

    function setCoachEnabled(next) {
        const val = Boolean(next);
        setCoachOn(val);
        try {
            window.localStorage.setItem(COACH_KEY, val ? '1' : '0');
        } catch { /* ignore */ }
    }

    useEffect(() => {
        const syncTheme = () => setResolvedTheme(getResolvedTheme());
        const syncBoard = () => setBoardThemeState(getBoardTheme());
        const syncAmbience = () => setAmbienceState(isAmbienceOn());
        window.addEventListener('hexsettlers-theme-change', syncTheme);
        window.addEventListener('hexsettlers-board-theme-change', syncBoard);
        window.addEventListener('hexsettlers-ambience-change', syncAmbience);
        return () => {
            window.removeEventListener('hexsettlers-theme-change', syncTheme);
            window.removeEventListener('hexsettlers-board-theme-change', syncBoard);
            window.removeEventListener('hexsettlers-ambience-change', syncAmbience);
        };
    }, []);

    useEffect(() => {
        if (!optionsOpen) return;
        function handlePointerDown(ev) {
            if (optionsWrapRef.current && !optionsWrapRef.current.contains(ev.target)) {
                setOptionsOpen(false);
            }
        }
        function handleKeyDown(ev) {
            if (ev.key === 'Escape') setOptionsOpen(false);
        }
        document.addEventListener('pointerdown', handlePointerDown);
        document.addEventListener('keydown', handleKeyDown);
        return () => {
            document.removeEventListener('pointerdown', handlePointerDown);
            document.removeEventListener('keydown', handleKeyDown);
        };
    }, [optionsOpen]);
    const [showRules, setShowRules] = useState(false);
    const [showLeaveConfirm, setShowLeaveConfirm] = useState(false);
    const [secondsLeft, setSecondsLeft] = useState(null);

    useEffect(() => {
        if (!showLeaveConfirm) return;
        function handleKeyDown(ev) {
            if (ev.key === 'Escape') setShowLeaveConfirm(false);
        }
        document.addEventListener('keydown', handleKeyDown);
        return () => document.removeEventListener('keydown', handleKeyDown);
    }, [showLeaveConfirm]);

    function handleExitRequest() {
        if (game.phase === 'GameOver') {
            onLeave();
        } else {
            setShowLeaveConfirm(true);
        }
    }
    const lastSeqRef = useRef(game.rollSequence || 0);
    const lastActionSeqRef = useRef(game.lastAction?.sequence || 0);
    const lastSeatRef = useRef(game.currentSeat);
    const lastTradeIdsRef = useRef(new Set((game.activeTrades || []).map((t) => t.id)));
    const lastPhaseRef = useRef(game.phase);
    const latestGameRef = useRef(game);
    latestGameRef.current = game;
    const lastAwardsRef = useRef({
        gameId: game.gameId,
        lr: game.longestRoadSeat ?? null,
        la: game.largestArmySeat ?? null
    });
    const lastHornActionSeqRef = useRef(0);
    const matchPointAnnouncedRef = useRef({ gameId: null, keys: new Set() });
    const bigMomentQueueRef = useRef([]);
    const bigMomentTimerRef = useRef(null);
    const bigMomentActiveRef = useRef(false);
    const bigMomentIdRef = useRef(0);

    function clearBigMoments() {
        if (bigMomentTimerRef.current) {
            clearTimeout(bigMomentTimerRef.current);
            bigMomentTimerRef.current = null;
        }
        bigMomentQueueRef.current = [];
        bigMomentActiveRef.current = false;
        setBigMoment(null);
    }

    function drainBigMomentQueue() {
        if (bigMomentActiveRef.current) return;
        const next = bigMomentQueueRef.current.shift();
        if (!next) {
            setBigMoment(null);
            return;
        }
        bigMomentActiveRef.current = true;
        setBigMoment(next);
        bigMomentTimerRef.current = setTimeout(() => {
            bigMomentActiveRef.current = false;
            setBigMoment(null);
            if (bigMomentQueueRef.current.length > 0) {
                bigMomentTimerRef.current = setTimeout(() => {
                    drainBigMomentQueue();
                }, 90);
            } else {
                bigMomentTimerRef.current = null;
            }
        }, 1700);
    }

    function enqueueBigMoment(moment) {
        if (bigMomentQueueRef.current.length >= 2) return;
        bigMomentQueueRef.current.push({
            ...moment,
            id: ++bigMomentIdRef.current
        });
        drainBigMomentQueue();
    }

    useEffect(() => () => clearBigMoments(), []);

    useEffect(() => {
        clearBigMoments();
        lastSeqRef.current = game.rollSequence || 0;
        lastActionSeqRef.current = game.lastAction?.sequence || 0;
        lastHornActionSeqRef.current = 0;
        setHoveredBuild(null);
        setShowLeaveConfirm(false);
        setDiceRolling(false);
        setTumbleDice(null);
    }, [game.gameId]);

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

    // Trigger animated dice tumble (~0.42s), Bandit SFX/banner on 7, and +N gain pops
    useEffect(() => {
        const g = latestGameRef.current;
        const seq = g.rollSequence || 0;
        if (seq <= lastSeqRef.current) {
            lastSeqRef.current = seq;
            return;
        }
        lastSeqRef.current = seq;
        playDiceRoll();

        const rolledSum = (g.lastDie1 || 0) + (g.lastDie2 || 0);
        const isBanditRoll = rolledSum === 7 && g.lastAction?.kind === 'RollDice';
        const reduced = prefersReducedMotion();
        const roller = g.players.find((p) => p.seat === g.currentSeat);

        let tumbleInterval = null;
        let tumbleStopTimer = null;
        let diceTimer = null;
        let banditSfxTimer = null;

        if (!reduced && g.lastDie1 > 0) {
            setDiceRolling(true);
            setDicePop(false);
            let prev1 = g.lastDie1;
            let prev2 = g.lastDie2;
            const nextFace = () => {
                prev1 = randomDieFace(prev1);
                prev2 = randomDieFace(prev2);
                setTumbleDice({ d1: prev1, d2: prev2 });
            };
            nextFace();
            tumbleInterval = setInterval(nextFace, 70);
            tumbleStopTimer = setTimeout(() => {
                if (tumbleInterval) clearInterval(tumbleInterval);
                tumbleInterval = null;
                setTumbleDice(null);
                setDiceRolling(false);
                setDicePop(true);
                diceTimer = setTimeout(() => setDicePop(false), 380);
            }, 420);
        } else {
            setDiceRolling(false);
            setTumbleDice(null);
            setDicePop(true);
            diceTimer = setTimeout(() => setDicePop(false), 520);
        }

        if (isBanditRoll) {
            banditSfxTimer = setTimeout(() => playBandit(), reduced ? 0 : 180);
            enqueueBigMoment({
                tone: 'bandit',
                icon: 'bandit',
                title: 'Bandit Strikes!',
                subtitle: `${g.lastAction?.playerName || roller?.name || 'A settler'} rolled 7 — Move the Bandit`,
                color: g.lastAction?.playerColor || roller?.color
            });
        }

        const gains = {};
        (g.lastPayouts || []).forEach((p) => {
            if (p.seat === g.mySeat && p.amount > 0) {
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
            if (tumbleInterval) clearInterval(tumbleInterval);
            if (tumbleStopTimer) clearTimeout(tumbleStopTimer);
            if (diceTimer) clearTimeout(diceTimer);
            if (banditSfxTimer) clearTimeout(banditSfxTimer);
            if (popTimer) clearTimeout(popTimer);
        };
    }, [game.rollSequence]);

    // Show non-blocking Move Feed pill, layered SFX, Dev Card banners, and VP gain flash
    useEffect(() => {
        const la = latestGameRef.current.lastAction;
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

        if (la.kind === 'BuildRoad' || la.kind === 'PlaceSetupRoad' || la.kind === 'BuildRoadBuilding') {
            playBuildRoad();
        } else if (la.kind === 'BuildSettlement' || la.kind === 'PlaceSetupSettlement') {
            playBuildSettlement();
        } else if (la.kind === 'BuildCity') {
            playBuildCity();
        } else if (la.kind === 'BuyDevCard' || la.kind === 'PlayDevCard') {
            playDevCard();
        } else if (la.kind === 'MoveRobber' || la.kind === 'Steal') {
            playBandit();
        } else if (la.kind === 'Build') {
            playBuild();
        }

        const summary = la.summary || '';
        if ((summary.includes('Longest Road') || summary.includes('Largest Force')) && lastHornActionSeqRef.current !== la.sequence) {
            lastHornActionSeqRef.current = la.sequence;
            playAwardHorn();
        }

        if (la.kind === 'PlayDevCard') {
            if (summary.includes('Road Crew')) {
                enqueueBigMoment({
                    tone: 'dev',
                    icon: 'road',
                    title: 'Road Crew!',
                    subtitle: `${la.playerName} builds 2 free roads`,
                    color: la.playerColor
                });
            } else if (summary.includes('Harvest Boon')) {
                enqueueBigMoment({
                    tone: 'dev',
                    icon: 'dev',
                    title: 'Harvest Boon!',
                    subtitle: `${la.playerName} draws 2 resources from the Bank`,
                    color: la.playerColor
                });
            } else if (summary.includes('claimed all')) {
                enqueueBigMoment({
                    tone: 'dev',
                    icon: 'dev',
                    title: 'Monopoly!',
                    subtitle: `${la.playerName} ${summary}`,
                    color: la.playerColor
                });
            }
        }

        if (la.vpDelta > 0) {
            setVpPop({ sequence: la.sequence, seat: la.seat, delta: la.vpDelta });
            vpTimer = setTimeout(() => setVpPop((cur) => (cur?.sequence === la.sequence ? null : cur)), 2700);
        }
        return () => {
            if (feedTimer) clearTimeout(feedTimer);
            if (vpTimer) clearTimeout(vpTimer);
        };
    }, [game.lastAction?.sequence]);

    // Award banners & horn fanfare when Longest Road or Largest Force changes hands
    useEffect(() => {
        const curLR = game.longestRoadSeat ?? null;
        const curLA = game.largestArmySeat ?? null;
        if (lastAwardsRef.current.gameId !== game.gameId) {
            lastAwardsRef.current = { gameId: game.gameId, lr: curLR, la: curLA };
            return;
        }
        const actionSeq = game.lastAction?.sequence || -1;
        let shouldPlayHorn = false;

        if (curLR !== null && curLR !== lastAwardsRef.current.lr) {
            const holder = game.players.find((p) => p.seat === curLR);
            shouldPlayHorn = true;
            enqueueBigMoment({
                tone: 'award',
                icon: 'road',
                title: 'Longest Road Claimed (+2 VP)',
                subtitle: `${holder?.name || 'A settler'} controls the longest trade route`,
                color: holder?.color
            });
        }
        if (curLA !== null && curLA !== lastAwardsRef.current.la) {
            const holder = game.players.find((p) => p.seat === curLA);
            shouldPlayHorn = true;
            enqueueBigMoment({
                tone: 'award',
                icon: 'sword',
                title: 'Largest Force Claimed (+2 VP)',
                subtitle: `${holder?.name || 'A settler'} commands the Largest Force`,
                color: holder?.color
            });
        }
        if (shouldPlayHorn && lastHornActionSeqRef.current !== actionSeq) {
            lastHornActionSeqRef.current = actionSeq;
            playAwardHorn();
        }
        lastAwardsRef.current = { gameId: game.gameId, lr: curLR, la: curLA };
    }, [game.gameId, game.longestRoadSeat, game.largestArmySeat, game.players, game.lastAction?.sequence]);

    // Match Point! banner once per seat & threshold (8 or 9 public VP) per gameId
    useEffect(() => {
        if (matchPointAnnouncedRef.current.gameId !== game.gameId) {
            const seeded = new Set();
            (game.players || []).forEach((p) => {
                const pubVp = p.publicVp ?? 0;
                if (pubVp >= 8) seeded.add(`${p.seat}:8`);
                if (pubVp >= 9) seeded.add(`${p.seat}:9`);
            });
            matchPointAnnouncedRef.current = { gameId: game.gameId, keys: seeded };
            return;
        }
        if (game.phase === 'GameOver') return;
        const { keys } = matchPointAnnouncedRef.current;
        (game.players || []).forEach((p) => {
            const pubVp = p.publicVp ?? 0;
            if (pubVp >= 9 && pubVp < 10 && !keys.has(`${p.seat}:9`)) {
                keys.add(`${p.seat}:8`);
                keys.add(`${p.seat}:9`);
                enqueueBigMoment({
                    tone: 'matchpoint',
                    icon: 'trophy',
                    title: 'Match Point!',
                    subtitle: `${p.name} reaches 9 VP — 1 point from victory`,
                    color: p.color
                });
            } else if (pubVp === 8 && !keys.has(`${p.seat}:8`)) {
                keys.add(`${p.seat}:8`);
                enqueueBigMoment({
                    tone: 'matchpoint',
                    icon: 'trophy',
                    title: 'Match Point!',
                    subtitle: `${p.name} reaches 8 VP — closing in on victory`,
                    color: p.color
                });
            }
        });
    }, [game.gameId, game.players, game.phase]);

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

    // Smart Settler Coach: strategy advice mirroring IntermediateBotStrategy
    const coachAdvice = useMemo(
        () => (coachOn ? computeCoachAdvice(game, me) : null),
        [coachOn, game, me]
    );
    const activeCostKey = hoveredBuild || buildMode;
    const activeCost = activeCostKey ? BUILD_COSTS[activeCostKey] : null;
    const displayDie1 = diceRolling && tumbleDice ? tumbleDice.d1 : game.lastDie1;
    const displayDie2 = diceRolling && tumbleDice ? tumbleDice.d2 : game.lastDie2;
    const displaySum = displayDie1 > 0 ? displayDie1 + displayDie2 : 0;
    const showHotSeven = !diceRolling && lastSum === 7;

    useEffect(() => {
        if (!canBuildPhase) {
            setHoveredBuild(null);
        }
    }, [canBuildPhase]);

    function buildHoverProps(key) {
        return {
            onMouseEnter: () => setHoveredBuild(key),
            onMouseLeave: () => setHoveredBuild((cur) => (cur === key ? null : cur)),
            onFocus: () => setHoveredBuild(key),
            onBlur: () => setHoveredBuild((cur) => (cur === key ? null : cur))
        };
    }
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
                                Give <strong>{bankRate}</strong> {RES_META[giveRes].label} for <strong>1</strong> {RES_META[recvRes].label}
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
                                            title={`${RES_META[r].label} (${rate}:1)`}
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
                                        title={`${RES_META[r].label} (Bank: ${game.bank?.[r] ?? 0})`}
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
                                Swap {bankRate} {RES_META[giveRes].label} → 1 {RES_META[recvRes].label}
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
                                                {RESOURCES.map((r) => <option key={r} value={r}>{RES_META[r].label}</option>)}
                                            </select>
                                            <select className="parchment-select" value={yop2} onChange={(e) => setYop2(e.target.value)}>
                                                {RESOURCES.map((r) => <option key={r} value={r}>{RES_META[r].label}</option>)}
                                            </select>
                                        </div>
                                    )}

                                    {type === 'Monopoly' && owned > 0 && (
                                        <select className="parchment-select" value={monoRes} onChange={(e) => setMonoRes(e.target.value)}>
                                            {RESOURCES.map((r) => <option key={r} value={r}>{RES_META[r].label}</option>)}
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
                <div className={`dice-tray ${diceRolling ? 'dice-rolling' : ''} ${dicePop ? 'dice-pop' : ''}`}>
                    {displayDie1 > 0 ? (
                        <>
                            <DieFace value={displayDie1} size={28} hot={showHotSeven} />
                            <DieFace value={displayDie2} size={28} hot={showHotSeven} />
                            <span className={`dice-sum ${showHotSeven ? 'hot' : ''}`}>{displaySum}</span>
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
                        className={`wood-btn sm icon-only-btn desktop-only ${ambienceOn && !muted ? 'ambience-active' : ''}`}
                        onClick={() => setAmbienceState(toggleAmbience())}
                        title={ambienceOn ? 'Turn off Harbor Ambience' : 'Turn on Harbor Ambience (ocean waves & harp)'}
                        aria-label={ambienceOn ? 'Turn off Harbor Ambience' : 'Turn on Harbor Ambience'}
                        aria-pressed={ambienceOn}
                    >
                        <MusicNoteIcon size={14} />
                    </button>
                    <div className="table-options-wrap" ref={optionsWrapRef}>
                        <button
                            type="button"
                            className={`wood-btn sm icon-only-btn ${optionsOpen ? 'options-active' : ''}`}
                            onClick={() => setOptionsOpen((v) => !v)}
                            title="Board Season, Settler Coach & Harbor Ambience"
                            aria-label="Table Options: Board Season, Settler Coach & Harbor Ambience"
                            aria-expanded={optionsOpen}
                            aria-haspopup="dialog"
                        >
                            <PaletteSparkleIcon size={14} />
                        </button>
                        {optionsOpen && (
                            <div className="table-options-popover" role="dialog" aria-label="Table Options">
                                <div className="table-options-section">
                                    <div className="table-options-heading">Board Season</div>
                                    <div className="season-popover-grid">
                                        {BOARD_THEMES.map((t) => {
                                            const selected = boardTheme === t.id;
                                            return (
                                                <button
                                                    key={t.id}
                                                    type="button"
                                                    className={`season-opt-pill ${selected ? 'active' : ''}`}
                                                    onClick={() => {
                                                        setBoardTheme(t.id);
                                                        setBoardThemeState(t.id);
                                                    }}
                                                    aria-pressed={selected}
                                                >
                                                    <span className="season-swatch" style={{ background: t.swatch }} aria-hidden="true" />
                                                    <span className="season-opt-name">{t.name}</span>
                                                </button>
                                            );
                                        })}
                                    </div>
                                </div>

                                <div className="table-options-divider" />

                                <div className="table-options-row">
                                    <div className="table-options-copy">
                                        <strong>Settler Coach</strong>
                                        <span>Smart move tips &amp; strategy reasons</span>
                                    </div>
                                    <button
                                        type="button"
                                        className={`options-toggle-pill ${coachOn ? 'on' : ''}`}
                                        onClick={() => setCoachEnabled(!coachOn)}
                                        aria-pressed={coachOn}
                                    >
                                        {coachOn ? 'ON' : 'OFF'}
                                    </button>
                                </div>

                                <div className="table-options-row">
                                    <div className="table-options-copy">
                                        <strong>Harbor Ambience</strong>
                                        <span>{muted ? 'Unmute audio to listen' : 'Calm waves & harbor harp'}</span>
                                    </div>
                                    <button
                                        type="button"
                                        className={`options-toggle-pill ${ambienceOn && !muted ? 'on' : ''}`}
                                        onClick={() => setAmbienceState(toggleAmbience())}
                                        aria-pressed={ambienceOn}
                                    >
                                        {ambienceOn ? 'ON' : 'OFF'}
                                    </button>
                                </div>
                            </div>
                        )}
                    </div>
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
                            className={`wood-btn sm ${previewMobile ? 'icon-only-btn preview-active' : ''}`}
                            onClick={toggleMobilePreview}
                            title={previewMobile ? 'Switch back to desktop view' : 'Preview mobile layout'}
                            aria-label={previewMobile ? 'Switch back to desktop view' : 'Preview mobile layout'}
                        >
                            {previewMobile ? <><DesktopIcon size={14} /><span className="hide-xs">Desktop</span></> : <><MobileIcon size={14} /><span>Mobile</span></>}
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
                    <button type="button" className="wood-btn sm danger-outline" onClick={handleExitRequest} title="Leave match">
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
                                <div className="player-banner-portrait">
                                    <SettlerPortrait
                                        avatarId={p.avatarId}
                                        seatIndex={p.seat}
                                        isBot={p.isBot}
                                        botDifficulty={p.botDifficulty}
                                        size={isMobile ? 26 : 30}
                                    />
                                </div>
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
                    {bigMoment && (
                        <div
                            key={`moment-${bigMoment.id}`}
                            className={`big-moment-banner tone-${bigMoment.tone}`}
                            role="status"
                            aria-live="polite"
                        >
                            <div className="big-moment-ribbon">
                                <span className="big-moment-icon" aria-hidden="true">
                                    {bigMoment.icon === 'road' && <PathIcon size={18} />}
                                    {bigMoment.icon === 'sword' && <SwordIcon size={18} />}
                                    {bigMoment.icon === 'bandit' && <CrownIcon size={18} />}
                                    {bigMoment.icon === 'dev' && <DevCardIcon size={16} />}
                                    {bigMoment.icon === 'trophy' && <TrophyIcon size={18} />}
                                </span>
                                <div className="big-moment-copy">
                                    <span className="big-moment-title">{bigMoment.title}</span>
                                    {bigMoment.subtitle && (
                                        <span className="big-moment-sub">
                                            {bigMoment.color && (
                                                <span className="big-moment-dot" style={{ background: bigMoment.color }} />
                                            )}
                                            <span>{bigMoment.subtitle}</span>
                                        </span>
                                    )}
                                </div>
                            </div>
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
                        coachVertexIds={coachAdvice?.vertexIds || []}
                        coachEdgeIds={coachAdvice?.edgeIds || []}
                        coachHexId={coachAdvice?.hexId ?? null}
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

            {/* Bottom Tabletop Action Dock + Non-Blocking Settler Coach Tip Bar */}
            <div className="bottom-dock-wrap">
                {coachAdvice && (
                    <div className="coach-tip-bar" role="status" aria-live="polite">
                        <span className="coach-tip-icon" aria-hidden="true">
                            <CoachStarIcon size={14} />
                        </span>
                        <span className="coach-tip-text">
                            <strong className="coach-tip-title">{coachAdvice.title}:</strong> {coachAdvice.why}
                        </span>
                        <button
                            type="button"
                            className="coach-tip-hide"
                            onClick={() => setCoachEnabled(false)}
                            title="Hide Settler Coach tips (re-enable in Table Options)"
                            aria-label="Hide tips"
                        >
                            <span>Hide tips</span>
                            <span aria-hidden="true">×</span>
                        </button>
                    </div>
                )}

                <footer className="bottom-dock">
                    {/* Resource Hand */}
                    <div className="hand-cards" aria-label="Your resources">
                        {RESOURCES.map((r) => {
                            const qty = myHand[r] ?? 0;
                            const meta = RES_META[r];
                            const popQty = handPops?.gains?.[r] || 0;
                            const reqQty = activeCost?.[r] ?? 0;
                            const costState = reqQty > 0 ? (qty >= reqQty ? 'cost-ready' : 'cost-short') : '';
                            const hasPaintedArt = !failedResArt[r];
                            return (
                                <div
                                    key={r}
                                    className={`res-card ${qty > 0 ? 'has-cards' : 'empty-card'} ${costState}`}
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
                                    <div className={`res-card-art ${hasPaintedArt ? 'has-painted-art' : ''}`}>
                                        {hasPaintedArt ? (
                                            <img
                                                src={`/art/res-${r.toLowerCase()}.png`}
                                                alt=""
                                                className="res-card-img"
                                                draggable={false}
                                                loading="eager"
                                                onError={() => setFailedResArt((prev) => (prev[r] ? prev : { ...prev, [r]: true }))}
                                            />
                                        ) : (
                                            <ResourceIcon type={r} size={isMobile ? 24 : 30} />
                                        )}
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
                                className={`build-btn ${buildMode === 'road' ? 'selected' : ''} ${canBuildPhase && canAfford(myHand, BUILD_COSTS.road) ? 'affordable' : ''} ${canBuildPhase && coachAdvice?.recommendedBuild === 'road' ? 'coach-recommended' : ''}`}
                                disabled={!canBuildPhase || acting}
                                onClick={() => setBuildMode((m) => (m === 'road' ? null : 'road'))}
                                {...buildHoverProps('road')}
                                title="Build Road (1 Wood, 1 Clay)"
                            >
                                <PieceIcon type="road" color={myColor} size={20} />
                                <span className="build-label">Road <em>({me?.remainingRoads})</em></span>
                                <CostPips cost={BUILD_COSTS.road} hand={myHand} />
                            </button>

                            <button
                                type="button"
                                className={`build-btn ${buildMode === 'settlement' ? 'selected' : ''} ${canBuildPhase && canAfford(myHand, BUILD_COSTS.settlement) ? 'affordable' : ''} ${canBuildPhase && coachAdvice?.recommendedBuild === 'settlement' ? 'coach-recommended' : ''}`}
                                disabled={!canBuildPhase || acting}
                                onClick={() => setBuildMode((m) => (m === 'settlement' ? null : 'settlement'))}
                                {...buildHoverProps('settlement')}
                                title="Build Settlement (1 Wood, 1 Clay, 1 Sheep, 1 Hay)"
                            >
                                <PieceIcon type="settlement" color={myColor} size={20} />
                                <span className="build-label">Settle <em>({me?.remainingSettlements})</em></span>
                                <CostPips cost={BUILD_COSTS.settlement} hand={myHand} />
                            </button>

                            <button
                                type="button"
                                className={`build-btn ${buildMode === 'city' ? 'selected' : ''} ${canBuildPhase && canAfford(myHand, BUILD_COSTS.city) ? 'affordable' : ''} ${canBuildPhase && coachAdvice?.recommendedBuild === 'city' ? 'coach-recommended' : ''}`}
                                disabled={!canBuildPhase || acting}
                                onClick={() => setBuildMode((m) => (m === 'city' ? null : 'city'))}
                                {...buildHoverProps('city')}
                                title="Upgrade to City (2 Hay, 3 Rock)"
                            >
                                <PieceIcon type="city" color={myColor} size={20} />
                                <span className="build-label">City <em>({me?.remainingCities})</em></span>
                                <CostPips cost={BUILD_COSTS.city} hand={myHand} />
                            </button>

                            <button
                                type="button"
                                className={`build-btn ${canBuildPhase && canAfford(myHand, BUILD_COSTS.dev) ? 'affordable' : ''} ${canBuildPhase && coachAdvice?.recommendedBuild === 'dev' ? 'coach-recommended' : ''}`}
                                disabled={!canBuildPhase || acting}
                                onClick={() => { setHoveredBuild(null); act({ type: 'BuyDevCard' }); }}
                                {...buildHoverProps('dev')}
                                title="Buy Development Card (1 Sheep, 1 Hay, 1 Rock)"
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
            </div>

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
                                            <span className="order-roll-player">
                                                <SettlerPortrait
                                                    avatarId={p.avatarId}
                                                    seatIndex={p.seat}
                                                    isBot={p.isBot}
                                                    botDifficulty={p.botDifficulty}
                                                    size={isMobile ? 26 : 30}
                                                    className="order-roll-portrait"
                                                />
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

            {/* Leave Live Game Confirmation Modal */}
            {showLeaveConfirm && (
                <div className="modal-backdrop" onClick={() => setShowLeaveConfirm(false)}>
                    <div
                        className="modal-card parchment-modal leave-confirm-modal"
                        role="alertdialog"
                        aria-modal="true"
                        aria-labelledby="leave-confirm-title"
                        aria-describedby="leave-confirm-copy"
                        onClick={(e) => e.stopPropagation()}
                    >
                        <div className="modal-title-row">
                            <span className="leave-confirm-icon" aria-hidden="true">
                                <LogOutIcon size={20} />
                            </span>
                            <h3 id="leave-confirm-title">Leave Live Game?</h3>
                        </div>
                        <p id="leave-confirm-copy" className="leave-confirm-copy">
                            Are you sure you would like to leave this game? Leaving a live match will forfeit your seat.
                        </p>
                        <div className="leave-confirm-actions">
                            <button
                                type="button"
                                className="wood-btn"
                                onClick={() => setShowLeaveConfirm(false)}
                            >
                                Stay in Game
                            </button>
                            <button
                                type="button"
                                className="btn-ruby leave-confirm-btn"
                                onClick={() => {
                                    setShowLeaveConfirm(false);
                                    onLeave();
                                }}
                            >
                                Leave Game
                            </button>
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