import test from 'node:test';
import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';

const html = await readFile(new URL('../LAST CITY (1).html', import.meta.url), 'utf8')
  .catch(() => readFile(new URL('../index.html', import.meta.url), 'utf8'));
const match = html.match(/function damageAfterImpact\(currentDamage, impactSpeed\) \{[\s\S]*?\n\}/);
assert.ok(match, 'game source must define damageAfterImpact(currentDamage, impactSpeed)');
const damageAfterImpact = new Function(match[0] + '; return damageAfterImpact;')();

test('low-speed contact does not add vehicle damage', () => {
  assert.equal(damageAfterImpact(25, 6), 25);
  assert.equal(damageAfterImpact(25, 3), 25);
});

test('collision impact increases existing vehicle damage', () => {
  assert.equal(damageAfterImpact(30, 14), 42);
});

test('vehicle damage is capped at 100 percent', () => {
  assert.equal(damageAfterImpact(90, 20), 100);
  assert.equal(damageAfterImpact(100, 50), 100);
});

test('invalid values are safely normalized', () => {
  assert.equal(damageAfterImpact(-10, 14), 12);
  assert.equal(damageAfterImpact(40, Number.NaN), 40);
  assert.equal(damageAfterImpact(Number.NaN, 14), 12);
});

const hitMatch = html.match(/function nextPanelHitCount\(currentHits,impactSpeed\)\{[\s\S]*?\}/);
assert.ok(hitMatch, 'game source must define nextPanelHitCount(currentHits, impactSpeed)');
const nextPanelHitCount = new Function(hitMatch[0] + '; return nextPanelHitCount;')();

test('body panel comes off after its third strong collision', () => {
  assert.equal(nextPanelHitCount(0, 12), 1);
  assert.equal(nextPanelHitCount(1, 12), 2);
  assert.equal(nextPanelHitCount(2, 12), 3);
});

test('light contact does not count toward panel detachment', () => {
  assert.equal(nextPanelHitCount(1, 7.9), 1);
  assert.equal(nextPanelHitCount(0, 6), 0);
});

test('panel hit counter is capped at three', () => {
  assert.equal(nextPanelHitCount(3, 20), 3);
  assert.equal(nextPanelHitCount(99, 20), 3);
});

const packMatch = html.match(/function packPanelHits\(parts\)\{[\s\S]*?\}/);
const unpackMatch = html.match(/function unpackPanelHit\(mask,index\)\{[\s\S]*?\}/);
assert.ok(packMatch && unpackMatch, 'game source must define panel damage save helpers');
const packPanelHits = new Function(packMatch[0] + '; return packPanelHits;')();
const unpackPanelHit = new Function(unpackMatch[0] + '; return unpackPanelHit;')();

test('detached body panel hit counts survive save encoding', () => {
  const mask = packPanelHits([{hits:1},{hits:2},{hits:3},{hits:0}]);
  assert.equal(mask, 57);
  assert.deepEqual([0,1,2,3].map(i => unpackPanelHit(mask,i)), [1,2,3,0]);
});

test('panel hit save decoding clamps corrupted values', () => {
  assert.equal(unpackPanelHit(-5,0), 0);
  assert.equal(unpackPanelHit(999,3), 3);
  assert.equal(unpackPanelHit(Number.NaN,2), 0);
});

test('repair removes already detached parts from active debris simulation', () => {
  assert.ok(html.includes('if(restored.has(debris[i].object))debris.splice(i,1)'));
  assert.ok(html.includes('wheel.visible=true'));
  assert.ok(html.includes('S.panelHits[i]=0'));
});

const yawMatch = html.match(/function impactYawDelta\(angle,hit,nx,nz,speed\)\{[\s\S]*?\}/);
assert.ok(yawMatch, 'game source must define impactYawDelta');
const impactYawDelta = new Function(yawMatch[0] + '; return impactYawDelta;')();

test('side collision produces a yaw response', () => {
  assert.ok(Math.abs(impactYawDelta(0,{f:0,s:1},0,-1,10)-.04)<1e-8);
  assert.ok(Math.abs(impactYawDelta(0,{f:0,s:-1},0,1,10)-.04)<1e-8);
});

test('centered front collision does not add artificial yaw', () => {
  assert.equal(impactYawDelta(0,{f:1,s:0},0,-1,10),0);
});

test('separating or invalid impact speed cannot add yaw', () => {
  assert.equal(impactYawDelta(0,{f:0,s:1},0,-1,-5),0);
  assert.equal(impactYawDelta(0,{f:0,s:1},0,-1,Number.NaN),0);
  assert.equal(impactYawDelta(0,{f:0,s:1},0,-1,Number.POSITIVE_INFINITY),0);
});

test('critically damaged visible vehicles receive an animated fire effect', () => {
  assert.ok(html.includes('length:7'));
  assert.ok(html.includes('(S.dmg[v.i]||0)>=80'));
  assert.ok(html.includes('smoke();fire();updateBurst(dt)'));
});

const paintMatch = html.match(/function paintDamageValues\(damage\)\{[^\n]+\}/);
assert.ok(paintMatch, 'game source must define paintDamageValues');
const paintDamageValues = new Function(paintMatch[0] + '; return paintDamageValues;')();

test('paint finish resets to factory values after repair', () => {
  assert.deepEqual(paintDamageValues(0), {clearcoat:.65,roughness:.38});
  assert.deepEqual(paintDamageValues(100), {clearcoat:0,roughness:.78});
});

test('paint damage values handle invalid values and clamp the range', () => {
  assert.deepEqual(paintDamageValues(Number.NaN), {clearcoat:.65,roughness:.38});
  assert.deepEqual(paintDamageValues(150), {clearcoat:0,roughness:.78});
});

const smoothDentMatch = html.match(/function dentSmooth\(value,min,max\)\{[^\n]+\}/);
const dentMatch = html.match(/function calculateDentVertex\(x,y,z,bounds,dents\)\{[\s\S]*?\n\}/);
assert.ok(smoothDentMatch && dentMatch, 'game source must define body dent geometry helpers');
const calculateDentVertex = new Function(smoothDentMatch[0] + '\n' + dentMatch[0] + '; return calculateDentVertex;')();
const dentBounds = {z0:-2.3,z1:2.35,midZ:.025,doorW:1.1,doorLen:1.25,frontW:.7,rearW:.7};

test('front collision visibly dents the original body shell', () => {
  const original = [0,.7,2.35];
  const dented = calculateDentVertex(...original,dentBounds,{front:2});
  assert.ok(dented[2] < original[2]);
  assert.ok(dented[1] < original[1]);
});

test('rear collision visibly dents the rear body shell', () => {
  const original = [0,.7,-2.3];
  const dented = calculateDentVertex(...original,dentBounds,{rear:2});
  assert.ok(dented[2] > original[2]);
});

test('left and right door impacts deform toward the center', () => {
  const left = calculateDentVertex(-1.1,.75,0,dentBounds,{left:2});
  const right = calculateDentVertex(1.1,.75,0,dentBounds,{right:2});
  assert.ok(left[0] > -1.1);
  assert.ok(right[0] < 1.1);
});

test('undamaged vertices stay at their original positions', () => {
  const original = [.2,.7,.1];
  assert.deepEqual(calculateDentVertex(...original,dentBounds,{}),original);
});

test('body dent geometry is restored on repair and reapplied from saves', () => {
  assert.ok(html.includes('bodyDamageSources=b.children.filter(o=>o.isMesh&&o.material===paint)'));
  assert.ok(html.includes('attr.array.set(source.basePositions)'));
  assert.ok(html.includes('updateVehicleBodyDamage(c);if(c.wrecked)'));
  assert.ok(html.includes('restoreVehicleBody(c);const restored=new Set'));
});

