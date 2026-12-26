# House builder

Design a house in the browser, see how it works, then walk through it in VRChat.

![The designer: the plan on the left, the same house in 3D on the right](docs/screenshots/designer.png)

**[Open the designer](https://dudebot.github.io/vr-house-builder/)**. Nothing to install and nothing is uploaded: your houses stay in your browser. It also works offline: open `web/index.html`.

- **Draw** rooms, walls, doors, windows and stairs. Click anything to choose what to do with it; drag it to move it.
- **Furnish** with 50 kinds of things in about 160 looks and their usual sizes.
- **Wire it.** One press places outlets, switches, lights and the panel and joins them with little cable. You get a panel schedule and a material list. Pipes work the same way.
- **Air and heat** shows draughts, cold rooms and where air comes in and leaves, for a winter day, wind or a summer night.
- **Feng shui** shows where qi comes in, gathers and leaves, across all floors.
- **Copy for VRChat** turns a whole house into a code of a few hundred characters. Paste it in the world, change things there, and bring the code back.

> The wiring, pipes, framing and air model are sketches to learn from, not a design to build from. Feng shui is shown as a tradition, not as science.

## In VRChat

`./world.sh` builds the world from a fresh clone; [unity/SETUP.md](unity/SETUP.md) says what it needs. `web/preview.html` rehearses its controls in the browser.

![The world: a click on a wall offers what to do with it](docs/screenshots/wall-menu.jpg)

## The command line

Needs the .NET 8 SDK, for example in `~/.dotnet`.

```
./hb sample two-storey house.json     a sample to start from
./hb info house.json                  sizes, bytes, advice
./hb feng house.json                  what feng shui says about it
./hb export house.json DIR            plan, panels, BTLx, cut lists
./hb unpack output_log.txt house.json get a house out of the VRChat log
```

## How it fits together

| Folder | What |
|---|---|
| `unity/Assets/HouseBuilder/Core` | **all the rules**, in C# that UdonSharp accepts: layout, edits, undo, sync, flow, framing |
| `unity/Assets/HouseBuilder/Scripts` | the world: shared house, drawing, flow on the floor, hand tool |
| `src/hb` | command line, JSON and exports |
| `web/editor` | the designer; built into `web/index.html` |
| `web/src` | the rehearsal of the VRChat controls; built into `web/preview.html`. `kernel.js` is generated from `Core` by `tools/kernel2js` |
| `tools/udoncheck` | the SDK's UdonSharp compiler and Udon VM, hosted outside Unity |
| `tools/netsim` | the real sync script on a pretend network |
| `world.sh` | the Unity side: set up, build, play, upload |
| `starter` | a kit that starts another VRChat world |
| `checks` | `checks/all.sh` runs everything |

After changing `Core`, run `checks/all.sh`: it rebuilds the browser page and proves the three copies still agree.

More: [the designer](docs/EDITOR.md), [the house code](docs/CODE.md), [wiring and pipes](docs/SERVICES.md), [air and heat](docs/DRAFTS.md), [what VRChat allows](docs/FEASIBILITY.md), [feng shui: rules, sources and the flow picture](docs/FLOW.md), [export](docs/EXPORT.md), [measurements](docs/MEASURED.md), [decisions and open ends](docs/DECISIONS.md).
