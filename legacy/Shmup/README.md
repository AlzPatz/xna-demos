# Shmup (PhonoShmup / "PhonoSmush")

A side-scrolling shoot-'em-up prototype starring PhonoJack (the operator's headphone character), flying a little rocket car. Two tiled parallax layers (a 128 px blue circuit-board back layer and a 256 px brown wall/border/pipe fore layer) scroll left; the whole world is drawn through a camera matrix that slowly rotates to a random target angle between -45 and +45 degrees, then picks a new target. Coloured "buttons" (blue/red/green/yellow animated discs) spawn off the right edge and drift left. Up/Down arrows move Phono between the top and bottom borders. There is no shooting, no collision with buttons (a TODO), no score and no screens: it is the scrolling/rotation tech test for a shmup, with a debug overlay showing the rotation values.

- **XNA version:** 3.1 (.NET 3.5, Windows, 1280x720).
- **Source:** `~/Documents/old_code/old_code/Coding/OldCode/Shmup/v0.01/` (PhonoSmush.sln + PhonoSmush/). The `v0.01/` level is dropped here: this folder is that folder.
- **Other copies:** `v0.01/Backup/PhonoSmush/` and `v0.01/PhonoSmush/Backup/` are Visual Studio conversion backups: identical `.cs` files, a csproj differing only in TargetFramework (v4.0), and no Content. Not copied.
- **Left out:** bin/, obj/, `.suo`, `.user`, `.cachefile`, `UpgradeLog*.XML`, `_UpgradeReport_Files/`, the Backup folders. No third-party libraries. `InputHandler.cs` is the operator's own Ape2D input class (namespace `Ape2D`), kept.
- **Authorship note:** AssemblyInfo named a different machine/company and the code style (m_ prefixes) differs from the operator's; parts may have been written with a collaborator in 2010.

## Cleaning
- `PhonoSmush/Properties/AssemblyInfo.cs:11,13`: a personal name (company/copyright) → `REMOVED`.
- `PhonoSmush/InputHandler.cs:1`: operator's full name in a copyright comment → `REMOVED`.
- `PhonoSmush/PhonoShmup.csproj:24` keeps `http://localhost/PhonoSmush/` (Visual Studio's default publish URL, not a real server).
- No swear words found.
