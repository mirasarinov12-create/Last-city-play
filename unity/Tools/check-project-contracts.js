#!/usr/bin/env node
/**
 * Regression checks for important LAST CITY project contracts.
 * These are source-level checks, not a substitute for Unity compilation or Play Mode.
 */
const fs = require('fs');
const path = require('path');
const root = path.resolve(__dirname, '..', 'Assets', 'LastCity');

function read(relative) {
  const file = path.join(root, relative);
  if (!fs.existsSync(file)) throw new Error('Missing required file: ' + relative);
  return fs.readFileSync(file, 'utf8');
}

function requireText(source, pattern, label) {
  if (!pattern.test(source)) throw new Error('Missing requirement: ' + label);
}

function forbidText(source, pattern, label) {
  if (pattern.test(source)) throw new Error('Forbidden source pattern remains: ' + label);
}

const setup = read('Editor/LastCityProjectSetup.cs');
requireText(setup, /FindProperty\("m_AlwaysIncludedShaders"\)/, 'serialized Always Included Shaders access');
requireText(setup, /AssetDatabase\.LoadAssetAtPath<GraphicsSettings>/, 'GraphicsSettings asset loaded through AssetDatabase');
forbidText(setup, /GraphicsSettings\.alwaysIncludedShaders/, 'nonexistent public alwaysIncludedShaders API');
requireText(setup, /SetScriptingBackend\(NamedBuildTarget\.Android,\s*ScriptingImplementation\.IL2CPP\)/, 'Android IL2CPP backend');

const hud = read('Scripts/UI/HudController.cs');
requireText(hud, /RawImage\s+_carPreviewImage/, 'garage has a rendered vehicle preview');
requireText(hud, /new RenderTexture\(/, 'garage preview uses a RenderTexture');
requireText(hud, /VehicleFactory\.Create\(definition,\s*_carPreviewStage\)/, 'preview uses the actual vehicle factory model');
requireText(hud, /private void SelectCar\(int index\)/, 'vehicle selection is separate from purchase');
requireText(hud, /private void BuySelectedCar\(\)/, 'purchase is a separate explicit action');
requireText(hud, /_carPreviewModel\.Rotate\(/, 'preview model rotates for inspection');
requireText(hud, /_carPreviewTexture\.Release\(\)/, 'preview render texture is released on destroy');

const input = read('Scripts/Input/InputService.cs');
const updateStart = input.indexOf('public static void Update()');
const updateEnd = input.indexOf('public static void EndFrame()', updateStart);
if (updateStart < 0 || updateEnd < 0) throw new Error('InputService.Update/EndFrame not found');
const updateBody = input.slice(updateStart, updateEnd);
const endFrameBody = input.slice(updateEnd);
requireText(updateBody, /_externalAction\s*=\s*false/, 'one-shot action input consumed in Update');
requireText(updateBody, /_externalHorn\s*=\s*false/, 'one-shot horn input consumed in Update');
requireText(updateBody, /_externalJump\s*=\s*false/, 'one-shot jump input consumed in Update');
forbidText(endFrameBody, /_external(?:Action|Horn|Jump)\s*=\s*false/, 'one-shot touch input cleared before next Update');

const router = read('Scripts/UI/UiButton.cs');
requireText(router, /!button\.Rect\.gameObject\.activeInHierarchy/, 'hidden UI buttons ignored by hit testing');

const save = read('Scripts/Core/SaveSystem.cs');
requireText(save, /TryReadFile\(SavePath,\s*out previousSnapshot\)/, 'corrupt primary save does not overwrite valid backup');

console.log('LAST CITY project contract checks passed.');
console.log('Note: source-level checks only. Unity Editor compilation, Play Mode and device builds remain separate gates.');
