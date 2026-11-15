# Survey B: Shmup, VerletRope, Fast2DRipple, DemoDash, BeatPlatformer

Side chat c-20261115-011003-b6adad, 2026-11-15. Everything written into `~/Projects/xna-demos` (uncommitted). Nothing under `OldCode/` was changed.

## Summary

| Demo | XNA | Verdict | Launcher entry | Port size |
|---|---|---|---|---|
| BeatPlatformer | 3.1 PC | **SHOW** | its own entry | ~450 lines, 1 ticket |
| Shmup | 3.1 PC | **SHOW** (attract-mode toy) | its own entry | ~450 lines, 1 ticket |
| VerletRope | 4.0 WP7 | **SHOW** | "Toys" group | ~200 lines |
| Fast2DRipple | 4.0 WP7 | **SHOW** | "Toys" group | ~200 lines |
| DemoDash | 3.1 PC | **SHOW** | "Toys" group | ~250 lines |

Grouping: VerletRope, Fast2DRipple and DemoDash are each one screen of one idea with no menus, so they fit one **"Toys"** launcher entry with three sub-demos (left/right or 1/2/3 to switch, Esc back). Shmup and BeatPlatformer have their own art and a world to move about in: own entries.

Copy choice: every demo had exactly one copy, except Shmup (see there). I searched all of `old_code/` by folder, solution and file names (`Programs/`, `Programming/`, `Executables/`, `other/`, `repos/`); no other copies exist. Related but different projects: Ape2D/Beat and PhonoJack/Beat (the later Beat game BEPE led to), GrappleGranny (uses the rope art byte for byte, so VerletRope is its rope prototype), FeedMe's PPGE `obj_Verlet2DWaveSimulator.cs` (a later ripple).

Rule calls I made:
- Left out `*_TemporaryKey.pfx` (ClickOnce signing keys) in DemoDash and BeatPlatformer: they count as secrets.
- Left out Shmup's two `Backup/` folders: VS conversion backups, `.cs` identical, no Content.
- Kept BeatPlatformer's whole `Content/` source art as the rules say, including working BMPs and duplicate PNGs: 45 MB on disk. Duplicates are identical files (git stores them once) and the BMPs compress well, but if the manager wants the repo lean, `Content/Sprites/*.bmp` and `Content/Sprites/Design Files/*.bmp` (about 23 MB) have near-identical PNG twins and could go.
- Kept `.ico` and phone tile PNGs (tiny, part of the projects).
- Shmup `PublishUrl` `http://localhost/PhonoSmush/` kept: VS's default, not a real server.

---

## 1. BeatPlatformer ("Beat Experimental Platformer Engine", BEPE)

