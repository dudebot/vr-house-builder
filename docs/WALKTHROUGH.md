# The example house, action by action

From an empty plot, with the rules of [UX.md](UX.md).

| | Desktop: every single press, key and notch | Desktop: actions (a run counts as one) | VR: every single press |
|---|---|---|---|
| **every piece of furniture placed by hand** | **86** | 81 | **83** |
| **with room sets** | **53** | 51 | **52** |

Wiring and pipes add 8 single presses on desktop (5 actions) and 3 in VR (section 5).

**Not in these numbers:** a player joins into the example house, not onto an empty plot. Getting there first is 4 more on desktop and 3 in VR (there *House*, then *Empty plot* twice): `7`, `Q` to *Empty plot*, press, press again.

The target was 60 actions. By hand it is missed by 21 (26 counting every press); with room sets it is met in both counts. The old tool needed 293 without services, and could not make its own example at all.

**State.** *Desktop:* both lists are played in the browser version on the shared rules; the house built by hand is compared with the sample part by part: place, size and facing. An earlier version of the list by hand was also played in Unity (ClientSim); this one not yet. *VR:* played in ClientSim up to press 38, where a drag of 0.4 m was too small for the hand's dead zone; the places to stand are corrected, not replayed. *The real VRChat client:* not tried. What a run finds is corrected here.

## 1. What counts

- One action: one press (a drag is one), one key, or one run of the wheel or of `E` / `Q` to the thing wanted. Every choice of tool or kind counts.
- Every spot is chosen so that nobody has to look down more than 65 degrees; how far the real client allows is not known. From the view above that means standing at least 3.6 m away from a spot on the floor, 2.5 m from the top of a wall. What lies closer is out of reach: step back.
- Holding `E` until the bar shows the right kind counts as one. The second number counts each step of it.
- Walking is not counted: 16 changes of place by hand, 10 with sets. VR has 3 more by hand: for a drag of only 0.4 m the hand must be close enough to turn clearly more than its dead zone of 2.5 degrees, and a hand, unlike a desktop player's head, can point steeply down.

| By hand, desktop | actions |
|---|---|
| view | 1 |
| rooms and walls | 6 |
| choose a tool | 7 |
| doors and windows | 15 |
| stairs | 1 |
| choose a kind | 11 |
| furniture | 37 |
| copy the floor | 2 |
| change the copy | 1 |
| **total** | **81** |

| With room sets, desktop | actions |
|---|---|
| view | 1 |
| rooms and walls | 6 |
| choose a tool | 7 |
| doors and windows | 15 |
| stairs | 1 |
| choose a kind | 9 |
| furniture | 9 |
| copy the floor | 2 |
| change the copy | 1 |
| **total** | **51** |

## 2. Every piece by hand

Lengths in metres. The house stands from 0,0 (south-west corner) to 12,9.

