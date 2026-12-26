using System.Diagnostics;
namespace HouseBuilder;

/// Presses the wiring and plumbing buttons the way the world does, and checks the result with separate,
/// slower arithmetic: everything connected, nothing through an opening or loose in a room, drains fall.
public static class Services
{
    const int BATCH = 40;
    public class Press { public int Code, Steps, Ops, Batches, Bytes, Most; public string Say; public double Ms; public List<int[]> Undo = new(); public int[] W; }

    /// apply false only plans. budget is what one frame would do.
    public static Press Run(int[] t, int what, bool clear = false, bool apply = true, int budget = 400)
    {
        var p = new Press { W = HBServices.New() }; var w = p.W;
        for (int i = 0; i < w.Length; i++) w[i] = 7777; // left from an earlier press
        var clock = Stopwatch.StartNew();
        HBServices.Begin(t, w, what, clear ? 1 : 0);
        int code; do { code = HBServices.Step(t, w, budget); p.Steps++; if (p.Steps > 200000) throw new Exception("never ends"); } while (code == HBServices.WORKING);
        p.Ms = clock.Elapsed.TotalMilliseconds; p.Code = code;
        p.Say = code == HBServices.READY ? HBServices.Summary(w) : HBServices.Text(code);
        if (code != HBServices.READY || !apply) return p;
        var ops = HBEdit.NewBatch(BATCH);
        while (HBServices.NextBatch(w, ops) > 0)
        {
            var undo = HBEdit.NewBatch(BATCH); int c = HBEdit.Apply(t, ops, undo);
            if (c != HBRules.OK) throw new Exception("batch refused: " + HBRules.Text(c));
            p.Undo.Add(undo); p.Batches++; p.Ops += ops[0]; int b = HBEdit.ToBytes(ops).Length + HBEdit.ToBytes(undo).Length; p.Bytes += b; p.Most = Math.Max(p.Most, b);
        }
        return p;
    }

    /// HBWiring's view of a house: the memory of its rooms, and the measurements.
    public static (int[] w, int[] m) Look(int[] t, int budget = 500)
    {
        var w = HBServices.New(); var m = HBWiring.New(); for (int i = 0; i < m.Length; i++) m[i] = 7777;
        HBWiring.Begin(t, w, m); int n = 0; while (HBWiring.Step(t, w, m, budget) == 0) if (++n > 200000) throw new Exception("measuring never ends"); return (w, m);
    }
    /// The panel schedule and what is wrong, as text.
    static void Schedule(int[] t)
    {
        var (w, m) = Look(t); if (m[HBWiring.DeviceCount(m) > 0 ? HBWiring.CIRCUITS : HBWiring.UNWIRED] == 0) return; int C(int c, int what) => HBWiring.Circuit(m, c, what);
        Console.WriteLine($"cable {HBWiring.Metres(m[HBWiring.CABLE])} in {m[HBWiring.CIRCUITS]} circuits, {m[HBWiring.SPLICES]} times past a box and back; about {m[HBWiring.HOUSE_VA]} VA, {m[HBWiring.SERVICE_A]} A service; {m[HBWiring.GFCI]} GFCI outlets; hot pipe {HBWiring.Metres(m[HBWiring.HOT_PIPE])}, longest wait {m[HBWiring.LONGEST_WAIT] / 10.0:F0} s");
        for (int c = 0; c < 100; c++) if (C(c, HBWiring.C_LINES) > 0) Console.WriteLine($"  {c,2} {C(c, HBWiring.C_BREAKER)} A {C(c, HBWiring.C_VOLTS)} V  {C(c, HBWiring.C_GAUGE)} AWG  {HBWiring.Metres(C(c, HBWiring.C_CABLE)),8}  home run {HBWiring.Metres(C(c, HBWiring.C_HOME)),7}  {C(c, HBWiring.C_VA),5} VA {C(c, HBWiring.C_LOAD),3} %  drop {C(c, HBWiring.C_DROP) / 10.0:F1} %  {HBWiring.CircuitText(t, w, m, c)}");
        for (int i = 0; i < m[HBWiring.WARNINGS]; i++) Console.WriteLine("  " + HBWiring.WarningText(m, i));
    }

    record struct P3(double X, double Y, double Z) { public static P3 operator -(P3 a, P3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z); public double Len => Math.Sqrt(X * X + Y * Y + Z * Z); }
    record Line(int O, int Type, int Size, P3 A, P3 B, int Id);
    static double Gap(P3 p, Line l) { var d = l.B - l.A; var q = p - l.A; double k = Math.Clamp((q.X * d.X + q.Y * d.Y + q.Z * d.Z) / Math.Max(1e-9, d.X * d.X + d.Y * d.Y + d.Z * d.Z), 0, 1); return new P3(q.X - k * d.X, q.Y - k * d.Y, q.Z - k * d.Z).Len; }
    // also where two lines cross in the middle of both
    static bool Cross(Line a, Line b)
    {
        P3 u = a.B - a.A, v = b.B - b.A, w = a.A - b.A; double Dot(P3 p, P3 q) => p.X * q.X + p.Y * q.Y + p.Z * q.Z;
        double A = Dot(u, u), B = Dot(u, v), C = Dot(v, v), D = Dot(u, w), E = Dot(v, w), den = A * C - B * B; if (den < 1e-6 * A * C) return false;
        double i = (B * E - C * D) / den, j = (A * E - B * D) / den; if (i < 0 || i > 1 || j < 0 || j > 1) return false;
        return new P3(w.X + i * u.X - j * v.X, w.Y + i * u.Y - j * v.Y, w.Z + i * u.Z - j * v.Z).Len < 4;
    }
    static bool Meet(Line a, Line b, double by = 4) => Cross(a, b) || Gap(a.A, b) < by || Gap(a.B, b) < by || Gap(b.A, a) < by || Gap(b.B, a) < by;