test('detached body panels are larger and visibly change before they break off', () => {
  assert.ok(html.includes("addDamagePanel('left',.075,.58,doorLen"));
  assert.ok(html.includes('function updateDamagePanelVisual(panel)'));
  assert.ok(html.includes("panel.mesh.position.x+=h*.045"));
});

test('ordinary impacts create a small reusable spark burst', () => {
  assert.ok(html.includes('length:12'));
  assert.ok(html.includes('function impactBurst(c,hit,speed)'));
  assert.ok(html.includes('impactSparks.forEach((o,i)=>'));
});

test('third impact leaves a deeper cavity than early dents', () => {
  const bounds = {z0:-2.3,z1:2.35,midZ:.025,doorW:1.1,doorLen:1.25,frontW:.7,rearW:.7};
  const mild = calculateDentVertex(0,.7,2.35,bounds,{front:2});
  const detached = calculateDentVertex(0,.7,2.35,bounds,{front:3});
  assert.ok(detached[2] < mild[2] - .05);
});

test('side dents do not erase the height deformation from front and rear hits', () => {
  const bounds = {z0:-2.3,z1:2.35,midZ:.025,doorW:1.1,doorLen:1.25,frontW:.7,rearW:.7};
  const frontOnly = calculateDentVertex(0,.7,2.35,bounds,{front:2});
  const combined = calculateDentVertex(0,.7,2.35,bounds,{front:2,left:2});
  assert.ok(combined[1] <= frontOnly[1]);
});

test('vehicle shell vertices are rewritten and normals refreshed after damage', () => {
  assert.ok(html.includes('attr.array[i]=p[0];attr.array[i+1]=p[1];attr.array[i+2]=p[2]'));
  assert.ok(html.includes('source.mesh.geometry.computeVertexNormals()'));
  assert.ok(html.includes('source.mesh.geometry.computeBoundingSphere()'));
});

test('detached panel leaves a visible scar while the body is pushed inward', () => {
  assert.ok(html.includes('panel.scar.visible=true'));
  assert.ok(html.includes("part.scar.visible=true"));
  assert.ok(html.includes('frontDepth=(dents.front||0)>=3?.34'));
  assert.ok(html.includes("leftDepth=(dents.left||0)>=3?.3"));
});


test('downtown buildings include framed glass storefronts and striped awnings', () => {
  assert.ok(html.includes('const shopGlass=new Std('));
  assert.ok(html.includes('Ground-floor shopfront: framed blue display windows'));
  assert.ok(html.includes('const bays=Math.max(2,Math.min(4,Math.floor(w/5)))'));
  assert.ok(html.includes('bi%2?0x2878bd:0xe9f2f4'));
});

const suspensionMatch = html.match(/function stepSuspension\(offset,velocity,target,dt\)\{[\s\S]*?\n\}/);
assert.ok(suspensionMatch, 'game source must define stepSuspension(offset, velocity, target, dt)');
const stepSuspension = new Function(suspensionMatch[0] + '; return stepSuspension;')();

test('wheel suspension compresses toward a bump target', () => {
  const next = stepSuspension(0, 0, .06, 1/60);
  assert.ok(next.offset > 0);
  assert.ok(next.offset <= .22);
  assert.ok(Number.isFinite(next.velocity));
});

test('wheel suspension stays within travel limits under extreme input', () => {
  let state = { offset: 0, velocity: 0 };
  for (let i = 0; i < 600; i++) state = stepSuspension(state.offset, state.velocity, i % 2 ? 99 : -99, 1/60);
  assert.ok(state.offset >= -.22 && state.offset <= .22);
  assert.ok(Number.isFinite(state.velocity));
});

test('wheel suspension returns toward neutral after leaving a bump', () => {
  let state = { offset: 0, velocity: 0 };
  for (let i = 0; i < 60; i++) state = stepSuspension(state.offset, state.velocity, .06, 1/60);
  const compressed = state.offset;
  for (let i = 0; i < 120; i++) state = stepSuspension(state.offset, state.velocity, 0, 1/60);
  assert.ok(Math.abs(state.offset) < Math.abs(compressed));
});

test('each car wheel stores independent suspension state', () => {
  assert.ok(html.includes('h.userData.restY=r;h.userData.suspensionOffset=0;h.userData.suspensionVelocity=0'));
  assert.ok(html.includes('w.userData.suspensionVelocity=state.velocity;w.position.y=w.userData.restY+state.offset'));
});


test('pedestrians stay knocked down before being hidden and respawn later', () => {
  assert.ok(html.includes('q.fall=22'));
  assert.ok(html.includes('q.g.visible=false;q.respawn=8'));
  assert.ok(html.includes('if(!q.g.visible&&q.respawn<=0)continue;'));
  assert.ok(html.includes('if(q.respawn<=0){q.g.position.set(q.x,.08,q.z)'));
});

test('benches, planters and park shrubs are registered as collision solids', () => {
  assert.ok(html.includes('solid(x,z,2.9,1.05)'));
  assert.ok(html.includes('solid(x,z,3.8,3.8)'));
  assert.ok(html.includes('solid(cx-21.5,cz+t,1.8,2.2)'));
});

test('wrecked vehicles keep their selected paint instead of turning black', () => {
  assert.ok(!html.includes('paint.color.set(0x292929)'));
  assert.ok(html.includes('if(c.paint)repaint(c)'));
});

test('a destroyed starter car cannot softlock a new player with no other vehicle', () => {
  assert.ok(html.includes('S.owned.length===1&&S.owned[0]===0&&(S.dmg[0]||0)>=100'));
  assert.ok(html.includes('S.dmg[0]=0;S.panelHits[0]=0;S.fuel[0]=100;cars[0].wrecked=false'));
});

test('hospital respawn uses a safe point beside the actual hospital entrance', () => {
  assert.ok(html.includes('P.car.vx=P.car.vz=0;P.car=null;P.g.visible=true'));
  const spawn = html.match(/const HOSPITAL_RESPAWN=Object\.freeze\(\{x:([-0-9.]+),z:([-0-9.]+)\}\)/);
  assert.ok(spawn, 'hospital respawn coordinates must be explicit');
  const x = Number(spawn[1]), z = Number(spawn[2]);
  assert.ok(Math.abs(x) < 13.5, 'spawn should align with the hospital entrance');
  assert.ok(z > -109 && z < -90, 'spawn should be outside the hospital entrance and clear of its collision footprint');
  assert.ok(html.includes('function moveToHospitalRespawn(){P.g.position.set(HOSPITAL_RESPAWN.x,.08,HOSPITAL_RESPAWN.z)'));
  assert.equal((html.match(/moveToHospitalRespawn\(\)/g) || []).length, 3, 'death and respawn must share the same hospital spawn helper');
  assert.ok(html.includes('P.respawnFlash=1.6'));
  assert.ok(html.includes('S.hp=100;P.dead=false'));
});

test('mission beacons are hidden unless the player is nearby', () => {
  assert.ok(html.includes('l.b.visible=!m&&dist(pos(),l.s)<34'));
});


test('main menu exposes a dedicated controls guide for keyboard and touch', () => {
  assert.ok(html.includes("['🎮  УПРАВЛЕНИЕ',()=>this.controls()]"));
  assert.ok(html.includes("controls(){this.open('Управление',[])") );
  assert.ok(html.includes('стик: движение'));
  assert.ok(html.includes('Клавиатура и мышь'));
});

test('menu is scrollable and menu buttons remain usable on small touch screens', () => {
  assert.ok(html.includes('max-height:calc(100dvh - 32px)'));
  assert.ok(html.includes('overflow-y:auto;overscroll-behavior:contain'));
  assert.ok(html.includes('min-height:44px'));
  assert.ok(html.includes('env(safe-area-inset-bottom,0px)'));
});

