# LAST CITY Android APK prototype

## Goal

Create an installable Android APK for early device testing on the Vivo Y29 without replacing the existing game or changing the desktop/browser build.

## Current approach

- Package the existing HTML game in a Capacitor Android WebView.
- Copy the current `index.html` into Capacitor's `www/` directory during the Android build.
- Build a debug APK in GitHub Actions and publish it as a workflow artifact.
- Keep the Android work isolated from `main` and from the current feature branches.

## Important limitations of this first prototype

This is an installable Android wrapper around the existing web game, not yet a fully native Unreal Engine game.

The current game imports Three.js and GLTF/KTX2/meshopt modules from jsDelivr and loads some vehicle models from external hosts. Therefore:

- An internet connection is currently required for the game to start and load external resources.
- The APK bundles the game entry HTML, but does not yet bundle every JavaScript module and 3D asset.
- A successful APK build does not prove that the game runs smoothly on a physical Vivo Y29.
- Performance, touch controls, audio behavior, safe-area layout, and startup reliability still require real-device testing.

## Next steps

1. Build the debug APK in CI.
2. Install it on a real Android phone and verify startup, controls, driving, sound, and save persistence.
3. Record frame rate, loading time, memory pressure, and thermal behavior.
4. Move Three.js dependencies and required assets into the app bundle so the game can launch more reliably and progressively support offline use.
5. Optimize rendering and asset quality specifically for mid-range Android hardware.

## Build

The workflow `.github/workflows/android-apk.yml` creates the Android project with Capacitor, builds `app-debug.apk`, and uploads it as a GitHub Actions artifact. This first prototype is a debug build for testing, not a Play Store release.
