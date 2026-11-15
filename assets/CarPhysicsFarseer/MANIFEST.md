# CarPhysicsFarseer assets

Copied byte for byte from `legacy/CarPhysicsFarseer/CarPhysicsFarseer/CarPhysicsFarseerContent/` (already PNG/WAV; no magenta colour-key pixels found, so no conversion was needed).

| File | Bytes | Size | Content name | Used for |
|---|---|---|---|---|
| `track_texture_texture.png` | 2853438 | 2048x2048 | `track_texture_texture` | the drawn track; its size also sets the world boundary loop |
| `track_texture_flat.png` | 41207 | 2048x2048 | `track_texture_flat` | surface mask read per pixel: (0,0,0) tarmac=1, (50,100,0) grass=2, (255,255,0) sand/gravel=3, else 0. Read it unfiltered and exactly |
| `track_collision_quarter_size.xml` | 19943 | – | read from `Content//track_collision_quarter_size.xml` with XDocument | 167 wall polygons (3–8 vertices), coordinates in quarter-size pixels (×4 × pixel width → metres) |
| `F1_90x240.png` | 16127 | 240x90 | `F1_90x240` | car sprite, scale 0.22, tinted per player; the collision box is 0.95 of it |
| `BlackWheel.png` | 314 | 33x19 | `BlackWheel` | rear wheels (source rect 33x19) |
| `FrontWheel.png` | 316 | 33x17 | `FrontWheel` | loaded; the draw code uses BlackWheel for all four wheels, the fronts rotated by steering |
| `circle.png` | 638 | 50x50 | `circle` | diagnostic per-wheel force circles (tinted red/blue) |
| `HUD_flat.png` | 6037 | 200x200 | `HUD_flat` | player HUD panel |
| `Shift_Up.png` | 48103 | 25x25 | `Shift_Up` | shift-up light |
| `Shift_Down.png` | 49869 | 25x25 | `Shift_Down` | shift-down light |
| `engine.wav` | 23512 | PCM s16, 44.1 kHz, stereo, 0.107 s | `engine` (SoundEffect) | looped engine note; pitch = −1 + 2·(rpm−1000)/19000, clamped to +1 (XNA pitch is in octaves, −1…+1) |
| `slide.wav` | 272376 | PCM s16, 44.1 kHz, stereo, 1.51 s | (not loaded) | in the content project but unused; kept for a tyre-squeal option |

The 1x1 HUD colour textures and the wheel dot are created in code (`Texture2D.SetData`), so they have no files.
Fonts (not converted): `CarHud` = Arial 10 Regular.
Extra source art (`HUD.png`, `F1_Basic.png`, `f1_car.png`, `F1_90x240_OLD.png`, `track_small_quartersize.png`) is kept in `legacy/CarPhysicsFarseer/car stuff/`; a port doesn't need it.
