# How building works

The spec the code is written from. Numbers are plan millimetres unless marked. Where this file and the code disagree, this file wins or gets changed. The click-by-click proof is in [WALKTHROUGH.md](WALKTHROUGH.md).

**[client]** marks what is not proven in the real VRChat client; the fallback stands next to it.

## 1. The four rules a player learns

1. **Press says where. Drag says how far or which way. Release does it.**
2. **Press on something that is already there and drag: it moves.** Near its end: it stretches.
3. **Tap a thing that is there: its menu opens**, with *Move* and *Delete* in it, whatever tool is chosen.
4. **The wheel changes the tool.** The line under the crosshair says what a press will do. The first tool, *Change*, never makes anything by itself.

The web editor is the place to design a house; in VRChat one walks through it and changes things.

Everything below is these four rules in detail. When a case is not covered, do what follows from them.

## 2. The pointer

Empty hands. There is no tool to find or pick up; a player who joins can build. Everything still works while some other pickup is held.

| Part | Desktop | VR |
|---|---|---|
| beam | from the screen camera (`VRCCameraSettings.ScreenCamera`), through the middle of the picture | from the building hand's tracking data, turned down 40 degrees on PC, 45 on Quest builds; always drawn from the hand, so a wrong angle is seen |
| trigger down, up | `InputUse` | `InputUse` of the building hand |
| cancel, close the menu | right mouse, `U`, `Backspace` | `InputGrab` (grip) |
| next, previous tool | wheel in, out | right stick up, down; tiles |
| next, previous kind | `E`, `Q` | grip held + right stick up, down; tiles |
| commands | keys | tiles |

- Grip is read only in VR; its release is `InputGrab(false)`, never `InputDrop`.
- Only the pointer code knows this table. Range 25 m.
- `InputUse` can arrive twice: a repeat of the same hand and value in the same frame is dropped.
- Press and release in one frame is a tap: handle the press fully, then the release.
- VR: the hand that last pulled a trigger builds, the right one at first. The other hand's first pull only makes it the building hand, unless it hits the bar.
- Opening VRChat's menu arrives as a trigger release. If the left mouse is still down in `Input.GetMouseButton(0)` at that moment, treat it as cancel; otherwise as a release. **[client]** In VR, clicks in the quick menu may also build; undo is the way back.
- **Third person** is on when the screen camera stands over 0.5 m from the tracked head. Building works in it. The bar says once per visit: "F5 returns to first person".
- In VR the bar is there from the start with every tool on it; picking one, or *Start empty*, switches building on. *Top view* works before a tool is picked.
- **Put away** (`B`, tile) switches building off: no beam, no ghost, bar shrunk to one tile *Build*. The same key or tile brings it back with the same tool.
- Keep pickups and VRChat interactables out of the building area: the same click would work them.

The player builds on one level at a time, the *current floor*. It follows the feet: half a second at another floor's height makes that floor the current one. The keys, the tiles and the view from above override that until the feet change floor again. Levels below are shown but cannot be hit. Levels above it are never hit by the beam but can always be stood on, and are **hidden only while building**: they show when building is put away, and when the player stands outside the plot with no stroke or pin running.

## 3. Tools and kinds

A **tool** is what the wheel changes. A **kind** is the variant inside a tool.

| # | Tool | Kinds (first is the default) |
|---|---|---|
| 1 | Change | Change |
| 2 | Build | Room or wall · Slanted wall · Floor only · Hole in floor |
| 3 | Door | Door · Open doorway |
| 4 | Window | Window · High window (sill 1350, height 750) |
| 5 | Furniture | three rows, see below: **room lists**, **single pieces**, **sets** |
| 6 | Stairs | Stairs |
| 7 | Delete | Delete |
| 8 | House | Chi flow · Wiring and pipes · See inside walls · Studs · Copy floor up · Save · Load · Example house · Who builds · Remove this floor · Empty plot · Beam angle (VR only, last) |

- Start: *Change*. So it is after another house was loaded, by whomever; on an **empty plot** it is *Build*, first kind, because there is nothing to change. On desktop building is on; in VR it is off until the player pulls on a tool of the bar or on *Start empty*, because a trigger pull is also how avatars make a fist. Each tool remembers its kind.
- The wheel wraps, and **inward is next** (1 to 8, then 1), so turning it one way reaches every tool.
- **Furniture's three rows** all follow the same rooms: Bedroom · Bathroom · Kitchen · Living · Dining · Study · Utility. `E` and `Q` move inside the row and wrap there. `5` again goes to the next row (lists, pieces, sets, lists) and **stays at the same room**, so nothing is more than a few steps away. In VR the rows are three small tabs. The row used last is remembered. Single pieces, in this order:
  - Bedroom: bed, bunk bed, crib, nightstand, wardrobe, dresser, mirror
  - Bathroom: toilet, sink, shower, bath
  - Kitchen: stove, fridge, dishwasher, counter, island, wall cabinet, microwave, range hood, stool
  - Living: sofa, corner sofa, armchair, footstool, coffee table, tv, fireplace, lamp, plant, rug, ceiling fan, piano
  - Dining: table, chair, bench, console table
  - Study: desk, office chair, bookshelf
  - Utility: washer, dryer, water heater, furnace, heat pump, radiator, coat rack, workbench, car, treadmill, pool table
