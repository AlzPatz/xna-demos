# Survey D: Dan's corner (PokaPlaya, Snake, DansCardGames)

Group D, surveyed 2026-11-15. None of the three is really an "XNA demo". PokaPlaya is a .NET 3.5 **console** app, Snake is .NET 3.5 **WinForms**, and only DansCardGames is XNA (4.0, **Windows Phone 7** only). All three are small, with about 1,500 lines of real code between them.

## Who Dan is (from the code only)
The code never names Dan: no credits, comments or strings mention him. The only links are folder and project names: `Programs/Dan/` (PokaPlayaFinal, SnakeFinal, both Feb 2009) and `DansCardGames` (Nov 2010). AssemblyInfo holds only template defaults. There is no personal info anywhere, so nothing was removed. For credits, "made for/with Dan" is all the source supports.

## Copies found
| demo | copy used | other copies |
|---|---|---|
| PokaPlaya | `OldCode/Programs/Dan/PokaPlayaFinal` (PPF.cs 2009-02-14) | byte-identical mirror at `old_code/code/legacy/Coding/OldCode/Programs/Dan/`. No other copies. |
| Snake | `OldCode/Programs/Dan/SnakeFinal` (2009-02-24) | the same identical mirror only |
| DansCardGames | `OldCode/other/DansCardGames` (2010-11-03) | identical mirror at `old_code/code/legacy/Coding/OldCode/other/DansCardGames` |

**Other Dan-related things under OldCode** (not in this group; they belong to other projects):
- `BlackHolesAndAssSteriods/Solutions/Black Holes And Ass Steroids To Dan/`: a copy of Black Holes And Asteroids prepared to send to Dan → **black-holes** project.
- `Programming/Pats Poker Pal/PatsPokerPalLite - Send To Dan/`: a copy of Pat's Poker Pal Lite sent to Dan → **pats-poker-pal** project.
- `other/Programming/VideoPoker/`: only button art (`base_button*.png`, `flat png/`, `Unused/`), no code. It is poker themed but nothing ties it to Dan, so I left it alone.
- I found nothing else by name or content (`*dan*`, `*poka*`, `*snake*`, `CardObject`, `DeckOfCards`, `picBoxGrid`).

---

## 1. Dan/PokaPlaya: SHOW (redrawn as a card table)

