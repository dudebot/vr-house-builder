using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HouseBuilder;
using UnityEngine;
using VRC.SDK3.UdonNetworkCalling;
using VRC.SDKBase;
using VRC.Udon;
using VRC.Udon.Common.Interfaces;

/// The parts for the second round of controls: the menu at a thing, starting empty,
/// the lock, the small faults, short drags, and beginners.
public static partial class HBTest
{
    static int Kind => HBTestPlayer.Var<int>(P.Hand, "kind", -1);
    static string Read => P.Tag.Replace("\n", " / ");
    static string Now => HBTestPlayer.Print(P.Table);
    static int At(int id) { return HBStore.Find(P.Table, id); }

    /// A part for something the world does not have yet ends here, by name.
    static void Known(string what, bool there) { Need("the world has " + what, there); }
    static bool HasVar(UdonBehaviour u, string name) { return u.TryGetProgramVariable(name, out object _); }

    static int HouseKind(string begins)
    {
        for (int i = 0; i < HBMenu.Kinds(HBMenu.T_HOUSE); i++) if (HBMenu.KindName(HBMenu.T_HOUSE, i).StartsWith(begins, StringComparison.OrdinalIgnoreCase)) return i;
        return -1;
    }

    /// One item of House, chosen as a player does.
    static IEnumerator HouseItem(string begins)
    {
        int k = HouseKind(begins);
        Known("the House item '" + begins + "'", k >= 0);
        if (P.VR)
        {
            yield return Tile(HBMenu.T_HOUSE);
            var s = Script(); yield return s.Play(new[] { "tile CMD_KIND " + k });
            Need("the tile '" + begins + "' can be pulled", s.Problem.Length == 0, s.Problem);
            yield break;
        }
        yield return Choose(HBMenu.T_HOUSE);
        for (int i = 0; i < 14 && Kind != k; i++) yield return P.Key(KeyCode.E);
        Need("E leads to '" + begins + "'", Tool == HBMenu.T_HOUSE && Kind == k, "tool " + Tool + ", kind " + Kind);
        yield return P.Pull(P.Plan(6, -1, 0));
    }

    /// An edit that arrives over the network and is not this player's own doing.
    static IEnumerator SomeoneDeletes(int id)
    {
        int[] ops = HBEdit.NewBatch(HBEdit.MAX_OPS); int[] t = P.Table;
        int code = HBRoom.Delete(t, ops, id);
        Need("someone else's edit is a good one", code == HBRules.OK, "code " + code);
        NetworkCalling.SendCustomNetworkEvent((IUdonEventReceiver)P.House, NetworkEventTarget.Owner, "RequestEdit", t[HBSchema.BASELINE], HBEdit.ToBytes(ops), new byte[0], 77 * 4);
        yield return HBTestPlayer.Until(() => At(id) < 0, 3);
        Need("and it arrived", At(id) < 0);
    }

    /// A tool by its number key or its tile.
    static IEnumerator Choose(int tool) { if (P.VR) yield return Tile(tool); else yield return P.Key(KeyCode.Alpha1 + tool); }

    // ---------------------------------------------------------------- the menu at a thing

    static string _stage; static int _wall, _door, _window, _piece, _stair;
    static readonly Vector3 OnWall = new Vector3(8, 2, 1.2f);

    static IEnumerator Stage()
    {
        yield return EmptyPlot();
        yield return Use("wall", "3 5 > 10 5"); yield return Use("wall", "3 2 > 10 2");
        yield return Use("door", "4 2 1.2");
        yield return Choose(HBMenu.T_WINDOW); yield return P.Pull(P.Plan(5.6f, 2, 1.4f)); yield return Wait(0.4f);
        yield return Use("furniture", "11.5 1"); yield return Wait(0.4f);
        yield return P.Stand(P.Plan(4, -2));
        yield return Choose(HBMenu.T_STAIRS); yield return P.Drag(new[] { P.Plan(1.2f, 1.5f), P.Plan(1.2f, 4.5f) }); yield return Wait(0.6f);
        yield return P.Stand(P.Plan(6, -3));
        yield return Use("build");
        int[] t = P.Table;
        int First(int kind, Func<int, bool> f) { return HBTestPlayer.Records(t, kind).Where(f).Select(o => t[o]).FirstOrDefault(); }
        _wall = First(HBSchema.K_WALL, o => t[o + 4] == 2000 && t[o + 6] == 2000);
        _door = First(HBSchema.K_OPENING, o => t[o + HBSchema.O_TYPE] != HBSchema.OP_WINDOW); _window = First(HBSchema.K_OPENING, o => t[o + HBSchema.O_TYPE] == HBSchema.OP_WINDOW);
        _piece = First(HBSchema.K_FURNITURE, o => true); _stair = First(HBSchema.K_STAIR, o => true);
        _stage = Now;
        Picture("stage");
        Need("two walls, a door, a window, a piece and a stair stand", P.Count(HBSchema.K_WALL) == 2 && _wall > 0 && _door > 0 && _window > 0 && _piece > 0 && _stair > 0,
            Walls() + ", door " + _door + ", window " + _window + ", piece " + _piece + ", stair " + _stair + "; " + Read);
    }

    static Vector3 SpotOf(string what)
    {
        int[] t = P.Table;
        if (what == "wall") return P.Plan(OnWall.x, OnWall.y, OnWall.z);
        if (what == "door") return P.Plan(4, 2, 1);
        if (what == "window") return P.Plan(5.6f, 2, 1.4f);
        if (what == "piece") { int o = At(_piece); return P.Plan(t[o + 3] / 1000f, t[o + 4] / 1000f, t[o + HBSchema.U_H] / 2000f); }
        int s = At(_stair); float d = t[s + HBSchema.S_DIR] * Mathf.Deg2Rad, along = t[s + HBSchema.S_RUN] / 1000f * 0.35f;
        return P.Plan(t[s + 3] / 1000f + Mathf.Cos(d) * along, t[s + 4] / 1000f + Mathf.Sin(d) * along, 1);
    }
    static int IdOf(string what) { return what == "wall" ? _wall : what == "door" ? _door : what == "window" ? _window : what == "piece" ? _piece : _stair; }

    static IEnumerator OpenMenu(string what, string why)
    {
        yield return P.Pull(SpotOf(what)); yield return Wait(0.25f);
        Need(why + ": a tap on the " + what + " opens the menu", P.MenuOpen, "state " + State + ", tool " + Tool + "; " + Read);
    }

    static IEnumerator PickTile(string tile, string why)
    {
        Vector3 at = P.Tap(tile);
        Need(why + ": the menu shows '" + HBTestPlayer.TapWord(tile) + "'", at != Vector3.zero, string.Join(", ", P.Showing()));
        yield return P.Aim(at); yield return HBTestPlayer.Frames(3);
        Need(why + ": aiming at the tile marks it", P.MenuHover == HBTestPlayer.TapNumber(tile), "marked " + P.MenuHover);
        Picture("menu-" + why.Replace(' ', '-'));
        yield return P.Pull(at); yield return Wait(0.5f);
    }

    /// The stage is as it was, or the rest would be tested on something else.
    static IEnumerator Back(string why, bool byUndo)
    {
        if (byUndo) { yield return Use("undo"); yield return Wait(0.3f); }
        Need(why + (byUndo ? ": one undo puts everything back" : ": nothing changed"), Now == _stage, Walls() + "; " + Read);
    }