test('touch joystick and action buttons release cleanly when pointer capture is lost', () => {
  assert.ok(html.includes('j.onpointerup=j.onpointercancel=j.onlostpointercapture=end'));
  assert.ok(html.includes('b.onpointerup=b.onpointercancel=b.onlostpointercapture=()=>keys[k]=0'));
  assert.ok(html.includes('function resetTouchInput(){joy.x=joy.z=0'));
  assert.ok(html.includes("addEventListener('blur',()=>{if(!paused&&!P.dead)UI.main();for(const k in keys)keys[k]=0;resetTouchInput();press={};Save.write()})"));
  assert.ok(html.includes("open(title,items){paused=true;resetTouchInput()"));
});

 
test('vehicle driver model includes visible arms, hands and legs around the steering position', () => {
  assert.ok(html.includes('driverShirt=M(0x2f6fbd)'));
  assert.ok(html.includes('d(sph,driverSkin,.42+side*.16,y+h*.34,re+.015'));
  assert.ok(html.includes('d(sph,driverPants,.42+side*.13'));
  assert.ok(html.includes('mergeParts(drv)'));
});

test('vehicle exit candidates try both sides and both ends of the car', () => {
  const start = html.indexOf('function vehicleExitCandidates(x,z,a){');
  assert.notEqual(start, -1, 'exit candidate helper must exist');
  const end = html.indexOf('\n', start);
  assert.notEqual(end, -1, 'exit candidate helper must close');
  const source = html.slice(start, end);
  const candidates = new Function(source + '; return vehicleExitCandidates;')()(10,20,0);
  assert.deepEqual(candidates.map(p => [p.x,p.z]), [[12.6,20],[7.4,20],[10,22.6],[10,17.4]]);
});

test('player can only exit a stopped vehicle into a clear spot', () => {
  assert.ok(html.includes("if(Math.hypot(c.vx,c.vz)>6)return UI.say('Сначала притормозите')"));
  assert.ok(html.includes('if(exitSpotClear(candidate,.55,c))'));
  assert.ok(html.includes("if(!spot)return UI.say('Нет безопасного места для выхода."));
  assert.ok(html.includes('P.g.position.set(spot.x,0,spot.z);P.g.rotation.y=c.a'));
});

test('garage chooses another clear parking slot when the preferred slot is blocked', () => {
  const start = html.indexOf('function garageParkingSpot(c){');
  assert.notEqual(start, -1, 'garage parking helper must exist');
  const end = html.indexOf('\n', start);
  assert.notEqual(end, -1, 'garage parking helper must close');
  const source = html.slice(start, end);
  const target = {i:0};
  const player = {g:{visible:false,position:{x:0,z:0}}};
  const candidates = [];
  const choose = new Function('cars','P','exitSpotClear',source+'; return garageParkingSpot;')(
    [{i:0},{i:1},{i:2}], player, (p,r,c) => { candidates.push(p); return p.x !== -17.5; }
  );
  assert.deepEqual(choose(target), {x:-12.5,z:-13});
  assert.deepEqual(candidates.map(p=>p.x),[-17.5,-12.5]);
});

test('garage does not spawn a car on top of the player or into occupied parking', () => {
  const start = html.indexOf('function garageParkingSpot(c){');
  const end = html.indexOf('\n', start);
  const source = html.slice(start, end);
  const target = {i:0};
  const player = {g:{visible:true,position:{x:-17.5,z:-13}}};
  const visited = [];
  const choose = new Function('cars','P','exitSpotClear',source+'; return garageParkingSpot;')(
    [{i:0},{i:1}], player, p => {visited.push(p); return false;}
  );
  assert.equal(choose(target), null);
  assert.deepEqual(visited.map(p=>p.x),[-12.5]);
});


const pedestrianYieldMatch = html.match(/function pedestrianTrafficYield\(vehicle,pedestrian,dirX,dirZ\)\{[^\n]+\}/);
assert.ok(pedestrianYieldMatch, 'traffic must have a pedestrian-yield helper');
const pedestrianTrafficYield = new Function(pedestrianYieldMatch[0] + '; return pedestrianTrafficYield;')();

test('traffic slows for any pedestrian directly ahead, not only crosswalk walkers', () => {
  assert.equal(pedestrianTrafficYield({x:0,z:0},{x:0,z:5},0,1), 0);
  assert.ok(pedestrianTrafficYield({x:0,z:0},{x:0,z:10},0,1) > 0);
  assert.equal(pedestrianTrafficYield({x:0,z:0},{x:0,z:-5},0,1), 1);
  assert.equal(pedestrianTrafficYield({x:0,z:0},{x:4,z:5},0,1), 1);
});

test('city traffic evaluates every visible pedestrian when choosing speed', () => {
  assert.ok(html.includes('for(const q of peds)if(q.g.visible)go=Math.min(go,pedestrianTrafficYield(p,q.g.position,hx,hz))'));
  assert.ok(!html.includes('...peds.filter(q=>q.go)'));
});

test('pedestrians have varied walking pace and occasional natural pauses', () => {
  const pauseMatch = html.match(/function pedestrianPauseDuration\(roll\)\{[^\n]+\}/);
  assert.ok(pauseMatch, 'pedestrian pause helper exists');
  const pauseDuration = new Function(pauseMatch[0] + '; return pedestrianPauseDuration;')();
  assert.equal(pauseDuration(0.5), 0);
  assert.equal(pauseDuration(0), 1.2);
  assert.ok(pauseDuration(0.06) > 2);
  const paceMatch = html.match(/pace:(.+?),role:pedestrianRoleFor\(n\)/);
  assert.ok(paceMatch, 'pedestrian pace must include its role multiplier');
  const pedestrianPaceFor = new Function('n', 'return ' + paceMatch[1]);
  const rolePaces = Array.from({ length: 5 }, (_, n) => pedestrianPaceFor(n));
  assert.equal(new Set(rolePaces).size, 5, 'the five roles should have distinct walking paces');
  assert.ok(html.includes('if(q.pause>0){q.pause=Math.max(0,q.pause-dt);walk=0}'));
});


const fleetScaleMatch = html.match(/function fleetModelScale\(size,isBus=false\)\{.*\}/);
const fleetWheelMatch = html.match(/function isFleetWheelNode\(name\)\{.*\}/);
assert.ok(fleetScaleMatch && fleetWheelMatch, 'game source must define fleet model sizing and wheel-node helpers');
const fleetModelScale = new Function(fleetScaleMatch[0] + '; return fleetModelScale;')();
const isFleetWheelNode = new Function(fleetWheelMatch[0] + '; return isFleetWheelNode;')();

test('city bus GLB is fitted to the traffic bus dimensions', () => {
  const scale = fleetModelScale({x:2.89,y:3.1,z:12.4}, true);
  assert.ok(scale > 0 && scale < 1);
  assert.ok(Math.abs(2.89*scale-2.65)<1e-8 || Math.abs(12.4*scale-10.2)<1e-8 || Math.abs(3.1*scale-2.9)<1e-8);
});

test('car GLB models fit the existing traffic vehicle envelope', () => {
  const scale = fleetModelScale({x:1.88,y:1.45,z:4.76}, false);
  assert.ok(scale > 0);
  assert.ok(1.88*scale <= 2.3 + 1e-8);
  assert.ok(4.76*scale <= 5.2 + 1e-8);
  assert.ok(1.45*scale <= 2.05 + 1e-8);
});

test('fleet wheel detection accepts named wheel pivots only', () => {
  assert.equal(isFleetWheelNode('Wheel_FL'), true);
  assert.equal(isFleetWheelNode('wheel_RR'), true);
  assert.equal(isFleetWheelNode('Body'), false);
  assert.equal(isFleetWheelNode(''), false);
  assert.equal(isFleetWheelNode(null), false);
});

