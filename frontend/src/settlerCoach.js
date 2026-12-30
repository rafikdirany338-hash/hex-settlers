import { RESOURCES, RES_META, BUILD_COSTS, canAfford, sumResources } from './api.js';

const TERRAIN_TO_RESOURCE = {
    Forest: 'Lumber',
    Hills: 'Brick',
    Pasture: 'Wool',
    Fields: 'Grain',
    Mountains: 'Ore'
};

function pips(token) {
    if (token === 2 || token === 12) return 1;
    if (token === 3 || token === 11) return 2;
    if (token === 4 || token === 10) return 3;
    if (token === 5 || token === 9) return 4;
    if (token === 6 || token === 8) return 5;
    return 0;
}

function resLabel(res) {
    return RES_META[res]?.label || res;
}

function harborLabel(harbor) {
    if (!harbor) return null;
    return harbor === 'Any3To1' ? '3:1 port' : `${resLabel(harbor)} 2:1 port`;
}

function advice({
    title,
    why,
    vertexIds = [],
    edgeIds = [],
    hexId = null,
    recommendedBuild = null
}) {
    return { title, why, vertexIds, edgeIds, hexId, recommendedBuild };
}

function missingForCost(hand, cost) {
    let missing = 0;
    for (const [res, needed] of Object.entries(cost)) {
        const have = hand?.[res] ?? 0;
        if (have < needed) missing += needed - have;
    }
    return missing;
}

function vertexPips(game, v) {
    if (!v) return 0;
    return (v.adjacentHexIds || []).reduce((sum, hid) => sum + pips(game.hexes[hid]?.numberToken || 0), 0);
}

function distanceRuleOk(game, vertexId) {
    const v = game.vertices[vertexId];
    if (!v || v.ownerSeat != null) return false;
    return (v.adjacentVertexIds || []).every((adjId) => game.vertices[adjId]?.ownerSeat == null);
}

function getBoardCityVertexIds(game, seat) {
    return (game.vertices || [])
        .filter((v) => v.ownerSeat === seat && !v.isCity)
        .map((v) => v.id);
}

function getBoardSettlementVertexIds(game, seat) {
    return (game.vertices || [])
        .filter((v) =>
            distanceRuleOk(game, v.id) &&
            (v.adjacentEdgeIds || []).some((eid) => game.edges[eid]?.ownerSeat === seat)
        )
        .map((v) => v.id);
}

function getBoardRoadEdgeIds(game, seat) {
    return (game.edges || [])
        .filter((e) => {
            if (e.ownerSeat != null) return false;
            return [e.vertexA, e.vertexB].some((vid) => {
                const v = game.vertices[vid];
                if (!v) return false;
                if (v.ownerSeat === seat) return true;
                return v.ownerSeat == null && (v.adjacentEdgeIds || []).some((aid) => game.edges[aid]?.ownerSeat === seat);
            });
        })
        .map((e) => e.id);
}

function canTakeGoal(game, me, name, useBoardFallback) {
    const seat = game.mySeat;
    if (name === 'City') {
        const cities = (game.validCityVertexIds?.length > 0 || !useBoardFallback)
            ? (game.validCityVertexIds || [])
            : getBoardCityVertexIds(game, seat);
        return (me.remainingCities ?? 0) > 0 && cities.length > 0;
    }
    if (name === 'Settlement') {
        const settles = (game.validVertexIds?.length > 0 || !useBoardFallback)
            ? (game.validVertexIds || [])
            : getBoardSettlementVertexIds(game, seat);
        return (me.remainingSettlements ?? 0) > 0 && settles.length > 0;
    }
    if (name === 'DevCard') {
        return (game.devDeckCount ?? 0) > 0;
    }
    if (name === 'Road') {
        const roads = (game.validEdgeIds?.length > 0 || !useBoardFallback)
            ? (game.validEdgeIds || [])
            : getBoardRoadEdgeIds(game, seat);
        return (me.remainingRoads ?? 0) > 0 && roads.length > 0;
    }
    return false;
}