    static IEnumerator Menu()
    {
        Known("a menu at a thing", P.HasTapMenu);
        yield return Stage();

        // how it stands
        yield return P.Pull(SpotOf("wall")); yield return Wait(0.1f);
        Need("a tap on a wall opens the menu", P.MenuOpen, Read);
        Check("no tile lies under the aim when it opens", P.MenuHover < 0 && P.Showing().All(t => P.Off(P.Tap(t)) > 2.6f), string.Join(", ", P.Showing().Select(t => HBTestPlayer.TapWord(t) + " " + P.Off(P.Tap(t)).ToString("F1") + " degrees off")));
        Check("a wall offers a door, a window, Move, Draw and Delete", string.Join(" ", P.Showing()) == "TAP_DOOR TAP_WINDOW TAP_MOVE TAP_DRAW TAP_DELETE", string.Join(" ", P.Showing()));
        Vector3 a = P.Tap("TAP_DOOR"), b = P.Tap("TAP_WINDOW"), eye = P.Eye.transform.position;
        float apart = Vector3.Angle(a - eye, b - eye);
        Check("the tiles are as far apart as agreed", Mathf.Abs(apart - 7.1f) < 1f, apart.ToString("F1") + " degrees from one to the next, 7 agreed; " + Vector3.Distance(eye, b).ToString("F2") + " m away");
        yield return P.Aim(Vector3.Lerp(a, b, 0.38f)); yield return HBTestPlayer.Frames(3);
        Check("a tile answers near its edge", P.MenuHover == HBTestPlayer.TapNumber("TAP_DOOR"), "marked " + P.MenuHover);
        yield return P.Aim(eye + Vector3.right * 4 + Vector3.up); yield return Wait(0.3f);
        Check("the menu stays where it is while the head turns", P.MenuOpen && Vector3.Distance(a, P.Tap("TAP_DOOR")) < 0.001f);
        yield return P.Walk(P.Plan(6.8f, -3)); yield return Wait(0.2f);
        Check("and while one walks 0.8 m", P.MenuOpen && Vector3.Distance(a, P.Tap("TAP_DOOR")) < 0.001f);
        yield return P.Cancel(); yield return P.Stand(P.Plan(6, -3)); yield return Back("looking about", false);

        // every tile, every kind of target. The tile often lies before another part of the house than the one tapped.
        foreach (string row in new[] { "wall DOOR", "wall WINDOW", "wall DELETE", "door TURN", "door SAME", "door DELETE", "window SAME", "window DELETE", "piece TURN", "piece SAME", "piece DELETE", "stair TURN", "stair SAME", "stair DELETE" })
        {
            string what = row.Split(' ')[0], tile = "TAP_" + row.Split(' ')[1], why = what + " " + row.Split(' ')[1].ToLower(); int id = IdOf(what), tool = Tool, kind = Kind;
            yield return OpenMenu(what, why);
            if (what == "window") Check("a window offers no Turn", !P.Showing().Contains("TAP_TURN"));
            int[] was = (int[])P.Table.Clone(); int o = HBStore.Find(was, id), had = HBTestPlayer.Records(was, 0).Count();
            yield return PickTile(tile, why);
            Check(why + ": the menu is gone", !P.MenuOpen);
            int[] t = P.Table; int n = At(id);
            if (tile == "TAP_DELETE")
                Need(why + ": what was tapped is gone, nothing else", n < 0 && had - P.Count(0) == (what == "wall" ? 3 : 1), had + " to " + P.Count(0) + " records; " + Read);
            else if (tile == "TAP_DOOR" || tile == "TAP_WINDOW")
            {
                var made = HBTestPlayer.Records(t, HBSchema.K_OPENING).Where(r => HBStore.Find(was, t[r]) < 0).ToList();
                Need(why + ": one new opening in that wall", made.Count == 1 && t[made[0] + HBSchema.O_WALL] == id && (t[made[0] + HBSchema.O_TYPE] == HBSchema.OP_WINDOW) == (tile == "TAP_WINDOW"), made.Count + " new; " + Read);
                float mid = (t[made[0] + HBSchema.O_OFFSET] + t[made[0] + HBSchema.O_WIDTH] / 2f) / 1000f, x = t[n + 3] < t[n + 5] ? t[n + 3] / 1000f + mid : t[n + 3] / 1000f - mid;
                Check(why + ": its middle is where the wall was tapped", Mathf.Abs(x - OnWall.x) < 0.06f, "at " + N(x) + ", tapped " + N(OnWall.x));
                Check(why + ": tool and kind stay", Tool == tool && Kind == kind, "tool " + tool + " to " + Tool + ", kind " + kind + " to " + Kind);
            }
            else if (tile == "TAP_TURN")
            {
                int field = what == "door" ? HBSchema.O_HINGE : what == "piece" ? HBSchema.U_ROT : HBSchema.S_DIR;
                Need(why + ": it is turned, nothing came or went", n > 0 && t[n + field] != was[o + field] && P.Count(0) == had, was[o + field] + " to " + (n > 0 ? t[n + field] : -1) + "; " + Read);
            }
            else
            {
                Check(why + ": nothing is built yet", Now == _stage);
                yield return P.Pull(what == "piece" ? P.Plan(8, 0.5f) : what == "stair" ? P.Plan(8, -1.5f) : P.Plan(8, 2, what == "door" ? 1 : 1.4f)); yield return Wait(0.5f);
                t = P.Table; int k = was[o + HBSchema.KIND];
                var made = HBTestPlayer.Records(t, k).Where(r => HBStore.Find(was, t[r]) < 0).ToList();
                int[] same = what == "piece" ? new[] { HBSchema.U_TYPE, HBSchema.U_W, HBSchema.U_D } : what == "stair" ? new[] { HBSchema.S_WIDTH } : new[] { HBSchema.O_TYPE, HBSchema.O_WIDTH, HBSchema.O_HEIGHT };
                Check(why + ": the next press makes another like it", made.Count == 1 && same.All(f => t[made[0] + f] == was[o + f]), made.Count + " new" + (made.Count == 1 ? ", " + string.Join(" ", same.Select(f => was[o + f] + "/" + t[made[0] + f])) : "") + "; " + Read);
            }
            Check(why + ": the house is sound", Sound());
            if (Now != _stage) yield return Back(why, true);
            yield return P.Stand(P.Plan(6, -3)); yield return Use("build");
        }

        // the menu with the other tools: a thing of their own kind
        foreach (string row in new[] { "door " + HBMenu.T_DOOR, "window " + HBMenu.T_WINDOW, "piece " + HBMenu.T_FURNITURE, "stair " + HBMenu.T_STAIRS })
        {
            string what = row.Split(' ')[0]; int tool = int.Parse(row.Split(' ')[1]);
            yield return Choose(tool);
            yield return P.Pull(SpotOf(what)); yield return Wait(0.3f);
            Check("with " + HBMenu.ToolName(tool) + " chosen, a tap on a " + what + " opens the menu", P.MenuOpen && Now == _stage, Read);
            if (P.MenuOpen) yield return P.Cancel();
            if (Now != _stage) yield return Back("with " + HBMenu.ToolName(tool), true);
        }

        // ways to close it
        foreach (string way in new[] { "press", "cancel", "undo", "number", "wheel", "walk", "time" })
        {
            if (P.VR && (way == "undo" || way == "wheel")) continue; // no keys there; the bar's tiles are tried by "number"
            yield return Use("build"); yield return OpenMenu("wall", "closing by " + way);
            int tool = Tool; string how = "closing by " + way;
            if (way == "press") yield return P.Pull(P.Plan(9.4f, 0.2f));
            else if (way == "cancel") yield return P.Cancel();
            else if (way == "undo") yield return P.Key(KeyCode.U);
            else if (way == "number") yield return Choose(HBMenu.T_WINDOW);
            else if (way == "wheel") yield return P.Scroll(1);
            else if (way == "walk") yield return P.Walk(P.Plan(8.4f, -3));
            else { yield return Wait(7); Check("after 7 s it still stands", P.MenuOpen); yield return Wait(4); }
            yield return Wait(0.3f);
            Check(how + ": the menu is gone", !P.MenuOpen);
            yield return Back(how, false);
            if (way == "number" || way == "wheel") Check(how + ": and the tool changed", Tool != tool, "tool " + Tool);
            else Check(how + ": nothing else happened", Tool == tool && State < 3, "tool " + Tool + ", state " + State);
            yield return P.Stand(P.Plan(6, -3));
        }
        yield return Use("build"); yield return P.Aim(P.Plan(6, 0));
        yield return P.Click(SpotOf("wall"), 0.08f, 2); yield return Wait(0.3f);
        Check("a double click on a wall leaves the menu open, or a beginner sees only a flash", P.MenuOpen, "state " + State + "; " + Read);
        yield return Back("a double click", false);
        if (P.MenuOpen) yield return P.Cancel();

        // close to the wall, from above, and while somebody else takes the thing away
        yield return Use("build"); yield return P.Stand(P.Plan(8, 1.1f)); yield return OpenMenu("wall", "0.9 m from the wall");
        yield return PickTile("TAP_DELETE", "0.9 m from the wall"); Need("0.9 m from the wall: Delete works", At(_wall) < 0, Read); yield return Back("0.9 m from the wall", true);
        yield return P.Stand(P.Plan(6, -3)); yield return Use("above"); yield return P.Stand(P.Plan(8, 0)); yield return Use("build");
        yield return P.Pull(P.Plan(8, 2, 2.44f)); yield return Wait(0.3f);
        Need("from above: a tap on the wall's top opens the menu", P.MenuOpen, Read);
        yield return PickTile("TAP_DELETE", "from above"); Need("from above: Delete works", At(_wall) < 0, Read); yield return Back("from above", true);
        yield return Use("above"); yield return Wait(0.6f); yield return P.Stand(P.Plan(6, -3)); yield return Use("build");
        foreach (string tile in new[] { "TAP_DOOR", "TAP_DELETE" })
        {
            yield return OpenMenu("wall", "taken away by someone else");
            yield return P.Aim(P.Tap(tile));
            yield return SomeoneDeletes(_wall);
            string after = Now;
            P.Down(); yield return HBTestPlayer.Frames(4); P.Up(); yield return Wait(0.5f); // at once, before anybody can have seen it
            Check("wall taken away by someone else: '" + HBTestPlayer.TapWord(tile) + "' does nothing and the menu goes", Now == after && !P.MenuOpen && Sound(), Walls() + "; " + Read);
            yield return Back("taken away by someone else", true);
        }
    }

    // ---------------------------------------------------------------- the first tool: change what is there

    /// Presses a tile of the open menu, then somewhere else, with no trigger held in between.
    static IEnumerator Then(string tile, Vector3 there, string why)
    {
        yield return PickTile(tile, why);
        Need(why + ": it waits for the next press", !P.MenuOpen && State == 5, "state " + State + "; " + Read);
        yield return P.Aim(there); yield return Wait(0.3f);
        string says = Read; Picture("change-" + why.Replace(' ', '-'));
        yield return P.Pull(there); yield return Wait(0.5f);
        Note(why + " said: " + says);
    }