- **Same again** (`G`; tile *Same*, then a pull on the thing): takes tool, kind and size from what is outlined, and the **exact type**: a front door gives another front door, not whatever *Door* would pick there. The next press places another. The size lasts until the kind changes. A wall gives Build, a stair Stairs. It changes nothing in the house, so it is not an undo step. Nothing outlined: "Point at something first."
- **No Wall tool.** A room dragged with no width is a wall.
- **No inside/outside choice** for walls. The kernel decides (section 6).
- *House* items are pressed, not placed (section 9).
- Single cables and pipes are not in the bar. A routed outlet, switch or light can be moved and deleted like furniture. The beam goes through cables and pipes, except with *Delete*.

## 4. States

```
AWAY      building is off
IDLE      beam hits nothing usable; tag shows the tool's hint
HOVER     beam hits something; ghost or highlight shows what a press will do
PRESSED   trigger down, still a tap
DRAGGING  the aim has left the dead zone; ghost follows
PINNED    something waits for the next press, trigger up: a first corner, or a thing carried with *Move*; ghost follows
MENU      a tap menu stands open at a thing (next table)
```

| From | Event | To | Effect |
|---|---|---|---|
| AWAY | building on | IDLE | same tool as before |
| IDLE, HOVER | beam moves | HOVER or IDLE | recompute the target (section 5) |
| IDLE, HOVER | trigger down on a bar tile | same | the tile acts at once; the release is swallowed |
| HOVER | trigger down on a target | PRESSED | target, start point and tool are **frozen** |
| IDLE | trigger down | IDLE | message with the reason (section 11); never silent |
| PRESSED | in VR, with a thing that stretches (counter, wardrobe, table, bookshelf, opening): the press has rested 0.15 s and the end has then moved one step of 100 along the wall | DRAGGING | also under 2.5 degrees, so that a counter of 0.4 m can be drawn from above |
| PRESSED | aim turned over 1.5 degrees (VR 2.5), or the hand moved over 60 mm | DRAGGING | a press that never gets there is a tap, whatever the snapped point did |
| PRESSED | trigger up | HOVER, PINNED or MENU | the "tap" of section 6; on a thing this tool would only move, and with Change on the floor: the menu |
| DRAGGING | trigger up, ghost good | HOVER | submit one transaction |
| DRAGGING | trigger up, ghost bad | HOVER | nothing changes; message with the reason |
| DRAGGING | trigger up back at the start point | HOVER | nothing changes, no message |
| PINNED | trigger down more than 600 from the pinned corner and more than 3 degrees of the beam away from it | PRESSED | keeps the first corner; the second follows the beam and commits on release, even without movement |
| PINNED | trigger down closer than that | PRESSED | does not finish. Becomes a **drag**: a normal stroke from the pinned corner. Stays a **tap**: the corner stays pinned |
| PINNED, carrying | trigger down, up | HOVER | puts it down where the beam is; refused: the reason, and it is still carried |
| PRESSED, DRAGGING, PINNED | cancel (section 8) | HOVER | as before the press; a coming release is swallowed |
| PRESSED, DRAGGING | tool, kind, floor, undo, turn, delete, same-again, view input | same | **ignored**, but undo cancels |
| PINNED | the same inputs | HOVER | cancels the pin, then acts (undo only cancels) |
| any stroke | put away, respawn, house replaced, tracking lost > 1 s | AWAY / HOVER | cancel |
| any stroke | someone else changed the grabbed record | HOVER | cancel, "Someone else changed that." |
| IDLE, HOVER | trigger down while the VR bar glides, and the beam meets its old or its new place | same | nothing: the player may have meant a tile |

**A drag is never swallowed.** Whatever is waiting, a pinned corner, an open menu or a question on the bar, a press that becomes a drag is a normal stroke. Players who tapped once and then drag have understood the tool; they must not have to try a third time.

### The tap menu

A tap on a wall, opening, piece, stair or wiring device that is already there opens a menu of two to five tiles at the thing. With *Change* a tap on the floor opens one too.

**When.** With every tool but Delete, which deletes at once, and House. The one exception is a **wall**: with Door, Window, Furniture and Stairs a tap on a wall places what is chosen. After something was built the tag says "U takes it back. Click: menu. X: delete."

| Tapped | Tiles, left to right |
|---|---|
| wall | Door · Window · Move · Draw from here · Delete |
| door, piece | Move · Turn · Look · Same again · Delete |
| window, open doorway | Move · Look · Same again · Delete |
| stair | Move · Turn · Same again · Delete |
| outlet, switch, light, panel | Move · Delete |
| floor or ground (Change only) | Furniture here · Wall from here · Room here, and Delete where a floor piece has no walls on it |
| hole in the floor (Change only) | Delete |

- **Move**: the thing follows the beam with nothing held down. It goes where the player looks, like new furniture: to the foot of a wall or onto the floor. The next press puts it down. Right button, `U`, `B`, `Esc`, grip or another tool leave it where it was; `X` deletes it.
- **Look** steps to the next look in `HBCatalog`, one undo each, and the menu stays open. It shows only for things that have more than one.
- **Draw from here**, **Wall from here**, **Room here** pin the first corner at the tapped spot; the next press ends it. *Wall* stays straight, *Room* needs both directions, *Draw* does either. *Build* is chosen only while that lasts.
- **Furniture here** chooses *Furniture*.
- A press within 0.35 s after a tile is the second half of a double click and does nothing.

