# Measured

Written by `checks/measure.sh` on 2026-12-22. Run it again after changing the kernel.

## Size of a house

The sample is a two-storey house with furniture, wiring and plumbing, close to 200 m² of floor.

```
Two-storey sample: 295 records
  levels     2
  walls      20
  openings   31
  floors     3
  stairs     1
  furniture  27
  electrical 159
  plumbing   52
  floor area 196.6 m2
  packed 4440 bytes (15.1 a record; as plain int[] 14160)
  deflated 1892 bytes
  share of the 280496 byte manual sync limit 1.6 %, of the 100 KB save limit 4.4 %, time on an 11 KB/s link 0.40 s
  as text to copy 5920 characters
  advice: 
    #8: wall end does not meet another wall
```

```
295 records from 213 edits, average edit 24.2 bytes, largest 71
```

## Cost in Udon

The SDK's own Udon VM, hosted by .NET on Intel(R) Core(TM) i7-4790K CPU @ 4.00GHz, in processor time. The game runs the same VM inside Unity, and a headset will be slower than this machine, so read these as proportions, not promises.

```
flow two-storey level 1, cold start: 1617 cells, 147 sweeps, 835 steps, 1381 ms on the VM, longest step 6.9 ms
flow two-storey level 1, after moving a wall 100 mm: 1617 cells, 44 sweeps, 280 steps, 390 ms on the VM, longest step 5.7 ms
flow two-storey level 2, cold start: 1565 cells, 212 sweeps, 1150 steps, 1629 ms on the VM, longest step 3.5 ms
flow two-storey level 2, after moving a wall 100 mm: 1565 cells, 50 sweeps, 304 steps, 417 ms on the VM, longest step 4.4 ms
2712 calls compared field by field, 0 differences
  DoApply          43 calls   average     0.47   worst     1.73
  DoAudit           1 calls   average    53.10   worst    53.10
  DoBegin           3 calls   average     0.67   worst     1.51
  DoBoxes           1 calls   average    30.86   worst    30.86
  DoCommand         7 calls   average     6.26   worst     6.59
  DoFrame          19 calls   average     7.47   worst    11.29
  DoOpsBytes        2 calls   average     0.16   worst     0.17
  DoPack            1 calls   average    29.42   worst    29.42
  DoRush            1 calls   average     0.64   worst     0.64
  DoStep         2568 calls   average     1.48   worst     6.88
  DoText            1 calls   average    61.73   worst    61.73
  DoTools          29 calls   average     6.09   worst    10.03
  DoUnpack          1 calls   average    47.11   worst    47.11
  DoWallBoxes      19 calls   average     0.80   worst     1.04
flow hexagon level 1, cold start: 669 cells, 89 sweeps, 220 steps, 450 ms on the VM, longest step 3.0 ms
flow hexagon level 1, after moving a wall 100 mm: 669 cells, 38 sweeps, 106 steps, 201 ms on the VM, longest step 3.3 ms
433 calls compared field by field, 0 differences
  DoApply          41 calls   average     0.14   worst     0.37
  DoAudit           1 calls   average     2.24   worst     2.24
  DoBegin           1 calls   average     0.05   worst     0.05
  DoBoxes           1 calls   average     3.03   worst     3.03
  DoCommand         1 calls   average     0.66   worst     0.66
  DoFrame           7 calls   average     1.63   worst     2.08
  DoOpsBytes        1 calls   average     0.18   worst     0.18
  DoPack            1 calls   average     1.25   worst     1.25
  DoStep          325 calls   average     1.99   worst     3.28
  DoText            1 calls   average     3.22   worst     3.22
  DoTools          29 calls   average     1.26   worst     2.43
  DoUnpack          1 calls   average     2.12   worst     2.12
  DoWallBoxes       7 calls   average     0.13   worst     0.16
```

## Sync

The real `HBHouse.cs`, several players, a pretend network.

