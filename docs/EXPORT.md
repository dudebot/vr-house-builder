# Export for framers

> **NOT ENGINEERED. NOT FOR CONSTRUCTION WITHOUT REVIEW BY A QUALIFIED PROFESSIONAL.**
> Header sizes are placeholders chosen by width. Nothing here knows about loads, wind, earthquakes, soil, fire or your building code. Floors, roofs, sheathing, hold-downs and connections are not framed at all.

`./hb export house.json DIR` writes:

| File | For |
|---|---|
| `plan.pdf` | dimensioned plan of each level, wall and opening schedules |
| `plan.dxf` | the same plan for any CAD program, in mm, on named layers |
| `panels.pdf` | one sheet per panel: every member drawn, positions, cut list |
| `panels.btlx` | every piece with its size and place in the house, for timber machines |
| `cutlist.csv`, `stock.csv`, `cutting.csv` | pieces per panel, boards to buy, how to cut each board |

## What framers accept

| Who | Input | Source |
|---|---|---|
| BotBuilt | a 2D plan; its patent names **PDF** and **DWG**, and it works out the studs itself | [US 12,475,274](https://patents.google.com/patent/US12475274B2/en), [ProBuilder interview](https://www.probuilder.com/interview-brent-wadas) |
| Weinmann and other timber lines | **BTL/BTLx**, WUP | [AGACAD](https://docs.agacad.com/design-data-management-and-exchange/cnc-exporters/weinmann-btl/introduction) |
| Hundegger | BVX | [AGACAD](https://docs.agacad.com/design-data-management-and-exchange/cnc-exporters/hundegger-bvx/introduction) |
| MiTek | EHX | [Arkance](https://arkance.world/fr-en/products/be-smart/building/cnc-exporters-wood) |

BotBuilt publishes no file specification, and nobody there has been asked. The patent says what the method can read, not what the sales desk takes.

## Choices

- **PDF and DXF for the plan.** PDF is what BotBuilt's patent and every builder reads. DWG is a closed format; DXF is its open sibling and opens in the same programs.
- **BTLx for the pieces.** It is the one format here with a public schema, so the file can be checked. Version 2.3.1, not the newest one, because machine software lags behind. No machine software has opened these files.
- **Panels up to 12 ft**, a common size for trucks and hands. Seams keep clear of openings.
- **Studs 16 inches on centre.** 2x4 walls, or 2x6 from 150 mm finished thickness.
- **Corners:** the wall drawn first runs through, the other stops against it. A wall that meets the middle of another gets a stud each side to nail to. Walls that meet at other angles are flagged: their ends need a bevel cut on site.
- **Opening sizes are rough openings.** The framing leaves exactly that hole.

## How it is checked

`checks/export.py` reads the files back without using any of the code that wrote them. It validates the BTLx, places every piece in 3D and looks for wood in the same place, blocked openings and gaps between studs. It compares the cut list with the BTLx and opens the DXF in ezdxf. Results are in [MEASURED.md](MEASURED.md).
