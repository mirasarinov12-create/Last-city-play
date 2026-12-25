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

test('hospital respawn exits the vehicle and restores the player safely', () => {
  assert.ok(html.includes('P.car.vx=P.car.vz=0;P.car=null;P.g.visible=true'));
  assert.ok(html.includes('P.g.position.set(0,0,0);P.g.rotation.set(0,0,0);P.y=P.vy=0'));
  assert.ok(html.includes('P.respawnFlash=1.6'));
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
  assert.ok(html.includes("addEventListener('blur',()=>{for(const k in keys)keys[k]=0;resetTouchInput()})"));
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
  assert.ok(html.includes('pace:.86+(n%6)*.055'));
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
  const validate = html.indexOf("if(wheels.length<4)throw new Error('Vehicle model needs four named wheel pivots:");
  const hide = html.indexOf('vehicle.body.children.forEach(o=>{o.visible=false})');
  assert.ok(validate >= 0 && hide > validate);
  assert.ok(html.includes('if(!Number.isFinite(scale)||scale<=0)throw new Error'));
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


const qualityProfileMatch = html.match(/function qualityProfile\(quality,dpr=1,scale=1\)\{[^\n]+\}/);
assert.ok(qualityProfileMatch, 'game source must define bounded graphics quality profiles');
const qualityProfile = new Function(qualityProfileMatch[0] + '; return qualityProfile;')();

test('Low, Medium and High graphics profiles have bounded render budgets', () => {
  const low = qualityProfile(0, 3, 1);
  const medium = qualityProfile(1, 3, 1);
  const high = qualityProfile(2, 3, 1);
  assert.equal(low.pixelRatio, 0.9);
  assert.equal(low.shadowEnabled, false);
  assert.equal(medium.pixelRatio, 1.1);
  assert.equal(medium.shadowEnabled, true);
  assert.equal(medium.shadowMapSize, 512);
  assert.equal(high.pixelRatio, 1.4);
  assert.equal(high.shadowMapSize, 1024);
  assert.equal(high.environment, true);
});

const solidIndexMatch = html.match(/function createSolidIndex\(items,cellSize=30\)\{[^\n]+\}/);
assert.ok(solidIndexMatch, 'game source must define a spatial index for static collision rectangles');
const createSolidIndex = new Function(solidIndexMatch[0] + '; return createSolidIndex;')();

test('solid spatial index finds rectangles around negative world coordinates', () => {
  const nearby = {a:-31,b:-29,c:-31,d:-29};
  const distant = {a:28,b:32,c:28,d:32};
  const query = createSolidIndex([nearby, distant], 30);
  assert.deepEqual(query(-30, -30, 1), [nearby]);
});

test('solid spatial index returns a rectangle only once when it spans cells', () => {
  const large = {a:-5,b:35,c:-5,d:35};
  const query = createSolidIndex([large], 30);
  assert.deepEqual(query(15, 15, 15), [large]);
});

const buildingFootprintMatch = html.match(/function buildingFootprint\(width,depth,cut=1\)\{[^\n]+\}/);
assert.ok(buildingFootprintMatch, 'game source must define a chamfered building footprint helper');
const buildingFootprint = new Function(buildingFootprintMatch[0] + '; return buildingFootprint;')();

test('building footprint has eight clipped corners and stays inside requested dimensions', () => {
  const points = buildingFootprint(20, 12, 1.5);
  assert.equal(points.length, 8);
  assert.ok(points.every(([x,z]) => Math.abs(x) <= 10 && Math.abs(z) <= 6));
  assert.ok(points[0][0] < -8);
  assert.equal(points[0][1], -6);
});

test('city buildings use chamfered geometry and cached facade materials', () => {
  assert.ok(html.includes('new THREE.ExtrudeGeometry(shape'));
  assert.ok(html.includes('const buildingMaterials=new Map()'));
  assert.ok(html.includes('buildingMaterial(st,color)'));
  assert.ok(html.includes('const geo=buildingGeometry(w,h,d,'));
  assert.ok(html.includes('roofVariant'));
});

const fleetStatusTextMatch = html.match(/function fleetStatusText\(total,loaded,failed\)\{[^\n]+\}/);
assert.ok(fleetStatusTextMatch, 'game source must define readable vehicle-fleet load status text');
const fleetStatusText = new Function(fleetStatusTextMatch[0] + '; return fleetStatusText;')();

test('fleet status distinguishes successful loads from failed models', () => {
  assert.match(fleetStatusText(7, 7, 0), /7\/7.*загружено/);
  assert.match(fleetStatusText(7, 5, 2), /ошибок: 2/);
});

test('fleet model loading exposes outcomes without removing fallback visuals early', () => {
  assert.ok(html.includes('id="fleetStatus"'));
  assert.ok(html.includes('updateFleetStatus(true,file)'));
  assert.ok(html.includes('updateFleetStatus(false,file,error)'));
  const validation = html.indexOf('if(wheels.length<4)throw new Error');
  const hide = html.indexOf('vehicle.body.children.forEach(o=>{o.visible=false})');
  assert.ok(validation >= 0 && hide > validation);
});

test('mobile mini-map has a larger portrait viewport and a high-resolution backing canvas', () => {
  assert.ok(html.includes('<canvas class="p" id="map" width="256" height="256"></canvas>'));
  assert.ok(html.includes('mc.setTransform(256/140,0,0,256/140,0,0)'));
  assert.match(html, /body\.t #map\{[^}]*width:152px;height:152px/);
  assert.match(html, /body\.t #stat\{[^}]*max-width:calc\(100vw - 176px\)/);
});

test('renderer applies bounded DPR and shadow-map settings from the selected quality profile', () => {
  assert.ok(html.includes('const profile=qualityProfile(S.quality,devicePixelRatio,scale)'));
  assert.ok(html.includes('renderer.shadowMap.enabled=profile.shadowEnabled'));
  assert.ok(html.includes('sun.castShadow=profile.shadowEnabled'));
  assert.ok(html.includes('sun.shadow.mapSize.set(profile.shadowMapSize,profile.shadowMapSize)'));
  assert.ok(html.includes('if(S.quality===2)'));
  assert.ok(html.includes('S.quality>=2?skyEnv'));
});

test('collision, exit validation and camera obstruction checks use nearby indexed solids', () => {
  assert.ok(html.includes('const nearbySolids=createSolidIndex(solids,30)'));
  assert.ok(html.includes('for(const s of nearbySolids(p.x,p.z,r))'));
  assert.ok(html.includes('nearbySolids(p.x,p.z,r).some'));
  assert.ok(html.includes('nearbySolids(x,z,2).some'));
});

test('shared environment render target is declared once and PMREM is lazy', () => {
  assert.equal((html.match(/\\blet envRT=null/g) || []).length, 1);
  assert.ok(html.includes('let pm=null'));
  assert.ok(html.includes('pm||(pm=new THREE.PMREMGenerator(renderer))'));
});

const moduleMatch = html.match(/<script type="module">([\\s\\S]*?)<\\/script>/);
assert.ok(moduleMatch, 'game must contain its main JavaScript module');

test('the complete game module parses without duplicate declarations', () => {
  const source = moduleMatch[1].replace(/^import .*;[ \\t]*$/gm, '');
  assert.doesNotThrow(() => new Function(source));
});
