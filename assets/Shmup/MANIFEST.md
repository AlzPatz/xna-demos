# Shmup assets

From `legacy/Shmup/PhonoSmush/Content/` (source: `OldCode/Shmup/v0.01/PhonoSmush/Content/`). PNGs copied byte for byte; the BMP converted with `magick 1x1.bmp PNG32:1x1.png`. No audio in this project.

| File | Size (px) | Bytes | Content name in code | Use |
|---|---|---|---|---|
| PhonoFlyMid_140x80.png | 560x80 | 41504 | `graphics/Phono` | PhonoJack flying, 4 frames of 140x80 in one row, 120 ms per frame |
| ButtonBlue_50x50.png | 150x50 | 12129 | `graphics/ButtonBlue` | drifting button, 3 frames of 50x50, 150 ms per frame |
| ButtonGreen_50x50.png | 150x50 | 11791 | `graphics/ButtonGreen` | as above |
| ButtonRed_50x50.png | 150x50 | 12204 | `graphics/ButtonRed` | as above |
| ButtonYellow_50x50.png | 150x50 | 12276 | `graphics/ButtonYellow` | as above (never spawned: the code picks `Next(0,3)`) |
| ShmupBG_128x128.png | 512x256 | 42014 | `graphics/TilesBack128` | back-layer tile sheet, 4x2 tiles of 128; code uses row 0, columns 0-2, random horizontal flip |
| ShmupFG-MG_256x256.png | 1024x1024 | 219262 | `graphics/TilesFront256` | fore-layer sheet, 4x4 tiles of 256: row 0 borders, row 1 walls, row 3 pipes |
| 1x1.png | 1x1 | 322 | `Graphics\1x1` | white pixel (loaded, unused) |

Font: `Fonts\Arial` = Arial 11 regular spritefont, debug overlay only. Use a Yak2D built-in font.
