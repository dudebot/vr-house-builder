using System.Security.Cryptography;
using System.Runtime.InteropServices;
namespace HouseBuilder;

/// Prints a hash of every kernel result for a layout. checks/digest.mjs prints the same lines from the
/// JavaScript kernel; checks/run.sh compares them.
public static class Digest
{
    static void P(string name, ReadOnlySpan<byte> b) => Console.WriteLine($"{name} {Convert.ToHexString(SHA256.HashData(b))[..16].ToLowerInvariant()}");
    static void P(string n, int[] a, int len) => P(n, MemoryMarshal.AsBytes(a.AsSpan(0, len)));
    static void P(string n, double[] a) => P(n, MemoryMarshal.AsBytes(a.AsSpan()));

    public static int Run(string path)
    {
        var t = LayoutJson.Read(File.ReadAllText(path), out var name);
        Console.WriteLine("json " + (LayoutJson.Write(t, name).Replace("\r", "") == File.ReadAllText(path).Replace("\r", "") ? "same" : "differs"));
        var b = HBPack.Pack(t); P("pack", b);
        var text = HBPack.ToText(b, 0, b.Length); P("text", System.Text.Encoding.ASCII.GetBytes(text)); P("untext", HBPack.FromText(text));
        foreach (int exact in new[] { 0, 1 }) { var code = HBCode.Write(t, exact); var u = HBStore.Create(LayoutJson.Capacity, 0, 100); Console.WriteLine($"code{exact} {code} {HBCode.Read(code, u)}"); P("house" + exact, u, u.Length); Console.WriteLine($"cut {HBCode.Read(code[..^3], u)} {HBCode.Read(code.Replace(code[9], 'Q'), u)} {HBCode.Read(text, u)}"); }
        var list = new int[4000]; int n = HBRules.Audit(t, list); P("audit", list, n * 2);
        var boxes = new int[HBGeom.BSTRIDE * 6000]; n = HBGeom.LevelBoxes(t, 0, boxes); P("boxes", boxes, n * HBGeom.BSTRIDE);
        // both services drawn afresh, and measured: a house code leaves the lines out and every side draws them again
        var wired = (int[])t.Clone(); foreach (int what in new[] { HBServices.PLUMBING, HBServices.ELECTRIC }) { Services.Run(wired, what, true); var p = Services.Run(wired, what, false, true, 300); Console.WriteLine($"service{what} {p.Say}"); P($"service{what}", HBPack.Pack(wired)); }
        var (sw, sm) = Services.Look(wired); P("measured", sm, 3100); for (int k = 0; k < 100; k++) if (HBWiring.Circuit(sm, k, HBWiring.C_LINES) > 0) Console.WriteLine($"circuit {k} {HBWiring.CircuitText(wired, sw, sm, k)}"); for (int k = 0; k < sm[HBWiring.WARNINGS]; k++) Console.WriteLine("warning " + HBWiring.WarningText(sm, k));
        var members = new int[HBFrame.MSTRIDE * 600]; var info = new int[HBFrame.INFO]; int c = 0;
        for (int i = 0; i < HBStore.Count(t); i++)
        {
            int o = HBStore.At(i);
            if (t[o + 1] == HBSchema.K_WALL) { n = HBFrame.FrameWall(t, o, members, info); P($"frame{t[o]}", members, n * HBFrame.MSTRIDE); P($"seams{t[o]}", info, info.Length); c = HBFrame.StudBoxes(t, o, members, n, boxes, 0); P($"studs{t[o]}", boxes, c * HBGeom.BSTRIDE); }
        }
        for (int i = 0; i < HBStore.Count(t); i++)
        {
            int o = HBStore.At(i); if (t[o + 1] != HBSchema.K_LEVEL) continue;
            var r = new FlowRun(); r.Again(t, t[o], 700);
            P($"phi{t[o]}", r.Phi); P($"rooms{t[o]}", r.Pull); P($"links{t[o]}", r.Right); P($"meta{t[o]}", r.M, r.M.Length); P($"roomlist{t[o]}", r.F);
            r.Advise(t); P($"advice{t[o]}", r.Found, HBAdvice.Count(r.Job) * HBAdvice.FSTRIDE); P($"speed{t[o]}", r.Speed); P($"class{t[o]}", r.Cls, r.Cls.Length);
            var path2 = new int[400]; for (int q = 0; q <= r.M[HBFlow.ROOMS]; q++) { n = HBFlow.Route(r.M, r.F, r.Pull, r.Phi, q, path2); P($"route{t[o]}.{q}", path2, n * 2); }
        }
        var net = HouseRun.Of(t); P("net", net.G, net.G.Length); P("streams", net.Q); foreach (var (lv, run) in net.On) { P($"netadvice{lv}", run.Found, HBAdvice.Count(run.Job) * HBAdvice.FSTRIDE); P($"netspeed{lv}", run.Speed); } Console.WriteLine($"score {net.Score}");
        for (int k = 0; k < 2; k++) // a winter day with everything running, a summer night
        {
            var r = new DraftRun(); if (k == 1) HBDraft.SummerNight(r.S); else { r.S[HBDraft.S_FANS] = 1; r.S[HBDraft.S_FIRE] = 1; r.S[HBDraft.S_HOUR] = 10; }
            r.Run(t, 700); P($"draft{k}", r.D); P($"draftair{k}", r.F); P($"draftjob{k}", r.M, r.M.Length); P($"draftcells{k}", r.C, r.C.Length); P($"draftadvice{k}", r.Found, r.M[HBDraft.M_FOUND] * HBDraftAir.FSTRIDE);
        }
        // a run of edits, good and bad, from a fixed pseudo-random sequence
        uint seed = 12345; int Rnd(int m) { seed = seed * 1103515245 + 12345; return (int)((seed >> 16) % (uint)m); }
        var undo = HBEdit.NewBatch(HBEdit.MAX_OPS); int ok = 0; var xy0 = new int[2];
        var tl = new List<int>(); var al = new double[1];
        for (int k = 0; k < 300; k++)
        {
            int o = HBStore.At(Rnd(HBStore.Count(t))), lv = t[o + 1] == HBSchema.K_LEVEL ? t[o] : t[o + 2]; double px = Rnd(14000) - 1000, py = Rnd(10000) - 1000;
            HBTools.SnapPoint(t, lv, px, py, 300, xy0); tl.AddRange(xy0); HBTools.SnapWallEnd(t, lv, xy0[0], xy0[1], px + Rnd(3000), py + Rnd(3000), 300, xy0); tl.AddRange(xy0);
            var st = HBEdit.NewBatch(4); HBTools.AddStair(t, st, lv, xy0[0], xy0[1], Rnd(24) * 15); tl.AddRange(st); tl.Add(HBTools.EmptyAt(t, lv, px, py)); int w = HBTools.NearestWall(t, lv, px, py, 2000, al); tl.Add(w); if (w >= 0) { tl.Add(HBTools.FitOpening(t, w, al[0], 813)); var ops = HBEdit.NewBatch(60); HBTools.MoveWall(t, ops, t[w], 100 * (Rnd(5) - 2), 100 * (Rnd(5) - 2)); tl.Add(ops[0] == 0 ? -1 : HBEdit.Apply(t, ops, undo)); }
        }
        P("tools", tl.ToArray(), tl.Count);
        for (int k = 0; k < 400 && HBStore.Count(t) > 3; k++)
        {
            int o = HBStore.At(Rnd(HBStore.Count(t))); var ops = HBEdit.NewBatch(40);
            if (Rnd(12) == 0) HBEdit.AddDelete(ops, t, t[o]);
            else { int r = HBEdit.AddCopy(ops, t, t[o]); ops[r + 3 + Rnd(7)] += Rnd(600) - 300; if (Rnd(4) == 0) ops[r] = 0; }
            int code = HBEdit.Apply(t, HBEdit.FromBytes(HBEdit.ToBytes(ops)) is var z ? z : null, undo);
            if (code == 0) { ok++; if (Rnd(3) == 0) HBEdit.Apply(t, HBEdit.FromBytes(HBEdit.ToBytes(undo)), HBEdit.NewBatch(HBEdit.MAX_OPS)); }
        }
        P($"edits", HBPack.Pack(t)); Console.WriteLine($"accepted {ok}");
        var xy = new int[2]; var g = new int[2 * 2 * 500];
        for (int k = 0; k < 500; k++) { int q = k * 4; HBGrid.Snap(k & 1, 100 + Rnd(500), Rnd(20000) - 10000, Rnd(20000) - 10000, xy); g[q] = xy[0]; g[q + 1] = xy[1]; HBGrid.SnapEnd(k & 1, 500, 0, 0, Rnd(9000) - 4500, Rnd(9000) - 4500, xy); g[q + 2] = xy[0]; g[q + 3] = xy[1]; }
        P("grid", g, g.Length);
        var (parts, symbols, sizes) = Looks.All(); P("shapes", parts, parts.Length); P("symbols", symbols, symbols.Length); P("catalogue", sizes, sizes.Length); P("names", System.Text.Encoding.ASCII.GetBytes(Looks.Names()));
        return 0;
    }
}