    static IEnumerator Change()
    {
        // the owner's first evening: a wall was to be moved, and there were two
        foreach (string where in new[] { "foot", "middle", "end", "top" })
        {
            yield return OneWall(); yield return Choose(HBMenu.T_CHANGE);
            bool up = where == "top"; if (up) yield return Use("above");
            yield return P.Stand(P.Plan(6, up ? -2 : -1));
            float x = where == "end" ? 7.4f : 6, z = where == "foot" || where == "end" ? 0.12f : where == "middle" ? 1.2f : 2.44f;
            string was = Now; int id = P.Table[HBTestPlayer.Records(P.Table, HBSchema.K_WALL).First()], had = P.Count(0);
            yield return P.Drag(new[] { P.Plan(x, up ? 2 : 1.92f, z), P.Plan(x, up ? 1 : 1.2f, where == "middle" ? 0.5f : z) }, () => Picture("change-wall-" + where)); yield return Wait(0.5f);
            Need("a wall dragged at its " + where + " moves, and nothing is made", P.Count(0) == had && At(id) > 0 && WallY() < 2000 && WallY() > 0, Walls() + "; " + Read);
            yield return Use("undo"); yield return Wait(0.3f); Need(where + ": one undo puts it back", Now == was, Walls());
            if (up) yield return Use("above");
        }

        // a drag on the bare floor
        yield return P.Stand(P.Plan(6, -3)); string stood = Now;
        yield return P.Drag(new[] { P.Plan(3, 0), P.Plan(6, 1) }); yield return Wait(0.3f);
        Check("a drag on bare ground makes nothing and names Build", Now == stood && Read.Contains("Build"), Read);

        // Move by two presses, and how to leave it
        yield return P.Pull(P.Plan(6, 2, 1.2f)); yield return Wait(0.3f); Need("a tap on the wall opens the menu", P.MenuOpen, Read);
        yield return Then("TAP_MOVE", P.Plan(6, 0.5f), "wall moved by two presses");
        Need("the wall stands where the second press was", P.Count(HBSchema.K_WALL) == 1 && WallY() == 500, Walls() + "; " + Read);
        Check("the first tool is still chosen", Tool == HBMenu.T_CHANGE, "tool " + Tool);
        yield return Use("undo"); yield return Wait(0.3f); Need("one undo", Now == stood, Walls());
        yield return P.Pull(P.Plan(6, 2, 1.2f)); yield return Wait(0.3f); yield return PickTile("TAP_MOVE", "left alone"); yield return P.Aim(P.Plan(6, 0)); yield return P.Cancel(); yield return Wait(0.3f);
        Check("cancel leaves the wall where it was", Now == stood && State < 3, Walls() + ", state " + State);
        yield return P.Pull(P.Plan(6, 2, 1.2f)); yield return Wait(0.3f);
        yield return PickTile("TAP_DELETE", "wall deleted"); Need("and Delete deletes it", P.Count(HBSchema.K_WALL) == 0, Walls());
        Check("it says how to get it back", Read.IndexOf("back", StringComparison.OrdinalIgnoreCase) >= 0, Read);
        yield return Use("undo"); yield return Wait(0.3f);

        // from the floor and from a wall
        yield return P.Pull(P.Plan(4, -0.5f)); yield return Wait(0.3f);
        Need("a tap on the ground offers furniture, a wall and a room", P.MenuOpen && string.Join(" ", P.Showing()) == "TAP_FURNISH TAP_WALL TAP_ROOM", string.Join(" ", P.Showing()) + "; " + Read);
        yield return Then("TAP_WALL", P.Plan(6.5f, -0.3f), "wall from the ground");
        Need("a straight wall", P.Count(HBSchema.K_WALL) == 2 && P.Count(HBSchema.K_FLOOR) == 0, Walls()); Check("and the first tool again", Tool == HBMenu.T_CHANGE, "tool " + Tool);
        yield return Use("undo"); yield return Wait(0.3f);
        yield return P.Pull(P.Plan(4, -0.5f)); yield return Wait(0.3f); yield return Then("TAP_ROOM", P.Plan(7, 1), "room from the ground");
        Need("a room", P.Count(HBSchema.K_WALL) >= 4 && P.Count(HBSchema.K_FLOOR) == 1, Walls()); yield return Use("undo"); yield return Wait(0.3f); Need("one undo takes the room", Now == stood, Walls());
        yield return P.Pull(P.Plan(6, 2, 1.2f)); yield return Wait(0.3f); yield return Then("TAP_DRAW", P.Plan(6, 0), "wall from a wall");
        Need("a wall that begins at the wall", P.Count(HBSchema.K_WALL) >= 2 && P.Count(HBSchema.K_FLOOR) == 0, Walls()); yield return Use("undo"); yield return Wait(0.3f);

        // whatever is chosen, a tap on a thing that stands there offers to delete it
        yield return Stage();
        foreach (int tool in new[] { HBMenu.T_CHANGE, HBMenu.T_BUILD, HBMenu.T_DOOR, HBMenu.T_WINDOW, HBMenu.T_FURNITURE, HBMenu.T_STAIRS }) foreach (string what in new[] { "door", "window", "piece", "stair" })
        {
            yield return Choose(tool); yield return P.Pull(SpotOf(what)); yield return Wait(0.3f);
            Check("with " + HBMenu.ToolName(tool) + " chosen, a tap on a " + what + " offers Move and Delete", P.MenuOpen && P.Showing().Contains("TAP_MOVE") && P.Showing().Contains("TAP_DELETE") && Now == _stage, string.Join(" ", P.Showing()) + "; " + Read);
            if (P.MenuOpen) yield return P.Cancel();
            if (Now != _stage) yield return Back("with " + HBMenu.ToolName(tool), true);
            if (P.VR) yield return Choose(HBMenu.T_BUILD); else yield return P.Key(KeyCode.Alpha0 + (tool == HBMenu.T_BUILD ? 1 : 2)); // so that the next choice is a choice
        }

        P.House.SendCustomEvent("_LoadSample"); yield return Wait(2);
        Check("a house that was loaded is there to be changed", Tool == HBMenu.T_CHANGE, "tool " + Tool);
        yield return EmptyPlot(); Check("and an empty plot to be built on", Tool == HBMenu.T_BUILD, "tool " + Tool);
    }

    // ---------------------------------------------------------------- starting empty

    static IEnumerator StartEmpty(bool edited)
    {
        Known("a word for 'nobody has edited yet'", HasVar(P.House, "untouched"));
        string sample = Now, read = ""; bool told = false;
        Need("the world opens with the example house", P.Count(0) > 100, P.Count(0) + " records");
        Need("and nobody has edited", HBTestPlayer.Var<bool>(P.House, "untouched"));
        yield return P.Stand(P.Plan(6, -3)); yield return P.Aim(P.Plan(6, -0.5f));
        yield return HBTestPlayer.Until(() => { read = Read; return told = read.IndexOf("empty plot", StringComparison.OrdinalIgnoreCase) >= 0; }, 3);
        Check("the way to an empty plot is written at the aim", told, Time.timeSinceLevelLoad.ToString("F0") + " s after opening; " + read);
        Picture("start");
        bool Offered() { return P.VR ? P.Tile("CMD_EMPTY", 0) != Vector3.zero : HBTestPlayer.Var<bool>(P.House, "untouched"); }
        IEnumerator Zero() { return P.VR ? Script().Play(new[] { "tile CMD_EMPTY 0" }) : P.Key(KeyCode.Alpha0); }
        Check("Start empty is offered", Offered());
        if (!edited)
        {
            yield return Zero(); yield return Wait(1.5f);
            Need("one press, no question: the plot is empty", Bare(), P.Count(0) + " records; " + Read);
            Check("building is on, with Build chosen", HBTestPlayer.Var<bool>(P.Hand, "building") && Tool == HBMenu.T_BUILD, "tool " + Tool);
            Check("and it is not offered again", !Offered());
            yield return P.Drag(new[] { P.Plan(4, 2), P.Plan(8, 2) }); yield return Wait(0.5f);
            Need("the very next stroke builds a wall", Only(), Walls() + "; " + Read);
        }
        else
        {
            int w = HBTestPlayer.Records(P.Table, HBSchema.K_WALL).First(o => P.Table[o + 4] == 0 && P.Table[o + 6] == 0), n = P.Count(HBSchema.K_WALL);
            yield return Use("delete", N(0.35f + Mathf.Min(P.Table[w + 3], P.Table[w + 5]) / 1000f) + " 0 0.5"); yield return Wait(0.4f);
            Need("a wall was deleted", P.Count(HBSchema.K_WALL) == n - 1, Read);
            Check("after the first edit it is not offered", !Offered());
            yield return Use("undo"); yield return Wait(0.4f);
            Need("undo brings the wall back", Now == sample);
            Check("nor after undoing that", !Offered());
        }
        string before = Now;
        if (!P.VR)
        {
            yield return P.Key(KeyCode.Alpha0); yield return Wait(1.2f);
            Check("a later 0 leaves the house alone", Now == before, P.Count(0) + " records; " + Read);
        }
        if (edited) yield break;
        P.House.SendCustomEvent("_BringBack"); yield return Wait(1.5f);
        Check("the example was kept and can be brought back", Now == sample, P.Count(0) + " records; " + Read);
    }

    // ---------------------------------------------------------------- who may build

    static IEnumerator Lock()
    {
        Known("a lock", HasVar(P.House, "locked"));
        yield return OneWall();
        Need("the world opens unlocked", !HBTestPlayer.Var<bool>(P.House, "locked"));
        yield return HouseItem("Who builds"); yield return Wait(0.6f);
        Need("one press: only me", HBTestPlayer.Var<bool>(P.House, "locked"), Read);
        Check("it says so", Read.IndexOf("only", StringComparison.OrdinalIgnoreCase) >= 0, Read);
        Picture("locked");
        yield return Use("build"); yield return Use("delete", "6 2 1.2"); yield return Wait(0.4f);
        Need("the one who locked it still builds", P.Count(HBSchema.K_WALL) == 0, Read);
        yield return Use("undo"); yield return Wait(0.3f);
        Need("and undoes", Only(), Walls());
        yield return HouseItem("Who builds"); yield return Wait(0.6f);
        Check("one more press: everyone", !HBTestPlayer.Var<bool>(P.House, "locked"), Read);
        Check("the house did not change", Only(), Walls());
        Note("ClientSim has one player: what others may do is tested in tools/netsim (checks/sync.sh)");
    }

    // ---------------------------------------------------------------- services in one press, small faults

