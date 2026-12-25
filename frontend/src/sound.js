const MUTE_KEY = 'hexsettlers_muted';

let audioCtx = null;
let mutedCache = null;

function getCtx() {
    if (typeof window === 'undefined') return null;
    const Ctx = window.AudioContext || window.webkitAudioContext;
    if (!Ctx) return null;
    if (!audioCtx) {
        try {
            audioCtx = new Ctx();
        } catch {
            return null;
        }
    }
    if (audioCtx.state === 'suspended') {
        audioCtx.resume().catch(() => {});
    }
    return audioCtx;
}

export function isMuted() {
    if (mutedCache !== null) return mutedCache;
    try {
        mutedCache = window.localStorage.getItem(MUTE_KEY) === '1';
    } catch {
        mutedCache = false;
    }
    return mutedCache;
}

export function setMuted(val) {
    mutedCache = Boolean(val);
    try {
        window.localStorage.setItem(MUTE_KEY, mutedCache ? '1' : '0');
    } catch { /* ignore */ }
}

export function toggleMute() {
    const next = !isMuted();
    setMuted(next);
    return next;
}

function tone(freq, duration = 0.12, type = 'triangle', gainPeak = 0.08, delay = 0, freqEnd = null) {
    if (isMuted()) return;
    const ctx = getCtx();
    if (!ctx) return;
    try {
        const now = ctx.currentTime + delay;
        const osc = ctx.createOscillator();
        const gain = ctx.createGain();
        osc.type = type;
        osc.frequency.setValueAtTime(freq, now);
        if (freqEnd !== null) {
            osc.frequency.exponentialRampToValueAtTime(Math.max(40, freqEnd), now + duration);
        }
        gain.gain.setValueAtTime(0.0001, now);
        gain.gain.exponentialRampToValueAtTime(gainPeak, now + 0.012);
        gain.gain.exponentialRampToValueAtTime(0.0001, now + duration);
        osc.connect(gain);
        gain.connect(ctx.destination);
        osc.start(now);
        osc.stop(now + duration + 0.02);
    } catch { /* ignore audio errors */ }
}

export function haptic(ms = 14) {
    if (isMuted()) return;
    try {
        if (typeof navigator !== 'undefined' && typeof navigator.vibrate === 'function') {
            navigator.vibrate(ms);
        }
    } catch { /* ignore */ }
}

export function playDiceRoll() {
    tone(190, 0.055, 'square', 0.035, 0.0, 120);
    tone(240, 0.055, 'square', 0.035, 0.06, 150);
    tone(290, 0.075, 'triangle', 0.045, 0.13, 180);
    haptic(12);
}

export function playBuild() {
    tone(165, 0.09, 'triangle', 0.11, 0.0, 92);
    tone(330, 0.08, 'sine', 0.05, 0.03, 220);
    haptic(16);
}

export function playResourceGain() {
    tone(523.25, 0.12, 'sine', 0.06, 0.0);
    tone(659.25, 0.14, 'sine', 0.055, 0.065);
}

export function playYourTurn() {
    tone(440, 0.14, 'triangle', 0.075, 0.0);
    tone(554.37, 0.14, 'triangle', 0.07, 0.08);
    tone(659.25, 0.22, 'triangle', 0.07, 0.16);
    haptic(20);
}

export function playTradePing() {
    tone(660, 0.1, 'sine', 0.06, 0.0);
    tone(880, 0.14, 'sine', 0.055, 0.08);
}

export function playChatPing() {
    tone(740, 0.07, 'sine', 0.04, 0.0, 620);
}

export function playVictory() {
    tone(523.25, 0.18, 'triangle', 0.085, 0.0);
    tone(659.25, 0.18, 'triangle', 0.085, 0.11);
    tone(783.99, 0.22, 'triangle', 0.085, 0.22);
    tone(1046.5, 0.48, 'triangle', 0.095, 0.34);
    tone(1318.5, 0.52, 'sine', 0.045, 0.38);
    tone(523.25, 0.46, 'sine', 0.04, 0.34);
    haptic([25, 40, 35, 30, 50]);
}

export function playDefeat() {
    tone(329.63, 0.2, 'triangle', 0.065, 0.0);
    tone(293.66, 0.2, 'triangle', 0.06, 0.16);
    tone(261.63, 0.38, 'triangle', 0.055, 0.32);
    haptic(18);
}
