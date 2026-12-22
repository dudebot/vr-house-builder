# Plan

*Written before the work, then corrected after an outside review. What was decided along the way is in [docs/DECISIONS.md](docs/DECISIONS.md).*

Goal: the part of the VRChat house builder that needs no Unity, plus a Unity folder the PC session only has to open.

## Facts that shape it (sources in docs/FEASIBILITY.md)
- Udon sends about 11 KB/s; manual sync tops out at 280,496 bytes; a network event carries at most 16 KB and is split above 1 KB.
- PlayerData is 100 KB per player per world, compressed, and follows the account between Quest and PC.
- A VRCUrl cannot be built at run time, so a world cannot send data to a web server. Text on screen and the PC log are the ways out.
- `Instantiate` is local to each client. UdonSharp has static methods and arrays, but no generic collections, interfaces or plain classes. Udon runs 200x to 1000x slower than C#.
- BotBuilt's patent names PDF and DWG as plan inputs. BTLx has a public XML schema.

## Architecture
1. **One kernel, three hosts.** All rules live in static C# methods over `int[]`, `byte[]` and `double[]`, in the subset UdonSharp accepts. The same files are compiled by UdonSharp (world), by .NET (CLI, checks) and are translated to JavaScript by a small Roslyn tool (browser). No hand port. `double` everywhere so C# and JavaScript agree bit for bit.
2. **Everything is a record.** One `int[]` table: header, then fixed-stride records (level, wall, opening, floor, stair, furniture, electrical, plumbing). Integer millimetres.
3. **Every edit is a transaction of put and delete.** Undo is the reverse transaction and is refused if someone else changed the record since.
4. **Owner-authoritative sync.** Editors send a small edit to the owner; the owner validates, numbers and broadcasts it; a packed snapshot with the same revision serves late joiners and anyone who missed one.
5. **Flow.** Easiest walks from the front door on a 250 mm cell grid, walls block links between cells (so thin and angled walls do not leak), in time slices; then 29 named feng shui rules (docs/FLOW.md).
6. **Framing.** Also in the kernel, so x-ray can show studs in the world. Exporters (PDF, DXF, BTLx, CSV) are desktop C#.
7. **Drawing.** Pooled unit cubes with shared materials in Unity; the same box list in three.js.

## Order and proof
| Step | Proof |
|---|---|
| Kernel, JSON, CLI | CLI commands on a generated two-storey house of about 200 m², bytes measured by the CLI |
| Udon check | compile the real `unity/` sources with the UdonSharp compiler from SDK 3.10.7 and run the kernel on the real Udon VM, both hosted in .NET outside Unity; compare results with C# |
| Browser | same layout gives identical bytes, flow and studs in C# and JavaScript; headless screenshots of place, remove, flow, x-ray |
| Sync | simulated owner, clients, late joiner, dropped events, owner leaving |
| Export | BTLx validated against the published schema; PDF rasterised and looked at; DXF read back by an independent reader; members summed against wall lengths |
| Unity folder | compiled as above; editor script type-checked as far as assemblies allow; opened by a separate session on a Windows PC |

VRChat SDK and Unity assemblies are downloaded to a cache by a script and never committed.

## Not in scope
Structural engineering, code compliance, roof framing, QR export, uploading the world.

## What the review of this plan changed
- Each owner starts a new baseline, so two histories cannot carry the same number.
- Only the owner's announcements count; the sender is checked.
- Saving has explicit slots and an explicit load; nothing is restored over a running session by itself.
- The way from a Quest to JSON is built and tested end to end, not only described.
- The Udon compiler and VM host was tried first, before anything depended on it.
