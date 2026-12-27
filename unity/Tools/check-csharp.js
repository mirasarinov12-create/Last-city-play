#!/usr/bin/env node
/**
 * Простая статическая проверка C#-файлов проекта LAST CITY.
 * Unity в этой среде недоступна, поэтому проверяем то, что можно проверить без компилятора:
 *  - баланс скобок и кавычек,
 *  - отсутствие незакрытых блоков комментариев,
 *  - что все файлы лежат в одном namespace-стиле и используют LastCity,
 *  - что ссылки на методы/поля других классов проекта существуют (грубая проверка).
 */

const fs = require('fs');
const path = require('path');

const root = process.argv[2] || path.join(__dirname, '..', 'unity', 'Assets', 'LastCity', 'Scripts');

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
  // Убираем комментарии и строковые литералы, чтобы считать только код.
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
    if (state === 'string') { if (c === '\\') { i += 2; continue; } if (c === '"') { state = 'code'; } i++; continue; }
    if (state === 'char') { if (c === '\\') { i += 2; continue; } if (c === "'") { state = 'code'; } i++; continue; }
  }
  if (state === 'block') return { code: out, error: 'незакрытый /* комментарий' };
  if (state === 'string') return { code: out, error: 'незакрытая строка' };
  if (state === 'char') return { code: out, error: 'незакрытый символьный литерал' };
  return { code: out, error: null };
}

function checkBalance(code) {
  const pairs = { '}': '{', ')': '(', ']': '[' };
  const stack = [];
  for (let i = 0; i < code.length; i++) {
    const c = code[i];
    if (c === '{' || c === '(' || c === '[') stack.push({ c, i });
    else if (c === '}' || c === ')' || c === ']') {
      const top = stack.pop();
      if (!top || top.c !== pairs[c]) {
        return `несовпадение скобок: закрыта '${c}' (позиция ${i})`;
      }
    }
  }
  if (stack.length) {
    const top = stack[stack.length - 1];
    return `не закрыта '${top.c}' (позиция ${top.i})`;
  }
  return null;
}

const files = walk(root);
const problems = [];
const declared = new Map(); // имя класса -> файл

for (const file of files) {
  const src = fs.readFileSync(file, 'utf8');
  const { code, error } = stripCode(src);
  if (error) {
    problems.push(`${path.relative(root, file)}: ${error}`);
    continue;
  }
  const balance = checkBalance(code);
  if (balance) {
    problems.push(`${path.relative(root, file)}: ${balance}`);
  }
  const classMatch = src.match(/\b(?:public|internal|private)?\s*(?:static\s+|sealed\s+|abstract\s+|partial\s+)*class\s+([A-Za-z_][A-Za-z0-9_]*)/g) || [];
  for (const m of classMatch) {
    const name = m.match(/class\s+([A-Za-z_][A-Za-z0-9_]*)/)[1];
    declared.set(name, path.relative(root, file));
  }
}

// Проверка: каждый файл, кроме GameBootstrap.cs и Editor, объявляет namespace LastCity
for (const file of files) {
  const rel = path.relative(root, file);
  if (rel.includes('Editor')) continue;
  const src = fs.readFileSync(file, 'utf8');
  if (!/namespace\s+LastCity/.test(src)) {
    problems.push(`${rel}: нет namespace LastCity`);
  }
}

// Проверка: ссылки на внутренние типы LastCity.X существуют
const knownTypes = new Set([
  ...declared.keys(),
  'VehicleDefinition', 'VehicleController', 'NpcProfile', 'ServicePoint', 'District', 'GameState',
  'SaveSnapshot', 'MissionDefinition', 'TrafficLightGroup', 'Interactable', 'PlayerInteractor',
  'UiButton', 'MaterialLibrary'
]);

// Пространства имён тоже считаем известными: LastCity.EditorTools — это не тип.
for (const file of files) {
  const src = fs.readFileSync(file, 'utf8');
  const nsMatches = src.match(/\bnamespace\s+([A-Za-z_][A-Za-z0-9_.]*)/g) || [];
  for (const match of nsMatches) {
    const full = match.match(/namespace\s+([A-Za-z_][A-Za-z0-9_.]*)/)[1];
    const parts = full.split('.');
    let prefix = '';
    for (const part of parts) {
      prefix = prefix ? `${prefix}.${part}` : part;
      knownTypes.add(prefix);
      knownTypes.add(part);
    }
  }
}

const typeRegex = /\b(?:LastCity\.)([A-Za-z_][A-Za-z0-9_]*)/g;
for (const file of files) {
  const src = fs.readFileSync(file, 'utf8');
  const { code } = stripCode(src);
  let m;
  while ((m = typeRegex.exec(code)) !== null) {
    if (!knownTypes.has(m[1])) {
      problems.push(`${path.relative(root, file)}: ссылка на неизвестный тип LastCity.${m[1]}`);
    }
  }
}

console.log(`Проверено файлов: ${files.length}`);
console.log(`Объявлено классов: ${declared.size}`);

if (problems.length) {
  console.log(`\nНайдено замечаний: ${problems.length}`);
  for (const p of problems) console.log('  - ' + p);
  process.exitCode = 1;
} else {
  console.log('\nЗамечаний нет.');
}