- **A door or window goes exactly where the wall was tapped.** The menu keeps the thing and the spot from the tap; *Door*, *Window*, *Turn*, *Same again* and *Delete* use these and never aim again. Before anything is sent it is checked that the thing still exists.
- **Tool and kind stay what they were.** Tap, tap is a door, and Build is still chosen. Only *Same again*, as `G` does, and *Furniture here* change the tool.
- One tile is one transaction and one undo.

| State | Event | To | Effect |
|---|---|---|---|
| PRESSED | trigger up as a tap on such a thing | MENU | the menu opens; its place and direction are frozen; no tile is under the beam |
| MENU | beam on a tile | MENU | preview: ghost of the door or window, while the wall keeps only a thin outline without tint so that the ghost stands out; outline of what would go |
| MENU | press on a tile, possible | HOVER | done, menu closes; the release is swallowed |
| MENU | press on a tile, not possible | MENU | nothing changes, the reason in line 2 |
| MENU | press beside the tiles | PRESSED | the menu closes. Stays a **tap**: nothing more, the release included. Becomes a **drag**: a normal stroke from the pressed spot, planned as if the menu had never been open |
| MENU | drag that starts on a tile and leaves it | MENU | nothing |
| MENU | right mouse, `U`, `Backspace`, grip | HOVER | closes, nothing else: the `U` is not an undo |
| MENU | wheel, number key, any other key or tile that changes tool, kind, floor or view | HOVER | closes, then does its own job |
| MENU | player 2 m away from where it was opened, or 10 s have passed | HOVER | closes |
| MENU | the thing is deleted by someone | HOVER | closes, "Someone else deleted that." |
| MENU | put away, respawn, house replaced, keys fall asleep | AWAY / HOVER | closes |

**Where it stands.** In the world, square to the player, with a thin line to the thing, drawn over everything.
- Desktop: as large as tiles of 315 x 260 mm at 3 m, with gaps of 52, and scaled with the distance. The row is centred 6 degrees above the crosshair; near the upper end of the view it stands below.
- VR: tiles 95 x 80 mm, gaps 12, 850 mm from the eyes in the direction of the thing. **[client]** Reach and comfort need a headset.

**What it is for.** Changing a house: one door in one wall is tap, tap instead of tool, press, tool. For a row of doors the Door tool is still quicker, one press each.

### During a stroke

During a stroke the beam **ignores every collider**: drawing, stairs and furniture follow the current floor's plane, openings follow their wall's face. Only the press looks at what is hit. This lets a player drag a room out through walls.

**A grabbed wall, piece or stair stays under the beam where it was grabbed**: it follows the beam on the level plane through the grabbed point, so it moves exactly as far as the aim does.

**Flat beams.** Standing in a room and looking level at a wall is what everybody does first. When the beam at the press is flatter than 20 degrees down, or points up, it is tilted once so that it meets the thing's **foot**, straight below the grabbed point, and keeps that tilt for the stroke; the thing then follows that spot on the floor. Looking up pushes it away, looking down pulls it near, from any height. The same for walls, pieces and stairs, on desktop and in VR.

When the beam leaves the plane (sky, or over 40 m) the stroke keeps its last good point.

## 5. What a press takes hold of

Order: the bar, then the tool's own job, then rule 2. **Floor** means the ray meets the current floor's plane first. **A wall is a wall from its foot to its top.** One exception, **in Build only**: near a joint with another wall (within 300 of a **joined** corner, but never more than a quarter of the wall; a free end still stretches) its top and its lowest 300 count as floor for a **drag**, because rooms mostly start in a corner and from above the corner is all wall. A tap there opens the menu.

| Pointing at | Floor or bare plot | Wall face or top | Door, window, doorway | Furniture | Stairs |
|---|---|---|---|---|---|
| **Change** | tap: menu; a drag makes nothing and says so | **move the wall** | slide it | move it | move it |
| **Build** | draw | **move the wall** | slide it | move it | move it |
| **Door** | "Point at a wall." | new door | slide it | move it | move it |
| **Window** | "Point at a wall." | new window | slide it | move it | move it |
| **Furniture: piece** | place | place at the wall's foot | slide it | move it | move it |
| **Furniture: set** | furnish this room | furnish the room on the side you see, main piece on this wall | slide it | move it | move it |
| **Stairs** | place | place along that wall | slide it | move it | move it |
| **Delete** | a hole, or a floor piece without walls on it; else "Nothing here to delete." | delete | delete | delete | delete |
| **House** (things are outlined as in Change, so `G` and `T` work; `X` does not) | press the item, wherever the beam points | same | same | same | same |