```
ok    steady network: 60 of 60 sessions end with one house; 120 actions, 406 events (0 lost), 10 snapshots, 158 KB a session
ok    late joiners: 60 of 60 sessions end with one house; 120 actions, 553 events (0 lost), 11 snapshots, 251 KB a session
ok    owner leaves in the middle: 60 of 60 sessions end with one house; 120 actions, 509 events (5 lost), 10 snapshots, 207 KB a session
ok    one event in ten lost, owner leaves: 60 of 60 sessions end with one house; 120 actions, 427 events (46 lost), 10 snapshots, 208 KB a session
ok    all of that and houses loaded: 60 of 60 sessions end with one house; 120 actions, 408 events (45 lost), 12 snapshots, 229 KB a session
36000 actions, 5330 refused by the rules or as stale undo; longest time to agree 2.3 s
ok    undo after someone else's change: refused, "Cannot undo: someone changed it since."
ok    own undo and redo
ok    an impostor's announcements are ignored
ok    a visitor cannot wipe the house; the referee can allow it and get the old one back 
ok    undo from the last house does nothing to this one, even where the ids would fit "Nothing of yours to undo."
ok    an edit still on its way when the house is replaced is refused "Not placed: the house was replaced meanwhile."
ok    two walls moved at once: floor and walls stay together "Not placed: someone changed it since."
ok    undo pressed twice at once costs no history 
ok    a snapshot that arrives before Start is not lost 
ok    a wall cannot be turned into a level 
ok    the house read back from the log is the house in the world
```

## Export

```
== hexagon
  8 walls, 16 panels, 208 members
  NOT ENGINEERED - NOT FOR CONSTRUCTION WITHOUT REVIEW BY A QUALIFIED PROFESSIONAL
BTLx schema 2.3.1: valid
220 pieces placed, 0 collisions, 42 at corners that need a bevel
7 openings, 0 blocked
8 walls, widest gap between uprights 406 mm
16 wall ends meet another wall, 0 do not touch it
cut list: 220 pieces, same as BTLx
cutting plan: 89 boards give 220 pieces
plan.pdf: 3 pages, warning on each
panels.pdf: 16 pages, warning on each
DXF AC1009: 100 entities, 0 errors, wall area 3.909 m2, layout says 3.909 m2
DXF: 0 wall corners of the lowest level out of place
== two-storey
  20 walls, 49 panels, 835 members
  NOT ENGINEERED - NOT FOR CONSTRUCTION WITHOUT REVIEW BY A QUALIFIED PROFESSIONAL
BTLx schema 2.3.1: valid
888 pieces placed, 0 collisions
31 openings, 0 blocked
20 walls, widest gap between uprights 406 mm
39 wall ends meet another wall, 0 do not touch it
cut list: 888 pieces, same as BTLx
cutting plan: 375 boards give 888 pieces
plan.pdf: 4 pages, warning on each
panels.pdf: 49 pages, warning on each
DXF AC1009: 616 entities, 0 errors, wall area 14.741 m2, layout says 14.741 m2
DXF: 0 wall corners of the lowest level out of place
== joints
  18 walls, 35 panels, 461 members
  NOT ENGINEERED - NOT FOR CONSTRUCTION WITHOUT REVIEW BY A QUALIFIED PROFESSIONAL
BTLx schema 2.3.1: valid
477 pieces placed, 0 collisions
9 openings, 0 blocked
18 walls, widest gap between uprights 406 mm
25 wall ends meet another wall, 0 do not touch it
cut list: 477 pieces, same as BTLx
cutting plan: 226 boards give 477 pieces
plan.pdf: 4 pages, warning on each
panels.pdf: 35 pages, warning on each
DXF AC1009: 191 entities, 0 errors, wall area 13.104 m2, layout says 13.104 m2
DXF: 0 wall corners of the lowest level out of place
ok    60 walls across a room at different angles, 0 let the flow through (13764 cells looked at)
```
