# assets/Dan/PokaPlaya

No files. The original is a .NET 3.5 console app (`PPF.cs`) with no images, sound or fonts: it prints card names as text, for example "Ace of Spades".

A Yak2D port redraws it as a card table and uses the shared faces in `assets/Dan/DansCardGames/cards/` (1–52 faces, 53 back, 72x96). That MANIFEST has the file-number → card mapping. Map PokaPlaya's `CardSuit {Clubs, Diamonds, Hearts, Spades}` and `CardValue {Ace…King}` by name, because the file numbering uses a different order.

Text uses a Yak2D built-in font. The original prints `£`, which is not ASCII and the built-in fonts can't draw it, so a port must show it another way (for example "GBP" or a small drawn glyph).