- An open doorway and a floor hole have no solid: found with `EmptyAt` where the beam crosses them. In Change and Build they are taken only within 250 of their edge; the middle lets the beam through.
- Rugs never block: with a rug under the beam, Furniture places on it; Build moves it.
- **Conflict: drag on a wall, move it or draw along it?** The wall moves, at whatever height it is taken. To draw, start on the floor up to 300 beside it, which snaps to the wall, or in a corner, or take *Draw from here* in its menu. The highlight tells before the press: wall outlined with a double arrow, or a corner dot on the floor. The tag tells before the release: "Move wall 0.4 m" or "New wall 3.0 m".
- **Conflict: furniture in front of a wall.** The nearest solid wins, always.
- **Conflict: tap, menu or place?** The tool's own job first. Only where a tap would do nothing does the menu open.
- Moving a wall while Door, Window or Furniture is chosen: go to Change (`1`). After a **drag** (not a tap) that began on a wall with one of these tools and was refused, line 2 says "To move the wall, choose Change."

## 6. What drag and release do

### Build: Room or wall
Points snap, first match wins: a wall end within 300; a wall line within 300 (T-joint, at the 500 grid along it); the 500 grid (hex: the hex grid). The grid stored with the house does not matter to the player and there is no control for it.

- Both sides non-zero: a **room**, floor and four walls at once, centre lines on the rectangle.
  - Where a side already has a wall, that wall stays with its doors; only missing parts are added. Never two walls on one line.
  - Floor is added only where there is none.
  - A rectangle that adds nothing: bad ghost, "That room is already there."
- One side zero: a **wall** along the other side, no floor.
- Tap: PINNED, and the tag says "Click the other corner, or drag." (VR: "Pull at the other corner, or drag."). The next press and release elsewhere finish it; a drag from the same corner draws as if there had been no tap. So click-click, drag, and a tap followed by a drag all work.
- A new floor leaves the hole over stairs that arrive there.
- After every wall or floor edit the kernel sets roles: floor on both sides = interior 115, else exterior 170. A wall that is partly both is split there.

### Build: other kinds
Slanted wall: start to end, any direction, to the 500 grid and wall ends. Floor only, Hole: corner to corner, same snapping.
On the hex grid *Room or wall* always draws a wall in one of the six directions; when a wall closes a loop, the floor is filled in.

### Moving a wall
- Moves square to its length in steps of 100, snapping to the line of a parallel wall within 150.
- Follows along: touching ends of other walls, floor edges, openings, and furniture whose back is within 100 of it.
- A neighbour never gets shorter than 100 or loses an opening: the wall stops at the last possible place and the tag says why.
- Pressed within 400 of a **free** end: that end stretches or shortens. The highlight shows one arrow there.
- Never past another wall: it stops at the last legal place. Released within 150 of a parallel wall the two become one, and the tag says so before: "Joins the other wall." A shove never deletes a room.
- Only the current floor changes.

### Doors and windows
- Tap: standard size centred on the press. Door 813, front and back door 915, window 1200 x 1200 with sill 900.
- Drag along the wall: from press to release, steps of 100. Doors 700 to 1000; **dragged past 1000 a door becomes an open doorway**, up to 3000. Windows 500 to 3000.
- Pushed to the nearest place that fits within 600; clear of wall ends by 115 and of other openings.
- *Door* picks its type: inside wall = door; outside wall = front door if the house has none, else back door. An outside wall on an upper floor is refused.
- Slide: press the middle and drag along; it may jump to any wall of this floor the beam meets. Within 200 of a side edge: that edge moves.
- The door's swing: into the room from a hall or outside, hinge at the end nearer a corner. `T` on a door steps through its swings.

### Furniture: piece
- The ghost turns its back to the nearest wall within 1200 of the beam and touches it. Farther off it takes the direction of the last piece placed, including one a wall turned; with nothing placed yet it faces the player.
- A **desk** keeps 900 between its back and the wall, for the chair. It faces into the room.
- Pieces step by 50 and close a gap of up to 100 to the piece beside them.
- When something is in the way it slides along the wall to the nearest free place within 600.
- Tap: placed as shown. Drag: **counter, wardrobe, table, bookshelf** stretch along the wall from the press point (limits in `HBProps`); **all others** turn to face the point dragged to, in steps of 90 (hex: 30).
- Moving follows the beam with the same wall rule. Stretching pieces: press within 200 of an end to stretch.
- The kind stays chosen after placing.

**Room lists** place single pieces, one per press, without choosing each. The ghost is the first entry of the list that the closed room under the beam still lacks; after a press the next one appears. A piece listed twice is wanted twice. Another room without a bed: the bed again.

First come the needed pieces, tag "Bed, 1 of 2"; with a length, that comes first: "Counter 0.4 m, 5 of 6". Then the usual extras, tag "Extra: nightstand". Stopping is just doing something else. After the last extra: "Nothing more on this list." Outside a closed room the list steps on after each press.

| List | Needed | Extras |
|---|---|---|
| Bedroom | bed, wardrobe | nightstand, nightstand, wardrobe, desk, dresser, mirror |
| Bathroom | toilet, sink, bath (shower when the bath does not fit) | plant |
| Kitchen | stove, sink, dishwasher, fridge, counter, table | counter, island |
| Living | sofa, tv, coffee table | armchair, bookshelf, armchair, bookshelf, lamp, plant, rug, fireplace |
| Dining | table | counter, plant |
| Study | desk, bookshelf | office chair, sofa |
| Utility | washer, dryer, water heater | counter, furnace |

The *island* is the third counter of a kitchen. It stands free, so like every free piece it keeps the last direction.

