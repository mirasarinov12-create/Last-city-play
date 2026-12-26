import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

const html = readFileSync(new URL('../index.html', import.meta.url), 'utf8');
const moduleIndex = html.indexOf('<script type="module">');
assert.notEqual(moduleIndex, -1, 'game module script must exist');
const earlyScripts = [...html.slice(0, moduleIndex).matchAll(/<script>([\s\S]*?)<\/script>/g)];
assert.ok(earlyScripts.length > 0, 'an early classic script must run before the game module');
const diagnosticScript = earlyScripts.at(-1)[1];

test('early startup diagnostics listen for runtime, module-load and promise errors', () => {
  assert.match(diagnosticScript, /addEventListener\(['"]error['"]/);
  assert.match(diagnosticScript, /,\s*true\);/, 'error listener must use capture phase');
  assert.match(diagnosticScript, /addEventListener\(['"]unhandledrejection['"]/);
});

test('startup failures replace the loader with safe text and a reload control', () => {
  assert.match(diagnosticScript, /getElementById\(['"]load['"]\)/);
  assert.match(diagnosticScript, /textContent/);
  assert.doesNotMatch(diagnosticScript, /\.innerHTML\s*=/);
  assert.match(diagnosticScript, /reload\(/);
  assert.match(diagnosticScript, /appendChild/);
});

test('unrelated resource errors are ignored', () => {
  assert.match(diagnosticScript, /event\.target/);
  assert.match(diagnosticScript, /tagName/);
  assert.match(diagnosticScript, /SCRIPT/);
});

test('the diagnostic handler is installed before the game module', () => {
  const classicScriptIndex = html.indexOf('<script>');
  assert.ok(classicScriptIndex >= 0 && classicScriptIndex < moduleIndex);
  assert.ok(html.indexOf('unhandledrejection') < moduleIndex);
});
