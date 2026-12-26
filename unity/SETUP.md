# Opening the world in Unity

**State: built and played in Unity 2022.3.22f1 with SDK 3.10.7, in ClientSim.** A scripted player (`Editor/HBTest.cs`), limited to inputs a player has, builds the whole example house from an empty plot by following [the walkthrough](../docs/WALKTHROUGH.md), on desktop and as a VR player, and the result matches the example.

Not checked: the real VRChat client, a headset, frame rate on a Quest, two real players.

## On a new Windows PC
1. Install the programs, then open a new terminal:
   ```powershell
   winget install -e --id Git.Git
   winget install -e --id Microsoft.DotNet.SDK.8
   winget install -e --id Unity.UnityHub
   dotnet tool install -g vrchat.vpm.cli
   ```
2. In Unity Hub sign in, activate the free Personal licence, and install **2022.3.22f1** with **Android Build Support** (SDK, NDK, OpenJDK). Not a newer one: VRChat will not load the result. The link `unityhub://2022.3.22f1/887be4894c44` opens it.
3. Clone this repository and, in Git Bash with Unity closed, run:
   ```bash
   ./world.sh
   ```
   It fetches the VRChat SDK, imports, compiles, writes the scene, plays a short test on desktop and as a VR player, and builds for Quest. The last line is `ALL PASS`. From PowerShell or a remote shell: `& "C:\Program Files\Git\bin\bash.exe" world.sh`

`./world.sh open` opens the project. The scene is `Assets/HouseBuilder/HouseBuilder.unity`; press **Play**.

**The NDK can fail to unpack** while the Hub shows it as installed. World builds do not need it. To repair it, unpack `%APPDATA%\UnityHub\downloads\android-ndk-r23b-windows.zip` and copy what is inside to `AndroidPlayer\NDK` as administrator.

## Uploading
`./world.sh upload` updates the world in `Upload/world-id.txt` for PC and Quest, and writes `Upload/log.txt`. It needs a desktop session, because the SDK uploads only from an open Unity window, and a VRChat sign-in in **VRChat SDK > Show Control Panel**. It never signs in and never makes the world public. An update keeps the name, description and picture that are already on VRChat; `Upload/world.json` is used for a new world.

## By hand
Creator Companion: **Add Existing Project**, pick this `unity` folder, **Resolve**, **Open Project**. Then the menu **House Builder**, steps 1 and 2.

## First things to try
Your hands stay empty; there is nothing to pick up. All controls: [docs/UX.md](../docs/UX.md).

| Do (desktop) | Expect |
|---|---|
| Press Play, close ClientSim's menu | the example house, a tool bar along the bottom |
| Scroll, or press `1` to `8` | the tool changes: Change, Build, Door, Window, Furniture, Stairs, Delete, House |
| *Build*, hold the left button on the ground and drag | a room; a straight drag makes one wall |
| Press `0` before anything is built | an empty plot |
| Click a wall, door or piece | a small menu at that spot: Door, Window, Delete, or Turn, Same again, Delete |
| *Change*, drag a wall | the wall moves, with everything attached to it |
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
