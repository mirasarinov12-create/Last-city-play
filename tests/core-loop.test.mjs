import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

const html = readFileSync(new URL('../index.html', import.meta.url), 'utf8');

function extractFn(regex, name) {
  const match = html.match(regex);
  assert.ok(match, `game source must define ${name}`);
  return new Function(`${match[0]}; return ${name};`)();
}

const parseSaveRaw = extractFn(/function parseSaveRaw\(s\)\{[^\n]+\}/, 'parseSaveRaw');
const trafficBrakeDistance = extractFn(/function trafficBrakeDistance\(speed\)\{[^\n]+\}/, 'trafficBrakeDistance');
const isOwnCarMatch = html.match(/function isOwnCar\(c\)\{[^\n]+\}/);
assert.ok(isOwnCarMatch, 'game source must define isOwnCar');
const isOwnCar = cars => new Function('cars', `${isOwnCarMatch[0]}; return isOwnCar;`)(cars);

test('save parser accepts only JSON objects and rejects corrupt or non-object data', () => {
  assert.deepEqual(parseSaveRaw('{"money":10}'), { money: 10 });
  assert.equal(parseSaveRaw('{broken'), null);
  assert.equal(parseSaveRaw('[1,2]'), null);
  assert.equal(parseSaveRaw('"text"'), null);
  assert.equal(parseSaveRaw('42'), null);
  assert.equal(parseSaveRaw(null), null);
  assert.equal(parseSaveRaw(undefined), null);
  assert.equal(parseSaveRaw(''), null);
});

test('save load falls back to the rotating backup and write preserves the previous save', () => {
  assert.ok(html.includes("parseSaveRaw(localStorage.getItem(this.k))"));
  assert.ok(html.includes("this.k+'_backup'"));
  assert.ok((html.match(/_backup/g) || []).length >= 2);
  assert.ok(html.includes('if(parseSaveRaw(cur))'));
});

test('traffic braking distance grows with speed and ignores invalid input', () => {
  assert.equal(trafficBrakeDistance(0), 2.5);
  assert.equal(trafficBrakeDistance(-4), 2.5);
  assert.equal(trafficBrakeDistance(Number.NaN), 2.5);
  assert.ok(trafficBrakeDistance(10) > trafficBrakeDistance(5));
  assert.ok(Math.abs(trafficBrakeDistance(10) - 11.5) < 1e-9);
});

test('own-car detection matches only vehicles from the player garage list', () => {
  const own = { name: 'Седан' };
  const foreign = { name: 'Трафик' };
  const check = isOwnCar([own]);
  assert.equal(check(own), true);
  assert.equal(check(foreign), false);
  assert.equal(check(null), false);
  assert.equal(check(undefined), false);
});

test('player can board an owned car near the garage without stealing it', () => {
  assert.ok(html.includes('cars.filter(v=>v.g.visible&&S.owned.includes(v.i))'));
  const ownBranch = html.indexOf("if(isOwnCar(c)){P.car=c;");
  const stealBranch = html.indexOf('return stealVehicle(c)');
  assert.ok(ownBranch > 0, 'own-car boarding branch must exist in interact()');
  assert.ok(ownBranch < stealBranch, 'own car must board before the steal fallback');
  assert.ok(html.includes("UI.say('Вы сели в свой автомобиль.')"));
  assert.ok(html.includes('isOwnCar(carHint.car)'), 'HUD hint must label own cars as boarding');
});

test('mission counters derive the total from the mission list instead of a hardcoded five', () => {
  assert.ok(html.includes('/${list.length}</b>'));
  assert.ok(html.includes('ИЗ ${list.length} ЗАДАНИЙ'));
  assert.ok(html.includes('Object.keys(S.done).length/list.length*100'));
  assert.ok(!html.includes('ИЗ 5 ЗАДАНИЙ'));
  assert.ok(!html.includes('list.slice(0,5)'));
  assert.ok(!html.includes('Object.keys(S.done).length}/5<'));
});

test('empty fuel tank removes thrust but keeps brakes usable', () => {
  assert.ok(html.includes('if(fu>0&&th>0)'));
  assert.ok(html.includes('else if(th<0&&(fu>0||f>1))'));
  assert.ok(html.includes('Math.min(fu>0?max:0,f)'));
});

