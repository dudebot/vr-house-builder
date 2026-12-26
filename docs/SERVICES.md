# Wiring and pipes in one press

`HBServices` draws the wiring of the whole house, or its pipes, from the rooms, doors and fixtures that are there. **It is a picture for learning.** It follows common US practice so that it looks right and teaches the idea. It is not an electrical or plumbing design, the figures are rough, and it says nothing about whether a real house would be allowed.

Pressing again after a change draws it again and sends only what is different. What a player placed by hand stays: outlets, lights and switches count and are connected if no cable ends at them; a fixture with a pipe of its own gets no second one.

The same house gives the same lines in C#, Udon and the browser: every step is counted, nothing depends on time or chance. A house code may therefore leave the lines out and say only that they are wanted (`HBSchema.WANTS`).

## What it follows

Practice in the left column, what the program does on the right. Section numbers are those of the US National Electrical Code (NEC) and the International Residential Code (IRC). The codes themselves are not free to copy and were not read; the numbers come from the pages named below, and editions and towns differ.

| Practice | Drawn |
|---|---|
| No point along a wall more than 6 ft from an outlet, so 12 ft between outlets; wall pieces of 2 ft and more count; doors and fixed cabinets break the wall (NEC 210.52(A)) [1] | each unbroken stretch from 610 mm, followed round corners: as few outlets as 3600 mm apart allows, more where doors and furniture leave no such places, 400 mm high |
| Where people plug in | first both sides of a double bed, one side of a narrow one, behind a desk and a television; these count for the spacing |
| Worktop: no point more than 24 in from an outlet, no more than 20 in above it (210.52(C)) [1] | one for each started 1219 mm of worktop, 1120 mm high |
| An outlet within 3 ft of each basin (210.52(D)) [1] | beside the basin, 1120 mm high, not in the bath or shower |
| A hall of 10 ft or more has one (210.52(H)) [1] | one on its longest free wall, when the hall is at least 8 m round |
| Outlets outside and in the garage (210.52(E), (G)) [8] | one beside each outside door of the lowest storey; one for each car, at least one |
| Every room has a light with a switch at a way in (210.70) [2] | a grid of lights by the size and use of the room (tag, or guessed from its furniture), over islands, over a stair, by the basin; a ceiling fan is a light point; a light over each outside door with its own switch |
| Two-way switches (3-way in the US) where a room or stair is used from both ends | a switch on the latch side at every way in, up to three. A door to a room that has no other way in does not count: whoever comes out of it went in here. The light at the head of a stair is also switched at its foot |
| Two circuits for the kitchen, one for bathrooms, one for the laundry, big appliances on their own (210.11(C), 210.52(B)) [2] | 1 and 2 kitchen, 3 range, 4 water heater, 5 dryer, 6 to 9 bathrooms, 10 to 19 lights, 20 to 39 the rest, 40 dishwasher, 41 washer, 42 microwave and hood, 43 furnace, 44 heat pump, 45 garage, 46 treadmill, 47 electric radiator, from 50 what does not fit. At most ten outlets or ten lights on one |
| No panel in a bathroom, among clothes or over stairs (240.24(D), (E), (F)) [3]; clear room in front, usually given as 30 x 36 in (110.26) [4] | on the lowest storey, 914 mm free in front, not behind a door |
| Cables through the middle of the studs, 1 1/4 in from the edge (300.4(A)) [5] | on the centre line of the wall |
| Drains fall 1/4 in per foot, 1/8 for 3 in pipes and larger (IRC P3005.3) [6] | 2 %, less (down to 1 %) where the joists leave no room |
| A toilet needs a 3 in drain; sinks, baths and showers 1 1/4 to 2 in [6] | 80 mm, the rest 50 mm, the way out 100 mm |
| A vent close to each trap: 5 to 8 ft by size (P3105.1); where no pipe can go up, an air admittance valve (P3114) [7] | vents through the roof, shared by neighbours; otherwise a short one that ends beside the fixture |
| Hot on the left | seen by someone facing the fixture |

What an appliance needs depends on its look (`HBCatalog.Needs`): a gas range gets an ordinary outlet, a gas water heater none.

Left out on purpose: outlets on balconies and kitchen islands; smoke alarms; shut-off valves; traps; insulation; gas pipes.

## How the wiring is made short

