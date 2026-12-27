#!/usr/bin/env node
/**
 * Проверка вызовов между своими классами: если где-то написано
 * `SomeClass.SomeMember`, проверяем, встречается ли такое имя в файле,
 * где объявлен этот класс. Ловит опечатки в именах.
 *
 * Это НЕ компилятор: проверка по вхождениям имён, без учёта областей видимости.
 */

const fs = require('fs');
const path = require('path');

const root = process.argv[2];
if (!root) {
  console.error('Укажите папку со скриптами: node check-members.js <path>');
  process.exit(2);
}

const KEYWORDS = new Set([
  'if', 'for', 'foreach', 'while', 'switch', 'case', 'catch', 'return', 'new', 'throw',
  'lock', 'using', 'get', 'set', 'do', 'else', 'yield', 'await', 'in', 'is', 'as', 'this',
  'base', 'var', 'void', 'int', 'float', 'bool', 'string', 'object', 'class', 'struct',
  'enum', 'interface', 'delegate', 'event', 'public', 'private', 'protected', 'internal',
  'static', 'readonly', 'const', 'virtual', 'override', 'abstract', 'sealed', 'new', 'null',
  'true', 'false', 'typeof', 'sizeof', 'default', 'params', 'ref', 'out', 'in', 'where',
  'namespace', 'using', 'value', 'name', 'assembly', 'module'
]);

function walk(dir) {
  const out = [];
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    const full = path.join(dir, entry.name);
    if (entry.isDirectory()) out.push(...walk(full));
    else if (entry.name.endsWith('.cs')) out.push(full);
  }
  return out;
}

function stripCode(src) {
  let out = '';
  let i = 0;
  const n = src.length;
  let state = 'code';
  while (i < n) {
    const c = src[i];
    const next = src[i + 1];
    if (state === 'code') {
      if (c === '/' && next === '/') { state = 'line'; i += 2; continue; }
      if (c === '/' && next === '*') { state = 'block'; i += 2; continue; }
      if (c === '"') { state = 'string'; out += ' '; i++; continue; }
      if (c === "'") { state = 'char'; out += ' '; i++; continue; }
      out += c; i++; continue;
    }
    if (state === 'line') { if (c === '\n') { state = 'code'; out += '\n'; } i++; continue; }
    if (state === 'block') { if (c === '*' && next === '/') { state = 'code'; i += 2; continue; } i++; continue; }
    if (state === 'string') { if (c === '\\') { i += 2; continue; } if (c === '"') state = 'code'; i++; continue; }
    if (state === 'char') { if (c === '\\') { i += 2; continue; } if (c === "'") state = 'code'; i++; continue; }
  }
  return out;
}

const files = walk(root);
const types = new Map(); // имя типа -> { names:Set, file }

for (const file of files) {
  const src = fs.readFileSync(file, 'utf8');
  const code = stripCode(src);
  const rel = path.relative(root, file);

  const names = new Set();
  const identRe = /\b([A-Za-z_][A-Za-z0-9_]*)\b/g;
  let m;
  while ((m = identRe.exec(code)) !== null) {
    if (KEYWORDS.has(m[1])) continue;
    names.add(m[1]);
  }

  const typeRe = /\b(?:class|struct|interface|enum)\s+([A-Za-z_][A-Za-z0-9_]*)/g;
  while ((m = typeRe.exec(code)) !== null) {
    types.set(m[1], { names, file: rel });
  }
}

const problems = [];
const callRe = /\b([A-Z][A-Za-z0-9_]*)\.([A-Za-z_][A-Za-z0-9_]*)/g;

for (const file of files) {
  const src = fs.readFileSync(file, 'utf8');
  const code = stripCode(src);
  const rel = path.relative(root, file);
  const seen = new Set();
  let m;
  while ((m = callRe.exec(code)) !== null) {
    const [, type, member] = m;
    if (!types.has(type)) continue;
    if (KEYWORDS.has(member)) continue;

    const info = types.get(type);
    if (info.names.has(member)) continue;

    const key = `${type}.${member}`;
    if (seen.has(key)) continue;
    seen.add(key);
    problems.push(`${rel}: ${key} — имя не встречается в ${info.file}`);
  }
}

console.log(`Файлов: ${files.length}, типов: ${types.size}`);
if (problems.length) {
  console.log(`Замечаний: ${problems.length}`);
  for (const p of problems) console.log('  - ' + p);
  process.exitCode = 1;
} else {
  console.log('Замечаний нет.');
}