test('fuel and repair service points match their visible buildings from one source', () => {
  const fuel = html.match(/const FUEL_POINT=V\((-?\d+),(-?\d+)\)/);
  assert.ok(fuel, 'FUEL_POINT must be an explicit named constant');
  const fx = Number(fuel[1]), fz = Number(fuel[2]);
  assert.ok(fx >= -185 && fx <= -160, `fuel point x=${fx} should sit at the visible fuel station canopy`);
  assert.ok(fz >= -10 && fz <= 5, `fuel point z=${fz} should sit at the visible fuel station canopy`);
  const repair = html.match(/REPAIR_POINT=V\((-?\d+),(-?\d+)\)/);
  assert.ok(repair, 'REPAIR_POINT must be an explicit named constant');
  assert.equal(repair[1], '60');
  assert.equal(repair[2], '110');
  assert.ok(html.includes('p:FUEL_POINT'));
  assert.ok(html.includes('p:REPAIR_POINT'));
  assert.ok(html.includes('dot(FUEL_POINT'));
  assert.ok(html.includes('dot(REPAIR_POINT'));
  assert.ok(!html.includes('p:V(60,-120)'));
  assert.ok(!html.includes("dot(V(60,-120)"));
});

test('healing happens at the hospital instead of the showroom block', () => {
  assert.ok(html.includes('dist(pos(),HOSPITAL_RESPAWN)<10'));
  assert.ok(!html.includes('dist(pos(),V(60,-120))<10'));
});

test('traffic brakes earlier at higher speed and wraps at the map edge', () => {
  assert.ok(html.includes('gap<trafficBrakeDistance(c.v)'));
  assert.ok(!html.includes('gap<2.5&&!green'));
  assert.ok(html.includes('c.s=-214*c.d'));
  assert.ok(!html.includes('c.s=-156*c.d'));
});

test('visual and performance fixes stay wired into the world build and loop', () => {
  assert.ok(html.includes('poolM,roads.length*roads.length'), 'light pools must cover every intersection');
  assert.ok((html.match(/,scene,asphalt\)/g) || []).length >= 2, 'road tiles must use the asphalt material');
  assert.ok(html.includes('const asphalt=M(0x2b2d33)'));
  assert.ok(html.includes('const rd=M(0x2b2d33)'), 'wetness must tune the same cached asphalt material');
  assert.ok(!html.includes('if(LOW)scene.environment=null'));
  assert.ok(html.includes('if(!LOW){const e=new THREE.Scene()'), 'initial PMREM must be skipped on LOW');
  assert.ok(html.includes('z,.24,.72,d*.9);'), 'roof parapet long side must run along its edge');
  assert.ok(html.includes('Math.sin(pitch)*d*k'), 'camera height must follow the shortened distance');
  assert.ok(html.includes('if(!paused){smoke();fire();updateBurst(dt)}'), 'effects must freeze while paused');
});

test('touch joystick derives center and radius from its rendered rect', () => {
  assert.ok(html.includes('cx=r.left+r.width/2'));
  assert.ok(html.includes('(e.clientX-cx)/rad'));
  assert.ok(!html.includes('(e.clientX-r.left-60)/45'));
});

const sanitizeMissionSave = extractFn(/function sanitizeMissionSave\(v,defs\)\{[^\n]+\}/, 'sanitizeMissionSave');
const savedMissionMatch = html.match(/function savedMissionState\(saved,defs\)\{[^\n]+\}/);
assert.ok(savedMissionMatch, 'game source must define savedMissionState');
const savedMissionState = new Function(`${sanitizeMissionSave.toString()}\n${savedMissionMatch[0]}; return savedMissionState;`)();

test('mission save sanitizer keeps only well-formed progress', () => {
  assert.deepEqual(
    sanitizeMissionSave({ name: 'Доставка', left: [[90, 60], ['x', 1], [5]], time: 42 }),
    { name: 'Доставка', left: [[90, 60]], time: 42 },
  );
  assert.equal(sanitizeMissionSave(null), null);
  assert.equal(sanitizeMissionSave({ name: 3, left: [[0, 0]] }), null);
  assert.equal(sanitizeMissionSave({ name: 'Доставка', left: [] }), null);
  assert.equal(sanitizeMissionSave({ name: 'Доставка' }), null);
  assert.equal(sanitizeMissionSave({ name: 'Доставка', left: [[0, 0]], time: 'soon' }).time, 0);
});