test('traffic fleet uses the verified CC0 GLB model endpoints', () => {
  for (const model of ['sedan','hatchback','suv','sports_car','taxi','van']) {
    assert.ok(html.includes('/files/glb/' + model + '.glb'), 'missing fleet model URL: ' + model);
  }
  assert.ok(html.includes('https://tevy.dev/models/city-bus/v1/lod0.glb'));
  assert.ok(html.includes('vehicle.body.add(root)'));
  assert.ok(html.includes('vehicle.externalModel=true'));
});


test('failed external GLB loads are evicted from cache so a later attempt can retry', () => {
  assert.ok(html.includes('request.catch(()=>{if(fleetCache.get(file)===request)fleetCache.delete(file)}'));
});

test('player and pedestrian characters keep four animated limb pivots after visual detailing', () => {
  assert.ok(html.includes('function person(shirt,pants){'));
  assert.ok(html.includes('Four animated limb pivots stay in the same order'));
  assert.ok(html.includes('limbs.push(l)'));
  assert.ok(html.includes('limbs.forEach(mergeParts);mergeParts(g);scene.add(g);return{g,limbs}'));
});

test('player character includes visible face and clothing details', () => {
  assert.ok(html.includes('const faceWhite=M('));
  assert.ok(html.includes('add(sph,faceWhite,x,2.225,.235)'));
  assert.ok(html.includes('Hoodie collar, front zip and pocket seams'));
  assert.ok(html.includes('A small hood volume behind the neck'));
});

test('external GLB wheels do not overwrite wheel references used by reset snapshots', () => {
  assert.ok(html.includes('vehicle.visualWheels=wheels'));
  assert.ok(html.includes('(c.visualWheels||c.wheels).forEach(w=>w.rotation.x+=c.v*dt*2)'));
  assert.ok(!html.includes('vehicle.wheels=wheels'));
});

test('external vehicle models are validated before built-in visuals are hidden', () => {
  const validate = html.indexOf("if(!isBus&&wheels.length<4)throw new Error('Vehicle model needs four named wheel pivots:");
  const hide = html.indexOf('vehicle.body.children.forEach(o=>{o.visible=false})');
  assert.ok(validate >= 0 && hide > validate);
  assert.ok(html.includes('if(!Number.isFinite(scale)||scale<=0)throw new Error'));
  assert.ok(html.includes('if(wheels.length>=4)vehicle.wheels?.forEach(o=>{o.visible=false})'));
});


test('player car wheels extend visibly beyond the body shell', () => {
  assert.ok(html.includes('tyreG=new THREE.TorusGeometry(.38,.15,14,30).rotateY(PI/2)'));
  assert.ok(html.includes('for(const x of[-1.23,1.23])'));
  assert.ok(html.includes('h.position.set(x,r+.025,z)'));
  assert.ok(html.includes('lipG=new THREE.TorusGeometry(.32,.026,7,30).rotateY(PI/2)'));
});


test('mobile HUD has a dedicated portrait-first layout with safe-area spacing', () => {
  assert.ok(html.includes('@media (pointer:coarse) and (orientation:portrait)'));
  assert.ok(html.includes('body.t #map{top:calc(10px + env(safe-area-inset-top,0px))'));
  assert.ok(html.includes('body.t .tb[data-k="KeyW"]'));
  assert.ok(html.includes('body.t #joy{left:18px;bottom:calc(22px + env(safe-area-inset-bottom,0px))'));
  assert.ok(html.includes('@media (pointer:coarse) and (orientation:landscape)'));
});



const footprintMatch = html.match(/function buildingFootprint\(w,d,cut\)\{[\s\S]*?\n\}/);
test('building footprint cuts corners instead of using a plain rectangle', () => {
  assert.ok(footprintMatch, 'game source must define a chamfered building footprint');
  const buildingFootprint = new Function(footprintMatch[0] + '; return buildingFootprint;')();
  const points = buildingFootprint(20, 12, 1);
  assert.equal(points.length, 8);
  assert.ok(points.every(([x,z]) => Math.abs(x) <= 10 && Math.abs(z) <= 6));
  assert.ok(points.some(([x,z]) => Math.abs(x) < 10 && Math.abs(z) === 6));
  assert.ok(points.some(([x,z]) => Math.abs(x) === 10 && Math.abs(z) < 6));
});

const buildIndexMatch = html.match(/function buildSolidIndex\(solids,cellSize=32\)\{[\s\S]*?\n\}/);
const queryIndexMatch = html.match(/function querySolidIndex\(index,x,z,r=0\)\{[\s\S]*?\n\}/);
test('spatial solid index finds colliders that touch a cell boundary', () => {
  assert.ok(buildIndexMatch && queryIndexMatch, 'game source must define spatial solid indexing helpers');
  const buildSolidIndex = new Function(buildIndexMatch[0] + '; return buildSolidIndex;')();
  const querySolidIndex = new Function(queryIndexMatch[0] + '; return querySolidIndex;')();
  const near = {a:9,b:12,c:-1,d:1};
  const far = {a:25,b:27,c:25,d:27};
  const index = buildSolidIndex([near,far],10);
  assert.deepEqual(querySolidIndex(index,8.5,0,.75),[near]);
  assert.deepEqual(querySolidIndex(index,100,100,1),[]);
});
test('spatial solid index returns a wide collider only once', () => {
  assert.ok(buildIndexMatch && queryIndexMatch, 'game source must define spatial solid indexing helpers');
  const buildSolidIndex = new Function(buildIndexMatch[0] + '; return buildSolidIndex;')();
  const querySolidIndex = new Function(queryIndexMatch[0] + '; return querySolidIndex;')();
  const wide = {a:-5,b:25,c:-5,d:25};
  const index = buildSolidIndex([wide],10);
  const found = querySolidIndex(index,8,8,4);
  assert.equal(found.length,1);
  assert.equal(found[0],wide);
});

const qualityMatch = html.match(/function qualityProfile\(quality,isTouch,dpr\)\{[\s\S]*?\n\}/);
test('medium and high quality cap GPU cost without disabling desktop shadows', () => {
  assert.ok(qualityMatch, 'game source must define a quality profile');
  const qualityProfile = new Function(qualityMatch[0] + '; return qualityProfile;')();
  const mediumTouch = qualityProfile(1,true,3);
  const highTouch = qualityProfile(2,true,3);
  const highDesktop = qualityProfile(2,false,2);
  assert.equal(mediumTouch.pixelRatio,.9);
  assert.equal(mediumTouch.shadowMapSize,512);
  assert.equal(highTouch.pixelRatio,1.05);
  assert.equal(highTouch.shadowMapSize,1024);
  assert.equal(highDesktop.pixelRatio,1.6);
  assert.equal(highDesktop.shadowMapSize,1024);
  assert.equal(highTouch.shadows,true);
  assert.equal(highTouch.antialias,false);
});
test('low quality avoids expensive shadows and multisample antialiasing', () => {
  assert.ok(qualityMatch, 'game source must define a quality profile');
  const qualityProfile = new Function(qualityMatch[0] + '; return qualityProfile;')();
  const low = qualityProfile(0,true,3);
  assert.equal(low.shadows,false);
  assert.equal(low.antialias,false);
  assert.equal(low.pixelRatio,.75);
});

test('collision and camera obstruction checks use nearby spatial candidates', () => {
  assert.ok(html.includes('for(const s of querySolidIndex(solidIndex,p.x,p.z,r))'));
  assert.ok(html.includes('querySolidIndex(solidIndex,x,z,2).some('));
  assert.ok(html.includes('const solidIndex=buildSolidIndex(solids,32);flush()'));
});