```steps
section Rooms
stand 6 4.5
vr: tile CMD_TOOL 0                       # VR 1. Building on: the Build tile
desktop: key F                            # 1. Look from above
vr: tile CMD_ABOVE 0                      # VR 2. Look from above
drag 0 0 > 12 9                           # 2 / VR 3. Drag the outside of the house
expect walls 4
drag 4.5 0.25 > 7 9                       # 3 / VR 4. Drag the hall across it
expect walls 6
stand 11 6.5
drag 11.75 0.25 > 7 3                     # 4 / VR 5. Drag the bath and utility corner
expect walls 7
drag 4.7 6.5 > 7 6.5                      # 5 / VR 6. Straight drag: a wall for the study
expect walls 8
drag 9.5 0.25 > 9.5 3                     # 6 / VR 7. Straight drag: a wall between bath and utility
expect walls 9
expect floors 1

section Doors
desktop: key Alpha2                       # 7. Door tool
vr: tile CMD_TOOL 1                       # VR 8. Door tool
pull 5.2 0 2.44                           # 8 / VR 9. Front door (it knows: outside wall, first one)
stand 9 4
pull 12 4.85 2.44                         # 9 / VR 10. Back door in the kitchen
drag 4.5 2.5 2.44 > 4.5 4.0 2.44          # 10 / VR 11. Drag 1.5 m: open doorway to the living room
pull 6.4 6.5 2.44                         # 11 / VR 12. Study door
pull 7 0.6 2.44                           # 12 / VR 13. Bathroom door
pull 7 5.85 2.44                          # 13 / VR 14. Kitchen door
pull 11.45 3 2.44                         # 14 / VR 15. Utility door
expect openings 7

section Windows
desktop: key Alpha3                       # 15. Window tool
vr: tile CMD_TOOL 2                       # VR 16. Window tool
drag 1.3 0 2.44 > 3.1 0 2.44              # 16 / VR 17. Living room, 1.8 m
drag 7.9 0 2.44 > 8.5 0 2.44              # 17 / VR 18. Bathroom, 0.6 m
drag 10.7 0 2.44 > 11.3 0 2.44            # 18 / VR 19. Utility, 0.6 m
drag 12 6.2 2.44 > 12 8.6 2.44            # 19 / VR 20. Dining, 2.4 m
pull 5.8 9 2.44                           # 20 / VR 21. Study
stand 7.5 8.5
drag 0.8 9 2.44 > 2.6 9 2.44              # 21 / VR 22. Living room north, 1.8 m
pull 0 7 2.44                             # 22 / VR 23. Living room west
expect openings 14

section Stairs
desktop: key Alpha5                       # 23. Stairs tool
vr: tile CMD_TOOL 4                       # VR 24. Stairs tool
drag 6.4 4.7 > 6.4 2.5                    # 24 / VR 25. Press at the foot, drag the way up
expect stairs 1

section Furniture, ground floor
desktop: key Alpha4                       # 25. Furniture tool
vr: tile CMD_TOOL 3                       # VR 26. Furniture tool
desktop: keys E 1                         # 26. E until the bar says Bathroom
vr: tile CMD_KIND 1                       # VR 27. Tile Bathroom
stand 11.5 3.5
pull 7.55 2.5 0                           # 27 / VR 28. Toilet
stand 5 3
pull 9.2 0.9 0                            # 28 / VR 29. Sink
pull 9.05 2.8 0                           # 29 / VR 30. Bath
desktop: keys E 1                         # 30. E until the bar says Kitchen
vr: tile CMD_KIND 2                       # VR 31. Tile Kitchen
pull 10.2 3.5 0                           # 31 / VR 32. Stove
pull 8.8 3.5 0                            # 32 / VR 33. Sink
stand 8 7.5
pull 9.5 3.5 0                            # 33 / VR 34. Dishwasher
pull 7.5 3.3 0                            # 34 / VR 35. Fridge
vr: stand 8.5 5.6
drag 8.0 3.5 > 8.4 3.5                    # 35 / VR 36. Counter beside the sink, dragged to 0.4 m
stand 11.5 10.5
pull 9.6 7.3 0                            # 36 / VR 37. Dining table
vr: stand 11.2 5.6
drag 10.6 3.5 > 11.0 3.5                  # 37 / VR 38. Extra: counter beside the stove, 0.4 m
vr: stand 11.5 10.5
pull 9.4 5.3 0                            # 38 / VR 39. Extra: kitchen island
desktop: keys E 1                         # 39. E until the bar says Living
vr: tile CMD_KIND 3                       # VR 40. Tile Living
stand 2.5 10
pull 0.5 1.4 0                            # 40 / VR 41. Sofa
pull 4.2 1.4 0                            # 41 / VR 42. TV
pull 1.75 1.4 0                           # 42 / VR 43. Coffee table
pull 0.5 5.9 0                            # 43 / VR 44. Extra: armchair
pull 4.3 6.6 0                            # 44 / VR 45. Extra: bookshelf
stand 2 4.5
pull 0.5 8.1 0                            # 45 / VR 46. Extra: second armchair
pull 4.3 7.55 0                           # 46 / VR 47. Extra: second bookshelf
desktop: keys E 2                         # 47. E until the bar says Study
vr: tile CMD_KIND 5                       # VR 48. Tile Study
stand 9 6.5
pull 5.2 8.2 0                            # 48 / VR 49. Desk, back to the wall with room for the chair
pull 5.15 6.7 0                           # 49 / VR 50. Bookshelf
desktop: keys E 1                         # 50. E until the bar says Utility
vr: tile CMD_KIND 6                       # VR 51. Tile Utility
stand 13.5 3.5
pull 9.9 2.5 0                            # 51 / VR 52. Washer
pull 9.9 1.75 0                           # 52 / VR 53. Dryer
pull 9.8 1.0 0                            # 53 / VR 54. Water heater
expect furniture 23

section Upper floor
desktop: key PageUp                       # 54. Floor up: "No floor above. Again: copy this one up."
vr: tile CMD_FLOOR 1                      # VR 55. Floor up: "No floor above. Again: copy this one up."
wait 1
desktop: key PageUp                       # 55. Copy: walls, windows, doors and bath are upstairs
vr: tile CMD_FLOOR 1                      # VR 56. Copy: walls, windows, doors and bath are upstairs
desktop: key Alpha1                       # 56. Build tool
vr: tile CMD_TOOL 5                       # VR 57. Delete tool
desktop: look 5.2 6.5 2.44
desktop: key X                            # 57. Delete the wall across the landing
vr: pull 5.2 6.5 2.44                     # VR 58. Delete the wall across the landing
vr: tile CMD_TOOL 0                       # VR 59. Build tool
expect walls 17
stand 6 1
drag 0.25 4.5 > 4.5 4.5                   # 58 / VR 60. Straight drag: a wall between two bedrooms
expect walls 18
desktop: key Alpha2                       # 59. Door tool
vr: tile CMD_TOOL 1                       # VR 61. Door tool
pull 4.5 7.1 2.44                         # 60 / VR 62. Door of the second bedroom

section Furniture, upper floor
desktop: key Alpha4                       # 61. Furniture tool
vr: tile CMD_TOOL 3                       # VR 63. Furniture tool
desktop: keys Q 1                         # 62. Q until the bar says Study
vr: tile CMD_KIND 5                       # VR 64. Tile Study
pull 0.7 8.2 0                            # 63 / VR 65. Desk in a bedroom: any room without one gets it
desktop: keys Q 2                         # 64. Q until the bar says Living
vr: tile CMD_KIND 3                       # VR 66. Tile Living
pull 6.6 7.6 0                            # 65 / VR 67. Sofa on the landing
desktop: keys Q 3                         # 66. Q until the bar says Bedroom
vr: tile CMD_KIND 0                       # VR 68. Tile Bedroom
pull 0.6 1.7 0                            # 67 / VR 69. Bed
stand -2 4
pull 4.1 1.3 0                            # 68 / VR 70. Wardrobe
pull 2 5 0                                # 69 / VR 71. Bed
pull 4.1 5.5 0                            # 70 / VR 72. Wardrobe
stand 11 5.5
pull 8.9 8.6 0                            # 71 / VR 73. Bed, main bedroom
pull 8 3.4 0                              # 72 / VR 74. Wardrobe
pull 7.8 8.7 0                            # 73 / VR 75. Extra: nightstand
stand 13.5 3.5
pull 10 8.7 0                             # 74 / VR 76. Extra: second nightstand
pull 9.55 3.4 0                           # 75 / VR 77. Extra: second wardrobe
desktop: keys E 1                         # 76. E until the bar says Bathroom
vr: tile CMD_KIND 1                       # VR 78. Tile Bathroom
pull 9.9 1.5 0                            # 77 / VR 79. Toilet
pull 9.8 0.7 0                            # 78 / VR 80. Sink
desktop: key Alpha4                       # 79. 4 again: single pieces
vr: tile CMD_ROW 1                        # VR 81. Tab Pieces
desktop: keys E 2                         # 80. E until the bar says Shower
vr: tile CMD_KIND 12                      # VR 82. Tile Shower
pull 9.9 2.45 0                           # 81 / VR 83. Shower instead of the bath on the list
expect furniture 40
```

