#!/usr/bin/env node
/**
 * Генератор .meta-файлов для Unity-проекта.
 *
 * Unity требует файл с расширением .meta рядом с каждым файлом и каждой папкой
 * внутри Assets/. Если .meta нет, Unity при первом открытии создаёт его сам
 * со случайным GUID — и проект перестаёт быть воспроизводимым: на другой
 * машине все ссылки получают другие идентификаторы.
 *
 * Этот скрипт создаёт недостающие .meta с детерминированными GUID
 * (md5 от пути внутри проекта). Запускать можно сколько угодно раз:
 * уже существующие .meta не трогаются.
 *
 *   node Tools/generate-meta.js .
 */

const fs = require('fs');
const path = require('path');
const crypto = require('crypto');

const projectRoot = process.argv[2] || process.cwd();
const assetsRoot = path.join(projectRoot, 'Assets');

if (!fs.existsSync(assetsRoot)) {
  console.error('Не найдена папка Assets. Запускать из корня Unity-проекта: node Tools/generate-meta.js .');
  process.exit(2);
}

const TEXT_EXT = new Set(['.json', '.js', '.md', '.txt', '.csv', '.xml', '.html', '.css']);
const DEFAULT_EXT = new Set(['.unity', '.prefab', '.asset', '.mat', '.asmdef', '.asmref', '.meta', '']);

function guidFor(relPath) {
  return crypto.createHash('md5').update('lastcity/' + relPath).digest('hex');
}

function metaBody(relPath, isFolder, ext) {
  const guid = guidFor(relPath);

  if (isFolder) {
    return [
      'fileFormatVersion: 2',
      `guid: ${guid}`,
      'folderAsset: yes',
      'DefaultImporter:',
      '  externalObjects: {}',
      '  userData: ',
      '  assetBundleName: ',
      '  assetBundleVariant: ',
      ''
    ].join('\n');
  }

  if (ext === '.cs') {
    return [
      'fileFormatVersion: 2',
      `guid: ${guid}`,
      'MonoImporter:',
      '  externalObjects: {}',
      '  serializedVersion: 2',
      '  defaultReferences: []',
      '  executionOrder: 0',
      '  icon: {instanceID: 0}',
      '  userData: ',
      '  assetBundleName: ',
      '  assetBundleVariant: ',
      ''
    ].join('\n');
  }

  if (TEXT_EXT.has(ext)) {
    return [
      'fileFormatVersion: 2',
      `guid: ${guid}`,
      'TextScriptImporter:',
      '  externalObjects: {}',
      '  userData: ',
      '  assetBundleName: ',
      '  assetBundleVariant: ',
      ''
    ].join('\n');
  }

  return [
    'fileFormatVersion: 2',
    `guid: ${guid}`,
    'DefaultImporter:',
    '  externalObjects: {}',
    '  userData: ',
    '  assetBundleName: ',
    '  assetBundleVariant: ',
    ''
  ].join('\n');
}

function walk(dir, out) {
  for (const entry of fs.readdirSync(dir, { withFileTypes: true })) {
    if (entry.name.startsWith('.')) continue;
    const full = path.join(dir, entry.name);
    const rel = path.relative(projectRoot, full).split(path.sep).join('/');
    if (entry.isDirectory()) {
      out.push({ full, rel, isFolder: true, ext: '' });
      walk(full, out);
    } else {
      // У самого .meta-файла не бывает «своего» .meta.
      if (entry.name.endsWith('.meta')) continue;
      out.push({ full, rel, isFolder: false, ext: path.extname(entry.name) });
    }
  }
  return out;
}

const entries = walk(assetsRoot, []);
const created = [];
const skipped = [];

for (const entry of entries) {
  const metaPath = entry.full + '.meta';
  if (fs.existsSync(metaPath)) {
    skipped.push(entry.rel);
    continue;
  }
  fs.writeFileSync(metaPath, metaBody(entry.rel, entry.isFolder, entry.ext), 'utf8');
  created.push(entry.rel + '.meta');
}

console.log(`Объектов в Assets: ${entries.length}`);
console.log(`Создано .meta: ${created.length}`);
console.log(`Уже было .meta: ${skipped.length}`);

if (created.length) {
  console.log('\nНовые файлы:');
  for (const name of created) console.log('  + ' + name);
}
