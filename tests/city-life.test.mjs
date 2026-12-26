import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

const html = readFileSync(new URL('../index.html', import.meta.url), 'utf8');

function extractFn(regex, name) {
  const match = html.match(regex);
  assert.ok(match, `game source must define ${name}`);
  return new Function(`${match[0]}; return ${name};`)();
}

const npcBehaviorProfile = extractFn(/function npcBehaviorProfile\(index\)\{[^\n]+\}/, 'npcBehaviorProfile');
const npcWalkPace = extractFn(/function npcWalkPace\(profile,basePace,raining,startled\)\{[^\n]+\}/, 'npcWalkPace');
const buildResidentGroupPositions = extractFn(/function buildResidentGroupPositions\(centerX,centerZ,count=3\)\{[^\n]+\}/, 'buildResidentGroupPositions');
const busStopPassengerOffset = extractFn(/function busStopPassengerOffset\(stop,slot=0\)\{[^\n]+\}/, 'busStopPassengerOffset');
const busStopInteractionState = extractFn(/function busStopInteractionState\(busPos,stop,hasWaiting,stopCooldown=0\)\{[^\n]+\}/, 'busStopInteractionState');
const npcHornReaction = extractFn(/function npcHornReaction\(npcPos,hornPos,hornDirX=0,hornDirZ=1,radius=18\)\{[^\n]+\}/, 'npcHornReaction');

const cityEventsMatch = html.match(/const CITY_EVENT_TYPES=\[[\s\S]*?\];\nfunction selectCityEvent\(roll,roadsList,busStopsList,lastType='',roadAxis=null\)\{[^\n]+\}/);
assert.ok(cityEventsMatch, 'game source must define CITY_EVENT_TYPES and selectCityEvent');
const { CITY_EVENT_TYPES, selectCityEvent } = new Function(
  `${cityEventsMatch[0]}; return { CITY_EVENT_TYPES, selectCityEvent };`
)();

test('NPC behavior profiles provide distinct strolling, hurrying and window-shopping styles', () => {
  const stroll = npcBehaviorProfile(0);
  const hurry = npcBehaviorProfile(1);
  const windowShopper = npcBehaviorProfile(2);

  assert.equal(stroll.id, 'stroll');
  assert.equal(hurry.id, 'hurry');
  assert.equal(windowShopper.id, 'window');
  assert.ok(hurry.paceMult > stroll.paceMult);
  assert.ok(windowShopper.pauseMult > stroll.pauseMult);
  assert.equal(npcBehaviorProfile(-4).id, 'hurry');
});

test('NPC walking pace adapts to behavior profile, rain and being startled', () => {
  const stroll = npcBehaviorProfile(0);
  const hurry = npcBehaviorProfile(1);
  const calmWalk = npcWalkPace(stroll, 1, false, false);
  const rainWalk = npcWalkPace(stroll, 1, true, false);
  const hurryWalk = npcWalkPace(hurry, 1, false, false);
  const startledWalk = npcWalkPace(stroll, 1, false, true);

  assert.ok(hurryWalk > calmWalk);
  assert.ok(rainWalk > calmWalk);
  assert.ok(startledWalk > rainWalk);
  assert.ok(npcWalkPace(null, Number.NaN, false, false) >= 0.4);
});

test('resident group positions are bounded and face their shared center', () => {
  const trio = buildResidentGroupPositions(10, -20, 3);
  assert.equal(trio.length, 3);
  for (const member of trio) {
    const distance = Math.hypot(member.x - 10, member.z + 20);
    assert.ok(distance > 0.7 && distance < 1.3);
    assert.ok(Math.abs(member.ang - Math.atan2(10 - member.x, -20 - member.z)) < 1e-6);
  }
  assert.equal(buildResidentGroupPositions(0, 0, 1).length, 2);
  assert.equal(buildResidentGroupPositions(0, 0, 9).length, 4);
});

test('bus-stop passenger positions use both shelter sides and distinct slots', () => {
  const eastStop = { x: -45.5, z: 0, side: 1, road: -30 };
  const westStop = { x: 45.5, z: 120, side: -1, road: 30 };
  const first = busStopPassengerOffset(eastStop, 0);
  const second = busStopPassengerOffset(eastStop, 1);

  assert.ok(first.x > eastStop.x);
  assert.notEqual(first.z, second.z);
  assert.ok(Math.abs(first.ang - Math.PI / 2) < 1e-6);
  const west = busStopPassengerOffset(westStop, 0);
  assert.ok(west.x < westStop.x);
  assert.ok(Math.abs(west.ang + Math.PI / 2) < 1e-6);
});

