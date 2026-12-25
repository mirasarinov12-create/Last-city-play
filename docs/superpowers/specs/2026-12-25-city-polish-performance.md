# LAST CITY City Polish and Performance Spec

## User-facing problems
The current release has working portrait orientation and improved player-car tires, but the newly added GLB fleet is not visibly confirmed, the city's buildings read as repeated rectangular blocks, the portrait mini-map is small, and Medium/High graphics settings still cause frame drops.

## Desired result
1. Users can tell whether the external vehicle models loaded. A failed, timed-out, or invalid GLB must leave the existing procedural model visible.
2. Buildings have visibly varied, non-rectangular silhouettes and selective rooftop/facade features. Repeated details should be batched rather than introducing hundreds of individual draw calls.
3. The mini-map is readable on portrait phones and remains sharp, with unchanged routes, markers, and rotation.
4. Low/Medium/High have explicit and bounded render budgets. Medium should use a small shadow map; High should not default to a 2x device-pixel ratio or 2048 shadow map. Low must not generate an environment map it immediately discards.
5. Static-world collision queries should avoid scanning every solid object for every player, camera, and exit check.

## Constraints and compatibility
- Keep the single-page Three.js project and current CDN module imports.
- Do not change the localStorage key, save shape, mission logic, handling, or damage/repair/reset semantics.
- Keep the player-controlled cars on their current damage-compatible procedural geometry until a compatible external model with deformable panels is available.
- Keep external CC0 fleet URLs, but surface load outcomes and retain a reliable fallback.
- Preserve the mobile portrait layout and all existing controls.
- Do not infer that network/CORS requests work merely because source links exist; actual browser verification is a separate check.

## Acceptance criteria
- Added unit/source tests cover load-status handling, building footprint bounds, quality profiles, spatial-index negative coordinates and duplicate suppression, and mini-map backing/CSS size.
- Existing tests for vehicle damage, detached parts, reset, pedestrian behavior, and mobile UI continue to pass.
- The branch runs `node --test tests/*.test.mjs` successfully in GitHub Actions.
- Browser/device FPS, real GLB rendering, and exact visual appearance are not claimed as verified unless tested.