    static IEnumerator Services()
    {
        yield return Stripped(false);
        yield return P.Stand(P.Plan(6, -3)); yield return Wait(1);
        int E() { return P.Count(HBSchema.K_ELECTRICAL); }
        int W() { return P.Count(HBSchema.K_PLUMBING); }
        string was = Now;
        Need("the house has neither wires nor pipes", E() == 0 && W() == 0);
        yield return HouseItem("Wiring and pipes");
        yield return HBTestPlayer.Until(() => E() > 0 && W() > 0, 15); yield return Wait(4);
        Need("one press draws both", E() > 0 && W() > 0, E() + " electrical, " + W() + " plumbing; " + Read);
        Picture("services");
        yield return Use("undo"); yield return Wait(3);
        Check("one undo takes both away", Now == was, E() + " electrical, " + W() + " plumbing left; " + Read);
    }

    static IEnumerator Small()
    {
        if (P.VR)
        {
            Need("no tool is picked yet", !HBTestPlayer.Var<bool>(P.Hand, "building"));
            float low = P.Eye.transform.position.y;
            var s = Script(); yield return s.Play(new[] { "tile CMD_ABOVE 0" }); yield return Wait(1);
            bool up = P.Eye.transform.position.y > low + 4;
            Check("Top view works before a tool is picked", up, s.Problem + " eye went from " + N(low) + " to " + N(P.Eye.transform.position.y));
            if (up) { yield return Script().Play(new[] { "tile CMD_ABOVE 0" }); yield return Wait(1); }
        }
        yield return EmptyPlot();
        yield return Use("wall", "4 2 > 8 2"); yield return Use("door", "5 2 1.2"); yield return Use("build");
        Need("a wall with a door stands", Only() && P.Count(HBSchema.K_OPENING) == 1, Walls());
        string menu = P.VR ? "Pull: menu." : "Click: menu.";
        yield return P.Aim(P.Plan(2, 1)); yield return P.Aim(P.Plan(7, 2, 1.2f)); yield return Wait(0.4f);
        Check("at a wall it says how to get the menu", Read.Contains(menu) && (P.VR || Read.Contains("X: delete")), Read);
        yield return P.Aim(P.Plan(2, 1)); yield return P.Aim(P.Plan(5, 2, 1)); yield return Wait(0.4f);
        Check("at a door as well", Read.Contains(menu) && (P.VR || Read.Contains("T")), Read);
        if (P.VR)
        {
            // the bar comes to where one looks; a pull on it while it moves
            int tool = Tool; string was = Now; bool moving = false;
            yield return P.Aim(P.Eye.transform.position + new Vector3(-3, -0.3f, 0.6f)); yield return Wait(0.2f);
            Vector3 old = P.Tile("CMD_TOOL", HBMenu.T_DELETE);
            yield return P.Cancel();
            for (int i = 0; i < 30 && !moving; i++) { yield return null; Vector3 at = P.Tile("CMD_TOOL", HBMenu.T_DELETE); moving = old != Vector3.zero && at != Vector3.zero && Vector3.Distance(at, old) > 0.01f; old = at; }
            Need("the bar glides", moving);
            P.Snap(old); yield return HBTestPlayer.Frames(2);
            Vector3 now = P.Tile("CMD_TOOL", HBMenu.T_DELETE);
            P.Down(); yield return HBTestPlayer.Frames(3); P.Up(); yield return Wait(0.4f);
            if (Vector3.Distance(now, P.Tile("CMD_TOOL", HBMenu.T_DELETE)) > 0.01f) Check("a pull while the bar glides does nothing", Tool == tool && Now == was, "tool " + tool + " to " + Tool);
            else Note("the bar had arrived before the pull: a pull while it glides was not tested");
            yield break;
        }
        foreach (KeyCode k in new[] { KeyCode.E, KeyCode.Q })
        {
            yield return Choose(HBMenu.T_FURNITURE); var seen = new List<int> { Kind };
            HBTestInput.On.Press(k); float end = Time.time + 1.2f;
            while (Time.time < end) { yield return null; if (Kind != seen[seen.Count - 1]) seen.Add(Kind); }
            HBTestInput.On.Release(k); yield return Wait(0.3f);
            int steps = seen.Count - 1;
            Check("holding " + k + " for 1.2 s steps on by itself, and stops with the key", steps >= 6 && steps <= 9 && Kind == seen.Last(), steps + " steps, 8 expected; kinds " + string.Join(" ", seen));
            yield return Choose(HBMenu.T_BUILD);
        }
    }

    // ---------------------------------------------------------------- short drags from far away

    /// The same stroke from near and from far must give the same thing; from far it turns the beam less than what counts as a drag.
    static IEnumerator ShortDrags()
    {
        int counter = Enumerable.Range(0, HBMenu.Kinds(HBMenu.T_FURNITURE)).First(q => HBMenu.PieceOf(q) == HBSchema.FU_CABINET);
        foreach (string thing in new[] { "window", "counter", "stretch" })
        {
            string[] got = new string[3]; float turned = 0; // near, far, far without resting first
            for (int i = 0; i < 3; i++)
            {
                yield return EmptyPlot();
                yield return Use("wall", "4 2 > 8 2");
                if (thing == "window") yield return Choose(HBMenu.T_WINDOW);
                else
                {
                    yield return Choose(HBMenu.T_FURNITURE); string problem = "";
                    if (P.VR)
                    {
                        var s = Script(); yield return s.Play(new[] { "tile CMD_ROW 1" });
                        for (int q = 0; s.Problem.Length == 0 && P.Tile("CMD_KIND", counter) == Vector3.zero && q < 30; q++) yield return s.Play(new[] { "tile CMD_KINDSTEP 1" });
                        yield return s.Play(new[] { "tile CMD_KIND " + counter }); problem = s.Problem;
                    }
                    else for (int q = 0; q < 40 && Kind != counter; q++) yield return P.Key(KeyCode.E);
                    Need("the counter can be chosen", Kind == counter, problem + " kind " + Kind);
                }
                Vector3 a = P.Plan(6, thing == "window" ? 1.94f : 1.6f, thing == "window" ? 1.4f : 0), along = P.View.transform.TransformDirection(Vector3.right);
                if (thing == "stretch")
                {
                    yield return P.Pull(a); yield return Wait(0.5f);
                    Need("a counter stands", P.Count(HBSchema.K_FURNITURE) == 1, Read);
                    int[] t = P.Table; int o = HBTestPlayer.Records(t, HBSchema.K_FURNITURE).First();
                    a = P.Plan(t[o + 3] / 1000f + t[o + HBSchema.U_W] / 2000f - 0.06f, t[o + 4] / 1000f - t[o + HBSchema.U_D] / 2000f, t[o + HBSchema.U_H] / 1000f - 0.05f);
                    yield return Use("build");
                }
                yield return P.Stand(P.Plan(6, i == 0 ? -0.5f : -9)); Vector3 b = a + along * 0.4f, from = P.Eye.transform.position;
                if (i > 0) turned = Vector3.Angle(a - from, b - from);
                yield return P.Stroke(a, b, i == 2 ? 0.02f : 0.35f, i == 2 ? 0.08f : 0.5f); yield return Wait(0.5f);
                int[] h = P.Table; bool cut = thing == "window"; int kind = cut ? HBSchema.K_OPENING : HBSchema.K_FURNITURE;
                got[i] = string.Join("; ", HBTestPlayer.Records(h, kind).Select(o => "at " + h[o + (cut ? HBSchema.O_OFFSET : 3)] + " wide " + h[o + (cut ? HBSchema.O_WIDTH : HBSchema.U_W)]));
                if (i < 2) Picture("short-" + thing + (i == 0 ? "-near" : "-far"));
                if (P.MenuOpen) yield return P.Cancel();
            }
            string say = "near: " + got[0] + " | far, " + turned.ToString("F1") + " degrees: " + got[1] + " | far and hasty: " + got[2];
            Need(thing + ": the stroke makes or changes something from near", got[0].Length > 0, say);
            if (P.VR) Check(thing + ": 0.4 m along the wall does the same from 11 m as from 2.5 m", got[0] == got[1], say); else Note(thing + ": " + say);
        }
    }

    // ---------------------------------------------------------------- what the others are told of a stroke

