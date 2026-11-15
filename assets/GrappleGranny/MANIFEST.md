# GrappleGranny assets

Everything the Yak2D port of GrappleGranny needs. All files come from `~/Documents/old_code/old_code/Coding/OldCode/GrappleGranny/GrappleGranny/GrappleGrannyContent/` (the copy in `legacy/GrappleGranny/`). All were PNG already and are copied byte for byte, except `menuscreen.png` (cleaned, see below). 20 files, 276 KB. No sounds: the game has none.

The content name is what `Game1.LoadContent` passes to `Content.Load`.

| File | Bytes | Size | Content name | Use |
|---|---|---|---|---|
| `levels/level0.png` … `levels/level8.png` | 8,060 – 15,045 | 800x480 each | `Levels\level0` … `Levels\level8` | Both the drawn level and the collision mask (read per pixel with `GetData<Color>`). Exact colours matter: clear (51,204,255), grey (128,128,128) and blue (0,0,255) solid + grapple-able, yellow (255,255,0) bouncy, red (255,0,0) kills, green (0,255,0) goal (also grapple-able). Load them without premultiplying or filtering so the colours compare exactly. |
| `splashscreen.png` | 17,172 | 800x480 | `splashscreen` | Splash, 5 s or a touch. |
| `menuscreen.png` | 37,086 | 800x480 | `menuscreen` | Menu with instructions; PLAY button at x 577–750, y 199–354, NEW CONTROLS at x 577–750, y 370–450. |
| `endgamescreen.png` | 16,582 | 800x480 | `endgamescreen` | End screen; total time and attempts are drawn over it. |
| `circle.png` | 51,341 | 25x25 | `circle` | Granny (drawn 20x20 at her position). |
| `ropepiece.png` | 229 | 5x5 | `ropepiece` | One rope segment, drawn at each Verlet point minus (2,2). |
| `glider.png` | 241 | 25x25 | `glider` | Glider state, origin (12.5,12.5), scale 1.3, flipped by x velocity. |
| `parachute.png` | 252 | 25x25 | `parachute` | Parachute state, origin (12.5,12.5), scale 1.5, rotated to face away from the velocity. |
| `cross.png` | 420 | 45x45 | `cross` | Launch aim markers (dark red tint): press point, drag point, and a half-size one on the launch line. |
| `touch_freefallpad.png` | 3,044 | 160x480 | `touch_freefallpad` | NEW CONTROLS zone overlay at x 0, alpha 0.25. |
| `touch_grapplepad.png` | 9,846 | 480x480 | `touch_grapplepad` | Zone overlay at x 160. |
| `touch_glidandparachutepad.png` | 3,076 | 160x480 | `touch_glidandparachutepad` | Zone overlay at x 640 (top half glide, bottom half parachute). |

## Cleaning
`menuscreen.png`: the original text said "YELLOW is bouncy shit." and "grapple onto GREY boring shit". The two words were painted over in the background orange (255,127,39) and `****` drawn in their place (Liberation Sans Bold 20 px, black) with ImageMagick. Everything else in the image is as it was.

## Fonts (not converted)
- `Font`: Segoe UI Mono, 14, Regular (HUD line, FPS, prompts).
- `FontLarge`: Segoe UI Mono, 32, Bold ("Granny is down!", "Level Complete in …", total time).

A port can use Yak2D's built-in fonts at similar sizes.

## Not included (kept only in legacy)
`circle2.png`, `level_test.png`, `Background.png`, `GameThumbnail.png`, `Game.ico`: none is loaded by the game.
