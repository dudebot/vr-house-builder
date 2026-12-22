// Several players edit one house over a bad network. At the end everyone must hold the same bytes.
using System;
using System.IO;
using System.Linq;
using HouseBuilder;

string sample = File.ReadAllText(args[0]).Trim();
int runs = args.Length > 1 ? int.Parse(args[1]) : 200, failed = 0; long edits = 0, refused = 0; double worst = 0;
foreach (var (title, loss, leave, late, load) in new[] { ("steady network", 0.0, false, false, false), ("late joiners", 0.0, false, true, false), ("owner leaves in the middle", 0.0, true, true, false), ("one event in ten lost, owner leaves", 0.1, true, true, false), ("all of that and houses loaded", 0.1, true, true, true) })
{
    int bad = 0, ev = 0, drop = 0, by = 0, snaps = 0, done = 0;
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
            if (load && k % 30 == 15) { var d = Net.All.First(x => x.here); Net.As(d, () => { if (k % 60 == 15) d.house._LoadSample(); else d.house._BringBack(); }); }
        }
        // the hardest moment: the owner accepts an edit, only some hear of it, the owner is gone, nobody edits again
        if (leave) { var o = Net.All.First(x => x.here && x.owner == x.player); double was = Net.Loss; Net.Loss = 0.5; for (int k = 0; k < 3; k++) Net.As(o, () => Act(o, r)); Net.Leave(o); Net.Loss = was; }
        double quiet = Net.Now; string[] state = null;
        for (int w = 0; w < 200; w++) { Net.Run(Net.Now + 0.1); state = Net.All.Where(x => x.here).Select(x => Convert.ToHexString(HBPack.Pack(x.house.table))).ToArray(); if (state.Distinct().Count() == 1) break; }
        Net.Run(Net.Now + 6); state = Net.All.Where(x => x.here).Select(x => Convert.ToHexString(HBPack.Pack(x.house.table))).ToArray();
        bool same = state.Distinct().Count() == 1 && Net.All.Where(x => x.here).All(x => HBRules.CheckAll(x.house.table));
        if (!same && bad < 4) foreach (var x in Net.All.Where(x => x.here).Take(1)) for (int i = 0; i < x.house.table[0]; i++) { int o = HBStore.At(i), c = HBRules.CheckRecord(x.house.table, o); if (c != 0) Console.WriteLine($"  record {string.Join(",", x.house.table[o..(o + 12)])}: {HBRules.Text(c)}"); }
        if (!same) { bad++; if (bad < 4) Console.WriteLine($"  seed {seed}: " + string.Join(" | ", Net.All.Where(x => x.here).Select(x => $"player {x.player.playerId}{(x.owner == x.player ? " owner" : "")} baseline {x.house.table[5]} revision {x.house.table[2]} count {x.house.table[0]}"))); }
        worst = Math.Max(worst, Net.Now - 6 - quiet); ev += Net.Events; drop += Net.Dropped; by += Net.Bytes; snaps += Net.Snapshots; refused += Net.All.Sum(x => x.house.hand.Said.Count(s => s.StartsWith("Not placed") || s.StartsWith("Cannot")));
    }
    failed += bad; edits += done;
    Console.WriteLine($"{(bad == 0 ? "ok   " : "WRONG")} {title}: {runs - bad} of {runs} sessions end with one house; {done / runs} actions, {ev / runs} events ({drop / runs} lost), {snaps / runs} snapshots, {by / runs / 1000} KB a session");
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
var log = new StringWriter(); UnityEngine.Debug.Out = s => log.WriteLine("2026.12.21 22:00:00 Log        -  " + s); Net.As(b, () => b.house._WriteLog()); Net.Run(20);
File.WriteAllText(args.Length > 2 ? args[2] : "out/output_log_sim.txt", "noise before\n" + log + "noise after\n"); File.WriteAllBytes("out/sim.bin", HBPack.Pack(b.house.table));
return failed == 0 && kept && back && deaf ? 0 : 1;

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