    public static List<string> Check(int[] t, int what, int excused = 0)
    {
        var bad = new List<string>();
        IEnumerable<int> Of(int kind) { for (int i = 0; i < HBStore.Count(t); i++) if (t[HBStore.At(i) + 1] == kind) yield return HBStore.At(i); }
        double Elev(int o) => t[HBStore.Find(t, t[o + 2]) + HBSchema.LV_ELEV];
        var levels = Of(HBSchema.K_LEVEL).OrderBy(o => t[o + HBSchema.LV_ELEV]).ToList(); var walls = Of(HBSchema.K_WALL).ToList(); var things = Of(HBSchema.K_FURNITURE).ToList();
        int kind = what == HBServices.ELECTRIC ? HBSchema.K_ELECTRICAL : HBSchema.K_PLUMBING;
        var lines = Of(kind).Where(o => kind == HBSchema.K_PLUMBING || t[o + HBSchema.R_TYPE] == HBSchema.EL_CABLE).Select(o => new Line(o, t[o + HBSchema.R_TYPE], t[o + HBSchema.R_SIZE], new(t[o + 3], t[o + 4], t[o + 5] + Elev(o)), new(t[o + 6], t[o + 7], t[o + 8] + Elev(o)), t[o])).ToList();
        var openings = Of(HBSchema.K_OPENING).ToList(); var floors = Of(HBSchema.K_FLOOR).ToList();
        var s = new double[1];
        bool InThing(int o, double x, double y, double grow) { double c = HBStore.Cos(t[o + HBSchema.U_ROT]), n = HBStore.Sin(t[o + HBSchema.U_ROT]), dx = x - t[o + 3], dy = y - t[o + 4]; return Math.Abs(dx * c + dy * n) <= t[o + HBSchema.U_D] * .5 + grow && Math.Abs(dy * c - dx * n) <= t[o + HBSchema.U_W] * .5 + grow; }
        bool Hole(int level, double x, double y) => floors.Any(f => t[f + 2] == level && t[f + HBSchema.FL_TYPE] == 1 && x > t[f + 3] + 65 && x < t[f + 5] - 65 && y > t[f + 4] + 65 && y < t[f + 6] - 65);
        foreach (var l in lines)
        {
            int n = Math.Max(1, (int)((l.B - l.A).Len / 20)); string why = null;
            for (int i = 0; i <= n && why == null; i++)
            {
                double k = (double)i / n, x = l.A.X + (l.B.X - l.A.X) * k, y = l.A.Y + (l.B.Y - l.A.Y) * k, z = l.A.Z + (l.B.Z - l.A.Z) * k;
                foreach (var lv in levels)
                {
                    double h = z - t[lv + 3]; int ix = levels.IndexOf(lv);
                    if (h > 0 && h < t[lv + 4])
                    {
                        bool inWall = false;
                        foreach (int w in walls)
                        {
                            if (t[w + 2] != t[lv]) continue;
                            double d = HBRules.WallDistance(t, w, x, y, s); if (d > Math.Max(76, t[w + HBSchema.W_THICK] * .5 + 12)) continue;
                            if (h <= t[w + HBSchema.W_HEIGHT]) inWall = true;
                            if (d < 40) foreach (int o in openings) if (t[o + 3] == t[w] && s[0] > t[o + 4] + 1 && s[0] < t[o + 4] + t[o + 5] - 1 && h > t[o + 7] + 1 && h < t[o + 7] + t[o + 6] - 1) why = $"goes through opening #{t[o]}";
                        }
                        // a stub may bridge the gap between a wall and the fixture in front of it
                        if (!inWall && !things.Any(o => t[o + 2] == t[lv] && h < t[o + HBSchema.U_H] + 30 && InThing(o, x, y, 45)) && !(kind == HBSchema.K_PLUMBING && things.Any(o => t[o + 2] == t[lv] && InThing(o, x, y, 420)) && walls.Any(w => t[w + 2] == t[lv] && HBRules.WallDistance(t, w, x, y, s) < 520))
                           ) why ??= $"hangs in a room at {x:F0},{y:F0},{h:F0} of level {t[lv]}";
                        if (why != null && why.StartsWith("hangs") && ix > 0 && !Inside(lv, x, y)) why = null; // outside a smaller upper storey: over the roof
                    }
                    if (ix > 0 && h <= 0 && z >= t[levels[ix - 1] + 3] + t[levels[ix - 1] + 4] && Hole(t[lv], x, y)) why = $"crosses the hole in level {t[lv]} at {x:F0},{y:F0}";
                }
            }
            if (why != null) bad.Add($"{(kind == HBSchema.K_PLUMBING ? "pipe" : "cable")} #{l.Id} {why}");
        }
        // inside the outer walls of a level: an odd number of them to the right (the test houses have straight outer walls)
        bool Inside(int lv, double x, double y)
        {
            bool on = false;
            foreach (int w in walls) { if (t[w + 2] != t[lv] || t[w + HBSchema.W_ROLE] != 1) continue; double ax = t[w + 3], ay = t[w + 4], bx = t[w + 5], by = t[w + 6]; if ((ay > y) != (by > y) && x < ax + (y - ay) * (bx - ax) / (by - ay)) on = !on; }
            return on;
        }
        List<Line> Net(Func<Line, bool> of, Func<Line, bool> start)
        {
            var left = lines.Where(of).ToList(); var got = left.Where(start).ToList(); left.RemoveAll(got.Contains);
            for (int i = 0; i < got.Count; i++) { var more = left.Where(l => Meet(l, got[i])).ToList(); got.AddRange(more); left.RemoveAll(more.Contains); }
            return got;
        }
        var missing = new HashSet<int>(); var lack = new List<string>();
        if (what == HBServices.ELECTRIC)
        {
            var dev = Of(kind).Where(o => t[o + HBSchema.R_TYPE] != HBSchema.EL_CABLE).ToList(); var panel = dev.FirstOrDefault(o => t[o + 9] == HBSchema.EL_PANEL, -1);
            if (panel < 0) { bad.Add("no panel"); return bad; }
            P3 at = new(t[panel + 6], t[panel + 7], t[panel + 8] + Elev(panel));
            foreach (var g in dev.Where(o => o != panel && t[o + 11] == 1).GroupBy(o => t[o + 10]))
            {
                var net = Net(l => l.Size == g.Key, l => Gap(at, l) < 260);
                foreach (int o in g) if (!net.Any(l => Gap(new(t[o + 6], t[o + 7], t[o + 8] + Elev(o)), l) < 4)) { missing.Add(o); lack.Add($"device #{t[o]} type {t[o + 9]} circuit {g.Key} has no way to the panel"); }
            }
            foreach (int o in dev.Where(o => t[o + 9] is HBSchema.EL_OUTLET or HBSchema.EL_SWITCH))
            {
                var on = walls.Where(w => t[w + 2] == t[o + 2] && HBRules.WallDistance(t, w, t[o + 3], t[o + 4], s) < t[w + HBSchema.W_THICK] * .5 + 30).ToList();
                if (on.Count == 0) bad.Add($"device #{t[o]} is not on a wall");
                foreach (int w in on) { HBRules.WallDistance(t, w, t[o + 3], t[o + 4], s); foreach (int p in openings) if (t[p + 3] == t[w] && s[0] > t[p + 4] - 30 && s[0] < t[p + 4] + t[p + 5] + 30 && t[o + 5] > t[p + 7] - 50 && t[o + 5] < t[p + 7] + t[p + 6] + 50) bad.Add($"device #{t[o]} is in opening #{t[p]}"); }
            }
            // 6 ft rule in rooms people live in, measured straight across the room, which is never longer than along the wall
            var plugs = dev.Where(o => t[o + 9] == HBSchema.EL_OUTLET).ToList();
            bool Seen(int lv, double ax, double ay, double bx, double by) => !walls.Any(w => t[w + 2] == lv && Side(t[w + 3], t[w + 4], t[w + 5], t[w + 6], ax, ay) * Side(t[w + 3], t[w + 4], t[w + 5], t[w + 6], bx, by) < 0 && Side(ax, ay, bx, by, t[w + 3], t[w + 4]) * Side(ax, ay, bx, by, t[w + 5], t[w + 6]) < 0);
            var rooms = levels.ToDictionary(l => t[l], l => new Raster(t, t[l])); // a room somebody called a bathroom, hall, closet or garage has another rule
            bool Lived(int f) => !Of(HBSchema.K_ROOM).Any(o => t[o + 2] == t[f + 2] && t[o + 5] is 2 or 8 or 9 or 10 && rooms[t[o + 2]].At(t[o + 3], t[o + 4]) == rooms[t[f + 2]].At(t[f + 3], t[f + 4]));
            foreach (int f in things.Where(o => t[o + 6] is HBSchema.FU_BED or HBSchema.FU_SOFA or HBSchema.FU_DESK).Where(Lived)) foreach (int w in walls.Where(w => t[w + 2] == t[f + 2]))
            {
                double len = HBStore.WallLength(t, w), ux = (t[w + 5] - t[w + 3]) / len, uy = (t[w + 6] - t[w + 4]) / len, h = t[w + HBSchema.W_THICK] * .5 + 5;
                for (double a = 100; a < len - 100; a += 100) foreach (int side in new[] { -1, 1 })
                {
                    double x = t[w + 3] + ux * a - side * uy * h, y = t[w + 4] + uy * a + side * ux * h;
                    if (!Seen(t[f + 2], x, y, t[f + 3], t[f + 4]) || openings.Any(p => t[p + 3] == t[w] && t[p + 7] < 500 && a > t[p + 4] - 650 && a < t[p + 4] + t[p + 5] + 650)) continue; // near a door the piece of wall may be under 2 ft
                    if (things.Any(o => t[o + 2] == t[f + 2] && t[o + 6] != HBSchema.FU_BED && InThing(o, x, y, 700))) continue;
                    if (!plugs.Any(o => t[o + 2] == t[f + 2] && Math.Sqrt(Math.Pow(t[o + 3] - x, 2) + Math.Pow(t[o + 4] - y, 2)) < 1829 && Seen(t[f + 2], x, y, t[o + 3], t[o + 4]))) { bad.Add($"wall #{t[w]} at {a:F0} is more than 6 ft from an outlet (spacing)"); a = len; break; }
                }
            }
            // what one circuit carries, and the kitchen's two
            bool Auto(int o) => t[o + 11] == 1;
            foreach (var g in dev.Where(o => o != panel && Auto(o)).GroupBy(o => t[o + 10]))
            {
                int n = g.Count(o => t[o + 9] == HBSchema.EL_OUTLET), l = g.Count(o => t[o + 9] == HBSchema.EL_LIGHT);
                if (n > 10 || l > 10 || (n > 0 && l > 0)) bad.Add($"circuit {g.Key} has {n} outlets and {l} lights");
                if (g.Key is >= 3 and <= 5 or >= 40 and <= 44 or 46 && n != 1) bad.Add($"circuit {g.Key} belongs to one appliance and has {n} outlets");
                if (g.Select(o => t[o + 2]).Distinct().Count() > 1 && l == 0) bad.Add($"circuit {g.Key} serves two storeys");
            }
            foreach (int f in things.Where(o => t[o + 6] is HBSchema.FU_STOVE or HBSchema.FU_DRYER or HBSchema.FU_WATER_HEATER or HBSchema.FU_DISHWASHER or HBSchema.FU_WASHER && ((HBCatalog.Needs(t[o + 6], t[o + HBSchema.U_STYLE]) & HBCatalog.N_240) != 0 || t[o + 6] is HBSchema.FU_DISHWASHER or HBSchema.FU_WASHER)))
                if (!dev.Any(o => t[o + 2] == t[f + 2] && t[o + 9] == 1 && (!Auto(o) || t[o + 10] is >= 3 and <= 5 or >= 40 and <= 44 or >= 50) && InThing(f, t[o + 6], t[o + 7], 900))) bad.Add($"appliance #{t[f]} type {t[f + 6]} has no outlet of its own (soft)");
            // switches: a two-way one never stands alone, and each works with another one on the same circuit
            bool Two(int o) => t[o + 8] - t[o + 5] == HBServices.TWO_WAY; var switches = dev.Where(o => t[o + 9] == HBSchema.EL_SWITCH && Auto(o)).ToList();
            foreach (int o in switches.Where(Two)) if (!switches.Any(p => p != o && Two(p) && t[p + 10] == t[o + 10])) bad.Add($"two-way switch #{t[o]} has no partner");
            // every room with a ceiling light has a switch in it, or for a light over a stair at its foot, on the light's circuit
            foreach (int o in dev.Where(o => t[o + 9] == HBSchema.EL_LIGHT && Auto(o)))
            {
                int k = rooms[t[o + 2]].At(t[o + 3], t[o + 4]);
                if (!switches.Any(q => t[q + 10] == t[o + 10] && (k <= 0 ? t[q + 2] == t[o + 2] && (new P3(t[q + 3], t[q + 4], 0) - new P3(t[o + 3], t[o + 4], 0)).Len < 2500 : t[q + 2] != t[o + 2] || rooms[t[o + 2]].Near(t[q + 3], t[q + 4]) == k))) bad.Add($"light #{t[o]} has no switch of its own (dark)");
            }
            // the panel: lowest storey, not in a bathroom, nothing across it, room in front
            if (Auto(panel))
            {
                if (t[panel + 2] != t[levels[0]]) bad.Add("the panel is not on the lowest storey");
                double px = t[panel + 3], py = t[panel + 4], nx = px - t[panel + 6], ny = py - t[panel + 7], nl = Math.Sqrt(nx * nx + ny * ny); nx /= nl; ny /= nl;
                var r = rooms[t[panel + 2]]; int k = r.At(px + nx * 150, py + ny * 150);
                if (k > 0 && things.Any(o => t[o + 2] == t[panel + 2] && t[o + 6] is HBSchema.FU_TOILET or HBSchema.FU_SHOWER or HBSchema.FU_BATH && r.At(t[o + 3], t[o + 4]) == k)) bad.Add("the panel is in a bathroom");
                for (int i = -4; i <= 4; i++) for (int j = 1; j <= 8; j++) { double x = px + ny * i * 50 + nx * j * 100, y = py - nx * i * 50 + ny * j * 100; if (things.Any(o => t[o + 2] == t[panel + 2] && t[o + 6] != HBSchema.FU_RUG && HBProps.MountAt(t, o) < 1900 && InThing(o, x, y, -5))) { bad.Add("something stands in front of the panel (tight)"); i = 9; break; } }
                foreach (int w in walls.Where(w => t[w + 2] == t[panel + 2] && HBRules.WallDistance(t, w, t[panel + 6], t[panel + 7], s) < 20)) { HBRules.WallDistance(t, w, t[panel + 6], t[panel + 7], s); if (openings.Any(p => t[p + 3] == t[w] && t[p + 4] < s[0] + 200 && t[p + 4] + t[p + 5] > s[0] - 200)) bad.Add("the panel is over an opening"); }
            }
        }
        else
        {
            foreach (int f in things)
            {
                int type = t[f + HBSchema.U_TYPE]; if (!(type is 7 or 8 or 9 or 10 or 12 or 13 or 15)) continue;
                foreach (int need in new[] { 0, 1, 2 })
                {
                    if (need == 0 && type == 15 || need == 1 && type == 8 || need == 2 && type == 12) continue;
                    bool InEnd(P3 p) => p.Z - Elev(f) > 30 && p.Z - Elev(f) < t[f + HBSchema.U_H] + 10 && InThing(f, p.X, p.Y, 2);
                    var ends = lines.Where(l => l.Type == need && (InEnd(l.A) || InEnd(l.B))).ToList();
                    if (ends.Count == 0) { missing.Add(f); lack.Add($"fixture #{t[f]} type {type} has no {new[] { "cold", "hot", "drain" }[need]}"); }
                    else if (need == 2)
                    {
                        var at = ends[0]; int guard = 0; var been = new HashSet<Line> { at };
                        while (guard++ < 400) { var next = lines.Where(l => l.Type == 2 && !been.Contains(l) && Gap(at.B, l) < 6 && l.B.Z <= at.B.Z).OrderBy(l => l.B.Z).FirstOrDefault(); if (next == null) break; at = next; been.Add(at); }
                        if (at.B.Z - t[levels[0] + 3] > -200 || t[at.O + 10] != 100) { missing.Add(f); lack.Add($"drain of fixture #{t[f]} stops at #{at.Id} {at.B}"); }
                    }
                }
            }
            foreach (int type in new[] { 0, 1 })
            {
                var all = lines.Where(l => l.Type == type).ToList(); if (all.Count == 0) continue;
                var heater = things.First(o => t[o + 6] == 12);
                var net = Net(l => l.Type == type, l => type == 0 ? l.A.Z < t[levels[0] + 3] - 600 : InThing(heater, l.A.X, l.A.Y, 2) || InThing(heater, l.B.X, l.B.Y, 2));
                foreach (var l in all.Except(net)) bad.Add($"{(type == 0 ? "cold" : "hot")} pipe #{l.Id} is not joined to the rest");
            }
            foreach (var l in lines.Where(l => l.Type == 2)) { double run = Math.Sqrt(Math.Pow(l.A.X - l.B.X, 2) + Math.Pow(l.A.Y - l.B.Y, 2)), fall = l.A.Z - l.B.Z; if (fall < 0 || (run > 250 && fall < run * .0095 - 1.5)) bad.Add($"drain #{l.Id} falls {fall:F0} mm in {run:F0}"); }
            foreach (var l in lines.Where(l => l.Type == 3)) if (l.A.Z > l.B.Z) bad.Add($"vent #{l.Id} goes down");
        }
        if (missing.Count > excused) { bad.AddRange(lack); bad.Add($"{missing.Count} without a line, {excused} admitted"); }
        return bad;
    }

