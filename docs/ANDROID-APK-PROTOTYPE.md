# LAST CITY Android visual preview

## What this build contains

This preview is based on the current Arena city branch and adds the new procedural player/pedestrian torso mesh:
- current city details and rendering changes from the Arena branch;
- the tapered low-poly torso shared by the player and pedestrians;
- the existing touch controls, vehicles, missions, and gameplay code from that branch.

## Android packaging

The app is packaged with Capacitor as an Android WebView wrapper. It is an installable debug APK for testing, not a native Unreal Engine port and not a Play Store release.

The build copies `index.html` into the Capacitor `www/` directory, creates the Android project, syncs web assets, and runs Gradle `assembleDebug`.

## Current limitations

- Three.js modules are loaded from jsDelivr and some 3D vehicle assets are loaded from external hosts. An internet connection is required.
- The build pipeline verifies the game regression suite and APK compilation. It does not prove frame rate, temperature, memory use, or visual quality on a physical Vivo Y29.
- The debug APK must still be tested on a real Android device for startup, graphics, controls, driving, sound, and save persistence.
- Asset bundling and Android-specific performance optimization remain future work.

## Reproducible build

Workflow: `.github/workflows/android-apk.yml`

Artifact name: `last-city-android-visual-preview`
