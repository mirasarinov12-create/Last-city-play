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

test('NPC walking pace adapts to behavior profile, rain and startled state', () => {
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

test('small resident groups arrange 2-3 NPCs around a cluster facing inward', () => {
  const trio = buildResidentGroupPositions(10, -20, 3);
  assert.equal(trio.length, 3);
  for (const member of trio) {
    const d = Math.hypot(member.x - 10, member.z - (-20));
    assert.ok(d > 0.7 && d < 1.3);
    const expectedAng = Math.atan2(10 - member.x, -20 - member.z);
    assert.ok(Math.abs(member.ang - expectedAng) < 1e-6);
  }
  assert.equal(buildResidentGroupPositions(0, 0, 1).length, 2);
  assert.equal(buildResidentGroupPositions(0, 0, 9).length, 4);
});

test('bus stop passengers stand by the shelter facing the road', () => {
  const eastStop = { x: -45.5, z: 0, side: 1, road: -30 };
  const westStop = { x: 45.5, z: 120, side: -1, road: 30 };

  const p0 = busStopPassengerOffset(eastStop, 0);
  const p1 = busStopPassengerOffset(eastStop, 1);
  assert.ok(p0.x > eastStop.x);
  assert.notEqual(p0.z, p1.z);
  assert.ok(Math.abs(p0.ang - Math.PI / 2) < 1e-6);

  const pw = busStopPassengerOffset(westStop, 0);
  assert.ok(pw.x < westStop.x);
  assert.ok(Math.abs(pw.ang + Math.PI / 2) < 1e-6);
});

test('bus stop interaction pauses the city bus and boards waiting passengers when close', () => {
  const stop = { x: -45.5, z: 0, side: 1 };
  const far = busStopInteractionState({ x: -10, z: 0 }, stop, true, 0);
  assert.equal(far.shouldStop, false);
  assert.equal(far.shouldBoard, false);

  const approaching = busStopInteractionState({ x: -33, z: 0 }, stop, true, 0);
  assert.equal(approaching.shouldStop, true);
  assert.equal(approaching.shouldBoard, false);

  const boarding = busStopInteractionState({ x: -36, z: 0 }, stop, true, 0);
  assert.equal(boarding.shouldStop, true);
  assert.equal(boarding.shouldBoard, true);

  const onCooldown = busStopInteractionState({ x: -36, z: 0 }, stop, true, 5);
  assert.equal(onCooldown.shouldStop, false);
  assert.equal(onCooldown.shouldBoard, true);

  const emptyStop = busStopInteractionState({ x: -36, z: 0 }, stop, false, 0);
  assert.equal(emptyStop.shouldStop, false);
  assert.equal(emptyStop.shouldBoard, false);
});

test('NPCs dodge nearby or ahead honking vehicles and look toward mid-range horns', () => {
  const aheadClose = npcHornReaction({ x: 1, z: 6 }, { x: 0, z: 0 }, 0, 1);
  assert.equal(aheadClose.mode, 'dodge');
  assert.ok(aheadClose.duration > 1.5);
  assert.ok(Math.abs(aheadClose.dx) > 0.5);

  const midRange = npcHornReaction({ x: 12, z: 2 }, { x: 0, z: 0 }, 0, 1);
  assert.equal(midRange.mode, 'look');
  assert.ok(midRange.dx < 0);
  assert.ok(midRange.duration > 0);

  const tooFar = npcHornReaction({ x: 25, z: 0 }, { x: 0, z: 0 }, 0, 1);
  assert.equal(tooFar.mode, 'none');

  const invalid = npcHornReaction(null, { x: 0, z: 0 }, 0, 1);
  assert.equal(invalid.mode, 'none');
});

test('random city events offer multiple types, avoid immediate repeats and place markers validly', () => {
  assert.ok(CITY_EVENT_TYPES.length >= 5);
  const roads = [-90, -30, 30, 90];
  const stops = [{ x: -45.5, z: 0, side: 1, road: -30 }, { x: 14.5, z: 120, side: 1, road: 30 }];

  const seenTypes = new Set();
  for (let i = 0; i < 20; i++) {
    const ev = selectCityEvent(i / 20, roads, stops, '');
    seenTypes.add(ev.type);
    assert.ok(ev.title && ev.doneText);
    assert.ok(Number.isFinite(ev.p.x) && Number.isFinite(ev.p.z));
    assert.ok(ev.reward > 0 && ev.t > 0);
  }
  assert.equal(seenTypes.size, CITY_EVENT_TYPES.length);

  for (const spec of CITY_EVENT_TYPES) {
    for (let i = 0; i < 10; i++) {
      const next = selectCityEvent(i / 10, roads, stops, spec.type);
      assert.notEqual(next.type, spec.type);
    }
  }
});

test('city life features are integrated into the loop, dialogue and world reset', () => {
  assert.ok(html.includes('const busStops=[];'));
  assert.ok(html.includes("role:'group'"));
  assert.ok(html.includes("role:'bus_wait'"));
  assert.ok(html.includes('P.car&&keys.KeyH'));
  assert.ok(html.includes('npcHornReaction(m,hornSource'));
  assert.ok(html.includes('selectCityEvent(Math.random(),roads,busStops,lastCityEventType,roadAxis)'));
  assert.ok(html.includes("lastCityEventType='';busStopHold=0;busStopCooldown=0;trafficHornCooldown=0"));
  assert.ok(html.includes('eventProps.visible=false'));
});
