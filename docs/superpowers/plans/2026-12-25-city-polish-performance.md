# LAST CITY City Polish and Performance Implementation Plan

> **For agentic workers:** Follow this plan task-by-task with test-driven development. Work only on `feat/city-polish-performance`; do not merge or publish it without the user's approval.

**Goal:** Make vehicle-model loading observable, give city buildings varied silhouettes, enlarge the portrait mini-map, and reduce frame-time pressure on Medium and High.

**Architecture:** Keep the existing single-file Three.js application and its current physics, save system, damage mesh deformation, missions, and controls. Add small pure helpers for quality profiles, solid spatial indexing, and building footprints; reuse the existing InstancedMesh batching for repeated architectural detail.

**Tech Stack:** HTML, CSS, JavaScript ES modules, Three.js 0.180.0, GLTFLoader, Node.js built-in test runner.

**Spec:** `docs/superpowers/specs/2026-12-25-city-polish-performance.md`

## Global Constraints

- Do not change the existing save key or persisted save schema.
- Keep the procedural player-car body and all existing dent, detachable-panel, wheel, repair, and reset behavior intact.
- Preserve the vertical mobile HUD and portrait-first layout.
- Keep the external CC0 GLB fleet as asynchronous visual replacements with the existing procedural fallback.
- Repeated world details must use the existing InstancedMesh batch where possible.
- Do not claim browser/CORS/device performance verification unless performed.

## Review Focus

- A GLB load failure or invalid model must leave the procedural vehicle visible and report the failure.
- The spatial index must include rectangles spanning negative coordinates and cell boundaries without returning duplicate entries.
- Bevelled geometry must remain correctly centered and preserve positive building dimensions.
- Switching Low/Medium/High must not enable an unsupported shadow map or exceed the selected DPR cap.
- Mini-map scaling must preserve markers, routes, and current player orientation.

---

### Task 1: Vehicle Fleet Loading Feedback

**Files:**
- Modify: `index.html`
- Test: `tests/vehicle-damage.test.mjs`

**Interfaces:**
- Consumes: existing `fleetTemplate`, `replaceFleetVehicle`, `fleetCache`.
- Produces: `updateFleetStatus(success, file, error)` and visible `#fleetStatus`.

- [ ] Add failing tests for success/failure status reporting and fallback preservation.
- [ ] Verify the tests fail because status reporting is absent.
- [ ] Implement pending/loaded/failed counters and a compact, non-blocking status message. Keep fallback geometry visible until the GLB passes wheel, bounds, and scale validation.
- [ ] Run the full Node test suite.

### Task 2: City Building Silhouette and Materials

**Files:**
- Modify: `index.html`
- Test: `tests/vehicle-damage.test.mjs`

**Interfaces:**
- Consumes: existing `building`, `box`, `inst`, `M`, and `facades`.
- Produces: `buildingFootprint(width, depth, cut)` and a cached facade-material lookup.

- [ ] Add failing tests for chamfered footprint dimensions and reuse of facade materials.
- [ ] Verify the tests fail before implementation.
- [ ] Replace the plain rectangular building shell with a chamfered extruded footprint. Add restrained roofline/penthouse/balcony details through the existing batch system; cache repeated facade materials to reduce draw calls.
- [ ] Run the full Node test suite.

### Task 3: World Collision and Graphics Budgets

**Files:**
- Modify: `index.html`
- Test: `tests/vehicle-damage.test.mjs`

**Interfaces:**
- Produces: `qualityProfile(quality, dpr, scale)` and `createSolidIndex(items, cellSize)`.
- Consumers: renderer setup, `collide`, `exitSpotClear`, and `camera`.

- [ ] Add failing tests for per-quality render budgets and spatial-index boundary/deduplication behavior.
- [ ] Verify the tests fail before implementation.
- [ ] Add conservative DPR/shadow budgets, avoid building an unused environment map on Low/Medium, and use a spatial hash for static collision rectangles.
- [ ] Run the full Node test suite.

### Task 4: Mini-map Readability

**Files:**
- Modify: `index.html`
- Test: `tests/vehicle-damage.test.mjs`

- [ ] Add failing tests for the higher-resolution map backing store and larger portrait layout.
- [ ] Verify the tests fail before implementation.
- [ ] Increase the canvas backing resolution and scale the existing 140-unit map drawing into it; enlarge the portrait map without overlapping the status panel or touch controls.
- [ ] Run the full Node test suite.

### Final Verification

- [ ] Run `node --test tests/*.test.mjs` through GitHub Actions.
- [ ] Inspect the complete branch diff for regressions in vehicle damage, reset, repair, controls, and save compatibility.
- [ ] Clearly state that real-browser and physical-device testing remains unverified if no browser/device run is available.
