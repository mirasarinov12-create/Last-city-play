import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

const html = readFileSync(new URL('../index.html', import.meta.url), 'utf8');
const match = html.match(/function weatherSunlightIntensity\(daylight,wet,weather\)\{[^\n]+\}/);
assert.ok(match, 'game source must define weatherSunlightIntensity');
const weatherSunlightIntensity = new Function(`${match[0]}; return weatherSunlightIntensity;`)();

const near = (actual, expected) => assert.ok(Math.abs(actual - expected) < 1e-9, `expected ${actual} to be near ${expected}`);

test('sunlight remains at its full daylight baseline in clear weather', () => {
  near(weatherSunlightIntensity(1, 0, 0), 2.85);
});

test('rain reduces sunlight by a stable weather factor', () => {
  near(weatherSunlightIntensity(1, 1, 0), 1.14);
  near(weatherSunlightIntensity(1, 0, 3), 1.5675);
});

test('weather changes do not compound the previous frame sunlight intensity', () => {
  const firstFrame = weatherSunlightIntensity(1, 0.5, 0);
  const secondFrame = weatherSunlightIntensity(1, 0.5, 0);
  assert.equal(secondFrame, firstFrame);
  assert.doesNotMatch(html, /sun\.intensity\s*\*=\s*1\s*-\s*\.6/);
});