The result should be the example house, piece for piece. The rig compares it with the sample.

## 3. With room sets

Actions 1 to 24 are the same (VR: 1 to 25). Then:

```steps-continued
section Furniture, ground floor
desktop: key Alpha4                       # 25. Furniture tool
vr: tile CMD_TOOL 3                       # VR 26. Furniture tool
desktop: key Alpha4                       # 26. 4 again: single pieces
desktop: key Alpha4                       # 27. 4 again: sets
vr: tile CMD_ROW 2                        # VR 27. Tab Sets
desktop: keys E 1                         # 28. E until the bar says Bathroom
vr: tile CMD_KIND 33                      # VR 28. Tile Bathroom set
stand 11.5 3.5
pull 7.6 2.5 0                            # 29 / VR 29. Bathroom set
desktop: keys E 1                         # 30. E until the bar says Kitchen
vr: tile CMD_KIND 34                      # VR 30. Tile Kitchen set
stand 6 4.5
pull 9.5 3.4 0                            # 31 / VR 31. Kitchen set
desktop: keys E 1                         # 32. E until the bar says Living
vr: tile CMD_KIND 35                      # VR 32. Tile Living set
pull 0.6 1.4 0                            # 33 / VR 33. Living set
desktop: keys E 2                         # 34. E until the bar says Study
vr: tile CMD_KIND 37                      # VR 34. Tile Study set
pull 5.2 8.2 0                            # 35 / VR 35. Study set
desktop: keys E 1                         # 36. E until the bar says Utility
vr: tile CMD_KIND 38                      # VR 36. Tile Utility set
stand 12 5
pull 9.9 1.75 0                           # 37 / VR 37. Utility set

section Upper floor
desktop: key PageUp                       # 38. Floor up: "No floor above. Again: copy this one up."
vr: tile CMD_FLOOR 1                      # VR 38. Floor up: "No floor above. Again: copy this one up."
wait 1
desktop: key PageUp                       # 39. Copy: walls, windows, doors and bath are upstairs
vr: tile CMD_FLOOR 1                      # VR 39. Copy: walls, windows, doors and bath are upstairs
desktop: key Alpha1                       # 40. Build tool
vr: tile CMD_TOOL 5                       # VR 40. Delete tool
desktop: look 5.2 6.5 2.44
desktop: key X                            # 41. Delete the wall across the landing
vr: pull 5.2 6.5 2.44                     # VR 41. Delete the wall across the landing
vr: tile CMD_TOOL 0                       # VR 42. Build tool
expect walls 17
stand 9 5
drag 0.25 4.5 > 4.5 4.5                   # 42 / VR 43. Straight drag: a wall between two bedrooms
expect walls 18
desktop: key Alpha2                       # 43. Door tool
vr: tile CMD_TOOL 1                       # VR 44. Door tool
pull 4.5 7.1 2.44                         # 44 / VR 45. Door of the second bedroom

section Furniture, upper floor
desktop: key Alpha4                       # 45. Furniture tool
vr: tile CMD_TOOL 3                       # VR 46. Furniture tool
desktop: keys E 2                         # 46. E until the bar says Bathroom
vr: tile CMD_KIND 33                      # VR 47. Tile Bathroom set
stand 13.5 3.5
pull 9.9 2.4 0                            # 47 / VR 48. Bathroom set
desktop: keys Q 1                         # 48. Q until the bar says Bedroom
vr: tile CMD_KIND 32                      # VR 49. Tile Bedroom set
stand 9 4
pull 0.6 1.7 0                            # 49 / VR 50. Bedroom set
pull 2 5 0                                # 50 / VR 51. Bedroom set
pull 8.9 8.6 0                            # 51 / VR 52. Bedroom set
```