test('GLTF fleet loader enables KTX2 and Meshopt decoding for the city bus', () => {
  assert.ok(html.includes("import { KTX2Loader } from 'https://cdn.jsdelivr.net/npm/three@0.180.0/examples/jsm/loaders/KTX2Loader.js'"));
  assert.ok(html.includes("import { MeshoptDecoder } from 'https://cdn.jsdelivr.net/npm/three@0.180.0/examples/jsm/libs/meshopt_decoder.module.js'"));
  assert.ok(html.includes('.detectSupport(renderer)'));
  assert.ok(html.includes('setKTX2Loader(ktx2Loader).setMeshoptDecoder(MeshoptDecoder)'));
});

test('bus keeps fallback wheels when its external model has no named wheel pivots', () => {
  assert.ok(html.includes("if(!isBus&&wheels.length<4)"));
  assert.ok(html.includes('if(wheels.length>=4)vehicle.wheels?.forEach(o=>{o.visible=false})'));
});

test('expanded districts include covered bus stop shelters', () => {
  assert.ok(html.includes('Covered bus stops add a visible public-transport layer'));
  assert.ok(html.includes('for(let ri=0;ri<roads.length;ri++)for(const t of[-120,0,120])'));
  assert.ok(html.includes('inst(unit,stopGlass'));
  assert.ok(html.includes('inst(unit,stopSeat'));
});

test('buildings include rooftop service details and residential balconies', () => {
  assert.ok(html.includes('Rooftop service equipment and parapets'));
  assert.ok(html.includes('Residential balconies with slim rails'));
  assert.ok(html.includes('const floors=Math.max(1,Math.floor((h-5)/3.8))'));
  assert.ok(html.includes('inst(unit,balcony'));
  assert.ok(html.includes('inst(unit,rail'));
});

test('expanded city world has a 7-by-7 block grid and eight connected road axes', () => {
  assert.ok(html.includes('const roads=[-210,-150,-90,-30,30,90,150,210]'));
  assert.ok(html.includes('for(let i=-3;i<=3;i++)for(let j=-3;j<=3;j++)'));
  assert.ok(html.includes('box(520,1,520,0x4c6b3c'));
  assert.ok(html.includes('for(const s of[-226,226])'));
  assert.ok(html.includes('mc.fillRect(r-7,-217,14,434)'));
  assert.ok(html.includes('roads[n%roads.length]'));
  assert.ok(html.includes('roads[Math.random()*roads.length|0]'));
});

test('building shells use a shared chamfered instanced geometry and varied roof crowns', () => {
  assert.ok(html.includes('function buildingShellGeometry()'));
  assert.ok(html.includes('const buildingGeo=buildingShellGeometry()'));
  assert.ok(html.includes('inst(buildingGeo,m,x,h/2,z,w,h,d)'));
  assert.ok(html.includes('inst(buildingGeo,m,crownX,h+crownH/2,crownZ,crownW,crownH,crownD)'));
  assert.ok(html.includes('const buildingMaterials=new Map()'));
});

test('portrait minimap is larger and renders at a higher backing resolution', () => {
  assert.ok(html.includes('<canvas class="p" id="map" width="360" height="360">'));
  assert.ok(html.includes('const mapScale=mc.width/140'));
  assert.ok(html.includes('mc.setTransform(mapScale,0,0,mapScale,0,0)'));
  assert.ok(html.includes('width:clamp(152px,40vw,180px);height:clamp(152px,40vw,180px)'));
});

test('failed external model files are visible in the HUD diagnostic', () => {
  assert.ok(html.includes('const fleetLoadedFiles=new Set(),fleetFailedFiles=new Set()'));
  assert.ok(html.includes('fleetFailedFiles.add(file)'));
  assert.ok(html.includes('fleetLoadedFiles.add(file)'));
  assert.ok(html.includes("' · GLB: '+fleetFailedFiles.size+' ошибок'"));
});


test('instanced scene batches upload matrices and compute culling bounds', () => {
  assert.ok(html.includes('o.instanceMatrix.needsUpdate=true'));
  assert.ok(html.includes('o.computeBoundingBox();o.computeBoundingSphere()'));
});


test('expanded city has a hospital landmark with a readable sign and ambulance bay', () => {
  assert.ok(html.includes("civicSign('БОЛЬНИЦА'"));
  assert.ok(html.includes('if(i===0&&j===-2)'));
  assert.ok(html.includes('hospitalBoard'));
  assert.ok(html.includes('solid(cx,cz+9,16,4)'));
  assert.ok(html.includes('0xe84a4a'));
});

test('expanded city has a school landmark and a marked outdoor sports court', () => {
  assert.ok(html.includes("civicSign('ШКОЛА'"));
  assert.ok(html.includes('if(i===-1&&j===1)'));
  assert.ok(html.includes('schoolBoard'));
  assert.ok(html.includes('box(31,.12,13,0x397c53'));
  assert.ok(html.includes('0xf5f5f0,cx,.22,cz+14'));
});

test('expanded city includes a fuel station with canopy, pumps and collision bounds', () => {
  assert.ok(html.includes("civicSign('АЗС  •  LAST CITY'"));
  assert.ok(html.includes('if(i===-3&&j===0)'));
  assert.ok(html.includes('fuelBoard'));
  assert.ok(html.includes('box(19,.65,13,0x35424b'));
  assert.ok(html.includes('solid(cx+x,cz-3,1.9,1.9)'));
});

test('expanded city includes a marked parking lot with lighting and a readable sign', () => {
  assert.ok(html.includes("civicSign('P  •  ПАРКОВКА'"));
  assert.ok(html.includes('if(i===3&&j===0)'));
  assert.ok(html.includes('parkingBoard'));
  assert.ok(html.includes('box(42,.16,34,0x343a40'));
  assert.ok(html.includes('box(.16,.035,8,0xf2f1e9'));
  assert.ok(html.includes('solid(cx+x,cz+z,.6,.6)'));
});


test('commercial district includes a dedicated market storefront with a readable sign and canopy', () => {
  assert.ok(html.includes("civicSign('МАРКЕТ 24/7'"));
  assert.ok(html.includes('if(i===1&&j===1){'));
  assert.ok(html.includes('inst(unit,marketBoard,cx,5.8,cz+7.35,18,1.9,.24)'));
  assert.ok(html.includes('box(25,.42,3.2,0x176044'));
  assert.ok(html.includes('box(4.8,2.15,.06,0x9bd8ef'));
  assert.ok(html.includes('solid(cx,cz-2,28,18)'));
});


test('pedestrians have names and can open branching conversations', () => {
  assert.ok(html.includes("npcNames=['Арман','Данияр','Алия'"));
  assert.ok(html.includes('function nearestNPC(max=3.6)'));
  assert.ok(html.includes('function talkToNPC(q)'));
  assert.ok(html.includes("['Как дела?'"));
  assert.ok(html.includes("['Что интересного рядом?'"));
  assert.ok(html.includes("['Как добраться до центра?'"));
});

test('NPC-owned traffic and parked vehicles can be taken and driven', () => {
  assert.ok(html.includes('function nearestStealable(max=5.2)'));
  assert.ok(html.includes('function createCarOwner(c)'));
  assert.ok(html.includes('function stealVehicle(c)'));
  assert.ok(html.includes('c.stolen=true'));
  assert.ok(html.includes('c.i=-1;c.acc=4.4'));
  assert.ok(html.includes('stolenCars.push(c)'));
  assert.ok(html.includes('if(!c.g.visible||c.stolen)continue'));
  assert.ok(html.includes('if(c.stolen){P.car=c;P.g.visible=false'));
});

test('city ambience adds a quiet ambient bed and occasional bird calls', () => {
  assert.ok(html.includes('cityBed=noiseSrc(620,0)'));
  assert.ok(html.includes('cityBed.g.gain.setTargetAtTime(S.sound&&!paused ? .032 : 0'));
  assert.ok(html.includes('birdAt=t+7+Math.random()*8'));
  assert.ok(html.includes('beep(1750+Math.random()*650'));
});