function getLegalGoals(game, me, hand, useBoardFallback = false) {
    const seat = game.mySeat;
    const myVp = me.publicVp ?? 0;
    const myLongest = me.longestRoadLength ?? 0;
    const others = (game.players || []).filter((p) => p.seat !== seat);
    const bestOtherLongest = others.reduce((m, p) => Math.max(m, p.longestRoadLength ?? 0), 0);
    const chasingLongestRoad = game.longestRoadSeat !== seat &&
        myLongest + 2 >= Math.max(5, bestOtherLongest + 1) &&
        (me.remainingRoads ?? 0) >= 1;

    const goals = [];
    const add = (name, cost, baseValue) => {
        if (!canTakeGoal(game, me, name, useBoardFallback)) return;
        const missing = missingForCost(hand, cost);
        let score = baseValue - missing * 2.4;
        if (myVp >= 8 && (name === 'City' || name === 'Settlement')) score += 4.5;
        if (name === 'Road' && chasingLongestRoad) score += 3.2;
        if (name === 'City') {
            const cities = (game.validCityVertexIds?.length > 0 || !useBoardFallback)
                ? (game.validCityVertexIds || [])
                : getBoardCityVertexIds(game, seat);
            const bestCityPips = cities.reduce((m, vid) => Math.max(m, vertexPips(game, game.vertices[vid])), 0);
            score += bestCityPips * 0.12;
        }
        if (name === 'DevCard' && game.largestArmySeat !== seat && (me.playedKnights ?? 0) >= 1) {
            score += 1.4;
        }
        goals.push({ name, cost, missing, priorityScore: score });
    };

    add('City', BUILD_COSTS.city, 9.5);
    add('Settlement', BUILD_COSTS.settlement, 8.8);
    add('DevCard', BUILD_COSTS.dev, 6.0);
    add('Road', BUILD_COSTS.road, 4.4);
    return goals;
}

function pickBuildGoal(game, me, hand, useBoardFallback = false) {
    const goals = getLegalGoals(game, me, hand, useBoardFallback);
    if (goals.length === 0) return null;
    goals.sort((a, b) => (b.priorityScore - a.priorityScore) || (a.missing - b.missing));
    return goals[0];
}

function goalDisplayName(name) {
    return name === 'DevCard' ? 'Dev Card' : name;
}

function getKnightUrgency(game, me) {
    const seat = game.mySeat;
    const rHex = game.hexes[game.robberHexId];
    const rPips = rHex ? pips(rHex.numberToken || 0) : 0;
    const blockingMe = Boolean(
        rHex && (rHex.vertexIds || []).some((vid) => game.vertices[vid]?.ownerSeat === seat)
    );
    const others = (game.players || []).filter((p) => p.seat !== seat);
    const maxOtherKnights = others.reduce((m, p) => Math.max(m, p.playedKnights ?? 0), 0);
    const claimsLargestArmy = game.largestArmySeat !== seat &&
        (me.playedKnights ?? 0) + 1 >= Math.max(3, maxOtherKnights + 1);
    const unblocksGoodHex = blockingMe && rPips >= 2;
    return { rHex, rPips, unblocksGoodHex, claimsLargestArmy };
}

function scoreExpansionEdge(game, eid) {
    const e = game.edges[eid];
    if (!e) return { eid, score: 0, spotPips: 0, harbor: null, immediate: false };

    let bestScore = -1;
    let bestPips = 0;
    let bestHarbor = null;
    let bestImmediate = false;

    for (const vId of [e.vertexA, e.vertexB]) {
        const v = game.vertices[vId];
        if (!v) continue;
        if (distanceRuleOk(game, vId)) {
            const p = vertexPips(game, v);
            const score = p + 5 + (v.harbor ? 2.5 : 0);
            if (score > bestScore) {
                bestScore = score;
                bestPips = p;
                bestHarbor = v.harbor || null;
                bestImmediate = true;
            }
        } else {
            for (const av of v.adjacentVertexIds || []) {
                if (!distanceRuleOk(game, av)) continue;
                const avObj = game.vertices[av];
                const p = vertexPips(game, avObj);
                const score = p + (avObj.harbor ? 1.8 : 0);
                if (score > bestScore) {
                    bestScore = score;
                    bestPips = p;
                    bestHarbor = avObj.harbor || null;
                    bestImmediate = false;
                }
            }
        }
    }

    return {
        eid,
        score: Math.max(0, bestScore),
        spotPips: bestPips,
        harbor: bestHarbor,
        immediate: bestImmediate
    };
}

function pickBestExpansionEdge(game, edgeIds) {
    if (!edgeIds || edgeIds.length === 0) return null;
    const scored = edgeIds.map((eid) => scoreExpansionEdge(game, eid));
    scored.sort((a, b) => (b.score - a.score) || (a.eid - b.eid));
    return scored[0];
}

