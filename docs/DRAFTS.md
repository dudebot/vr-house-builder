# Air, warmth and draughts

`HBDraft` works out where air comes in, moves and leaves, how warm every room gets, and where somebody would feel a draught. The web editor draws it over the plan. Unlike the [feng shui overlay](FLOW.md) this is real, if simplified, building physics.

**It is a sketch-level estimate, for comparing one plan with another.** It is not a heating load calculation (Manual J, EN 12831), not a code check and not a flow simulation (CFD). Do not size a heater, a fan or a chimney by it.

## The model

1. **Rooms.** Walls cut the links of a cell grid (150 mm, coarser for very large houses). Outdoors is filled first, from the edge of the plan; what is left hangs together in rooms. Each room is one body of air with one temperature. Walls lower than three quarters of the storey do not close a room.
2. **Openings.** Every way for air is a link: doors, windows, open doorways, stair holes, cracks in outer walls and in the ceiling, cracks round shut windows and doors, the gap under a shut inner door, fans, a flue. An open one is cut into 8 slices one above the other, so cold air can come in below while warm air leaves above.
3. **What drives the air.** Wind presses on the side it meets and sucks at the others. Warm air is lighter, so a warm house pulls in air below and loses it above.
4. **Flows.** Newton's method finds the pressures at which every room gets as much air as it loses. The flow through every link grows with pressure, so there is exactly one answer; a line search makes sure it is reached.
5. **Warmth.** What each room gains (sun, people, heaters, warmer rooms) equals what it loses (walls, glass, roof, ground, cold air). Then the flows are worked out again with the new temperatures, until they change by less than 0.01 degrees.
6. **What if.** Four more questions with the same temperatures: fans on with all shut (how hard do they pull?), inner doors shut for a night (carbon dioxide in the bedrooms), everything open in a breeze of at least 3 m/s at one temperature (is the house blown through?).
7. **Inside a room** air spreads between the openings like water in a flat pan (potential flow, every room solved on its cells). On top come the streams from open windows and doors, and the cold air that slides down a window.

Rooms take their use from the room tag, else from the furniture in them. Beds count as people: two in a wide one or a bunk bed.

## Numbers in it

"Memory" means a common engineering value written down from memory and not checked against the source for this project. Nothing here was checked against a measured house, or against CONTAM.

