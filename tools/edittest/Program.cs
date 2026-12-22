using HouseBuilder;
using static HouseBuilder.HBSchema;

// Random gestures against the kernel, thousands of them, and after each one the promises it has to keep.
// Usage: edittest [sequences] [steps] [seed] [v]     Exit code 1 and the first failing sequences when a promise breaks.
if (args.Length > 1 && args[0] == "trace") return Trace.Write(args[1], args.Length > 2 ? int.Parse(args[2]) : 3000);
int sequences = args.Length > 0 ? int.Parse(args[0]) : 400, steps = args.Length > 1 ? int.Parse(args[1]) : 60, seed = args.Length > 2 ? int.Parse(args[2]) : 1;
int[] ops = HBEdit.NewBatch(HBEdit.MAX_OPS), tmp = HBEdit.NewBatch(HBEdit.MAX_OPS), undo = HBEdit.NewBatch(HBEdit.MAX_OPS), redo = HBEdit.NewBatch(HBEdit.MAX_OPS);
var tally = new SortedDictionary<string, (int ok, int no)>(); var reasons = new SortedDictionary<string, int>();
int limit = 40; int[] last = null, now = null; int applied = 0, biggest = 0, widest = 0, failures = 0;
Scenes.Run();

for (int q = 0; q < sequences && failures < limit; q++)
{
    var r = new Random(seed * 100000 + q); var trail = new List<string>();
    var t = HBStore.Create(1500, q % 7 == 6 ? 1 : 0, q % 7 == 6 ? 500 : 100); ops[0] = 0;
    { int o = HBEdit.Add(ops, 1, 0, K_LEVEL, 0); ops[o + LV_HEIGHT] = 2440; ops[o + LV_DEPTH] = 300; }
    HBEdit.Apply(t, ops, undo); ops[0] = 0;
    for (int s = 0; s < steps; s++)
    {
        var before = (int[])t.Clone(); last = before; now = t; int code; string what;
        try { (what, code) = Gestures.Random(t, ops, r); }
        catch (Exception e) { Fail(q, trail, "threw " + e); break; }
        string name = what.Split(' ')[0]; var n = tally.GetValueOrDefault(name);
        tally[name] = code == 0 ? (n.ok + 1, n.no) : (n.ok, n.no + 1);
        if (!t.AsSpan().SequenceEqual(before)) { Fail(q, trail, what + ": the planner changed the house"); break; }
        if (code != 0) { string k = name + ": " + HBRules.Text(code); reasons[k] = reasons.GetValueOrDefault(k) + 1; continue; }
        trail.Add(what);
        var preview = new int[t.Length]; int c = HBEdit.Try(t, ops, preview, tmp, undo);
        if (c != 0) { Fail(q, trail, $"planned but refused: {c} {HBRules.Text(c)}"); break; }
        biggest = Math.Max(biggest, ops[0]);
        // over the wire, as the referee gets it
        var bytes = HBEdit.ToBytes(ops); var expect = HBEdit.ToBytes(HBEdit.Expect(t, ops)); int[] rule = new int[1];
        var final = HBSync.Accept(t, bytes, expect.Length > 1 ? expect : null, rule, undo);
        if (final == null) { Fail(q, trail, "refused by the referee: " + rule[0]); break; }
        if (!t.AsSpan().SequenceEqual(preview)) { Fail(q, trail, "preview differs from the result"); break; }
        int back = HBEdit.ToBytes(undo).Length + final.Length; widest = Math.Max(widest, Math.Max(bytes.Length + expect.Length, back));
        if (widest > 15000) { Fail(q, trail, $"event too big: {bytes.Length + expect.Length}, undo {back}"); break; }
        applied++;
        string bad = Promises.Broken(before, t, name); if (bad != null) { Fail(q, trail, bad); break; }
        // undo brings every record back bit for bit, redo repeats the edit
        var after = (int[])t.Clone(); var u = HBEdit.FromBytes(HBEdit.ToBytes(undo));
        if (HBEdit.Apply(t, u, redo) != 0 || !Promises.SameHouse(t, before)) { Fail(q, trail, "undo does not restore the house"); break; }
        if (HBEdit.Apply(t, redo, undo) != 0 || !Promises.SameHouse(t, after)) { Fail(q, trail, "redo does not repeat the edit"); break; }
        var pack = HBPack.Pack(t); var again = new int[t.Length]; if (HBPack.Unpack(pack, again) != 0 || !again.AsSpan().SequenceEqual(t)) { Fail(q, trail, "saving and loading changes the house"); break; }
    }
}
foreach (var (k, v) in tally) Console.WriteLine($"  {k,-16}{v.ok,7} done {v.no,7} refused");
if (args.Length > 3) foreach (var (k, v) in reasons) Console.WriteLine($"    {v,6} {k}");
Console.WriteLine($"{(failures == 0 ? "ok" : "WRONG")}: {applied} edits in {sequences} houses, largest batch {biggest} operations, largest event {widest} bytes, {failures} failures");
return failures == 0 && Scenes.bad == 0 ? 0 : 1;

void Fail(int q, List<string> trail, string why)
{
    failures++; Console.WriteLine($"FAILED house {q}: {why}"); if (args.Length > 4) Dump();  foreach (var l in trail.TakeLast(12)) Console.WriteLine("    " + l);
}

void Dump()
{
    foreach (var (n, t) in new[] { ("before", last), ("after", now) })
        for (int i = 0; i < t[COUNT]; i++)
        {
            int o = HBStore.At(i), k = t[o + KIND]; int p = HBStore.Find(n == "before" ? now : last, t[o]); bool same = p >= 0 && HBStore.Same(t, o, n == "before" ? now : last, p);
            if (k is K_WALL or K_FLOOR or K_FURNITURE && (n == "before" || !same)) Console.WriteLine($"  {n} {(same ? " " : "*")} {KindName(k)} {t[o]} L{t[o + LEVEL]}: {string.Join(",", t.Skip(o + 3).Take(7))}");
        }
}
