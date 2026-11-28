# xna-demos

A collection of small XNA 3.x/4.0 demos and incomplete projects from 2009–12, ported to Yak2D, with audio through MiniAudioEx.

There are some member berry demos that belong to Mistamerlin [boxsie] that I happened to have on an old hardrive.

- `src/`: the launcher and one demo per project. Only the bits worth showing go in here.
- `legacy/<demo>/`: the original source of each project, kept so no work is lost. Swear and rude words are replaced with `****`, really bad sentences are deleted, and secrets are removed.
- `assets/<demo>/`: art and audio the ports load, in PNG/WAV, with a `MANIFEST.md` each.
- `docs/PLAYBOOK.md`: how a port is built here (packages, Yak2D skeleton, XNA mapping, audio, tests, gotchas). `docs/reference/` holds code to crib from (the Black Holes port, Box2D.NET usage).

## What's in it

| Demo | From |
|---|---|---|
| GrappleGranny | WP7 XNA 4.0 physics puzzler, 2011 |
| PhonoJack  | XNA 3.1 platformer on Ape2D engine, 2010 (Ape2D itself left out) |
| BeatPlatformer  | Beat Experimental Platformer Engine, 2010 |
| Shmup | PhonoShmup tunnel toy, 2010, with MistaMerlin |
| VerletRope, Fast2DRipple | small effects |
| GoodOleGolf | WP7 side-on golf, 2011 |
| CarSim | DragSimFirstTest, 2009 |
| CarPhysicsFarseer | top-down car on Farseer 3.3 |
| Dan/PokaPlaya, Dan/Snake, Dan/DansCardGames | yes, in "Dan's early member berries" | Dan's projects, 2009-10 | Claude decided to turn the PokaPlaya from text based to gui :)

MIT license