### Furniture: set (an extra, not needed for the budget)
One press fills the closed room under the beam (the largest rectangle of walls around the point) with separate, ordinary pieces.
- The main piece goes to the wall nearest the beam, so moving or dragging the beam changes the ghost.
- Keeps clear: door swings and 800 in front of doors, a 600 walkway, stairs. Nothing over 1200 high in front of a window. What stands there stays, so Living and Dining can share a room.
- Pieces that do not fit are left out, last first. Main piece does not fit: bad ghost, "Too small for a bedroom."
- One transaction, one undo.

A set places the **needed** pieces of the room list that the room still lacks. The list then goes on with the extras.

### Stairs
Press = foot of the stairs, drag = the way they climb (steps of 90). Tap: along the nearest wall, climbing towards the side with room. Cuts the hole in the floor above when there is one. Not enough room: bad ghost.

### Delete
- Tap: deletes what is outlined, with what hangs on it; the tag counts it: "Delete wall and 2 windows".
- Drag, for openings, furniture and stairs: everything **of the same type** the beam crosses is outlined too and goes on release, as one undo. The tag counts before release: "Delete 4 windows". Never another type, never another level. Here the beam does see colliders during the stroke.
- **Walls go one per press.** Turning the head with the button down would take several, an outer one among them. For a whole storey there is *Remove this floor*.
- **`X`** (desktop) deletes without changing the tool. With every tool but House it takes the opening, piece, stair or **wall** under the crosshair, with what hangs on it. A floor or a hole only with Build or Delete.
  - The nearest thing wins: on a door the door, beside it the wall. It is what the beam really hits; that a wall's corner counts as floor in Build is only for drawing.
  - What `X` would take is **always outlined before the press**. Where a ghost shows too (a new door on a wall, a new piece), that outline is thin, so the ghost stays the main thing. It also stays right after something was built.
  - With House it does nothing and says so. Every refusal says why and writes an `HB no:` line. One `U` brings back everything it took.
  - In VR the Delete tool or the tap menu does this.
- Deleting a wall leaves the floor.

## 7. Input map

### Desktop
| Input | Does |
|---|---|
| left mouse | press, drag, release |
| wheel in (away from you) | next tool, from 8 on to 1 |
| wheel out | previous tool. May also move VRChat's camera to third person, so nothing ever needs it |
| `1` to `8` | tool directly. The number of the chosen tool again: back to its first kind, so `2` always means rooms and walls; in Furniture: next row |
| `Shift` + `1` to `8` | next kind of that tool, wrapping; chooses the tool first if it is not chosen. The way to every kind without a letter key or the wheel |
| `E`, `Q` | next, previous kind; held down it repeats after 0.35 s, every 0.12 s. Wraps. `Shift` + wheel does the same where it works |
| `T` | turn the ghost, or the piece or door pointed at |
| `X` | delete the thing under the crosshair, whatever tool is chosen, except House (section 6, Delete) |
| `G` | same again: tool, exact type and size of what is outlined |
| `U` or `Backspace` | undo; during a stroke or pin: cancel it; with a menu open: close it |
| `Shift` + `U` | redo |
| right mouse | cancel the stroke or pin, close the menu |
| `0` | *Start empty*, while its tile shows (section 9) |
| `F` | view from above and back |
| `PageUp`, `PageDown` | floor up, down; on the top floor `PageUp` says "No floor above. Again: copy this one up." and a second press, 0.7 s to 4 s later, copies |
| `B` | put away, build |
| `K`, `N` | allow, refuse, while someone asks to replace the house |

`R`, `Y`, `V`, `C`, `Z`, Space, Tab, Esc, `F5`, `F12`, comma and period belong to VRChat. **[client]** The others are not on its lists, which is no proof. The bar prints every key, so a changed key needs no other change. Several notches in a row count as one run: read `GetAxis("Mouse ScrollWheel")` once per frame, add up to 0.1 a step, at most one step per 60 ms.

**Keys asleep.** Raw keys may reach the world while the player types in chat, so an x in a sentence could delete a wall. All keys and the wheel go to sleep on `Y`, `Esc` or `Tab`, when one of our text fields is in use, and when W, A, S or D goes down and no `InputMove*` follows within 5 frames. They wake on `InputUse(true)`, `InputJump(true)` or an `InputMove*` away from zero, never on a release, a zero or a look event. The press that wakes them does not build. The player notices by the bar: dimmed, with one line, **"Keys asleep. Click or walk to wake them."** A stroke that is running is cancelled. A click that only wakes them says so in the tag: "Awake. Click again." Presses are also ignored while Tab is down or a text field is in use.

**Conflict: wheel over furniture, turn it or change tool?** The wheel always changes the tool. Turning is `T` or drag.

### VR
| Input | Does | With trigger and grip only |
|---|---|---|
| trigger | press, drag, release; presses tiles | same |
| right stick up, down | next, previous tool; one per flick (over 0.7, re-armed under 0.3) | pull on the tool tile |
| grip held + right stick up, down | next, previous kind | pull on the kind tile |
| grip during a stroke or pin, or with a menu open | cancel, close, at once | same |
| short grip (under 0.4 s, on release), turnable ghost or piece under the beam | turn it | same, or drag |
| short grip, otherwise | the bar comes in front of the player | same |