    /// The rooms of a level the plain way: squares of 100 mm that no wall parts. 0 is outside.
    class Raster
    {
        readonly int[,] of; readonly int x0, y0, w, h;
        public Raster(int[] t, int level)
        {
            var walls = Enumerable.Range(0, HBStore.Count(t)).Select(HBStore.At).Where(o => t[o + 1] == HBSchema.K_WALL && t[o + 2] == level).ToList(); if (walls.Count == 0) { of = new int[1, 1]; w = h = 1; return; }
            x0 = walls.Min(o => Math.Min(t[o + 3], t[o + 5])) - 550; y0 = walls.Min(o => Math.Min(t[o + 4], t[o + 6])) - 550; w = (walls.Max(o => Math.Max(t[o + 3], t[o + 5])) - x0) / 100 + 6; h = (walls.Max(o => Math.Max(t[o + 4], t[o + 6])) - y0) / 100 + 6; of = new int[w, h];
            // which steps to the right and up cross a wall
            var shut = new bool[w, h, 2];
            foreach (int o in walls) for (int i = Math.Max(0, (Math.Min(t[o + 3], t[o + 5]) - x0) / 100 - 2); i <= Math.Min(w - 2, (Math.Max(t[o + 3], t[o + 5]) - x0) / 100 + 1); i++) for (int j = Math.Max(0, (Math.Min(t[o + 4], t[o + 6]) - y0) / 100 - 2); j <= Math.Min(h - 2, (Math.Max(t[o + 4], t[o + 6]) - y0) / 100 + 1); j++) for (int d = 0; d < 2; d++)
            {
                double ax = x0 + i * 100 + 47, ay = y0 + j * 100 + 53, bx = ax + (d == 0 ? 100 : 0), by = ay + (d == 1 ? 100 : 0);
                if (Side(t[o + 3], t[o + 4], t[o + 5], t[o + 6], ax, ay) * Side(t[o + 3], t[o + 4], t[o + 5], t[o + 6], bx, by) < 0 && Side(ax, ay, bx, by, t[o + 3], t[o + 4]) * Side(ax, ay, bx, by, t[o + 5], t[o + 6]) <= 0) shut[i, j, d] = true;
            }
            int n = 0; var todo = new Stack<(int, int)>();
            for (int i = 0; i < w; i++) for (int j = 0; j < h; j++)
            {
                if (of[i, j] != 0) continue; of[i, j] = ++n; todo.Push((i, j));
                while (todo.Count > 0) { var (a, b) = todo.Pop(); void Go(int c, int d, bool no) { if (c >= 0 && d >= 0 && c < w && d < h && !no && of[c, d] == 0) { of[c, d] = n; todo.Push((c, d)); } } if (a + 1 < w) Go(a + 1, b, shut[a, b, 0]); if (a > 0) Go(a - 1, b, shut[a - 1, b, 0]); if (b + 1 < h) Go(a, b + 1, shut[a, b, 1]); if (b > 0) Go(a, b - 1, shut[a, b - 1, 1]); }
            }
        }
        public int At(double x, double y) { int i = (int)Math.Floor((x - x0) / 100), j = (int)Math.Floor((y - y0) / 100); return i < 0 || j < 0 || i >= w || j >= h ? 0 : of[i, j] - 1; }
        /// The room of a plate on a wall face.
        public int Near(double x, double y) => At(x, y);
    }

