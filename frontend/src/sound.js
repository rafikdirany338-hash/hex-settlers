const MUTE_KEY = 'hexsettlers_muted';

let audioCtx = null;
let mutedCache = null;
let noiseBufferCache = null;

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

function getNoiseBuffer(ctx) {
    if (noiseBufferCache && noiseBufferCache.sampleRate === ctx.sampleRate) {
        return noiseBufferCache;
    }
    const length = Math.floor(ctx.sampleRate * 0.5);
    const buffer = ctx.createBuffer(1, length, ctx.sampleRate);
    const data = buffer.getChannelData(0);
    for (let i = 0; i < length; i++) {
        data[i] = Math.random() * 2 - 1;
    }
    noiseBufferCache = buffer;
    return buffer;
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

function filteredTone(freq, duration = 0.2, type = 'sawtooth', gainPeak = 0.06, delay = 0, cutoff = 1200, freqEnd = null) {
    if (isMuted()) return;
    const ctx = getCtx();
    if (!ctx) return;
    try {
        const now = ctx.currentTime + delay;
        const osc = ctx.createOscillator();
        const filter = ctx.createBiquadFilter();
        const gain = ctx.createGain();
        osc.type = type;
        osc.frequency.setValueAtTime(freq, now);
        if (freqEnd !== null) {
            osc.frequency.exponentialRampToValueAtTime(Math.max(36, freqEnd), now + duration);
        }
        filter.type = 'lowpass';
        filter.frequency.setValueAtTime(cutoff, now);
        filter.Q.setValueAtTime(1.4, now);

        gain.gain.setValueAtTime(0.0001, now);
        gain.gain.exponentialRampToValueAtTime(gainPeak, now + 0.018);
        gain.gain.exponentialRampToValueAtTime(0.0001, now + duration);

        osc.connect(filter);
        filter.connect(gain);
        gain.connect(ctx.destination);
        osc.start(now);
        osc.stop(now + duration + 0.03);
    } catch { /* ignore audio errors */ }
}

function noiseBurst(duration = 0.06, filterFreq = 1200, q = 2.0, gainPeak = 0.06, delay = 0, filterType = 'bandpass', freqEnd = null) {
    if (isMuted()) return;
    const ctx = getCtx();
    if (!ctx) return;
    try {
        const now = ctx.currentTime + delay;
        const src = ctx.createBufferSource();
        src.buffer = getNoiseBuffer(ctx);

        const filter = ctx.createBiquadFilter();
        filter.type = filterType;
        filter.frequency.setValueAtTime(filterFreq, now);
        if (freqEnd !== null) {
            filter.frequency.exponentialRampToValueAtTime(Math.max(80, freqEnd), now + duration);
        }
        filter.Q.setValueAtTime(q, now);

        const gain = ctx.createGain();
        gain.gain.setValueAtTime(0.0001, now);
        gain.gain.exponentialRampToValueAtTime(gainPeak, now + Math.min(0.008, duration * 0.25));
        gain.gain.exponentialRampToValueAtTime(0.0001, now + duration);

        src.connect(filter);
        filter.connect(gain);
        gain.connect(ctx.destination);
        src.start(now);
        src.stop(now + duration + 0.02);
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

// Crisp woody double-clack for road placement
export function playBuildRoad() {
    noiseBurst(0.042, 950, 3.2, 0.085, 0.0, 'bandpass', 620);
    tone(265, 0.05, 'triangle', 0.085, 0.0, 145);
    noiseBurst(0.048, 1250, 3.4, 0.095, 0.068, 'bandpass', 780);
    tone(320, 0.055, 'triangle', 0.08, 0.068, 175);
    haptic(12);
}

// Warm timber thump + bright chime for settlement placement
export function playBuildSettlement() {
    noiseBurst(0.055, 420, 1.5, 0.07, 0.0, 'lowpass', 180);
    tone(160, 0.12, 'triangle', 0.12, 0.0, 78);
    tone(523.25, 0.16, 'sine', 0.065, 0.055);
    tone(659.25, 0.22, 'triangle', 0.055, 0.105);
    tone(1046.5, 0.18, 'sine', 0.03, 0.115);
    haptic(16);
}

// Deep heavy stone thud + resonant brass chord for city upgrade
export function playBuildCity() {
    noiseBurst(0.085, 260, 1.1, 0.11, 0.0, 'lowpass', 95);
    tone(105, 0.18, 'sine', 0.15, 0.0, 44);
    tone(150, 0.14, 'triangle', 0.09, 0.008, 62);
    filteredTone(220.0, 0.34, 'sawtooth', 0.048, 0.07, 1150);
    filteredTone(277.18, 0.34, 'sawtooth', 0.042, 0.09, 1250);
    filteredTone(329.63, 0.36, 'sawtooth', 0.042, 0.11, 1350);
    tone(440.0, 0.38, 'triangle', 0.05, 0.12);
    haptic([18, 24, 28]);
}

// Low dramatic kettle-drum pulse when 7 is rolled or Bandit moves
export function playBandit() {
    noiseBurst(0.06, 220, 1.2, 0.085, 0.0, 'lowpass', 90);
    tone(122, 0.22, 'sine', 0.14, 0.0, 58);
    tone(183, 0.16, 'triangle', 0.045, 0.0, 92);

    noiseBurst(0.075, 190, 1.2, 0.095, 0.15, 'lowpass', 80);
    tone(98, 0.3, 'sine', 0.15, 0.15, 46);
    filteredTone(138.59, 0.26, 'sawtooth', 0.032, 0.16, 480, 116.54);
    haptic([24, 32, 34]);
}

// Short triumphant brass horn fanfare for Longest Road / Largest Force
export function playAwardHorn() {
    filteredTone(392.0, 0.14, 'sawtooth', 0.05, 0.0, 1450);
    tone(392.0, 0.14, 'triangle', 0.05, 0.0);

    filteredTone(523.25, 0.14, 'sawtooth', 0.052, 0.11, 1650);
    tone(523.25, 0.14, 'triangle', 0.052, 0.11);

    filteredTone(659.25, 0.15, 'sawtooth', 0.055, 0.22, 1850);
    tone(659.25, 0.15, 'triangle', 0.055, 0.22);

    filteredTone(783.99, 0.42, 'sawtooth', 0.06, 0.33, 2100);
    tone(783.99, 0.42, 'triangle', 0.06, 0.33);
    tone(523.25, 0.4, 'sine', 0.042, 0.33);
    haptic([20, 28, 36]);
}

// Crisp card-snap / paper-flip sweep for buying or playing development cards
export function playDevCard() {
    noiseBurst(0.085, 1300, 1.4, 0.075, 0.0, 'bandpass', 3400);
    tone(620, 0.045, 'sine', 0.045, 0.028, 940);
    noiseBurst(0.035, 2600, 2.2, 0.06, 0.052, 'highpass', 1800);
    haptic(10);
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