    /// The second player here only stands about, so that there is somebody to tell. What he sees is tools/netsim's part.
    static IEnumerator OthersPart()
    {
        Type type = typeof(HBHand).Assembly.GetType("HBOthers");
        Known("a script for the strokes of others", type != null);
        var u = UdonSharpEditor.UdonSharpEditorUtility.GetBackingUdonBehaviour((UdonSharp.UdonSharpBehaviour)UnityEngine.Object.FindObjectOfType(type));
        int V(string n) { return HBTestPlayer.Var<int>(u, n); }
        VRC.SDK3.ClientSim.ClientSimMain.SpawnRemotePlayer("Bea"); yield return Wait(0.5f);
        Need("a second player is here", VRCPlayerApi.GetPlayerCount() == 2);
        yield return EmptyPlot();
        yield return Use("build");
        int before = V("_seq"); yield return LookAround(); yield return Wait(1);
        Check("looking about tells nobody anything", V("_seq") == before, V("_seq") - before + " messages");

        foreach (string what in new[] { "wall", "room", "wall moved", "window", "stairs", "piece turned" })
        {
            yield return P.Stand(P.Plan(6, -3)); yield return Use("build");
            int[] was = (int[])P.Table.Clone();
            Vector3 a = P.Plan(4, 2), b = P.Plan(8, 2);
            if (what == "room") { a = P.Plan(1, 4); b = P.Plan(4, 7); yield return P.Stand(P.Plan(-1, 0)); }
            if (what == "wall moved") { a = P.Plan(5, 1.94f, 0.4f); b = P.Plan(5, 0.94f, 0.4f); }
            if (what == "window") { yield return Choose(HBMenu.T_WINDOW); a = P.Plan(5, 0.94f, 1.4f); b = P.Plan(6.5f, 0.94f, 1.4f); }
            if (what == "stairs") { yield return Choose(HBMenu.T_STAIRS); yield return P.Stand(P.Plan(11, -4)); a = P.Plan(11, -1); b = P.Plan(11, 3); }
            if (what == "piece turned") { yield return P.Stand(P.Plan(6, -5.5f)); yield return Choose(HBMenu.T_FURNITURE); a = P.Plan(5, 0); b = P.Plan(6.5f, 0); }
            int seq = V("_seq"), kind = 0; int[] s = new int[5]; float began = Time.time;
            yield return P.Drag(new[] { a, b }, () => { kind = V("_kind"); s = new[] { V("_a"), V("_b"), V("_c"), V("_d"), V("_turn") }; });
            float took = Time.time - began; yield return Wait(0.6f);
            int told = V("_seq") - seq; int[] t = P.Table;
            var made = HBTestPlayer.Records(t, 0).Where(o => { int w = HBStore.Find(was, t[o]); return w < 0 || Enumerable.Range(0, HBSchema.STRIDE).Any(i => was[w + i] != t[o + i]); }).ToList();
            Need(what + ": the stroke made something", made.Count > 0, Read);
            bool Near(int i, float mm) { return Mathf.Abs(s[i] - mm) <= 60; }
            bool Ends(float x0, float y0, float x1, float y1) { return Near(0, x0) && Near(1, y0) && Near(2, x1) && Near(3, y1) || Near(0, x1) && Near(1, y1) && Near(2, x0) && Near(3, y0); }
            bool right = false; string is_ = "";
            int first = made.FirstOrDefault(o => t[o + HBSchema.KIND] == (what == "window" ? HBSchema.K_OPENING : what == "stairs" ? HBSchema.K_STAIR : what == "piece turned" ? HBSchema.K_FURNITURE : HBSchema.K_WALL));
            Need(what + ": of the kind meant", first > 0);
            if (what == "wall" || what == "wall moved") { right = kind == 2 && Ends(t[first + 3], t[first + 4], t[first + 5], t[first + 6]); is_ = t[first + 3] + "," + t[first + 4] + " " + t[first + 5] + "," + t[first + 6]; }
            else if (what == "room")
            {
                var w = made.Where(o => t[o + HBSchema.KIND] == HBSchema.K_WALL).ToList(); float x0 = w.Min(o => Mathf.Min(t[o + 3], t[o + 5])), x1 = w.Max(o => Mathf.Max(t[o + 3], t[o + 5])), y0 = w.Min(o => Mathf.Min(t[o + 4], t[o + 6])), y1 = w.Max(o => Mathf.Max(t[o + 4], t[o + 6]));
                right = kind == 1 && Near(0, x0) && Near(1, y0) && Near(2, x1) && Near(3, y1); is_ = x0 + "," + y0 + " " + x1 + "," + y1;
            }
            else if (what == "window")
            {
                int w = HBStore.Find(t, t[first + HBSchema.O_WALL]); bool on = t[w + 3] < t[w + 5]; float x0 = on ? t[w + 3] + t[first + HBSchema.O_OFFSET] : t[w + 3] - t[first + HBSchema.O_OFFSET], x1 = on ? x0 + t[first + HBSchema.O_WIDTH] : x0 - t[first + HBSchema.O_WIDTH];
                right = kind == 2 && Ends(x0, t[w + 4], x1, t[w + 4]); is_ = x0 + " to " + x1;
            }
            else if (what == "piece turned") { right = kind == 3 && Near(0, t[first + 3]) && Near(1, t[first + 4]) && s[2] == t[first + HBSchema.U_W] && s[3] == t[first + HBSchema.U_D] && s[4] == t[first + HBSchema.U_ROT]; is_ = t[first + 3] + "," + t[first + 4] + " " + t[first + HBSchema.U_W] + " x " + t[first + HBSchema.U_D] + " turned " + t[first + HBSchema.U_ROT]; }
            else { float d = t[first + HBSchema.S_DIR] * Mathf.Deg2Rad, half = t[first + HBSchema.S_RUN] / 2f; right = kind == 3 && Mathf.Abs(s[0] - t[first + 3] - Mathf.Cos(d) * half) < 200 && Mathf.Abs(s[1] - t[first + 4] - Mathf.Sin(d) * half) < 200; is_ = "foot " + t[first + 3] + "," + t[first + 4] + " run " + t[first + HBSchema.S_RUN] + " to " + t[first + HBSchema.S_DIR] + " degrees"; }
            Check(what + ": the others are told the shape that is then built", right, "told kind " + kind + ": " + string.Join(" ", s) + "; built " + is_);
            Check(what + ": five messages a second at most", told >= 1 && told <= took * 5 + 2, told + " in " + took.ToString("F1") + " s");
        }
        before = V("_seq"); yield return Wait(1.5f);
        Check("after the strokes nothing more is sent", V("_seq") == before);
    }

    // ---------------------------------------------------------------- waiting states, and the way upstairs

    /// What stands, without numbers that only count: two ways to the same house look the same.
    static string Shape() { int[] t = P.Table; return string.Join("\n", HBTestPlayer.Records(t, 0).Select(o => { bool cut = t[o + 1] == HBSchema.K_OPENING; return t[o + 1] + ":" + string.Join(",", Enumerable.Range(cut ? 4 : 3, cut ? 6 : 7).Select(i => t[o + i])); }).OrderBy(s => s, StringComparer.Ordinal)); }

    /// While the world waits for something, a drag must do what it does otherwise.
    static IEnumerator Waiting()
    {
        Vector3 a = P.Plan(1, 0), b = P.Plan(3, -2.5f), wall = P.Plan(6, 1.94f, 0.4f), near = P.Plan(6, 0.94f, 0.4f);
        var plain = new Dictionary<string, string>();
        foreach (string row in new[] { "nothing/room", "nothing/wall", "pinned corner/room", "tap menu/room", "tap menu/wall", "question/room", "question/wall" })
        {
            string state = row.Split('/')[0], drag = row.Split('/')[1];
            yield return OneWall(); yield return Use("build");
            if (state == "pinned corner") { yield return P.Pull(a); yield return Wait(0.6f); Need("a tap on the ground pins a corner", State == 5, "state " + State + "; " + Read); }
            if (state == "tap menu") { yield return P.Pull(P.Plan(7, 2, 1.2f)); yield return Wait(0.6f); Need("a tap on the wall opens the menu", P.MenuOpen, Read); }
            if (state == "question") { yield return Use("floorup"); yield return Wait(0.6f); Need("floor up asks", P.Count(HBSchema.K_LEVEL) == 1 && Read.IndexOf("again", StringComparison.OrdinalIgnoreCase) >= 0, Read); }
            string stood = Shape();
            yield return P.Drag(drag == "room" ? new[] { a, b } : new[] { wall, near }); yield return Wait(0.5f);
            if (state == "nothing") { plain[drag] = Shape(); Need("a drag makes or moves something: " + drag, Shape() != stood, Read); continue; }
            Check("while waiting (" + state + ") a drag does what it always does: " + drag, Shape() == plain[drag], (Shape() == stood ? "nothing happened" : "something else came of it") + ", " + Walls() + "; " + Read);
            Check("and the waiting is over", State < 3 && !P.MenuOpen, "state " + State);
            if (state == "question") { yield return Use("floorup"); yield return Wait(0.6f); Check("after the drag the question is asked anew", P.Count(HBSchema.K_LEVEL) == 1, P.Count(HBSchema.K_LEVEL) + " floors"); }
        }
        // a corner pinned by mistake goes away with the trigger alone
        foreach (string way in new[] { "drag from it and back", "another tool" })
        {
            yield return OneWall(); yield return Use("build"); string stood = Shape();
            yield return P.Pull(a); yield return Wait(0.6f); Need("a corner is pinned, to be got rid of", State == 5, "state " + State);
            if (way == "another tool") yield return Choose(HBMenu.T_DOOR); else yield return P.Drag(new[] { a, b, a });
            yield return Wait(0.5f);
            Check("a pinned corner goes away by: " + way, State < 3 && Shape() == stood, "state " + State + ", " + Walls() + "; " + Read);
            yield return P.Aim(P.Plan(9, -1)); yield return Wait(0.3f);
            Picture("unpinned-" + way.Split(' ')[0]);
            yield return Use("build"); yield return P.Drag(new[] { wall, near }); yield return Wait(0.5f);
            Check("and the next stroke is an ordinary one", Shape() == plain["wall"], Walls() + "; " + Read);
        }
        // undo with a corner pinned takes back the corner, not the last thing built
        yield return EmptyPlot(); yield return Use("room", "3 1 > 8 5"); string room = Shape(); Need("a room stands", P.Count(HBSchema.K_WALL) == 4, Walls());
        yield return Use("build"); yield return P.Pull(P.Plan(9.5f, 0)); yield return Wait(0.6f); Need("a corner is pinned beside it", State == 5, "state " + State + "; " + Read);
        yield return Use("undo"); yield return Wait(0.5f);
        Check("undo with a corner pinned takes the corner and leaves the room", State < 3 && Shape() == room, "state " + State + ", " + P.Count(HBSchema.K_WALL) + " walls; " + Read);
        if (Shape() == room) { yield return Use("undo"); yield return Wait(0.5f); Check("the next undo takes the room", P.Count(HBSchema.K_WALL) == 0, Walls() + "; " + Read); }
    }

