namespace HouseBuilder;

/// Measures wiring and pipes from the drawn lines alone, so an older build can be measured the same way:
///   hb wirebench dump DIR N   the samples and N random houses, both presses, as JSON (run this with the old build)
///   hb wirebench compare DIR N   the same houses with this build, next to what is in DIR; pipes: only those
/// "Cable" is what an electrician would unroll: joints are allowed in boxes only (outlet, switch, light, panel), so where
/// drawn lines branch anywhere else every branch beyond the first runs on to the nearest box and back.
public static class WiringBench
{
    public record struct Sum(double Drawn, double Cable, int Joints, int Lines, int Devices, int Circuits, int Records, double Pipe, double Hot)
    {
        public static Sum operator +(Sum a, Sum b) => new(a.Drawn + b.Drawn, a.Cable + b.Cable, a.Joints + b.Joints, a.Lines + b.Lines, a.Devices + b.Devices, a.Circuits + b.Circuits, a.Records + b.Records, a.Pipe + b.Pipe, a.Hot + b.Hot);
    }
    record struct P(double X, double Y, double Z);
    static double Far(P a, P b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y) + (a.Z - b.Z) * (a.Z - b.Z));

    public static Sum Measure(int[] t)
    {
        var s = new Sum(); var all = Enumerable.Range(0, HBStore.Count(t)).Select(HBStore.At).ToList();
        double Elev(int o) => t[HBStore.Find(t, t[o + 2]) + HBSchema.LV_ELEV];
        P A(int o) => new(t[o + 3], t[o + 4], t[o + 5] + Elev(o)); P B(int o) => new(t[o + 6], t[o + 7], t[o + 8] + Elev(o));
        foreach (int o in all.Where(o => t[o + 1] == HBSchema.K_PLUMBING)) { s.Records++; double l = Far(A(o), B(o)); s.Pipe += l; if (t[o + 9] == HBSchema.PL_HOT) s.Hot += l; }
        var el = all.Where(o => t[o + 1] == HBSchema.K_ELECTRICAL).ToList(); s.Records += el.Count; s.Devices = el.Count(o => t[o + 9] != 0);
        var panel = el.FirstOrDefault(o => t[o + 9] == HBSchema.EL_PANEL, -1);
        foreach (var g in el.Where(o => t[o + 9] == 0).GroupBy(o => t[o + 10]))
        {
            s.Circuits++; var lines = g.Select(o => (a: A(o), b: B(o))).ToList(); s.Lines += lines.Count;
            // a box belongs to the circuit whose cable ends in it: hand-placed ones may carry any number
            var boxes = el.Where(o => t[o + 9] is not 0 and not HBSchema.EL_PANEL && (t[o + 11] == 0 || t[o + 10] == g.Key)).Select(B).Where(p => lines.Any(l => Far(p, l.a) + Far(p, l.b) < Far(l.a, l.b) + 1)).ToList();
            // cut every line where another one or a box meets it, then join the pieces at common points
            var pts = new List<P>(); int At(P p) { for (int i = 0; i < pts.Count; i++) if (Far(pts[i], p) < 5) return i; pts.Add(p); return pts.Count - 1; }
            foreach (var b in boxes) At(b); int nb = pts.Count; foreach (var (a, b) in lines) { At(a); At(b); }
            for (int i = 0; i < lines.Count; i++) for (int j = 0; j < i; j++) { var x = Cross(lines[i].a, lines[i].b, lines[j].a, lines[j].b); if (x is { } q) At(q); }
            var way = new Dictionary<(int, int), double>();
            foreach (var (a, b) in lines)
            {
                double len = Far(a, b); if (len < 1) continue;
                var on = Enumerable.Range(0, pts.Count).Select(i => (i, k: ((pts[i].X - a.X) * (b.X - a.X) + (pts[i].Y - a.Y) * (b.Y - a.Y) + (pts[i].Z - a.Z) * (b.Z - a.Z)) / len)).Where(q => q.k > -5 && q.k < len + 5 && Far(pts[q.i], new(a.X + (b.X - a.X) * q.k / len, a.Y + (b.Y - a.Y) * q.k / len, a.Z + (b.Z - a.Z) * q.k / len)) < 5).OrderBy(q => q.k).ToList();
                for (int i = 1; i < on.Count; i++) if (on[i].i != on[i - 1].i) way[(Math.Min(on[i].i, on[i - 1].i), Math.Max(on[i].i, on[i - 1].i))] = Far(pts[on[i].i], pts[on[i - 1].i]);
            }
            double drawn = way.Values.Sum(); s.Drawn += drawn; s.Cable += drawn;
            var near = pts.Select((p, i) => i < nb || (panel >= 0 && Far(p, B(panel)) < 260) ? 0 : 1e12).ToArray();
            for (bool more = true; more;) { more = false; foreach (var ((a, b), l) in way) { if (near[a] + l < near[b] - .01) { near[b] = near[a] + l; more = true; } if (near[b] + l < near[a] - .01) { near[a] = near[b] + l; more = true; } } }
            for (int i = nb; i < pts.Count; i++) { int deg = way.Keys.Count(k => k.Item1 == i || k.Item2 == i); if (deg > 2 && near[i] > 0 && near[i] < 1e11) { s.Joints += deg - 2; s.Cable += (deg - 2) * near[i]; } }
        }
        return s;
    }
    static P? Cross(P a, P b, P c, P d)
    {
        double ux = b.X - a.X, uy = b.Y - a.Y, uz = b.Z - a.Z, vx = d.X - c.X, vy = d.Y - c.Y, vz = d.Z - c.Z, wx = a.X - c.X, wy = a.Y - c.Y, wz = a.Z - c.Z;
        double A = ux * ux + uy * uy + uz * uz, B = ux * vx + uy * vy + uz * vz, C = vx * vx + vy * vy + vz * vz, D = ux * wx + uy * wy + uz * wz, E = vx * wx + vy * wy + vz * wz, den = A * C - B * B; if (den < 1e-6 * A * C) return null;
        double i = (B * E - C * D) / den, j = (A * E - B * D) / den; if (i < 0 || i > 1 || j < 0 || j > 1) return null;
        P p = new(a.X + i * ux, a.Y + i * uy, a.Z + i * uz); return Far(p, new(c.X + j * vx, c.Y + j * vy, c.Z + j * vz)) < 4 ? p : null;
    }

    static IEnumerable<(string, Func<int[]>)> Houses(int n)
    {
        yield return ("two-storey", () => Bare(HouseMaker.TwoStorey().T)); yield return ("bad-luck", () => HouseMaker.BadLuck().T); yield return ("hexagon", () => HouseMaker.Hexagon().T); yield return ("cabin", Services.Cabin);
        for (int k = 0; k < n; k++) { int q = k; yield return ("r" + k, () => Services.House(q)); }
    }
    static int[] Bare(int[] t) { Services.Run(t, HBServices.ELECTRIC, true); Services.Run(t, HBServices.PLUMBING, true); return t; }

    /// The devices of a drawn house as if a player had placed them, without a line: then only the routing differs.
    static int[] Devices(int[] t, bool panel)
    {
        t = (int[])t.Clone(); var ops = HBEdit.NewBatch(HBEdit.MAX_OPS); var undo = HBEdit.NewBatch(HBEdit.MAX_OPS);
        void Go() { if (ops[0] > 0 && HBEdit.Apply(t, ops, undo) != 0) throw new Exception("refused"); ops[0] = 0; }
        foreach (int id in Enumerable.Range(0, HBStore.Count(t)).Select(i => t[HBStore.At(i)]).ToList())
        {
            int o = HBStore.Find(t, id); if (t[o + 1] != HBSchema.K_ELECTRICAL) continue; int type = t[o + 9];
            if (type == 0 || (type == HBSchema.EL_PANEL && !panel)) HBEdit.Add(ops, HBEdit.OP_DELETE, id, 0, 0); else { int r = HBEdit.AddCopy(ops, t, id); ops[r + HBSchema.R_AUTO] = 0; }
            if (ops[0] == 300) Go();
        }
        Go(); return t;
    }

    public static int Run(string how, string dir, int n)
    {
        Directory.CreateDirectory(dir);
        if (how == "dump")
        {
            foreach (var (name, make) in Houses(n)) { var t = make(); if (Services.Run(t, HBServices.ELECTRIC).Code == HBServices.READY) File.WriteAllText($"{dir}/{name}.w.json", LayoutJson.Write(t, name)); t = make(); if (Services.Run(t, HBServices.PLUMBING).Code == HBServices.READY) File.WriteAllText($"{dir}/{name}.p.json", LayoutJson.Write(t, name)); }
            return 0;
        }
        Console.WriteLine($"{"",-26}{"drawn m",9}{"cable m",9}{"m/device",9}{"splices",9}{"circuits",9}{"devices",9}{"records",9}");
        void Row(string name, Sum s) => Console.WriteLine($"{name,-26}{s.Drawn / 1000,9:F0}{s.Cable / 1000,9:F0}{s.Cable / 1000 / Math.Max(1, s.Devices),9:F2}{s.Joints,9}{s.Circuits,9}{s.Devices,9}{s.Records,9}");
        Sum o = new(), a = new(), b = new(), c = new(), po = new(), pn = new(); int houses = 0, wins = 0, worse = 0, big = 0, pipes = 0;
        foreach (var (name, make) in Houses(n))
        {
            string f = how == "pipes" ? "" : $"{dir}/{name}.w.json"; Sum x = new(), y = new(), z = new(), v = new(); bool one = !name.StartsWith('r');
            if (System.IO.File.Exists(f))
            {
                var old = LayoutJson.Read(System.IO.File.ReadAllText(f), out _); x = Measure(old); var t = make(); var same = Devices(old, true); var free = Devices(old, false); int hand = HBStore.Count(same);
                if (Services.Run(t, HBServices.ELECTRIC).Code == 1 && Services.Run(same, HBServices.ELECTRIC).Code == 1 && Services.Run(free, HBServices.ELECTRIC).Code == 1)
                {
                    y = Measure(t); z = Measure(same); v = Measure(free); o += x; a += y; b += z; c += v; houses++; if (z.Cable < x.Cable) wins++; else worse++; if (y.Records < x.Records) big++;
                    if (one) { Row(name + ", before", x); Row("  now", y); Row("  same devices", z); Row("  same, panel free", v); }
                }
            }
            f = $"{dir}/{name}.p.json"; if (!System.IO.File.Exists(f)) continue; var p = make(); if (Services.Run(p, HBServices.PLUMBING).Code != 1) continue;
            var q = Measure(LayoutJson.Read(System.IO.File.ReadAllText(f), out _)); var r = Measure(p); po += q; pn += r; pipes++; if (one) Console.WriteLine($"  pipes {q.Pipe / 1000:F1} m, hot {q.Hot / 1000:F1}, {q.Records} records; now {r.Pipe / 1000:F1} m, hot {r.Hot / 1000:F1}, {r.Records} records");
        }
        Console.WriteLine($"all {houses} houses wired by both"); Row("before", o); Row("now", a); Row("same devices", b); Row("same, panel free", c);
        Console.WriteLine($"same devices: less cable in {wins} houses, not less in {worse}; fewer records with its own devices in {big}");
        Console.WriteLine($"pipes in {pipes} houses: {po.Pipe / 1000:F0} m, hot {po.Hot / 1000:F0} m, {po.Records} records; now {pn.Pipe / 1000:F0} m, hot {pn.Hot / 1000:F0} m, {pn.Records} records");
        return 0;
    }
}
