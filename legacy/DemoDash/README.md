# DemoDash ("DEMO Dash")

A mouse-driven movement demo for a dash/jump mechanic. Left-click drops up to 20 target markers; middle-click sends a character (the big black-and-cyan "man" sprite at half scale) travelling through the targets in order. Enter toggles between **CURVE** mode (each hop follows a quadratic Bezier whose control point sits 300 px off the side of the hop, eased with a sine in-out) and **DASH** mode (a straight line, eased out with a cosine). Space toggles a trail of 10 ghost copies behind him. Right-click clears the targets. It runs end to end; there is no level, score or goal.

- **XNA version:** 3.1, Windows (default 800x600 back buffer), fixed step 60 Hz; movement advances a fixed 0.04 per update (25 updates per hop).
- **Source:** `~/Documents/old_code/old_code/Coding/OldCode/DEMO Dash/` (only copy).
- **Left out:** bin/, obj/, `.suo`, `.user`, `.cachefile`, `DEMO Dash_TemporaryKey.pfx` (a ClickOnce signing key). No libraries.
- `Content/sprites/` holds duplicates of `man.png`/`target.png` plus `charstrip.png` (the same PhonoJack walk strip as BeatPlatformer); only `Content/man.png` and `Content/target.png` are in the content project.

## Cleaning
- `DEMO Dash/DEMO Dash.csproj:22`: `<PublishUrl>` was a Windows desktop path with the operator's surname → `REMOVED`.
