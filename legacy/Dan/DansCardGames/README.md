# DansCardGames (Dan's corner)

The start of a Windows Phone 7 card games app from November 2010. `DeckOfCards.cs` has `Card` (suit, value, texture, position, visibility, z-index, an ace-high flag and a blackjack-style `CardValue`: faces count 10, ace 1 or 11), plus `DeckOfCards` with several reset orders, a shuffle and a deal. `Game1.cs` loads the 52 card faces and the card back (content `1`–`53`) and draws every card at (0,0) on a cornflower-blue screen. Touching a card picks the topmost one under your finger and you can drag it around, clamped to the screen. That is all: there is no game yet. It is a card-table sandbox. `ShuffleDeck()` is never called and `Background.png` is never loaded.

**Known bugs:** `SetDrawOrder` never clears `drawOrder`, so every touch appends the visible cards again (the list keeps growing). The non-ace-high branch of `ResetDeckValue(int,int,int,int,bool)` loops `o > 13` and never runs. `Card.CardValue` treats `val == 1` (Two) as the ace. These bugs don't show in the sandbox.

- **Tech:** XNA Game Studio 4.0, Windows Phone platform only (VS 2010 Express for WP). It uses `SpriteBatch`, `TouchPanel` and `GamePad` Back to exit. Fixed step at 30 fps (`TargetElapsedTime` 333333 ticks). The backbuffer is not set, so it uses the WP7 default of 800x480.
- **Source:** `~/Documents/old_code/old_code/Coding/OldCode/other/DansCardGames` (sources dated 2010-11-03). There is a byte-identical mirror under `old_code/code/legacy/`. No other copies were found.
- **Dan:** The only links are the project name and the solution/title "DansCardGames". AssemblyInfo is the template default ("Microsoft", 2010).
- **Left out:** `.suo`, `.vs/`, `UpgradeLog.htm` (a 2018 VS migration report), `DansCardGames.csproj.Debug.cachefile`, `bin/` and `obj/` (compiled `.xnb`, `.dll`, `.xap`). Every texture has its source PNG, so no xnb was needed.
- **Card art:** The 53 card PNGs (72x96; the back is 71x96) look like the classic Windows card-deck faces, so they are probably third-party art rather than the operator's own. They are kept as they were.
- **Cleaning:** The grep found nothing, so nothing was changed. I only cleared the executable bit.
