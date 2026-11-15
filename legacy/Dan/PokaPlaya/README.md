# PokaPlaya (Dan's corner)

A console poker game for one player against a dealer, from February 2009. You start with £1000. You enter a bet, get two hole cards and five board cards (the code calls them "THE FLOP"), and see your best hand so far. Then you call or fold. Calling takes the same bet again and deals two more board cards ("THE TURN & RIVER", so the board ends up with 7 cards). The dealer's two cards are shown, both hands are ranked and compared, and a win pays your total stake times a fixed multiplier (pair x2, two pair x3, trips x4, straight x6, flush x9, full house x25, quads x50, straight flush x250). The game keeps a running "house has earnt" total and asks "Again?? Y or N". It ends when you answer N or run out of money. It is all text in one `PPF.cs` (about 1000 lines): `Deck`, `PokerHands` (hand ranker and comparer), `Betting` and the `PokerApp.Main` loop.

- **Tech:** .NET 3.5 console exe (`OutputType Exe`), Visual Studio 2008 solution. **Not XNA**: no graphics and no sound.
- **Source:** `~/Documents/old_code/old_code/Coding/OldCode/Programs/Dan/PokaPlayaFinal` (newest file dated 2009-02-14). There is a byte-identical mirror at `old_code/code/legacy/Coding/OldCode/Programs/Dan/`. No other copies were found.
- **Dan:** The code itself never names Dan. The only link is the folder (`Programs/Dan/`). AssemblyInfo says only "Copyright © 2009".
- **Left out:** `PokaPlayaFinal.suo`, `PokaPlayaFinal.csproj.user`, `bin/`, `obj/`. There were no libraries and no content.
- **Cleaning:** I grepped every text file for swear words, slurs, credentials, emails, URLs, IPs and personal paths and found nothing, so nothing was changed. Files are copied as they were. I only cleared the executable bit.
