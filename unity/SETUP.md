# Opening the world in Unity

**State: never opened in Unity by the session that wrote it.** What was checked without Unity:

- all scripts in `Assets/HouseBuilder/Core` and `Scripts` compile with the UdonSharp compiler of Worlds SDK 3.10.7, and every call they make is exposed to Udon;
- everything in `Core` was run on the SDK's own Udon VM and gives the same results as plain C#;
- `Editor/HouseBuilderScene.cs` type-checks against the SDK's editor sources and UnityEditor 2021.1 (the nearest public assemblies).

Not checked: the look of the scene, shaders, materials, menu layout, pickup orientation, frame rate, anything with two players.

## With Creator Companion
1. Install the Creator Companion from <https://vrchat.com/download/vcc> and let it install Unity **2022.3.22f1**. For Quest builds add **Android Build Support** (with SDK, NDK and OpenJDK) in Unity Hub.
2. In the Creator Companion choose **Projects**, then **Add Existing Project**, and pick this `unity` folder.
3. Open **Manage Project**. *VRChat SDK - Base* and *VRChat SDK - Worlds* should show 3.10.7. If they show as missing, press **Resolve** (or run `vpm resolve project <path to unity>`).
4. Press **Open Project**. The first import takes a while. If Unity asks to import TextMeshPro essentials, accept.

Already have a working world project? Copy or junction `Assets/HouseBuilder` into its `Assets` folder and carry on below.

## In Unity
1. Menu **House Builder > 1  Make UdonSharp program assets**. Wait until the spinner stops and the console shows no errors.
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
- **The tool points the wrong way in the hand.** Rotate the child `Hold` of `Builder`; it is the pickup's `ExactGun`.
- **Buttons do nothing.** The buttons call `SendCustomEvent` on the UdonBehaviours made in step 2. Run step 2 again after changing a script's name.
- **Pink materials.** The two shaders in `Assets/HouseBuilder/Shaders` did not compile; the console says why.
- **Slow on Quest.** Lower `BUDGET` in `HBView` and `HBFlowView`: they do that many seconds of work a frame.

After fixing something in `Core`, run `checks/all.sh` on a machine with the .NET SDK: the same files feed the command line tool and the browser preview.
