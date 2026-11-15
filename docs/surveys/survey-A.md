# Survey A: GrappleGranny and PhonoJack

Both are seeded in `~/Projects/xna-demos` (not committed). Verdicts: **GrappleGranny: SHOW. PhonoJack: SHOW** (as a movement and art demo; it's thinner than GrappleGranny, see below).

---

## 1. GrappleGranny ("Grapplin' Granny", Pixel Peasant Concept Demo 2011)

### Copy picked
`OldCode/GrappleGranny/` has the main copy (`GrappleGranny.sln` + `GrappleGranny/`) and `Backup/` with four snapshots: Prior To Verlet (2011-04-19), Prior To Rope Collision (05-02), Prior To Levels (05-08) and Prior to 3D (05-09). **I picked the main copy.** A diff against the newest backup ("Prior to 3D") shows the main copy is a superset of it: 9 levels instead of 6, the follow camera (render target + re-projected quad), the "NEW CONTROLS" touch-zone scheme with its three pad textures, and a newer menu screen. It's also the copy whose `bin/` holds level6–8 and touch-pad `.xnb`s. Odd dates (main `Game1.cs` 04-23 vs backup 05-09) come from the backup being a copy made later; the code says main is newer.

### What it is
A Windows Phone 7 (XNA 4.0, Reach) physics puzzler at 800x480 landscape, fixed 30 fps. Granny is a ball (radius 9) on a single-screen level painted as a colour mask: sky blue is open, grey/blue are solid and can be grappled, yellow is bouncy, red kills, green is the goal. Off-screen also kills.
- **Flow:** splash (5 s or a touch) → menu (PLAY or NEW CONTROLS) → 9 levels → end screen with total time and attempts → back to splash. After dying or finishing a level, touch three points to restart or continue.
- **Launch:** press anywhere, drag back, release; the power is the drag length capped at 200 px. Red crosses show the press point, the drag point and the aim.
- **In flight there are four states:**
  - *Freefall:* gravity 9.81 with 25 px per metre, top speed capped. Sub-stepped collision against the mask: 360 sample points round the circle, 0.7 bounce, tangential friction, extra bounce on yellow, and a push out of walls.
  - *Grapple:* the rope fires instantly in a straight line to the first grey, blue or green pixel. It's a Verlet chain of about 4.5 px segments that reels in at 0.0004 px/ms per segment (down to 2 px). Constraints relax 100 times a frame, Granny's end weighs 10 times a rope segment, and the segments are pushed out of walls.
  - *Glide:* strong vertical damping, 0.2 g. Drawn as a glider flipped to the direction of travel.
  - *Parachute:* damping on both axes, 0.2 g. Drawn as a parachute turned against the velocity.
- **Controls:**
  - *PLAY* (multi-touch, fixed camera): 1 finger grapples to that point, 2 glide, 3 parachute, none freefalls.
  - *NEW CONTROLS* (touch zones drawn at alpha 0.25, follow camera centred on Granny): left strip freefall, centre grapple toward the touch (relative to screen centre), top right glide, bottom right parachute held (release returns to the state before it).
- **HUD:** level, attempt and time top-left; FPS top-right.

It's short and physical, and the Verlet rope is the interesting part to watch.

### How complete
It runs end to end: 9 playable levels, menu, death, level complete, end screen and timing. Unfinished bits: per-level tool limits exist in data but aren't enforced (the menu says "coming soon"); `level` drops `numGlide`; there's no sound; it's touch only (no `Program` for Windows).

**Verdict: SHOW.** A complete little game with a satisfying rope.

### Port notes
- **Files:**
  - `Game1.cs` (711 lines): state machine, input mapping, launch, drawing, camera.
  - `Granny.cs` (438): ball physics and mask collision.
  - `GrapplingHook.cs` (231): rope ray-cast, Verlet, constraints.
  - `level.cs`: start position and mask array. `GlobalVariables.cs`: enums, colours, constants.
  - `inputEngine.cs`: TouchPanel to a touch-point list with time touched. `fpsCalculator.cs`.
  - About 1,750 lines in total.
- **XNA APIs:** SpriteBatch (tint, rotation, origin, flip), SpriteFont (2 fonts), `Texture2D.GetData<Color>` for the masks, one RenderTarget2D + BasicEffect + `DrawUserIndexedPrimitives` (only to scroll the whole level for the follow camera), TouchPanel. No shaders, audio or physics library.
- **What a port needs:**
  - *CPU-side pixel access to the level PNGs* with exact colours (no premultiply). Decode the PNG on the CPU rather than reading back a GPU texture. Use whatever PNG decoder the launcher already references; runs have no network, so it must be in the repo or the NuGet cache.
  - *A fixed 30 Hz update:* the Verlet step uses dt², so the feel depends on 1/30 s.
  - *Follow camera:* in Yak2D, just a 2D camera offset (draw the level at -granny+centre). Keep the original's red clear colour outside the level.
  - *Desktop input mapping* (touch-only originally). Suggested:
    - Left-drag to launch.
    - In flight, hold left mouse to grapple toward the cursor (release → freefall). This is the PLAY scheme with "1 finger" = LMB.
    - Hold right mouse to glide; hold Space (or middle mouse) for the parachute.
    - Enter/Space/click for "touch 3 points to continue".
    - Keep NEW CONTROLS as an option: click zones = the same rectangles, with the follow camera.
- **Hard bits:** none really. The collision is brute force (360 samples, plus a do-while push-out that can loop if the ball spawns embedded); keep it faithful, it's cheap at 800x480.
- **Size of a faithful port:** about 900–1,200 lines of C#.
- **Tickets (2 runs):**
  1. **Core game:** level masks, launch, ball physics, Verlet grapple, glide and parachute, death and goal, 9-level progression with the HUD, fixed-camera "PLAY" scheme with mouse/keyboard mapping. Acceptance: all 9 levels load, the rope attaches only to grey/blue/green, red/off-screen kills, green completes. About 800 lines.
  2. **Screens and second scheme:** splash, menu (click regions as in `menuscreen.png`), end screen with totals, the NEW CONTROLS zone scheme with the follow camera and pad overlays, FPS. About 300–400 lines.
  
  These could be one run if the launcher scaffolding is already there.

### Paths written
- `legacy/GrappleGranny/`: 42 files (41 copied + README.md), about 530 KB.
- `assets/GrappleGranny/`: 21 files (20 PNG + MANIFEST.md), about 280 KB.
- No `.xnb` needed: every texture has its PNG source.

### Cleaning changes
- `legacy/GrappleGranny/GrappleGranny/GrappleGrannyContent/menuscreen.png` and `assets/GrappleGranny/menuscreen.png`: the image text had "shit" twice ("YELLOW is bouncy shit." at about x16–46, y434–452, and "grapple onto GREY boring shit" at about x503–545, y434–452). Both were painted over in the background orange and redrawn as `****` (ImageMagick, Liberation Sans Bold). I checked the result by eye.
- No changes were needed in text files: none of the grep list hit (the only matches were XML schema `http://` URLs and version strings).

---

## 2. PhonoJack ("Project Beat: Phono Jack", concept build v0.08, 2010-04-28)

### Copy picked
`OldCode/PhonoJack/` (solution `Ape2D.sln` with projects `Ape2D` and `Beat`, last saved 2010-04-28). **I picked this one.** `OldCode/Ape2D/` is an earlier snapshot of the same solution (2010-03-28: `Beat/screenLevel.cs`, `Ape2D/Components/Player.cs`, plus a `SloppyFX` XACT project). It has no enemies, no front end, no 3D canvas and no XML levels, so PhonoJack/ supersedes it. Other related copies:
- `OldCode/Beat Experimental Platformer Engine/` (Feb 2010) is the even earlier movement test, already seeded by another group as `legacy/BeatPlatformer`.
- `OldCode/Shmup/v0.01/PhonoSmush` is a different game.

**For the manager:** no one needs to seed `OldCode/Ape2D/Beat` separately unless you want the March snapshot kept. I didn't copy it, per the brief.

**How I treated Ape2D:** in this copy the game code lives *inside* the `Ape2D` project. `PhonoJackPlatformer`, `FlamerPlatformer`, `screenPlatformer`, the tiled level and parallax layers, and the collision calculator are all in `PhonoJack/Ape2D/`, while `Beat/` is only the shell (Game1, GameDirector), content and config. Copying `Beat/` alone would have lost the game. So I copied only the **game-specific** Ape2D folders:
- `Components/GameScreen/PlatformerComponents/`
- `Screens/`
- `EngineClasses/Game/PlatformerClasses/`

I left the engine core out (README lists it and points at the source path). That's 21 `.cs` files, about 5,200 lines, beside `Beat/`.

### What it is
A side-scrolling platformer concept at 1280x720 with a variable timestep (speeds in px/ms × frame ms). XNA 3.1 on Windows, with an Xbox 360 project copy.
- **Start:** the screen is a real 3D scene. A white "front-end" canvas (text menus: "SPLASH SCREEN" → "FRONTEND - Press Start" → "Play Game / Level Select / Options") fills the view, with the game canvas, showing the `logoscreen.png` title art, floating in front of it at a slight angle.
- **Play Game:** the camera swings (sine ease over about 0.6 s, after a 1 s wait) to a close, slightly oblique view of the game canvas. The level loads and, about 100 frames later, `menumusic3` (a 22 s, 174 bpm track) plays once.
- **Gameplay:**
  - PhonoJack (105x135, nicely hand-drawn) walks and runs with acceleration and deceleration. Hold Z / pad A for high acceleration. Running is over 0.6 px/ms; max 1.0.
  - He skids when reversing, and jumps with X / pad B: an instant 1.2 px/ms, plus up to 250 ms more while held, with a head bounce.
  - He slides down green "sticky" walls at half gravity, plays a slide animation, and wall-jumps off them.
  - He steps up slopes whose rise over half the foot length is ≤ 1, bounces off steep walls above a speed threshold, and bounces off the world edges.
- **Level:** one 17x6-tile level (256 px tiles from a 4x4 sheet, with per-tile flips; 4352x1536 world). The camera centres on PhonoJack and clamps at the edges.
- **Background:** five parallax layers cut from one sheet (sunset gradients, black city skylines, a tower) with different scroll factors. Blimps (13-frame strip) spawn at random and drift across.
- **Enemies:** two Flamers (75x115, 10-frame walk) patrol, turn, stop and shoot 11-frame fireballs that fly until they hit the level. **Nothing deals damage.** The punch, kick, blast, crouch, stance and hurt sprites exist but aren't wired up, and the Flamer hurt state is never entered.
- **Extras:** a debug cross-hair moves with the DPad. Holding S, D or F + N/B/G/O/P/A (or the pad equivalents) switches the game canvas between "Textured" and 15 post-process pixel shaders: negative, blur, greyscale, two colour shifts, sharpen, emboss, chalk, three wavy effects, a mouse spotlight, a mouse gravity warp, a mouse curved-wall warp, and a distortion-map sweep. Escape / pad Back quits.
- **Input gap:** the front-end menus only listen to a game pad (DPad, Start, Back). On a keyboard you can't get past the menu, but in game the keyboard works.

### How complete
- **Works:** a polished movement prototype. Running, jumping, wall-sliding and the art and parallax all work.
- **Missing:** goals, damage, combat, scoring, more levels, and the Level Select and Options screens (stubs).

**Verdict: SHOW**, as a "run around and wall-jump" demo. The character art, parallax and feel are worth a couple of minutes; the 3D camera swing and the shader toggles are a nice extra. If the launcher wants only games with goals, it drops to LEGACY ONLY, but I'd show it.

### Ape2D features PhonoJack uses (what a port must reimplement)
1. **Game loop and screens:** a `GameDirector` that reads `gameDirectorConfig.xml` (resolution 1280x720, renderin3D, version). Two "canvas managers" (front end, game), each with a screen stack (`GameScreen` with components). Components have Load/Update/Draw and a draw order. Port: a demo state machine and a list of draw-ordered entities; no need for the canvas/screen-stack framework.
2. **XML config loading** (`XmlReaderWriter`): node value and attribute reads, plus bool/int/float/Vector3 and comma-list parsing. It reads:
   - `SimpleLevelConfig.xml`: tile size, sheet layout, file names, the parallax table, player start.
   - `SimpleLevel.xml`: a 17x6 grid of `index` + `rotation` (the "rotation" is a flip code: 0 none, 1 H, 2 V, 3 H+V; index 13 = empty).
   - `SimpleLevelObjects.xml`: Flamer spawn points.
   - `PhonoJack.xml` and `Flamer.xml`: physics constants and animation tables.
   - `Camera3D.xml`: start and game camera position/focus.
   - `style.xml`: menu colours and positions.
   - `Playlist.xml`: bank bpm and tracks.
   
   Port: `System.Xml` reads of these exact files (copy them into the port's data).
3. **Tiled level rendering** (`TiledLevelLayer`, 735 lines, mostly 9 repeated cases): draws the visible 256 px tiles with SpriteBatch source rectangles and SpriteEffects flips, and computes the centre-screen world position from the player's screen and world position.
4. **Per-pixel collision mask** (`WorldCollisionCalculator`): splits the mask sheet (`L1-BGCol.png`) into per-tile `uint[256,256]` arrays (`GetData<uint>`). `ReturnCollisionPoint(x, y)` maps world → tile → flip-adjusted pixel. Values: `0x00FFFFFF` clear, `0xFF00FF00` green sticky wall, 1 = off-world, anything else solid. "RED" and "BLUE" are both defined as 2 and never occur. Port: CPU-decoded mask, the same lookup.
5. **Platformer character physics** (`BasePlatformerCharacter`, 496 lines):
   - frame-time integration, gravity with a factor;
   - a sideways wall-probe line up the leading foot edge, giving slope-step / wall-hit / bounce;
   - a foot-line ground probe that pushes up until clear;
   - a head probe with bounce;
   - world-edge bounce;
   - camera-tracking screen position for the player; screen position relative to the player for everything else, with off-screen update and draw culling.
6. **Player controller and animation** (`PhonoJackPlatformer`, 948 lines): states STATIONARY/WALKING/RUNNING/JUMPING, skid, jump confirm frames, variable jump, wall-slide detection (green within 4 px at mid-body), wall-jump, sprite-sheet frame timing (ping-pong for jump and slide), and horizontal flip.
7. **Flamer AI and projectiles** (`FlamerPlatformer` 567, `Projectile` 336, `ProjectileLoader` 91): patrol with direction-change, shoot and move-after timers; spawns fireballs into a static list that the screen adds and removes; the projectile animates and dies on the mask.
8. **Parallax background** (`ParralaxLayer`, 403 lines): N layers, each a mini-grid of tiles cut from a sheet by pixel rectangles, repeated horizontally, with horizontal and vertical scroll factors and a bottom offset from the floor. Plus `BaseBackgroundObject` (the animated blimp drifting at its own parallax).
9. **Input** (`InputHandler`, 827 lines): pressed/held/released for keyboard and game pad, left stick, and mouse position. Port: Yak2D input, keyboard and game pad.
10. **3D canvas presentation** (RenderEngine, Camera3D, canvas managers):
    - each canvas is drawn to a 1280x720 render target, then drawn as a textured quad in a perspective scene (FOV 45°);
    - the front-end quad is at z -6, 6.4x3.6 units; the game quad is at z ≈ -4.1, 1.86x1.05 units, offset (+0.7, +0.7) and tilted (z -4.2 at the left edge, -4.0 at the right);
    - the camera moves from (0,0,0)→(0,0,-100) to (0.563,0.7,-2.85)→(11,0.7,-100) on game start.
    
    Port: Yak2D's 3D mesh-render stage with a 3D camera and two textured quads, or fake it with a 2D zoom and pan of the game surface. **Optional:** I'd put it in a separate ticket.
11. **Post-process shaders** (`Beat/Content/ShaderFiles/shaderEffect.fx`, HLSL ps_2_0, 16 techniques; uniforms: timer, mouse x/y, colour texture, distortion texture). Plus `DistortionTextureHandler`, which renders the distortion map each frame. Port: Yak2D CustomShader (GLSL), one per effect. **Optional.**
12. **Sound** (`SloppySounds/MusicEngine.cs`, XACT): loads banks per `Playlist.xml`; plays cue 4 of "menu" once. The beat-sync cursor logic exists but nothing uses it. Port: MiniAudioEx plays `menumusic3.wav` on level start (maybe looped).

**Not used by PhonoJack** (skip): `SkyLayer` (and `sky.png`), `FastWaveSimulator`, `Sprite`/`ExampleComponent` beyond the cross-hair, `Log`, `screenMainMenu` and `mainmenu.png`, the Level Select and Options screens, the beat-synced cursor, the sound effects (clicks), and the test-song banks.

### Port notes
- **Size of a faithful port:** about 2,000–2,500 lines of C#. The original is ~5,200 game lines plus engine, with heavy duplication (TiledLevelLayer's 9 cases, three probe loops).
- **Hard bits:**
  - Exact collision-mask values (decode the PNG on the CPU, no premultiply).
  - Frame-time-based physics: keep ms units, or run a fixed 60 Hz step with frametime = 16.67.
  - Parallax table semantics (the grid indexing in `screenPlatformer` is "odd way round").
  - The 3D canvas, if wanted.
  - Menus need keyboard mapping (Enter/arrows/Escape).
- **Tickets (4 runs):**
  1. **Level, collision and camera:** parse `SimpleLevelConfig.xml` / `SimpleLevel.xml`, draw tiles with flips, the mask lookup, five parallax layers, blimps, a camera that follows a debug cursor or free scroll. About 700 lines. Acceptance: the mask lookup returns clear / solid / green at known points; all tiles draw at the right flips.
  2. **PhonoJack:** base character physics plus the player controller and all six animation sets, keyboard and game pad, wall slide and wall jump, camera tracking. About 900 lines.
  3. **Flamers and fireballs**, plus the title flow: `logoscreen.png` → Enter → level, music on start, Escape back to the launcher. About 600 lines.
  4. **Optional "Ape2D presentation":** the 3D canvas swing (mesh stage or 2D fake) and the post-process shader toggles ported to GLSL CustomShaders (start with Textured, Negative, GrayScale, Blurred, MovingWavy, SpotLight, Test/distortion). About 600 lines + shaders.
  
  Tickets 1–3 make the demo; 4 is a bonus.
- **Yak2D notes for the tickets:**
  - 1280x720 window.
  - Sprite sheets are single-row strips; frame size is in the name.
  - Keep printable-ASCII text (the built-in fonts are ASCII only).
  - CustomShader rule: texture at binding 0, sampler at 1; give unused texture slots their own 1x1 texture (desk memory).

### Paths written
- `legacy/PhonoJack/`: 101 files (100 copied + README.md), about 37 MB: `Beat/` whole (sources, XML, `.fx`, PNGs, WAVs, XACT project and banks), `Ape2D.sln`, and the game-specific `Ape2D/` folders listed above. Most of the size is the WAVs (11.7 MB), `menu.xwb` (11.7 MB), `sky.png` (6.4 MB) and `logoscreen.png` (1.8 MB).
- `assets/PhonoJack/`: 34 files (33 + MANIFEST.md), about 16 MB: screens 3, level 4, PhonoJack sprites 14, Flamer sprites 4, fx 2, audio 6 WAV.
- Nothing needed converting: all PNG and 16-bit PCM WAV. The XACT `.xwb` banks hold the same WAVs, so I didn't extract them. No `.xnb` is needed.

### Cleaning changes
- `legacy/PhonoJack/Beat/Beat.csproj:18` and `legacy/PhonoJack/Beat/Xbox 360 Copy of Beat.csproj:18`: `ManifestCertificateThumbprint` (ClickOnce signing cert hash) → `REMOVED`.
- Not copied: `Beat/Beat_TemporaryKey.pfx` (signing key).
- No swear words, slurs, credentials, emails, IPs or personal paths in the copied text files. Only XML schema URLs and version strings matched. Mild comments ("Dirty code", "Horrible Dirt", "START THE MADNESS", "cos im a noob") are kept.
- The one swear in the PhonoJack copy ("Not so f*** fast", `Ape2D/EngineClasses/EffectsClasses/DistortionTextureHandler.cs:17`) is in engine code I didn't copy. If anyone later seeds Ape2D, clean it.
- The source files carry "Copyright (C) AlzPatz, 2010" headers (normalised to AlzPatz in legacy/).
- I looked over the images: no rude text found.

---

## Open points for the manager
- **PhonoJack verdict:** I chose SHOW. If the launcher bar is "has a goal", it's LEGACY ONLY.
- **Overlap:** PhonoJack's `Beat` project shares its name with the other group's `legacy/BeatPlatformer` (the Feb 2010 BEPE test). Different code, same game lineage; the folder names keep them apart.
- **`OldCode/Ape2D/`** (March 2010 snapshot of PhonoJack + `SloppyFX`) is not seeded anywhere. It's superseded, so I'd leave it.
