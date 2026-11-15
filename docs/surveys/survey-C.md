# Survey C: car, golf and tool projects

Group C: GoodOleGolf, TotrSkillTreeCreator, CarSim, CarPhysicsFarseer, CarPhysicsTest (+ `car stuff`). Surveyed 2026-11-15 by side chat c-20261115-011012-dd58d7. Nothing was committed.

## Summary

| Demo | Year / XNA | Verdict | Launcher entry | Port size |
|---|---|---|---|---|
| GoodOleGolf | 2011, XNA 4.0 WP7 | **SHOW** | "Good Ole Golf" | 1 ticket, ~700–900 lines |
| TotrSkillTreeCreator | 2012, XNA 4.0 in WinForms | **LEGACY ONLY** | none | – |
| CarSim (DragSimFirstTest) | 2009, XNA 3.0 | **SHOW** | "Drag Sim" (side-on drag strip with torque readouts) | 2 tickets, ~1100 lines |
| CarPhysicsFarseer | 2012, XNA 4.0 + Farseer 3.3 | **SHOW** | "Car Handling" (top-down F1 on a track) | 3 tickets, ~1800 lines |
| CarPhysicsTest | 2011, XNA 4.0 WP7 | **LEGACY ONLY** | merged into "Car Handling" by lineage, no own entry | – |

**One or two car entries:** the two top-down car demos should be **one** entry, "Car Handling", ported from CarPhysicsFarseer. Car Physics Test is the 2011 prototype of the same model, and its `TorqueCurve` and `Frictional_Slip_Model` classes were carried into the 2012 project nearly verbatim. Its car can't rotate (the body-rotation integration is commented out), and it is touch-only. The 2009 drag sim is a different thing: side-on, longitudinal only, and with gauges. It is worth its own entry. The three projects form one line of work: drag sim (2009) → Car Physics Test (2011) → CarPhysicsFarseer (2012). The launcher text can say so.

