# Decisions and open ends

## 2026-12-22, first version

**Decided on the owner's behalf**

- **One kernel, three hosts.** The rules are written once in C# and used by the world, the command line and the browser. The price is a plain style: arrays and numbers instead of classes.
- **Whole millimetres everywhere.** US lumber sizes are rounded to the mm. Drawings show feet and inches with mm in brackets.
- **The longest-present player is the referee.** Only they can replace the whole house; others need their *Allow*. Otherwise one visitor could wipe an evening's work.
- **Saving is a button press.** Every save resends all of a player's saved data, so there is no autosave.
- **Hex grid means walls in six directions.** Stairs' floor holes stay square to the plan.
- **Doors count as open for the flow, shut for the commanding position.**
- **BTLx 2.3.1 and DXF**, for the reasons in [EXPORT.md](EXPORT.md).
- **The repo uses `main`** because it already existed that way.

**Open, with enough to pick up later**

| What | Why it is open | Where to start |
|---|---|---|
| Quest headset: comfort, frame rate, how the tool sits in the hand | needs a headset | [unity/SETUP.md](../unity/SETUP.md), then `BUDGET` in `HBView` and `HBFlowView` |
| Two real clients | needs two VRChat clients; only simulated | Build & Test with two clients, `tools/netsim` for the expected behaviour |
| Copying the code out of the text field inside VRChat | the docs do not say it works | *Show code* on a PC; *Write to log* is the fallback |
| Way out for Quest players without a PC | needs a QR code drawn in Udon | text from `HBPack.ToText`; several codes a house |
| BotBuilt | nobody there has been asked what they take | send `plan.pdf` and `panels.pdf` of the sample |
| A timber machine | no machine software has opened the BTLx | any free BTLx viewer; the part axes are described at `Btlx()` in `src/hb/Export.cs` |
| Floors, roofs, sheathing, engineering | outside this version | `HBFrame.cs` frames walls only |
| Sloped or curved floors, walls of varying height | the layout has no fields for them | `HBSchema.cs` |

**Known gaps of the second round of controls**

- By hand the example house takes 90 presses on desktop and 85 in VR, wiring and pipes included; the target was 60. Room sets reach 57.
- Not tried: the real VRChat client, a headset, speed on a Quest, two real players.
- Moving a wall by its lowest 30 cm draws instead of moving; the text does not say so yet.
- If the referee leaves while wiring is drawn, half of it can stay. Pressing the item again completes it.
- The ghost of a new door is pale against a light wall.
- Focus lost is only noticed while the mouse button was down.