test('bus stop state distinguishes approach, boarding, cooldown and empty stops', () => {
  const stop = { x: -45.5, z: 0, side: 1 };
  assert.deepEqual(busStopInteractionState({ x: -10, z: 0 }, stop, true, 0), { shouldStop: false, shouldBoard: false });
  assert.deepEqual(busStopInteractionState({ x: -31.5, z: 0 }, stop, true, 0), { shouldStop: true, shouldBoard: false });
  assert.deepEqual(busStopInteractionState({ x: -33, z: 0 }, stop, true, 0), { shouldStop: true, shouldBoard: true });
  assert.deepEqual(busStopInteractionState({ x: -36, z: 0 }, stop, true, 0), { shouldStop: true, shouldBoard: true });
  assert.deepEqual(busStopInteractionState({ x: -36, z: 0 }, stop, true, 5), { shouldStop: false, shouldBoard: true });
  assert.deepEqual(busStopInteractionState({ x: -36, z: 0 }, stop, false, 0), { shouldStop: false, shouldBoard: false });
});

test('NPCs dodge a close horn, look toward a distant horn and ignore one outside range', () => {
  const close = npcHornReaction({ x: 1, z: 6 }, { x: 0, z: 0 }, 0, 1);
  assert.equal(close.mode, 'dodge');
  assert.ok(close.duration > 1.5);
  assert.ok(Math.abs(close.dx) > 0.5);

  const middle = npcHornReaction({ x: 12, z: 2 }, { x: 0, z: 0 }, 0, 1);
  assert.equal(middle.mode, 'look');
  assert.ok(middle.dx < 0);
  assert.ok(middle.duration > 0);

  const horizontalHorn = npcHornReaction({ x: 6, z: 1 }, { x: 0, z: 0 }, 1, 0);
  assert.equal(horizontalHorn.mode, 'dodge');
  assert.ok(Math.abs(horizontalHorn.dz) > 0.5, 'a horizontal horn direction must stay horizontal');

  assert.equal(npcHornReaction({ x: 25, z: 0 }, { x: 0, z: 0 }, 0, 1).mode, 'none');
  assert.equal(npcHornReaction(null, { x: 0, z: 0 }, 0, 1).mode, 'none');
});

test('five city event types rotate without immediate repeats and produce valid locations', () => {
  assert.equal(CITY_EVENT_TYPES.length, 5);
  const roads = [-90, -30, 30, 90];
  const stops = [{ x: -45.5, z: 0, side: 1, road: -30 }, { x: 14.5, z: 120, side: -1, road: 30 }];
  const seen = new Set();

  for (let i = 0; i < 20; i++) {
    const event = selectCityEvent(i / 20, roads, stops, '');
    seen.add(event.type);
    assert.ok(event.title && event.doneText);
    assert.ok(Number.isFinite(event.p.x) && Number.isFinite(event.p.z));
    assert.ok(event.reward > 0 && event.t > 0);
  }
  assert.equal(seen.size, CITY_EVENT_TYPES.length);

  for (const spec of CITY_EVENT_TYPES) {
    for (let i = 0; i < 10; i++) {
      assert.notEqual(selectCityEvent(i / 10, roads, stops, spec.type).type, spec.type);
    }
  }
});

test('city extras integrate without replacing daily routines, dialogue or hospital respawn', () => {
  assert.ok(html.includes('const busStops=[];'));
  assert.ok(html.includes('const cityBus={ax:0,r:-30'));
  assert.ok(html.includes('Math.abs(stop.road-cityBus.r)<.1'));
  assert.ok(html.includes("actorType:'resident-group'"));
  assert.ok(html.includes("actorType:'bus-passenger'"));
  assert.ok(html.includes('P.car&&keys.KeyH'));
  assert.ok(html.includes('npcHornReaction(m,hornSource'));
  assert.ok(html.includes('selectCityEvent(Math.random(),roads,busStops,lastCityEventType,roadAxis)'));
  assert.ok(html.includes("lastCityEventType='';busStopHold=0;busStopCooldown=0;trafficHornCooldown=0"));
  assert.ok(html.includes('eventProps.visible=false'));
  assert.ok(html.includes('function npcDialogue(q,topic)'));
  assert.ok(html.includes('function pedestrianRoleFor(index)'));
  assert.ok(html.includes('const HOSPITAL_RESPAWN=Object.freeze({x:0,z:-106})'));
});