test('resetting the world removes temporary car owners and clears stolen vehicles', () => {
  assert.ok(html.includes('stolenOwners.forEach(q=>{scene.remove(q.g)'));
  assert.ok(html.includes('stolenOwners.length=0;stolenCars.length=0'));
});


const healthMatch = html.match(/function damagePlayerHealth\(currentHealth,impactDamage\)\{[^\n]+\}/);
assert.ok(healthMatch, 'game source must define damagePlayerHealth');
const damagePlayerHealth = new Function(healthMatch[0] + '; return damagePlayerHealth;')();

test('player health decreases from impact damage and cannot go below zero', () => {
  assert.equal(damagePlayerHealth(100, 25), 75);
  assert.equal(damagePlayerHealth(12, 25), 0);
  assert.equal(damagePlayerHealth(100, 0), 100);
});

test('invalid player health and impact values are safely normalized', () => {
  assert.equal(damagePlayerHealth(Number.NaN, 10), 90);
  assert.equal(damagePlayerHealth(40, Number.NaN), 40);
  assert.equal(damagePlayerHealth(-20, 5), 0);
});

test('player death opens a dedicated screen and requires a deliberate hospital respawn', () => {
  assert.ok(html.includes("UI.open('ВЫ ПОГИБЛИ'"));
  assert.ok(html.includes("['Возродиться в больнице',()=>respawnPlayer()]"));
  assert.ok(html.includes('function respawnPlayer()'));
  assert.ok(html.includes('P.dead=true'));
  assert.ok(html.includes('P.dead=false;P.invuln=2.5'));
  assert.ok(html.includes('if(P.dead)return;'));
});

test('moving NPC traffic can damage the player on foot', () => {
  assert.ok(html.includes("if(!P.car&&c.v>8&&dist(p,pos())<2.3){hurt((c.v-6)*2.2)"));
  assert.ok(html.includes('P.invuln=1.05'));
});

test('death screen cannot be dismissed before the player chooses to respawn', () => {
  assert.ok(html.includes('close(){if(P.dead)return;paused=false'));
  assert.ok(html.includes('main(){if(P.dead)return;this.open(\'LAST CITY\''));
});


const wantedLevelMatch = html.match(/function wantedLevelAfter\(current,added=1\)\{[^\n]+\}/);
assert.ok(wantedLevelMatch, 'game source must define wantedLevelAfter');
const wantedLevelAfter = new Function(wantedLevelMatch[0] + '; return wantedLevelAfter;')();

test('wanted level rises after theft and is capped at three stars', () => {
  assert.equal(wantedLevelAfter(0), 1);
  assert.equal(wantedLevelAfter(1), 2);
  assert.equal(wantedLevelAfter(2), 3);
  assert.equal(wantedLevelAfter(3), 3);
});

test('wanted level helper safely normalizes invalid inputs', () => {
  assert.equal(wantedLevelAfter(Number.NaN), 1);
  assert.equal(wantedLevelAfter(1, Number.NaN), 1);
  assert.equal(wantedLevelAfter(-8, 2), 2);
});

const wantedTimerMatch = html.match(/function wantedTimerAfter\(timer,dt,spotted\)\{[^\n]+\}/);
assert.ok(wantedTimerMatch, 'game source must define wantedTimerAfter');
const wantedTimerAfter = new Function(wantedTimerMatch[0] + '; return wantedTimerAfter;')();

test('wanted timer pauses and receives a short grace period while police can see the player', () => {
  assert.equal(wantedTimerAfter(2, 1, true), 7);
  assert.equal(wantedTimerAfter(12, 1, true), 12);
});

test('wanted timer counts down after the player leaves the police search area', () => {
  assert.equal(wantedTimerAfter(12, 4, false), 8);
  assert.equal(wantedTimerAfter(2, 5, false), 0);
});

const roadPointMatch = html.match(/function nearestPoliceRoadPoint\(point,axes\)\{[^\n]+\}/);
const policeRouteMatch = html.match(/function buildPoliceRoute\(start,target,axes\)\{[\s\S]*?\n\}/);
assert.ok(roadPointMatch && policeRouteMatch, 'police route helpers must exist');
const buildPoliceRoute = new Function(
  roadPointMatch[0] + '\n' + policeRouteMatch[0] + '; return buildPoliceRoute;'
)();

test('police route follows road intersections and approaches along a road axis', () => {
  const axes = [-90,-30,30,90];
  const route = buildPoliceRoute({x:-90,z:-90},{x:0,z:0},axes);
  assert.deepEqual(route, [{x:-30,z:-90},{x:-30,z:-30},{x:-30,z:0}]);
  assert.ok(route.every(p => axes.includes(p.x) || axes.includes(p.z)));
});

test('police route handles a target on the same road without inventing a detour', () => {
  const axes = [-90,-30,30,90];
  const route = buildPoliceRoute({x:-30,z:-90},{x:20,z:-90},axes);
  assert.deepEqual(route, [{x:30,z:-90},{x:20,z:-90}]);
});

test('police patrol cars, pursuit, lights and wanted HUD are integrated into the game loop', () => {
  assert.ok(html.includes('function createPoliceUnit(points,index)'));
  assert.ok(html.includes('const policeUnits=['));
  assert.ok(html.includes('function policeUpdate(dt)'));
  assert.ok(html.includes('movePoliceVehicle(unit,target,Math.max(13+wantedLevel*2.2,P.car?P.car.max*.62:0),dt)'));
  assert.ok(html.includes('unit.policeLights[0].emissiveIntensity'));
  assert.ok(html.includes("$('wanted').textContent=wantedLevel"));
  assert.ok(html.includes('policeUnits.forEach(c=>dot(c.g.position'));
  assert.ok(html.includes('all.push(...cars,...traffic,...parked,...policeUnits)'));
});

test('taking an NPC vehicle raises wanted level and police react to nearby pedestrians', () => {
  assert.ok(html.includes('stolenCars.push(c);createCarOwner(c);raiseWantedLevel()'));
  assert.ok(html.includes('if(wantedLevel>0){let officer=null,officerDistance=28'));
  assert.ok(html.includes('ang=Math.atan2(x-officer.g.position.x,z-officer.g.position.z);walk=0'));
});

test('police siren audio only plays while a responding unit is nearby', () => {
  assert.ok(html.includes('wantedLevel>0&&!paused&&S.sound&&t>policeAudioAt'));
  assert.ok(html.includes('unit.responding&&dist(unit.g.position,pos())<120'));
});


const trafficFineMatch = html.match(/function trafficFineFor\(speedKmh,limitKmh,priorOffences=0\)\{[^\n]+\}/);
assert.ok(trafficFineMatch, 'game source must define trafficFineFor');
const trafficFineFor = new Function(trafficFineMatch[0] + '; return trafficFineFor;')();

test('small first speeding offence becomes a warning, repeat speeding receives a fine', () => {
  assert.equal(trafficFineFor(65, 60, 0), 0);
  assert.equal(trafficFineFor(75, 60, 0), 0);
  assert.equal(trafficFineFor(75, 60, 1), 75);
});

test('traffic fines scale with excess speed and repeated offences', () => {
  assert.equal(trafficFineFor(85, 60, 0), 140);
  assert.equal(trafficFineFor(105, 60, 0), 350);
  assert.equal(trafficFineFor(90, 60, 3), 492);
});

test('traffic fine calculation safely normalizes invalid values', () => {
  assert.equal(trafficFineFor(Number.NaN, 60, 0), 0);
  assert.equal(trafficFineFor(90, Number.NaN, 0), 0);
  assert.equal(trafficFineFor(90, 60, Number.NaN), 240);
  assert.equal(trafficFineFor(20, 60, 0), 0);
});