1. **Ways.** The walls are a net. The distance from every corner to every other is worked out once for each storey, and from every box to every corner, over the ceiling and through the studs.
2. **Circuits.** The boxes of one storey and use are put in a row in which each is near the next (nearest neighbour, then 2-opt). The row is cut into circuits at the places that cost least cable, counting the run from the panel, about 4 m for one more circuit, and a little for uneven ones.
3. **Panel.** Every free place at a wall is tried, 100 mm apart: the one with the least cable to all circuits wins. A room people live in has to save 8 m, a kitchen 5, a hall 3, an inside wall 4.
4. **Cables.** The boxes of a circuit are joined by a shortest spanning tree, so for the boxes and ways given no other box to box joining is shorter, apart from the limit of four cables in a box and this rule for lights: each light is joined to its own switch first, further switches of that light to the first one.

The row and its cuts are a good method, not a proof of the best; only step 4 is exact.

## How the lines run

- Outlets are joined through the studs where no door or low window is in the way, also from room to room; otherwise up, in the ceiling space over the walls, and down. Lights are joined in straight lines over the ceiling, not through a stair hole and not outside the house. Each circuit has its own height in the ceiling, 16 mm apart. Between storeys they go up inside a wall that is free from floor to ceiling.
- Joints belong in boxes. Where drawn lines branch over an outlet, the cable is meant to go down to it and up again, and it is counted that way.
- A switch that is one of a pair has its cable enter 40 mm above its middle (`HBServices.TWO_WAY`): the record has no other field for it.
- Water: the main comes in through an outside wall near the heater, runs in the floor under the walls and comes up behind each fixture. It grows from fixture to fixture, each time to the nearest one left. Without a heater the press places one where the hot pipes are short, and takes it away again if a player adds one.
- Drains: each fixture falls to the floor, along under the walls to a stack, down through the wall below, and out where the drains together are short. Upstairs fixtures share a stack when they are within about 5 m; the storeys below join the same way out.
- An island is served through the floor. A window down to the floor behind a fixture too.
- Nothing crosses an opening, a stair hole or the air of a room.

## Before and after

`hb wirebench` measures the drawn lines alone, so an older build can be measured the same way. "Cable" counts the way down to a box and back at every branch outside one. The older version is commit b2d5aa8; 291 houses are the 4 samples and those of 300 random ones both versions can wire (26 Dec 2026).

| all 291 houses | cable | per device | branches outside a box | circuits | devices | records |
|---|---|---|---|---|---|---|
| before | 205.8 km | 6.84 m | 20898 | 4323 | 30088 | 105678 |
| now | 106.6 km | 3.39 m | 5373 | 5117 | 31462 | 91755 |
| now, with the devices and panels the older one had placed | 122.2 km | 3.76 m | 16381 | 5043 | 32528 | 106503 |
| the same, panel free to move | 113.1 km | 3.48 m | 16873 | 5071 | 32528 | 106944 |

| samples, cable | before | now | records before | now |
|---|---|---|---|---|
| example house | 565 m | 331 m | 266 | 253 |
| bad luck house | 299 m | 232 m | 158 | 177 |
| hexagon cabin | 134 m | 93 m | 72 | 86 |
| cabin 6 x 5 m | 105 m | 66 m | 53 | 64 |

With the same devices all 291 houses take less cable. Two things are not alike: water heaters now are gas unless they look electric, which saves a circuit, and dishwashers and washers now have their own, which costs one. Small houses get more records, because they get more devices: lights outside, second switches, outlets by the beds. Pipes in 303 houses: 92.0 km before, 84.0 now, of that hot 23.3 and 20.1.

## Measurements

`HBWiring` reads the drawn lines, also those laid by hand: cable of each circuit, home run, load, breaker, wire, voltage drop, GFCI and AFCI, hot pipe and the wait for hot water, and what is missing: boxes without cable, rooms without a light or switch, walls too far from an outlet, appliances without one. The figures are simple on purpose: 180 VA for an outlet, 100 for a light, usual figures for appliances, breakers loaded to 80 %, the load spread evenly along the circuit and half of several outlets in use at once for the voltage drop, 6 litres a minute at a tap. The house as a whole uses the common estimate of 33 VA for each m2 with 35 % of what is over 3000.