test('mission save sanitizer rejects unknown mission names when definitions are known', () => {
  const defs = [{ n: 'Доставка' }, { n: 'Такси' }, null];
  assert.equal(sanitizeMissionSave({ name: 'Нет такой миссии', left: [[0, 0]] }, defs), null);
  assert.equal(sanitizeMissionSave({ name: '', left: [[0, 0]] }, defs), null);
  assert.equal(sanitizeMissionSave({ name: 'Доставка', left: [[0, 0]] }, []), null);
  assert.deepEqual(
    sanitizeMissionSave({ name: 'Такси', left: [[1, 2]], time: 5 }, defs),
    { name: 'Такси', left: [[1, 2]], time: 5 },
  );
});

test('mission save sanitizer tolerates corrupted saves and missing definitions without throwing', () => {
  const defs = [{ n: 'Доставка' }];
  const corrupted = [undefined, null, 42, 'Доставка', [], {}, { name: 3, left: [[0, 0]] }, { name: 'Доставка' }, { name: 'Доставка', left: 'x' }, { name: '   ', left: [[0, 0]] }];
  for (const value of corrupted) {
    assert.doesNotThrow(() => sanitizeMissionSave(value, defs));
    assert.equal(sanitizeMissionSave(value, defs), null);
    assert.doesNotThrow(() => sanitizeMissionSave(value));
    assert.equal(sanitizeMissionSave(value), null);
  }
  // Save.load() runs before mission definitions exist, so the one-argument
  // call must stay shape-only and never throw on an unknown (but well-formed)
  // name; the name is then rejected by savedMissionState() at restore time.
  assert.deepEqual(
    sanitizeMissionSave({ name: 'Нет такой миссии', left: [[0, 0]], time: 3 }),
    { name: 'Нет такой миссии', left: [[0, 0]], time: 3 },
  );
  assert.equal(savedMissionState({ name: 'Нет такой миссии', left: [[0, 0]] }, defs), null);
  assert.equal(savedMissionState({ name: '', left: [[0, 0]] }, defs), null);
});

test('mission restore validates saved names against known definitions in the game source', () => {
  assert.ok(html.includes('function sanitizeMissionSave(v,defs){'));
  assert.ok(html.includes('const clean=sanitizeMissionSave(saved,defs)'));
  assert.ok(html.includes('s.mission=sanitizeMissionSave(s.mission)'));
});

test('saved mission state restores remaining points, stage and timer', () => {
  const defs = [
    { n: 'Доставка', t: 90, p: [{ x: 90, z: 60 }, { x: -90, z: -60 }] },
    { n: 'Экскурсия', p: [{ x: 60, z: -105 }, { x: 150, z: 0 }] },
  ];
  const restored = savedMissionState({ name: 'Доставка', left: [[-90, -60]], time: 37 }, defs);
  assert.ok(restored);
  assert.equal(restored.def, defs[0]);
  assert.deepEqual(restored.left, [defs[0].p[1]]);
  assert.equal(restored.k, 1);
  assert.equal(restored.time, 37);

  const untimed = savedMissionState({ name: 'Экскурсия', left: [[150, 0]], time: 999 }, defs);
  assert.ok(untimed);
  assert.equal(untimed.k, 1);
  assert.equal(untimed.time, 0);

  assert.equal(savedMissionState({ name: 'Нет такой', left: [[0, 0]] }, defs), null);
  assert.equal(savedMissionState({ name: 'Доставка', left: [[1, 2]], time: 10 }, defs), null);
  assert.equal(savedMissionState({ name: 'Доставка', left: [[90, 60]], time: 0 }, defs), null);
  assert.equal(savedMissionState(null, defs), null);
});

test('mission progress is persisted on start, points and timer, and cleared on fail or completion', () => {
  assert.ok(html.includes('mission:null'));
  assert.ok(html.includes('s.mission=sanitizeMissionSave(s.mission)'));
  assert.ok(html.includes('S.mission={name:m.n,left:m.p.map(q=>[q.x,q.z]),time:m.t||0}'));
  assert.ok(html.includes('S.mission.left=this.left.map(q=>[q.x,q.z])'));
  assert.ok(html.includes('if(m.t&&S.mission)S.mission.time=this.time'));
  assert.ok(html.includes('if(!this.left.length){S.mission=null;Economy.add(m.pay)'));
  assert.ok(html.includes('const restoredMission=savedMissionState(S.mission,list)'));
  assert.ok(html.includes('Missions.cur=restoredMission.def'));
});