const paymentMatch = html.match(/function trafficPaymentAfter\(balance,fine\)\{[^\n]+\}/);
assert.ok(paymentMatch, 'game source must define trafficPaymentAfter');
const trafficPaymentAfter = new Function(paymentMatch[0] + '; return trafficPaymentAfter;')();

test('traffic citation payment debits the exact fine without allowing a negative balance', () => {
  assert.deepEqual(trafficPaymentAfter(500, 150), { paid: true, balance: 350 });
  assert.deepEqual(trafficPaymentAfter(100, 150), { paid: false, balance: 100 });
  assert.deepEqual(trafficPaymentAfter(0, 0), { paid: true, balance: 0 });
});

test('traffic enforcement uses police proximity and a sustained speeding check', () => {
  assert.ok(html.includes('function trafficEnforcementUpdate(dt)'));
  assert.ok(html.includes('function resolveTrafficCitation()'));
  assert.ok(html.includes('speedingTimer'));
  assert.ok(html.includes('trafficStop'));
  assert.ok(html.includes('function trafficSpeedLimitAt(point)'));
});

test('traffic citations and total fines are stored in the existing save data', () => {
  assert.ok(html.includes('trafficViolations:0'));
  assert.ok(html.includes('finePaid:0'));
  assert.ok(html.includes('s.trafficViolations=num('));
  assert.ok(html.includes('s.finePaid=num('));
  assert.ok(html.includes('S.trafficViolations++'));
  assert.ok(html.includes('S.finePaid+='));
});

test('the player can view the persistent traffic record from the game menu', () => {
  assert.ok(html.includes('ШТРАФЫ И ПРАВИЛА'));
  assert.ok(html.includes('Оплачено штрафов'));
  assert.ok(html.includes('Нарушений'));
});


const speedFineMatch = html.match(/function trafficFineForSpeed\(speedKmh\)\{[^\n]+\}/);
assert.ok(speedFineMatch, 'game source must define trafficFineForSpeed(speedKmh)');
const trafficFineForSpeed = new Function(speedFineMatch[0] + '; return trafficFineForSpeed;')();

test('speeding fines use clear city-speed brackets', () => {
  assert.equal(trafficFineForSpeed(89), 0);
  assert.equal(trafficFineForSpeed(90), 100);
  assert.equal(trafficFineForSpeed(109), 100);
  assert.equal(trafficFineForSpeed(110), 200);
  assert.equal(trafficFineForSpeed(129), 200);
  assert.equal(trafficFineForSpeed(130), 350);
});

test('speeding fine calculation safely handles invalid and extreme values', () => {
  assert.equal(trafficFineForSpeed(Number.NaN), 0);
  assert.equal(trafficFineForSpeed(-20), 0);
  assert.equal(trafficFineForSpeed(Number.POSITIVE_INFINITY), 0);
});

const policeFineMatch = html.match(/function policeFineAmount\(level,speedFine=0\)\{[^\n]+\}/);
assert.ok(policeFineMatch, 'game source must define policeFineAmount(level, speedFine)');
const policeFineAmount = new Function(policeFineMatch[0] + '; return policeFineAmount;')();

test('police fine combines a speeding ticket with the current wanted level', () => {
  assert.equal(policeFineAmount(0, 100), 100);
  assert.equal(policeFineAmount(1, 0), 250);
  assert.equal(policeFineAmount(2, 100), 550);
  assert.equal(policeFineAmount(3, 350), 1050);
});

test('police fines clamp wanted level and reject invalid ticket values', () => {
  assert.equal(policeFineAmount(99, 0), 700);
  assert.equal(policeFineAmount(-5, 100), 100);
  assert.equal(policeFineAmount(1, Number.NaN), 250);
});

const wantedFineMatch = html.match(/function wantedLevelAfterFine\(level\)\{[^\n]+\}/);
assert.ok(wantedFineMatch, 'game source must define wantedLevelAfterFine(level)');
const wantedLevelAfterFine = new Function(wantedFineMatch[0] + '; return wantedLevelAfterFine;')();

test('paying a police fine reduces the wanted level by one star', () => {
  assert.equal(wantedLevelAfterFine(0), 0);
  assert.equal(wantedLevelAfterFine(1), 0);
  assert.equal(wantedLevelAfterFine(2), 1);
  assert.equal(wantedLevelAfterFine(3), 2);
});

const stopAllowedMatch = html.match(/function policeStopAllowed\(distance,playerSpeed,movementInput\)\{[^\n]+\}/);
assert.ok(stopAllowedMatch, 'game source must define policeStopAllowed');
const policeStopAllowed = new Function(stopAllowedMatch[0] + '; return policeStopAllowed;')();

test('police interaction requires a nearby officer and a stopped player', () => {
  assert.equal(policeStopAllowed(8, 0, 0), true);
  assert.equal(policeStopAllowed(12, 2.4, 0), true);
  assert.equal(policeStopAllowed(12.1, 0, 0), false);
  assert.equal(policeStopAllowed(8, 2.6, 0), false);
  assert.equal(policeStopAllowed(8, 0, .2), false);
});

const speedingStopMatch = html.match(/function speedingStopReady\(speedKmh,patrolDistance,elapsed,cooldown=0,minimumSpeed=90\)\{[^\n]+\}/);
assert.ok(speedingStopMatch, 'game source must define speedingStopReady');
const speedingStopReady = new Function(speedingStopMatch[0] + '; return speedingStopReady;')();

test('speeding requires a sustained violation near a patrol and no active cooldown', () => {
  assert.equal(speedingStopReady(89, 20, 2, 0), false);
  assert.equal(speedingStopReady(90, 55, 1.5, 0), true);
  assert.equal(speedingStopReady(110, 56, 2, 0), false);
  assert.equal(speedingStopReady(110, 20, 1.49, 0), false);
  assert.equal(speedingStopReady(110, 20, 2, .1), false);
});

test('police stop supports paying, a one-time warning and refusing the fine', () => {
  assert.ok(html.includes('function policeStopMenu()'));
  assert.ok(html.includes('Оплатить штраф'));
  assert.ok(html.includes('Попросить предупреждение'));
  assert.ok(html.includes('warningUsed'));
  assert.ok(html.includes('Отказаться и уехать'));
  assert.ok(html.includes('trafficStopRequested'));
  assert.ok(html.includes('function nearestRespondingOfficer'));
});

test('speeding summons a nearby patrol and adds a stop action to the HUD', () => {
  assert.ok(html.includes('speedingStopReady(speedKmh,nearestPatrolDistance,speedingTimer,fineCooldown,minimumSpeed)'));
  assert.ok(html.includes('trafficStopRequested=true'));
  assert.ok(html.includes('policeUpdate(dt)'));
  assert.ok(html.includes('Поговорить с полицейским'));
  assert.ok(html.includes('Остановитесь, чтобы поговорить с полицией'));
});

test('police stop state is cleared when the world resets', () => {
  assert.ok(html.includes('trafficStopRequested=false;trafficFine=0;trafficStopReason='));
});

test('speeding detection respects road-specific limits and first-offence tolerance', () => {
  const match = html.match(/function speedingStopReady\(speedKmh,patrolDistance,elapsed,cooldown=0,minimumSpeed=90\)\{[^\n]+\}/);
  assert.ok(match, 'speedingStopReady must accept a road-specific threshold');
  const ready = new Function(match[0] + '; return speedingStopReady;')();
  assert.equal(ready(67, 20, 2, 0, 68), false);
  assert.equal(ready(68, 20, 1.5, 0, 68), true);
  assert.equal(ready(43, 20, 1.5, 0, 43), true);
  assert.equal(ready(90, 20, 1.5, 0, 68), true);
  assert.ok(html.includes('minimumSpeed=speedLimit+8'));
});


