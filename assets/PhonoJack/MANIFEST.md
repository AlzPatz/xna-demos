# PhonoJack assets

Everything the Yak2D port of PhonoJack needs. All files come from `~/Documents/old_code/old_code/Coding/OldCode/PhonoJack/Beat/Content/` (the copy in `legacy/PhonoJack/Beat/Content/`) and were already PNG or 16-bit PCM WAV, so all are copied byte for byte; nothing was converted. 33 files, 16 MB. The XACT banks (`Songs/Xact/Win/*.xwb`) hold the same WAVs, so they were not extracted.

Content names are as passed to `Content.Load` (relative to the game folder); config names come from the XML in `legacy/PhonoJack/Beat/Content/ConfigFiles/`.

## Screens (`screens/`)
| File | Bytes | Size | Content name | Use |
|---|---|---|---|---|
| `logoscreen.png` | 1,810,918 | 1280x720 | `Content/logoscreen` | "Project Beat: Phono Jack / Concept Demo Engine" title art; shown on the game canvas before the level loads (`screenLogo` in `Screens/BeatGameScreens/screenSplash.cs`). |
| `mainmenu.png` | 636,279 | 1280x720 | `Content/mainmenu` | "MAIN MENU / A PLAY / B QUIT" art with characters; `screenMainMenu` loads it but nothing pushes that screen. Good for a launcher-era title screen. |
| `splashscreen.png` | 64,836 | 1280x720 | `Content/splashscreen` | Red placeholder "SPLASH SCREEN"; unused. |

## Level (`level/`)
| File | Bytes | Size | Content name | Use |
|---|---|---|---|---|
| `L1-BG1.png` | 496,151 | 1024x1024 | `Content/LevelOne/L1-BG1` | Playing-layer tile sheet: 4x4 grid of 256x256 tiles, 13 used (index 0–12; index 13 = empty). `SimpleLevel.xml` gives per-tile index and flip (0 none, 1 horizontal, 2 vertical, 3 both). |
| `L1-BGCol.png` | 59,375 | 1024x1024 | `Content/LevelOne/L1-BGCol` | Collision mask sheet, same layout as L1-BG1. Read as packed uint: transparent white `0x00FFFFFF` = clear, opaque green `0xFF00FF00` = sticky (wall-slide/wall-jump) wall, anything else solid. Load without premultiplying alpha so the values compare exactly. |
| `L1-BG2.png` | 609,324 | 1024x1024 | `Content/LevelOne/L1-BG2` | Parallax sheet used by all 5 background layers (orange/purple sky gradients, black city skylines, a tower). Tile rectangles, grids, scroll factors (h 0.04–0.3, v 0.008–0.07) and bottom offsets are in `SimpleLevelConfig.xml`. |
| `Dstrip1.png` | 16,203 | 1560x60 | `Content\BackgroundObjects\Dstrip1` | Blimp, 13 frames of 120x60, spawned at random (1 in 100 per frame) and drifting across the background, draw order 1. |

## Sprites (`sprites/`)
Frames are laid out in one row; the frame size is in the file name.

