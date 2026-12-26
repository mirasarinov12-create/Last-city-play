import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import * as THREE from 'three';

const html = readFileSync(new URL('../index.html', import.meta.url), 'utf8');
const helperMatch = html.match(/function addJacketCollar\(add,shirtMat,unit\)\s*\{[\s\S]*?\n\}/);
assert.ok(helperMatch, 'game source must define addJacketCollar(add, shirtMat, unit)');
const addJacketCollar = new Function(
  'unit',
  `${helperMatch[0]}; return addJacketCollar;`
)(new THREE.BoxGeometry(1, 1, 1));

const personMatch = html.match(/function person\(shirt,pants\)\s*\{[\s\S]*?return\{g,limbs\}\s*\}/);
assert.ok(personMatch, 'game source must define the shared player and pedestrian person model');

test('jacket collar pieces are small fitted details, not full-size unit cubes', () => {
  const material = new THREE.MeshBasicMaterial();
  const add = (geometry, meshMaterial, x, y, z) => {
    const mesh = new THREE.Mesh(geometry, meshMaterial);
    mesh.position.set(x, y, z);
    return mesh;
  };

  const [left, right] = addJacketCollar(add, material, new THREE.BoxGeometry(1, 1, 1));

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
  assert.match(personMatch[0], /addJacketCollar\(add,shirtMat,unit\)/);
});
