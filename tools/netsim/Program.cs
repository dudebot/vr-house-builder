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