| File | Bytes | Size | Frames | Config / use |
|---|---|---|---|---|
| `phonojack/PhonoStand_105x135.png` | 16,755 | 315x135 | 3 | Standing, 400 ms/frame. |
| `phonojack/PhonoWalk_105x135.png` | 86,800 | 1050x135 | 10 | Walking, 50 ms/frame scaled by speed. |
| `phonojack/PhonoRun_105x135.png` | 73,564 | 1050x135 | 10 | Running (speed > 0.6), 50 ms/frame. |
| `phonojack/PhonoJump_105x135.png` | 53,366 | 945x135 | 9 | 3 rising (ping-pong) + 3 arc + 3 falling, 80 ms/frame. |
| `phonojack/PhonoSlide_105x135.png` | 12,929 | 315x135 | 3 | Wall slide, ping-pong, 50 ms. |
| `phonojack/PhonoSkid_105x135.png` | 16,802 | 315x135 | 3 | Skid when reversing, 50 ms. |
| `phonojack/PhonoStance_105x135.png` | 27,215 | 315x135 | 3 | Unused (fighting stance). |
| `phonojack/PhonoCrouch_105x135.png` | 18,672 | 210x135 | 2 | Unused. |
| `phonojack/PhonoHurt_105x135.png` | 10,768 | 105x135 | 1 | Unused. |
| `phonojack/PhonoBlast_105x135.png` | 35,640 | 525x135 | 5 | Unused. |
| `phonojack/PhonoPunch1_105x135.png`, `PhonoPunch2_105x135.png` | 27,093 / 28,142 | 315x135 | 3 each | Unused. |
| `phonojack/PhonoKick1_105x135.png`, `PhonoKick2_105x135.png` | 26,356 / 27,699 | 315x135 | 3 each | Unused. |
| `flamer/FlamerWalk_75x115.png` | 39,643 | 750x115 | 10 | Flamer walking, 200 ms/frame. |
| `flamer/Flamershoot_75x115.png` | 19,725 | 225x115 | 3 | Shooting, 400 ms/frame, ping-pong. |
| `flamer/FlamerHurt_75x115.png` | 19,936 | 150x115 | 2 | Hurt (drawn red), 600 ms; no code ever enters this state. |
| `flamer/Fireball_55x25.png` | 6,471 | 605x25 | 11 | Projectile type 0 (`Content/CharacterSprites/Flamer/Fireball_55x25`). |

Content names: `Content/CharacterSprites/PhonoJack/<name>` and `Content/CharacterSprites/Flamer/<name>`, file name without `.png`.

## Effects (`fx/`)
| File | Bytes | Size | Content name | Use |
|---|---|---|---|---|
| `distortiontest4.png` | 48,206 | 100x72 | `Content/Random/distortiontest4` | Distortion brush: drawn 10 times down a 100 px wide band that sweeps across a (127,127,0) map each frame; the "Test" shader offsets pixels by (r-0.5, g-0.5) x 0.012. |
| `target.png` | 59,615 | 100x100 | `Content\Random\target` | Red cross-hair debug cursor moved with the DPad (hold RB for fast); pad X prints the collision value under it. |

## Audio (`audio/`)
All 16-bit PCM, 44.1 kHz.

| File | Bytes | Length | Channels | Source / use |
|---|---|---|---|---|
| `menumusic3.wav` | 3,897,244 | 22.07 s | stereo | `Songs/Menu/menumusic3.wav`; XACT cue index 4 of bank `menu`, the one the game plays ~100 frames after the level starts (`Play(4, "menu", 0, 16)`: once, 16 bars at 174 bpm). |
| `menumusic1.wav` | 3,897,740 | 22.07 s | stereo | `Songs/Menu/menumusic1.wav`; cue 2, loaded but not played. |
| `menumusic2.wav` | 3,899,044 | 22.08 s | stereo | `Songs/Menu/menumusic2.wav`; cue 3, loaded but not played. |
| `click1.wav` | 12,328 | 0.09 s | mono | `Songs/Menu/click1.wav`; cue 0, not played. |
| `click2.wav` | 12,768 | 0.08 s | mono | `Songs/Menu/click2.wav`; cue 1, not played. |
| `testloop.wav` | 307,200 | 1.71 s | stereo | `Songs/TestSong/testloop1.wav`. All six test loops (`TestSong/` and `TestSong2/`, loop1–3) are the same file; banks `testsong`/`testsong2` load them but nothing plays them. |

`Songs/Playlist.xml` (in legacy) has the bpm/resolution per bank: testsong 20/8, testsong2 120/8, menu 174/32.

## Fonts (not converted)
- `font_large`: Miramonte 35 Bold (front-end menu items and titles).
- `font_small`: Miramonte 14 Bold (loaded, not drawn).
- `SpriteFont1`: Kootenay 14 Regular (not loaded).

Front-end colours from `style.xml`: background white, text (200,200,200), selected (255,196,0). A port can use Yak2D's built-in fonts.

## Not included (kept only in legacy)
`LevelOne/sky.png` (1280x1440 sunset, only used by `SkyLayer`, which nothing creates), `Random/distortiontest.png`, `distortiontest2.png`, `distortiontest3.png`, the duplicate `* - Copy.png` sprites and `LevelOne/BackgroundObjects/Dstrip1.png` (same bytes as `BackgroundObjects/Dstrip1.png`), the `.ico` files and `GameThumbnail.png`.
