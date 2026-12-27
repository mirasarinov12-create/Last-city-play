import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

const workflow = readFileSync(new URL('../.github/workflows/pages.yml', import.meta.url), 'utf8');

test('pull request workflow runs use an isolated concurrency group per PR', () => {
  const group = workflow.match(/^\s*group:\s*(.+)$/m);
  assert.ok(group, 'workflow must declare a concurrency group');
  assert.match(group[1], /github\.event\.pull_request\.number/, 'concurrency group must include the pull request number');
  assert.match(group[1], /github\.ref/, 'non-PR events must fall back to the branch ref');
});