    /// A stair one built and a floor one copied, in either order, at three places: one must be able to walk up.
    static IEnumerator Upstairs()
    {
        float[][] places = { new[] { 1f, 1.2f, 1f, 5f }, new[] { 4f, 1.5f, 4f, 5.3f }, new[] { 2f, 6.2f, 6.2f, 6.2f } };
        for (int i = 0; i < 6; i++)
        {
            float[] p = places[i % 3]; bool first = i < 3; string name = (first ? "stairs, then the floor" : "the floor, then stairs") + ", place " + (i % 3 + 1);
            yield return EmptyPlot(); yield return Use("room", "0 0 > 8 7.5"); yield return Use("door", "7 0 1.2");
            Need(name + ": a room with a door", P.Count(HBSchema.K_WALL) == 4 && P.Count(HBSchema.K_OPENING) == 1, Walls());
            for (int step = 0; step < 2; step++)
            {
                if ((step == 0) == first)
                {
                    yield return P.Stand(P.Plan(6.5f, 3)); yield return Choose(HBMenu.T_STAIRS); yield return P.Drag(new[] { P.Plan(p[0], p[1]), P.Plan(p[2], p[3]) }); yield return Wait(0.6f);
                    Need(name + ": the stairs stand", P.Count(HBSchema.K_STAIR) == 1, Read);
                }
                else
                {
                    yield return Use("copyup"); yield return Wait(1);
                    Need(name + ": the floor is copied", P.Count(HBSchema.K_LEVEL) == 2 && P.Count(HBSchema.K_WALL) == 8, Read);
                    yield return Use("floordown"); yield return Wait(1);
                    Need(name + ": back on floor 1", Height < 0.3f && HBTestPlayer.Var<int>(P.Hand, "floorNo") == 1, "height " + N(Height));
                }
            }
            int[] t = P.Table; int s = HBTestPlayer.Records(t, HBSchema.K_STAIR).First(); float d = t[s + HBSchema.S_DIR] * Mathf.Deg2Rad, x = t[s + 3] / 1000f, y = t[s + 4] / 1000f, run = t[s + HBSchema.S_RUN] / 1000f;
            yield return P.Stand(P.Plan(6.5f, 3)); Vector3 foot = P.Plan(x - Mathf.Cos(d) * 0.75f, y - Mathf.Sin(d) * 0.75f), top = P.Plan(x + Mathf.Cos(d) * (run + 0.45f), y + Mathf.Sin(d) * (run + 0.45f));
            yield return P.Walk(P.Plan(6.5f, 1)); yield return P.Walk(P.Plan(x - Mathf.Cos(d) * 0.75f, 0.7f)); yield return P.Walk(foot); string way = P.LastWalk; yield return P.Walk(top); yield return Wait(1);
            Picture("upstairs-" + (i + 1));
            Check(name + ": he walks up and stands there", Height > 2.4f && Height < 3.2f, "height " + N(Height) + "; stair at " + N(x) + "," + N(y) + " to " + t[s + HBSchema.S_DIR] + " degrees; " + way + " " + P.LastWalk);
            Check(name + ": floor 2 is the one worked on", HBTestPlayer.Var<int>(P.Hand, "floorNo") == 2);
            yield return P.Walk(foot); yield return Wait(1);
            Check(name + ": and down again", Height < 0.3f, "height " + N(Height) + "; " + P.LastWalk);
        }
        // from above floor 2 back down while beside the house: there is no floor 2 out there
        yield return Use("floorup"); yield return Wait(0.6f); yield return Use("above"); yield return Wait(0.6f); yield return P.Stand(P.Plan(4, -3)); yield return Use("above"); yield return Wait(2.5f);
        Check("back from above beside the house he stands on the ground, and floor 1 is the one worked on", Height < 0.3f && HBTestPlayer.Var<int>(P.Hand, "floorNo") == 1, "height " + N(Height) + ", floor " + HBTestPlayer.Var<int>(P.Hand, "floorNo") + "; " + Read);
    }

    // ---------------------------------------------------------------- an outside review of the second round

    /// Somebody's edit, made of ops, reaches the referee this very moment.
    static void Arrives(int[] ops) { int[] t = P.Table; NetworkCalling.SendCustomNetworkEvent((IUdonEventReceiver)P.House, NetworkEventTarget.Owner, "RequestEdit", t[HBSchema.BASELINE], HBEdit.ToBytes(ops), new byte[0], 78 * 4); }
    static int[] AWindow(int wall, int offset)
    {
        int[] ops = HBEdit.NewBatch(4); int q = HBEdit.Add(ops, 1, 0, HBSchema.K_OPENING, P.Level);
        ops[q + HBSchema.O_WALL] = wall; ops[q + HBSchema.O_OFFSET] = offset; ops[q + HBSchema.O_WIDTH] = 900; ops[q + HBSchema.O_HEIGHT] = 900; ops[q + HBSchema.O_SILL] = 900; ops[q + HBSchema.O_TYPE] = HBSchema.OP_WINDOW;
        return ops;
    }

    static IEnumerator Review()
    {
        // 5: a tap by mistake, put right within a third of a second
        yield return OneWall(); yield return Use("build");
        Vector3 a = P.Plan(6, 1.94f, 0.4f), b = P.Plan(6, 0.94f, 0.4f);
        yield return P.Click(a, 0.08f); yield return P.Rest(0.03f);
        yield return P.Stroke(a, b, 0.1f, 0.4f, true); yield return Wait(0.5f);
        Check("5: tap a wall, press again at once and drag: the wall moves", P.Count(HBSchema.K_WALL) == 1 && WallY() <= 1400 && WallY() >= 900, Walls() + "; " + Read + (P.MenuOpen ? " [menu]" : ""));

        // 3: hovering Delete, somebody puts a window into that wall
        yield return OneWall(); yield return Use("build"); int wall = P.Table[HBTestPlayer.Records(P.Table, HBSchema.K_WALL).First()];
        yield return P.Pull(P.Plan(6, 2, 1.2f)); yield return Wait(0.6f); Need("3: the menu is open", P.MenuOpen);
        yield return P.Aim(P.Tap("TAP_DELETE")); yield return Wait(0.3f); Need("3: Delete is previewed", P.MenuHover == HBTestPlayer.TapNumber("TAP_DELETE"));
        P.Down(); yield return P.Rest(0.1f); Arrives(AWindow(wall, 500)); bool came = P.Count(HBSchema.K_OPENING) == 1; P.Up(); yield return Wait(0.4f);
        Need("3: the other's window arrived before the release", came);
        Check("3: a window somebody has just added is not deleted along", P.Count(HBSchema.K_WALL) == 1 && P.Count(HBSchema.K_OPENING) == 1, P.Count(HBSchema.K_WALL) + " walls, " + P.Count(HBSchema.K_OPENING) + " openings; " + Read);
        Check("3: he is told, and the menu stays", P.MenuOpen && Read.IndexOf("changed", StringComparison.OrdinalIgnoreCase) >= 0, Read);
        if (P.MenuOpen && P.Count(HBSchema.K_WALL) == 1)
        {
            yield return P.Pull(P.Tap("TAP_DELETE")); yield return Wait(0.4f);
            Check("3: pressing once more deletes both", P.Count(HBSchema.K_WALL) == 0 && P.Count(HBSchema.K_OPENING) == 0, Read);
        }

        // 4: the wall moves in the same frame as the release
        foreach (string how in new[] { "moved", "replaced" })
        {
            yield return OneWall(); yield return Use("build"); wall = P.Table[HBTestPlayer.Records(P.Table, HBSchema.K_WALL).First()];
            if (how == "replaced") { P.House.SendCustomEvent("_ShowCode"); yield return Wait(0.2f); }
            yield return P.Pull(P.Plan(6, 2, 1.2f)); yield return Wait(0.6f); Need("4: the menu is open", P.MenuOpen);
            yield return P.Aim(P.Tap("TAP_DOOR")); yield return Wait(0.3f); P.Down(); yield return P.Rest(0.1f);
            if (how == "moved") { int[] ops = HBEdit.NewBatch(HBEdit.MAX_OPS); HBTools.MoveWall(P.Table, ops, wall, 0, 3000); Arrives(ops); } else P.House.SendCustomEvent("_LoadCode");
            string after = Now; P.Up(); yield return Wait(0.5f);
            if (how == "moved") Need("4: the wall was moved before the release", WallY() == 5000, Walls());
            Check("4: a door meant for a wall that was " + how + " that very moment is not built", P.Count(HBSchema.K_OPENING) == 0 && Now == after, P.Count(HBSchema.K_OPENING) + " openings; " + Read);
        }

        // 6: a door that does not fit
        yield return EmptyPlot(); yield return Use("wall", "4 2 > 4.5 2"); Need("6: a short wall stands", HasWall(4000, 2000, 4500, 2000), Walls()); yield return Use("build");
        yield return P.Pull(P.Plan(4.25f, 2, 1.2f)); yield return Wait(0.6f); Need("6: the menu is open", P.MenuOpen, Read);
        yield return P.Aim(P.Tap("TAP_DOOR")); yield return Wait(0.2f); string says = Read; yield return P.Pull(P.Tap("TAP_DOOR")); yield return Wait(0.4f);
        Need("6: the door did not fit", P.Count(HBSchema.K_OPENING) == 0);
        Check("6: the menu stays and says why", P.MenuOpen && Read.Trim().Length > 0 && !Read.Contains("Beside it"), "before: " + says + "; after: " + Read + (P.MenuOpen ? " [menu]" : ""));

        if (!P.VR)
        {
            // 12: Esc in the middle of a stroke, heard of before or after the release that comes with it
            foreach (bool first in new[] { false, true })
            {
                string order = first ? ", the release heard first" : ", the key heard first";
                yield return OneWall(); yield return Use("build"); string stood = Now;
                yield return P.Drag(new[] { a, b }, null, false); Need("12: a stroke is running", Stroke());
                yield return P.EscapeWhilePressed(first); yield return Wait(0.4f);
                Check("12: Esc with the button down cancels, it does not build" + order, Now == stood && State < 3, Walls() + ", state " + State);
                stood = Now; P.Up(); yield return Wait(0.4f); Check("12: nor does letting go afterwards" + order, Now == stood, Walls());
                yield return P.Walk(P.Plan(6.5f, -3)); yield return P.Walk(P.Plan(6, -3)); // awake again
            }
        }
        // 13: a release that never comes
        yield return OneWall(); yield return Use("build"); string was = Now;
        yield return P.Drag(new[] { a, b }, null, false); Need("13: a stroke is running", Stroke()); if (P.VR) P.Grip(true);
        P.LoseRelease(); yield return P.Respawn(); yield return Wait(0.5f);
        Check("13: respawning ends the stroke and builds nothing", Now == was && State < 3, Walls() + ", state " + State);
        if (P.VR)
        {
            var pointer = HBTestPlayer.Program<HBPointer>(); Need("13: the right hand built", HBTestPlayer.Var<bool>(pointer, "right"));
            yield return P.OtherHand(); yield return Wait(0.3f);
            Check("13: then the other hand can take over", !HBTestPlayer.Var<bool>(pointer, "right"), Read);
            Check("13: and no grip is stuck", !HBTestPlayer.Var<bool>(pointer, "gripped"));
            P.Down(); yield return HBTestPlayer.Frames(4); P.Up(); yield return Wait(0.3f); // back to the right hand
        }
        yield return P.Stand(P.Plan(6, -3)); yield return Wait(1); yield return Use("build"); yield return P.Drag(new[] { a, b }); yield return Wait(0.5f);
        Check("13: and the next stroke is an ordinary one", P.Count(HBSchema.K_WALL) == 1 && WallY() <= 1400 && WallY() >= 900, Walls() + "; " + Read);
    }

