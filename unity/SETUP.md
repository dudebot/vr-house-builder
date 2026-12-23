# Opening the world in Unity

**State: built and played in Unity 2022.3.22f1 with SDK 3.10.7, in ClientSim.** A scripted player (`Editor/HBTest.cs`), limited to inputs a player has, builds the whole example house from an empty plot by following [the walkthrough](../docs/WALKTHROUGH.md), on desktop and as a VR player, and the result matches the example.

Not checked: the real VRChat client, a headset, frame rate on a Quest, two real players.

## With Creator Companion
1. Install the Creator Companion from <https://vrchat.com/download/vcc> and let it install Unity **2022.3.22f1**. For Quest builds add **Android Build Support** (with SDK, NDK and OpenJDK) in Unity Hub.
2. In the Creator Companion choose **Projects**, then **Add Existing Project**, and pick this `unity` folder.
3. Open **Manage Project**. *VRChat SDK - Base* and *VRChat SDK - Worlds* should show 3.10.7. If they show as missing, press **Resolve** (or run `vpm resolve project <path to unity>`).
4. Press **Open Project**. The first import takes a while. If Unity asks to import TextMeshPro essentials, accept.

Already have a working world project? Copy or junction `Assets/HouseBuilder` into its `Assets` folder and carry on below.

## In Unity
1. Menu **House Builder > 1  Make UdonSharp program assets**. Wait until the spinner stops and the console shows no errors. It also imports the TextMeshPro essentials that the menu text needs. In batch mode import that package first with `-importPackage`, because Unity quits before the import finishes.
2. Menu **House Builder > 2  Build the scene**. It writes `Assets/HouseBuilder/HouseBuilder.unity` and `Assets/HouseBuilder/Generated`, and can be run again at any time.
3. Press **Play**. ClientSim starts with the example house.
4. For Quest: **VRChat SDK > Show Control Panel > Builder**, switch the platform to Android, then **Build & Test**.

## First things to try
Your hands stay empty; there is nothing to pick up. All controls: [docs/UX.md](../docs/UX.md).

| Do (desktop) | Expect |
|---|---|
| Press Play, close ClientSim's menu | the example house, a tool bar along the bottom |
| Scroll, or press `1` to `7` | the tool changes: Build, Door, Window, Furniture, Stairs, Delete, House |
| *Build*, hold the left button on the ground and drag | a room; a straight drag makes one wall |
| Press `0` before anything is built | an empty plot |
| Click a wall, door or piece | a small menu at that spot: Door, Window, Delete, or Turn, Same again, Delete |
| *Build*, drag a wall | the wall moves, with everything attached to it |
| Look at a wall, door or piece and press `X` | it is gone; `U` brings it back |
| `Q` / `E` | another kind of the same tool |
| `F` | a view from above, and back |
| *House*, then *Wiring and pipes* | one press draws them, and the walls turn to outlines |
| Build & Test with two clients | both see each other's walls; a client that joins later gets the whole house |

In VR: point at the bar and pull the trigger to choose a tool. The bar then moves to the side of your other hand; a short grip brings it back.

## Likely trouble
- **The beam leaves the VR hand at the wrong angle.** *House > Beam angle* changes it.
- **Keys do nothing.** They sleep while VRChat's menu or chat may be open. Click or jump once.
- **Pink materials.** The shaders in `Assets/HouseBuilder/Shaders` did not compile; the console says why.
- **Slow on Quest.** Lower `BUDGET` in `HBView` and `HBFlowView`: they do that many seconds of work a frame.

After fixing something in `Core`, run `checks/all.sh` on a machine with the .NET SDK: the same files feed the command line tool and the browser preview.