    static double Side(double ax, double ay, double bx, double by, double x, double y) => (bx - ax) * (y - ay) - (by - ay) * (x - ax);
    static int[] Copy(int[] t) => (int[])t.Clone();
    static bool SameHouse(int[] a, int[] b) { if (HBStore.Count(a) != HBStore.Count(b)) return false; for (int i = HBSchema.HEADER; i < HBStore.At(HBStore.Count(a)); i++) if (a[i] != b[i]) return false; return true; }

    /// 6 x 5 m, one room and a bath: the other end of the scale.
    public static int[] Cabin()
    {
        var h = new HouseMaker(); int g = h.Level(0, 2440, 300); h.Floor(g, 0, 0, 6000, 5000);
        int s = h.Wall(g, 0, 0, 6000, 0, true), e = h.Wall(g, 6000, 0, 6000, 5000, true); h.Wall(g, 6000, 5000, 0, 5000, true); int w = h.Wall(g, 0, 5000, 0, 0, true);
        int a = h.Wall(g, 4000, 5000, 4000, 2500), b = h.Wall(g, 4000, 2500, 6000, 2500);
        h.OpenAt(s, 1500, 915, HBSchema.OP_ENTRY); h.OpenAt(s, 3500, 1200, HBSchema.OP_WINDOW); h.OpenAt(w, 2000, 1200, HBSchema.OP_WINDOW); h.OpenAt(e, 3500, 600, HBSchema.OP_WINDOW); h.OpenAt(a, 2700, 762, HBSchema.OP_DOOR);
        h.Put(g, HBSchema.FU_TOILET, 4600, 4540, 270); h.Put(g, HBSchema.FU_SHOWER, 5440, 4440, 180); h.Put(g, HBSchema.FU_SINK, 5670, 3000, 180, 600, 480);
        h.Put(g, HBSchema.FU_SINK, 5610, 1300, 180); h.Put(g, HBSchema.FU_STOVE, 5570, 500, 180); h.Put(g, HBSchema.FU_FRIDGE, 5510, 2030, 180); h.Put(g, HBSchema.FU_BED, 1115, 4000, 0);
        return h.T;
    }