function scoreSetupVertex(game, vid, alreadyHaveRes) {
    const v = game.vertices[vid];
    if (!v) return { vid, score: -1, pipSum: 0, resList: [], newResList: [], harbor: null };

    let pipSum = 0;
    const resSet = new Set();
    const numbers = new Set();

    for (const hId of v.adjacentHexIds || []) {
        const h = game.hexes[hId];
        if (!h) continue;
        pipSum += pips(h.numberToken || 0);
        if ((h.numberToken || 0) > 0) numbers.add(h.numberToken);
        const r = TERRAIN_TO_RESOURCE[h.terrain];
        if (r) resSet.add(r);
    }

    const resList = Array.from(resSet);
    const newResList = resList.filter((r) => !alreadyHaveRes.has(r));

    let score = pipSum;
    score += resSet.size * 1.6;
    score += newResList.length * 2.2;
    score += numbers.size * 0.65;
    if (v.harbor) score += 1.4;
    if (resSet.has('Grain') && resSet.has('Ore')) score += 1.8;
    if (resSet.has('Brick') && resSet.has('Lumber')) score += 1.4;
    if ((v.adjacentHexIds || []).length === 3) score += 0.6;

    return {
        vid,
        score,
        pipSum,
        resList,
        newResList,
        harbor: v.harbor || null,
        hasCityPair: resSet.has('Grain') && resSet.has('Ore'),
        hasRoadPair: resSet.has('Brick') && resSet.has('Lumber')
    };
}

function adviseSetupSettlement(game) {
    const candidates = game.validVertexIds || [];
    if (candidates.length === 0) return null;

    const alreadyHaveRes = new Set();
    for (const v of game.vertices || []) {
        if (v.ownerSeat !== game.mySeat) continue;
        for (const hId of v.adjacentHexIds || []) {
            const r = TERRAIN_TO_RESOURCE[game.hexes[hId]?.terrain];
            if (r) alreadyHaveRes.add(r);
        }
    }

    const scored = candidates.map((vid) => scoreSetupVertex(game, vid, alreadyHaveRes));
    scored.sort((a, b) => (b.score - a.score) || (a.vid - b.vid));
    const top = scored.slice(0, 3);
    const best = top[0];

    const resText = best.resList.map(resLabel).join(', ') || 'Coastal';
    const extras = [];
    if (alreadyHaveRes.size > 0 && best.newResList.length > 0) {
        extras.push(`adds ${best.newResList.map(resLabel).join(' & ')}`);
    }
    if (best.harbor) {
        extras.push(`with a ${harborLabel(best.harbor)}`);
    } else if (best.hasCityPair) {
        extras.push('strong City synergy');
    } else if (best.hasRoadPair) {
        extras.push('strong Road synergy');
    }

    const extraText = extras.length > 0 ? ` (${extras.join(', ')})` : '';
    return advice({
        title: 'Place your settlement',
        why: `Top spot gives ${best.pipSum} pips across ${resText}${extraText}.`,
        vertexIds: top.map((t) => t.vid),
        recommendedBuild: 'settlement'
    });
}

function adviseSetupRoad(game) {
    const edges = game.validEdgeIds || [];
    if (edges.length === 0) return null;

    const newSettle = (game.vertices || []).find((v) =>
        v.ownerSeat === game.mySeat &&
        !(v.adjacentEdgeIds || []).some((eid) => game.edges[eid]?.ownerSeat === game.mySeat)
    );

    const scored = edges.map((eid) => {
        const e = game.edges[eid];
        if (!e) return { eid, score: -1, bestPips: 0, bestHarbor: null };
        const originId = newSettle
            ? newSettle.id
            : (game.vertices[e.vertexA]?.ownerSeat === game.mySeat ? e.vertexA : e.vertexB);
        const otherVId = e.vertexA === originId ? e.vertexB : e.vertexA;
        const otherV = game.vertices[otherVId];

        let bestScore = 0;
        let bestPips = 0;
        let bestHarbor = null;
        for (const av of otherV?.adjacentVertexIds || []) {
            if (!distanceRuleOk(game, av)) continue;
            const v = game.vertices[av];
            const p = vertexPips(game, v);
            const val = p + (v?.harbor ? 2.2 : 0);
            if (val > bestScore) {
                bestScore = val;
                bestPips = p;
                bestHarbor = v?.harbor || null;
            }
        }
        return { eid, score: bestScore, bestPips, bestHarbor };
    });

    scored.sort((a, b) => (b.score - a.score) || (a.eid - b.eid));
    const best = scored[0];
    const portSuffix = best.bestHarbor ? ` and a ${harborLabel(best.bestHarbor)}` : '';
    const why = best.bestPips > 0 || best.bestHarbor
        ? `Points toward a ${best.bestPips}-pip open spot${portSuffix}.`
        : 'Extends outward toward open building space.';

    return advice({
        title: 'Place your road',
        why,
        edgeIds: [best.eid],
        recommendedBuild: 'road'
    });
}

