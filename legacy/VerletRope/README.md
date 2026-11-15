# VerletRope ("Verlet Integration Test - Rope")

A Windows Phone 7 physics toy: a 50-segment rope hangs from a fixed pin at (240, 400) on a 480x800 portrait screen, with a heavier ball (mass 7 vs 1) on its end. Each update runs two Verlet integration steps (gravity 75 px/s^2) followed by 100 iterations of distance-constraint relaxation (4.5 px between segments, mass-weighted at the ball end). Touching the screen drags the ball; letting go lets it swing. The rope draws as 5x5 dots, the ball as a 25x25 circle, with an FPS readout (draw and update rates). Complete as a test: it runs and feels like a rope.

- **XNA version:** 4.0, Windows Phone, Reach profile, 30 fps fixed step (`TargetElapsedTime = 333333 ticks`).
- **Source:** `~/Documents/old_code/old_code/Coding/OldCode/Verlet Integration Test - Rope/` (only copy).
- **Left out:** bin/, obj/, `.suo` (v11), `.user`, `.cachefile`. No libraries. `Background.png`/`GameThumbnail.png`/`Game.ico` are phone tile/icon art, kept.

## Cleaning
- Nothing found (no swear words, credentials, addresses or names).