| What | Value | Origin |
|---|---|---|
| Discharge of an opening | 0.6 | usual for sharp edges; memory |
| Cracks | flow goes with pressure to the power 21/32 = 0.656 | 0.65 is usual; this one needs only square roots, so every host gets the same bits |
| Open window | half of its area | a sash; own choice |
| Leaks at 50 Pa: outer wall and ceiling, m³/h per m² | 12, 6, 2.2, 0.45 | own choice, so that a house comes out near 15, 7, 3 and 0.6 air changes at 50 Pa |
| Leaks round windows and doors, m³/h per m | 8, 4, 1.5, 0.3 | the same |
| Gap under a shut inner door | 10 mm, and 1.5 mm round the rest | own choice |
| Wind pressure share, wind at 0, 45, 90, 135, 180 degrees to the wall | open 0.7, 0.35, -0.5, -0.4, -0.2; some shelter 0.4, 0.1, -0.3, -0.35, -0.2; sheltered 0.2, 0.05, -0.25, -0.3, -0.25 | tables for low houses with a square plan, as spread by the AIVC; memory, a search did not find the table again |
| Chimney top | -0.5, whatever the wind | own choice |
| Gusts at an open window | at least half the area x sqrt(0.001 wind² + 0.0035 height x dT + 0.01) | de Gids and Phaff 1982; memory |
| Exchange through a stair hole, warm below cold | 0.055 x sqrt(g D⁵ dT/T) | Epstein 1988; memory, for small openings: a stair hole is a stretch |
| Air stirred through an open doorway in still air | 0.05 m/s through half of it | own choice |
| U-values, W/m²K, four levels: wall | 1.7, 0.6, 0.34, 0.13 | typical; the third is near US code for a cool climate; memory |
| window / door | 5, 2.8, 1.7, 0.8 / 3, 2.2, 1.8, 0.8 | the same |
| roof / ground floor | 2, 0.35, 0.15, 0.1 / 0.8, 0.5, 0.3, 0.13 | the same; the ground is one temperature |
| Inner walls and floors between storeys | 2 and 1.5 W/m²K | memory |
| Sun let in, frame taken off | 0.6, 0.52, 0.38 of what falls on it | typical glass |
| Clear sky | 1000 s/(s + 0.13) W/m², s the sine of the sun's height; 12 % of it from the sky, 20 % of the ground's light back | own curve, about right |
| People, light, appliances | 5 W/m², times a setting | typical |
| Fans | bath 90 m³/h, hood 350 m³/h, nothing at 150 Pa | usual sizes |
| Flue | 0.05 m², 0.003 with the damper shut, 1.5 m above the top ceiling, 120 °C when burning | own choice |
| Radiator | 2 kW per m² of face; furnace 15 kW, heat pump 8 kW for the whole house; fireplace 4 kW in its room, when other heaters are in the plan | rough |
| Cold air below a window | 0.055 sqrt(H dT) m/s at its foot; 0.095 sqrt(H dT)/(x + 1.32) from 0.4 m; 0.028 sqrt(H dT) from 2 m | Heiselberg. His 0.055 was found again in [his report](https://vbn.aau.dk/ws/files/196966826/Draught_Risk_from_Cold_Vertical_Surfaces.pdf); the other two are memory |
| Stream from an opening | keeps its speed for 4 x the root of its area, then slows with distance | shape of a free jet; the 4 is an own choice |
| Asleep | 12 litres of CO₂ an hour a person, outdoors 420 ppm | memory |
| Coldest day | losses through walls, plus leaks at 1/20 of those at 50 Pa; sun and people not counted, garages and closets counted as warm | rule of thumb |

**Draught risk** is the share of people who would complain, after ISO 7730: (34 - t)(v - 0.05)^0.62 (0.37 v Tu + 3.14), t the air in degrees, v its speed in m/s. Simplified: turbulence Tu is always 40 %, the power is 5/8, and speed is the mean one from step 7. The formula is meant for about 20 to 26 °C and up to 0.5 m/s; outside that it only shows more or less. It was written down from memory; the standard itself was not read. A piece of furniture gets the value of its worst quarter: from 15 % a note, from 20 % a warning, from 30 % bad.

**Carbon dioxide** is one long step of eight hours from outdoor air. That is right for a room without fresh air and for one with plenty, and a little low in between.

## What it finds

Bed or seat in a draught, and which window or door it comes from; cold room; hot room; air that hardly moves; no cross ventilation; no window; bedroom stuffy by morning; stair that works like a chimney; front door straight into a room; radiator not under the cold window; fans that pull more than the house lets in; smoke coming back; leaky house; floor without walls. And what works: cross ventilation and by which windows, a radiator that stops the cold air, a front hall, no draught anywhere. Each has a sentence on what to change.

## What it leaves out

- Time: everything is steady. No warm-up, no walls that store warmth, no gusts. A hot afternoon in a heavy house is cooler than shown.
- Height in a room: one temperature from floor to ceiling, so a stove or a high ceiling is not seen. Radiant cold from glass is not counted either.
- Furniture, curtains and people do not stand in the way of air.
- Ducts, grilles and balanced ventilation. A furnace only warms.
- The shape of the house in the wind: an inner corner of an L counts like any wall. Trees and neighbours are one setting. Eaves and balconies give no shade.
- Moisture, cooling by evaporation, smoke.
- An unheated attic is still air at outdoor temperature.
- Areas are measured on cells to the middle of the walls: a few per cent off, more for small stair holes.

## Checks

`./hb drafttest` (about a second): two windows in series and the chimney effect against their formulas, an open door with cold and warm air against its own, the neutral height, a sealed box, heating of a closed box by hand, a house alike left and right, turning north together with the wind, more wind means more air, small plans with one fault each, and 400 random houses in random weather: all settle, every room gets as much air as it loses, warmth in equals warmth out, small steps give the same numbers.

`./hb draft LAYOUT.json [summer] [all] [out=-5] [wind=4] [from=270] [windows=1] [id=12] ...` prints a house; `id` opens or shuts one opening, a wrong name lists the settings. `checks/parity.sh` compares C# and JavaScript bit for bit. `node web/test/draft.mjs` tries the overlay and leaves pictures in `out/draft`.

It takes about 5 to 25 ms for the example house in a browser. In Udon it was not tried: `Step` takes a budget, but one row of the equations, or one pass over all links, is its smallest piece.