function adviseRollDice(game, me) {
    const knightReady = !game.playedDevCardThisTurn &&
        (me.devCards || []).some((d) => d.type === 'Knight' && d.boughtOnTurn < game.turnNumber);

    if (knightReady) {
        const { rHex, unblocksGoodHex, claimsLargestArmy } = getKnightUrgency(game, me);
        if (unblocksGoodHex || claimsLargestArmy) {
            const reasons = [];
            if (claimsLargestArmy) reasons.push('claims Largest Force (+2 VP)');
            if (unblocksGoodHex && rHex) {
                const res = TERRAIN_TO_RESOURCE[rHex.terrain];
                const tile = rHex.numberToken > 0
                    ? `${rHex.numberToken} ${res ? resLabel(res) : rHex.terrain}`
                    : rHex.terrain;
                reasons.push(`unblocks your ${tile} tile`);
            }
            return advice({
                title: 'Play Knight first',
                why: `Playing Knight before rolling ${reasons.join(' and ')}.`
            });
        }
    }

    return advice({
        title: 'Roll the dice',
        why: 'Collect production from matching tiles before taking actions.'
    });
}

function adviseDiscard(game, me) {
    const hand = me.hand || {};
    const total = me.resourceCount ?? sumResources(hand);
    const need = Math.floor(total / 2);
    if (need <= 0) return null;

    const goal = pickBuildGoal(game, me, hand, true);
    const temp = {};
    const dropped = {};
    for (const r of RESOURCES) {
        temp[r] = hand[r] ?? 0;
        dropped[r] = 0;
    }

    for (let i = 0; i < need; i++) {
        let bestRes = null;
        let bestScore = -Infinity;
        for (const r of RESOURCES) {
            if (temp[r] <= 0) continue;
            const neededForGoal = goal?.cost?.[r] ?? 0;
            const surplus = temp[r] - neededForGoal;
            const bonus = (r === 'Ore' || r === 'Grain') ? -0.5 : 0.25;
            const score = surplus * 2.0 + temp[r] * 0.25 + bonus;
            if (score > bestScore) {
                bestScore = score;
                bestRes = r;
            }
        }
        if (!bestRes) break;
        temp[bestRes] -= 1;
        dropped[bestRes] += 1;
    }

    const parts = RESOURCES
        .filter((r) => dropped[r] > 0)
        .map((r) => `${dropped[r]} ${resLabel(r)}`);

    const title = parts.length > 0 ? `Discard ${parts.join(', ')}` : `Discard ${need} cards`;
    let why = 'Drops surplus cards while keeping Ore and Grain for upgrades.';
    if (goal?.name === 'City') {
        why = 'Protects your Grain & Ore for a City.';
    } else if (goal?.name === 'Settlement') {
        why = 'Protects your Settlement cards and keeps high-value Grain & Ore.';
    } else if (goal?.name === 'DevCard') {
        why = 'Keeps Wool, Grain & Ore ready for a Dev Card.';
    } else if (goal?.name === 'Road') {
        why = 'Keeps Lumber & Brick for your next Road while preserving Ore & Grain.';
    }

    return advice({ title, why });
}

