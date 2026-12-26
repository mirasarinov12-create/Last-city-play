import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

const html = readFileSync(new URL('../index.html', import.meta.url), 'utf8');

test('audio buses provide independent music, engine, effects and ambience volume', () => {
  assert.ok(html.includes('const makeBus=()=>{const g=ac.createGain();g.connect(ear.getInput());return g};const musicBus=makeBus(),engineBus=makeBus(),effectsBus=makeBus(),ambienceBus=makeBus()'));
  assert.ok(html.includes('lp.connect(engineBus)'));
  assert.ok(html.includes('trafficAudio.forEach(a=>a.setVolume(.12*S.volEngine))'));
  assert.ok(html.includes('function voice(type,f,out=effectsBus)'));
  assert.ok(html.includes('function noiseSrc(f,vol,out=ambienceBus)'));
  assert.match(html, /musicBus\.gain\.setTargetAtTime\(S\.volMusic/);
  assert.match(html, /engineBus\.gain\.setTargetAtTime\(S\.volEngine/);
  assert.match(html, /effectsBus\.gain\.setTargetAtTime\(S\.volEffects/);
  assert.match(html, /ambienceBus\.gain\.setTargetAtTime\(S\.volAmbience/);
});

test('audio volume settings are saved with safe defaults and clamped to 0..1', () => {
  for (const [key, value] of [['volMusic', '.45'], ['volEngine', '.65'], ['volEffects', '.75'], ['volAmbience', '.5']]) {
    assert.ok(html.includes(`${key}:${value}`), `${key} should have a default`);
    assert.ok(html.includes(`s.${key}=num(s.${key},0,1,d.${key})`), `${key} should be clamped when loading a save`);
  }
});

test('settings expose four accessible range sliders and persist changes', () => {
  assert.ok(html.includes("input.type='range'"));
  assert.ok(html.includes("input.setAttribute('aria-label',name)"));
  assert.ok(html.includes('input.onchange=()=>Save.write()'), 'volume changes should save after the slider is released');
  assert.ok(html.includes('Save.write()'));
  for (const label of ['Музыка', 'Двигатель', 'Эффекты', 'Окружение']) assert.ok(html.includes(label));
});

test('short oscillator sounds disconnect their nodes after playback', () => {
  assert.match(html, /v\.o\.onended=\(\)=>\{v\.o\.disconnect\(\);v\.g\.disconnect\(\)\}/);
});

test('crash noise disconnects its source, filter and gain after playback', () => {
  assert.match(html, /n\.n\.onended=\(\)=>\{n\.n\.disconnect\(\);n\.l\.disconnect\(\);n\.g\.disconnect\(\)\}/);
});

test('radio melody is routed through the music volume bus', () => {
  assert.ok(html.includes("beep(root*2**(m/12),.3,.05,'triangle',0,musicBus)"));
  assert.ok(html.includes("beep(root/2,.45,.12,'sine',0,musicBus)"));
});
