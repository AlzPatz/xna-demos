# xna-demos

The operator's small XNA 3.x/4.0 projects from 2009–12, ported to one Yak2D demo launcher, with audio through MiniAudioEx.

- `src/`: the launcher and one demo per project. Only the bits worth showing go in here.
- `legacy/<demo>/`: the original source of each project, kept so no work is lost. Swear and rude words are replaced with `****`, really bad sentences are deleted, and secrets are removed.
- `assets/<demo>/`: art and audio the ports load, in PNG/WAV, with a `MANIFEST.md` each.
- `docs/PLAYBOOK.md`: how a port is built here (packages, Yak2D skeleton, XNA mapping, audio, tests, gotchas). `docs/reference/` holds code to crib from (the Black Holes port, Box2D.NET usage).

## What's in it

| Demo | Launcher | From |
|---|---|---|
| GrappleGranny | yes | WP7 XNA 4.0 physics puzzler, 2011 |
| PhonoJack | yes | XNA 3.1 platformer on Ape2D, 2010 (Ape2D itself left out) |
| BeatPlatformer | yes | Beat Experimental Platformer Engine, 2010 |
| Shmup | yes | PhonoShmup tunnel toy, 2010, with MistaMerlin |
| VerletRope, Fast2DRipple | yes, as "Toys" | small effects |
| DemoDash | legacy only | DEMO Dash, 2010; kept in `legacy/DemoDash/`, not in the launcher |
| About | legacy only | the launcher's About page, dropped from the launcher |
| GoodOleGolf | yes | WP7 side-on golf, 2011 |
| CarSim | yes, as "Drag Sim" | DragSimFirstTest, 2009 |
| CarPhysicsFarseer | yes, as "Car Handling" | top-down car on Farseer 3.3 |
| CarPhysicsTest | legacy only | the car model's prototype; can't turn |
| TotrSkillTreeCreator | legacy only | WinForms editor with only placeholder data |
| Dan/PokaPlaya, Dan/Snake, Dan/DansCardGames | yes, in "Dan's early member berries" | Dan's projects, 2009-10 |