    // ---------------------------------------------------------------- beginners

    static readonly string[] Goals = { "start empty", "make a room", "put in a door", "put in a window", "move a wall", "delete a wall", "undo that", "put in stairs", "copy the floor up", "stand upstairs", "furnish a room", "turn the x-ray on", "come back from the top view" };

    /// Setting the stage: the example house as if nobody had touched it since the world opened.
    static IEnumerator Untouched()
    {
        P.House.SendCustomEvent("_LoadSample"); yield return Wait(1.5f);
        yield return HBTestPlayer.Until(() => HBTestPlayer.Var<int>(P.View, "_phase") == 0, 20);
        P.House.SetProgramVariable("_touched", false); P.House.SetProgramVariable("_fresh", true); P.House.SetProgramVariable("untouched", true);
        P.Hand.SetProgramVariable("_metAt", Time.time); P.Hand.SendCustomEvent("HouseChanged");
        yield return Wait(0.3f);
        Need("the example house stands, untouched", P.Count(0) > 100 && HBTestPlayer.Var<bool>(P.Hand, "untouched"), P.Count(0) + " records");
    }

    /// Someone who has never seen this. The hand wanders up to 1 degree, rests 0.2 to 0.8 s before it drags, clicks for 0.06 to
    /// 0.25 s, sometimes taps where a drag is meant and sometimes clicks twice. Knows only what is written: the words at the
    /// aim, on the menu and on the bar. One beginner goes through all goals in one house.
    static IEnumerator Novices()
    {
        int rounds = int.Parse(Arg("-rounds", "4")), seed = int.Parse(Arg("-seed", "1"));
        var tries = Goals.ToDictionary(g => g, g => new List<int>()); int accidents = 0, slips = 0;
        for (int n = 0; n < rounds; n++)
        {
            P.Tremor = 0;
            if (Above) yield return Use("above");
            if (XRay) P.View.SetProgramVariable("xray", false);
            yield return Untouched();
            yield return P.Stand(P.Plan(6, -3)); yield return P.Aim(P.Plan(6, -1)); yield return Wait(0.4f);
            P.Dice = new System.Random(seed * 1000 + n); P.Tremor = 1;
            _side = seed + n;
            string who = "beginner " + (seed * 1000 + n), before = "";
            foreach (string goal in Goals)
            {
                string story = " | before: " + Read; int[] was = (int[])P.Table.Clone(); int t = 0; bool done = false;
                if (goal == "delete a wall") before = Now;
                if (goal == "stand upstairs") P.Trail.Clear();
                if (goal == "come back from the top view" && !Above) { yield return Bar("above", "CMD_ABOVE", 0, s => story += s); yield return Wait(1.2f); if (!Above) story += " (did not get up there)"; }
                while (!done && t < 6)
                {
                    t++; string slip = "", had = Now;
                    yield return Attempt(goal, t, s => slip += s);
                    yield return Wait(R(0.5f, 1));
                    if (slip.Length > 0) slips++;
                    done = Reached(goal, was, before);
                    story += " | " + t + "." + (slip.Length > 0 ? " (" + slip.Trim() + ")" : "") + " reads: " + Read + (P.MenuOpen ? " [menu]" : "");
                    if (done || Now == had || goal == "furnish a room" || goal == "undo that") continue;
                    accidents++; story += " -> the house changed in another way: " + Changes(was);
                    yield return Bar("undo", "CMD_UNDO", 0, s => story += s); yield return Wait(0.4f);
                }
                tries[goal].Add(done ? t : 99);
                if (t > 2 || !done) { Note(who + " needed " + (done ? t.ToString() : "more than " + t) + " tries to " + goal + story); Picture("novice-" + (P.VR ? "vr-" : "") + (seed * 1000 + n) + "-" + goal.Replace(' ', '-')); }
                Check(who + " can " + goal, done, t + " tries");
                if (!Sound()) Check(who + ": the house is sound after '" + goal + "'", false);
                if (!done) break; // what follows stands on this
                if (P.MenuOpen) { yield return P.Cancel(); yield return Wait(0.2f); }
            }
            if (n == 0) Picture("novice-end");
        }
        P.Tremor = 0;
        foreach (string g in Goals) if (tries[g].Count > 0) Note("beginners, " + g + ": tries " + string.Join(" ", tries[g].Select(v => v == 99 ? "never" : v.ToString())));
        Note("beginners: " + slips + " slips of their own (a tap for a drag, a double click, a wrong guess), " + accidents + " times the house changed in a way not meant");
    }

    static int _side;
    static bool Above => HBTestPlayer.Var<bool>(P.Hand, "above");
    static bool XRay => HBTestPlayer.Var<bool>(P.View, "xray");
    static float Height => P.View.transform.InverseTransformPoint(Networking.LocalPlayer.GetPosition()).y;
    static string Changes(int[] was) { return string.Join(", ", new[] { HBSchema.K_LEVEL, HBSchema.K_WALL, HBSchema.K_OPENING, HBSchema.K_FLOOR, HBSchema.K_STAIR, HBSchema.K_FURNITURE }.Select(k => HBSchema.KindName(k) + " " + HBTestPlayer.Records(was, k).Count() + " to " + P.Count(k))); }
    static bool Glass(int[] t, int o) { return t[o + HBSchema.O_TYPE] == HBSchema.OP_WINDOW; }

    static bool Reached(string goal, int[] was, string before)
    {
        int[] t = P.Table;
        int Was(int kind) { return HBTestPlayer.Records(was, kind).Count(); }
        switch (goal)
        {
            case "start empty": return Bare();
            case "make a room": return P.Count(HBSchema.K_WALL) >= 4 && P.Count(HBSchema.K_FLOOR) >= 1;
            case "put in a door": return HBTestPlayer.Records(t, HBSchema.K_OPENING).Any(o => !Glass(t, o));
            case "put in a window": return HBTestPlayer.Records(t, HBSchema.K_OPENING).Any(o => Glass(t, o));
            case "delete a wall": return P.Count(HBSchema.K_WALL) == Was(HBSchema.K_WALL) - 1;
            case "undo that": return Now == before;
            case "put in stairs": // in the house, not before it
                var w = HBTestPlayer.Records(t, HBSchema.K_WALL).ToList();
                return HBTestPlayer.Records(t, HBSchema.K_STAIR).Any(o => t[o + 3] > w.Min(q => t[q + 3]) && t[o + 3] < w.Max(q => t[q + 5]) + 1 && t[o + 4] > w.Min(q => Mathf.Min(t[q + 4], t[q + 6])) && t[o + 4] < w.Max(q => Mathf.Max(t[q + 4], t[q + 6])));
            case "copy the floor up": return P.Count(HBSchema.K_LEVEL) == 2 && P.Count(HBSchema.K_WALL) >= 8;
            case "stand upstairs": return !Above && Height > 2.4f && Height < 4;
            case "furnish a room": return P.Count(HBSchema.K_FURNITURE) >= Was(HBSchema.K_FURNITURE) + 2; // a bed and what goes with it; a set does it in one press
            case "turn the x-ray on": return XRay;
            case "come back from the top view": return !Above && Height < 4;
        }
        return HBTestPlayer.Records(t, HBSchema.K_WALL).Any(o =>
        {
            int w = HBStore.Find(was, t[o]);
            return w > 0 && Mathf.Abs(t[o + 3] - was[w + 3]) + Mathf.Abs(t[o + 4] - was[w + 4]) >= 300 && Mathf.Abs(t[o + 5] - was[w + 5]) + Mathf.Abs(t[o + 6] - was[w + 6]) >= 300;
        });
    }