A furnished house with the same rooms, but not the same furniture: the sets place the needed pieces only: no island, armchairs, nightstands or sofa on the landing. The en-suite gets a bath if one fits, not the shower. The room lists add the extras, one press each.

## 4. In VR

The same strokes at the same places. A line that starts with `desktop:` is for desktop only, one with `vr:` for VR only; the captions carry both numbers. **83 presses by hand, 52 with room sets.** Every one is a trigger pull. There are no runs, because every tool, room and piece needed is a tile of its own.

| Compared with the actions on desktop | by hand | with sets |
|---|---|---|
| desktop actions | 81 | 51 |
| building is off at first: a pull on *Build* | +1 | +1 |
| no delete key: *Delete*, pull, back to *Build* instead of *Build*, `X` | +1 | +1 |
| the tab *Sets* is one pull, not `4` twice | 0 | -1 |
| **VR presses** | **83** | **52** |

Not in the numbers: the same corrections as on desktop, a grip to bring the bar in front, and pulls that go wrong because a hand trembles. **Not played in VR yet.** The first try stopped at step 4, because this list had only desktop keys then: no tool was picked and the view from above never came.

## 5. Wiring and pipes

`7`, hold `E` to *Wiring*, press, `E` to *Pipes*, press: 5 actions, 8 single presses. In VR: *House*, *Wiring*, *Pipes*, 3 pulls, because the tile of a House item does it at once.

## 6. When something goes wrong