function adviseMoveRobber(game) {
    const validIds = game.validRobberHexIds || [];
    if (validIds.length === 0) return null;

    const scored = validIds.map((hid) => {
        const h = game.hexes[hid];
        if (!h) return { hid, score: -Infinity, hex: null, victim: null, ownPips: 0 };
        const hPips = pips(h.numberToken || 0);
        let score = 0;
        let ownPips = 0;
        let hasVictimWithCards = false;
        let bestVictim = null;

        for (const vid of h.vertexIds || []) {
            const v = game.vertices[vid];
            if (!v || v.ownerSeat == null || v.ownerSeat < 0 || v.ownerSeat >= 4) continue;
            const weight = v.isCity ? 2.0 : 1.0;
            if (v.ownerSeat === game.mySeat) {
                const penalty = hPips * weight * 3.5;
                score -= penalty;
                ownPips += hPips * weight;
            } else {
                const opp = (game.players || []).find((p) => p.seat === v.ownerSeat);
                const vp = opp?.publicVp ?? 0;
                if ((opp?.resourceCount ?? 0) > 0) hasVictimWithCards = true;
                score += hPips * weight * (1.2 + vp * 0.3);
                if (opp && (!bestVictim || vp > (bestVictim.publicVp ?? 0) ||
                    (vp === (bestVictim.publicVp ?? 0) && (opp.resourceCount ?? 0) > (bestVictim.resourceCount ?? 0)))) {
                    bestVictim = opp;
                }
            }
        }
        if (hasVictimWithCards) score += 1.5;

        return { hid, score, hex: h, victim: bestVictim, ownPips };
    });

    scored.sort((a, b) => (b.score - a.score) || (a.hid - b.hid));
    const best = scored[0];
    if (!best.hex) return null;

    const res = TERRAIN_TO_RESOURCE[best.hex.terrain];
    const hexDesc = best.hex.numberToken > 0
        ? `${best.hex.numberToken} ${res ? resLabel(res) : best.hex.terrain}`
        : best.hex.terrain;

    let why;
    if (best.victim) {
        const vp = best.victim.publicVp ?? 0;
        const cardNote = (best.victim.resourceCount ?? 0) > 0 ? ' with cards to steal' : '';
        why = `Blocks ${best.victim.name} (${vp} VP) on the ${hexDesc}${cardNote}.`;
    } else if (best.hex.terrain === 'Desert') {
        why = 'Parks the bandit safely on the Desert to avoid blocking your own tiles.';
    } else {
        why = `Places the bandit on the ${hexDesc} with minimal impact on your production.`;
    }

    return advice({
        title: 'Move Bandit',
        why,
        hexId: best.hid
    });
}

function adviseSteal(game) {
    const seats = game.stealCandidateSeats || [];
    if (seats.length === 0) return null;

    const ranked = seats
        .map((st) => (game.players || []).find((p) => p.seat === st))
        .filter(Boolean)
        .sort((a, b) =>
            ((b.publicVp ?? 0) * 15 + (b.resourceCount ?? 0)) -
            ((a.publicVp ?? 0) * 15 + (a.resourceCount ?? 0))
        );

    const target = ranked[0];
    if (!target) return null;
    const cards = target.resourceCount ?? 0;
    return advice({
        title: `Steal from ${target.name}`,
        why: `Highest priority rival at ${target.publicVp ?? 0} VP with ${cards} card${cards === 1 ? '' : 's'} in hand.`
    });
}

function adviseRoadBuilding(game) {
    const edges = game.validEdgeIds || [];
    if (edges.length === 0) return null;
    const best = pickBestExpansionEdge(game, edges);
    if (!best) return null;

    const left = game.freeRoadsRemaining ?? 1;
    const portSuffix = best.harbor ? ` and a ${harborLabel(best.harbor)}` : '';
    const why = best.immediate
        ? `Reaches an open ${best.spotPips}-pip settlement spot${portSuffix}.`
        : (best.spotPips > 0 || best.harbor
            ? `Advances toward a ${best.spotPips}-pip open spot${portSuffix}.`
            : 'Extends your road network for expansion and Longest Road.');

    return advice({
        title: `Place free road (${left} left)`,
        why,
        edgeIds: [best.eid],
        recommendedBuild: 'road'
    });
}

function pickYearOfPlentyPair(game, hand, goal) {
    const bank = game.bank || {};
    if (sumResources(bank) <= 0) return null;

    const wanted = [];
    if (goal) {
        for (const [res, req] of Object.entries(goal.cost)) {
            const need = req - (hand[res] ?? 0);
            for (let i = 0; i < need && wanted.length < 2; i++) wanted.push(res);
        }
    }

    const available = RESOURCES
        .filter((r) => (bank[r] ?? 0) > 0)
        .sort((a, b) => {
            const prefA = (a === 'Ore' || a === 'Grain') ? 0 : 1;
            const prefB = (b === 'Ore' || b === 'Grain') ? 0 : 1;
            return (prefA - prefB) || ((hand[a] ?? 0) - (hand[b] ?? 0));
        });
    if (available.length === 0) return null;

    const r1 = wanted.length > 0 && (bank[wanted[0]] ?? 0) > 0 ? wanted[0] : available[0];
    let r2 = null;
    if (wanted.length > 1) {
        const cand = wanted[1];
        if (cand === r1 ? (bank[cand] ?? 0) >= 2 : (bank[cand] ?? 0) >= 1) {
            r2 = cand;
        }
    }
    if (!r2) {
        const r2Cands = RESOURCES
            .filter((r) => (r === r1 ? (bank[r] ?? 0) >= 2 : (bank[r] ?? 0) >= 1))
            .sort((a, b) => {
                const prefA = (a === 'Ore' || a === 'Grain') ? 0 : 1;
                const prefB = (b === 'Ore' || b === 'Grain') ? 0 : 1;
                return (prefA - prefB) || ((hand[a] ?? 0) - (hand[b] ?? 0));
            });
        r2 = r2Cands.length > 0 ? r2Cands[0] : r1;
    }

    const gotWanted = (wanted.length > 0 && r1 === wanted[0]) || (wanted.length > 1 && r2 === wanted[1]);
    return { r1, r2, wantedCount: wanted.length, gotWanted };
}

