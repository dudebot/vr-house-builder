// Several players edit one house over a bad network. At the end everyone must hold the same bytes.
using System;
using System.IO;
using System.Linq;
using HouseBuilder;

string sample = File.ReadAllText(args[0]).Trim();
int runs = args.Length > 1 ? int.Parse(args[1]) : 200, failed = 0; long edits = 0, refused = 0; double worst = 0;
foreach (var (title, loss, leave, late, load) in new[] { ("steady network", 0.0, false, false, false), ("late joiners", 0.0, false, true, false), ("owner leaves in the middle", 0.0, true, true, false), ("one event in ten lost, owner leaves", 0.1, true, true, false), ("all of that and houses loaded", 0.1, true, true, true) })
{
    int lostEdits = 0, bad = 0, ev = 0, drop = 0, by = 0, snaps = 0, done = 0;
    for (int seed = 0; seed < runs; seed++)
    {
        Net.Reset(seed, loss); for (int i = 0; i < 4; i++) { Net.Join(sample); Net.Run(Net.Now + 0.5); }
        Net.Run(4); var r = new Random(seed * 31 + 1);
        for (int k = 0; k < 120; k++)
        {
            var c = Net.All.Where(x => x.here).OrderBy(_ => r.Next()).First();
            Net.As(c, () => Act(c, r)); done++;
            Net.Run(Net.Now + r.NextDouble() * 0.25);
            if (late && k % 40 == 20) Net.Join(sample);
            if (leave && k % 50 == 30) Net.Leave(Net.All.First(x => x.here && x.owner == x.player));
            if (load && k % 30 == 15) { var d = k % 60 == 15 ? Net.All.First(x => x.here && x.owner == x.player) : Net.All.First(x => x.here); Net.As(d, () => { if (k % 60 == 15) d.house._LoadSample(); else d.house._BringBack(); }); }
        }
        string expected = null;
        // the hardest moment: the owner accepts an edit, only some hear of it, the owner is gone, nobody edits again
        if (leave) { var o = Net.All.First(x => x.here && x.owner == x.player); double was = Net.Loss; Net.Loss = 0.5; for (int k = 0; k < 3; k++) Net.As(o, () => Act(o, r)); Net.Leave(o); Net.Loss = was;
            // the furthest anybody still here gets on the old numbering must survive the change of referee
            int old = o.house.table[HBSchema.BASELINE], best = -1;
            for (int w = 0; w < 40; w++) { Net.Run(Net.Now + 0.05); foreach (var x in Net.All.Where(x => x.here && x.house.table[HBSchema.BASELINE] == old && x.house.table[2] > best)) { best = x.house.table[2]; expected = string.Join(",", x.house.table[8..]); } }
        }
        double quiet = Net.Now; string[] state = null;
        for (int w = 0; w < 200; w++) { Net.Run(Net.Now + 0.1); state = Net.All.Where(x => x.here).Select(x => Convert.ToHexString(HBPack.Pack(x.house.table))).ToArray(); if (state.Distinct().Count() == 1) break; }
        Net.Run(Net.Now + 6); state = Net.All.Where(x => x.here).Select(x => Convert.ToHexString(HBPack.Pack(x.house.table))).ToArray();
        bool same = state.Distinct().Count() == 1 && Net.All.Where(x => x.here).All(x => HBRules.CheckAll(x.house.table));
        if (expected != null && Net.All.Where(x => x.here).Any(x => string.Join(",", x.house.table[8..]) != expected)) { lostEdits++; if (loss == 0) same = false; } // with events going missing for good, a lost reminder is fair
        if (!same && bad < 4) foreach (var x in Net.All.Where(x => x.here).Take(1)) for (int i = 0; i < x.house.table[0]; i++) { int o = HBStore.At(i), c = HBRules.CheckRecord(x.house.table, o); if (c != 0) Console.WriteLine($"  record {string.Join(",", x.house.table[o..(o + 12)])}: {HBRules.Text(c)}"); }
        if (!same) { bad++; if (bad < 4) Console.WriteLine($"  seed {seed}: " + string.Join(" | ", Net.All.Where(x => x.here).Select(x => $"player {x.player.playerId}{(x.owner == x.player ? " owner" : "")} baseline {x.house.table[5]} revision {x.house.table[2]} count {x.house.table[0]}"))); }
        worst = Math.Max(worst, Net.Now - 6 - quiet); ev += Net.Events; drop += Net.Dropped; by += Net.Bytes; snaps += Net.Snapshots; refused += Net.All.Sum(x => x.house.hand.Said.Count(s => !s.StartsWith("Undone") && !s.StartsWith("Done again")));
    }
    failed += bad; edits += done;
    Console.WriteLine($"{(bad == 0 ? "ok   " : "WRONG")} {title}: {runs - bad} of {runs} sessions end with one house; {done / runs} actions, {ev / runs} events ({drop / runs} lost), {snaps / runs} snapshots, {by / runs / 1000} KB a session{(lostEdits > 0 ? $", {lostEdits} lost an accepted edit" : "")}");
}
Console.WriteLine($"{edits} actions, {refused} refused by the rules or as stale undo; longest time to agree {worst:F1} s");