test('police vehicle movement resolves building collisions each step', () => {
  const match = html.match(/function movePoliceVehicle\(unit,target,maxSpeed,dt\)\{[\s\S]*?\n\}/);
  assert.ok(match, 'game source must define movePoliceVehicle');
  const calls = [];
  const movePoliceVehicle = new Function('collide', `${match[0]}; return movePoliceVehicle;`)((p, r) => calls.push([p, r]));
  const unit = { a: 0, v: 0, g: { position: { x: 0, z: 0 }, rotation: {} }, wheels: [] };
  movePoliceVehicle(unit, { x: 0, z: 50 }, 10, 0.5);
  assert.equal(calls.length, 1);
  assert.equal(calls[0][0], unit.g.position);
  assert.ok(calls[0][1] > 0);
  assert.ok(unit.g.position.z > 0, 'unit should advance toward the target before collision resolution');
});

test('performance updates avoid per-frame allocations and mobile CSS filtering', () => {
  assert.ok(html.includes('camWant=new THREE.Vector3()'));
  assert.ok(html.includes('const want=camWant.set('));
  assert.ok(!html.includes('const want=new THREE.Vector3('));
  const skyStart = html.indexOf('function sky(dt)');
  const skyEnd = html.indexOf('function minimap()');
  assert.ok(skyStart > 0 && skyEnd > skyStart);
  assert.ok(!html.slice(skyStart, skyEnd).includes('new THREE.Color'), 'sky() must reuse preallocated colors');
  assert.ok(html.includes("q>1&&!touch?'saturate(1.08) contrast(1.03)'"));
});

const lampPoolSpots = extractFn(/function lampPoolSpots\(list\)\{[^\n]+\}/, 'lampPoolSpots');
const manholeSpots = extractFn(/function manholeSpots\(list\)\{[^\n]+\}/, 'manholeSpots');
const roofProps = extractFn(/function roofProps\(list\)\{[\s\S]*?return\{ac,tank,ant\}\}/, 'roofProps');
const cloudSpots = extractFn(/function cloudSpots\(\)\{[\s\S]*?return out\}/, 'cloudSpots');
const CITY_ROADS = [-210, -150, -90, -30, 30, 90, 150, 210];

test('streetlight pools sit under every lamp head along all roads', () => {
  const spots = lampPoolSpots(CITY_ROADS);
  assert.equal(spots.length, 8 * 10 * 2);
  for (const [x, z] of spots) {
    assert.ok(CITY_ROADS.some(r => Math.abs(Math.abs(x - r) - 12.55) < 1e-9), `pool x=${x} must hang under a lamp head`);
    assert.ok(z >= -180 && z <= 180 && (z + 180) % 40 === 0);
  }
  assert.ok(html.includes('new THREE.InstancedMesh(new THREE.PlaneGeometry(17,17).rotateX(-PI/2),poolM,spots.length)'),
    'lamp pools must reuse the shared intersection pool material');
});

test('manhole covers stay off intersections and lane markings', () => {
  const spots = manholeSpots(CITY_ROADS);
  assert.ok(spots.length > 200 && spots.length % 4 === 0);
  for (const [x, z] of spots) {
    assert.ok(Math.abs(x) <= 213.2 && Math.abs(z) <= 213.2, `manhole ${x},${z} must stay on the road grid`);
    const onRoadX = CITY_ROADS.some(r => Math.abs(Math.abs(x - r) - 3.2) < 1e-9);
    const onRoadZ = CITY_ROADS.some(r => Math.abs(Math.abs(z - r) - 3.2) < 1e-9);
    assert.ok(onRoadX || onRoadZ, `manhole ${x},${z} must lie on a road lane offset`);
    assert.ok(!CITY_ROADS.some(r => Math.abs(r - x) < 11 && Math.abs(r - z) < 11), `manhole ${x},${z} must not sit inside an intersection`);
  }
  assert.ok(html.includes('manholeSpots(roads)'));
  assert.ok(html.includes('new THREE.InstancedMesh(new THREE.CylinderGeometry(.55,.55,.05,10)'));
});

