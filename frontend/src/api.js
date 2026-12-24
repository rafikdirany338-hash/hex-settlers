import * as signalR from '@microsoft/signalr';

function normalizeBaseUrl(raw) {
    return (raw || '').trim().replace(/\/+$/, '');
}

const API_BASE = normalizeBaseUrl(import.meta.env.VITE_API_URL || import.meta.env.VITE_API_BASE_URL || '');
const HUB_URL = normalizeBaseUrl(import.meta.env.VITE_HUB_URL || '') || `${API_BASE}/hubs/game`;

export async function apiFetch(path, options = {}) {
    const url = /^https?:\/\//i.test(path)
        ? path
        : `${API_BASE}${path.startsWith('/') ? path : `/${path}`}`;
    const headers = { 'Content-Type': 'application/json', ...(options.headers || {}) };

    const res = await fetch(url, { ...options, headers, credentials: 'include' });
    const text = await res.text();
    let data = null;
    if (text) {
        try {
            data = JSON.parse(text);
        } catch {
            data = null;
        }
    }
    if (!res.ok) {
        const fallback = res.status === 401
            ? 'Authentication required.'
            : res.status === 429
                ? 'Too many requests. Please try again shortly.'
                : `HTTP ${res.status}`;
        throw new Error(data?.error || fallback);
    }
    return data;
}

export function createHubConnection() {
    return new signalR.HubConnectionBuilder()
        .withUrl(HUB_URL, { withCredentials: true })
        .withAutomaticReconnect()
        .configureLogging(signalR.LogLevel.Warning)
        .build();
}

export const RESOURCES = ['Lumber', 'Brick', 'Wool', 'Grain', 'Ore'];
export const RES_META = {
    Lumber: {
        short: 'W',
        color: '#2d6a4f',
        light: '#52b788',
        dark: '#1b4332',
        bg: '#e5f2e9',
        label: 'Lumber'
    },
    Brick: {
        short: 'B',
        color: '#b44c27',
        light: '#dd7349',
        dark: '#7c2d12',
        bg: '#fae8e0',
        label: 'Brick'
    },
    Wool: {
        short: 'S',
        color: '#6b9d28',
        light: '#a0cc57',
        dark: '#416314',
        bg: '#eef7df',
        label: 'Wool'
    },
    Grain: {
        short: 'G',
        color: '#c98a12',
        light: '#f0be4a',
        dark: '#855806',
        bg: '#fdf3d6',
        label: 'Grain'
    },
    Ore: {
        short: 'O',
        color: '#516072',
        light: '#8295ab',
        dark: '#2f3a47',
        bg: '#e6ebf0',
        label: 'Ore'
    }
};

export const DEV_META = {
    Knight: { label: 'Knight', desc: 'Move the bandit & steal 1 card. Counts toward Largest Force.', color: '#7c2d12' },
    RoadBuilding: { label: 'Road Crew', desc: 'Place 2 free roads anywhere connected.', color: '#1b4332' },
    YearOfPlenty: { label: 'Harvest Boon', desc: 'Draw any 2 resource cards from the bank.', color: '#855806' },
    Monopoly: { label: 'Guild Claim', desc: 'Collect all cards of 1 resource from every opponent.', color: '#2f3a47' },
    VictoryPoint: { label: 'Civic Honor', desc: '+1 hidden Victory Point toward winning.', color: '#581c87' }
};

export const BUILD_COSTS = {
    road: { Lumber: 1, Brick: 1 },
    settlement: { Lumber: 1, Brick: 1, Wool: 1, Grain: 1 },
    city: { Grain: 2, Ore: 3 },
    dev: { Wool: 1, Grain: 1, Ore: 1 }
};

export function canAfford(hand, cost) {
    if (!hand) return false;
    return Object.entries(cost).every(([res, qty]) => (hand[res] ?? 0) >= qty);
}

export function sumResources(map) {
    return Object.values(map || {}).reduce((a, b) => a + (Number(b) || 0), 0);
}
