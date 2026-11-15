# xna-demos playbook: Yak2D 1.3.0 + MiniAudioEx 3.3.0 + xunit.v3, offline

What tickets quote. Built from the black-holes port (the only finished XNA→Yak2D port: `~/Projects/BlackHolesAndAssSteriods`, "BH" below), runny (`~/Projects/runny-scrub-conversion`), yappy (`~/Projects/yappy-birthday-conversion`), ekekei (`~/Projects/ekekei`), Yak2D's own source (`~/Projects/yak/yak2d`, API unchanged since 1.3.0, commit ed7e890) and `~/.nuget/packages`. None of the ports has a CLAUDE.md. Written 2026-11-15.

**Verified, not guessed:** the csproj/slnx in §1 were created in scratch (`~/.local/share/smith/scratch/c-20261115-011029-8e95a1/probe/`), restored with `--source ~/.nuget/packages` into an **empty** `NUGET_PACKAGES` folder (so every nupkg in the closure is in the cache: 60 packages), then built and `dotnet test` passed offline (1/1). The probe app compiles against every Yak2D call in §2 that is marked ✔.


> **For runs:** you can only see this repo. Every black-holes ("BH") file cited below is copied under `docs/reference/black-holes/src/` (same relative path, e.g. `BH Audio/SoundManager.cs` → `docs/reference/black-holes/src/Audio/SoundManager.cs`) and its tests under `docs/reference/black-holes/tests/`. Paths into runny, yappy, ekekei, yak2d source, pats-poker-pal and `~/.nuget` are for the record only; you can't open them. The project check is `dotnet test XnaDemos.slnx -p:NuGetAudit=false`. Legacy sources are in `legacy/<Demo>/`, art and audio in `assets/<Demo>/` (see each MANIFEST.md).

## 1. Packages, TFM, project files

SDK: `dotnet --list-sdks` → `10.0.113`. **TFM `net10.0`.**

