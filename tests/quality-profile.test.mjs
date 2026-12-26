import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

const html = readFileSync(new URL('../index.html', import.meta.url), 'utf8');
const defaultMatch = html.match(/function defaultQuality\(isTouch\)\{[^\n]+\}/);
assert.ok(defaultMatch, 'game source must define defaultQuality');
const defaultQuality = new Function(`${defaultMatch[0]}; return defaultQuality;`)();

const profileMatch = html.match(/function qualityProfile\(quality,isTouch,dpr\)\{[\s\S]*?\n\}/);
assert.ok(profileMatch, 'game source must define qualityProfile');
const qualityProfile = new Function(`${profileMatch[0]}; return qualityProfile;`)();

test('new touch-device saves start at medium graphics instead of low', () => {
  assert.equal(defaultQuality(true), 1);
});

test('desktop keeps the high graphics default', () => {
  assert.equal(defaultQuality(false), 2);
});

test('mobile medium profile enables shadows while keeping a conservative pixel ratio', () => {
  const profile = qualityProfile(defaultQuality(true), true, 2);
  assert.equal(profile.pixelRatio, 0.9);
  assert.equal(profile.shadows, true);
  assert.equal(profile.shadowMapSize, 512);
  assert.equal(profile.antialias, false);
});

test('players can still explicitly select low graphics for performance', () => {
  const profile = qualityProfile(0, true, 2);
  assert.equal(profile.pixelRatio, 0.75);
  assert.equal(profile.shadows, false);
});
