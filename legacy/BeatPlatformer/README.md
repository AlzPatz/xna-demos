# BeatPlatformer ("Beat Experimental Platformer Engine", BEPE)

The February 2010 movement test for "Beat", the PhonoJack platformer. A 1280x720 window shows a 5120x1440 level (4 x 2 screens) of dark mossy hills with floating rocks. Collision is per pixel against the level image: every non-transparent pixel is solid. The player walks with the arrow keys / left stick (acceleration, deceleration, a max speed), steps up slopes no taller than his step, bounces back off steeper walls, falls under gravity and jumps with Space / A. Behind the level a cloud sky (scrolls at 0.2) and a green hills layer (0.35, wraps every two screens) give parallax; the camera centres on the player and clamps at the level edges. PhonoJack is an 8-frame walk strip drawn at half scale and flipped to face his direction. Two static props are drawn at fixed screen positions: "distortionman" (a caped villain, 3-frame flicker) and "scratch" (a character with a huge gun). The window title shows FPS. It runs and plays; there is no goal, enemies or sound.

- **XNA version:** 3.1, Windows (and an Xbox 360 `#if`), variable timestep: movement is scaled by real frame time in milliseconds (`gameTime.TotalRealTime`).
- **Source:** `~/Documents/old_code/old_code/Coding/OldCode/Beat Experimental Platformer Engine/` (only copy of BEPE; the later Beat game lives in `Ape2D/Beat` and `PhonoJack/Beat`, surveyed elsewhere).
- **Left out:** bin/ (110 MB: Debug build, ClickOnce `app.publish` and compiled `.xnb`), obj/, `.suo`, `.user`, `.cachefile`s, `Beat Experimental Platformer Engine_TemporaryKey.pfx` (signing key), and a stale `Beat Experimental Platformer Engine.csproj.*.cachefile` pair. No libraries. Every texture has its source PNG, so no `.xnb` is kept.
- **Art:** `Content/*.png` are what the game loads. `Content/Sprites/` holds the working copies (`level2.png`, an alternate level; `.bmp` versions before alpha was added) and `Sprites/Design Files/` the level paint and mask and an animated GIF of the walk. Kept as they were (about 45 MB; most of it is the 7 MB BMPs and duplicate PNGs).

## Cleaning
- `BEPE.cs:29`: swear word in a comment → `****`.
- `BEPE.cs:325`: swear word in a comment → `Bull****`.
- `BEPE.cs:412`: swear word in a comment → `****ed`.
- `Player.cs:279`: rude word in a comment → `****`.
- `BEPE.cs` is Windows-1252, not UTF-8 (two curly quotes in an Xbox `#if` comment, line 335); left as is.
