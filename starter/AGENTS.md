# VRChat world: rules for agents

Unity **2022.3.22f1**, VRChat Worlds SDK **3.10.7**, UdonSharp, Windows PC + Quest. Never upgrade Unity: VRChat will not load the result. Unity's own agent tools (Unity CLI, Pipeline, built-in MCP) need Unity 6 and do not apply here.

What this world is for: **(write two sentences here before anything else)**

## Check your work
```bash
bash check.sh quick   # 1 to 2 minutes: program assets + UdonSharp compile
bash check.sh         # adds: build the scene, play it in ClientSim, build for Quest; about 4 minutes
```
Run it in Git Bash with this project closed in Unity. Done means `ALL PASS`, and that you have **looked at** `Logs/smoke.jpg`. Show the output, do not say "should work". Extend `WorldStarter.Smoke` with every feature: a check that only a real player's input can pass.

## Where things go
- `Assets/World/Scripts`: UdonSharp behaviours, one class per file, file name = class name.
- `Assets/Editor/WorldStarter.cs`: writes the scene by code. Change the scene **here** and rebuild it. Never edit `.unity`, `.prefab` or `.asset` files as text. Let Unity write `.meta` files, and commit them.
- `Logs/`, `Library/`, `Temp/`, `Builds/` stay out of git. Source only, no big files.

## UdonSharp is not C#
- No `List<T>`, LINQ, async, try/catch, generics of your own, interfaces, delegates or static fields. Arrays and plain loops work.
- Every new script needs a program asset. `check.sh` makes it. A compile without it says "clean" and has not looked at your script: compare the number of program assets.
- Udon is slow, and a Quest is several times slower than a PC. No heavy work in `Update`; spread it over frames.
- Networking: only an object's owner writes its synced fields. `Networking.SetOwner`, change, `RequestSerialization()`. Late joiners get synced fields, not past events. Everything not synced exists for one player only, which is right for menus and pointers.

## Input and interface
- ClientSim is not VRChat. It passes things that fail in the real client. We lost a day to a menu that worked in ClientSim and not for a real player.
- Every function must work with trigger and grip alone. Keys and the scroll wheel are extras on desktop.
- Players type in chat: raw key input can arrive then.
- Say what happened where the player is looking. A press that does nothing and says nothing is a bug.
- Hand-written shaders need the instancing and stereo macros, or they draw in one eye.

## Traps
- One Unity per project at a time. A second one fails with "another Unity instance is running".
- Never add `-quit` to `ProjectChecks.CompileUdon` or `WorldStarter.Smoke`; they exit by themselves.
- The first compile after adding files may print errors for types it finds a second later. Trust Unity's exit code.
- `vpm new` needs a full path, or the Creator Companion drops projects from its list. Templates must end in "2022".
- Do not start two *first* imports together; they share a package cache.

## Never without the owner saying so
Upload to VRChat, make a world public, sign in anywhere, push to GitHub, force-push, install software. The owner signs in; agents never handle passwords. Uploads are private by default.