function pickMonopolyCandidate(game, hand, goal) {
    const oppCards = (game.players || [])
        .filter((p) => p.seat !== game.mySeat)
        .reduce((sum, p) => sum + (p.resourceCount ?? 0), 0);

    const ranked = RESOURCES.map((r) => {
        const goalNeed = goal?.cost?.[r] != null ? Math.max(0, goal.cost[r] - (hand[r] ?? 0)) : 0;
        let oppProd = 0;
        for (const v of game.vertices || []) {
            if (v.ownerSeat == null || v.ownerSeat === game.mySeat) continue;
            const mult = v.isCity ? 2 : 1;
            for (const hid of v.adjacentHexIds || []) {
                const h = game.hexes[hid];
                if (h && TERRAIN_TO_RESOURCE[h.terrain] === r) {
                    oppProd += pips(h.numberToken || 0) * mult;
                }
            }
        }
        return { res: r, goalNeed, oppProd, score: goalNeed * 6 + oppProd };
    }).sort((a, b) => b.score - a.score);

    const best = ranked[0];
    if (!best || oppCards === 0) return null;
    if (best.oppProd >= 4 || (best.goalNeed > 0 && best.oppProd >= 2)) {
        return best;
    }
    return null;
}

function hasSurplusFor(hand, cost) {
    return RESOURCES.some((r) => (hand[r] ?? 0) > (cost[r] ?? 0));
}