| Mistake | Put right by | Costs |
|---|---|---|
| a wall in the wrong place, or a room too small | drag the wall; what touches it follows | 1 in Build, 2 from another tool |
| a door or window in the wrong place or too narrow | drag its middle, or its edge | 1 |
| the wrong piece, or the wrong kind of thing | `U`, choose the right kind, press | 3 |
| a piece faces the wrong way | `T` until it is right | 1 to 3 |
| one more of something already there | `G` on it, press | 2 |
| the wrong thing deleted | `U` | 1 |

## 7. Two players who have read nothing

Thought through on paper, not watched.

**First time, desktop**

| Stuck at | Now |
|---|---|
| looks for a tool to pick up | nothing to pick up; ghost and hint are there on joining |
| clicks once and lets go | the corner stays, the next click finishes the room |
| starts a room on a wall and moves the wall | corners draw, the outline and arrow tell before the press, one `U` puts it back |
| a click with a shaky hand shifts something | 1.5 degrees of dead zone |
| cannot see past the first wall | `F`, printed on the bar; on an empty plot the tag says "F: look from above" until it was used |
| from above, cannot point at what is right below | the tag says "Step back to reach what is below you." |
| does not know that Furniture has kinds | `E` and `Q` are printed at the kinds row, which shows at every tool change; room lists go on by themselves. **Still weak:** that `4` again opens the single pieces |
| scrolls out and lands in third person | building goes on, the bar names `F5` |
| looks for wiring under a tool called House | **still weak:** a name to test with players |

**Quest**

| Stuck at | Now |
|---|---|
| closes the hand while chatting and builds | building is off until a tool is pulled |
| the bar is in the way of the floor near the feet | step back, or a grip brings it elsewhere |
| hand shakes at 10 m | 2.5 degrees of dead zone, 500 mm steps. **Unproven** without a headset |
| grip or stick does nothing on their controller | the trigger reaches everything |
| does not like standing 6 m up | everything works from the ground, but a wall hides what is behind it |

## 8. Where the actions are

- **Furniture, 37 of the 81**: one press per piece. Only less furniture would bring this far down, and it would leave the house bare.
- **Kinds, 11**: one per change of room, two for the shower. The room lists and their extras do the rest. `G` is not needed here, because each second piece is on a list; it is for changes afterwards.
- **Doors and windows, 15**: one each. The upper floor gets most of its own from the copy.

## 9. For the test rig

`@` is the spot. In VR `tile` names the bar's command and its number.

```controls
build     = desktop: key Alpha1; vr: tile CMD_TOOL 0
room      = desktop: key Alpha1; vr: tile CMD_TOOL 0; drag @
wall      = desktop: key Alpha1; vr: tile CMD_TOOL 0; drag @
move      = desktop: key Alpha1; vr: tile CMD_TOOL 0; drag @
door      = desktop: key Alpha2; vr: tile CMD_TOOL 1; pull @
furniture = desktop: key Alpha4; vr: tile CMD_TOOL 3; pull @
kind      = desktop: keys E 1; vr: tile CMD_KIND 1
turn      = look @; desktop: key T; vr: cancel
same      = desktop: look @; desktop: key G; vr: tile CMD_SAME 0; vr: pull @
delete    = desktop: look @; desktop: key X; vr: tile CMD_TOOL 5; vr: pull @
undo      = desktop: key U; vr: tile CMD_UNDO 0
redo      = desktop: hold LeftShift; desktop: key U; desktop: letgo LeftShift; vr: tile CMD_REDO 0
above     = desktop: key F; vr: tile CMD_ABOVE 0
floorup   = desktop: key PageUp; vr: tile CMD_FLOOR 1
floordown = desktop: key PageDown; vr: tile CMD_FLOOR -1
copyup    = desktop: key PageUp; vr: tile CMD_FLOOR 1; wait 1; desktop: key PageUp; vr: tile CMD_FLOOR 1
wiring    = desktop: key Alpha7; desktop: keys E 4; desktop: pull 6 4.5 0; vr: tile CMD_TOOL 6; vr: tile CMD_KIND 4
pipes     = desktop: key Alpha7; desktop: keys E 5; desktop: pull 6 4.5 0; vr: tile CMD_TOOL 6; vr: tile CMD_KIND 5
```

- `above` again brings the player back down. In VR building must be on first; a `tile CMD_TOOL` does that.
- `turn`: in VR `cancel` is a short grip, which turns the thing under the beam when no stroke runs.
- `kind` starts from Furniture with the room list Bedroom. `wiring` and `pipes` start from the first House item; tools remember their kind. `furniture` starts from another tool, because `4` twice changes the row.