    public static int File(string path, string to)
    {
        string name = "Cabin"; var t = path == "cabin" ? Cabin() : LayoutJson.Read(System.IO.File.ReadAllText(path), out name); int rc = 0; bool hand = HBStore.Count(t) > 0 && Enumerable.Range(0, HBStore.Count(t)).Any(i => t[HBStore.At(i) + 1] >= HBSchema.K_ELECTRICAL && t[HBStore.At(i) + HBSchema.R_AUTO] == 0);
        Console.WriteLine($"{name}: {HBStore.Count(t)} records, {HBPack.Pack(t).Length} bytes");
        foreach (int what in new[] { HBServices.PLUMBING, HBServices.ELECTRIC })
        {
            int n = HBStore.Count(t), b = HBPack.Pack(t).Length; var p = Run(t, what);
            Console.WriteLine($"{(what == 1 ? "wiring" : "plumbing")}: {p.Say}\n  +{HBStore.Count(t) - n} records, +{HBPack.Pack(t).Length - b} bytes in a snapshot; sent as {p.Ops} operations in {p.Batches} batches, {p.Bytes} bytes with their undo, largest {p.Most}; {p.Steps} steps of 400 units, {p.Ms:F1} ms here");
            if (p.Code != HBServices.READY) { rc = 1; continue; }
            if (hand) Console.WriteLine("  (has hand-laid parts: not checked)"); else foreach (var x in Check(t, what, HBServices.Loose(p.W))) { Console.WriteLine("  WRONG " + x); rc = 1; }
            var again = Run(t, what); if (again.Ops != 0) { Console.WriteLine($"  WRONG pressing again changed {again.Ops}"); rc = 1; }
        }
        Schedule(t);
        int Boxes(int from, int to) { var b = new int[400 * HBGeom.BSTRIDE]; int n = 0; for (int i = 0; i < HBStore.Count(t); i++) { int o = HBStore.At(i), k = t[o + 1]; bool line = k == HBSchema.K_PLUMBING || (k == HBSchema.K_ELECTRICAL && t[o + 9] == 0); int c = k < HBSchema.K_ELECTRICAL ? 0 : line ? 2 : 1; if (c >= from && c <= to) n += HBProps.RecordParts(t, o, b, 0); } return n; }
        Console.WriteLine($"now {HBStore.Count(t)} records, {HBPack.Pack(t).Length} bytes; drawn parts: house {Boxes(0, 0)}, outlets, switches, lights and panel {Boxes(1, 1)}, lines in x-ray {Boxes(2, 2)}");
        if (to != null) System.IO.File.WriteAllText(to, LayoutJson.Write(t, name));
        return rc;
    }