**What it is.** The February 2010 movement test for "Beat", the PhonoJack platformer. 1280x720 window, a 5120x1440 level (4x2 screens) of dark mossy hills and floating rocks over a parallax cloud sky (scroll 0.2) and green hills (0.35, wraps every 2 screens). The camera centres on PhonoJack and clamps at the level edges. Controls: Left/Right arrows (or left stick) accelerate, release to decelerate, Space (or A) jumps, Esc quits. Collision is per pixel against the level image: he steps up slopes up to his speed, bounces back off steeper walls, lands on floors, rebounds off ceilings. PhonoJack is an 8-frame walk strip at half scale, flipped to face his direction. Two props, "distortionman" (caped villain, 3-frame flicker) and "scratch" (a guy with a giant gun), are drawn at fixed **screen** positions (they don't scroll with the level; looks like a placeholder). FPS in the window title.

**How complete.** Runs end to end as a movement sandbox. No enemies, goal, sound or screens. Feels like early Sonic-style pixel terrain: fun for a couple of minutes because of the art and the parallax.

**Verdict: SHOW.** The best-looking of this group, and the root of the Beat/PhonoJack line.

**Port notes.**
- Files: `BEPE.cs` (Game1: loading, draw, `CalculateLayerAndCharacterScreenPositions`, 452 lines, about half comments), `Player.cs` (`ProcessInputAndMovement`, the physics and pixel collision, 335 lines with a big commented-out block).
- APIs: SpriteBatch only (source rects, scale, origin, FlipHorizontally), Keyboard + GamePad, `Texture2D.GetData<uint>` to copy the level into a `uint[w,h]` collision map. No audio, fonts, shaders or RenderTargets.
- Timestep: **variable**; every speed is per millisecond of real frame time (`gameTime.TotalRealTime` deltas). Port with the frame delta in ms. Gravity 0.008, jump -2.5, max x speed 1.0, decel 0.0025 (all per ms).
- Hard bits: (1) Yak2D can't read a texture back, so the port needs a CPU decode of `level.png` (e.g. StbImageSharp or ImageSharp package) for the collision map; treat **alpha 0 = empty**. The XNA code compared to `16777215` (0x00FFFFFF, transparent white) which is how XNA 3.1 handed back transparent pixels; the PNG's transparent pixels are (0,0,0,0). (2) The sky/hills wrap maths draws partial rectangles, including a 1-px overlap; port it literally or simplify to "draw tile at offset mod width, twice". (3) The walk strip's frames are 222 wide but the code steps 220 and asks for 355 high on a 335-high image: use 222x335. (4) The step-up loop in `Player.cs` can index y-1 below 0 at the top edge; clamp.
- Size: ~450 lines C#. **One ticket.**

## 2. Shmup (PhonoShmup, solution "PhonoSmush")

**What it is.** A shoot-'em-up prototype: PhonoJack flies a little flaming rocket car (4-frame animation) on the left of a 1280x720 screen; Up/Down arrows move him between the top and bottom borders. Two tile layers scroll left: a blue circuit-board back layer (128 px tiles, random flips) and a brown fore layer of walls, metal borders and cable pipes framing the play area (256 px tiles). The whole world is drawn through a camera at zoom 0.75 that slowly rotates toward a random angle in -45..+45 degrees, then picks a new one, so the tunnel lazily tilts. Coloured animated "buttons" spawn off the right edge at random intervals and drift left. A debug overlay prints rotation, rotation span and target.

**How complete.** A stub of a game: no shooting, no collision with buttons (TODO in code), no score, screens or audio. Known quirks: yellow buttons never spawn (`Next(0,3)` excludes 3), and spawn timing/colour/height reseed `new Random(...)` from the clock's milliseconds each call, so values repeat in runs.

**Verdict: SHOW**, as an attract-mode toy: the rotating, zoomed-out parallax tunnel with the original art is pleasant to watch and steer for a minute or two. If the manager wants only things with play, this is the weakest show; it would not hurt to demote it to LEGACY ONLY.

**Port notes.**
- Files that matter: `LevelDirector.cs` (update/rotation/draw, 224), `ButtonManager.cs` (117), `Level/BackLayer.cs` (105), `Level/ForeLayer.cs` (200), `Entities/*.cs` (Entity animation base, Button, PhonoJack: ~200), `Camera.cs` (65). Skip `InputHandler.cs` (827 lines of the operator's Ape2D input class, only used for two key checks) and `FpsFrameCounter.cs`.
- APIs: SpriteBatch with a transform matrix (translate, rotate Z, scale 0.75, recentre), source rects, Flip H/V, `SpriteBlendMode.AlphaBlend` immediate; Keyboard; GamePad stick read but unused. Spritefont only for the debug overlay (drop it, or use a built-in font).
- Yak2D: a world Camera2D with zoom 0.75 and rotation does the camera; flips via texcoords. Movement is per millisecond for layers (variable step) and per update for Phono and buttons (assumes 60 Hz): run at fixed 60.
- Size: ~450 lines. **One ticket.** Whether to fix the yellow-button bug is a call for the ticket (I'd fix the yellow one, it's clearly unintended).

## 3. VerletRope ("Verlet Integration Test - Rope")

**What it is.** WP7 physics toy, 480x800 portrait. A 50-segment rope pinned at (240, 400) with a heavier ball (mass 7 vs 1) on the end; touch and drag to pull the ball, let go to swing it. Two Verlet steps per update (gravity 75 px/s^2) and 100 constraint-relaxation passes (4.5 px spacing, mass-weighted at the ball). Rope drawn as 5x5 dots, ball as a 25x25 circle, FPS text.

**How complete.** Complete as a test; runs and feels right. It is the prototype of GrappleGranny's rope (same art files byte for byte).

**Verdict: SHOW** in the Toys group. A minute of swinging is satisfying.

**Port notes.** `Rope.cs` (161) is all the physics, plain floats; `Game1.cs` draw loop; `input.cs` is a touch wrapper → replace with mouse (left button held = drag). Fixed 30 Hz update (`TargetElapsedTime = 333333`), and the integration uses `ElapsedGameTime` squared, so keep a fixed 30 Hz step for the same feel. 480x800 portrait is taller than a 720 launcher window: draw in a centred 480x800 area scaled by 0.9, or move the pin up (the rope hangs from mid-screen, so a 480x720 area with the pin at y=320 loses nothing). ~200 lines.

## 4. Fast2DRipple (Fast2DRippleProgram)

**What it is.** WP7 water-ripple effect, **CPU, not a shader**: the classic two-buffer height-field ripple on a 240x136 float grid (neighbour average x2 minus previous, damped 1/64), mapped to colours (deep blue → cyan, white above max) into a `Color[]`, uploaded with `Texture2D.SetData` every draw, stretched to 800x480 landscape. Random raindrops on ~40% of updates; touching/dragging raises a small diamond of cells.

**How complete.** Complete as an effect; runs.

**Verdict: SHOW** in the Toys group. Rain on a pixelated blue pond plus finger-drawn wakes; nice for a minute.

**Port notes.** All in `Game1.cs` (450 lines, ~150 of real logic: `rippleSim`, the colour map, a touch tracker to replace with mouse-held). Fixed 30 Hz update (ripple speed is per update). Yak2D: re-create the 240x136 RGBA texture from data each frame (destroy the previous one), point-sampled when stretched; use Yak2D ≥1.3.0, since `CreateRgbaFromData` drew upside down on OpenGL before that. A fragment-shader version would be faster but isn't faithful or needed at this size. ~200 lines.

## 5. DemoDash ("DEMO Dash")

**What it is.** Mouse demo of a dash/jump move. Left-click places up to 20 target markers; middle-click sends the black-and-cyan "man" (half scale) through them in order; right-click clears. Enter toggles CURVE (each hop a quadratic Bezier bulging 300 px to the side, sine ease in-out) and DASH (straight line, cosine ease-out); Space toggles a 10-ghost trail. 800x600, 25 updates per hop.

**How complete.** Complete as a demo; runs end to end. No level or goal.

**Verdict: SHOW** in the Toys group: drawing a path and watching him swoop through it with a trail is fun briefly.

**Port notes.** One file, `Game1.cs` (290). SpriteBatch with origin/scale, Mouse (left/middle/right), Keyboard. Fixed 60 Hz (movement is per update). Middle-click is awkward on a laptop trackpad: also bind G (or Right-click+Shift) to "go", and show a one-line key help. ~250 lines.

---

## Suggested tickets

1. **BeatPlatformer: port BEPE movement test** — level/sky/hills parallax, pixel collision from a CPU-decoded `level.png`, walk/jump, props. Assets in `assets/BeatPlatformer/`. Needs a PNG decode package available offline in the run (check the nuget cache first). ~450 lines.
2. **Shmup: port the rotating parallax shmup prototype** — layers, rotating zoomed camera, Phono with Up/Down, drifting buttons, no debug overlay; fix the yellow-button spawn. Assets in `assets/Shmup/`. ~450 lines.
3. **Toys entry: VerletRope, Fast2DRipple, DemoDash** as three sub-demos under one launcher entry, mouse input replacing touch, each on its own fixed step (30/30/60 Hz). ~650 lines total; one run, or split into three if the launcher already has a sub-demo pattern (then they can run in parallel).

All three depend only on the launcher frame existing.

## Paths written

| Path | Files | Size |
|---|---|---|
| `legacy/Shmup/` | 30 (incl. README.md) | 516 KB |
| `legacy/VerletRope/` | 18 | 160 KB |
| `legacy/Fast2DRipple/` | 12 | 88 KB |
| `legacy/DemoDash/` | 14 | 1.4 MB |
| `legacy/BeatPlatformer/` | 32 | 45 MB |
| `assets/Shmup/` | 9 (8 PNG + MANIFEST.md) | 360 KB |
| `assets/VerletRope/` | 3 | 60 KB |
| `assets/DemoDash/` | 3 | 220 KB |
| `assets/BeatPlatformer/` | 7 | 7.5 MB |
| `assets/Fast2DRipple/` | none: the effect generates its own texture, no art/audio/fonts | — |

No audio anywhere in this group; no `.xnb` kept (every texture had a source PNG/BMP). Only conversion: Shmup `1x1.bmp` → `1x1.png` (`magick ... PNG32:`). Fonts used: Arial 11 (Shmup, debug overlay), Segoe UI Mono 14 (VerletRope, FPS); both replaceable by Yak2D built-ins.

## Cleaning changes

| File:line | Before (category) | After |
|---|---|---|
| `legacy/BeatPlatformer/.../BEPE.cs:29` | "pretty fucking special" (swear) | "pretty **** special" |
| `legacy/BeatPlatformer/.../BEPE.cs:325` | "FPS Bullshit" (swear) | "FPS Bull****" |
| `legacy/BeatPlatformer/.../BEPE.cs:412` | "cant be fucked to write about it" (swear) | "cant be ****ed to write about it" |
| `legacy/BeatPlatformer/.../Player.cs:279` | "scale the prick" (rude, in a comment) | "scale the ****" |
| `legacy/Shmup/PhonoSmush/Properties/AssemblyInfo.cs:11,13` | a person's name as company/copyright (personal name) | `REMOVED` |
| `legacy/Shmup/PhonoSmush/InputHandler.cs:1` | operator's full name in a copyright comment (personal name) | `REMOVED` |
| `legacy/DemoDash/DEMO Dash/DEMO Dash.csproj:22` | `C:\Users\<surname>\Desktop\DSH\` publish path (personal path) | `REMOVED` |

Searched case-insensitively for every word in the rules plus prick/bloody, passwords/secrets/keys, emails, http/ftp URLs, IPv4 addresses, Windows user paths and names; file and folder names checked too (none needed renaming). No really bad sentences found, nothing deleted. Each change is also listed in the demo's `legacy/<Name>/README.md`.

## Unsure / for the manager
- Shmup's AssemblyInfo named another person's machine and its code style differs from the operator's: it may have been co-written with a collaborator in 2010. Worth a word with the operator before showing it as theirs.
- BeatPlatformer legacy is 45 MB; see the BMP trimming option above.
- I couldn't run any of these (XNA); behaviour comes from reading the code.
