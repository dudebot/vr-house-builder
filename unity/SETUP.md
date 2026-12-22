# Opening the world in Unity

**State: runs in Unity 2022.3.22f1 with SDK 3.10.7, in ClientSim on a PC.** `House Builder > 3  Play test` plays the world as a desktop player using only look, grip and trigger: picking up the tool, walls, doors, windows, furniture, floors, cables, outlets, moving, removing, undo, redo, flow, x-ray, levels, grid, saving and house codes. It saves screenshots in `Temp/HouseBuilderShots`, or where `-shots` says in batch mode.

Not checked: a headset, frame rate on a Quest, real players joining, anything with two clients. Newer than that play test, so not yet seen in Unity: the stair (tool *Floor, stair*, third type), *Allow a load*, and the change of referee.

## With Creator Companion
1. Install the Creator Companion from <https://vrchat.com/download/vcc> and let it install Unity **2022.3.22f1**. For Quest builds add **Android Build Support** (with SDK, NDK and OpenJDK) in Unity Hub.
2. In the Creator Companion choose **Projects**, then **Add Existing Project**, and pick this `unity` folder.
3. Open **Manage Project**. *VRChat SDK - Base* and *VRChat SDK - Worlds* should show 3.10.7. If they show as missing, press **Resolve** (or run `vpm resolve project <path to unity>`).
4. Press **Open Project**. The first import takes a while. If Unity asks to import TextMeshPro essentials, accept.

Already have a working world project? Copy or junction `Assets/HouseBuilder` into its `Assets` folder and carry on below.

## In Unity
1. Menu **House Builder > 1  Make UdonSharp program assets**. Wait until the spinner stops and the console shows no errors. It also imports the TextMeshPro essentials that the menu text needs. In batch mode import that package first with `-importPackage`, because Unity quits before the import finishes.
2. Menu **House Builder > 2  Build the scene**. It writes `Assets/HouseBuilder/HouseBuilder.unity` and `Assets/HouseBuilder/Generated`, and can be run again at any time.
3. Press **Play**. ClientSim starts with the sample house.
4. For Quest: **VRChat SDK > Show Control Panel > Builder**, switch the platform to Android, then **Build & Test**.

## First things to try
| Do | Expect |
|---|---|
| Press Play and wait two seconds | the two-storey sample house, colours on the ground floor, white dots moving away from the front door |
| Pick up the teal tool, point at the ground, trigger | with *Wall*: a marker, then a see-through wall that follows; the second trigger places it |
| Tool *Move wall*, hold the trigger on an inside wall and drag | wall and flow follow the hand |
| *X-ray wires, pipes* | walls turn to glass, wires and pipes show |
| Point the tool at the sky, trigger | the menu comes to you |
| *Write to log (PC)*, then `./hb unpack output_log.txt house.json` | the same house as JSON |
| Build & Test with two clients | both see each other's walls; a client that joins later gets the whole house |

## Likely trouble
- **The tool points the wrong way in the hand.** Rotate the child `Hold` of `Builder`; it is the pickup's `ExactGun`. A gun grip points along that object's X axis, with Z up.
- **Buttons do nothing.** The buttons call `SendCustomEvent` on the UdonBehaviours made in step 2. Run step 2 again after changing a script's name.
- **Pink materials.** The two shaders in `Assets/HouseBuilder/Shaders` did not compile; the console says why.
- **Slow on Quest.** Lower `BUDGET` in `HBView` and `HBFlowView`: they do that many seconds of work a frame.

After fixing something in `Core`, run `checks/all.sh` on a machine with the .NET SDK: the same files feed the command line tool and the browser preview.
