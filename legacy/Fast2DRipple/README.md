# Fast2DRipple (Fast2DRippleProgram)

A Windows Phone 7 water-ripple effect, computed **on the CPU**: the classic two-buffer height-field ripple (each cell = average of its four neighbours x2 minus its previous value, damped by 1/64 per step) on a 240x136 grid, buffers swapped each update. Each frame the heights are mapped to colours (blue → cyan, clipped to white above the max) into a `Color[]`, uploaded with `Texture2D.SetData` and stretched to the 800x480 landscape screen. Random "rain" drops land on ~40% of updates, and touching or dragging on the screen pushes a small diamond of cells up. No shader, no content files. It runs and is complete as an effect.

- **XNA version:** 4.0, Windows Phone, Reach profile, 30 fps fixed step.
- **Source:** `~/Documents/old_code/old_code/Coding/OldCode/Fast2DRippleProgram/` (only copy; later opened in VS2012, hence the upgrade log).
- **Left out:** bin/, obj/, both `.suo` files, `UpgradeLog.htm/.XML`, `_UpgradeReport_Files/`. No libraries. The content project is empty.
- **Related:** FeedMe's PPGE engine has `obj_Verlet2DWaveSimulator.cs`, a later take on the same idea (not copied here).

## Cleaning
- Nothing found.
