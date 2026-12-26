import test from 'node:test';
import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';

const html = await readFile(new URL('../index.html', import.meta.url), 'utf8');
const match = html.match(/function createTorsoMeshData\(\)\s*\{[\s\S]*?\n\}/);
assert.ok(match, 'game source must provide the procedural torso mesh data builder');

const createTorsoMeshData = new Function(`${match[0]}; return createTorsoMeshData;`)();
const mesh = createTorsoMeshData();

function point(index) {
  const offset = index * 3;
  return mesh.positions.slice(offset, offset + 3);
}

function cross(a, b, c) {
  const ab = [b[0]-a[0], b[1]-a[1], b[2]-a[2]];
  const ac = [c[0]-a[0], c[1]-a[1], c[2]-a[2]];
  return [
    ab[1]*ac[2]-ab[2]*ac[1],
    ab[2]*ac[0]-ab[0]*ac[2],
    ab[0]*ac[1]-ab[1]*ac[0]
  ];
}

test('player and pedestrian torso has a tapered human silhouette', () => {
  const sides = 10;
  const waistHalfWidth = Math.abs(mesh.positions[(3*sides)*3]);
  const chestHalfWidth = Math.abs(mesh.positions[(5*sides)*3]);
  assert.ok(chestHalfWidth > waistHalfWidth + 0.07,
    'chest must be visibly wider than the waist');
  assert.ok(mesh.positions.some((_, i) => i % 3 === 1 && Math.abs(mesh.positions[i] - 0.46) < 1e-6),
    'upper torso must reach the neck transition');
  assert.ok(mesh.positions.some((_, i) => i % 3 === 1 && Math.abs(mesh.positions[i] + 0.5) < 1e-6),
    'lower torso must overlap the pelvis');
});

test('torso mesh is finite, indexed, and safely triangulated', () => {
  assert.equal(mesh.positions.length, 82 * 3,
    'eight ten-sided rings plus two cap centers should define the mesh');
  assert.equal(mesh.indices.length, 480,
    'side walls and both end caps should be closed with triangles');
  assert.equal(mesh.indices.length % 3, 0);
  assert.ok(mesh.positions.every(Number.isFinite), 'all vertices must be finite');
  assert.equal(mesh.uvs.length, 82 * 2, 'every torso vertex needs UV coordinates for safe material merging');
  assert.ok(mesh.uvs.every(Number.isFinite), 'all UV coordinates must be finite');
  assert.ok(mesh.indices.every(i => Number.isInteger(i) && i >= 0 && i < 82),
    'every triangle index must reference an existing vertex');
});

test('torso triangle winding faces outward and both caps face away from the body', () => {
  const sides = 10;
  const firstSideNormal = cross(point(mesh.indices[0]), point(mesh.indices[1]), point(mesh.indices[2]));
  assert.ok(firstSideNormal[0] > 0, 'front-facing side triangle at +X must face outward');

  const sideIndexCount = 7 * sides * 6;
  const bottomNormal = cross(
    point(mesh.indices[sideIndexCount]),
    point(mesh.indices[sideIndexCount + 1]),
    point(mesh.indices[sideIndexCount + 2])
  );
  const topOffset = mesh.indices.length - 3;
  const topNormal = cross(
    point(mesh.indices[topOffset]),
    point(mesh.indices[topOffset + 1]),
    point(mesh.indices[topOffset + 2])
  );
  assert.ok(bottomNormal[1] < 0, 'bottom cap must face down');
  assert.ok(topNormal[1] > 0, 'top cap must face up');
});