test('rooftop props fit the roof slab, tanks only on big roofs, antennas only on tall ones', () => {
  const roofs = [[0, 0, 20, 20, 40], [100, 100, 14, 14, 20], [200, 200, 30, 10, 35]];
  const props = roofProps(roofs);
  assert.equal(props.ac.length, 6);
  assert.equal(props.tank.length, 1);
  assert.equal(props.ant.length, 2, 'only roofs with h>=34 get an antenna');
  const sources = [...roofs];
  for (const [x, y, z] of props.ac) {
    const r = sources.find(q => Math.abs(x - q[0]) <= q[2] / 2 && Math.abs(z - q[1]) <= q[3] / 2);
    assert.ok(r, `AC unit at ${x},${z} must sit within a roof footprint`);
    assert.ok(Math.abs(y - (r[4] + .22 + .55)) < 1e-9, 'AC unit must rest on the roof slab');
  }
  for (const [x, y, z] of props.tank) {
    const r = sources.find(q => Math.abs(x - q[0]) <= q[2] / 2 && Math.abs(z - q[1]) <= q[3] / 2);
    assert.ok(r && r[2] * r[3] >= 260, 'water tank only on large roofs');
  }
  assert.ok(html.includes('roofs.push([x,z,w,d,h])'), 'building() must register every roof for props');
  assert.ok(html.includes('const roofP=roofProps(roofs)'));
});

test('clouds drift layer has a dozen slow high clouds', () => {
  const spots = cloudSpots();
  assert.equal(spots.length, 12);
  for (const c of spots) {
    assert.ok(c.y >= 105 && c.y <= 150);
    assert.ok(c.s >= 70 && c.s <= 160);
    assert.ok(c.v > 0 && c.v < 3, 'clouds drift slowly');
    assert.ok(Math.hypot(c.x, c.z) < 460);
  }
  assert.ok(html.includes('cloudMesh.setMatrixAt'));
});

test('night glow drives streetlights, skyline windows and aviation beacons together', () => {
  assert.ok(html.includes('cityGlow(paused?0:dt)'), 'loop must call cityGlow after sky()');
  assert.ok(html.includes('lampGlow.emissiveIntensity=.12+night*1.7'));
  assert.ok(html.includes('cityM.emissiveIntensity=.04+night*1.35'));
  assert.ok(html.includes('aviationM.emissiveIntensity=Math.pow'));
  assert.ok(html.includes('emissiveMap:skylineNight'), 'far skyline must have lit windows at night');
  assert.ok(html.includes('map:skylineDay'), 'far skyline must have a daytime facade texture');
});

