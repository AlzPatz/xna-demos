# BeatPlatformer assets

From `legacy/BeatPlatformer/Beat Experimental Platformer Engine/Content/` (the files the content project builds). Copied byte for byte; all are RGBA PNG. No audio, no fonts (FPS goes in the window title). Total about 7.8 MB.

| File | Size (px) | Bytes | Content name | Use |
|---|---|---|---|---|
| level.png | 5120x1440 | 1486360 | `level` | the level: drawn 1:1 behind the player and read back on the CPU as the collision map. Alpha is binary: alpha 0 = empty, anything else = solid (the XNA code compared against 0x00FFFFFF, transparent white; a port should test alpha) |
| sky.png | 1280x1440 | 417771 | `sky` | far layer, scroll 0.2, tiled horizontally every screen width |
| hills.png | 2560x1440 | 3927317 | `hills` | middle layer, scroll 0.35, wraps every two screens |
| charstrip.png | 1776x335 | 933639 | `charstrip` | PhonoJack walk, 8 frames of 222x335; the code steps 220-wide cells and asks for 355 high (so frames creep 2 px each; a port can use 222), 70 ms per frame, origin (110, 315), scale 0.5 |
| distortionman.png | 1200x384 | 365047 | `distortionman` | prop: 3 frames of 400x384, 30 ms per frame, drawn at screen (1000, 50) scale 0.5 |
| scratch.png | 800x721 | 680426 | `scratch` | prop: one frame, drawn at screen (850, 350) scale 0.5 |

Note: level.png is 5120 px wide; Yak2D/Veldrid textures go to at least 8192 on the target GPUs, so one texture is fine.
Not copied (legacy only): `Sprites/level2.png` (an alternate level), the `.bmp` working copies, `Sprites/Design Files/`.