// undo must not trample someone else's later change, and the log must read back
Net.Reset(1, 0); var a = Net.Join(sample); Net.Run(3); var b = Net.Join(sample); Net.Run(5);
int wall = Enumerable.Range(0, a.house.table[0]).Select(HBStore.At).First(o => a.house.table[o + 1] == 2 && a.house.table[o + 9] == 0), id = a.house.table[wall];
void Thick(Client c, int t) => Net.As(c, () => { var ops = HBEdit.NewBatch(1); int r = HBEdit.AddCopy(ops, c.house.table, id); ops[r + HBSchema.W_THICK] = t; c.house.Submit(ops); });
int Now() => a.house.table[HBStore.Find(a.house.table, id) + HBSchema.W_THICK];
Thick(b, 120); Net.Run(6); Thick(a, 140); Net.Run(7); Net.As(b, () => b.house._Undo()); Net.Run(9);
bool kept = Now() == 140 && b.house.hand.Said.Last().Contains("someone changed it since"); Console.WriteLine($"{(kept ? "ok   " : "WRONG")} undo after someone else's change: refused, \"{b.house.hand.Said.Last()}\"");
Net.As(a, () => a.house._Undo()); Net.Run(11); bool back = Now() == 120; Net.As(a, () => a.house._Redo()); Net.Run(13); back &= Now() == 140; Console.WriteLine($"{(back ? "ok   " : "WRONG")} own undo and redo");
// a player who is not the owner announces an edit and refuses one on the owner's behalf: nobody listens
var c3 = Net.Join(sample); Net.Run(15); string before = Convert.ToHexString(HBPack.Pack(c3.house.table)); int said = c3.house.hand.Said.Count;
var fake = HBEdit.NewBatch(4); HBEdit.AddDelete(fake, b.house.table, id);
Net.As(b, () => { Net.Send(b, VRC.Udon.Common.Interfaces.NetworkEventTarget.Others, "Applied", new object[] { b.house.table[5], b.house.table[2] + 1, HBEdit.ToBytes(fake), 1, 4 }); Net.Send(b, VRC.Udon.Common.Interfaces.NetworkEventTarget.Others, "Refused", new object[] { c3.player.playerId, 4, 5 }); }); Net.Run(17);
bool deaf = Convert.ToHexString(HBPack.Pack(c3.house.table)) == before && Convert.ToHexString(HBPack.Pack(a.house.table)) == before && c3.house.hand.Said.Count == said; Console.WriteLine($"{(deaf ? "ok   " : "WRONG")} an impostor's announcements are ignored");
// ---- one scene for each fault an outside review found ----
bool all = true; void Scene(string what, bool ok, string more = "") { all &= ok; Console.WriteLine($"{(ok ? "ok   " : "WRONG")} {what} {more}"); }
string Hex(Client c) => Convert.ToHexString(HBPack.Pack(c.house.table)); string Last(Client c) => c.house.hand.Said.LastOrDefault() ?? "";
int First(Client c, Func<int[], int, bool> f) => Enumerable.Range(0, c.house.table[0]).Select(HBStore.At).Where(o => f(c.house.table, o)).Select(o => c.house.table[o]).FirstOrDefault();
void Fresh(out Client x, out Client y) { Net.Reset(3, 0); x = Net.Join(sample); Net.Run(3); y = Net.Join(sample); Net.Run(5); }
{
    Fresh(out var o, out var v); string mine = Hex(o); Net.As(v, () => v.house._NewPlot()); Net.Run(8); bool kept1 = Hex(o) == mine;
    Net.As(o, () => o.house._Allow()); Net.Run(11); bool swapped = o.house.table[0] == 1 && Hex(v) == Hex(o);
    Net.As(o, () => { o.house._NewPlot(); o.house._NewPlot(); }); Net.Run(13); Net.As(o, () => { o.house._BringBack(); o.house._BringBack(); o.house._BringBack(); }); Net.Run(16);
    Scene("a visitor cannot wipe the house; the referee can allow it and get the old one back", kept1 && swapped && o.house.table[0] > 200 && Hex(v) == Hex(o));
}
{
    Fresh(out var o, out var v); int w = First(v, (t, i) => t[i + 1] == 6); Net.As(v, () => { var ops = HBEdit.NewBatch(4); HBEdit.AddDelete(ops, v.house.table, w); v.house.Submit(ops); }); Net.Run(8);
    Net.As(o, () => { o.house.Save(0); o.house.LoadSaved(0); }); Net.Run(11); string plot = Hex(o); Net.As(v, () => v.house._Undo()); Net.Run(13); Scene("undo from the last house does nothing to this one, even where the ids would fit", Hex(o) == plot, $"\"{Last(v)}\"");
}
{
    Fresh(out var o, out var v); int w = First(v, (t, i) => t[i + 1] == 6); Net.As(v, () => { var ops = HBEdit.NewBatch(4); HBEdit.AddDelete(ops, v.house.table, w); v.house.Submit(ops); }); Net.As(o, () => o.house._LoadSample()); string s1 = Hex(o); Net.Run(9);
    Scene("an edit still on its way when the house is replaced is refused", Hex(o) == s1 && Hex(v) == s1, $"\"{Last(v)}\"");
}
{
    Fresh(out var o, out var v); int[] T() => o.house.table; int west = First(o, (t, i) => t[i + 1] == 2 && t[i + 3] == 0 && t[i + 5] == 0), east = First(o, (t, i) => t[i + 1] == 2 && t[i + 3] == 12000 && t[i + 5] == 12000), fl = First(o, (t, i) => t[i + 1] == 4);
    void Move(Client c, int id2, int dx) => Net.As(c, () => { var ops = HBEdit.NewBatch(HBEdit.MAX_OPS); HBTools.MoveWall(c.house.table, ops, id2, dx, 0); c.house.Submit(ops); });
    Move(o, west, -500); Move(v, east, 500); Net.Run(9); int f = HBStore.Find(T(), fl), we = HBStore.Find(T(), west), ea = HBStore.Find(T(), east);
    Scene("two walls moved at once: floor and walls stay together", T()[f + 3] == T()[we + 3] && T()[f + 5] == T()[ea + 3] && Hex(v) == Hex(o), $"\"{Last(v)}\"");
}
{
    Fresh(out var o, out var v); void Chair(int x) => Net.As(v, () => { var ops = HBEdit.NewBatch(1); int q = HBEdit.Add(ops, 1, 0, 6, v.house.level); new[] { x, 3000, 0, 4, 500, 500, 500 }.CopyTo(ops, q + 3); v.house.Submit(ops); });
    int n0 = o.house.table[0]; Chair(1000); Net.Run(6); Chair(2000); Net.Run(7); Net.As(v, () => { v.house._Undo(); v.house._Undo(); }); Net.Run(9); int n1 = o.house.table[0]; Net.As(v, () => v.house._Undo()); Net.Run(11);
    Scene("undo pressed twice at once costs no history", n1 == n0 + 1 && o.house.table[0] == n0);
}
{
    Fresh(out var o, out var v); void Chair2(int x) => Net.As(v, () => { var ops = HBEdit.NewBatch(1); int q = HBEdit.Add(ops, 1, 0, 6, v.house.level); new[] { x, 3000, 0, 4, 500, 500, 500 }.CopyTo(ops, q + 3); v.house.Submit(ops); });
    int n0 = o.house.table[0]; Chair2(1000); Net.Run(6); Chair2(2000); Net.As(v, () => v.house._Undo()); Net.Run(8); Net.As(v, () => v.house._Undo()); Net.Run(9); Net.As(v, () => v.house._Undo()); Net.Run(11);
    Scene("undo right after an edit reverses the right steps", o.house.table[0] == n0);
}
{
    // wiring is many batches and one step: one undo takes them all, one redo brings them back, the edit before stays
    Fresh(out var o, out var v); int n0 = o.house.table[0]; void Chairs(int group, int x) { var ops = HBEdit.NewBatch(1); int q = HBEdit.Add(ops, 1, 0, 6, v.house.level); new[] { x, 3000, 0, 4, 500, 500, 500 }.CopyTo(ops, q + 3); v.house.SubmitGroup(ops, group); }
    Net.As(v, () => Chairs(0, 500)); Net.Run(6); int g = 0; Net.As(v, () => g = v.house.NewGroup("wiring")); for (int i = 0; i < 4; i++) { Net.As(v, () => Chairs(g, 1000 + i * 600)); Net.Run(7 + i); }
    int full = o.house.table[0]; Net.As(v, () => v.house._Undo()); Net.Run(14); int less = o.house.table[0]; string undid = Last(v); Net.As(v, () => v.house._Redo()); Net.Run(18); int again = o.house.table[0]; Net.As(v, () => { v.house._Undo(); }); Net.Run(22); Net.As(v, () => v.house._Undo()); Net.Run(24);
    Scene("a group is one step for undo and redo", full == n0 + 5 && less == n0 + 1 && again == full && o.house.table[0] == n0 && Hex(v) == Hex(o), $"\"{undid}\"");
}
{
    Fresh(out var o, out var v); Net.Run(9); Net.Leave(v); var late1 = Net.Join(sample); string h1 = Hex(o); // knows nothing yet when it inherits
    var third = Net.Join(sample); Net.Run(12); string full = string.Join(",", third.house.table[8..]); var fresh = Net.Join(sample);
    foreach (var x in Net.All.Where(x => x.here)) { x.owner = fresh.player; Net.As(x, () => x.house.OnOwnershipTransferred(fresh.player)); } Net.Run(16);
    Scene("a player who inherits before the house arrived gets it from the others", Net.All.Where(x => x.here).All(x => string.Join(",", x.house.table[8..]) == full));
}
{
    var t = HBStore.Create(50, 0, 100); var bk = HBEdit.NewBatch(4); var ops = HBEdit.NewBatch(4); int q = HBEdit.Add(ops, 1, -1, 1, 0); ops[q + 4] = 2440; HBEdit.AddWall(ops, 0, -1, 0, 0, 3000, 0, 2440, 115, 0); HBEdit.Apply(t, ops, bk); int next = t[1];
    ops[0] = 0; HBEdit.AddWall(ops, 0, 1, 0, 2000, 3000, 2000, 2440, 115, 0); HBEdit.AddWall(ops, 90, 1, 0, 3000, 3000, 3000, 2440, 115, 0); int c1 = HBEdit.Apply(t, ops, bk);
    ops[0] = 0; HBEdit.Add(ops, 2, 2, 0, 0); q = HBEdit.Add(ops, 1, 2, 1, 0); ops[q + 4] = 2440; int c2 = HBEdit.Apply(t, ops, bk);
    Scene("refused batches use up no ids, and an id never changes kind", c1 != 0 && c2 != 0 && t[1] == next && t[HBStore.At(1) + 1] == 2);
}
{
    Fresh(out var o, out var v); Net.Run(9); var e = Net.Join(sample, true); Net.Run(11); Scene("a snapshot that arrives before Start is not lost", Hex(e) == Hex(o));
    int w = First(o, (t, i) => t[i + 1] == 2), kind = 0; var ops = HBEdit.NewBatch(1); int q = HBEdit.Add(ops, 1, w, 1, 0); ops[q + 4] = 2440; string b4 = Hex(o); Net.As(v, () => v.house.Submit(ops)); Net.Run(13); kind = o.house.table[HBStore.Find(o.house.table, w) + 1];
    Scene("a wall cannot be turned into a level", kind == 2 && Hex(o) == b4);
}
// ---- who may build, and starting empty (second round) ----
bool Flag(Client c, string name) => (bool)typeof(HBHouse).GetField(name).GetValue(c.house);
bool Has(string name) => typeof(HBHouse).GetField(name) != null;
void Chair3(Client c, int x) => Net.As(c, () => { var ops = HBEdit.NewBatch(1); int q = HBEdit.Add(ops, 1, 0, 6, c.house.level); new[] { x, 3000, 0, 4, 500, 500, 500 }.CopyTo(ops, q + 3); c.house.Submit(ops); });
void SetLock(Client c, bool on) => Net.As(c, () => Net.Call(c.house, "SetLock", on));
if (!Has("locked")) Scene("this world has a lock", false);
else
{
    Fresh(out var o, out var v); double at = Net.Now; void Go(double s) { at += s; Net.Run(at); }
    bool Only(Client c) => Last(c).StartsWith("Only " + o.player.displayName + " builds here now");
    Chair3(v, 1000); Go(3); string his = Hex(o); SetLock(o, true); Go(3);
    Scene("the lock reaches the others", Flag(o, "locked") && Flag(v, "locked") && Hex(v) == his);
    Chair3(v, 2000); Go(3); bool edit = Hex(o) == his && Hex(v) == his && Only(v); string why = Last(v);
    Net.As(v, () => v.house._Undo()); Go(3); bool undo = Hex(o) == his && Hex(v) == his && Last(v).Contains("Only "); string saidUndo = Last(v);
    Net.As(v, () => v.house.Route()); Go(6); bool route = Hex(o) == his && Hex(v) == his;
    int heard = o.house.hand.Said.Count; Net.As(v, () => v.house._NewPlot()); Go(4); bool offer = o.house.offer.Length == 0; Net.As(o, () => o.house._Allow()); Go(3); offer &= Hex(o) == his && Hex(v) == his; string saidOffer = Last(v);
    Scene("while locked another player's edit is refused, with the reason", edit, $"\"{why}\"");
    Scene("and so is an undo", undo, $"\"{saidUndo}\""); Scene("and wiring or pipes", route); Scene("and the offer of another house", offer, $"\"{saidOffer}\"");
    Chair3(o, 3000); Go(3); Scene("the one who locked it still builds, and all see it", Hex(o) != his && Hex(v) == Hex(o)); string now = Hex(o);
    // someone who bends the rules sends the edit straight to everybody, or tries to open the lock
    SetLock(v, false); Go(3); Scene("another player cannot open the lock", Flag(o, "locked") && Flag(v, "locked"));
    var late = Net.Join(sample); Go(6); Chair3(late, 3500); Go(3); Scene("a late joiner knows of the lock and is refused as well", Flag(late, "locked") && Hex(late) == now && Hex(o) == now && Only(late), $"\"{Last(late)}\"");
    Net.Leave(o); Go(8); bool holds = Flag(v, "locked") && Flag(late, "locked"); Chair3(late, 3500); Go(3); bool deafTo = Hex(late) == Hex(v) && Last(late).StartsWith("Only " + v.player.displayName); string saidLate = Last(late);
    string was2 = Hex(v); Chair3(v, 4000); Go(3); bool heir = Hex(v) != was2 && Hex(late) == Hex(v);
    Scene("when he leaves, the lock stays and the next one holds it", holds && deafTo && heir, $"lock {holds}, others refused {deafTo}, heir builds {heir}; \"{saidLate}\"");
    SetLock(v, false); Go(3); was2 = Hex(v); Chair3(late, 4500); Go(3); Scene("he opens it, and everybody builds again", !Flag(late, "locked") && Hex(v) != was2 && Hex(late) == Hex(v));
    was2 = Hex(v); Net.As(late, () => late.house.Route()); Go(12); Scene("and draws wiring again, so refusing it meant something", Hex(v) != was2 && Hex(late) == Hex(v), $"\"{Last(late)}\"");
}
{
    // an edit under way while the lock is set: refused or accepted, but the same for all
    int differ = 0, open = 0;
    if (Has("locked")) for (int seed = 0; seed < 40; seed++)
    {
        Net.Reset(seed, 0.1); var o = Net.Join(sample); Net.Run(3); var v = Net.Join(sample); var w = Net.Join(sample); Net.Run(8); double at = 8; var r = new Random(seed);
        for (int i = 0; i < 20; i++) { if (i % 5 == 2) SetLock(o, i % 10 == 2); Net.As(v, () => Act(v, r)); Net.As(w, () => Act(w, r)); at += r.NextDouble() * 0.3; Net.Run(at); }
        SetLock(o, true); Net.Run(at + 25);
        if (Hex(o) != Hex(v) || Hex(o) != Hex(w)) differ++; if (!Flag(v, "locked") || !Flag(w, "locked")) open++;
    }
    if (Has("locked")) Scene("locked and opened amid edits, one event in ten lost: one house, one lock", differ == 0 && open == 0, $"{differ} of 40 differ, {open} with a wrong lock");
}
if (!Has("untouched")) Scene("this world knows whether anybody has edited", false);
else
{
    void Empty(Client c) => Net.As(c, () => Net.Call(c.house, "StartEmpty")); bool Bare(Client c) => c.house.table[0] == 1;
    Fresh(out var o, out var v); double at = Net.Now; void Go(double s) { at += s; Net.Run(at); }
    bool both = Flag(o, "untouched") && Flag(v, "untouched"); Empty(v); Go(4);
    Scene("a visitor may start empty while nobody has edited; the example is kept", both && Bare(o) && Bare(v) && !Flag(o, "untouched") && !Flag(v, "untouched"), $"\"{Last(v)}\"");
    Net.As(o, () => o.house._BringBack()); Go(4); Scene("and can be brought back", o.house.table[0] > 200 && Hex(v) == Hex(o) && !Flag(v, "untouched"));
    Fresh(out o, out v); at = Net.Now; Chair3(o, 1000); Empty(v); Go(4); // the first edit and the wish cross on the way
    Scene("a wish that crosses the first edit does nothing", o.house.table[0] > 200 && Hex(v) == Hex(o), $"\"{Last(v)}\"");
    var late = Net.Join(sample); Go(6); Empty(late); Go(4); Scene("nor can a late joiner start empty in a house others built", !Flag(late, "untouched") && o.house.table[0] > 200 && Hex(late) == Hex(o));
    Fresh(out o, out v); at = Net.Now; Net.Leave(o); Go(6); bool still = Flag(v, "untouched"); Chair3(v, 1000); Go(3); var next = Net.Join(sample); Go(6);
    Scene("the flag survives a change of referee", still && !Flag(v, "untouched") && !Flag(next, "untouched"), $"before {still}");
    if (Has("locked")) { Fresh(out o, out v); at = Net.Now; SetLock(o, true); Go(3); Empty(v); Go(4); Scene("not while it is locked", o.house.table[0] > 200 && Hex(v) == Hex(o), $"\"{Last(v)}\""); }
}
{
    // what others see of a stroke. A place is taken by its drawer; which one it is does not matter.
    int Shown(Client c, string who) => Enumerable.Range(0, c.others.lines.Length).Where(i => c.others.lines[i].enabled && c.others.names[i].gameObject.activeSelf && c.others.names[i].text == who).DefaultIfEmpty(-1).First();
    int Lit(Client c) => c.others.lines.Count(l => l.enabled);
    Fresh(out var o, out var v); double at = Net.Now; int lv = o.house.level; string h0 = Hex(o); int sent0 = Net.Events;
    Net.Play(at += 2); Scene("nobody draws: nothing is sent", Net.Strokes.Count == 0 && Net.Events == sent0);
    int x = 0; double begun = Net.Now; Net.Play(at += 3, () => Net.As(v, () => v.others.Mine(HBOthers.RECT, lv, 1000, 2000, 3000 + 10 * ++x, 5000, 0)));
    var gaps = Net.Strokes.Zip(Net.Strokes.Skip(1), (p, q) => q.at - p.at).ToArray(); int n = Net.Strokes.Count, seen = Shown(o, v.player.displayName);
    Scene("a stroke goes out at most five times a second", n >= 12 && n <= 16 && gaps.Min() > 0.199, $"{n} in 3 s, closest {gaps.Min() * 1000:F0} ms");
    Scene("the other sees it with the name, the one who draws does not", seen >= 0 && Lit(o) == 1 && Lit(v) == 0);
    var l = o.others.lines[Math.Max(0, seen)]; double end = (3000 + 10 * x) / 1000.0;
    Scene("and where it is", l.positionCount == 4 && l.loop && Math.Abs(l.At[0].x - 1) < 0.001 && Math.Abs(l.At[0].z - 2) < 0.001 && Math.Abs(l.At[2].z - 5) < 0.001 && Math.Abs(l.At[2].x - end) < 0.25, $"far corner {l.At[2].x:F2}, drawn {end:F2}");
    n = Net.Strokes.Count; Net.Play(at += 0.5, () => Net.As(v, () => v.others.Mine(HBOthers.RECT, lv, 1000, 2000, 3000 + 10 * x, 5000, 0))); Scene("held still it is not sent again", Net.Strokes.Count <= n + 1);
    Net.As(v, () => v.others.Stop()); Net.Play(at += 1.4); Scene("a second after the last it is gone, and nothing more is sent", Lit(o) == 0 && Net.Strokes.Count <= n + 1);
    // nonsense, and another's name: there is no name in the message to forge
    n = Lit(o); foreach (var bad in new[] { new object[] { 9, lv, 0, 0, 1, 1, 0, 500 }, new object[] { 1, 987654, 0, 0, 1, 1, 0, 501 }, new object[] { 1, lv, int.MinValue, 0, int.MaxValue, 1, 0, 502 }, new object[] { 1, o.house.table[HBStore.At(5)] == lv ? lv + 1 : o.house.table[HBStore.At(5)], 0, 0, 1, 1, 0, 503 } })
        Net.As(v, () => Net.Send(v, VRC.Udon.Common.Interfaces.NetworkEventTarget.Others, "Stroke", bad, typeof(HBOthers)));
    Net.Play(at += 0.5); Scene("nonsense draws nothing", Lit(o) == 0);
    Net.Clogged = true; n = Net.Strokes.Count; Net.Play(at += 1, () => Net.As(v, () => v.others.Mine(HBOthers.SEGMENT, lv, 0, 0, 10 * ++x, 0, 0))); bool quiet2 = Net.Strokes.Count == n; Net.Clogged = false; Net.Play(at += 0.5, () => Net.As(v, () => v.others.Mine(HBOthers.SEGMENT, lv, 0, 0, 10 * ++x, 0, 0)));
    Scene("on a busy network it is left out, not saved up", quiet2 && Net.Strokes.Count - n <= 4 && Lit(o) == 1, $"{Net.Strokes.Count - n} after it cleared");
    var w = Net.Join(sample); Net.Run(at += 4); for (int k = 0; k < 3; k++) Net.Join(sample); Net.Run(at += 4); var all6 = Net.All.Where(c => c.here && c != o).ToList();
    Net.Play(at += 1, () => { ++x; foreach (var c in all6) Net.As(c, () => c.others.Mine(HBOthers.BOX, lv, 10 * x, 0, 500, 500, 90)); }); int places = o.others.lines.Length;
    Scene("more drawers than lines: as many as there are lines, nothing breaks", Lit(o) == places && all6.Count > places, $"{all6.Count} draw, {places} lines");
    var gone = all6.First(c => Shown(o, c.player.displayName) >= 0); Net.Leave(gone); Net.Play(Net.Now + 0.3); Scene("one who leaves takes his outline along", Shown(o, gone.player.displayName) < 0);
    Net.Play(Net.Now + 2); Scene("none of this touched the house", Net.All.Where(c => c.here).All(c => Hex(c) == h0) && Lit(o) == 0);
}
// ---- an outside review of the second round; each failed before its fix ----
// what stands, whatever the order in the table and the counters in its head
string Rows(Client c) { var t = c.house.table; return string.Join("|", Enumerable.Range(0, t[0]).Select(i => string.Join(",", t[HBStore.At(i)..HBStore.At(i + 1)])).OrderBy(z => z, StringComparer.Ordinal)); }
int Kinds(Client c, int kind) => Enumerable.Range(0, c.house.table[0]).Count(i => c.house.table[HBStore.At(i) + 1] == kind);
void Trio(int seed, out Client x, out Client y, out Client z, string from = null) { from ??= sample; Net.Reset(seed, 0); x = Net.Join(from); Net.Run(3); y = Net.Join(from); Net.Run(5); z = Net.Join(from); Net.Run(8); }
string dry; { Net.Reset(1, 0); var x = Net.Join(sample); Net.Run(3); var t = x.house.table; foreach (int id9 in Enumerable.Range(0, t[0]).Select(HBStore.At).Where(o => t[o + 1] == HBSchema.K_ELECTRICAL || t[o + 1] == HBSchema.K_PLUMBING).Select(o => t[o]).ToList()) HBStore.Delete(t, id9); var bd = HBPack.Pack(t); dry = HBPack.ToText(bd, 0, bd.Length); }
double drawing; { Trio(1, out var o, out var v, out var w, dry); Net.As(v, () => v.house.Route()); while (Net.Now < 60 && !Last(v).Contains("drawn")) Net.Run(Net.Now + 0.05); drawing = Net.Now - 8; Scene("wires and pipes are drawn in the bare example", Services(o) > 300 && Hex(o) == Hex(v), $"{Services(o)} in {drawing:F1} s"); }
int Services(Client c) => Kinds(c, HBSchema.K_ELECTRICAL) + Kinds(c, HBSchema.K_PLUMBING);
{
    // 1: the house is replaced while somebody's wiring is being worked out
    int bad = 0; string at1 = "";
    for (int k = 0; k < 24; k++)
    {
        Trio(1, out var o, out var v, out var w, dry); Net.As(o, () => o.house._LoadSample()); Net.Run(12); string want = Rows(o);
        Net.As(k % 2 == 0 ? o : v, () => (k % 2 == 0 ? o : v).house.Route()); Net.Run(12 + (k + 0.5) * drawing / 24); Net.As(o, () => o.house._LoadSample()); Net.Run(12 + drawing * 2 + 10);
        if (Rows(o) != want || Hex(v) != Hex(o) || Hex(w) != Hex(o)) { bad++; at1 += $" {(k + 0.5) * drawing / 24:F1}"; }
    }
    Scene("review 1: wiring under way does not touch a house that was loaded meanwhile", bad == 0, $"{bad} of 24 wrong{(bad > 0 ? ", loaded after s:" + at1 : "")}");
}
{
    // 2: one's own edit in the middle of it. Refused or not: one undo takes all wires and pipes, and never half of them
    int bad = 0, tried = 0, waits = 0; string said2 = "";
    for (int k = 0; k < 24; k++)
    {
        Trio(1, out var o, out var v, out var w, dry); string h0 = Rows(o); Net.As(v, () => v.house.Route()); Net.Run(8 + (k + 0.5) * drawing / 24);
        if (Services(o) > 0) tried++;
        int told = v.house.hand.Said.Count; Chair3(v, 1000); Net.Run(Net.Now + 1); bool stood = Rows(o).Contains(",1000,3000,0,4,500,500,500"); if (v.house.hand.Said.Skip(told).Any(z => z.Contains("moment"))) { waits++; said2 = v.house.hand.Said.Skip(told).First(z => z.Contains("moment")); }
        double end2 = 8 + drawing * 2 + 10; Net.Run(end2); Net.As(v, () => v.house._Undo()); Net.Run(end2 + 6); if (stood) { Net.As(v, () => v.house._Undo()); Net.Run(end2 + 12); }
        if (Rows(o) != h0 || Hex(v) != Hex(o)) bad++;
    }
    Scene("review 2: an own edit amid wiring does not split its undo", bad == 0 && tried > 3, $"{bad} of 24 wrong, in {tried} the first pipes stood already, {waits} told to wait \"{said2}\"");
    Trio(1, out var o2, out var v2, out var w2, dry); Net.As(v2, () => v2.house.Route()); Net.Run(8 + drawing / 2); Chair3(w2, 1000); Net.Run(8 + drawing * 2 + 10);
    Scene("review 2: the others go on building meanwhile", Rows(o2).Contains(",1000,3000,0,4,500,500,500") && Hex(o2) == Hex(v2) && Hex(o2) == Hex(w2));
}
{
    // 7: the referee locks and is gone before the one who follows has heard of it, though another has
    int bad = 0, tried = 0;
    for (int seed = 0; seed < 60; seed++)
    {
        Trio(seed, out var o, out var v, out var w); Net.Deaf = v; SetLock(o, true); double t0 = Net.Now;
        while (Net.Now < t0 + 3 && !(Flag(w, "locked") || Flag(v, "locked"))) Net.Run(Net.Now + 0.005);
        if (Flag(v, "locked") || !Flag(w, "locked")) continue; tried++; // v inherits: he has been here longer
        Net.Leave(o); Net.Run(Net.Now + 0.6); Net.Deaf = null; Net.Run(Net.Now + 12); if (!Flag(v, "locked") || !Flag(w, "locked")) bad++;
    }
    Scene("review 7: a lock only some have heard of outlives the referee who set it", bad == 0 && tried > 5, $"{bad} of {tried} lost");
    bad = 0; tried = 0;
    for (int seed = 0; seed < 60; seed++)
    {
        Trio(seed, out var o, out var v, out var w); SetLock(o, true); Net.Run(Net.Now + 4); Net.Deaf = v; SetLock(o, false); double t0 = Net.Now;
        while (Net.Now < t0 + 3 && Flag(w, "locked") && Flag(v, "locked")) Net.Run(Net.Now + 0.005);
        if (!Flag(v, "locked") || Flag(w, "locked")) continue; tried++;
        Net.Leave(o); Net.Run(Net.Now + 0.6); Net.Deaf = null; Net.Run(Net.Now + 12); if (Flag(v, "locked") || Flag(w, "locked")) bad++;
    }
    Scene("review 7: and so does opening it again: the newest word wins", bad == 0 && tried > 5, $"{bad} of {tried} wrong");
}
{
    // 8: a download that takes its time
    string Code(Client c) { var b8 = HBPack.Pack(c.house.table); return HBPack.ToText(b8, 0, b8.Length); }
    void Arrives(Client c, string code) => Net.As(c, () => c.house.OnStringLoadSuccess(new VRC.SDK3.StringLoading.Fetched { Result = code }));
    Trio(1, out var o, out var v, out var w); string whole = Code(o); Net.As(o, () => o.house._NewPlot()); Net.Run(12); string bare8 = Rows(o);
    Net.As(o, () => o.house._LoadUrl()); Net.Run(14); Arrives(o, whole); Net.Run(17); Scene("review 8: a house from the web is loaded when nothing has changed since", o.house.table[0] > 200 && Hex(v) == Hex(o));
    Net.As(o, () => o.house._NewPlot()); Net.Run(20); Net.As(o, () => o.house._LoadUrl()); Net.Run(21); Chair3(o, 1000); Net.Run(23); string mine8 = Rows(o); Arrives(o, whole); Net.Run(26);
    Scene("review 8: not over what was built while it was on its way", Rows(o) == mine8 && mine8 != bare8 && Hex(v) == Hex(o), $"\"{Last(o)}\"");
    Net.As(o, () => o.house._NewPlot()); Net.Run(30); Net.As(o, () => o.house._LoadUrl()); Net.Run(31); Chair3(w, 1000); Net.Run(33); mine8 = Rows(o); Arrives(o, whole); Net.Run(36);
    Scene("review 8: nor over what another built meanwhile", Rows(o) == mine8 && Hex(w) == Hex(o), $"\"{Last(o)}\"");
    Net.As(o, () => o.house._LoadUrl()); Net.Run(38); Arrives(o, whole); Net.Run(41); Scene("review 8: asked again and pressed again, it is loaded", o.house.table[0] > 200 && Hex(w) == Hex(o), $"\"{Last(o)}\"");
}
{
    // 9: the referee locks while a guest's wiring is under way: all of it or none of it
    int bad = 0, half = 0;
    for (int k = 0; k < 30; k++)
    {
        Trio(1, out var o, out var v, out var w, dry); string h0 = Rows(o); Net.As(v, () => v.house.Route()); Net.Run(8 + (k + 0.5) * drawing / 30); bool begun = Rows(o) != h0;
        SetLock(o, true); Net.Run(8 + drawing * 2 + 15); bool none = Rows(o) == h0, all9 = v.house.hand.Said.Any(z => z.Contains("wiring drawn")); if (begun && !all9) half++;
        if (!none && !all9 || Hex(v) != Hex(o)) bad++;
    }
    Scene("review 9: a lock amid a guest's wiring leaves all of it or none", bad == 0 && half > 0, $"{bad} of 30 half done; {half} were caught in the middle");
}
{
    // 10: previews nobody could have drawn
    Fresh(out var o, out var v); double at = Net.Now; int lv = o.house.level, n = 7000; string wrong = ""; const int BIG = 400000;
    void Shot(string what, bool good, params object[] a10)
    {
        Net.As(v, () => Net.Send(v, VRC.Udon.Common.Interfaces.NetworkEventTarget.Others, "Stroke", a10, typeof(HBOthers))); Net.Play(at += 0.5);
        if ((Lit(o) > 0) != good) wrong += " [" + what + (good ? " not shown]" : " shown]"); Net.Play(at += 1.2);
    }
    int Lit(Client c) => c.others.lines.Count(l => l.enabled);
    Shot("a chair", true, 3, lv, 1000, 1000, 500, 500, 90, ++n); Shot("width 0", false, 3, lv, 1000, 1000, 0, 500, 0, ++n); Shot("depth -500", false, 3, lv, 1000, 1000, 500, -500, 0, ++n);
    Shot("a box 400 m wide", false, 3, lv, 0, 0, BIG, 500, 0, ++n); Shot("a room 400 m wide", false, 1, lv, 0, 0, BIG, 5000, 0, ++n); Shot("a wall out to 400 m", false, 2, lv, 0, 0, 0, BIG, 0, ++n);
    Shot("a room", true, 1, lv, 0, 0, 5000, 4000, 0, ++n); Shot("a wall", true, 2, lv, 0, 0, 5000, 0, 0, ++n); Shot("number -5", false, 2, lv, 0, 0, 5000, 0, 0, -5); Shot("a chair turned -90", true, 3, lv, 0, 0, 500, 500, -90, ++n);
    Scene("review 10: previews of impossible size or number are not drawn, sane ones are", wrong == "", wrong);
    // the counter starts again at 0 after a million: the drawing must not stand still for it
    void Seq(int s, int x) => Net.As(v, () => Net.Send(v, VRC.Udon.Common.Interfaces.NetworkEventTarget.Others, "Stroke", new object[] { 2, lv, 0, 0, x, 0, 0, s }, typeof(HBOthers)));
    double End() => o.others.lines.Where(l => l.enabled).Select(l => (double)l.At[1].x).DefaultIfEmpty(-1).First();
    Seq(1048574, 1000); Net.Play(at += 0.3); Seq(1048575, 2000); Net.Play(at += 0.3); Seq(0, 3000); Net.Play(at += 0.3); Seq(1, 4000); Net.Play(at += 0.3); double after = End(); Seq(1048575, 2000); Net.Play(at += 0.3);
    Scene("review 10: the numbers may start again at 0, and an old message stays old even then", Math.Abs(after - 4) < 0.001 && Math.Abs(End() - 4) < 0.001, $"end at {after:F1} m, after the old one {End():F1} m");
}
{
    // 11: a house code leaves out what HBServices drew; the referee draws it again, once and unasked
    int Lines(Client c, int kind) => Enumerable.Range(0, c.house.table[0]).Select(HBStore.At).Count(i => c.house.table[i + 1] == kind && c.house.table[i + HBSchema.R_AUTO] == 1);
    void Paste(Client c, string code) => Net.As(c, () => { c.house.codeField.text = code; c.house._LoadCode(); });
    int Presses(params Client[] all11) => all11.Sum(c => c.house.hand.Said.Count(z => z.StartsWith("Drawing ")));
    Trio(1, out var o, out var v, out var w); Net.As(v, () => v.house._ShowCode()); string code = v.house.codeField.text; string whole = Rows(o);
    Net.As(o, () => o.house._NewPlot()); Net.Run(12); Paste(o, "Here you go:\n> " + code[..100] + "\n> " + code[100..] + "\nhave fun"); Net.Run(12.05); bool bare = Lines(o, 7) == 0 && o.house.table[0] > 80; Net.Run(16 + drawing * 2);
    bool all11 = Lines(o, 7) > 100 && Lines(o, 8) > 60 && Hex(v) == Hex(o) && Hex(w) == Hex(o) && o.house.table[HBSchema.WANTS] == 3; int again = Presses(o, v, w); Net.Run(Net.Now + 20);
    Scene("a pasted house code ends with pipes and wiring drawn for all, by one player, once", bare && all11 && again == 1 && Presses(o, v, w) == 1, $"{code.Length} characters, {Lines(w, 7)} + {Lines(w, 8)} lines, \"{Last(o)}\"");
    Net.As(o, () => o.house._ShowCode()); Scene("and gives the same code again", o.house.codeField.text == code);
    Net.As(o, () => o.house._Undo()); Net.Run(Net.Now + 6); Net.As(o, () => o.house._ShowCode()); bool gone = Lines(o, 7) == 0 && Lines(o, 8) == 0 && o.house.table[HBSchema.WANTS] == 0 && Hex(w) == Hex(o); Net.Run(Net.Now + 10);
    Scene("one undo takes them out, and then the house no longer asks for them", gone && Lines(o, 7) == 0 && o.house.codeField.text != code);
    var cut = o.house.table[HBSchema.BASELINE]; Paste(o, code[..^9]); Net.Run(Net.Now + 2); Scene("half a code changes nothing", o.house.table[HBSchema.BASELINE] == cut, $"\"{Last(o)}\"");
    var part = HBStore.Create(1000, 0, 100); HBCode.Read(code, part); part[HBSchema.WANTS] = 1; Paste(o, HBCode.Write(part, 0)); Net.Run(Net.Now + drawing + 8); Scene("a house that only asks for pipes gets only pipes", Lines(v, 8) > 60 && Lines(v, 7) == 0 && v.house.table[HBSchema.WANTS] == 1, $"\"{Last(o)}\"");
    Paste(v, code); Net.Run(Net.Now + 2); Net.As(o, () => o.house._Allow()); Net.Run(Net.Now + drawing * 2 + 8); Scene("a guest's code, once allowed, is drawn by the referee", Lines(v, 7) > 100 && Hex(v) == Hex(o) && Presses(v, w) == 0);
    int stuck = 0; for (int k = 0; k < 16; k++)
    {
        Trio(k, out o, out v, out w); Paste(o, code); Net.Run(8 + (k + 0.5) * drawing / 16); int had = Lines(v, 7) + Lines(v, 8); Net.Leave(o); Net.Run(Net.Now + drawing * 2 + 12);
        if (Hex(v) != Hex(w) || (had == 0 && Lines(v, 7) < 100)) { stuck++; Console.WriteLine($"  k {k} count {v.house.table[0]} {w.house.table[0]} wants {v.house.table[7]} lines {Lines(v,7)} {Lines(v,8)} had {had} {string.Join("/", v.house.hand.Said)}"); }
    }
    Scene("when the referee leaves before the first line stands, the next one draws them", stuck == 0, $"{stuck} of 16 wrong");
}
Net.Reset(1, 0); a = Net.Join(sample); Net.Run(3); b = Net.Join(sample); Net.Run(5);
var log = new StringWriter(); UnityEngine.Debug.Out = s => log.WriteLine("2026.12.21 22:00:00 Log        -  " + s); Net.As(b, () => b.house._WriteLog()); Net.Run(20);
File.WriteAllText(args.Length > 2 ? args[2] : "out/output_log_sim.txt", "noise before\n" + log + "noise after\n"); File.WriteAllBytes("out/sim.bin", HBPack.Pack(b.house.table));
return failed == 0 && kept && back && deaf && all ? 0 : 1;

static void Act(Client c, Random r)
{
    var h = c.house; if (h.table == null || h.table[0] == 0 || h.level == 0) return;
    int dice = r.Next(10); if (dice == 0) { h._Undo(); return; } if (dice == 1) { h._Redo(); return; }
    int o = HBStore.At(r.Next(h.table[0])); var ops = HBEdit.NewBatch(64);
    if (dice == 2) HBEdit.AddDelete(ops, h.table, h.table[o]);
    else if (dice < 5) HBEdit.AddWall(ops, 0, h.level, r.Next(-90, 90) * 100, r.Next(-90, 90) * 100, r.Next(-90, 90) * 100, r.Next(-90, 90) * 100, 2440, 115, 0);
    else if (h.table[o + 1] == 2) HBTools.MoveWall(h.table, ops, h.table[o], (r.Next(5) - 2) * 100, (r.Next(5) - 2) * 100);
    else { int q = HBEdit.AddCopy(ops, h.table, h.table[o]); ops[q + 3 + r.Next(3)] += (r.Next(11) - 5) * 50; }
    if (ops[0] > 0) h.Submit(ops);
}