test('living-city details reuse shared materials and add no dynamic lights for weak devices', () => {
  const dynamicLights = html.match(/new THREE\.(PointLight|SpotLight)\(/g) || [];
  assert.equal(dynamicLights.length, 1, 'only the existing headlight spotlight may exist in the scene');
  assert.ok(html.includes('new THREE.InstancedMesh(unit,M(0x9aa3ab,.55,.35),roofP.ac.length)'));
  assert.ok(html.includes('new THREE.CircleGeometry(850,40)'), 'outer ground disc must ground the skyline');
});

test('parked cars now cover all districts, registered in the shared fleet', () => {
  const literal = html.match(/const parked=(\[[\s\S]*?\])\.map/);
  assert.ok(literal, 'game source must define the parked fleet');
  const spots = new Function(`return ${literal[1]}`)();
  assert.equal(spots.length, 12);
  const quadrants = new Set(spots.map(([x, z]) => `${Math.sign(x) || 0},${Math.sign(z) || 0}`));
  assert.ok(quadrants.size >= 3, 'parked cars must be spread across districts');
  for (const [x, z, t] of spots) {
    assert.ok(t >= 0 && t < 8, `parked model type ${t} must exist`);
    assert.ok(Math.abs(x) <= 140 && Math.abs(z) <= 140);
  }
  assert.ok(html.includes('all.push(...cars,...traffic,...parked,...policeUnits)'));
});

test('parked cars are distance-culled on every quality, nearest two only on LOW', () => {
  const src = html.match(/function updateParkedVisibility\(\)\{[^\n]+\}/);
  assert.ok(src, 'game source must define updateParkedVisibility');
  const run = new Function('parked', 'S', 'pos', 'dist', 'P', `${src[0]}; return updateParkedVisibility;`);
  const fleet = [100, 150, 185, 250].map(d => ({ g: { position: { x: d, z: 0 }, visible: true } }));
  const dist = (a, b) => Math.hypot(a.x - b.x, a.z - b.z);
  const pos = () => ({ x: 0, z: 0 });

  run(fleet, { quality: 2 }, pos, dist, { car: null })();
  assert.deepEqual(fleet.map(c => c.g.visible), [true, true, true, false], 'HIGH keeps parked cars within 190m');

  fleet.forEach(c => c.g.visible = true);
  run(fleet, { quality: 0 }, pos, dist, { car: null })();
  assert.deepEqual(fleet.map(c => c.g.visible), [true, true, false, false], 'LOW keeps only the two nearest parked cars');

  run(fleet, { quality: 2 }, pos, dist, { car: fleet[3] })();
  assert.equal(fleet[3].g.visible, true, 'the car the player sits in always stays visible');
});

const weatherSunlightIntensity = extractFn(/function weatherSunlightIntensity\(daylight,wet,weather\)\{[^\n]+\}/, 'weatherSunlightIntensity');
const defaultQuality = extractFn(/function defaultQuality\(isTouch\)\{[^\n]+\}/, 'defaultQuality');

test('weather sunlight is computed absolutely each frame, never cumulatively dimmed (PR #14 preserved)', () => {
  const close = (a, b) => Math.abs(a - b) < 1e-9;
  assert.ok(close(weatherSunlightIntensity(1, 0, 0), 2.85));
  assert.ok(close(weatherSunlightIntensity(1, 1, 0), 1.14), 'full wetness dims to 40%');
  assert.ok(close(weatherSunlightIntensity(0, 0, 3), .44), 'weather type 3 counts as 75% rain');
  assert.ok(close(weatherSunlightIntensity(2, 0, 0), 2.85), 'daylight clamps to 1');
  assert.ok(close(weatherSunlightIntensity(-1, -1, 0), .8), 'negative inputs clamp to 0');
  assert.ok(close(weatherSunlightIntensity(NaN, NaN, NaN), .8), 'non-numeric inputs fall back safely');
  assert.ok(!html.includes('sun.intensity*='), 'render loop must not multiply sun intensity per frame');
  assert.ok(html.includes('sun.intensity=weatherSunlightIntensity(d,wet,S.weather)'));
});

test('touch devices default to MEDIUM quality and desktops to HIGH (PR #16 preserved)', () => {
  assert.equal(defaultQuality(true), 1);
  assert.equal(defaultQuality(false), 2);
  assert.ok(html.includes('quality:defaultQuality(touch)'));
  assert.ok(!html.includes('quality:touch?0:2'));
});

test('on-foot player is clamped to the playable world edge', () => {
  assert.ok(html.includes('P.g.position.x=Math.max(-224,Math.min(224,P.g.position.x))'));
  assert.ok(html.includes('P.g.position.z=Math.max(-224,Math.min(224,P.g.position.z))'));
  assert.ok(html.includes('collide(P.g.position,.5);P.g.position.x='), 'clamp must run right after collision resolution');
});

test('startup diagnostics script runs before the importmap and the game module', () => {
  const diag = html.indexOf('showStartupError');
  assert.ok(diag > 0, 'game source must include the startup diagnostics (PR #15)');
  assert.ok(diag < html.indexOf('type="importmap"'), 'diagnostics must be registered before any module load');
  assert.ok(html.indexOf('type="importmap"') < html.indexOf('type="module"'), 'importmap must precede the game module');
  assert.ok(html.includes('Не удалось запустить LAST CITY'));
  assert.ok(html.includes('Перезагрузить игру'));
});

test('test hook exposes mission state for browser probes', () => {
  assert.ok(html.includes('mission:()=>({name:Missions.cur?Missions.cur.n:null'));
  assert.ok(html.includes('goal:()=>({x:list[0].s.x,z:list[0].s.z,n:list[0].n})'));
  assert.ok(html.includes("location.hostname==='127.0.0.1'"), 'hook stays restricted to local runs');
});

test('player car is clamped to the same world edge as the on-foot player', () => {
  assert.ok(html.includes('P.car.g.position.x=Math.max(-224,Math.min(224,P.car.g.position.x))'));
  assert.ok(html.includes('P.car.g.position.z=Math.max(-224,Math.min(224,P.car.g.position.z))'));
  assert.ok(html.includes('keys.Space);P.car.g.position.x='), 'clamp must run right after drive() in step()');
});

test('test hook warp also moves the driven car and exposes the next mission target', () => {
  assert.ok(html.includes('if(P.car){P.car.g.position.x=x;P.car.g.position.z=z}'));
  assert.ok(html.includes('money:S.money'));
  assert.ok(html.includes('next:()=>{const t=Missions.targets()[0];return t?{x:t.x,z:t.z}:null}'));
});
