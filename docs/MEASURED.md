# Measured

Written by `checks/measure.sh` on 2026-12-22. Run it again after changing the kernel.

## Size of a house

The sample is a two-storey house with furniture, wiring and plumbing, close to 200 m² of floor.

```
Example house: 455 records
  levels     2
  walls      18
  openings   28
  floors     3
  stairs     1
  furniture  40
  electrical 266
  plumbing   97
  floor area 211.8 m2
  packed 6993 bytes (15.4 a record; as plain int[] 21840)
  deflated 3105 bytes
  share of the 280496 byte manual sync limit 2.5 %, of the 100 KB save limit 7.0 %, time on an 11 KB/s link 0.64 s
  as text to copy 9324 characters
  advice: none
```

```
455 records from 62 edits, average edit 26.1 bytes, largest 472
```

## Cost in Udon

The SDK's own Udon VM, hosted by .NET on 12th Gen Intel(R) Core(TM) i7-12700K, in processor time. The game runs the same VM inside Unity, and a headset will be slower than this machine, so read these as proportions, not promises.

Not run on this machine.

## Sync

The real `HBHouse.cs`, several players, a pretend network.

```
ok    steady network: 60 of 60 sessions end with one house; 120 actions, 394 events (0 lost), 10 snapshots, 242 KB a session
ok    late joiners: 60 of 60 sessions end with one house; 120 actions, 544 events (0 lost), 11 snapshots, 382 KB a session
ok    owner leaves in the middle: 60 of 60 sessions end with one house; 120 actions, 417 events (5 lost), 9 snapshots, 309 KB a session
ok    one event in ten lost, owner leaves: 60 of 60 sessions end with one house; 120 actions, 391 events (43 lost), 10 snapshots, 320 KB a session, 2 lost an accepted edit
ok    all of that and houses loaded: 60 of 60 sessions end with one house; 120 actions, 387 events (42 lost), 11 snapshots, 344 KB a session, 2 lost an accepted edit
36000 actions, 12003 refused by the rules or as stale undo; longest time to agree 2.5 s
ok    undo after someone else's change: refused, "Can't undo: someone changed it since."
ok    own undo and redo
ok    an impostor's announcements are ignored
ok    a visitor cannot wipe the house; the referee can allow it and get the old one back 
ok    undo from the last house does nothing to this one, even where the ids would fit "Nothing of yours to undo."
ok    an edit still on its way when the house is replaced is refused "The house was just replaced."
ok    two walls moved at once: floor and walls stay together "Someone else changed that."
ok    undo pressed twice at once costs no history 
ok    undo right after an edit reverses the right steps 
ok    a group is one step for undo and redo "Undone: wiring."
ok    a player who inherits before the house arrived gets it from the others 
ok    refused batches use up no ids, and an id never changes kind 
ok    a snapshot that arrives before Start is not lost 
ok    a wall cannot be turned into a level 
ok    the house read back from the log is the house in the world
```

## Export

Not run on this machine.
