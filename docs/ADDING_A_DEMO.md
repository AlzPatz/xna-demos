# Adding a demo

A demo is found by reflection, so adding one never touches the launcher. The rule: **never edit shared files; if you must, say why in the commit.** Shared means everything outside your two folders: `src/XnaDemos/Framework/`, `src/XnaDemos/Host/`, `Program.cs`, the csprojs, the slnx, other demos.

**Folders.** Code in `src/XnaDemos/Demos/<Name>/` (namespace `XnaDemos.Demos.<Name>`), tests in `tests/XnaDemos.Tests/<Name>/`. Art and audio are already under `assets/<Name>/` (see its `MANIFEST.md`) and are copied to the output by the existing csproj link.

**The attribute.** One public class with a public parameterless constructor implementing `IDemo` (`Load`, `Update`, `Draw`, `WantsExit`, `Unload`):
```csharp
[Demo("grapplegranny", "Grapple Granny", DemoSections.Demos, 10, 2011, "WP7 physics puzzler", 800, 480, 60)]
```
Fields: id (for `--demo`), title, section (`DemoSections.Demos`, `Toys`, `DansCorner`), order in the section, year, one-line blurb, virtual width and height, stepHz (30 or 60; 0 = one step per frame, dt clamped to 0.1 s). Add `PointSampling = true` for pixel art.

**Coordinates.** Virtual pixels of your width x height, (0,0) top-left, y down, as in XNA. `IDraw2D` mirrors SpriteBatch: `d.Begin(Matrix3x2 transform[, SortMode.BackToFront])` ... `d.End()`; the transform applies to every vertex (camera, zoom, rotation). `Sprite(...)` has XNA's position/source/origin/rotation/scale/flip/layerDepth meaning. Draw order is call order. Text is printable ASCII only (other chars become `?`).

**Input.** `Update(dt, InputFrame input)` runs once per fixed step: `IsDown/WasPressed/WasReleased` for `Key`, `MouseButton`, `PadButton`; `MousePosition` is already in your virtual pixels; `WheelDelta`; `LeftStick/RightStick` (Y down-positive) and triggers. Escape is handled by the shell (it calls `Unload` and stops all sound); don't use it.

**Textures and images.** `ctx.Textures.Get("Demo/file")`: path under `assets/`, no extension; Width/Height are known without a GPU. `ctx.Textures.CreateDynamic(name, w, h)` + `SetPixels(rgba)` for CPU-drawn textures. `ctx.Images.LoadPixels("Demo/level0")` gives exact RGBA (no premultiply) for collision masks.

**Sound.** `ctx.Sound.Load(name, "Demo/engine.wav", loop)`: path under `assets/` **with** its extension (.wav or .mp3), then `Play/Stop/SetVolume/SetPitch`. With no audio device the app runs silent (G12), so never depend on sound for logic.

**Tests.** Headless, in `tests/XnaDemos.Tests/<Name>/`: create your demo, call `Load` with a `DemoContext` built from `new AssetTextures(AppContext.BaseDirectory)`, `new StbImages(AppContext.BaseDirectory)`, a fake `ISound` and a seeded `Random`; drive it with `InputTracker.Step(fakeSource, Letterbox.Compute(w, h, w, h), size)` (reuse `FakeInputSource`, `FakeSound` and `FakeTexture` from `tests/XnaDemos.Tests/Fakes/Fakes.cs`); call `Draw(new DrawRecorder())` and assert on `Commands` (`TrianglesCommand` vertices and UVs, `TextCommand` text).

**Gotchas.** G1: the host puts every command on one layer with strictly decreasing depth, so don't rely on Yak2D layers. G3: ASCII text only. G9: never `PointMagLinearMin`; use `PointSampling` or the default Linear. The `--capture <dir> --frames N` and `--demo <id>` flags let the manager check your demo after landing.