In the web editor `web/editor/analysis/wiring.js` shows all of it, on the plan with the signs electricians use, or as the real routes.

## Checks

`./hb services LAYOUT.json [OUT.json]` presses both once, checks, counts and prints the panel schedule. `./hb services random 300` does so on random houses: one to three storeys, smaller upper storeys, walls that do not line up, some turned by multiples of 30 degrees, windows and stair holes anywhere; each once plain and once with stairs, room tags, newer furniture and other looks. The checker shares no code with the router: every device leads to the panel, every fixture to the main, the heater and the way out; drains only fall; nothing passes an opening or hangs in a room; no circuit carries too much; a two-way switch has its partner; the panel is on the lowest storey, not in a bathroom and not over an opening; pressing again in smaller steps changes nothing; undo and taking out bring the exact house back; `HBWiring` and a slower measuring agree within 1 %. `checks/parity.sh` compares a full run in C# and JavaScript.

`python src/hb/services-picture.py OUT.json picture.png [level] [electric|plumbing]` draws it.

## Cost

Counted at 300 units a frame, as the world does it; **not measured in Udon since the change**. The largest single step is no longer than before in .NET, so a frame should take about as long as it did (1.4 to 6.6 ms, 22 Dec 2026), but there are more of them.

| | records added | snapshot | frames now | batches |
|---|---|---|---|---|
| example house, pipes | 95 | +1490 bytes | 136 | 3 |
| example house, wiring | 253 | +3905 bytes | 368 | 7 |
| bad luck house, both | 258 | +3874 bytes | 317 | 7 |

The example then has 440 records of the 1000 the world allows, and 6878 bytes. The working memory is about 200 000 numbers. If the result would not fit, nothing is drawn.

## Known gaps

- Walls under a stair hole carry no cables (there is no ceiling space over them), so a room walled by them can lack a switch.
- In 300 random houses, plain and rich, 52 of the lights have their switch outside the room or none, because furniture and openings leave no wall; 62 appliances find no free wall for their own outlet, 2 panels stand behind something, 10 walls have a spot slightly over 6 ft from an outlet, and in 3 houses a light hemmed in by a stair hole could not be joined.
- Houses with more than 360 devices, 60 circuits or the table's capacity in records are refused.
- Which way in is a main one is a guess from the doors. A hand-placed switch does not say that it is one of a pair.
- Ranges in an island get no circuit, and an island no outlet.
- Rooms must be closed. An open plan part counts to the room it belongs to.

## Sources

1. [Receptacle outlets and spacing rules](https://open-exam-prep.com/study-guides/icc-electrical-plans-examiner/branch-circuits/receptacle-layouts-spacing), a study guide that lists the sections.
2. [Receptacles in dwellings](https://ecmweb.com/national-electrical-code/code-basics/article/20901808/receptacles-in-dwellings), EC&M; [required outlets](https://open-exam-prep.com/study-guides/icc-commercial-electrical/wiring-methods-distribution/required-outlets).
3. [Overcurrent device limitations](https://www.ecmweb.com/national-electrical-code/qa/article/20897404/code-qa-overcurrent-device-limitations), EC&M.
4. The 30 x 36 in figure is commonly quoted; no source for it was opened.
5. [Bored holes](https://www.ecmag.com/magazine/articles/article-detail/residential-protection-bored-holes-preventing-physical-damage-wiring-dwelling-units), Electrical Contractor.
6. [Drain slope, IRC 2021](https://www.jaspector.com/codes/irc-2021/ch30-sanitary-drainage/drain-pipe-slope-code/); [JLC field guide: drains](https://www.jlconline.com/how-to/plumbing/drains/drains-field-guide). Sources disagree on 3 in pipes; many plumbers use 1/4 in per foot there too.
7. [Trap to vent, IRC 2021](https://www.jaspector.com/codes/irc-2021/ch31-vents/trap-arm-distance-vent/); [air admittance valves](https://www.iccsafe.org/wp-content/uploads/19-17449_CodeNotes_Air-admittanceValve_FINAL_HIRES.pdf), ICC.
8. Outdoor, garage, laundry and clothes closet rules (210.52(E), (F), (G), 240.24(D)), GFCI and AFCI places, load figures and wire resistance are from general knowledge; no page was opened for them.

Most of these were read as search results, not in full; only 1 was opened.
