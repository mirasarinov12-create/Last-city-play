# LAST CITY Android visual preview

## Purpose

This preview packages the current LAST CITY game snapshot into an installable Android debug APK for device testing. It is based on the latest Arena living-city implementation and includes the procedural tapered character torso plus the fitted jacket collar correction.

## What is included

- Latest available living-city visuals from the Arena preview branch: street lighting, roof details, distant skyline treatment, parked vehicles, road details and the expanded environment.
- A low-poly torso profile with a wider chest and narrower waist.
- Small jacket collar pieces instead of the previous unscaled unit cubes.
- Existing mobile touch controls and game systems from the selected game snapshot.

## Build approach

- Capacitor wraps the existing HTML game in an Android WebView.
- The workflow copies `index.html` into `www/`, creates the Android project and builds `app-debug.apk`.
- The APK is a testing build, not a native Unreal Engine port or a Play Store release.
- The selected branch is isolated from `main`; no merge or deployment is performed by the APK workflow.

## Current limitations

- The APK bundles the HTML entry file but still loads Three.js modules from jsDelivr and some vehicle models from external hosts. Internet access is required.
- A successful CI build does not prove that the game has been visually or performance-tested on a physical Vivo Y29.
- Real-device checks are still needed for startup, frame rate, memory use, touch controls, sound, save persistence and thermal behavior.

## Rebuild

The GitHub Actions workflow `.github/workflows/android-apk.yml` creates and syncs the Android project, builds a debug APK and uploads it as the `last-city-android-debug` artifact for 14 days.
