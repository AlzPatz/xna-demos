# CarSim (DragSimFirstTest) assets

Source: `legacy/CarSim/DragSimFirstTest/DragSimFirstTest/Content/Images/*.bmp` (24-bit or palette BMP). XNA 3.0's TextureProcessor applies its default colour key: exact magenta (255,0,255) becomes transparent. Converted with ImageMagick: `magick X.bmp -alpha set -fill none -opaque '#FF00FF' PNG32:x.png`, an exact match with no fuzz, the same as XNA. A few near-magenta anti-aliased pixels at the Viper's edges stay faintly pink, as they did in the original. `road.bmp` has no magenta and was converted straight to PNG32.

| File | Bytes | Size | Content name | Used for |
|---|---|---|---|---|
| `vipercutGreen.png` | 67260 | 948x213 | `Images\vipercutGreen` | Viper body, drawn at 1/1.6 scale centred on (300,400) |
| `wheelcutGreen.png` | 251277 | 410x410 | `Images\wheelcutGreen` | front/rear wheels, scale 1/(2.7·1.6), wheel centres at (777,152)/(225,152) in body pixels, rotated by the wheel angles |
| `road.png` | 68870 | 838x130 | `Images\Road` | two road tiles at y 470, scrolled by speed and wrapped every 838 px |
| `RevCounter.png` | 48144 | 401x401 | `Images\RevCounter` | rev counter, scale 0.66, top right |
| `Speedometer.png` | 22982 | 201x201 | `Images\Speedometer` | speedo, scale 0.8 |
| `Needle.png` | 2146 | 43x187 | `Images\Needle` | needle for both gauges, origin (21.5,21.5) |

Not converted: `wheelcutGreen - Copy - Copy.bmp` (an unused variant, not in the content project; kept in legacy).
Fonts (not converted): `BasicText` = Kootenay 14 Regular (FPS), `ReadOutText` = Kootenay 10 Regular (readouts).
No audio in this project.
Note: the Viper and the wheel look like cut-outs of photos, probably from the web in 2009.
