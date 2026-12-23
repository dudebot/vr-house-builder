# VR house builder

Lay out a whole house by hand in VRChat, watch the feng shui flow change as you move walls, look through the walls at studs, wiring and pipes, and export drawings a panel framer can start from.

![The example house, built from an empty plot in 86 presses: the player on the left, the upper floor on the right](docs/screenshots/house-built.jpg)

**Try it now:** open `web/preview.html` in a browser. No server, no headset. It loads the same files and runs the same code as the world.

**In VRChat:** `./world.sh` builds everything from a fresh clone; [unity/SETUP.md](unity/SETUP.md) says what it needs.

> Feng shui is shown as a tradition, not as science or airflow engineering. The framing is not engineered and not for construction without review.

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
| `web` | the browser preview. `kernel.js` is generated from `Core` by `tools/kernel2js` |
| `tools/udoncheck` | the SDK's UdonSharp compiler and Udon VM, hosted outside Unity |
| `tools/netsim` | the real sync script on a pretend network |
| `world.sh` | the Unity side: set up, build, play, upload |
| `starter` | a kit that starts another VRChat world |
| `checks` | `checks/all.sh` runs everything |

After changing `Core`, run `checks/all.sh`: it rebuilds the browser page and proves the three copies still agree.

More: [what VRChat allows](docs/FEASIBILITY.md), [feng shui: rules, sources and the flow picture](docs/FLOW.md), [export](docs/EXPORT.md), [measurements](docs/MEASURED.md), [decisions and open ends](docs/DECISIONS.md).
