# assets/Dan/DansCardGames

PNG, copied byte for byte from `legacy/Dan/DansCardGames/` (source: `OldCode/other/DansCardGames/DansCardGames/`). No conversion was needed. The cards are indexed 4-bit PNGs (opaque). In the original they are XNA content loaded as `Content.Load<Texture2D>("1")` … `("53")`. Faces 1–52 go into `deckOfCards.Deck[i].texture` with i = n-1, and 53 is `CardBack`.

**Shared card art:** PokaPlaya (a console game with no art of its own) should use these faces too. Its `CardSuit` order (Clubs, Diamonds, Hearts, Spades) and `CardValue` order (Ace…King) differ from the file numbering, so map by name and not by index.

**File number → card:** n = 4·r + s + 1, where r indexes [Ace, King, Queen, Jack, Ten, …, Two] (0–12) and s indexes [Clubs, Spades, Hearts, Diamonds] (0–3). This matches `ResetDeckValue(0,2,3,1,true)`, which the game calls, and I checked it against the images.

**Provenance:** the faces look like the classic Windows card-deck art, so they are probably not the operator's own. They are fine for a private preservation repo, but say so if the repo ever goes public.

| file | size | bytes | content name | card |
|---|---|---|---|---|
| Background.png | 173x173 RGB | 12776 | (none; listed in the csproj, never loaded) | blue rounded-glass tile, unused |
| GameThumbnail.png | 64x64 RGB | 5734 | (WP7 tile icon) | small version of the same tile |
| cards/1.png | 72x96 | 440 B | `1` | Ace of Clubs |
| cards/2.png | 72x96 | 583 B | `2` | Ace of Spades |
| cards/3.png | 72x96 | 453 B | `3` | Ace of Hearts |
| cards/4.png | 72x96 | 388 B | `4` | Ace of Diamonds |
| cards/5.png | 72x96 | 3033 B | `5` | King of Clubs |
| cards/6.png | 72x96 | 3083 B | `6` | King of Spades |
| cards/7.png | 72x96 | 3189 B | `7` | King of Hearts |
| cards/8.png | 72x96 | 3093 B | `8` | King of Diamonds |
| cards/9.png | 72x96 | 3044 B | `9` | Queen of Clubs |
| cards/10.png | 72x96 | 3220 B | `10` | Queen of Spades |
| cards/11.png | 72x96 | 3149 B | `11` | Queen of Hearts |
| cards/12.png | 72x96 | 3110 B | `12` | Queen of Diamonds |
| cards/13.png | 72x96 | 3153 B | `13` | Jack of Clubs |
| cards/14.png | 72x96 | 3092 B | `14` | Jack of Spades |
| cards/15.png | 72x96 | 3111 B | `15` | Jack of Hearts |
| cards/16.png | 72x96 | 3046 B | `16` | Jack of Diamonds |
| cards/17.png | 72x96 | 623 B | `17` | Ten of Clubs |
| cards/18.png | 72x96 | 596 B | `18` | Ten of Spades |
| cards/19.png | 72x96 | 630 B | `19` | Ten of Hearts |
| cards/20.png | 72x96 | 554 B | `20` | Ten of Diamonds |
| cards/21.png | 72x96 | 679 B | `21` | Nine of Clubs |
| cards/22.png | 72x96 | 608 B | `22` | Nine of Spades |
| cards/23.png | 72x96 | 634 B | `23` | Nine of Hearts |
| cards/24.png | 72x96 | 533 B | `24` | Nine of Diamonds |
| cards/25.png | 72x96 | 612 B | `25` | Eight of Clubs |
| cards/26.png | 72x96 | 618 B | `26` | Eight of Spades |
| cards/27.png | 72x96 | 625 B | `27` | Eight of Hearts |
| cards/28.png | 72x96 | 525 B | `28` | Eight of Diamonds |
| cards/29.png | 72x96 | 610 B | `29` | Seven of Clubs |
| cards/30.png | 72x96 | 609 B | `30` | Seven of Spades |
| cards/31.png | 72x96 | 606 B | `31` | Seven of Hearts |
| cards/32.png | 72x96 | 513 B | `32` | Seven of Diamonds |
| cards/33.png | 72x96 | 510 B | `33` | Six of Clubs |
| cards/34.png | 72x96 | 520 B | `34` | Six of Spades |
| cards/35.png | 72x96 | 531 B | `35` | Six of Hearts |
| cards/36.png | 72x96 | 463 B | `36` | Six of Diamonds |
| cards/37.png | 72x96 | 553 B | `37` | Five of Clubs |
| cards/38.png | 72x96 | 558 B | `38` | Five of Spades |
| cards/39.png | 72x96 | 578 B | `39` | Five of Hearts |
| cards/40.png | 72x96 | 478 B | `40` | Five of Diamonds |
| cards/41.png | 72x96 | 474 B | `41` | Four of Clubs |
| cards/42.png | 72x96 | 486 B | `42` | Four of Spades |
| cards/43.png | 72x96 | 494 B | `43` | Four of Hearts |
| cards/44.png | 72x96 | 435 B | `44` | Four of Diamonds |
| cards/45.png | 72x96 | 505 B | `45` | Three of Clubs |
| cards/46.png | 72x96 | 511 B | `46` | Three of Spades |
| cards/47.png | 72x96 | 508 B | `47` | Three of Hearts |
| cards/48.png | 72x96 | 440 B | `48` | Three of Diamonds |
| cards/49.png | 72x96 | 457 B | `49` | Two of Clubs |
| cards/50.png | 72x96 | 463 B | `50` | Two of Spades |
| cards/51.png | 72x96 | 474 B | `51` | Two of Hearts |
| cards/52.png | 72x96 | 411 B | `52` | Two of Diamonds |
| cards/53.png | 71x96 | 239 B | `53` | card back |

There is no audio and no spritefont: the game draws only sprites on `Color.CornflowerBlue`.
