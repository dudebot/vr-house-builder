# Wiring and pipes in one press

`HBServices` draws the wiring of the whole house, or its pipes, from the rooms, doors and fixtures that are there. **It is a picture for learning.** It follows common US practice so that it looks right and teaches the idea. It is not an electrical or plumbing design, nothing here is sized or checked, and it says nothing about whether a real house would be allowed.

Pressing again after a change draws it again and sends only what is different. What a player placed by hand stays: outlets, lights and switches count and are connected if no cable ends at them; a fixture with a pipe of its own gets no second one.

## What it follows

Practice in the left column, what the program does on the right. Section numbers are those of the US National Electrical Code (NEC) and the International Residential Code (IRC). The codes themselves are not free to copy and were not read; the numbers come from the pages named below, and editions and towns differ.

| Practice | Drawn |
|---|---|
| No point along a wall more than 6 ft from an outlet, so 12 ft between outlets; wall pieces of 2 ft and more count; doors and fixed cabinets break the wall (NEC 210.52(A)) [1] | each unbroken stretch from 610 mm, followed round corners: outlets at most 3350 mm apart and 1675 mm from its ends, 400 mm high |
| Worktop: no point more than 24 in from an outlet, no more than 20 in above it (210.52(C)) [1] | one for each started 1219 mm of worktop, 1120 mm high |
| An outlet within 3 ft of each basin (210.52(D)) [1] | beside the basin, 1120 mm high, not in the bath or shower |
| A hall of 10 ft or more has one (210.52(H)) [1] | one on its longest free wall, when the hall is at least 8 m round |
| Every room has a light with a switch at a way in (210.70) [2] | a light in the middle, two in a long room; a switch on the latch side of each door, in the room the door leads to |
| Two circuits for the kitchen, one for bathrooms, big appliances on their own (210.11(C), 210.52(B)) [2] | circuits 1 and 2 kitchen, 3 range, 4 water heater, 5 dryer, 6 to 9 bathrooms, 10 to 19 lights, 20 to 39 the rest, about ten devices each |
| No panel in a bathroom or over stairs (240.24(E), (F)) [3]; clear room in front, usually given as 30 x 36 in (110.26) [4] | on the lowest storey, an outside wall if there is one, 914 mm free in front, not behind a door |
| Cables through the middle of the studs, 1 1/4 in from the edge (300.4(A)) [5] | on the centre line of the wall |
| Drains fall 1/4 in per foot, 1/8 for 3 in pipes and larger (IRC P3005.3) [6] | 2 %, less (down to 1 %) where the joists leave no room |
| A toilet needs a 3 in drain; sinks, baths and showers 1 1/4 to 2 in [6] | 80 mm, the rest 50 mm, the way out 100 mm |
| A vent close to each trap: 5 to 8 ft by size (P3105.1); where no pipe can go up, an air admittance valve (P3114) [7] | vents through the roof, shared by neighbours; otherwise a short one that ends beside the fixture |
| Hot on the left | seen by someone facing the fixture |

Left out on purpose: outlets outdoors, on balconies, in garages and on kitchen islands; smoke alarms; three-way switching (two switches of one room are drawn, their link is not); shut-off valves; traps; insulation; gas.

## How the lines run

- Cables: up from the panel, in the ceiling space over the walls, down through the studs. Outlets in one stretch of wall are joined from one to the next. Each circuit has its own height in the ceiling, 16 mm apart. Between storeys they go up inside a wall that is free from floor to ceiling.
- Water: the main comes in through an outside wall near the heater, runs in the floor under the walls and comes up behind each fixture. Without a heater the press places one, and takes it away again if a player adds one.
- Drains: each fixture falls to the floor, along under the walls to a stack, down through the wall below, and out. Upstairs fixtures share a stack when they are within about 5 m; the storeys below join the same way out.
- An island is served through the floor. A window down to the floor behind a fixture too.
- Nothing crosses an opening, a stair hole or the air of a room.

## Checks

`./hb services LAYOUT.json [OUT.json]` presses both once, checks and counts. `./hb services random 3000` does so on random houses: one to three storeys, smaller upper storeys, walls that do not line up, some turned by multiples of 30 degrees, windows and stair holes anywhere. The checker shares no code with the router: every device leads to the panel, every fixture to the main, the heater and the way out; drains only fall; nothing passes an opening or hangs in a room; pressing again in smaller steps changes nothing; undo and taking out bring the exact house back.

`python src/hb/services-picture.py OUT.json picture.png [level] [electric|plumbing]` draws it.

## Cost

In the world's own Udon (ClientSim in the Unity editor, desktop PC, 22 Dec 2026; a headset is slower), 300 units a frame, batches of 40:

| | records added | snapshot | frames | worst frame | sending |
|---|---|---|---|---|---|
| example house, pipes | 95 | +1486 bytes | 87 | 1.4 ms | 3 batches, 2.8 ms each at most |
| example house, wiring | 272 | +4145 bytes | 117 | 6.6 ms | 7 batches, 2.6 ms at most |
| cabin 6 x 5 m, both | 106 | +1554 bytes | 38 | 9.6 ms, the very first call | 3 batches, 2.7 ms |

The example then has 459 records of the 1000 the world allows, and 7032 bytes. Redrawing after each batch is not in these times. If the result would not fit, nothing is drawn.

## Known gaps

- Walls under a stair hole carry no cables (there is no ceiling space over them), so a room walled by them can lack a switch.
- In 500 random houses about 20 doors have no switch within reach and 10 walls have a spot slightly over 6 ft from an outlet, mostly where windows and doors leave no wall.
- Very large houses (three storeys with 40 fixtures) need more than 1000 records and are refused.
- Rooms must be closed. An open plan part counts to the room it belongs to.

## Sources

1. [Receptacle outlets and spacing rules](https://open-exam-prep.com/study-guides/icc-electrical-plans-examiner/branch-circuits/receptacle-layouts-spacing), a study guide that lists the sections.
2. [Receptacles in dwellings](https://ecmweb.com/national-electrical-code/code-basics/article/20901808/receptacles-in-dwellings), EC&M; [required outlets](https://open-exam-prep.com/study-guides/icc-commercial-electrical/wiring-methods-distribution/required-outlets).
3. [Overcurrent device limitations](https://www.ecmweb.com/national-electrical-code/qa/article/20897404/code-qa-overcurrent-device-limitations), EC&M.
4. The 30 x 36 in figure is commonly quoted; no source for it was opened.
5. [Bored holes](https://www.ecmag.com/magazine/articles/article-detail/residential-protection-bored-holes-preventing-physical-damage-wiring-dwelling-units), Electrical Contractor.
6. [Drain slope, IRC 2021](https://www.jaspector.com/codes/irc-2021/ch30-sanitary-drainage/drain-pipe-slope-code/); [JLC field guide: drains](https://www.jlconline.com/how-to/plumbing/drains/drains-field-guide). Sources disagree on 3 in pipes; many plumbers use 1/4 in per foot there too.
7. [Trap to vent, IRC 2021](https://www.jaspector.com/codes/irc-2021/ch31-vents/trap-arm-distance-vent/); [air admittance valves](https://www.iccsafe.org/wp-content/uploads/19-17449_CodeNotes_Air-admittanceValve_FINAL_HIRES.pdf), ICC.

Most of these were read as search results, not in full; only 1 was opened.
