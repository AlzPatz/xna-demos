# GoodOleGolf assets

All of these were already PNG (RGBA) in `GoodOleGolf/GoodOleGolf/GoodOleGolfContent/` and are copied byte for byte (no conversion). The content name is what `Content.Load` asks for.

| File | Bytes | Size | Content name | Used for |
|---|---|---|---|---|
| `splashscreen.png` | 17027 | 800x480 | `splashscreen` | splash, 5 s or tap |
| `menuscreen.png` | 15994 | 800x480 | `menuscreen` | menu; PLAY button hit box x 577–750, y 199–… |
| `endgamescreen.png` | 16539 | 800x480 | `endgamescreen` | end screen ("N shots for 4 holes" drawn over it at 275,250) |
| `Levels/level0.png` … `level3.png` | 17813 / 15312 / 83903 / 66402 | 1600x480 each | `Levels\level0`…`3` | hole art **and** collision mask (read back with GetData), tee at (44,431) for all four |
| `ball.png` | 50582 | 25x25 | `ball` | ball, drawn at 6x6 (radius 2 + 1) |
| `golfer_body.png` | 48905 | 45x90 | `golfer_body` | golfer, scale 0.8 |
| `golfer_armsandstick.png` | 49086 | 7x128 | `golfer_armsandstick` | arms+club, rotated by the swing angle |
| `pixel.png` | 118 | 1x1 | `pixel` | power bar (drawn red) |

Mask colours must stay exact, so keep these PNG and lossless and sample them unfiltered: black (0,0,0) ground, (0,0,255) water, (255,255,0) sand, (0,255,0) hole, (14,71,31) green, (0,0,64) open air, white (255,255,255) non-colliding object.

Fonts (not converted; use Yak2D's built-in fonts): `Font` = Segoe UI Mono 14 Regular, `FontLarge` = Segoe UI Mono 32 Bold.
No audio in this project.
