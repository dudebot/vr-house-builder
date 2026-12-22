# Can this be a VRChat world?

Yes, with three design rules that follow from VRChat's limits:

1. **Send edits, not houses.** A whole house is small, but not small enough to send on every change.
2. **Spread work over frames.** Udon is far slower than C#.
3. **Leave by text.** A world cannot send data anywhere. A house gets out through a text field or the PC log.

Sources are VRChat's creator docs, read on 2026-12-21, and the Worlds SDK 3.10.7. Sizes and timings of this project are in [MEASURED.md](MEASURED.md).

## Objects at run time

- `Instantiate` works, but [the copies are local to each client](https://creators.vrchat.com/worlds/udon/udonsharp/#instantiating-objects). For shared objects the docs point to object pools.
- So the house is **data**. Every client draws it from the same table with its own pool of cubes and cylinders. No drawn object is networked.

## Sync

From [Network specs](https://creators.vrchat.com/worlds/udon/networking/network-details) and [Network events](https://creators.vrchat.com/worlds/udon/networking/events):

| Limit | Value | What it means here |
|---|---|---|
| Udon, outgoing | about 11 KB a second | a packed house takes a noticeable part of a second, too much to send on every edit |
| Manual sync | 280,496 bytes at a time | a house uses a small share |
| Continuous sync | about 200 bytes at a time | no use for a layout |
| One network event | 16 KB, split above 1 KB | an edit fits easily; so does a whole house, once in a while |
| Event order | kept per sender, not between senders | one player has to number the edits |

**Chosen:** the object's owner is the referee. Players send edits to the owner, who checks, numbers and announces them. A packed snapshot in a synced `byte[]` follows shortly after. Late joiners get it automatically, and anyone who missed an edit loads it. When the owner leaves, VRChat picks another; the new owner starts a new *baseline* so two histories cannot be confused.

When that happens the others send it the house as they have it, and it carries on from the furthest copy. An accepted edit is lost only if nobody else received it. Everyone still ends up with the same house.

Three more rules keep players out of each other's way:

- An edit says which house it was meant for and what it expects to find. If either has changed, it is refused with a reason.
- Undo reverses only your own edits, and only while nobody has built on them.
- Loading, clearing or restoring a whole house needs the owner: the player who has been there longest. Others ask, and the owner presses *Allow a load*.

## Saving

[Persistence](https://creators.vrchat.com/worlds/udon/persistence/) gives each player 100 KB of PlayerData per world, compressed. It follows the account across devices. Two consequences:

- Changing any value [sends all of that player's data](https://creators.vrchat.com/worlds/udon/persistence/player-data), so the world saves on a button press, not continuously. There are three slots.
- **It is the bridge from Quest to PC:** save in the headset, join the same world on a PC with the same account, load, export there.

## Getting a layout out

| Way | Works? | Notes |
|---|---|---|
| Text field, select and copy | on a PC | the menu's *Show code* button. The docs do not promise that copying works inside the game; try it first |
| VRChat log file | on a PC | *Write to log*, then `hb unpack`. The log is in [`AppData\LocalLow\VRChat\VRChat`](https://creators.vrchat.com/worlds/udon/debugging-udon-projects). By default it leaves out Udon detail; start VRChat with `--enable-udon-debug-logging` if the lines are missing |
| Another player's PC | yes, by either way above | everyone holds the whole house, so any PC player in the instance can export it |
| Sending to a web server | no | a [`VRCUrl` can only be built in the editor](https://creators.vrchat.com/worlds/udon/external-urls), so the world cannot put data in an address |
| QR code in the world | possible, not built | would give Quest players a way out without a PC |

Getting one **in** is easier: paste the code, or type an address that serves it. [String loading](https://creators.vrchat.com/worlds/udon/string-loading) allows one download every five seconds, from GitHub Pages, Gist, Pastebin and a few others unless the player allows untrusted addresses.

## Quest

From [Quest content optimization](https://creators.vrchat.com/platforms/android/quest-content-optimization) and [limitations](https://creators.vrchat.com/platforms/android/quest-content-limitations):

- 100 MB per world after compression. This world has almost no textures.
- About 250,000 triangles for the world. A cube has 12, so a house of boxes stays far below.
- Few materials, GPU instancing on, no real-time lights, no post processing. Hence the flat shader and one material per kind of part.
- X-ray studs are drawn only for the walls near you. A whole house of studs is too many objects for a headset.
- `VRCGraphics.Blit` could move the flow to the GPU, but on Quest it needs special care. The flow is light enough to stay in Udon.

Quest controllers are enough: grip holds the tool, trigger acts, right stick turns furniture, a menu does the rest.

## What UdonSharp cannot express

[The docs](https://creators.vrchat.com/worlds/udon/udonsharp/) say no generic classes, no `List<T>` or `Dictionary<K,V>` (arrays and VRChat's own data containers only) and no interfaces, and that Udon runs 200 to 1000 times slower than C#. Static methods, constants and arrays work.

So everything in `unity/Assets/HouseBuilder/Core` is static methods over `int[]`, `byte[]` and `double[]`. Grid kinds are chosen by a number instead of an interface. What this buys:

- **One source, three places.** The same files run in the world, in the command line tool and, translated to JavaScript, in the browser.
- **Proof without Unity.** `tools/udoncheck` hosts the SDK's UdonSharp compiler and Udon VM in plain .NET. The world's code is compiled and run there, and every result is compared with C#.

## Decided against

- **Synced objects per wall:** hundreds of networked objects for data that packs into a few kilobytes.
- **Ownership per editor:** two people editing at once would fight over it and lose edits.
- **JSON inside the world:** bigger and slower than the packed form. JSON is made outside.
- **Unity 6:** the SDK for it is still in beta. The world targets Unity 2022.3.22f1 and SDK 3.10.7.
