# House builder: rules for agents

A house designer in the browser (`web/index.html`, `docs/EDITOR.md`) and a VRChat world to walk the house and change it. They exchange houses as a short code (`docs/CODE.md`). `README.md` says how the parts fit, `docs/UX.md` is the spec of the controls, `docs/DECISIONS.md` has the choices and known gaps, `starter/AGENTS.md` the general UdonSharp and VRChat traps.

- **This clone is the whole project.** `unity/` is the Unity project; the scene, program assets and SDK in it are made by `./world.sh` and stay out of git. Change the scene in `HouseBuilderScene.cs`, never in the `.unity` file.
- **Unity work goes through `./world.sh`** (Git Bash, Unity closed): `setup`, `build`, `test PART [desktop|vr]`, `quest`, `upload`, `open`; with no word it does all but upload. Done means `ALL PASS`. Pictures of a test are in `unity/Logs/shots-*`: look at them.
- **After changing `Core`** also run `checks/all.sh`.
- **Judge by a player's presses, not by code.** A drag is never lost; a press never does nothing silently. Trigger and grip alone must be enough.
- **A pass with perfect aim proves little.** Run `test novice` too: beginners with an unsteady hand. ClientSim is not VRChat.
- **Two agents need two clones,** each with its own `unity/`. One Unity per project.
- **GitHub is source only.** Check the size of a push.
- **Upload only when the owner asks.** It updates the one world in `unity/Upload/world-id.txt` (kept out of git: never commit it) and never makes it public. No menu buttons for things that should just happen.

## Test parts (`HBTest.cs`)
`owner` first use · `new` someone who read nothing · `change` the first tool, moving without making · `menu` the menu at a wall or piece · `walk` the example house from `docs/WALKTHROUGH.md`, `-sets` with room sets · `novice` (`-rounds 4 -seed 1`) · `modes`, `typing`, `tough`, `rough`, `drags`, `stairs`, `random`, `waiting`, `review`, `start`, `started`, `lock`, `services`, `small`, `others` · `short` (VR only) · `speed`. Several players: `checks/sync.sh`.
