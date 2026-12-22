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

The SDK's own Udon VM, hosted by .NET on Intel(R) Core(TM) i7-4790K CPU @ 4.00GHz, in processor time. The game runs the same VM inside Unity, and a Quest is several times slower, so read these as proportions, not promises.

```
flow two-storey level 1, cold start: 1617 cells, 147 sweeps, 831 steps, 1290 ms on the VM, longest step 9.8 ms
flow two-storey level 1, after moving a wall 100 mm: 1617 cells, 44 sweeps, 276 steps, 414 ms on the VM, longest step 6.1 ms
flow two-storey level 2, cold start: 1565 cells, 212 sweeps, 1146 steps, 1122 ms on the VM, longest step 6.9 ms
flow two-storey level 2, after moving a wall 100 mm: 1565 cells, 50 sweeps, 300 steps, 291 ms on the VM, longest step 6.3 ms
2696 calls compared field by field, 0 differences
  DoApply          43 calls   average     0.32   worst     1.91
  DoAudit           1 calls   average    32.98   worst    32.98
  DoBegin           3 calls   average     0.90   worst     2.26
  DoBoxes           1 calls   average    18.65   worst    18.65
  DoCommand         7 calls   average     4.11   worst     4.37
  DoFrame          19 calls   average     3.16   worst     5.13
  DoOpsBytes        2 calls   average     0.14   worst     0.14
  DoPack            1 calls   average    19.36   worst    19.36
  DoRush            1 calls   average     0.38   worst     0.38
  DoStep         2552 calls   average     1.22   worst     9.77
  DoText            1 calls   average    46.44   worst    46.44
  DoTools          29 calls   average     4.17   worst     7.97
  DoUnpack          1 calls   average    30.38   worst    30.38
  DoWallBoxes      19 calls   average     0.50   worst     0.65
flow hexagon level 1, cold start: 669 cells, 89 sweeps, 219 steps, 360 ms on the VM, longest step 3.2 ms
flow hexagon level 1, after moving a wall 100 mm: 669 cells, 38 sweeps, 105 steps, 146 ms on the VM, longest step 2.4 ms
431 calls compared field by field, 0 differences
  DoApply          41 calls   average     0.11   worst     0.29
  DoAudit           1 calls   average     2.55   worst     2.55
  DoBegin           1 calls   average     0.04   worst     0.04
  DoBoxes           1 calls   average     2.76   worst     2.76
  DoCommand         1 calls   average     0.57   worst     0.57
  DoFrame           7 calls   average     1.09   worst     1.35
  DoOpsBytes        1 calls   average     0.15   worst     0.15
  DoPack            1 calls   average     1.37   worst     1.37
  DoStep          323 calls   average     1.56   worst     3.18
  DoText            1 calls   average     3.73   worst     3.73
  DoTools          29 calls   average     0.89   worst     1.65
  DoUnpack          1 calls   average     2.02   worst     2.02
  DoWallBoxes       7 calls   average     0.12   worst     0.14
```

## Sync

The real `HBHouse.cs`, several players, a pretend network.

```
ok    steady network: 60 of 60 sessions end with one house; 120 actions, 407 events (0 lost), 10 snapshots, 156 KB a session
ok    late joiners: 60 of 60 sessions end with one house; 120 actions, 553 events (0 lost), 10 snapshots, 243 KB a session
ok    owner leaves in the middle: 60 of 60 sessions end with one house; 120 actions, 425 events (5 lost), 11 snapshots, 179 KB a session
ok    one event in ten lost, owner leaves: 60 of 60 sessions end with one house; 120 actions, 395 events (43 lost), 11 snapshots, 176 KB a session
ok    all of that and houses loaded: 60 of 60 sessions end with one house; 120 actions, 396 events (43 lost), 13 snapshots, 204 KB a session
36000 actions, 1229 refused by the rules or as stale undo; longest time to agree 2.3 s
ok    undo after someone else's change: refused, "Cannot undo: someone changed it since."
ok    own undo and redo
ok    an impostor's announcements are ignored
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
cut list: 220 pieces, same as BTLx
DXF AC1009: 100 entities, 0 errors, wall area 3.909 m2, layout says 3.909 m2
== two-storey
  20 walls, 49 panels, 835 members
  NOT ENGINEERED - NOT FOR CONSTRUCTION WITHOUT REVIEW BY A QUALIFIED PROFESSIONAL
BTLx schema 2.3.1: valid
888 pieces placed, 0 collisions
31 openings, 0 blocked
20 walls, widest gap between uprights 406 mm
cut list: 888 pieces, same as BTLx
DXF AC1009: 616 entities, 0 errors, wall area 14.741 m2, layout says 14.741 m2
```