    public static int Random(int tries, int only, string to)
    {
        var gaps = new List<int>(); int wide = 0, wrong = 0, soft = 0, dark = 0, tight = 0, loose = 0, max = 0, refused = 0, drop = 0; var codes = new SortedDictionary<string, int>();
        for (int k = only >= 0 ? only : 0; k < (only >= 0 ? only + 1 : tries); k++) foreach (bool rich in new[] { false, true })
        {
            int[] t; try { t = House(k, rich); } catch (Exception) { if (only >= 0) throw; drop++; continue; }
            var bad = new List<string>();
            foreach (int what in new[] { HBServices.PLUMBING, HBServices.ELECTRIC })
            {
                Press p; var before = Copy(t);
                try { p = Run(t, what); } catch (Exception e) { bad.Add(e.ToString()); break; }
                if (only >= 0) Console.WriteLine(p.Say);
                if (p.Code != HBServices.READY) { refused++; codes[p.Say] = codes.GetValueOrDefault(p.Say) + 1; continue; }
                loose += HBServices.Loose(p.W); if (HBServices.Loose(p.W) > 0 && only < 0) codes[$"left out in house {k}{(rich ? " rich" : "")}, {(what == 1 ? "wiring" : "plumbing")}"] = HBServices.Loose(p.W);
                bad.AddRange(Check(t, what, HBServices.Loose(p.W)));
                if (!HBRules.CheckAll(t)) bad.Add("a record breaks the rules");
                if (Run(t, what, false, true, 50).Ops != 0) bad.Add("pressing again, in smaller steps, changed something");
                var after = Copy(t);
                Run(t, what, true); if (!SameHouse(before, t)) bad.Add("taking it out did not bring the house back");
                t = Copy(after); for (int u = p.Undo.Count - 1; u >= 0; u--) if (HBEdit.Apply(t, p.Undo[u], HBEdit.NewBatch(BATCH)) != 0) bad.Add("undo refused");
                if (!SameHouse(before, t)) bad.Add("undo did not bring the house back");
                t = after;
                var u2 = HBStore.Create(HBStore.Capacity(t), 0, 100); if (HBPack.Unpack(HBPack.Pack(t), u2) != 0 || !SameHouse(t, u2)) bad.Add("packing lost something");
            }
            // the kernel's measurements against the slower ones made for the comparison with older builds
            var seen = Look(t).m; var sum = WiringBench.Measure(t); if (Math.Abs(seen[HBWiring.CABLE] - sum.Cable) > 50 + sum.Cable * .01 || Math.Abs(seen[HBWiring.HOT_PIPE] - sum.Hot) > 200) bad.Add($"measured {seen[HBWiring.CABLE]} mm of cable and {seen[HBWiring.HOT_PIPE]} of hot pipe, not {sum.Cable:F0} and {sum.Hot:F0}");
            max = Math.Max(max, HBStore.Count(t));
            if (only >= 0) foreach (var b in bad.Where(b => b.EndsWith(")"))) Console.WriteLine("  " + b);
            soft += bad.RemoveAll(b => b.Contains("(soft)")); dark += bad.RemoveAll(b => b.Contains("(dark)")); tight += bad.RemoveAll(b => b.Contains("(tight)")); int gap = bad.RemoveAll(b => b.Contains("(spacing)")); wide += gap; if (gap > 0 && only < 0 && gaps.Count < 12) gaps.Add(k);
            if (bad.Count > 0) { wrong++; if (wrong <= 12 || only >= 0) { Console.WriteLine($"house {k}{(rich ? " rich" : "")}:"); foreach (var b in bad.Take(only >= 0 ? 99 : 4)) Console.WriteLine("  " + b); } }
            if (to != null && only >= 0) System.IO.File.WriteAllText(rich ? to.Replace(".json", ".rich.json") : to, LayoutJson.Write(t, "random " + k));
        }
        Console.WriteLine($"{(wrong == 0 ? "ok   " : "WRONG")} {tries} random houses, each plain and rich ({drop} not buildable): {wrong} with faults, {refused} presses refused, {loose} devices or fixtures left out, {soft} appliances without an outlet of their own, {dark} lights without a switch, {tight} panels with something in front, {wide} walls with a gap over 6 ft [{string.Join(' ', gaps)}], most records {max}");
        foreach (var c in codes.Take(25)) Console.WriteLine($"  {c.Key}: {c.Value}");
        return wrong == 0 ? 0 : 1;
    }