    static bool Chance(float p) { return P.Dice.NextDouble() < p; }
    static IEnumerator Press(Vector3 at, Action<string> slip)
    {
        bool twice = Chance(0.15f); if (twice) slip("double click ");
        yield return P.Click(at, R(0.06f, 0.25f), twice ? 2 : 1, R(0.1f, 0.25f));
    }
    static IEnumerator Pull(Vector3 a, Vector3 b, Action<string> slip)
    {
        if (Chance(0.2f)) { slip("tapped "); yield return P.Click(a, R(0.06f, 0.25f)); yield break; }
        yield return P.Stroke(a, b, R(0.2f, 0.8f), R(0.4f, 1.2f));
    }
    /// Something on the bar: its key, which stands on it, or in VR its tile. What the bar does not show cannot be used, and that is told, not a reason to stop.
    static IEnumerator Bar(string control, string tile, int arg, Action<string> slip)
    {
        var s = Script();
        if (P.VR) yield return s.Play(new[] { "tile " + tile + " " + arg }); else yield return s.Use(control);
        if (s.Problem.Length > 0) slip(s.Problem + " ");
    }
    static IEnumerator Pick(int tool, Action<string> slip) { if (P.VR) yield return Bar("", "CMD_TOOL", tool, slip); else if (Tool != tool) yield return P.Key(KeyCode.Alpha1 + tool); }

    /// Into the house to see its floor: through the front door, or by the view from above.
    static IEnumerator Inside(Rect room, Action<string> slip)
    {
        Vector3 me = P.View.transform.InverseTransformPoint(Networking.LocalPlayer.GetPosition());
        if (Above || room.Contains(new Vector2(me.x, me.z))) yield break;
        if (Chance(0.5f)) { yield return Bar("above", "CMD_ABOVE", 0, slip); yield return Wait(0.8f); yield return P.Stand(P.Plan(room.center.x, room.yMin - 2.5f)); yield break; }
        yield return ThroughTheDoor(slip);
    }

    /// From outside through the front door, round the corner of the house if need be.
    static IEnumerator ThroughTheDoor(Action<string> slip)
    {
        int[] t = P.Table; int ground = t[HBTestPlayer.Records(t, HBSchema.K_LEVEL).OrderBy(o => t[o + HBSchema.LV_ELEV]).First()];
        int door = HBTestPlayer.Records(t, HBSchema.K_OPENING).FirstOrDefault(o => !Glass(t, o) && t[HBStore.Find(t, t[o + HBSchema.O_WALL]) + HBSchema.LEVEL] == ground); if (door == 0) { slip("THE HOUSE HAS NO WAY IN "); yield break; }
        int wall = HBStore.Find(t, t[door + HBSchema.O_WALL]);
        float mid = (t[door + HBSchema.O_OFFSET] + t[door + HBSchema.O_WIDTH] / 2f) / 1000f, x = t[wall + 3] < t[wall + 5] ? t[wall + 3] / 1000f + mid : t[wall + 3] / 1000f - mid, y = t[wall + 4] / 1000f;
        yield return P.Walk(P.Plan(x, y - 0.9f)); yield return P.Walk(P.Plan(x, y + 0.9f));
        if (P.LastWalk.Length > 0) slip("could not walk in: " + P.LastWalk.Split(';')[0] + " ");
    }

    static IEnumerator Attempt(string goal, int again, Action<string> slip)
    {
        // the room as it stands now, on the floor worked on
        int[] t = P.Table; var all = HBTestPlayer.Records(t, HBSchema.K_WALL).Where(o => t[o + HBSchema.LEVEL] == P.Level).ToList();
        Rect room = all.Count == 0 || goal == "start empty" ? new Rect(2, 0, 7, 6) : Rect.MinMaxRect(all.Min(o => Mathf.Min(t[o + 3], t[o + 5])) / 1000f, all.Min(o => Mathf.Min(t[o + 4], t[o + 6])) / 1000f, all.Max(o => Mathf.Max(t[o + 3], t[o + 5])) / 1000f, all.Max(o => Mathf.Max(t[o + 4], t[o + 6])) / 1000f);
        float front = room.yMin;
        if (goal == "start empty") { if (P.VR) yield return Bar("", "CMD_EMPTY", 0, slip); else yield return P.Key(KeyCode.Alpha0); yield return Wait(0.6f); yield break; }
        if (goal == "make a room") { yield return Pull(P.Plan(2 + R(-0.2f, 0.2f), R(-0.2f, 0.2f)), P.Plan(9 + R(-0.2f, 0.2f), 6 + R(-0.2f, 0.2f)), slip); yield break; }
        if (goal == "move a wall") { yield return Pull(P.Plan(4.5f, front - 0.05f, R(0.3f, 1)), P.Plan(4.5f, front - 0.8f, 0.4f), slip); yield break; }
        if (goal == "undo that") { yield return Bar("undo", "CMD_UNDO", 0, slip); yield break; }
        if (goal == "put in stairs")
        {
            yield return Inside(room, slip); yield return Pick(HBMenu.T_STAIRS, slip);
            // along the west, the north or the east wall, each beginner his own; after a refusal along the next one
            int side = (_side + again - 1) % 3;
            Vector3 foot = side == 0 ? P.Plan(room.xMin + 1, front + 1.1f) : side == 1 ? P.Plan(room.xMin + 1.3f, room.yMax - 1) : P.Plan(room.xMax - 1, front + 1.1f);
            Vector3 top = side == 1 ? P.Plan(room.xMin + 5, room.yMax - 1) : P.Plan(side == 0 ? room.xMin + 1 : room.xMax - 1, Mathf.Min(front + 4.7f, room.yMax - 0.3f));
            // nobody aims at floor he cannot see: from above he goes nearer until no wall stands before it
            for (int i = 0; Above && i < 8 && !(P.InView(foot) && P.InView(top)); i++) yield return P.Stand(P.Plan(room.center.x, room.yMin - 2 + i * 0.5f));
            if (!P.InView(foot)) slip("cannot see the floor there ");
            if (Chance(0.5f)) yield return Pull(foot, top, slip); else yield return Press(foot, slip); // "Click, or drag the way up."
            yield break;
        }
        if (goal == "copy the floor up") { yield return Bar("floorup", "CMD_FLOOR", 1, slip); yield return Wait(R(0.8f, 2)); if (P.Count(HBSchema.K_LEVEL) == 1 && Read.IndexOf("again", StringComparison.OrdinalIgnoreCase) >= 0) yield return Bar("floorup", "CMD_FLOOR", 1, slip); yield return Wait(1); yield break; }
        if (goal == "stand upstairs")
        {
            if (Above) { yield return Bar("above", "CMD_ABOVE", 0, slip); yield return Wait(1); }
            if (Height > 2.4f) yield break;
            Vector3 me = P.View.transform.InverseTransformPoint(Networking.LocalPlayer.GetPosition());
            if (!room.Contains(new Vector2(me.x, me.z))) yield return ThroughTheDoor(slip);
            int s = HBTestPlayer.Records(t, HBSchema.K_STAIR).First(); float d = t[s + HBSchema.S_DIR] * Mathf.Deg2Rad, x = t[s + 3] / 1000f, y = t[s + 4] / 1000f, run = t[s + HBSchema.S_RUN] / 1000f;
            yield return P.Walk(P.Plan(x - Mathf.Cos(d) * 0.7f, y - Mathf.Sin(d) * 0.7f)); yield return P.Walk(P.Plan(x + Mathf.Cos(d) * (run + 0.4f), y + Mathf.Sin(d) * (run + 0.4f)));
            if (P.LastWalk.Length > 0) slip("could not walk up: " + P.LastWalk.Split(';')[0] + " ");
            yield break;
        }
        if (goal == "furnish a room")
        {
            yield return Pick(HBMenu.T_FURNITURE, slip);
            for (int i = 0, seen = 0; i < 40 && seen < 3; i++)
            {
                Vector3 at = P.Plan(R(room.xMin + 1, room.xMax - 1), R(room.yMin + 1, room.yMax - 1)), eye = P.Eye.transform.position;
                if (!P.InView(at) || Vector3.Distance(at, eye) < 2.2f) continue;
                seen++; yield return Press(at, slip); yield return Wait(R(0.4f, 0.9f));
            }
            yield break;
        }
        if (goal == "turn the x-ray on")
        {
            yield return Pick(HBMenu.T_HOUSE, slip); int k = HBMenu.H_INSIDE;
            if (P.VR) { yield return Bar("", "CMD_KIND", k, slip); yield break; }
            for (int i = 0; i < 14 && Kind != k; i++) { yield return P.Key(KeyCode.E); yield return Wait(R(0.1f, 0.4f)); }
            yield return Press(P.Ahead(3), slip); yield break;
        }
        if (goal == "come back from the top view")
        {
            // some take "floor down" for the way down
            if (again == 1 && Chance(0.3f)) { slip("tried floor down "); yield return Bar("floordown", "CMD_FLOOR", -1, slip); } else yield return Bar("above", "CMD_ABOVE", 0, slip);
            yield return Wait(1); yield break;
        }
        string tile = goal == "delete a wall" ? "TAP_DELETE" : goal == "put in a door" ? "TAP_DOOR" : "TAP_WINDOW";
        Vector3 wall = P.Plan(goal == "delete a wall" ? 7.3f : goal == "put in a door" ? 5.6f : 3.4f, front - 0.05f, R(1, 1.6f));
        if (!P.MenuOpen) { yield return Press(wall, slip); yield return Wait(R(0.4f, 0.9f)); }
        Vector3 there = P.Tap(tile);
        if (there != Vector3.zero) yield return Press(there, slip); // else reads what it says now and tries again
    }
}
