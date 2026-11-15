# assets/Dan/Snake

All 30x30 RGBA PNGs, copied byte for byte from `legacy/Dan/Snake/SnakeFinal/Resources/` (source: `OldCode/Programs/Dan/SnakeFinal/SnakeFinal/Resources/`). No conversion was needed. The only change is that `snakeStart2.PNG` was renamed to lowercase `.png`. In the original, the code reads each one as `SnakeFinal.Properties.Resources.<name>` and draws it into a 30x30 PictureBox cell on a 20x20 grid (600x600 window).

| file | size | bytes | code name | used? | what it is |
|---|---|---|---|---|---|
| apple.png | 30x30, opaque (white background) | 1762 | `apple` | **no** (resource exists, never drawn) | red apple |
| snakeHead.png | 30x30, alpha | 53633 | `snakeHead` | yes | head, facing right (the starting direction) |
| snakeMiddlePart1.png | 30x30, alpha | 54212 | `snakeMiddlePart1` | yes | body segment directly behind the head |
| snakeMiddlePart2.png | 30x30, alpha | 55993 | `snakeMiddlePart2` | yes | the other body segments |
| snakeLeft.png | 30x30, alpha | 54094 | `snakeLeft` | yes | body corner for a left turn |
| snakeRight.png | 30x30, alpha | 52607 | `snakeRight` | yes | body corner for a right turn |
| snakeTail.png | 30x30, alpha | 49974 | `snakeTail` | yes | tail tip, a thin taper |
| snakeStart1.png | 30x30, opaque (white background) | 2171 | `snakeStart1` | no | early draft of the head |
| snakeStart2.png | 30x30, opaque (white background) | 1233 | `snakeStart2` (was `.PNG`) | no | early draft of the tail |

Orientation: the original turns sprites with `Image.RotateFlip`. `a` (left) uses `Rotate90FlipXY`, which is the same as rotate 270° clockwise. `d` (right) uses `Rotate270FlipXY`, which is the same as rotate 90° clockwise. A port should draw each sprite rotated by its heading rather than mutating the image. The apple has a white square background, so draw it on a white or light cell or accept the square. There is no audio and no font: it was a WinForms app with no text.
