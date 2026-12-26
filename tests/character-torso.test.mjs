import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

const html = readFileSync(new URL('../index.html', import.meta.url), 'utf8');
const helperMatch = html.match(/function addJacketCollar\\(add,shirtMat,unit\\)\\s*\\{[\\s\\S]*?\\n\\}/);
assert.ok(helperMatch, 'game source must define addJacketCollar(add, shirtMat, unit)');
const addJacketCollar = new Function(
  'unit',
  `${helperMatch[0]}; return addJacketCollar;`
)({ kind: 'unit-box-geometry' });

const personMatch = html.match(/function person\\(shirt,pants\\)\\s*\\{[\\s\\S]*?return\\{g,limbs\\}\\s*\\}/);
assert.ok(personMatch, 'game source must define the shared player and pedestrian person model');

test('jacket collar pieces are small fitted details, not full-size unit cubes', () => {
  const add = (geometry, material, x, y, z) => ({
    geometry,
    material,
    position: { x, y, z },
    scale: { set(sx, sy, sz) { Object.assign(this, { x: sx, y: sy, z: sz }); } },
    rotation: { z: 0 }
  });

  const [left, right] = addJacketCollar(add, { kind: 'shirt-material' }, { kind: 'unit-box-geometry' });

  for (const collar of [left, right]) {
    assert.ok(collar.scale.x > 0 && collar.scale.x <= 0.2);
    assert.ok(collar.scale.y > 0 && collar.scale.y <= 0.25);
    assert.ok(collar.scale.z > 0 && collar.scale.z <= 0.06);
    assert.ok(collar.position.z >= 0.18 && collar.position.z <= 0.22);
  }
  assert.ok(left.position.x < 0 && right.position.x > 0);
  assert.ok(left.rotation.z < 0 && right.rotation.z > 0);
});

test('shared player and pedestrian models use the fitted jacket collar', () => {
  assert.match(personMatch[0], /addJacketCollar\\(add,shirtMat,unit\\)/);
});