**Physics library: use Box2D.NET 3.1.654** (NuGet id `Box2D.NET`, author ikpil, pure managed C#, lib for netstandard2.1/net8/net9/net10, no native code, no dependencies). It is in the offline cache (`~/.nuget/packages/box2d.net/3.1.654`), and gas2d on this desk already pins it (`<PackageReference Include="Box2D.NET" Version="[3.1.654]" />`, wrapped in `gas2d/src/Gas2d/Physics/Box2DNet/Box2DNetWorld.cs`, a working reference for its API). Other options: Aether.Physics2D, Velcro/Genbox and Farseer are **not** in the cache, so runs can't use them. `HughPH.Box2D` 2026.4.30.141 is cached, but it binds native `libbox2d.so`/`box2d.dll` (with a JetBrains.Annotations dependency). Native libs have already bitten this desk on Ubuntu's RID mapping, so avoid it.
Why a library rather than a hand-written model: the car's own model (engine, clutch, gearbox, tyres, load transfer, surfaces) is already hand-written and only *outputs impulses at the wheel points*. What Farseer actually supplies is rigid-body integration of one box plus **collision and response against 167 static convex polygons and a boundary loop**, with restitution 0.7 and friction 0.4/0.5. Writing box-vs-convex-polygon contact with restitution, friction and CCD by hand is more code and more risk than mapping onto Box2D v3. Every polygon has 3–8 vertices, which fits Box2D v3's limit of 8 (`B2_MAX_POLYGON_VERTICES`, the same as Farseer 3.3's `MaxPolygonVertices = 8`).
Mapping: `World(Vector2.Zero)` → `b2DefaultWorldDef` with gravity (0,0) + `b2CreateWorld`; `CreateLoopShape` → `b2CreateChain` (loop = true); `CreatePolygon` → `b2ComputeHull` + `b2MakePolygon` + `b2CreatePolygonShape` on a static body; `CreateRectangle` → `b2MakeBox` on a dynamic body; `IsBullet` → `b2Body_SetBullet` / bodyDef.isBullet; `Fixture.Restitution/Friction` → shape def material (or `b2Shape_SetRestitution/SetFriction`); `ApplyLinearImpulse(i, p)` → `b2Body_ApplyLinearImpulse(id, i, p, true)`; `Step(dt)` → `b2World_Step(world, dt, 4)`; reads → `b2Body_GetPosition/GetRotation/GetLinearVelocity/GetAngularVelocity` and `b2Rot_GetAngle`. (I checked these names against the cached DLL's strings.) Expect to re-tune slightly: Box2D v3's solver (soft step, sub-steps) won't bounce exactly like Farseer 3.3.

---

## 1. GoodOleGolf: SHOW

**What it is.** A side-on 2D golf game for WP7 ("Pixel Peasant Concept Demo 2011"). It runs splash → menu (PLAY) → 4 holes → end screen with the total. Each hole is a 1600x480 image that is both the art and the collision mask (black ground, blue water, yellow sand, green hole, navy air, white non-colliding flag). You pan the hole by dragging and tee off with a two-finger tap. The swing is press-and-hold: a power bar oscillates while you hold, you drag to aim, and on release the golfer's arm sprite does a pull-back, down-swing and follow-through (cosine-eased, 300 ms halves), then the ball launches at `direction × 25 × power`. The ball has gravity, a random wind for each hole (±1 m/s²), 40 px/m, and a speed cap of 50. It collides against the mask by testing 360 points around its 2 px rim along a stepped ray, reflects with 0.6 damping and 0.4 tangential friction, and rests after 1 s still. Water: "Water Hazard!" and a re-tee (+1 shot). Hole: "Hole Complete in N shots". The end screen shows "N shots for 4 holes".

**How complete.** It runs end to end with four playable holes. Missing: the putting control is an empty class and `isongreen` is never set, so every shot is a full swing. Sand slow-down is commented out. Continue/retry needs a 3-finger tap. **Verdict: SHOW.** It's a complete, small, readable mini-game with a satisfying swing animation and ball physics, and it's good for a couple of minutes.

**Port notes.**
- Files: `Game1.cs` (state machine, camera, drawing, ~560 lines), `GolfBall.cs` (mask physics, ~260), `SwingControl.cs` (power/aim/swing animation, ~250; the putting class is a stub), `level.cs` (mask read), `GlobalVariables.cs` (constants and colours), `inputEngine.cs` (touch tracking: drop it), `fpsCalculator.cs` (drop).
- XNA APIs: SpriteBatch; `Texture2D.GetData<Color>` for the masks (the port should read the PNG pixels on the CPU directly, e.g. through ImageSharp/StbImage if the project has one, or by decoding with the loader the launcher already uses); RenderTarget2D + BasicEffect ortho textured quad, which is only a camera centred on `ViewFocus` (use a Yak2D 2D camera); TouchPanel; SpriteFont (Segoe UI Mono 14 / 32 Bold → Yak2D built-in fonts, printable ASCII). No audio.
- Resolution 800x480, variable timestep (`IsFixedTimeStep = false`). The ball integrates with dt. A fixed 60 Hz step is fine and more stable.
- Input mapping for desktop: left-drag pans the hole while viewing; Space or a click tees off (replaces the two-finger tap); hold the left mouse button for power (oscillating bar) and drag for aim; release swings; Enter or a click continues after water or a holed ball (replaces the 3-finger tap); Esc goes back to the launcher.
- Nothing hard. Mind the mask-colour equality tests: textures must load without premultiplying or colour conversion, and the CPU copy must be exact.
- **Tickets: 1** (~700–900 lines). "GoodOleGolf: splash/menu/4 holes/end, mask collision, press-hold-drag swing with mouse". Acceptance a test can check: a headless `GolfBall` test drops a ball onto level0's ground and it comes to rest (`hascometorest`) within N simulated seconds; a launch from the tee at a fixed velocity with no wind lands in the same pixel region as a reference run; a ball placed over blue sets `hitwaterhazard`; over (0,255,0) sets `reachedendoflevel`; the state machine goes Splash→Menu→Game→EndGame through scripted inputs.

**Paths written.** `legacy/GoodOleGolf/`: 31 files, 552 KB. `assets/GoodOleGolf/`: 12 files (11 PNG + MANIFEST), 400 KB.
**Cleaning.** None needed (`hitwaterhazard` matched "twat": a false positive).

---

## 2. TotrSkillTreeCreator: LEGACY ONLY

**What it is.** A WinForms skill-tree editor for a game called "TOTR" (never expanded in the source; I found no TOTR game anywhere in OldCode). XNA 4.0 is hosted in the form through the stock WinForms sample's `GraphicsDeviceControl`, to draw three page grids of clickable skill buttons (`skill_button.png`, Segoe UI Mono 11). The data (`SkillTreeData`) is a title, three page names, and per page rows of 4 skills, each with an image name, name, caption, border count, max and current values, and a 3-digit prerequisite (button/row/page). It can create a new tree, edit fields, null a skill, save and load XML (XmlSerializer), and import names, types, cast times and descriptions from a text export, then place them on grid slots.

**How complete.** The editor itself works (Feb 2012). The only tree data that exists is `bin/Debug/TestTree.xml`, which is the Test button's placeholder rows ("NameOne", "Caption0", "Image0"…). The real game's skill data and icon images are nowhere in the source. **Verdict: LEGACY ONLY.** It's a tool with nothing visible to show: a read-only skill-tree viewer would only display placeholder boxes, and the editing UX is WinForms, not a game.
If the operator ever finds a real TOTR export, a viewer (3 tabs × rows of 4 icons with prerequisite lines) would be a ~400-line ticket. Not worth it now.

**Paths written.** `legacy/TotrSkillTreeCreator/`: 27 files, 232 KB, including `SampleData/TestTree.xml` copied from `bin/Debug` because it is the only data. No assets folder.
**Cleaning.** `TOTR_SkillTreeCreator/FormMain.cs:1084`: swear in a MessageBox caption → `"You ****ed it"`.

---

## 3. CarSim (DragSimFirstTest): SHOW as "Drag Sim"

**Which copy.** `Programming/CarSim/DragSimFirstTest` is the newest and most complete (Game1 355 lines, CarClass 649 lines, 14 April 2009, the only copy with `Speedometer.bmp`). The older copies were left out: `Programming/CarSim/DragSimFirstTest - Copy` (13 April, CarClass 552), `Drag Sim Backups/… Copy`…`Copy (7)` (23 March–13 April snapshots, CarClass 131→500 lines), and `Programs/CarSim`, a strict subset (the 23 March DragSim with no CarClass, an identical BrowseMe, and fewer Images). Also kept: `TestTorque` (a console app printing the torque curve), `BrowseMe` (an unrelated WinForms page-refresher; URL removed), `Images/` (art working folder) and `Programming/APLibrary` (the author's one-class `FrameTime` helper that DragSim references), all under `legacy/CarSim/`.

**What it is.** A side-on Dodge Viper RT/10 on a scrolling road. Pad controls: RT is throttle, LT is brake, the left stick Y is the clutch (centred means engaged, pulled down means pressed), B/A shift up/down through 6 gears, LB is a 3x torque "boost". You see the body over two independently spinning wheels (the rear can wheelspin while the front rolls at road speed), a speedometer (0–240 mph) and a rev counter (0–7k, smoothed over 4 frames) with needles, the RPM, and ten red readouts: available torque, torque on the flywheel, torque through the clutch, torque at the rear wheels, flywheel ω, clutch ω, rear-wheel speed, clutch, brake, speed in mph and acceleration.

**Physics model (`CarClass.cs`).**
- Car: 1572 kg, wheelbase 2.444 m, static weight split 50.6% front (no load transfer). Wheel radius 0.3448 m.
- Engine: torque table for every rpm 0…6000, two `1−(k·x)²` segments: 0.6×peak at 0 rpm, peak **644 Nm at 3700 rpm**, 0.35×peak at 6000. Above 6000 there's no drive, only engine braking. Engine braking is `0.08·rpm + 1` Nm, blended by throttle: `throttle·(boost·T(rpm) + EB) − EB`.
- Flywheel: a solid cylinder, 35 kg, r 0.22 m (I = ½mr²). Rpm comes from the flywheel's ω.
- Clutch: max 2000 Nm. A friction-vs-slip curve `1−e^(−0.065·s) + 7e−10·s²·e^(0.011·s)` over 0…750 rad/s of slip, scaled by clutch engagement. **Lock-up:** when the slip changes sign with the clutch fully out, the flywheel is snapped to the clutch speed ("CHEAT!!") and engine torque goes straight through. When locked, a gear change unlocks it.
- Gearbox: 2.66, 1.78, 1.30, 1.00, 0.74, 0.50; final drive 3.07; efficiency 1.0. Gear changes are instant.
- Rear axle: inertia of two 50 kg wheels plus a 2000 kg × 0.08 m "axle" cylinder (made up so it's stable).
- Tyre: slip ratio `100·(ω·r − v)/(|v|+1)`, longitudinal slip curve over 0…500%, μk 1.7 and μs 1.9 on the rear-wheel load. At exactly zero slip it uses a static-friction branch.
- Brakes: 2000 N × 2.5 through a brake slip curve on wheel ω.
- Resistances: rolling `1.0·v` (force) and `1.0·r·v` (torque); aero `½·ρ·Cd·A·v|v|` with ρ 1.29, Cd 0.52, A 1.91 m².
- Integration: explicit Euler with the real frame time (`FrameTime.frameSeconds` = `ElapsedRealTime`).
- State: the author's own comments (CarClass ~360–390) list open problems: sign mix-ups between the wheel torque and the road force, the rear wheel spinning on its own while coasting, and the car "eventually going into reverse". So it's a working toy with known quirks.

`DragSimFirstTest/TorqueCurve.csv` (exported from the original `.xls`) holds the design sheet for the same curve.

**How complete.** It runs and you can do clutch-drop launches through the gears and watch the torques. The physics is unfinished in the ways listed above. **Verdict: SHOW.** A drag-race/torque visualiser with real gauges and live drivetrain numbers is interesting for a couple of minutes. Port it faithfully, quirks included, and fix only what makes it unplayable (see the acceptance below).

**Port notes.**
- Files: `CarClass.cs` (all the physics; pure C# apart from no XNA types, so it ports almost as-is), `Game1.cs` (input, road scroll, drawing, readouts), APLibrary `FrameTime` (replace with Yak2D's timestep).
- XNA APIs: SpriteBatch only (rotated sprites with origins, rectangles), SpriteFont (Kootenay 14/10 → built-in), GamePad. No audio, no shaders.
- Resolution: the XNA 3.0 default of 800x600 (no PreferredBackBuffer set; the layout uses Viewport.Width). Use a fixed 60 Hz step.
- Keyboard mapping: Up/W throttle (analogue ramp or full), Down/S brake, Space or Shift held = clutch pressed (or C/V for a partial clutch), E/Q or A/Z for gears, B for boost, R to reset. Keep the gamepad mapping too if the launcher has pad input.
- Watch: `returntorque((int)RPM)` indexes the 0..6000 array, so guard against index-out-of-range; the original guards with `currentrpm <= maxrpm`, but negative rpm is only clamped on lock-up.
- **Tickets: 2.**
  1. "Drag Sim physics core" (~700 lines): port `CarClass` into a pure C# class with headless tests. Torque table: T(0)=386.4, T(3700)=644, T(6000)=225.4 (±0.1), matching the first rows of `TorqueCurve.csv` (T(1)=386.539…). Clutch curve shape; at full throttle with a clutch drop in 1st from 2000 rpm, speed increases monotonically over the first 2 s and rpm stays within [0, 6001]; no NaN over a 60 s scripted run through gears 1–6.
  2. "Drag Sim screen" (~400 lines): road scroll, body and wheels, two gauges with needle maths as in Game1, readouts, input mapping. Acceptance: needle angle functions match the original formulas at sample speeds/rpm; the road offset wraps within ±838.

**Paths written.** `legacy/CarSim/`: 59 files, 10 MB (7.3 MB is `Images/` source photos). `assets/CarSim/`: 7 files (6 PNG + MANIFEST), 464 KB. BMP→PNG with exact magenta → transparent, matching XNA's default colour key.
**Cleaning.** `DragSimFirstTest/DragSimFirstTest/CarClass.cs:386` "SOME S*** TO 0" → "SOME **** TO 0"; `BrowseMe/BrowseMe/Form1.cs:24` and `:41`: web address → `REMOVED`; `TorqueCurve.xls` dropped because its document properties held the operator's surname, and its contents are kept as `TorqueCurve.csv` (LibreOffice export, trailing empty columns trimmed).
**Note:** the Viper and wheel are photo cut-outs, probably from the web in 2009. That's fine for a private launcher; worth knowing if it's ever published.

---

## 4. CarPhysicsFarseer: SHOW as "Car Handling" (absorbs CarPhysicsTest)

**What it is.** A top-down F1 car on a 2048² track with grass and sand run-offs (surface mask) and walls (167 static polygons from the author's level editor, inside a boundary loop). The camera follows the car at zoom 1.2 (Y/X zoom, D-pad pans). Pad controls: RT throttle, LT brake, left stick X steer (up to π/8), right stick Y clutch (left-stick click = full clutch), B/A gear up/down (7 gears), Start = reverse push. The HUD panel shows rpm, gear and shift lights; a diagnostics overlay draws per-wheel force circles. The engine note is a looped WAV pitched by rpm. It's coded for 4 players but set to 1. 1600x900.

**Physics model (hand-written, `Car/Car.cs`).**
- Car: 620 kg, 50/50 split, box collider 0.95 of the 240x90 sprite at 0.22 scale; 1.8 m car width sets the metres-per-pixel scale.
- Engine: `obj_TorqueCurve`, two sine segments from 1000 to 19000 rpm, peak 293 Nm.
- Flywheel: 18 kg.
- Clutch: `obj_FrictionSlipModel` (exponential rise to max torque at a given slip, then a sine decay to a baseline, linearly interpolated).
- Gears: 3.23, 2.19, 1.71, 1.39, 1.16, 0.93, 0.80; final drive 7.36.
- Rear axle: a drivetrain inertia (80 kg idealised cylinder). Front wheels spin freely (15 kg each).
- Per wheel: slip velocity in the wheel frame = −(car v + ω×r) + wheel ω·r along the wheel axis, with the fronts rotated by steer. Longitudinal and lateral forces come from separate `obj_FrictionSlipModel` curves (different maxima/baselines for front and rear) times the **dynamic wheel load**, which includes longitudinal and lateral load transfer from the previous step's forces.
- Surfaces: the mask under each tyre multiplies grip by 0.4 on grass and 0.6 on sand, and sand adds `−v·8` drag.
- Brakes: a slip-friction curve with front/rear bias.
- Air drag: `½·C·ρ·v²` applied as an impulse.
- Each wheel's force × dt is applied with **`Body.ApplyLinearImpulse(impulse, wheelWorldPoint)`**. Farseer then integrates the body and resolves the walls.

**Farseer features used:** zero-gravity World; LoopShape boundary; static convex polygons (3–8 vertices, CCW-forced); one dynamic rectangle with IsBullet; fixture restitution and friction (car 0.7/0.4, walls 0.7/0.5); ProcessChanges; Step(min(dt, 1/30)); ApplyLinearImpulse (with and without a point); reads of Position, Rotation, LinearVelocity and AngularVelocity. **No joints, no sensors, no contact callbacks, no friction joints or top-down friction helpers**: the lateral and longitudinal tyre model is entirely the author's code. The vendored library is **Farseer Physics Engine 3.3 for XNA** (AssemblyVersion `3.3.*`, ~100 files, 38k lines with the CDT/decomposition code). It was left out of legacy.

**How complete.** It runs, and it is the most finished of the three car projects (May 2012): track, walls, surfaces, HUD, sound, gears. Single player in practice. **Verdict: SHOW**: driving an F1 car with wheelspin, oversteer and grass/sand around a real track is fun, and it looks good.

**`car stuff`** (3.3 MB, no code) is this project's art working folder. Ten of its 14 files are identical to the content folder (wheels, car, shift lights, both track textures, collision XML). The others are `F1_90x240_OLD.png`, `F1_Basic.png` (90x238), `f1_car.png` (30x75), `HUD.png` (a fuller 200x200 HUD; the content uses `HUD_flat.png`, which also differs in bytes from the car-stuff copy) and `track_small_quartersize.png` (the 512² image the collision polygons were traced on). It is all kept in `legacy/CarPhysicsFarseer/car stuff/`. The port doesn't need it.

**Port notes.**
- Files: `Car/Car.cs` (~900 lines: the model and controls), `Car/obj_FrictionSlipModel.cs`, `Car/obj_TorqueCurve.cs`, `Car/obj_CarInput.cs`, `Track/obj_TrackMask.cs`, `Track/obj_StaticBody_Level.cs`, `Config.cs` (constants and globals), `Game1.cs` (~700 lines: load, track XML parse, camera, input, draw), `HUD/obj_CarHUD.cs`, `HUD/obj_CarDiagnosticsHUD.cs`.
- XNA APIs: SpriteBatch (rotated, scaled, tinted sprites with origins), `Texture2D.GetData` for the surface mask (read the PNG on the CPU), `Texture2D.SetData` for 1x1 colour pixels (use Yak2D primitives or a white pixel), SpriteFont Arial 10, SoundEffectInstance (looped, pitch in octaves −1…+1 → MiniAudioEx pitch as a ratio `2^pitch`), GamePad (add keyboard: arrows/WASD steer and throttle/brake, Shift clutch, E/Q gears, R reverse, +/− zoom), XDocument for the XML.
- Fixed 60 Hz; physics step `min(dt, 1/30)`.
- Hard parts: the Box2D.NET mapping (above) and getting comparable handling. The Farseer→Box2D difference only matters on wall contacts; the free-driving handling comes from the author's model, which ports 1:1.
- **Tickets: 3** (each ~one run):
  1. "Car Handling: car model core" (~1000 lines, pure C#, no Yak2D, no Box2D): port `obj_TorqueCurve`, `obj_FrictionSlipModel`, the drivetrain, wheel slip and load-transfer code behind a small interface that takes the body's position, rotation, velocity and ω plus the inputs, and returns 4 (impulse, point) pairs. Headless tests: torque curve endpoints and peak; the slip model is 0 at 0, max at the max-slip point, baseline beyond; a stationary car with no input gives zero impulses; full throttle in 1st gives a forward impulse at the rear wheels; steering gives lateral impulses at the fronts with the right sign.
  2. "Car Handling: track and Box2D.NET world" (~600 lines): add `Box2D.NET` `[3.1.654]`; parse `track_collision_quarter_size.xml` (167 polygons; test the count and that all have 3–8 vertices); boundary chain; car body; step and apply impulses; surface mask lookup (test: known pixels → 1/2/3). Draw the track, car and wheels with a follow camera and zoom. Keyboard and pad input.
  3. "Car Handling: HUD and sound" (~300 lines): HUD panel, rpm, gear, shift lights, optional diagnostics circles; engine loop through MiniAudioEx with pitch from rpm (test: the pitch function at 1000/10000/19000 rpm gives ratios 0.5/≈0.964/≈1.86, i.e. 2^(−1+2·(rpm−1000)/19000)).
- Rough size of the faithful port: ~1800–2000 lines.

**Paths written.** `legacy/CarPhysicsFarseer/`: 45 files, 6.6 MB (includes `car stuff/`). `assets/CarPhysicsFarseer/`: 13 files (9 PNG, 2 WAV, 1 XML, MANIFEST), 3.3 MB.
**Cleaning.** None needed ("Farseer" matched "arse": a false positive).

---

## 5. CarPhysicsTest: LEGACY ONLY

**What it is.** A WP7 (800x480, 30 Hz, touch-only) prototype from April–May 2011 of the same top-down model without a physics library. It has the engine (1000–8000 rpm), flywheel, clutch slip, 6 gears, FR/FF/AWD options, per-wheel road slip with one friction curve, and hand integration of the car's velocity and position. It introduced `TorqueCurve` and `Frictional_Slip_Model`, which were reused nearly verbatim in CarPhysicsFarseer. The UI is a translucent steering bar, a throttle/brake slider, gear arrows, two dials and debug text.

**How complete.** Half a feature: **the car-body rotation code is commented out**, so the car can't turn (steering only skews the front forces), and `trackmask.png` is loaded but never used. **Verdict: LEGACY ONLY.** CarPhysicsFarseer supersedes it in every way. The "Car Handling" entry can mention it as the prototype.

**Paths written.** `legacy/CarPhysicsTest/`: 26 files, 416 KB. No assets folder (its 12 PNGs stay in legacy; none are needed for the port).
**Cleaning.** None needed (`Car.cs:175` "engine retardation" is the physics term).

---

## Cleaning changes (all, group C)

| File:line | Category | Before → after |
|---|---|---|
| `legacy/TotrSkillTreeCreator/TOTR_SkillTreeCreator/FormMain.cs:1084` | swear (string) | MessageBox caption "You f***ed it" → `"You ****ed it"` |
| `legacy/CarSim/DragSimFirstTest/DragSimFirstTest/CarClass.cs:386` | swear (comment) | "SOME S*** TO 0" → "SOME **** TO 0" |
| `legacy/CarSim/BrowseMe/BrowseMe/Form1.cs:24` | web address (string) | `http://…` → `"REMOVED"` |
| `legacy/CarSim/BrowseMe/BrowseMe/Form1.cs:41` | web address (comment) | `http://…` → `"REMOVED"` |
| `legacy/CarSim/DragSimFirstTest/TorqueCurve.xls` | personal name in file metadata | file not kept; contents saved as `TorqueCurve.csv` |

The grep covered every word on the rules list, plus passwords/secrets/keys, emails, http/ftp, IPs and personal paths, across .cs/.csproj/.sln/.resx/.settings/.xml/.spritefont/.contentproj, and file and folder names. Binaries were scanned for the surname. False positives were left alone: `hitwaterhazard`/`justhitwater` ("twat"), `CarPhysicsFarseer` ("arse"), "engine retardation", and "bish bash bosh" in `APLibrary/FrameTime.cs` (not rude). No file or folder names needed renaming. AssemblyInfo copyright lines say "Microsoft" (template) or are blank, and WP manifests have empty Author/Publisher.

## Paths written (totals)

- `legacy/GoodOleGolf/` 31 files, 552 KB
- `legacy/TotrSkillTreeCreator/` 27 files, 232 KB
- `legacy/CarSim/` 59 files, 10 MB
- `legacy/CarPhysicsFarseer/` 45 files, 6.6 MB
- `legacy/CarPhysicsTest/` 26 files, 416 KB
- `assets/GoodOleGolf/` 12 files, 400 KB
- `assets/CarSim/` 7 files, 464 KB
- `assets/CarPhysicsFarseer/` 13 files, 3.3 MB

Each legacy folder has a README.md; each assets folder has a MANIFEST.md. Nothing was committed.

## Ticket split (6 tickets)

1. GoodOleGolf: full game port (~800 lines).
2. Drag Sim: physics core + headless tests (~700).
3. Drag Sim: screen, gauges, input (~400). Depends on 2.
4. Car Handling: car model core + headless tests (~1000).
5. Car Handling: track XML, Box2D.NET 3.1.654 world, rendering, camera, input (~600). Depends on 4.
6. Car Handling: HUD + engine sound via MiniAudioEx (~300). Depends on 5.

All of these depend on the launcher shell existing (a demo interface, an Esc-to-launcher route, a shared font and an input helper). Each ticket should name its asset folder and say "read the MANIFEST; don't create binaries".