test('mobile HUD keeps portrait and landscape layouts instead of overriding them globally', () => {
  assert.ok(html.includes('body.t .tb[data-k="KeyH"]{right:94px;bottom:calc(154px'));
  assert.ok(html.includes('body.t .tb[data-k="KeyH"]{right:84px;bottom:calc(138px'));
  assert.ok(html.includes('body.t #mis{top:calc(8px + env(safe-area-inset-top,0px))'));
  assert.ok(!html.includes('style="right:100px;bottom:180px"'));
  assert.ok(!html.includes('body.t #mis{top:calc(250px + env(safe-area-inset-top,0px))}'));
  assert.ok(!html.includes('body.t #spd{bottom:auto;right:auto;left:10px;top:142px}'));
});

test('mobile touch buttons receive their positions from responsive CSS', () => {
  for (const key of ['KeyH','KeyE','Space','KeyW','KeyS']) {
    assert.ok(html.includes('data-k="' + key + '"'));
  }
  assert.ok(!html.includes('style="right:20px;bottom:180px"'));
  assert.ok(!html.includes('body.t .tb{bottom:calc(20px + env(safe-area-inset-bottom,0px))}'));
});

test('failed service payment does not eject the player or continue to another interaction', () => {
  assert.ok(html.includes("}return UI.say('Не хватает денег: нужно $'+n)}if(P.car)return exit();"));
});


test('low graphics keeps nearby parked vehicles visible and available to approach', () => {
  assert.ok(html.includes('function updateParkedVisibility()'));
  assert.ok(html.includes('parked.map(c=>({c,d:dist(p,c.g.position)}))'));
  assert.ok(html.includes('.slice(0,2)'));
  assert.ok(html.includes('c.g.visible=P.car===c||!low||visible.has(c)'));
  assert.ok(html.includes('updateParkedVisibility()}}else press={}'));
});


test('courier activity adds four flexible delivery stops and a timed reward', () => {
  assert.ok(html.includes("{n:'Курьер',c:0xffb35c,s:V(-22,-18),pay:850,any:1,t:130"));
  assert.ok(html.includes("p:[V(-120,60),V(120,-60),V(60,150),V(-150,-120)],d:'Развезите посылки по четырём адресам'"));
});

test('hiding the game tab pauses play, clears held input and saves progress', () => {
  assert.ok(html.includes("document.addEventListener('visibilitychange'"));
  assert.ok(html.includes("addEventListener('blur',()=>{if(!paused&&!P.dead)UI.main()"));
  assert.ok(html.includes("if(document.hidden){if(!paused&&!P.dead)UI.main()"));
  assert.ok(html.includes('for(const k in keys)keys[k]=0;resetTouchInput();press={};Save.write()'));
});


const npcDialogueMatch = html.match(/function npcDialogue\(q,topic\)\{[^\n]+\}/);
assert.ok(npcDialogueMatch, 'game source must define npcDialogue(q, topic)');
const npcDialogue = new Function('return (' + npcDialogueMatch[0] + ')')();

test('NPC dialogue is deterministic but differs between residents', () => {
  const names = ['Алексей', 'Мария', 'Данияр', 'Ирина', 'Тимур', 'София'];
  const replies = names.map(name => npcDialogue({ name }, 'greeting'));
  assert.ok(new Set(replies).size > 1, 'different residents should not all repeat the same greeting');
  assert.equal(npcDialogue({ name: names[0] }, 'greeting'), replies[0], 'same resident should keep a consistent personality');
});

test('NPC car owners receive context-aware dialogue', () => {
  const owner = npcDialogue({ name: 'Алексей', ownerCar: true }, 'greeting');
  const resident = npcDialogue({ name: 'Алексей' }, 'greeting');
  assert.notEqual(owner, resident);
});

test('NPC dialogue safely falls back for unknown topics and missing names', () => {
  assert.equal(npcDialogue({}, 'unknown'), npcDialogue({}, 'greeting'));
  assert.equal(typeof npcDialogue({ name: 'Житель' }, 'farewell'), 'string');
});


const pedestrianLookMatch = html.match(/function pedestrianLookAngle\(npcX,npcZ,playerX,playerZ,currentAngle,range=7\)\{[^\n]+\}/);
assert.ok(pedestrianLookMatch, 'game source must define pedestrianLookAngle');
const pedestrianLookAngle = new Function('return (' + pedestrianLookMatch[0] + ')')();

test('pedestrians look toward a nearby player on foot', () => {
  const angle = pedestrianLookAngle(0, 0, 0, 3, 1.2);
  assert.equal(angle, 0);
});

test('pedestrians keep their route heading when the player is far away', () => {
  assert.equal(pedestrianLookAngle(0, 0, 0, 12, 1.2), 1.2);
});

test('pedestrian look direction remains finite at overlapping positions', () => {
  assert.ok(Number.isFinite(pedestrianLookAngle(1, 1, 1, 1, 2.4)));
});


const pedestrianRoleMatch = html.match(/function pedestrianRoleFor\(index\)\{[^\n]+\}/);
const pedestrianActivityMatch = html.match(/function pedestrianActivityAt\(role,time\)\{[^\n]+\}/);
const pedestrianRolePauseMatch = html.match(/function pedestrianPauseForRole\(role,time,roll\)\{[^\n]+\}/);
assert.ok(pedestrianRoleMatch && pedestrianActivityMatch && pedestrianRolePauseMatch, 'game source must define deterministic pedestrian role and routine helpers');
const pedestrianRoleFor = new Function(pedestrianRoleMatch[0] + '; return pedestrianRoleFor;')();
const pedestrianActivityAt = new Function(pedestrianActivityMatch[0] + '; return pedestrianActivityAt;')();
const pedestrianPauseForRole = new Function('pedestrianActivityAt', 'return (' + pedestrianRolePauseMatch[0] + ')')(pedestrianActivityAt);

test('pedestrians receive a stable mix of distinct city roles', () => {
  assert.deepEqual([0,1,2,3,4,5].map(pedestrianRoleFor), ['commuter','shopper','courier','visitor','local','commuter']);
});

test('pedestrian routines change with the simulated day phase', () => {
  assert.equal(pedestrianActivityAt('commuter', 20), 'commuting');
  assert.equal(pedestrianActivityAt('commuter', 190), 'heading-home');
  assert.equal(pedestrianActivityAt('shopper', 100), 'shopping');
  assert.equal(pedestrianActivityAt('visitor', 100), 'sightseeing');
  assert.equal(pedestrianActivityAt('local', 190), 'strolling');
  assert.equal(pedestrianActivityAt('courier', 190), 'delivering');
});

test('shopper and visitor pauses are more frequent than commuter pauses', () => {
  assert.ok(pedestrianPauseForRole('shopper', 100, .1) > 0);
  assert.ok(pedestrianPauseForRole('visitor', 100, .1) > 0);
  assert.equal(pedestrianPauseForRole('commuter', 100, .1), 0);
  assert.equal(pedestrianPauseForRole('courier', 100, .2), 0);
});

test('role-based pause durations remain bounded and invalid rolls are ignored', () => {
  for (const role of ['commuter','shopper','courier','visitor','local']) {
    const pause = pedestrianPauseForRole(role, 120, .001);
    assert.ok(pause >= 0 && pause <= 3.6);
  }
  assert.equal(pedestrianPauseForRole('shopper', 100, Number.NaN), 0);
  assert.equal(pedestrianPauseForRole('shopper', 100, 1), 0);
});

test('pedestrian actors store role and activity state and use it in the update loop', () => {
  assert.ok(html.includes("role:pedestrianRoleFor(n),activity:'walking'"));
  assert.ok(html.includes("q.activity=pedestrianActivityAt(q.role,T)"));
  assert.ok(html.includes("q.activity=q.role==='courier'?'delivering':'commuting'"));
});
