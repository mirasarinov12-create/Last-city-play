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

const sanitizeMissionSave = extractFn(/function sanitizeMissionSave\(v\)\{[^\n]+\}/, 'sanitizeMissionSave');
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
