# Snake (Dan's corner)

An unfinished WinForms Snake from February 2009. A borderless 600x600 window holds a 20x20 grid of 30x30 `PictureBox`es. The snake starts at a random cell with a head, three body pieces and a tail, heading right. A 400 ms `Timer` moves it one cell per tick and it wraps at the edges. `a` turns left and `d` turns right, relative to the way the snake is heading. Each turn rotates the head image and pushes a turn point (x, y, new direction, left/right) that the body segments follow, swapping in corner pieces (`snakeLeft` / `snakeRight`) and rotating the tail.

**Missing pieces:** No apple is ever placed (`apple.png` is a resource but is never used), so the snake never grows after the start. `EatApple()` is only called three times in the constructor to build the starting body. There is no self-collision, score or game over. Corner graphics are only handled when a segment is moving right (`MakeTurn` cases 0, 1 and 3 are empty). `Form2` is an unused 30x30 test form showing `snakeLeft`. `snakeStart1/2.png` are unused early drafts with white backgrounds.

- **Tech:** .NET 3.5 WinForms (`System.Windows.Forms`, `System.Drawing`), Visual Studio 2008. **Not XNA.**
- **Source:** `~/Documents/old_code/old_code/Coding/OldCode/Programs/Dan/SnakeFinal` (newest file dated 2009-02-24). There is a byte-identical mirror under `old_code/code/legacy/`. No other copies were found.
- **Dan:** The code never names Dan. The only link is the folder (`Programs/Dan/`).
- **Left out:** `SnakeFinal.suo`, `SnakeFinal.csproj.user`, `bin/`, `obj/`. The art (9 PNGs in `Resources/`) is kept as it was.
- **Cleaning:** The grep found nothing, so nothing was changed. I only cleared the executable bit.
