# What the real VRChat client does with input

Researched 22 December 2026 against SDK 3.10.7 and client notes up to 2026.4.2. **Nothing here was tested by us in the real client.** Each answer says what kind it is:

- **documented**: VRChat's own docs, release notes or staff posts
- **SDK**: read in `Worlds/Packages`. ClientSim is only an imitation of the client, so "ClientSim" answers are weaker
- **reported**: players and creators, or published world code we read without seeing it run
- **unknown**: no source found; the design has to work either way

## Short version

| Question | Answer | Design |
|---|---|---|
| Pickup or empty hands | Empty hands work through `InputUse` and tracking data | No pickup |
| Scroll wheel | Readable, but outward scrolling can enter third person, probably with an item held too | An extra; the list wraps, inward is next |
| Third person off | A world setting exists and works; tag name known only unofficially | Owner's decision; build as if it stays on |
| Keys | 1-9, Q, E, X, Backspace are on no list of taken keys | Use them; sleep during chat and menus |
| Canvas while holding a pickup | Unknown | No control depends on VRChat's UI clicks |
| Right stick | Turning cannot be blocked cleanly | Up/down only, as an extra |
| Bar near the player | A report says head data is a frame late in VR | A bar that stands still and re-centres |

## 1. Pressing: InputUse

- `InputUse` is left click on desktop and trigger on controllers, with true on press and false on release. [Documented](https://creators.vrchat.com/worlds/udon/input-events/).
- It does not depend on what the player points at. [Reported, tutorial](https://uhiyama-lab.com/en/notes/vrchat/udonsharp-user-interaction/).
- Empty hands: a published building tool, [iffn's mesh designer](https://github.com/iffn/iffnsMeshDesignerForVRChat/blob/HEAD/Scripts/MeshEditing/Controllers/ToolController.cs), drives its tools from `InputUse` and `InputGrab` with head and hand tracking data. Reported (code).
- Over a UI canvas: the same code has a branch that throws `InputUse` away when over its UI. That suggests the event still fires there. Inferred, not proven.
- With an item held: ClientSim sends both `InputUse` and `OnPickupUseDown`. SDK (ClientSim). Real client: unknown. Never act on both.
- **It can arrive twice per click on desktop**, same hand, same frame, for press and release. [Reported, confirmed by staff, status "in progress"](https://feedback.vrchat.com/udon/p/1275-inputuse-is-called-twice-per-mouse-click). [2026.2.3](https://docs.vrchat.com/docs/vrchat-202623) lists a fix for `InputUse` firing several times. Keep a guard: ignore a repeat of the same hand and value in the same frame.
- A click still grabs a pickup or presses an Interact under the pointer. Keep both out of the building area.

**In VR with empty hands**
- Trigger and grip have no other world action we found, apart from Interact, pickups and UI under the pointer. Absence of evidence only.
- Grip is `InputGrab`. Take its release from `InputGrab(false)`: `InputDrop` is [reported never to fire on Quest Touch and Index](https://feedback.vrchat.com/udon/p/inputdrop-doesnt-fire-for-index-or-quest-controllers).
- Vive wands: [`InputGrab` comes from the trigger](https://feedback.vrchat.com/bug-reports/p/inputgrab-fires-on-trigger-on-vive-wands), so grip must never be the only way.
- On desktop left click is both `InputUse` and `InputGrab` (documented). Ignore `InputGrab` there.

**The direction of the hand ray**
- Hand tracking data does not point along the controller. Turn it about its own Y axis: `rotation * Quaternion.Euler(0, 40, 0) * Vector3.forward`. Reported (code), not documented.
- Same value and sign for **both hands** in [BobyStar's Dual Laser](https://github.com/Mystic-Forge/Tumble/blob/HEAD/Assets/BobyStar/Dual%20Laser/Program/DualLaser.cs), [Varneon's Udonity](https://github.com/Varneon/VUdon-Udonity/blob/HEAD/Packages/com.varneon.vudon.udonity/Runtime/Udon%20Programs/Internal/Pointer.cs) and [YamaPlayer](https://github.com/CodebugCommunity/Ellie_MiniLounge-Unity/blob/HEAD/Assets/YamaPlayer1.5.8/Runtime/Internal/InputController.cs). **Quest builds: 45.** Dual Laser uses 45 there and 40 on PC, and says its numbers were measured on PCVR and Quest 2; Udonity declares the same pair but aims with 40 on both.
- Against it: [one library](https://github.com/xuan25/Xuan25-VRC-Common-Utilities/blob/HEAD/RayCastUtilities/Runtime/RayCastCollider.cs) mirrors the left hand (-40), and [SaccFlight's laser](https://github.com/Sacchan-VRC/SaccFlightAndVehicles/blob/HEAD/Scripts/DFUNC/DFUNC_Laser.cs) uses 60 for both. ClientSim has no VR hand ray to compare with.
- None of them says it matches VRChat's own laser exactly. Keep left and right as two fields, both starting at 40 on PC and 45 on Quest.

**Free cursor and text fields on desktop**
- Tab held: whether `InputUse` still fires is unknown. Tab frees the cursor so the player can click VRChat's HUD, so ignore presses while Tab is down.
- One of our text fields in use: VRChat opens its own text popup for input fields, and input events stop while a text input popup is open (documented). Not tested; ignore presses while a field is focused.

**How far a desktop player can look up and down**
- Real client: **unknown**. Two searches found no figure in VRChat's docs, wiki or feedback board. ClientSim stops at 70 degrees down and 80 up (SDK, `ClientSimDesktopTrackingRotator.cs`), which may or may not copy the client.
- **Works either way:** no step needs aiming steeper than 65 degrees down. From an eye 6 m above the floor that leaves out a circle of about 2.8 m radius below the player, so they must be able to step back.

## 2. Scroll wheel

- `Input.GetAxis("Mouse ScrollWheel")` is available to Udon. `Input.mouseScrollDelta` and `Input.mousePosition` are not in the node list. SDK.
- Many published worlds read it: [a hotbar](https://github.com/ErbulanUNYcode/VRC-craft/blob/HEAD/Assets/UdonSharp/Item/Inventory.cs), [desktop controls by head ray and wheel](https://github.com/vrcau/desktop-interaction/blob/HEAD/Packages/org.vrcau.desktop-interaction/Runtime/Scripts/DesktopInteractionPlayerController.cs). Reported (code).
- With an item held: [QvPen](https://github.com/ureishi/QvPen/blob/HEAD/Assets/QvPen/Runtime/UdonScript/QvPen_Pen.cs) reads it while the pen is held, though only with a key or button down. [Centurion's gun controller](https://github.com/Centurion-Creative-Connect/System/blob/HEAD/Packages/org.centurioncc.system/Runtime/Gun/GunController.cs) reads it too. Reported (code).
- **The client uses it as well.** Scrolling out enters third person, then sets the distance; scrolling in returns. [Documented](https://ask.vrchat.com/t/developer-update-november-20-2025/47185). [Free for everyone since 2026.2.3](https://docs.vrchat.com/docs/vrchat-202623). It is [said to take two notches within a second](https://ask.vrchat.com/t/developer-update-november-20-2025/47185?page=2) (reported).
- Held items: while the player's third person setting is on, moving an item needs [Alt + wheel](https://docs.vrchat.com/docs/copy-of-vrchat-202611) (documented). So a held item does not keep the wheel clean. The [keyboard page](https://docs.vrchat.com/docs/keyboard-and-mouse) still lists plain wheel.
- `allowManipulationWhenEquipped = false`: the docs mention only [rotation](https://creators.vrchat.com/worlds/components/vrc_pickup). ClientSim also stops the wheel push. Real client: unknown.

**Works either way:** the wheel is never the only way; the list wraps so inward scrolling alone reaches everything.

## 3. Third person

- **Turning it off for a world works.** A creator did it "from my world's settings" because the world uses the wheel; the client then says it is not allowed in this world. [Reported, 3 Feb 2026](https://feedback.vrchat.com/third-person-view/p/third-person-view-is-not-allowed-in-this-world-notification-spam). VRChat had [promised a world tag](https://ask.vrchat.com/t/developer-update-november-20-2025/47185) (documented).
- **Tag:** `feature_third_person_view_disabled`, from the [community API docs](https://github.com/vrchatapi/vrchat.community/blob/HEAD/content/docs/(guides)/tags/world.mdx) and [VRCX's tag editor](https://github.com/vrcx-team/VRCX/blob/HEAD/src/components/dialogs/WorldDialog/SetWorldTagsDialog.vue). Unofficial. That it is what the creator above used is our inference. Not found in SDK 3.10.7.
- **Side effect:** the notice repeats about every 5 seconds while scrolling (same report). Whether inward scrolling causes it is unknown.
- **Udon cannot lock it:** only a [request](https://feedback.vrchat.com/third-person-view/p/udon-control-of-third-person-camera-settings) was found.
- **Detecting it:** head tracking stays at the first-person place on purpose, `VRCCameraSettings.ScreenCamera` gives the real camera, and HUDs hung on the head may break ([staff](https://ask.vrchat.com/t/developer-update-november-20-2025/47185)). `ScreenCamera.Position` and `.Rotation` are readable from Udon, not writable (SDK). Camera well away from the head means third person.
- On desktop, aim and place the bar from `ScreenCamera`.

## 4. Keys and mouse buttons

`Input.GetKey/Down/Up`, `GetMouseButton/Down/Up`, `GetAxis` and `inputString` are available. SDK.

| Keys | State |
|---|---|
| W A S D, Space, Shift, C, Z | taken: movement ([docs](https://docs.vrchat.com/docs/keyboard-and-mouse)) |
| R, Esc, Y, V, End | taken: action menu, menu, chat, microphone, AFK |
| Tab | taken: frees the cursor ([2026.3.3](https://docs.vrchat.com/docs/vrchat-202633)) |
| F5, F12, Shift + F1-F8 and F11, `<` `>`, Ctrl + N / H / backtick | taken |
| I J K L U O, right click + F | only with an item held |
| 1-9, Q, E, X, B, G, T, Backspace, Delete, PageUp, PageDown | on no list found; not proof they are free |

- Read by published worlds: 1-9 (VRC-craft, mesh designer), B and F (Centurion), Backspace (QvPen).
- Shift works as a modifier but also sprints.
- **Right mouse:** drops a held item, and holding it "shows interaction mouse" (documented). Effect on us with empty hands: unknown. Cancel needs a key too.
- **Middle mouse:** avoid. It rotates held items, and [2026.4.2](https://docs.vrchat.com/docs/vrchat-202642) is rolling out arm control on it.

## 5. Chat and menus

- Udon input events stop while the main menu, the quick menu (desktop and mobile only) or a text input popup is open. Opening one sends the release of whatever is held. [Documented](https://creators.vrchat.com/worlds/udon/input-events/).
- So `InputMove*`, `InputJump` and `InputUse` should stop during chat, also for typed w, a, s, d and space. A [2024 report](https://feedback.vrchat.com/bug-reports/p/chatbox-blocks-keyboard-inputs-to-world) agrees that chat blocks movement. That the chat box refreshed in 2026.3.3 still counts as a "text input popup" is an assumption.
- Raw `Input.GetKeyDown` conflicts: [some reports](https://feedback.vrchat.com/bug-reports/p/keyboard-inputs-while-in-menu) say typing in chat triggers world keys, the 2024 report says chat blocks them. Assume it leaks. The same page says `InputLookVertical` still passes with menus open.
- **In VR the events keep firing with the quick menu open.** [Reported](https://feedback.vrchat.com/feature-requests/p/udon-function-or-value-to-test-detect-when-vrchat-menus-are-open). There is no official menu-open flag.
- They also [fire while flying the drone](https://feedback.vrchat.com/udon/p/udon-receives-input-events-whilst-using-drone-camera) (reported).
- **Chat may open without Y:** the gamepad's D-pad left opens it ([2026.3.3 beta](https://docs.vrchat.com/docs/vrchat-202633-open-beta)), and 2026.3.3 added clickable HUD buttons for "common actions". Whether chat is one of them is not stated.

**Rule for our keys**
1. Sleep on Y, Esc or Tab (Tab because the HUD buttons are clicked with it), and when one of our own text fields is in use.
2. Also sleep when W, A, S or D goes down and no `InputMove*` event follows within a few frames: the client is keeping the input for itself. This covers chat opened any other way, once such a letter is typed.
3. Wake only on `InputUse(true)`, `InputJump(true)` or an `InputMove*` value away from zero. Never on a release or a zero, because opening a menu sends those. Never on `InputLook*`.
4. Delete and undo stay undoable.

## 6. Canvas clicks (the old menu board)

- Setup rules: `VRCUiShape`, a layer other than UI, a collider of the right size with nothing in front, navigation None ([documented](https://creators.vrchat.com/worlds/components/vrc_uishape)), and an EventSystem. `Menu()` and the scene code do all of this. No setup fault was found by reading.
- Clicking a canvas while holding a pickup, desktop or VR, either hand: **unknown**.
- Suspects: the held tool's own collider, on layer Pickup, in the pointer's way ([most layers block it](https://creators.vrchat.com/worlds/layers)); our code sending the same press to the tool; and a [tracked client bug](https://feedback.vrchat.com/bug-reports/p/1664) where canvas buttons in some worlds ignore desktop clicks at some window sizes.
- **Works either way:** our own ray against our own colliders.

## 7. Pickups, if one ever returns

- Desktop: right click drops; hold it to throw (documented).
- Auto Hold: first grab attaches, a second grab or a drop action releases ([documented](https://creators.vrchat.com/worlds/components/vrc_pickup)). So a second grip press in VR does drop it.
- Udon cannot put a pickup in the hand: [requested since 2020, "interested"](https://feedback.vrchat.com/udon/p/add-a-vrc-pickuppickup-function).
- `ExactGun`: +X points forward and +Z up when held (documented). Our `Hold` transform matches that on paper.

## 8. VR sticks, turning, haptics

- `InputLookVertical` is the right stick up/down in VR, `InputLookHorizontal` the turn axis. They fire on every change, so use a dead zone and a re-arm. Documented.
- What the client does by itself with right stick up/down, and under holoport movement: **unknown**. Touch jumps with A, not the stick ([wiki](https://wiki.vrchat.com/wiki/Controls)).
- `Immobilize(true)` stops walking ([documented](https://creators.vrchat.com/worlds/udon/players/player-forces)); its effect on turning is not stated. Speed settings do not stop turning, and an immobilising station does but [froze the avatar](https://feedback.vrchat.com/udon/p/option-to-disable-joystick-movement-in-align-room-with-spawn-point-world) (reported). Do not fight turning: use up/down only, require it to be clearly larger than sideways, and leave the player free to move.
- Haptics: `LocalPlayer.PlayHapticEventInHand(hand, duration, amplitude, frequency)` needs no pickup (SDK). For pickups the docs say haptics do nothing outside VR.

## 9. A bar near the player

- Read tracking data in `PostLateUpdate`, after IK: [documented](https://creators.vrchat.com/worlds/udon/event-execution-order).
- In VR, head data there is [reported at least a frame late, with HUD jitter](https://feedback.vrchat.com/open-beta/p/1342-gettrackingdata-returns-not-actual-head-rotationposition): 2023, still present in April 2024, "tracked", not on desktop. Whether it is fixed now: unknown. 2026.2.3 lists less jitter for objects moved by Udon.
- Use tracking data, not bones: a missing bone returns zero, and bones differ between avatars ([documented](https://creators.vrchat.com/worlds/udon/players/player-positions)).
- **Works either way:** in VR the bar stands still in the world and glides to a new place only after the player turns or walks away. On desktop it follows `ScreenCamera` in `PostLateUpdate`.
- Text: Microsoft's guidance is about [0.35-0.4 degrees](https://learn.microsoft.com/en-us/windows/mixed-reality/text-in-unity) of letter height at least, which is 6-7 mm at 1 m. Aim for double. Use TextMeshPro ([VRChat's advice](https://creators.vrchat.com/worlds/components/textmeshpro/)).
- Stereo: hand-written shaders need the instancing and stereo macros or they draw in one eye ([Unity](https://docs.unity3d.com/Manual/SinglePassInstancing.html)). `HBOverlay` and `HBSolid` have them; any new bar shader needs them too.

## 10. To settle in the real client

The world's log should answer these; each is one line in the log:
1. Wheel: value seen, direction, and whether the camera left the head afterwards.
2. `InputUse`: how often per click, with empty hands, over nothing, a wall and the bar.
3. Keys seen while chat is open, and whether any `InputMove*` came with them.
4. In VR: right stick up/down values, and whether the player moved or turned.
5. On desktop: the steepest view angle down and up that was seen.
6. In VR: whether the beam leaves the hand where the player expects, left and right.