Trigger alone also reaches everything: cancel by returning to the start, close a menu with a pull beside it, turn by dragging or in the tap menu, and the bar comes by itself. Stick left and right stays VRChat's turning. Undo, floors, same again, view from above, put away: tiles. *Floor up* on the top floor asks and copies like `PageUp`.

## 8. Cancel and undo

- Cancel: right mouse, `U` or `Backspace`, grip, or return the beam to the start and let go.
- Undo: `U`, `Backspace` or tile. Own edits, newest first, 50 deep. One stroke is one step however many records it changed.
- The tag says what happened: "Undone: 3 windows deleted." Changed by someone since: "Can't undo: someone changed it since."; that step is dropped, so the next press reaches the one before.
- *Empty plot*, *Example house*, *Load* and *Start empty* cannot be undone with `U`; all but *Start empty* ask first. The former house stays under *Load: Before last change* (today's `_BringBack`).

## 9. The bar

Hit by the beam, by arithmetic or colliders. No canvas button, no VRChat UI.

```
kinds    [Room or wall] [Slanted wall] [Floor only] [Hole]
tools    1 Change  2 Build  3 Door  4 Window  5 Furniture  6 Stairs  7 Delete  8 House
always   Undo   Redo   Same   Turn   Down   "Floor 1"   Up   Top view   Put away
```

- Picture over word on each tile, on desktop with its key. Chosen: filled and 15 % larger. Pointed at: outlined.
- The kinds row shows up to 8 and scrolls with the choice; its end arrows are tiles. In Furniture it shows one of the three rows, with tabs *Rooms*, *Pieces*, *Sets* at its left; it opens at the room used last. Hidden for tools with one kind.
- Tiles act on press.

**Desktop.** Fixed to the screen camera (third person too), bottom centre, inside the lowest 18 % of the picture, like a game's hotbar. The beam never reaches it; wheel and keys drive it. The kinds row goes 2 s after the last wheel or key use; **the chosen kind stays**, and so does the tools row.

**VR.** Like a small desk at the player's own height, not fixed to the head: **550 mm ahead, 620 mm below the eyes**, sloped 48 degrees so it faces them. For eyes at 1.6 m; everything grows and shrinks with the avatar. A tool tile is about 70 mm wide.
- **In front** on joining and after a short grip. Building is off on joining, and the bar says "Point at a tool and pull to start building".
- **Aside** as soon as a tool, kind, row or *Start empty* was picked and the beam has left the bar for 0.3 s, or when a stroke has begun (then after the stroke): it glides (0.3 s) to the side of the **other** hand, **62 degrees** from straight ahead. About 35 degrees each side of straight ahead stay free, down to the feet. When the building hand changes, it changes sides.
- **It moves along.** It keeps its place in the play area, so walking with the stick and snap turns carry it rigidly. Only when the player really turns over 50 degrees or steps over 800 mm away for 0.5 s does it glide after them. It stays when they look down at it.
- **It takes the beam only when looked at.** A hand is about as high as the bar, so a beam meant for the floor can cross it. The tile must be within 28 degrees of the middle of the view, 42 when the bar stands aside; otherwise the beam goes through.
- The gaps between tiles belong to the bar: a press there does nothing, and never builds behind it.
- It never moves during a stroke, while the beam is on it, or within 1 s after. During a stroke it is 25 % visible and takes no hits.
- **Pieces** of furniture are lines of nine. The one with the chosen piece always shows; the two after it open while the beam is on the bar, and the arrows at its ends go on by a line.
- **Questions** have the same first lines as on desktop, then "Pull again to do it. Pull another tile to keep it." The tile that asked stays where it is, so the second pull needs no new aim.

Proven in ClientSim only. **Comfort, reach and readability still need a headset.**

**House items.** Choosing one changes nothing. A press anywhere (desktop) or a pull on its tile (VR) does it. The first item is harmless, because one notch from Change lands here.
- *Chi flow*: on, off. Opens the **feng shui panel** beside the bar: worst first, 3 lines and "and 4 more"; and with no room to judge it says "Nothing to judge yet: draw a room."; and puts a mark on each door, bed, stove or desk it speaks of. Looking at a mark with Change, Build or House chosen, line 2 of the tag gives the rule in plain words and its fix. `HBFlowView` fills all of it (`readout`, `Tip`, `Next`; mark slot 3 is its own). A longer text is on the board.
- *Copy floor up* (also `PageUp` twice on the top floor): walls, windows and inside doors as they are; open doorways become doors; outside doors become windows; floor copied, open over the stairs. Of the furniture only bathrooms come along: toilet, sink, shower and bath of a room that has a toilet, so wet rooms stack. The player goes up with it. Walls already above: "Floor 2 already has walls. Delete them first."
- *Wiring and pipes*: one press routes the pipes, then the wiring, of the whole house from its fixtures, replacing the last routing. One undo takes both back. *See inside walls* is on for 5 s. After later changes the tile shows a dot: route again.
- *See inside walls*, *Studs*: on, off.
- *Save*, *Load*: the kinds row becomes slots 1, 2, 3 (Load also *Before last change*).
- *Who builds: everyone* or *Who builds: only me*, for the player who has been in the world longest. With *only me* everybody else's edits, undos, wiring and offers of a house are refused: "Only Anna builds here now." Late joiners get the setting too. When that player leaves it stays on, and the next longest holds it.
- *Remove this floor*: everything on the current floor and the floor itself, stairs that lead to it stay. Asks first. The last floor cannot go. One undo.
- *Example house*, *Empty plot*, *Load*, and *Save* over a full slot ask first.
- **Questions** stand on the bar, in orange, where the kinds row is. The second press counts from 0.7 s to 4 s after the first; anything else keeps the house as it is. On desktop they read:
  - "This replaces the whole house. Click again to do it. Change the tool to keep it."
  - "This removes the whole floor." and the same second line
  - "There is a house in this slot already. Click again to replace it. Q or E: another slot."
  - "There is no floor above this one yet. PgUp again: copy this one up."
- *Beam angle*, VR only: each pull steps through 25, 40, 45, 60 degrees and the mirrored left hand, seen at once, kept until the player leaves. **[client]** The starting angle is a guess until a headset test.
- *Empty plot* is one level with nothing on it, no floor.
- A player who may not replace the house: "Asked the host to allow it."; the host's bar shows *Allow* (`K`) and *Refuse* (`N`) for 20 s.

**Start empty.** A player joins into the example house. As long as nobody has built anything since the world opened, one extra tile stands on the bar, *Start empty*, key `0`. One press gives the empty plot, **without a second question**, because nobody's work is lost. It also switches building on, with *Build: Room or wall* chosen, in VR too: whoever presses it wants to build. For the first 20 s the tag says "0: start with an empty plot".
- It goes for everybody with the first accepted edit or replaced house. This is a flag of its own that the world keeps in sync, not a guess from the number of edits.
- The example house stays under *Load: Before last change*.

The board at the edge of the plot keeps text in and out (codes, addresses, log) and the longer feng shui text.

## 10. View from above

`F` or tile lifts the player to 6 m above the current floor, on an invisible platform the size of the plot, to walk there. Again: back down at the same spot in plan, or the nearest free one. Changing floors keeps the view. Rooms are easiest to draw from here; everything works the same.

**What is right below.** A desktop player cannot look straight down (ClientSim: 70 degrees; the real client: unknown), so from up here a circle of about 3 m around the feet is out of reach. While the view is over 60 degrees down, line 2 says "Step back to reach what is below you." It comes before the feng shui tip and the hint, after a message and a reason. Desktop only: a hand can point straight down.

**Small strokes from up here.** At 7 to 9 m a stroke of 0.4 m turns the beam by only 2.5 to 3 degrees, close to the VR dead zone. A player whose short drag stays a tap steps closer or goes down. **[client]**

### Other players

While someone drags or draws, the others see it: the rectangle, the line or the footprint that would come of it, faint, on its floor, with the name of the player. It is only a picture: nothing to stand on, to hit or to grab, and it has no say in what the house becomes. It goes 1 s after the last sign of it. Sent at most 5 times a second and only when it has changed; when the network is busy it is left out, never queued. When nobody draws, nothing is sent.

## 11. Feedback where the player looks

**The tag.** Desktop: 3 degrees below the crosshair. VR: at the beam's end, 60 mm above it, facing the head, constant size (letters about 1 degree). Dark plate, white text, drawn over everything, two lines at most:

1. what a press or release does now: "New room 5.0 x 3.0 m", "Move wall 0.4 m", "Window 1.2 m", "Delete wall and 2 windows"
2. reason, message or hint

A message holds line 2 for 4 s or until the next press. After a tool change line 1 shows "Tool: Window" for 1 s, or until the next press. A cancel clears every message at once. While a drag is too small to move anything, line 1 keeps "Drag to move this wall", never "Move wall 0.0 m".

**First hint.** *Start empty* first, while it is offered (section 9). After that, on an empty plot line 2 says "F: look from above" (VR: "Tile: Top view") until it was used once; line 1 says "Room or wall from here".

**Hints** stand in line 2, until the player has done that action twice, and never repeat line 1. Change on the floor: "Click: furniture, a wall or a room here." Build: "Hold and drag a room. Straight = wall." Door, Window: "Click a wall. Drag = wider." Piece: "Click to place." Set: "Click to furnish this room." Stairs: "Click, or drag the way up." Delete: "Click what should go." In VR "Pull" replaces "Click".

**Hints at a thing.** Line 2 names the ways for whatever is outlined:

| Outlined | Desktop | VR |
|---|---|---|
| wall, window, open doorway | Click: menu. X: delete. | Pull: menu. |
| door, piece, stair | Click: menu. X: delete. T: turn. | Pull: menu. |

Line 1 says "Move wall", "Slide window" and so on, so dragging is named too.

**Ghost.** What will be there, true size and shape, from the same trial run the referee does: `HBView.Ghost`, look good or bad (striped). Walls and floors are faint (about 22 %) with sharp edges, because a player on the ground stands inside them; pieces and openings are strong. A room also shows a thin yellow outline of the whole dragged rectangle on the floor, since only its new parts are drawn. Furniture has the front arrow. What a press would grab: `Mark` hover, with arrows for the directions it can go. What would be deleted: `Mark` bad.

**Just built.** After something is placed the crosshair still rests on it, and the next ghost there would be a red one. Until the aim leaves the dead zone, or any key, tile or wheel is used, line 1 says what was built, line 2 how to be rid of it ("U takes it back. Click: menu. X: delete."; VR: "Pull on it: menu, with Delete."), and there is no ghost and no reason.

**Refused again.** A press that is refused where the reason already stands flashes the edge of the tag, and in VR ticks twice, so that no press looks dead.

**What line 2 shows**, first that applies: a message; the reason of a bad ghost; the feng shui tip of a marked thing, but only with Change, Build or House chosen; the hint. 

**Snapping** shows a dot on a wall end and a thin line along a snapped wall line. In VR: a 20 ms tick per snap step, a longer one on commit, a double one on refusal.

**After release** the ghost stays, fainter, until the edit comes back. After 2 s: "Waiting for the host." Refused: it flashes bad, with the reason.

**Wording.** Say what to do, in about 8 words. No codes, no "error".

| Case | Player reads |
|---|---|
| press at nothing | Point at the floor or a wall. |
| drag on the floor with Change | Nothing here to move. To draw a room or a wall, choose Build. |
| *Room here* ended straight across | Go further in both directions. |
| a carried thing put back where it stands | Left where it was. |
| door or window off a wall | Point at a wall. |
| NO_WALL | Doors and windows need a wall. |
| WALL_SHORT | Too short. Drag further. |
| WALL_OVERLAP | There is a wall here already. |
| OPENING_OUTSIDE | No room here. Try the middle of the wall. |
| OPENING_OVERLAP | Too close to the next door or window. |
| WALL_FULL | This wall has no room for more. |
| OUT_OF_RANGE | That is outside the plot. |
| set, no closed room | Close the room with walls first. |
| set, no space | Too small for a bedroom. |
| piece blocked | Something is in the way. |
| standing or building in the hole over the stairs | The stairs come up here. Keep the hole free. |
| stairs under something upstairs | Something stands where the floor above must open. |
| stairs too long | Not enough room. Needs 3.6 m. |
| outside door upstairs | No outside doors up here. Try a window. |
| wall cannot go on | A door is in the way. / As far as it goes. |
| batch full | Too much at once. Delete parts first. |
| IN_USE | Something still stands on it. |
| TABLE_FULL | The house is full. Delete something first. |
| NO_SUCH_ID | Someone else deleted that. |
| STALE | Someone else changed that. |
| OTHER_HOUSE | The house was just replaced. |
| BUSY | One moment, try again. |
| `G` with nothing outlined | Point at something first. |
| `X` with nothing under the crosshair | Nothing here to delete. |
| `X` with House chosen | X does not delete with House chosen. |
| the thing of an open menu is gone | Someone else deleted that. |
| someone else holds the building | Only Anna builds here now. |
| BAD_SIZE, BAD_TYPE, BAD_EDIT | That did not work. Try again. (and a log line: drags clamp, so this is a bug) |

## 12. Where it lives

| Part | Code |
|---|---|
| rooms, walls, openings, stairs, copying a floor | `Core/HBRoom.cs`, `Core/HBPlace.cs`, `Core/HBTools.cs` |
| furniture shapes and room lists | `Core/HBProps.cs`, `Core/HBFurniture.cs`, `Core/HBSets.cs` |
| whole-house wiring and pipes | `Core/HBServices.cs` |
| feng shui panel, marks and texts | `Core/HBAdvice.cs`, `Scripts/HBFlowView.cs` |
| input, strokes, tag | `Scripts/HBHand.cs`, `Scripts/HBPointer.cs` |
| tool bar | `Core/HBMenu.cs`, `Scripts/HBBar.cs` |
| the scripted player that tests it | `Editor/HBTest.cs`, `Editor/HBTestPlayer.cs` |

## 13. Must never happen

- a press that does nothing and says nothing
- a stroke that builds behind the bar, or a wheel turn that changes a running stroke
- a good ghost refused while nobody else is touching the house
- an action that needs more than one undo
- a function reachable only by stick or VRChat UI
- a wall, room or piece that nobody chose to make
- something new without a word on how to be rid of it
- a menu that opens under the beam, so that a double click does something
- a menu action on another thing than the one tapped
- a drag that does nothing because something was waiting

## 14. Log lines

The world writes to the VRChat log with `Debug.Log`, all starting with `HB `, at most 4 lines a second (the rest is counted, not written). No player names.

```
HB player desktop|pcvr|quest, empty hands|holding, world <version>
HB tool Window by wheel|key|stick|bar          HB kind Kitchen by key|wheel|stick|bar
HB press desk Build/Room hit=wall 12 -> move wall      (hit=floor|wall|opening|furniture|stairs|bar|none, id)
HB done move wall, 2 ops, drag 840 ms                  HB no: <what the player read>
HB cmd undo|redo|delete|turn|same|view|up|down|away by key|bar|grip
HB wheel +0.1, camera 0.0 m from head -> 2.4 m after 1 s   (first 20 notches)
HB use twice in one frame, 3 times so far
HB keys asleep by Y|Esc|Tab|field|walk key, awake by use|jump|move; 5 keys ignored
HB stick 0.92, moved 0.0 m, turned 0 deg               (VR, first 20 flicks)
HB beam left=40 right=40
HB menu wall 12 open|door|window|move|draw|turn|look|same|delete|closed
HB start empty by key|bar
HB third person on|off
```

Every press gives one `press` line, then one `done` or `no` line unless it hit the bar.
