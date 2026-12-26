# The house code

The text that carries a house between the web page and VRChat, in `Core/HBCode.cs`. The same file runs in Udon, .NET and JavaScript, so both sides always speak the same version. `HBPack` is something else: the bytes for sync and saving, quick to make and with every id kept.

    HB3.ggHnUFd1DObdF1A1FTMkFs1xyw9Q...

`HB3.` says what it is and which version, the rest is base64url: 6 bits a character, no padding.

| House | Records | Code | With every drawn line | `HBPack` as text |
|---|---|---|---|---|
| Example, two storeys | 455 (92 without drawn lines) | 240 | 1891 | about 9400 |
| Bad luck house | 64 | 216 | 216 | |
| Hexagon cabin | 20 | 85 | 85 | |
| 4000 random houses, some at a slant | 107 on average | 456 on average, 1689 at most | about 3300 with wiring | |

## What is in it

- **Not in it:** ids (records come back numbered in the order below), revision, name of the house.
- **Wiring and pipes that `HBServices` drew** are left out. Two bits (`HBSchema.WANTS`) ask the other side to draw them again; in the world the referee does that by itself, once. They may come out a little differently when the two sides have different versions of `HBServices`. `hb code IN OUT exact`, and the log in the world, write every line. Parts placed by hand are always in.
- **Order:** grid, north, wants; levels; walls by level; openings, along each wall from its start; stairs; floors; furniture by level and type; wiring; pipes; room tags; a check sum of 24 bits over the finished house.

## How it gets short

Every value is guessed first, and a yes or no says whether the guess was right. An adaptive binary range coder writes those: each question has its own memory of how it was answered so far, and an answer that has always been the same costs next to nothing. The guesses:

- **Levels:** stand on the one below and are as high.
- **Walls:** repeat a wall of the level below; else start where the last one ended, run along x or y, and use coordinates other walls used.
- **Openings:** repeat the one in the wall below; else a usual size, in the middle of the wall or at a multiple of the grid, 50 or 10 mm between the last opening and the end of the wall.
- **Furniture:** a size out of the catalogue, back to a wall with the 15 mm that `HBPlace` leaves, in line with or touching another piece.
- **Lines:** move along one axis, between coordinates used before.

What no guess covers is written as a plain number, so every house the rules allow survives exactly.

## Reading

`HBCode.Read` finds `HB3.` in any text around it and skips spaces, line breaks, quotes and marks. Phones turn `--` into a long dash; it reads as two hyphens. The last characters are chosen so that text after the code does no harm. A code that is cut off, changed or too big for the table is refused and the table stays as it was. Text without `HB3.` is tried as the older bare `HBPack` text.

## Changing it

The order of the calls and all numbers in the guesses are the format. A change needs a new `PREFIX`, or codes people saved turn into "not a complete house code". Part of the format, though they live elsewhere: `HBSchema.FurnitureSize`, `HBCatalog.PresetSize` (append only) and the numbers of types and uses. `hb codetest N` writes and reads random houses, damages codes, and reads three kept ones; `checks/parity.sh` compares C# and JavaScript.

Cost: about 1850 coded bits for the example house and 15700 with every line, each some 60 simple operations. That is an estimated few hundredths of a second in Udon for the short form and up to about half a second for the long one; not measured in VRChat.