| Package | Version | Note |
|---|---|---|
| Yak2D | **1.3.0** | newest cached (1.3.1 exists in source but is NOT cached: don't use it). Pulls Yak2D.* 1.3.0, NeoVeldrid* 1.2.1, Silk.NET.* 2.23.0, StbImageSharp 2.30.16, Ultz.Native.SDL 2.32.10, SimpleInjector |
| JAJ.Packages.MiniAudioEx | **3.3.0** | no dependencies; native `runtimes/linux-x64/native/libminiaudioex.so` |
| Silk.NET.SDL | 2.23.0 | optional; only for SDL calls Yak2D lacks (window min size, restore). Same native SDL as Yak2D |
| xunit.v3 | **3.2.2** | tests |
| xunit.runner.visualstudio | **3.1.5** | tests |
| Microsoft.NET.Test.Sdk | **18.5.1** | tests |
| StbImageSharp | 2.30.16 | optional, tests that decode PNGs (runny tests csproj) |
| Box2D.NET | 3.1.654 | the only cached pure-C# 2D physics lib; no deps; net10.0 lib. gas2d uses it (`~/Projects/yak/gas2d/src/Gas2d/Gas2d.csproj:27`) |

Not cached: Aether.Physics2D, Genbox.VelcroPhysics, any Farseer package. HughPH.Box2D (native bindings) is cached but nothing uses it; prefer Box2D.NET. Farseer 3.3 source exists in `OldCode/CarPhysicsFarseer/Farseer Physics Engine 3.3 XNA/` but is XNA-typed; porting it is its own ticket.

`XnaDemos.slnx` (shape from `RunnyScrub.slnx`):
```xml
<Solution>
  <Folder Name="/src/">
    <Project Path="src/XnaDemos/XnaDemos.csproj" />
  </Folder>
  <Folder Name="/tests/">
    <Project Path="tests/XnaDemos.Tests/XnaDemos.Tests.csproj" />
  </Folder>
</Solution>
```

`src/XnaDemos/XnaDemos.csproj` (from BH `src/BlackHolesAndAssSteriods/BlackHolesAndAssSteriods.csproj`, runny `src/RunnyScrub/RunnyScrub.csproj`):
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
    <AssemblyName>XnaDemos</AssemblyName>
    <RootNamespace>XnaDemos</RootNamespace>   <!-- keep EQUAL to AssemblyName (rule G4) -->
    <NuGetAudit>false</NuGetAudit>            <!-- offline: BH passes -p:NuGetAudit=false on every command -->
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Yak2D" Version="1.3.0" />
    <PackageReference Include="JAJ.Packages.MiniAudioEx" Version="3.3.0" />
  </ItemGroup>
  <ItemGroup>
    <None Include="..\..\assets\**" Link="assets\%(RecursiveDir)%(Filename)%(Extension)" CopyToOutputDirectory="PreserveNewest" />
  </ItemGroup>
  <ItemGroup>
    <EmbeddedResource Include="Shaders\**" LogicalName="XnaDemos.Shaders.%(Filename)%(Extension)" />
  </ItemGroup>
  <ItemGroup>
    <InternalsVisibleTo Include="XnaDemos.Tests" />
  </ItemGroup>
</Project>
```

`tests/XnaDemos.Tests/XnaDemos.Tests.csproj` (identical shape in BH, runny, ekekei tests):
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <OutputType>Exe</OutputType>
    <IsPackable>false</IsPackable>
    <IsTestProject>true</IsTestProject>
    <!-- xunit.v3 supplies the entry point; stop Microsoft.NET.Test.Sdk generating a second one. -->
    <GenerateProgramFile>false</GenerateProgramFile>
    <RootNamespace>XnaDemos.Tests</RootNamespace>
    <NuGetAudit>false</NuGetAudit>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="xunit.v3" Version="3.2.2" />
    <PackageReference Include="xunit.runner.visualstudio" Version="3.1.5" />
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="18.5.1" />
  </ItemGroup>
  <ItemGroup><Using Include="Xunit" /></ItemGroup>
  <ItemGroup><ProjectReference Include="..\..\src\XnaDemos\XnaDemos.csproj" /></ItemGroup>
</Project>
```
Commands: `dotnet build XnaDemos.slnx` / `dotnet test XnaDemos.slnx` (BH README "Build, test, publish").

## 2. Yak2D app skeleton

`IApplication` (`yak2d/src/Yak2D.Api/Interface/IApplication.cs`), started with `Launcher.Run(app)` (`yak2d/src/Yak2D/Launcher.cs:22`). ✔ = compiled in the probe.
```csharp
using Yak2D;
internal sealed class Host : IApplication {
  public StartupConfig Configure() => new StartupConfig {               // ✔ BH YakHost.cs:58-83
    PreferredGraphicsApi = GraphicsApi.SystemDefault, WindowState = DisplayState.Normal,
    WindowWidth = 1024, WindowHeight = 768, WindowIsResizable = true, WindowTitle = "XNA Demos",
    WindowPositionX = 100, WindowPositionY = 100, SyncToVerticalBlank = true,
    UpdatePeriodType = UpdatePeriod.Variable, ProcessFractionalUpdatesBeforeDraw = false,
    FixedOrSmallestUpdateTimeStepInSeconds = 1f / 60f, RequireAtleastOneUpdatePerDraw = true,
    FpsCalculationUpdatePeriod = 1f, TextureFolderRootName = "assets", FontFolder = "fonts" };
  public void OnStartup() { }                                            // audio context init goes here (runny)
  public void ProcessMessage(FrameworkMessage msg, IServices yak) { }
  public bool CreateResources(IServices yak) { /* textures, stages, camera, fonts */ return true; }
  public bool Update(IServices yak, float secondsSinceLastUpdate) { /* return false = quit */ }
  public void PreDrawing(IServices yak, float sinceDraw, float sinceUpdate) { }
  public void Drawing(IDrawing draw, IFps fps, IInput input, ICoordinateTransforms t, float sinceDraw, float sinceUpdate) { }
  public void Rendering(IRenderQueue q, IRenderTarget window) { }
  public void Shutdown() { }                                             // audio Dispose/Deinitialize
}
```
Resources (BH `YakHost.cs:86-131`): `yak.Surfaces.CreateRenderTarget(1024, 768)`; `yak.Surfaces.LoadTexture(Stream, SamplerType.Linear, false)` (or `LoadTexture(path, AssetSourceEnum.File, ImageFormat.PNG, sampler, mips)`, path relative to `TextureFolderRootName`, no extension); `yak.Stages.CreateDrawStage(true, BlendState.Alpha)` ✔ (= XNA AlphaBlend, non-premultiplied); `yak.Cameras.CreateCamera2D(1024, 768, 1f)` ✔; `yak.Fonts.LoadFont(path, AssetSourceEnum.File)`.
Draw (inside `Drawing`; `IDrawingHelpers.cs`, `IDrawing.cs`):
- sprite: `draw.Helpers.DrawTexturedQuad(stage, CoordinateSpace.Screen, tex, colour, centre, w, h, depth, layer, rotClockwiseRad, u0, v0, u1, v1, TextureCoordinateMode.None)` (BH `YakHost.cs:164`)
- rect: `draw.Helpers.DrawColouredQuad(stage, space, colour, centre, w, h, depth, layer=0, rot=0)` ✔
- line: `draw.Helpers.DrawLine(stage, space, from, to, width, colour, depth, layer=0, rounded=false)` ✔; `DrawArrow(...)`; circle/ngon: `DrawColouredPoly(stage, space, colour, centre, numSides, radius, depth, layer, xScale, yScale, rot)`
- arbitrary tris: `draw.Draw(stage, space, FillType.Coloured|Textured, Vertex2D[] (Position, TexCoord0, TexCoord1, TexWeighting, Colour), int[] indices, colour, tex0, tex1, mode0, mode1, depth, layer)`
- text: `draw.DrawString(stage, space, text, colour, fontSize, position, TextJustify.Left|Centre|Right, depth, layer, IFont? font=null)` ✔; `draw.MeasureStringLength(text, size, font)`
Render (BH `YakHost.cs:179-203`): `q.ClearColour(target, Colour.Black); q.Draw(stage, camera, target); q.SetViewport(vp); q.Copy(surface, window); q.RemoveViewport();` Letterbox a fixed virtual surface into a resizable window: BH `Letterbox.cs` + `UpdateViewport` (`YakHost.cs:270-288`, `yak.Stages.CreateViewport(x,y,w,h)`, re-made only when `yak.Display.WindowResolutionWidth/Height` change).
Input (`IInput.cs`): `IsKeyCurrentlyPressed(KeyCode)`, `WasKeyPressedThisFrame`, `WasKeyReleasedThisFrame`; `MousePosition` (window pixels), `IsMouseCurrentlyPressed(MouseButton)`, `WasMousePressedThisFrame`; `ConnectedGamepadIds()`, `IsGamepadButtonCurrentlyPressed(id, GamepadButton)`, `GamepadAxisValue(id, GamepadAxis.LeftX)`. "ThisFrame" means per Yak2D update, not per fixed step: compute edges yourself per fixed step (BH `Input/InputMap.cs`).
Window: `yak.Display.SetDisplayState(DisplayState.BorderlessFullScreen|Normal)`, `SetWindowResolution(w,h)`, `SetWindowTitle`, `SetCursorVisible` (`IDisplay.cs`).
Timestep: Yak2D runs `UpdatePeriod.Variable`; the game owns a `FixedStepClock` (BH `FixedStepClock.cs`: 1/60 s steps, frame dt clamped to 0.1 s, returns steps to run) so XNA's fixed `ElapsedGameTime = 1/60` holds.

### XNA → Yak2D mapping

| XNA | Yak2D / port pattern | Source |
|---|---|---|
| `Game` + `Initialize/LoadContent/Update/Draw` | `IApplication`: `CreateResources` / `Update` / `Drawing`+`Rendering` | BH `YakHost.cs` |
| `IsFixedTimeStep`, `TargetElapsedTime` | `UpdatePeriod.Variable` + own `FixedStepClock` | BH `FixedStepClock.cs` |
| `GraphicsDeviceManager.PreferredBackBufferWidth` | `StartupConfig.WindowWidth/Height`; fixed virtual surface + letterbox | BH `Letterbox.cs` |
| `ToggleFullScreen()` | `yak.Display.SetDisplayState(...)` | BH `YakHost.cs:144-149` |
| `SpriteBatch.Begin/Draw/End` (Deferred) | record quads, submit with `DrawTexturedQuad`; strictly decreasing depth per call | BH `Sprites/SpriteLayer.cs` |
| screen pixels (0,0 top-left, y down) | Screen space: (0,0) centre, y **up**: `new(x - W/2, H/2 - y)` | BH `Sprites/SpriteMath.cs:58`; `Yak2D.Api/Enums/DrawingEnums.cs` |
| Draw position + origin | Yak2D takes the quad **centre**: `SpriteMath.Centre(dest, texSize, origin, rot)` | BH `SpriteMath.cs:46` |
| rotation (radians, clockwise on screen) | same value into `rotation_clockwise_radians` | BH `SpriteLayer.cs:71` |
| `sourceRectangle` | texcoords `u0=x/texW, v0=y/texH, u1, v1` | `IDrawingHelpers.DrawTexturedQuad` |
| `layerDepth` / sort modes | `depth` 0 = front … 1 = back, within `layer` 0–9 | rule G1 |
| `Color(r,g,b)` bytes | `new Colour(r/255f, g/255f, b/255f, a/255f)`; Yak2D's named colours are 2-decimal approximations, so write XNA's bytes out | BH `PlayfieldRenderer.cs:20`; `Yak2D.Api/Structs/Color.cs` |
| `Vector2`, `MathHelper`, `Matrix` | `System.Numerics.Vector2/Matrix3x2`; hand-write `MathHelper.Clamp/Lerp/ToRadians` | BH uses System.Numerics throughout |
| `Rectangle` / `RectangleF` | own `readonly record struct` or `System.Drawing.RectangleF` | BH `SpriteMath.cs:1` |
| `Keyboard.GetState()` / `GamePad.GetState(One)` | own `IInputSource` (Key/PadButton enums) adapted from `IInput`; pad stick Y is down-positive in SDL, negate for XNA | BH `Input/InputTypes.cs`, `YakHost.cs:291-357` |
| `Mouse.GetState()` | `IInput.MousePosition`, then window → virtual via the letterbox rect | `IInput.cs` |
| `SpriteFont` / `DrawString` | `IDrawing.DrawString` with BMFont `.fnt`+PNG, ASCII only | rule G3 |
| `Texture2D` from content pipeline | PNG under `assets/textures`, `LoadTexture`; `.xnb`/DDS must be pre-converted (BH converted DDS→PNG by hand) | BH README "assets/textures" |
| `SoundEffect` / `SoundEffectInstance` / `MediaPlayer` / XACT cues | `ISoundBackend` + MiniAudioEx (§3); WAV/MP3 files | BH `Audio/` |
| `Effect` (.fx HLSL) | rewrite as GLSL 450 CustomShader (`CreateCustomShaderStage(..., useSpirvCompile: true)`) | BH `Sprites/RadialBlur.cs`, `YakHost.cs:112-115` |
| `RenderTarget2D` | `CreateRenderTarget`, `q.Draw(stage, cam, target)`, then sample it as an `ITexture` | BH `YakHost.cs:107` |
| `BasicEffect` 3D | out of scope (Yak2D has IMeshRenderStage only) | — |

## 3. Audio: MiniAudioEx wrapper

Crib **BH `src/BlackHolesAndAssSteriods/Audio/`** (the cleanest; runny/yappy `src/*/Audio/MiniAudioBackend.cs` are the same shape plus fades):
- `ISoundBackend.cs`: `Load(name, path, loop, volume)`, `Play`, `Stop`, `SetVolume`, `SetLoop`, `SetMasterVolume`, `Update`, `IDisposable`. The game only sees this.
- `MiniAudioSoundBackend.cs`: the only file touching MiniAudioEx (`using MiniAudioEx.Core.StandardAPI;`). Calls: `AudioContext.Initialize(44100, 2)`; `new AudioClip(path, streamFromDisk)` (stream music, decode effects); `new AudioSource(maxVoices)` (1 for music, 8 for effects); `source.Volume`, `source.Loop`; looping → `source.Play(clip)`, one-shots → `source.PlayOneShot(clip)` (overlap); `source.Stop()`; `AudioContext.MasterVolume`; **`AudioContext.Update()` every frame** (from `IApplication.Update`); `AudioContext.Deinitialize()` in `Shutdown`.
- `SilentSoundBackend.cs`: no-op. `SoundManager.Create(factory, baseDir)` catches the backend constructor throwing (no audio device, CI, checks) and falls back to it (`SoundManager.cs:25-41`).
- MiniAudioEx has no fade/pause: runny `Audio/FadeRamp.cs` + `SoundManager.Fade` drive `SetVolume` per step.
- For the launcher: one context for the app's life; each demo gets the shared `SoundManager`, and `StopAll()` when a demo exits.

## 4. Testable headless

Pattern (all three ports): **only one host file references Yak2D services** (BH `YakHost.cs` header comment; ekekei/runny `*App.cs`); everything else is plain C# driven by `Tick(dt, IInputSource)` and emitting draw records, so tests run with no window, GPU or audio device. Value types like `Colour` are fine in logic.
- Fakes: `IInputSource` stub (BH `YakHost.cs:262` IdleInputSource; runny tests `FakeInput.cs`), recording `ISoundBackend` (BH tests `SoundManagerTests.cs:5-23`, runny `FakeSoundBackend.cs`).
- What gets tested: fixed-step clock (`FixedStepClockTests.cs`), input edges/bindings (`InputMapTests.cs`), sprite maths and coordinate conversion (`SpriteMathTests.cs`, `SpriteLayerTests.cs`, `PlayfieldRendererTests.cs` assert recorded quads), sim/game flow with a seeded `Random` (`SimulationTests.cs`, `GameFlowTests.cs`, `CollisionTests.cs`), letterbox maths, sound loads, and **assets present in output** (`AssetOutputTests.cs`: `File.Exists(Path.Combine(AppContext.BaseDirectory, "assets", ...))`; linked assets flow through the ProjectReference).
- Runny goes furthest: `HeadlessGame.cs` builds the whole game without Yak2D and replays input logs byte-for-byte (`BotRunTests`, `GameRunTraceTests`).
- Seed every RNG from one injected `Random` so tests are deterministic (BH README "Single seeded RNG").
- Visual proof is a `--capture <dir> --frames N` launch flag (BH `Program.cs`, `YakHost.cs:209-256`, `CreateSurfaceCopyDataStage` + `Capture/PngEncoder.cs`), run by the manager after landing, since checks can't see pixels.

## 5. Rules (gotchas)

- **G1 layers 0–9.** Yak2D's draw stage orders layers 0–9 and silently drops ≥10. Within a layer, **depth** orders (0 front, 1 back, descending draw). Put a whole SpriteBatch on one layer and decrement depth per call (BH `SpriteLayer.cs:19-28`: start `1-1e-5`, step `1e-5`).
- **G2 one surface, one slot.** CustomShader throws if the same texture is in two slots or is both input and target; give unused declared slots their own 1×1 texture, blur into a separate target (BH `YakHost.cs:107`).
- **G3 fonts.** Only AngelCode BMFont text `.fnt` + PNG pages; no TTF/SDF. The built-in Noto Sans is ASCII ≤127: UI text must be printable ASCII (no •, ©, ♠). File font paths must have no dots apart from the extension; family names mustn't be substrings of each other. XNA `.spritefont` → bake outside a run (pats-poker-pal `tools/asset-bake/`).
- **G4 embedded shaders.** Yak2D looks up `<AssemblyName>.Shaders.<name>.glsl`. Keep RootNamespace = AssemblyName **and** set `LogicalName` as in §1. Tests reading the resource stay green when this is wrong: prove shader work with a live `--capture`.
- **G5 CustomShader bindings.** One texture uniform = `Texture_<Name>` at binding 0, `Sampler_<Name>` at binding 1 (BH `YakHost.cs:110-111`). Texture slots always use wrap samplers.
- **G6 GL orientation.** Yak2D 1.3.0 loads files and raw-pixel textures the right way up on both backends; don't add flips. In custom shaders, FTex.y is top-down on Vulkan and bottom-up on GL: use `#if YAK2D_TEXTURE_ROWS_BOTTOM_UP`. DualTextured slot 1 is v-flipped on Vulkan only: keep directional textures in slot 0.
- **G7 no binaries from runs.** Work passes can't write PNG/WAV/fonts/.spv. Every asset must be linked from a committed folder (e.g. `assets/` seeded by the manager, or `legacy/`) with `<None Include=... Link=...>`, or plugged with a per-file `copy` map. A ticket that needs an image says where it already is.
- **G8 Silk.NET RID.** On Ubuntu 24.04 Silk.NET 2.23 can't find `runtimes/linux-x64/native` (SDL2, shaderc, spirv-cross). Fedora (this machine) is fine; if needed, `DOTNET_RUNTIME_ID=linux-x64`.
- **G9 no PointMagLinearMin.** In Yak2D 1.3.0, texture loads / `CreateRgbaFromData` with `SamplerType.PointMagLinearMin` throw "slot 1 must be a Sampler" (fixed in 1.3.1, not cached). Use `Point` (pixel art) or `Linear`.
- **G10 window.** `SetDisplayState(Normal)` doesn't un-maximise (needs `SDL_RestoreWindow` via Silk.NET.SDL); `StartupConfig.WindowPositionY` is the frame top but the read-back is the client top (don't persist it round-trip). `0x2FFF0000` centres the window.
- **G11 offline.** Only the versions in §1. No new PackageReference unless it's in `~/.nuget/packages` with its whole closure; say so in the ticket. Every Yak2D/MiniAudioEx call a ticket needs should be in this file or quoted from `yak2d/src/Yak2D.Api`.
- **G12 audio absent is normal.** Checks have no audio device: the backend must fall back to silent, never throw out of startup or tests.

## Unsure / not checked
- BH's `XnaToYak` comment still says "provisional until --sprite-test confirms", but BH shipped a playable release on it (commit 5f43cc6), so centre/y-up is treated as confirmed.
- I didn't run a Yak2D window (the probe only compiled); the drawing calls marked ✔ are compile-verified, the rest are read from `Yak2D.Api` source.
- The xna-demos check is `dotnet test XnaDemos.slnx -p:NuGetAudit=false` (confirmed by the manager).