**What it is.** Console poker for one player against a dealer. You start with £1000.
1. **Bet screen:** shows "Current balance", "House has earnt", "Enter bet amount". Bad input clears the screen and asks again. A bet bigger than your balance prints "**Insufficient funds to make that bet**".
2. **Deal:** shuffle (100 random swaps), then "YOUR HAND" (2 cards) and "THE FLOP" (**5** board cards). The game shows "YOUR BEST HAND" (rank string) and your balance and bet, then asks "C or F".
3. **F (fold):** your stake is lost and you go back to step 1. **C (call):** the same bet is taken again (`betCtr` = 2). Then "THE TURN & RIVER" deals **2 more** board cards (7 board cards in total, which is not real hold'em), shows your best hand, then "DEALER SHOWS" (dealer's 2 cards and hand), then "WINNING HAND" (the cards of the last ranked hand, which is the dealer's).
4. **Result:** `HandCompare` → "Player WINS £ N!!!" pays `bet × times-bet × multiplier` (pair 2, two pair 3, trips 4, straight 6, flush 9, full house 25, quads 50, straight flush 250). Otherwise "Player LOOSES!!!" (sic). Then "Again?? Y or N". The game ends on N or when the balance hits 0.

**Complete?** Yes, it runs end to end, but the rules engine is quirky (written by hand in 2009):
- The ranker evaluates 9 cards (2 hole + 7 board).
- The full house check means "two pair and trips flags with 5 winning cards".
- The flush handling double-sorts.
- `HandCompare` tie-breaks are rough. High card is rank -1, and on a high-card tie the player wins only through the fallback.
- `DealCard` increments before it returns, so `Cards[0]` is dealt last.
- The first-pass ranking reads 7 cards, while 2 of the board slots are still null or stale from the last hand. This doesn't crash because `noOfDealtCards` = 7.

**Verdict: SHOW.** It is the only finished game of the three, a two-minute bet/call/fold loop with real stakes. It is worth showing once it's redrawn with the DansCardGames card faces.

**Port notes**
- Files: `legacy/Dan/PokaPlaya/PokaPlayaFinal/PPF.cs` (all of it): `Deck`, `PokerHands`, `Betting`, `PokerApp.Main`. There is no XNA API to map. It is pure logic plus `Console.ReadLine`.
- **Rules engine:** port `Deck`, `PokerHands` and `Betting` **as written** (faithful, quirks included), as a plain C# class with no Yak2D types. Add characterisation tests that pin today's behaviour: known 7- and 9-card inputs → `bHBoolInt` and `bestHandString()`, the payout table, and the insufficient-funds path. I made the call to keep the 2009 rules rather than "fix" them, because the launcher preserves work. If wrong winners ever look broken in play, fixing them is a separate later ticket.
- **Shuffle:** inject the `Random` with a seed so tests are deterministic.
- **Screens to redraw** (one window, state machine instead of the blocking console):
  - **Bet:** balance and house totals at the top, a bet amount you change with ←/→ (or by typing digits, then Enter), and an "Insufficient funds" message.
  - **Flop:** 2 hole cards face up at the bottom, 5 board cards in a row in the middle, dealer's 2 cards face down (back = card 53) at the top, the best-hand string, and the balance and bet. Prompt: "C call / F fold".
  - **Showdown:** 2 more board cards (the row of 7 must fit: 7 × 72 px plus gaps ≈ 560 px), dealer cards flipped, both hand strings, the winning cards highlighted (draw a raised or outlined frame on the `winningCards`), and "Player WINS GBP N!!!" or "Player LOOSES!!!" (keep the original spelling).
  - **Again:** Y or N. N, or a balance of 0, returns to the launcher.
- **Text:** use a Yak2D built-in font, ASCII only. `£` won't draw (desk gotcha), so use "GBP " or draw a small glyph.
- **Cards:** load `assets/Dan/DansCardGames/cards/{1..53}.png`. Map by (value, suit) name: file n = 4·rank + suit + 1, with rank over [A,K,Q,J,10..2] and suit over [C,S,H,D]. See that MANIFEST.
- Resolution: anything about 800x600 or larger. Variable timestep is fine. There's no audio and no shaders.
- Size: about 450 lines of logic carried over, about 350 lines of screens and input, and about 200 lines of tests, so **about 1000 lines: one ticket.**

---

## 2. Dan/Snake: SHOW (with the missing loop finished in the port)

**What it is.** A WinForms Snake drawn as a 20x20 grid of 30x30 PictureBoxes in a borderless **600x600** window.
- The snake starts at a random cell with head + 2 body pieces + tail, heading right.
- A `Timer` at **400 ms** moves every segment one cell per tick, wrapping at the edges.
- **Controls:** `a` turns left and `d` turns right, **relative to the heading** (`KeyPress`).
- Each turn rotates the head image (`RotateFlip`) and records a turn point (x, y, new dir, L/R) in `turnPoints`. Body segments read the turn points as they reach them and swap in the corner pieces `snakeLeft` / `snakeRight`. The tail rotates and the turn point is dropped once the tail passes it.
- There is no exit key (Alt+F4 only).

**Complete?** **No: about half a game.**
- No apple is ever placed (`apple.png` is never drawn), so it never grows. `EatApple()` only builds the starting body in the constructor.
- There is no self-collision, score or game over, and no start or end screen.
- Corner art is only handled when a segment is moving right (`MakeTurn` cases 0, 1 and 3 are empty), so the corners look wrong in other headings.
- `Form2` is an unused 30x30 sprite test.
- What does work is the steering, the wrapping, and a body that follows the head's path with nice hand-drawn art.

**Verdict: SHOW, finished in the port.** On its own, a snake that never eats is a stub. But the art is charming, it is Dan's, and the missing part is small: spawn an apple, grow, collide with yourself, game over and restart. The port says on screen that it was completed in 2026 ("finished in 2026" in the corner label). If the manager prefers strict faithfulness, it is LEGACY ONLY. I chose SHOW because Dan's corner would otherwise have one entry.

**Port notes**
- Files: `legacy/Dan/Snake/SnakeFinal/Form1.cs` (all the logic, 480 lines) and `Form1.Designer.cs` (timer interval 400, ClientSize 600x600, borderless).
- **Don't port the PictureBox shuffle.** Its image-copying grid and `turnPoints` ArrayList are the cause of the corner bugs. Use a segment list of (x, y, heading) on a 20x20 grid instead.
- Keep:
  - the 400 ms step (a fixed-step accumulator)
  - edge wrapping
  - `a`/`d` relative turning, with ←/→ as aliases and one turn per tick
  - the random start in 1..18
  - a starting length of 4
- **Sprites:** draw each one rotated by its heading. Head = `snakeHead`, the segment behind the head = `snakeMiddlePart1`, other segments = `snakeMiddlePart2`, tail = `snakeTail`. At a bend, use `snakeLeft` or `snakeRight` rotated to the incoming heading. The art faces right at 0°. Verify each corner's base orientation on screen: the original only shows the moving-right cases.
- **Added in the port:** an apple on a random free cell (`apple.png` has a white square background, so either use a light board or accept it), +1 length per apple, self-collision → "Game over, N apples" → Space restarts and Esc returns to the launcher, and a score line.
- Background: the original form was the default WinForms grey (`SystemColors.Control`, #F0F0F0). Use that or a light colour.
- Size: about **400–500 lines: one ticket.** It uses only sprites, with no audio or shaders.

---

## 3. Dan/DansCardGames: SHOW (tiny), shared card module

**What it is.** The start of a WP7 card games app (XNA 4.0, Windows Phone only, 30 fps fixed step, default 800x480).
- `DeckOfCards.cs` has a `Card` (suit, value, texture, position, Visable, ZIndex, AceHigh, and a blackjack-style `CardValue`: faces 10, ace 1/11) and a `DeckOfCards` with suit-ordered and value-ordered resets, `ShuffleDeck` (1000 swaps) and `DealCard`.
- `Game1` loads 52 faces and the back, puts all 52 face up at (0,0) on `CornflowerBlue`, and lets you touch the topmost card under your finger and **drag it** (clamped to the screen, centred on your finger).
- There is no game: it is a card-table sandbox. `ShuffleDeck` is never called and `Background.png` is never loaded. Back on the GamePad exits.

**Complete?** It is a sandbox that works, with no rules. Bugs:
- `SetDrawOrder` never clears `drawOrder`, so the list grows with duplicates on every touch.
- The non-ace-high branch of `ResetDeckValue(int×4,bool)` never runs (`o > 13`).
- `CardValue` treats Two as the ace.

**Verdict: SHOW, as the small "card table" toy** (fix the draw-order growth). It matters more as the **shared card module** PokaPlaya needs. As a standalone demo it is thin: about a minute of dragging cards around. If the manager wants Dan's corner tighter, fold it into the PokaPlaya ticket as the card layer and mark DansCardGames LEGACY ONLY. I'd keep it as its own entry because it is the only Dan item that was XNA, and the cost is small.

**Port notes**
- Files: `legacy/Dan/DansCardGames/DansCardGames/DansCardGames/Game1.cs` (169 lines) and `DeckOfCards.cs` (299 lines).
- XNA APIs: `SpriteBatch.Draw(tex, pos, White)`, `TouchPanel` (press/move/release → **mouse** down/drag/up in the port), `GamePad` Back (→ Esc).
- Port `Card` and `DeckOfCards` into a shared `Dan/Cards` module. It loads `assets/Dan/DansCardGames/cards/1..53.png`, keeps the n ↔ (value, suit) map and is used by PokaPlaya as well.
- Sandbox: 800x480 window area. All 52 cards are stacked at the top-left as in the original, and you drag the topmost card under the cursor, which comes to the front. Two small additions to make it worth a minute: **S** shuffles and fans the deck out, and right-click flips a card to its back. Label them as port additions. `Background.png` can tile the table, since the author included it even though it was never wired.
- Size: about 250 lines for the module plus about 200 for the sandbox, so **about 450 lines.**

---

## Ticket split (suggested order)
1. **Dan's corner section + shared card module + DansCardGames sandbox.** Add the credited "Dan's corner" group to the launcher, add `Dan/Cards` (Card, Deck, texture map, tests for the n ↔ card mapping), and port the drag sandbox. About 450–600 lines.
2. **PokaPlaya.** Port the rules engine faithfully with characterisation tests, plus the bet → flop → call/fold → showdown → again screens on the card module. Depends on 1. About 1000 lines.
3. **Snake.** 20x20 grid, 400 ms step, relative steering, rotated sprites, plus the apple, growth and game over completed in the port. Independent of 1 and 2 except for the launcher section. About 450 lines.

Every ticket must say: text is ASCII only (no `£`), card art is in `assets/Dan/DansCardGames/cards/`, and Snake art is in `assets/Dan/Snake/`.

## Paths written (not committed)
| path | files | bytes |
|---|---|---|
| legacy/Dan/PokaPlaya/ | 5 (incl. README) | 43,145 |
| legacy/Dan/Snake/ | 24 (incl. README, 9 PNG) | 384,449 |
| legacy/Dan/DansCardGames/ | 66 (incl. README, 55 PNG, 1 ICO) | 120,238 |
| assets/Dan/PokaPlaya/ | 1 (MANIFEST only; uses the shared cards) | 709 |
| assets/Dan/Snake/ | 10 (9 PNG + MANIFEST) | 327,620 |
| assets/Dan/DansCardGames/ | 56 (53 card PNG + Background + GameThumbnail + MANIFEST) | 81,879 |

Left out of legacy: `.suo`, `.csproj.user`, `.vs/`, `UpgradeLog.htm` (2018), `*.cachefile`, and all `bin/` and `obj/` (xnb, dll, pdb, xap). Every texture had a source PNG, so I kept no xnb and decoded none. There are no third-party libraries. No conversions were needed: all the art was already PNG and there is no audio in any of the three.

## Cleaning changes
**None.** I grepped every text file case-insensitively for the full list in the rules (swear words, slurs, password/pwd/secret/apikey, @gmail/@hotmail, http/ftp, IPs, `C:\Users` / personal paths). The only hits were VS boilerplate: runtime version strings, schema URLs and the WP7 ProductID GUID. I didn't need to rename any file or folder. The only change to the copies was clearing the executable bit, an artefact of the NTFS copy.

## Flags for the manager
- The card faces look like the classic Windows card-deck art (third-party). They are fine for this private repo, but note it if the repo is ever published.
- Two verdicts were judgement calls: Snake is SHOW because the port finishes it, and DansCardGames is its own entry rather than only the card layer. Both are easy to flip, as described above.