    /// One to three storeys, rooms cut at random, doors, windows, fixtures; upper storeys may be smaller,
    /// walls need not line up, and the whole may stand at an angle.
    public static int[] House(int seed, bool rich = false)
    {
        var r2 = new Random(seed + 1000000); List<(int g, int x, int y, int w, int d)> below = null; // rich: also stairs, room tags and the newer furniture, on top of the same house
        Random main = new(seed), r = main; var h = new HouseMaker(HBGrid.SQUARE, 100);
        int W = r.Next(50, 150) * 100, D = r.Next(45, 110) * 100, storeys = seed % 3 == 0 ? 1 : seed % 3 == 1 ? 2 : r.Next(2, 4), turn = seed % 5 == 4 ? 30 * r.Next(1, 12) : 0;
        double c = HBStore.Cos(turn), n = HBStore.Sin(turn);
        int X(double x, double y) => HBGrid.Round(x * c - y * n); int Y(double x, double y) => HBGrid.Round(x * n + y * c);
        int elev = 0, ox = 0, oy = 0;
        for (int lv = 0; lv < storeys; lv++)
        {
            int g = h.Level(elev, 2440, 300); elev += 2740;
            if (lv > 0 && r.Next(3) == 0) { int w2 = Math.Max(4500, W - r.Next(0, 30) * 100), d2 = Math.Max(4500, D - r.Next(0, 30) * 100); ox += r.Next(0, (W - w2) / 100 + 1) * 100; oy += r.Next(0, (D - d2) / 100 + 1) * 100; W = w2; D = d2; }
            if (turn == 0) h.Floor(g, ox, oy, ox + W, oy + D);
            int Wall(double x0, double y0, double x1, double y1, bool ext) => h.Wall(g, X(x0, y0), Y(x0, y0), X(x1, y1), Y(x1, y1), ext);
            var outer = new[] { Wall(ox, oy, ox + W, oy, true), Wall(ox + W, oy, ox + W, oy + D, true), Wall(ox + W, oy + D, ox, oy + D, true), Wall(ox, oy + D, ox, oy, true) };
            var rooms = new List<(int x, int y, int w, int d)>(); var used = new Dictionary<int, List<(int, int)>>();
            bool Fit(int wall, int at, int w) { double len = HBStore.WallLength(h.T, HBStore.Find(h.T, wall)); if (at < 130 || at + w > len - 130) return false; var u = used.TryGetValue(wall, out var q) ? q : used[wall] = new(); if (u.Any(a => at < a.Item2 + 120 && at + w > a.Item1 - 120)) return false; u.Add((at, at + w)); return true; }
            void Cut(int x, int y, int w, int d)
            {
                bool vert = w > d; int side = vert ? w : d;
                if (side < 3600 || (w * (long)d < 14000000 && r.Next(2) == 0)) { rooms.Add((x, y, w, d)); return; }
                int at = r.Next(15, side / 100 - 14) * 100; if (r.Next(6) == 0) at = Math.Min(side - 1500, 1200);
                int wall = vert ? Wall(x + at, y, x + at, y + d, false) : Wall(x, y + at, x + w, y + at, false); int len = vert ? d : w, dw = r.Next(3) == 0 ? 762 : 813;
                for (int k = 0; k < 9; k++) { int o = r.Next(2, Math.Max(3, (len - dw) / 100)) * 100; if (Fit(wall, o, dw)) { h.Open(wall, o, dw, r.Next(4) == 0 ? HBSchema.OP_PASSAGE : HBSchema.OP_DOOR); break; } }
                if (vert) { Cut(x, y, at, d); Cut(x + at, y, w - at, d); } else { Cut(x, y, w, at); Cut(x, y + at, w, d - at); }
            }
            Cut(ox, oy, W, D);
            if (lv == 0) for (int k = 0; k < 9; k++) if (Fit(outer[0], 200 + r.Next(Math.Max(1, (W - 1400) / 100)) * 100, 915)) { h.Open(outer[0], used[outer[0]][^1].Item1, 915, HBSchema.OP_ENTRY); break; }
            foreach (int wall in outer) for (int k = 0; k < 4; k++) { int w = r.Next(6, 22) * 100, len = (int)HBStore.WallLength(h.T, HBStore.Find(h.T, wall)), at = r.Next(2, Math.Max(3, (len - w) / 100)) * 100; int sill = r.Next(5) == 0 ? 0 : r.Next(6, 14) * 100; if (Fit(wall, at, w)) h.Open(wall, at, w, HBSchema.OP_WINDOW, Math.Min(1200, 2300 - sill), sill); }
            (double x, double y, double w, double d) hole = default; // nothing stands in the hole of the stairs
            if (lv > 0 && turn == 0) { var q = rooms[r.Next(rooms.Count)]; if (q.w > 2600 && q.d > 2600) { int vx = q.x + (r.Next(2) == 0 ? 0 : 500); h.Floor(g, vx, q.y, vx + 1500, q.y + 2400, true); hole = (vx + 750, q.y + 1200, 750, 1200); } }
            if (rich && lv > 0 && turn == 0 && hole.w > 0)
            {
                // a stair up into the hole, when it lies over one room of the storey below
                var into = below.FirstOrDefault(b => hole.x - 750 >= b.x && hole.x + 750 <= b.x + b.w && hole.y - 1200 >= b.y && hole.y + 1200 <= b.y + b.d);
                if (into.w > 0) h.Stair(into.g, (int)hole.x - 250, (int)(hole.y - 1100), 90, 900, 2300, 14);
            }
            below = rooms.Select(q => (g, q.x, q.y, q.w, q.d)).ToList();
            foreach (var q in rooms)
            {
                var put = new List<(double, double, double, double)>(); if (hole.w > 0) put.Add(hole);
                void Put(int type, int w = 0, int d = 0)
                {
                    int fw = w > 0 ? w : HBSchema.FurnitureSize(type, 0), fd = d > 0 ? d : HBSchema.FurnitureSize(type, 1);
                    for (int k = 0; k < 12; k++)
                    {
                        int side = r.Next(4), room = side % 2 == 0 ? q.w : q.d, deep = side % 2 == 0 ? q.d : q.w, gap = 85 + r.Next(3) * 20; if (room < fw + 260 || deep < fd + 700) continue;
                        double a = 130 + fw * .5 + r.NextDouble() * (room - fw - 260), b = gap + fd * .5; if (type == HBSchema.FU_SINK && seed % 7 == 3 && deep > 3500) b = deep * .5;
                        var (x, y, rot) = side == 0 ? (q.x + a, q.y + b, 90) : side == 1 ? (q.x + q.w - b, q.y + a, 180) : side == 2 ? (q.x + a, q.y + q.d - b, 270) : (q.x + b, q.y + a, 0);
                        double hx = (side % 2 == 0 ? fw : fd) * .5, hy = (side % 2 == 0 ? fd : fw) * .5;
                        if (put.Any(p => Math.Abs(p.Item1 - x) < p.Item3 + hx && Math.Abs(p.Item2 - y) < p.Item4 + hy)) continue;
                        put.Add((x, y, hx, hy)); h.Put(g, type, X(x, y), Y(x, y), (rot + turn) % 360, w, d); return;
                    }
                }
                int what = rooms.IndexOf(q) == 0 && lv == 0 ? 1 : r.Next(6);
                if (what == 0 || what == 5) { Put(HBSchema.FU_TOILET); Put(HBSchema.FU_SINK, 600, 480); if (r.Next(2) == 0) Put(HBSchema.FU_SHOWER); else Put(HBSchema.FU_BATH); if (r.Next(4) == 0) Put(HBSchema.FU_WASHER); }
                else if (what == 1 && lv == 0) { Put(HBSchema.FU_STOVE); Put(HBSchema.FU_SINK); Put(HBSchema.FU_FRIDGE); Put(HBSchema.FU_CABINET); Put(HBSchema.FU_CABINET, 1200); if (r.Next(2) == 0) Put(HBSchema.FU_DISHWASHER); }
                else if (what == 2) { Put(HBSchema.FU_BED); Put(HBSchema.FU_WARDROBE); }
                else if (what == 3) { Put(HBSchema.FU_SOFA); Put(HBSchema.FU_DESK); }
                else if (what == 4 && r.Next(3) == 0) { Put(HBSchema.FU_WATER_HEATER); Put(HBSchema.FU_WASHER); Put(HBSchema.FU_DRYER); }
                if (!rich) continue;
                int mx = X(q.x + q.w * .5, q.y + q.d * .5), my = Y(q.x + q.w * .5, q.y + q.d * .5); r = r2; // the plain house keeps its own dice
                if (r.Next(2) == 0) { var tag = HBEdit.NewBatch(1); int o = HBEdit.Add(tag, HBEdit.OP_PUT, 0, HBSchema.K_ROOM, g); tag[o + 3] = mx; tag[o + 4] = my; tag[o + 5] = r.Next(HBSchema.USES); if (HBEdit.Apply(h.T, tag, HBEdit.NewBatch(1)) != 0) throw new Exception("tag refused"); }
                if (what == 1 && lv == 0) { Put(HBSchema.FU_MICROWAVE); Put(HBSchema.FU_RANGE_HOOD); if (r.Next(2) == 0) h.Put(g, HBSchema.FU_ISLAND, mx, my, turn); }
                else if (r.Next(3) == 0) h.Put(g, HBSchema.FU_CEILING_FAN, mx, my, turn);
                foreach (int type in new[] { HBSchema.FU_FURNACE, HBSchema.FU_HEAT_PUMP, HBSchema.FU_TREADMILL, HBSchema.FU_WORKBENCH, HBSchema.FU_CAR, HBSchema.FU_BUNK_BED, HBSchema.FU_TV, HBSchema.FU_STOOL, HBSchema.FU_CRIB }) if (r.Next(12) == 0) Put(type);
                // any look: gas or electric, with a sink or without
                for (int i = 0; i < HBStore.Count(h.T); i++) { int o = HBStore.At(i); if (h.T[o + 1] == HBSchema.K_FURNITURE && h.T[o + 2] == g) h.T[o + HBSchema.U_STYLE] = r.Next(HBCatalog.Styles(h.T[o + HBSchema.U_TYPE])); }
                r = main;
            }
        }
        return h.T;
    }
}