function adviseMainTurn(game, me) {
    const hand = me.hand || {};
    const handTotal = me.resourceCount ?? sumResources(hand);
    const goal = pickBuildGoal(game, me, hand, false);

    // 1. Playable Dev Cards
    if (!game.playedDevCardThisTurn) {
        const playable = (me.devCards || [])
            .filter((d) => d.boughtOnTurn < game.turnNumber && d.type !== 'VictoryPoint');

        const yop = playable.find((d) => d.type === 'YearOfPlenty');
        if (yop && goal && goal.missing > 0) {
            const pair = pickYearOfPlentyPair(game, hand, goal);
            if (pair && pair.gotWanted) {
                const pairText = pair.r1 === pair.r2
                    ? `2 ${resLabel(pair.r1)}`
                    : `${resLabel(pair.r1)} & ${resLabel(pair.r2)}`;
                const simHand = {
                    ...hand,
                    [pair.r1]: (hand[pair.r1] ?? 0) + 1,
                    [pair.r2]: (hand[pair.r2] ?? 0) + 1
                };
                const completes = missingForCost(simHand, goal.cost) === 0;
                return advice({
                    title: 'Play Harvest Boon',
                    why: completes
                        ? `Take ${pairText} from the bank to afford a ${goalDisplayName(goal.name)} immediately.`
                        : `Take ${pairText} from the bank to move closer to a ${goalDisplayName(goal.name)}.`
                });
            }
        }

        const mono = playable.find((d) => d.type === 'Monopoly');
        if (mono) {
            const pick = pickMonopolyCandidate(game, hand, goal);
            if (pick) {
                const needText = pick.goalNeed > 0 && goal
                    ? ` for your ${goalDisplayName(goal.name)}`
                    : '';
                return advice({
                    title: `Play Guild Claim (${resLabel(pick.res)})`,
                    why: `Opponents have ${pick.oppProd} pips of ${resLabel(pick.res)} production${needText}.`
                });
            }
        }

        const rb = playable.find((d) => d.type === 'RoadBuilding');
        const validEdges = game.validEdgeIds || [];
        if (rb && validEdges.length > 0) {
            const bestEdge = pickBestExpansionEdge(game, validEdges);
            const portSuffix = bestEdge?.harbor ? ` and a ${harborLabel(bestEdge.harbor)}` : '';
            return advice({
                title: 'Play Road Crew',
                why: bestEdge && (bestEdge.spotPips > 0 || bestEdge.harbor)
                    ? `Places 2 free roads toward a ${bestEdge.spotPips}-pip spot${portSuffix}.`
                    : 'Places 2 free roads without spending Lumber or Brick.',
                edgeIds: bestEdge ? [bestEdge.eid] : []
            });
        }

        const knight = playable.find((d) => d.type === 'Knight');
        if (knight) {
            const { rHex, unblocksGoodHex, claimsLargestArmy } = getKnightUrgency(game, me);
            if (unblocksGoodHex || claimsLargestArmy) {
                const reasons = [];
                if (claimsLargestArmy) reasons.push('claims Largest Force (+2 VP)');
                if (unblocksGoodHex && rHex) {
                    const res = TERRAIN_TO_RESOURCE[rHex.terrain];
                    const tile = rHex.numberToken > 0
                        ? `${rHex.numberToken} ${res ? resLabel(res) : rHex.terrain}`
                        : rHex.terrain;
                    reasons.push(`unblocks your ${tile} tile`);
                }
                return advice({
                    title: 'Play Knight',
                    why: `Moves the bandit and ${reasons.join(' and ')}.`
                });
            }
        }
    }

    // 2. Build City
    const validCities = game.validCityVertexIds || [];
    if (canAfford(hand, BUILD_COSTS.city) && validCities.length > 0) {
        const bestCity = validCities
            .map((vid) => ({ vid, p: vertexPips(game, game.vertices[vid]) }))
            .sort((a, b) => (b.p - a.p) || (a.vid - b.vid))[0];
        return advice({
            title: 'Build a City',
            why: `Upgrades your ${bestCity.p}-pip settlement to double its payouts and add +1 VP.`,
            vertexIds: [bestCity.vid],
            recommendedBuild: 'city'
        });
    }

    // 3. Build Settlement
    const validSettles = game.validVertexIds || [];
    if (canAfford(hand, BUILD_COSTS.settlement) && validSettles.length > 0) {
        const bestSettle = validSettles
            .map((vid) => {
                const v = game.vertices[vid];
                const p = vertexPips(game, v);
                return { vid, p, harbor: v?.harbor || null, score: p + (v?.harbor ? 1.5 : 0) };
            })
            .sort((a, b) => (b.score - a.score) || (a.vid - b.vid))[0];
        const portSuffix = bestSettle.harbor ? ` with a ${harborLabel(bestSettle.harbor)}` : '';
        return advice({
            title: 'Build a Settlement',
            why: `Claims a ${bestSettle.p}-pip corner${portSuffix} for +1 VP and more production.`,
            vertexIds: [bestSettle.vid],
            recommendedBuild: 'settlement'
        });
    }

    // 4. Buy Dev Card (skip if 1 card from an immediate City/Settlement with surplus)
    const oneAwayCity = validCities.length > 0 &&
        missingForCost(hand, BUILD_COSTS.city) === 1 &&
        hasSurplusFor(hand, BUILD_COSTS.city);
    const oneAwaySettle = validSettles.length > 0 &&
        missingForCost(hand, BUILD_COSTS.settlement) === 1 &&
        hasSurplusFor(hand, BUILD_COSTS.settlement);
    if (canAfford(hand, BUILD_COSTS.dev) && (game.devDeckCount ?? 0) > 0 && !oneAwayCity && !oneAwaySettle) {
        const knightNote = game.largestArmySeat !== game.mySeat && (me.playedKnights ?? 0) >= 1
            ? ' and builds toward Largest Force (+2 VP)'
            : '';
        return advice({
            title: 'Buy a Dev Card',
            why: `Adds hidden VP or tempo power${knightNote}.`,
            recommendedBuild: 'dev'
        });
    }

    // 5. Build Road
    const validRoads = game.validEdgeIds || [];
    const almostSettling = validSettles.length > 0 &&
        missingForCost(hand, BUILD_COSTS.settlement) === 1 &&
        handTotal <= 6;
    if (canAfford(hand, BUILD_COSTS.road) && validRoads.length > 0 &&
        !almostSettling && (handTotal > 3 || validSettles.length === 0)) {
        const bestRoad = pickBestExpansionEdge(game, validRoads);
        const portSuffix = bestRoad.harbor ? ` and a ${harborLabel(bestRoad.harbor)}` : '';
        const why = bestRoad.immediate
            ? `Opens a ${bestRoad.spotPips}-pip settlement spot${portSuffix}.`
            : (bestRoad.spotPips > 0 || bestRoad.harbor
                ? `Builds toward a ${bestRoad.spotPips}-pip open spot${portSuffix}.`
                : 'Expands your network toward Longest Road (+2 VP).');
        return advice({
            title: 'Build a Road',
            why,
            edgeIds: [bestRoad.eid],
            recommendedBuild: 'road'
        });
    }

    // 6. Goal-driven Maritime / Port Trade
    if (goal && goal.missing > 0) {
        const rates = me.bestPortRates || {};
        const bank = game.bank || {};
        for (const give of RESOURCES) {
            const rate = rates[give] ?? 4;
            const reserve = goal.cost[give] ?? 0;
            if ((hand[give] ?? 0) - rate < reserve) continue;

            for (const recv of RESOURCES) {
                if (recv === give || (bank[recv] ?? 0) <= 0) continue;
                const needForRecv = goal.cost[recv] ?? 0;
                if ((hand[recv] ?? 0) >= needForRecv) continue;

                const simHand = { ...hand, [give]: (hand[give] ?? 0) - rate, [recv]: (hand[recv] ?? 0) + 1 };
                const afterMissing = missingForCost(simHand, goal.cost);
                const afterTotal = sumResources(simHand);

                if (afterMissing < goal.missing && afterTotal < handTotal) {
                    const gName = resLabel(give);
                    const rName = resLabel(recv);
                    const goalText = goalDisplayName(goal.name);
                    return advice({
                        title: `Swap ${rate} ${gName} → 1 ${rName} (Bank)`,
                        why: afterMissing === 0
                            ? `Lets you build your ${goalText} this turn while trimming hand size.`
                            : `Cuts what you're missing for a ${goalText} without spending core cards.`
                    });
                }
            }
        }
    }

    // 7. Fair 1:1 Player Trade Offer
    const oppHasCards = (game.players || []).some((p) => p.seat !== game.mySeat && (p.resourceCount ?? 0) > 0);
    if (goal && (goal.missing === 1 || goal.missing === 2) && oppHasCards) {
        let giveRes = null;
        let wantRes = null;
        for (const r of RESOURCES) {
            const reserve = goal.cost[r] ?? 0;
            if (!wantRes && (hand[r] ?? 0) < reserve) wantRes = r;
            if (!giveRes && (hand[r] ?? 0) > reserve) giveRes = r;
        }
        if (giveRes && wantRes && giveRes !== wantRes) {
            return advice({
                title: `Offer 1 ${resLabel(giveRes)} for 1 ${resLabel(wantRes)}`,
                why: `Trades a surplus card to move closer to a ${goalDisplayName(goal.name)}.`
            });
        }
    }

    // 8. 8+ Cards Robber Risk Warning
    if (handTotal >= 8) {
        return advice({
            title: 'Trade or build down to 7 cards',
            why: `You're holding ${handTotal} cards — a 7 will force you to discard ${Math.floor(handTotal / 2)}.`
        });
    }

    // 9. Default
    return advice({
        title: 'End your turn',
        why: 'Save your resources for your next City or Settlement.'
    });
}

export function computeCoachAdvice(game, me) {
    if (!game || !me || game.phase === 'GameOver') return null;

    const isMyTurn = game.currentSeat === game.mySeat;
    const needsOrderRoll = game.phase === 'SetupRollOrder' &&
        !(game.orderRolls || []).some((r) => r.seat === game.mySeat);
    const needsDiscard = game.phase === 'Discard' &&
        (game.pendingDiscardSeats || []).includes(game.mySeat);

    if (!isMyTurn && !needsOrderRoll && !needsDiscard) return null;

    if (needsOrderRoll) {
        return advice({
            title: 'Roll for turn order',
            why: 'Highest roll picks first and claims the strongest starting tiles.'
        });
    }
    if (needsDiscard) {
        return adviseDiscard(game, me);
    }

    switch (game.phase) {
        case 'SetupSettlement': return adviseSetupSettlement(game);
        case 'SetupRoad': return adviseSetupRoad(game);
        case 'RollDice': return adviseRollDice(game, me);
        case 'MoveRobber': return adviseMoveRobber(game);
        case 'Steal': return adviseSteal(game);
        case 'RoadBuilding': return adviseRoadBuilding(game);
        case 'MainTurn': return adviseMainTurn(game, me);
        default: return null;
    }
}
