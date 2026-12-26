using System.IO.Compression;
using System.Text;
namespace HouseBuilder;

/// Prints and draws what HBFlow and HBAdvice make of a layout, and checks the rules against small plans
/// whose answer is known.
public static class FengShui
{
    static string Label(int[] t, int id)
    {
        int o = id == 0 ? -1 : HBStore.Find(t, id); if (o < 0) return "";
        int k = t[o + HBSchema.KIND], f = k == HBSchema.K_OPENING ? HBSchema.O_TYPE : k == HBSchema.K_FURNITURE ? HBSchema.U_TYPE : 0;
        return (f > 0 ? HBSchema.EnumNames(k, f).Split(',')[t[o + f]] : HBSchema.KindName(k).TrimEnd('s')) + " #" + id;
    }

    static IEnumerable<int> Levels(int[] t) => Enumerable.Range(0, HBStore.Count(t)).Select(HBStore.At).Where(o => t[o + 1] == HBSchema.K_LEVEL).OrderBy(o => t[o + HBSchema.LV_ELEV]).Select(o => t[o]);

    static FlowRun Run(int[] t, int level) { var r = FlowRun.Settle(t, level); r.Advise(t); return r; }
    static List<(int rule, int sev, int id, int other)> Found(FlowRun r) => Enumerable.Range(0, HBAdvice.Count(r.Job)).Select(k => k * HBAdvice.FSTRIDE).Select(p => (r.Found[p], r.Found[p + 1], r.Found[p + 2], r.Found[p + 3])).ToList();

    public static int Print(string path, int level, string dir)
    {
        var t = LayoutJson.Read(File.ReadAllText(path), out var name);
        var h = HouseRun.Of(t);
        foreach (int lv in Levels(t))
        {
            if (level != 0 && lv != level) continue;
            var r = h.On[lv]; double cell = r.M[HBFlow.SIZE] / 1000.0; cell *= cell;
            Console.WriteLine($"level {lv}: {r.M[HBFlow.ROOMS]} rooms, {r.M[HBFlow.SOURCES]} way(s) in, {r.M[HBFlow.REACHED] * cell:F0} m2 reached, {r.M[HBFlow.DEAD] * cell:F1} m2 shut off by furniture, {r.M[HBFlow.SEALED] * cell:F1} m2 with no way in; {r.M[HBFlow.REACHED]} cells, {r.M[HBFlow.VISITS]} visits");
            for (int y = r.M[HBFlow.NY] - 1; y >= 0; y--) { var s = new StringBuilder("  "); for (int x = 0; x < r.M[HBFlow.NX]; x++) s.Append(" x!.+#"[r.Cls[y * r.M[HBFlow.NX] + x]]); if (s.ToString().Trim() != "") Console.WriteLine(s); }
            foreach (var (rule, sev, id, other) in Found(r)) Console.WriteLine($"  {HBAdvice.Severity(sev)}: {HBAdvice.Name(rule)} ({Label(t, id)}{(other != 0 ? " / " + Label(t, other) : "")}). {HBAdvice.Fix(rule)}");
            if (r.M[HBFlow.NX] == 0) Console.WriteLine("  no floor, so nothing was judged");
            else if (r.M[HBFlow.SOURCES] == 0) Console.WriteLine("  qi cannot get in, so only the furniture was judged");
            else if (HBAdvice.Count(r.Job) == 0) Console.WriteLine("  nothing against the rules");
            if (dir != null) { Directory.CreateDirectory(dir); Draw(t, r, Path.Combine(dir, $"{name}-{lv}.png"), h); }
        }
        return 0;
    }

    // ---------- the net of rooms ----------

    static readonly string[] Kinds = { "", "front door", "door", "stair", "way out", "window", "drain", "fireplace" };

    /// hb topo: rooms, edges and what streams where, for the whole house.
    public static int Topo(string path)
    {
        var t = LayoutJson.Read(File.ReadAllText(path), out var name); var h = HouseRun.Of(t); var g = h.G; var q = h.Q;
        string Room(int n) => n == 0 ? "outside" : $"{HBTopo.Node(g, n, HBTopo.N_LEVEL)}.{HBTopo.Node(g, n, HBTopo.N_ROOM)}{((HBTopo.Node(g, n, HBTopo.N_USES) & 7) switch { 1 => " bath", 2 => " bed", 4 => " kitchen", _ => "" })}";
        Console.WriteLine($"{name}: {g[HBTopo.G_NODES]} rooms, {g[HBTopo.G_EDGES]} edges, {g[HBTopo.G_MOUTHS]} front door(s){(g[HBTopo.G_FULL] == 1 ? ", TOO BIG, some left out" : "")}");
        for (int n = 1; n <= g[HBTopo.G_NODES]; n++)
            Console.WriteLine($"  room {Room(n),-14} {HBTopo.Value(q, n, HBTopo.N_AREA),6:F1} m2  strength {HBTopo.Value(q, n, HBTopo.N_P):F2}  in {HBTopo.Value(q, n, HBTopo.N_IN),6:P1}  stays {HBTopo.Value(q, n, HBTopo.N_STAY),6:P1}  leaks {HBTopo.Value(q, n, HBTopo.N_LEAK),6:P1}  lingers {HBTopo.Value(q, n, HBTopo.N_LINGER),5:F2}  {HBTopo.RoleName(HBTopo.Node(g, n, HBTopo.N_ROLE))}{((HBTopo.Node(g, n, HBTopo.N_FLAGS) & HBTopo.NF_ENTRANCE) != 0 ? ", entrance" : "")}");
        for (int e = 0; e < g[HBTopo.G_EDGES]; e++)
        {
            double v = HBTopo.Flow(q, e); int a = HBTopo.Edge(g, e, HBTopo.E_A), b = HBTopo.Edge(g, e, HBTopo.E_B), fl = HBTopo.Edge(g, e, HBTopo.E_FLAGS); if (v < 0) (a, b, v) = (b, a, -v);
            Console.WriteLine($"  {Kinds[HBTopo.Edge(g, e, HBTopo.E_KIND)],-10} {Label(t, HBTopo.Edge(g, e, HBTopo.E_ID)),-16} {Room(a),-14} -> {Room(b),-14} {v,6:P1}{((fl & HBTopo.EF_RUN) != 0 ? "  straight run" : "")}{((fl & HBTopo.EF_LOOP) != 0 ? "  loop" : "")}{((fl & HBTopo.EF_BLOCKED) != 0 ? "  blocked" : "")}");
        }
        Console.WriteLine($"  of what comes in: {q[HBTopo.Q_KEPT]:P1} stays, {q[HBTopo.Q_RUN]:P1} runs straight out, {q[HBTopo.Q_DOORS]:P1} by other doors, {q[HBTopo.Q_WINDOWS]:P1} by windows, {q[HBTopo.Q_DRAINS]:P1} by drains and fireplaces");
        Console.WriteLine($"  score {h.Score}: {string.Join(", ", Enumerable.Range(0, HBTopo.PARTS).Select(i => $"{HBTopo.PartName(i)} {HBTopo.PartPoints(q, i, h.Bad[3], h.Bad[2], h.Bad[1])}/{HBTopo.PartMost(i)}"))}");
        return 0;
    }

    // ---------- picture ----------

    static readonly int[] Pale = { 214, 232, 240 };
    static readonly int[][] Colours = { new[] { 141, 141, 148 }, new[] { 90, 74, 140 }, new[] { 70, 146, 196 }, new[] { 92, 184, 130 }, new[] { 240, 106, 53 } };

    /// 1 pixel is 20 mm. Walls black, windows light blue, doors white, furniture outlined with its front edge thick.
    static void Draw(int[] t, FlowRun r, string file, HouseRun net = null)
    {
        const int S = 20; var m = r.M; if (m[HBFlow.NX] == 0) return;
        int w = m[HBFlow.NX] * m[HBFlow.SIZE] / S, h = m[HBFlow.NY] * m[HBFlow.SIZE] / S; var px = new byte[w * h * 3]; Array.Fill(px, (byte)250);
        void Dot(double x, double y, int c, int fat = 0)
        {
            int a = (int)((x - m[HBFlow.OX]) / S), b = h - 1 - (int)((y - m[HBFlow.OY]) / S);
            for (int i = a - fat; i <= a + fat; i++) for (int j = b - fat; j <= b + fat; j++) if (i >= 0 && j >= 0 && i < w && j < h) { int p = (j * w + i) * 3; px[p] = (byte)(c >> 16); px[p + 1] = (byte)(c >> 8); px[p + 2] = (byte)c; }
        }
        void Line(double x0, double y0, double x1, double y1, int c, int fat) { double d = Math.Max(1, Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0))); for (double s = 0; s <= d; s += 10) Dot(x0 + (x1 - x0) * s / d, y0 + (y1 - y0) * s / d, c, fat); }
        for (int j = 0; j < h; j++) for (int i = 0; i < w; i++)
        {
            int c = HBFlow.CellAt(m, m[HBFlow.OX] + (i + 0.5) * S, m[HBFlow.OY] + (h - 1 - j + 0.5) * S), k = c < 0 ? 0 : r.Cls[c];
            if (k > 0) for (int q = 0; q < 3; q++) px[(j * w + i) * 3 + q] = k == HBFlow.C_CALM ? (byte)(Pale[q] + (Colours[2][q] - Pale[q]) * (r.Speed[c] - 0.2) / 0.7) : (byte)Colours[k - 1][q];
        }
        int lv = m[HBFlow.LEVEL];
        for (int i = 0; i < HBStore.Count(t); i++)
        {
            int o = HBStore.At(i); if (t[o + HBSchema.LEVEL] != lv) continue;
            if (t[o + 1] == HBSchema.K_WALL) Line(t[o + 3], t[o + 4], t[o + 5], t[o + 6], 0x222222, t[o + HBSchema.W_THICK] / 2 / S);
            if (t[o + 1] == HBSchema.K_FURNITURE || t[o + 1] == HBSchema.K_STAIR)
            {
                bool stair = t[o + 1] == HBSchema.K_STAIR; int dir = t[o + HBSchema.U_ROT]; double c = HBStore.Cos(dir), s = HBStore.Sin(dir), hw = t[o + (stair ? HBSchema.S_WIDTH : HBSchema.U_W)] / 2.0, f0 = stair ? 0 : -t[o + HBSchema.U_D] / 2.0, f1 = stair ? t[o + HBSchema.S_RUN] : -f0;
                void Edge(double a, double b, double e, double f, int fat) => Line(t[o + 3] + c * a - s * b, t[o + 4] + s * a + c * b, t[o + 3] + c * e - s * f, t[o + 4] + s * e + c * f, stair ? 0x7a5230 : 0x5a3a78, fat);
                Edge(f0, -hw, f0, hw, stair ? 2 : 0); Edge(f1, -hw, f1, hw, stair ? 0 : 2); Edge(f0, -hw, f1, -hw, 0); Edge(f0, hw, f1, hw, 0);
                if (stair) for (double a = 250; a < f1; a += 250) Edge(a, -hw, a, hw, 0);
                else { int type = t[o + HBSchema.U_TYPE]; if (type == HBSchema.FU_BED) Edge(f0 + 450, -hw, f0 + 450, hw, 0); if (type == HBSchema.FU_STOVE) { Edge(f0, -hw, f1, hw, 0); Edge(f0, hw, f1, -hw, 0); } if (type is HBSchema.FU_TOILET or HBSchema.FU_BATH or HBSchema.FU_SHOWER or HBSchema.FU_SINK) Edge(0, 0, 1, 0, 4); }
            }
        }
        for (int i = 0; i < HBStore.Count(t); i++)
        {
            int o = HBStore.At(i); if (t[o + 1] != HBSchema.K_OPENING || t[o + 2] != lv) continue;
            int wl = HBStore.Find(t, t[o + HBSchema.O_WALL]); double len = HBStore.WallLength(t, wl), a = t[o + HBSchema.O_OFFSET] / len, b = a + t[o + HBSchema.O_WIDTH] / len, dx = t[wl + 5] - t[wl + 3], dy = t[wl + 6] - t[wl + 4]; int type = t[o + HBSchema.O_TYPE];
            Line(t[wl + 3] + dx * a, t[wl + 4] + dy * a, t[wl + 3] + dx * b, t[wl + 4] + dy * b, type == HBSchema.OP_WINDOW ? 0x66ccff : type == HBSchema.OP_ENTRY ? 0xffd000 : type == HBSchema.OP_BACKDOOR ? 0xff8800 : 0xffffff, 3);
        }
        var path = new int[400];
        if (net != null) for (int e = 0; e < net.G[HBTopo.G_EDGES]; e++) { int n = HBTopo.Way(net.G, net.Q, m, r.Pull, r.Phi, e, path); for (int i = 0; i + 1 < n; i++) Line(path[i * 2], path[i * 2 + 1], path[i * 2 + 2], path[i * 2 + 3], 0xffa040, 1); }
        for (int q = 0; q <= m[HBFlow.ROOMS]; q++) { int n = HBFlow.Route(m, r.F, r.Pull, r.Phi, q, path); for (int i = 0; i + 1 < n; i++) Line(path[i * 2], path[i * 2 + 1], path[i * 2 + 2], path[i * 2 + 3], 0xffffff, 0); }
        for (int k = 0; k < HBAdvice.Count(r.Job); k++) { int p = k * HBAdvice.FSTRIDE; Line(r.Found[p + 4], r.Found[p + 5], r.Found[p + 6], r.Found[p + 7], r.Found[p + 1] == 3 ? 0xd00000 : r.Found[p + 1] == 2 ? 0xd06000 : 0xc0a000, 1); }
        Png(file, w, h, px);
    }

    static void Png(string file, int w, int h, byte[] rgb)
    {
        using var f = File.Create(file); f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        void Chunk(string type, byte[] d) { var b = Encoding.ASCII.GetBytes(type).Concat(d).ToArray(); uint c = 0xffffffff; foreach (byte x in b) { c ^= x; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xedb88320 ^ (c >> 1) : c >> 1; } f.Write(Big(d.Length)); f.Write(b); f.Write(Big((int)~c)); }
        static byte[] Big(int v) => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v };
        Chunk("IHDR", Big(w).Concat(Big(h)).Concat(new byte[] { 8, 2, 0, 0, 0 }).ToArray());
        var ms = new MemoryStream(); using (var z = new ZLibStream(ms, CompressionLevel.Optimal, true)) for (int y = 0; y < h; y++) { z.WriteByte(0); z.Write(rgb, y * w * 3, w * 3); }
        Chunk("IDAT", ms.ToArray()); Chunk("IEND", Array.Empty<byte>());
    }

    // ---------- plans whose answer is known ----------

    const int D = HBSchema.OP_DOOR, EN = HBSchema.OP_ENTRY, BA = HBSchema.OP_BACKDOOR, W = HBSchema.OP_WINDOW, P = HBSchema.OP_PASSAGE;
    const int BED = HBSchema.FU_BED, DESK = HBSchema.FU_DESK, STOVE = HBSchema.FU_STOVE, SOFA = HBSchema.FU_SOFA, TABLE = HBSchema.FU_TABLE, SINK = HBSchema.FU_SINK, FRIDGE = HBSchema.FU_FRIDGE, TOILET = HBSchema.FU_TOILET, SHOWER = HBSchema.FU_SHOWER, WARDROBE = HBSchema.FU_WARDROBE;

    /// A rectangle of outside walls.
    class Box
    {
        public HouseMaker H = new(HBGrid.SQUARE, 50); public int G, S, E, N, We;
        public Box(int w = 10000, int h = 8000) { G = H.Level(0, 2440, 300); Shell(w, h); }
        public void Shell(int w, int h) { H.Floor(G, 0, 0, w, h); S = H.Wall(G, 0, 0, w, 0, true); E = H.Wall(G, w, 0, w, h, true); N = H.Wall(G, w, h, 0, h, true); We = H.Wall(G, 0, h, 0, 0, true); }
        public int Wall(int a, int b, int c, int d) => H.Wall(G, a, b, c, d);
        public int Put(int type, int x, int y, int face, int w = 0, int d = 0) => H.Put(G, type, x, y, face, w, d);
        public Box Entry(int at = 2000) { H.OpenAt(S, at, 915, EN); return this; }
    }

    // A bedroom in the north-east with its door at x 5500-6313, y 4000; entry far off its axis.
    static Box Bedroom() { var b = new Box(); b.Entry(1000); int w = b.Wall(5000, 4000, 10000, 4000); b.Wall(5000, 4000, 5000, 8000); b.H.OpenAt(w, 5500, 813, D); return b; }

    static int bad, good; static string pics;

    static void Case(string what, Box b, int rule, bool fires, int sev = 0, int level = 0)
    {
        var r = Run(b.H.T, level == 0 ? b.G : level); var f = Found(r).Where(x => x.rule == rule).ToList();
        bool ok = fires ? f.Count > 0 && (sev == 0 || f.Max(x => x.sev) == sev) : f.Count == 0;
        if (ok) good++; else { bad++; Console.WriteLine($"WRONG {what}: {HBAdvice.Name(rule)} {(fires ? "should fire" + (sev > 0 ? $" at {sev}" : "") : "should not fire")}; found: {string.Join("; ", Found(r).Select(x => $"{HBAdvice.Name(x.rule)} {x.sev} {Label(b.H.T, x.id)}"))}"); Draw(b.H.T, r, Path.Combine(pics, "wrong-" + bad + ".png")); }
        tried[rule] |= fires ? 1 : 2;
    }
    static readonly int[] tried = new int[HBAdvice.RULES];
    static void Check(string what, bool ok) { if (ok) good++; else { bad++; Console.WriteLine("WRONG " + what); } }

    static Box With(Box b, Action<Box> a) { a(b); return b; }

    public static int Test(string dir)
    {
        pics = dir; Directory.CreateDirectory(dir);
        Rules(); Pictures(); Edges(); Textbook(); Net(); NetRules();
        for (int k = 0; k < HBAdvice.RULES; k++) Check($"rule {k} {HBAdvice.Name(k)} tried both ways", tried[k] == 3);
        for (int k = 0; k < HBAdvice.RULES; k++) { Check($"words of rule {k}", HBAdvice.Name(k).Length is > 0 and <= 34 && HBAdvice.Fix(k).Length is > 0 and <= 40 && HBAdvice.Says(k) != "" && HBAdvice.Who(k) != ""); }
        Console.WriteLine($"{(bad == 0 ? "ok   " : "WRONG")} feng shui: {good} checks right, {bad} wrong");
        return bad == 0 ? 0 : 1;
    }

    static void Rules()
    {
        int R = HBAdvice.THROUGH_DOOR;
        Case("back door opposite", With(new Box().Entry(), b => b.H.OpenAt(b.N, 2000, 915, BA)), R, true, 3);
        Case("back door one width aside", With(new Box().Entry(), b => b.H.OpenAt(b.N, 2950, 915, BA)), R, false);
        Case("low table in the line", With(new Box().Entry(), b => { b.H.OpenAt(b.N, 2000, 915, BA); b.Put(TABLE, 2457, 4000, 0); }), R, true);
        Case("wardrobe in the line", With(new Box().Entry(), b => { b.H.OpenAt(b.N, 2000, 915, BA); b.Put(WARDROBE, 2457, 4000, 90); }), R, false);
        Case("wall with a door in line", With(new Box().Entry(), b => { b.H.OpenAt(b.N, 2000, 915, BA); b.H.OpenAt(b.Wall(0, 4000, 10000, 4000), 2050, 813, D); }), R, true);
        Case("wall with a door aside", With(new Box().Entry(), b => { b.H.OpenAt(b.N, 2000, 915, BA); b.H.OpenAt(b.Wall(0, 4000, 10000, 4000), 4000, 813, D); }), R, false);
        Case("back door on a side wall", With(new Box().Entry(), b => b.H.OpenAt(b.We, 3000, 915, BA)), R, false);
        R = HBAdvice.THROUGH_WINDOW;
        Case("window opposite", With(new Box().Entry(), b => b.H.OpenAt(b.N, 1800, 1500, W)), R, true, 1);
        Case("glass to the floor opposite", With(new Box().Entry(), b => b.H.Open(b.N, 7000, 1500, W, 2000, 50)), R, true, 2);
        Case("window aside", With(new Box().Entry(), b => b.H.OpenAt(b.N, 3200, 1500, W)), R, false);
        R = HBAdvice.STAIR_FACES;
        Case("stair straight ahead", With(new Box().Entry(), b => b.H.Stair(b.G, 2457, 3000, 90, 1000, 3600, 15)), R, true, 3);
        Case("stair 5 m ahead", With(new Box(10000, 12000).Entry(), b => b.H.Stair(b.G, 2457, 5000, 90, 1000, 3600, 15)), R, true, 2);
        Case("stair 7 m ahead", With(new Box(10000, 12000).Entry(), b => b.H.Stair(b.G, 2457, 7000, 90, 1000, 3600, 15)), R, false);
        Case("stair seen from its high end", With(new Box().Entry(), b => b.H.Stair(b.G, 2457, 6600, 270, 1000, 3600, 15)), R, false);
        Case("stair turned aside", With(new Box().Entry(), b => b.H.Stair(b.G, 3500, 3000, 0, 1000, 3600, 15)), R, false);
        Case("stair beside the line", With(new Box().Entry(), b => b.H.Stair(b.G, 4000, 3000, 90, 1000, 3600, 15)), R, false);
        Box Bath(int door) => With(new Box().Entry(), b => { int w = b.Wall(0, 5000, 5000, 5000); b.Wall(5000, 5000, 5000, 8000); b.H.OpenAt(w, door, 762, D); b.Put(TOILET, 500, 7500, 270); });
        R = HBAdvice.BATH_FACES; Case("bathroom door ahead", Bath(2000), R, true); Case("bathroom door aside", Bath(3500), R, false);
        Case("door ahead, but not a bathroom", With(new Box().Entry(), b => { int w = b.Wall(0, 5000, 5000, 5000); b.Wall(5000, 5000, 5000, 8000); b.H.OpenAt(w, 2000, 762, D); }), R, false);
        R = HBAdvice.STOVE_SEEN;
        Case("stove ahead", With(new Box().Entry(), b => b.Put(STOVE, 3500, 7500, 270)), R, true);
        Case("stove behind a wall", With(new Box().Entry(), b => { b.Put(STOVE, 3500, 7500, 270); b.H.OpenAt(b.Wall(0, 4000, 10000, 4000), 8000, 813, D); }), R, false);
        Case("stove well to the side", With(new Box().Entry(), b => b.Put(STOVE, 9500, 2500, 180)), R, false);
        R = HBAdvice.NO_ARRIVAL;
        Case("sofa in the entrance", With(new Box().Entry(), b => b.Put(SOFA, 2457, 1300, 270)), R, true, 2);
        Case("sofa 1.5 m in", With(new Box().Entry(), b => b.Put(SOFA, 2457, 2050, 270)), R, false);
        Case("wall 0.8 m in", With(new Box().Entry(), b => b.Wall(1000, 900, 4000, 900)), R, true, 1);
        Case("wall 1.5 m in", With(new Box().Entry(), b => b.Wall(1000, 1650, 4000, 1650)), R, false);
        R = HBAdvice.DOOR_BLOCKED;
        Case("wardrobe before the bedroom door", With(Bedroom(), b => b.Put(WARDROBE, 5900, 4500, 90)), R, true); Case("wardrobe beside it", With(Bedroom(), b => b.Put(WARDROBE, 7300, 4400, 90)), R, false);
        Box Row(int second) => With(new Box().Entry(), b => { b.H.OpenAt(b.Wall(0, 2500, 10000, 2500), 2050, 813, D); b.H.OpenAt(b.Wall(0, 5000, 10000, 5000), second, 813, D); });
        R = HBAdvice.THREE_DOORS; Case("entry and two doors in line", Row(2050), R, true); Case("the last one aside", Row(3200), R, false);
        Case("two wide openings are rooms, not doors", With(new Box().Entry(), b => { b.H.OpenAt(b.Wall(0, 2500, 10000, 2500), 1500, 2000, P); b.H.OpenAt(b.Wall(0, 5000, 10000, 5000), 1500, 2000, P); }), R, false);
        R = HBAdvice.CENTRE_TAKEN;
        Case("stove in the middle", With(new Box().Entry(), b => b.Put(STOVE, 5000, 4000, 0)), R, true, 2); Case("stove at the wall", With(new Box().Entry(), b => b.Put(STOVE, 9500, 4000, 180)), R, false);
        Case("bathroom in the middle", With(new Box().Entry(), b => { b.H.OpenAt(b.Wall(3500, 3000, 6500, 3000), 4500, 762, D); b.Wall(6500, 3000, 6500, 5000); b.Wall(6500, 5000, 3500, 5000); b.Wall(3500, 5000, 3500, 3000); b.Put(TOILET, 6100, 4500, 180); }), R, true, 3);
        Case("stair at the side", With(new Box().Entry(), b => b.H.Stair(b.G, 9300, 2000, 90, 1000, 3600, 15)), R, false); Case("stair half in the middle", With(new Box().Entry(), b => b.H.Stair(b.G, 5000, 4400, 90, 1000, 3000, 15)), R, true, 1); Case("stair just touching it", With(new Box().Entry(), b => b.H.Stair(b.G, 5000, 4900, 90, 1000, 3000, 15)), R, false); Case("stair in the middle", With(new Box().Entry(), b => b.H.Stair(b.G, 5000, 2300, 90, 1000, 3600, 15)), R, true);
        Box L(int cw, int ch) => With(new Box(1000, 1000), b => { b.H = new(HBGrid.SQUARE, 50); b.G = b.H.Level(0, 2440, 300); b.H.Floor(b.G, 0, 0, 10000, 8000 - ch); b.H.Floor(b.G, 0, 8000 - ch, 10000 - cw, 8000); b.S = b.H.Wall(b.G, 0, 0, 10000, 0, true); b.H.Wall(b.G, 10000, 0, 10000, 8000 - ch, true); b.H.Wall(b.G, 10000, 8000 - ch, 10000 - cw, 8000 - ch, true); b.H.Wall(b.G, 10000 - cw, 8000 - ch, 10000 - cw, 8000, true); b.H.Wall(b.G, 10000 - cw, 8000, 0, 8000, true); b.H.Wall(b.G, 0, 8000, 0, 0, true); b.Entry(); });
        R = HBAdvice.CORNER_MISSING; Case("L shape, 5 x 4 m gone", L(5000, 4000), R, true, 2); Case("2.4 x 2 m gone", L(2400, 2000), R, true, 1); Case("1 x 1.5 m notch", L(1000, 1500), R, false); Case("rectangle", new Box().Entry(), R, false);
        Box Facing(int second, bool beds) => With(new Box().Entry(4600), b => { int a = b.Wall(4400, 0, 4400, 8000), c = b.Wall(5700, 0, 5700, 8000); b.H.OpenAt(a, 4000, 813, D); b.H.OpenAt(c, second, 813, D); if (beds) { b.Put(BED, 1100, 6500, 0); b.Put(BED, 8900, 6500, 180); } });
        R = HBAdvice.DOORS_FACE; Case("bedrooms face to face", Facing(4000, true), R, true); Case("bedrooms, doors apart", Facing(5200, true), R, false); Case("other rooms face to face", Facing(4000, false), R, false);

        R = HBAdvice.BED_IN_LINE;
        Case("feet to the door", With(Bedroom(), b => b.Put(BED, 5950, 6850, 270)), R, true, 3); Case("across the doorway's strip", With(Bedroom(), b => b.Put(BED, 6150, 6500, 0)), R, true, 2); Case("just out of the strip", With(Bedroom(), b => b.Put(BED, 7000, 6850, 270)), R, false);
        Case("no door, only a doorway: still a door", With(new Box(), b => { b.Entry(1000); int w = b.Wall(5000, 4000, 10000, 4000); b.Wall(5000, 4000, 5000, 8000); b.H.OpenAt(w, 5500, 900, P); b.Put(BED, 5950, 6850, 270); }), R, true, 3);
        R = HBAdvice.BED_NO_SIGHT; Case("bed turned away", With(Bedroom(), b => b.Put(BED, 8000, 6500, 90)), R, true); Case("textbook bed", With(Bedroom(), b => b.Put(BED, 8500, 6850, 270)), R, false);
        Case("sees through a doorway without a door", With(new Box(), b => { b.Entry(1000); int w = b.Wall(5000, 4000, 10000, 4000); b.Wall(5000, 4000, 5000, 8000); b.H.OpenAt(w, 5500, 900, P); b.Put(BED, 8500, 6850, 270); }), R, false);
        R = HBAdvice.BED_NO_WALL; Case("bed in the middle", With(Bedroom(), b => b.Put(BED, 8000, 5900, 270)), R, true); Case("head on the wall", With(Bedroom(), b => b.Put(BED, 8500, 6850, 270)), R, false);
        R = HBAdvice.BED_WINDOW; Case("window over the head", With(Bedroom(), b => { b.Put(BED, 8500, 6850, 270); b.H.OpenAt(b.N, 8000, 1000, W); }), R, true); Case("window beside the bed", With(Bedroom(), b => { b.Put(BED, 8900, 6850, 270); b.H.OpenAt(b.N, 6500, 1200, W); }), R, false);
        Box Wet(int toiletY, int doorY, int bx, int by, int face) { var b = new Box(); b.Entry(1000); int s = b.Wall(3000, 4000, 10000, 4000), e = b.Wall(5000, 4000, 5000, 8000); b.Wall(3000, 4000, 3000, 8000); b.H.OpenAt(s, 5500, 813, D); b.H.OpenAt(e, doorY, 762, D); b.Put(TOILET, 4500, toiletY, 180); b.Put(BED, bx, by, face); return b; }
        R = HBAdvice.BED_TOILET_WALL; Case("toilet behind the head", Wet(6900, 4300, 6100, 6800, 0), R, true, 2); Case("toilet further along the wall", Wet(4700, 7100, 6100, 6000, 0), R, false);
        R = HBAdvice.BED_BATH_DOOR; Case("bed opposite the bathroom", Wet(4700, 6000, 8850, 6300, 180), R, true); Case("bed aside of it", Wet(4700, 7100, 8850, 5000, 180), R, false);
        R = HBAdvice.BED_CORNER;
        Box Closet(int x, int cx) => With(Bedroom(), b => { b.Wall(cx, 4000, cx, 6200); b.Wall(cx, 6200, 10000, 6200); b.Put(BED, x, 6850, 270); });
        Case("closet corner at the pillow", Closet(7100, 8500), R, true); Case("corner too far off", Closet(6000, 8900), R, false); Case("wardrobe edge at the pillow", With(Bedroom(), b => { b.Put(BED, 8400, 6850, 270); b.Put(WARDROBE, 9650, 5700, 180, 1500, 600); }), R, true); Case("wardrobe along the same wall", With(Bedroom(), b => { b.Put(BED, 8000, 6850, 270); b.Put(WARDROBE, 9500, 4400, 90); }), R, false);

        R = HBAdvice.DESK_BACK; Case("desk against the far wall", With(Bedroom(), b => b.Put(DESK, 8000, 7500, 90)), R, true); Box Desk() => With(Bedroom(), b => b.Put(DESK, 8900, 6200, 180)); Case("textbook desk", Desk(), R, false);
        R = HBAdvice.DESK_NO_WALL; Case("textbook desk, window behind", With(Desk(), b => b.H.OpenAt(b.E, 5700, 1000, W)), R, true); Case("textbook desk", Desk(), R, false);
        R = HBAdvice.DESK_IN_LINE; Case("desk facing the doorway", With(Bedroom(), b => b.Put(DESK, 5950, 6500, 270)), R, true); Case("textbook desk", Desk(), R, false);
        R = HBAdvice.SOFA_BACK; Case("sofa back to the door", With(new Box().Entry(), b => b.Put(SOFA, 2457, 4500, 90)), R, true); Case("sofa on the far wall", With(new Box().Entry(), b => b.Put(SOFA, 6000, 7400, 270)), R, false);
        R = HBAdvice.SOFA_NO_WALL; Case("sofa in the open", With(new Box().Entry(), b => b.Put(SOFA, 6000, 5000, 270)), R, true); Case("sofa on the far wall", With(new Box().Entry(), b => b.Put(SOFA, 6000, 7400, 270)), R, false);

        Box Kitchen(int x, int y, int face) => With(Bedroom(), b => b.Put(STOVE, x, y, face));
        R = HBAdvice.STOVE_BACK; Case("stove opposite the door", Kitchen(6600, 7550, 270), R, true); Case("stove on the door's own wall", Kitchen(8000, 4450, 90), R, false);
        R = HBAdvice.STOVE_IN_LINE; Case("stove in the doorway's strip", Kitchen(5950, 7550, 270), R, true); Case("stove aside", Kitchen(8000, 7550, 270), R, false);
        R = HBAdvice.STOVE_NO_WALL; Case("stove under a window", With(Kitchen(8000, 7550, 270), b => b.H.OpenAt(b.N, 7500, 1000, W)), R, true); Case("stove on an island", Kitchen(8000, 6000, 270), R, true); Case("stove on the wall", Kitchen(8000, 7550, 270), R, false);
        R = HBAdvice.STOVE_WATER;
        Case("sink beside the stove", With(Kitchen(8000, 7550, 270), b => b.Put(SINK, 8900, 7600, 270)), R, true, 2); Case("a metre of worktop between", With(Kitchen(7500, 7550, 270), b => b.Put(SINK, 9300, 7600, 270)), R, false);
        Case("sink opposite, 1 m", With(Kitchen(8000, 7550, 270), b => b.Put(SINK, 8000, 6000, 90)), R, true); Case("sink opposite, 2.5 m", With(Kitchen(8000, 7550, 270), b => b.Put(SINK, 8000, 4400, 90)), R, false);
        Case("sink on the other side of a wall", With(new Box().Entry(), b => { b.Wall(5000, 0, 5000, 8000); b.Put(STOVE, 4550, 7550, 270, 762); b.Put(SINK, 5450, 7600, 270); }), R, false);
        R = HBAdvice.STOVE_FRIDGE; Case("fridge touches the stove", With(Kitchen(8000, 7550, 270), b => b.Put(FRIDGE, 8850, 7550, 270)), R, true, 1); Case("cupboard between", With(Kitchen(8000, 7550, 270), b => b.Put(FRIDGE, 9400, 7550, 270)), R, false);
        Box Above(int x, int y, int what)
        {
            var b = new Box(); b.Entry(2000); if (what == 1) b.Put(STOVE, 8000, 7500, 270); if (what == 2) b.Put(BED, 8900, 5500, 180);
            int g = b.G; b.G = b.H.Level(2740, 2440, 300); b.Shell(10000, 8000); int w = b.Wall(x, y, x + 2500, y); b.Wall(x, y, x, y + 2500); b.Wall(x + 2500, y, x + 2500, y + 2500); b.Wall(x, y + 2500, x + 2500, y + 2500); b.H.OpenAt(w, x + 300, 762, D); b.Put(TOILET, x + 2000, y + 1500, 180); return b;
        }
        R = HBAdvice.BATH_ABOVE; Case("bathroom over the front door", Above(1300, 100, 0), R, true); Case("over the stove", Above(7000, 5300, 1), R, true); Case("over the bed", Above(7300, 4500, 2), R, true); Case("over none of them", Above(4500, 3000, 2), R, false);
    }

    // The picture itself.
    static void Pictures()
    {
        var a = new Box().Entry(); var plain = Run(a.H.T, a.G); a.H.OpenAt(a.E, 3000, 1500, W); a.H.OpenAt(a.We, 5000, 1500, W); var glass = Run(a.H.T, a.G);
        Check("windows off the line change nothing", plain.Cls.SequenceEqual(glass.Cls));
        Check("a plain room is reached all over", plain.M[HBFlow.SEALED] == 0 && plain.M[HBFlow.DEAD] == 0 && plain.M[HBFlow.REACHED] > 1200);
        var b = new Box().Entry(); b.Wall(5000, 4000, 10000, 4000); b.Wall(5000, 4000, 5000, 8000); var r = Run(b.H.T, b.G);
        Check("a room without a door is shut off: 20 m2", Math.Abs(r.M[HBFlow.SEALED] / 16.0 - 20) < 2);
        b = Bedroom(); b.Put(TABLE, 5900, 4550, 90, 2200, 900); r = Run(b.H.T, b.G); Check("a table across the doorway makes the bedroom stale", r.M[HBFlow.DEAD] / 16.0 > 12);
        b = Bedroom(); b.Put(TABLE, 8000, 6000, 90, 2200, 900); r = Run(b.H.T, b.G); Check("a table in the middle does not", r.M[HBFlow.DEAD] == 0);
        b = Bedroom(); b.Put(SOFA, 7500, 7000, 270, 5000, 500); r = Run(b.H.T, b.G); Check("a corner behind a sofa goes stale", r.M[HBFlow.DEAD] is > 4 and < 80);
        foreach (int room in Enumerable.Range(1, r.M[HBFlow.ROOMS])) { var p = new int[400]; int n = HBFlow.Route(r.M, r.F, r.Pull, r.Phi, room, p); Check($"way into room {room}", n > 30); Check("starts at the front door", Math.Abs(p[0] - 1457) < 400 && p[1] < 500); for (int i = 0; i + 1 < n; i++) if (Math.Abs(p[i * 2] - p[i * 2 + 2]) + Math.Abs(p[i * 2 + 1] - p[i * 2 + 3]) > 900) Check($"no jumps in it ({i} of {n})", false); }
    }

    // ---------- the net of rooms, against cases worked out by hand ----------

    static bool Near(double a, double b, double by = 1e-9) => Math.Abs(a - b) <= by;

    // In every room what streams in is what streams out and what settles; the same for the whole house.
    static double Leftover(HouseRun h)
    {
        var g = h.G; var q = h.Q; double worst = 0; if (q[HBTopo.Q_TOTAL] == 0) return 0;
        for (int n = 1; n <= g[HBTopo.G_NODES]; n++)
        {
            double sum = -HBTopo.Value(q, n, HBTopo.N_STAY);
            for (int e = 0; e < g[HBTopo.G_EDGES]; e++) { if (HBTopo.Edge(g, e, HBTopo.E_B) == n) sum += HBTopo.Flow(q, e); if (HBTopo.Edge(g, e, HBTopo.E_A) == n) sum -= HBTopo.Flow(q, e); }
            worst = Math.Max(worst, Math.Abs(sum));
        }
        return Math.Max(worst, Math.Abs(1 - q[HBTopo.Q_KEPT] - q[HBTopo.Q_RUN] - q[HBTopo.Q_DOORS] - q[HBTopo.Q_WINDOWS] - q[HBTopo.Q_DRAINS]));
    }

    static int At(HouseRun h, int level, double x, double y) { var r = h.On[level]; return HBTopo.NodeOf(h.G, level, HBFlow.RoomAt(r.M, r.F, r.Pull, x, y)); }
    static double Strength(HouseRun h, int n) => HBTopo.Value(h.Q, n, HBTopo.N_P);
    static int Role(HouseRun h, int n) => HBTopo.Node(h.G, n, HBTopo.N_ROLE);
    static double FlowOf(HouseRun h, int id) => Enumerable.Range(0, h.G[HBTopo.G_EDGES]).Where(e => HBTopo.Edge(h.G, e, HBTopo.E_ID) == id).Select(e => HBTopo.Flow(h.Q, e)).DefaultIfEmpty(double.NaN).First();
    static HouseRun Whole(string what, Box b) { var h = HouseRun.Of(b.H.T); Check($"{what}: in = out + stays in every room ({Leftover(h):E1})", Leftover(h) < 1e-12); return h; }

    static void Net()
    {
        // One room, one door 915 wide in the middle of a 4 x 4 m room's south wall, 2 m from the middle. By hand:
        // G = 1 / (1 / (0.915 * 3) + 0.05 * 2) and the room takes in 1, so its strength is G / (G + 1).
        var b = new Box(4000, 4000); b.H.Open(b.S, 1550, 915, EN, 2032, 0); var h = Whole("one room", b); double k = 1 / (1 / (0.915 * 3) + 0.05 * 2); int a = At(h, b.G, 2000, 2000);
        Check($"one room by hand: {k / (k + 1):F4}, got {Strength(h, a):F4}", Near(Strength(h, a), k / (k + 1), 0.002) && Near(h.Q[HBTopo.Q_KEPT], 1) && Role(h, a) == HBTopo.GATHERING);
        // Three equal rooms in a row, doors in the middle, no way out. Each takes in 1/3. From the far end:
        // through the last door goes s3 / 3, so s2 = s3 (1 + 1 / (3 g)); through the one before (s2 + s3) / 3, and so on.
        Box Corridor() { var c = new Box(4000, 12000); c.H.Open(c.S, 1550, 900, EN, 2032, 0); foreach (int y in new[] { 4000, 8000 }) c.H.Open(c.Wall(0, y, 4000, y), 1550, 900, D, 2032, 0); return c; }
        b = Corridor(); h = Whole("corridor", b); double g = 1 / (1 / 0.9 + 0.2), s3 = 1, s2 = s3 + s3 / 3 / g, s1 = s2 + (s2 + s3) / 3 / g; int r1 = At(h, b.G, 2000, 2000), r2 = At(h, b.G, 2000, 6000), r3 = At(h, b.G, 2000, 10000);
        Check($"corridor by hand: {s2 / s1:F3} and {s3 / s1:F3}, got {Strength(h, r2) / Strength(h, r1):F3} and {Strength(h, r3) / Strength(h, r1):F3}", Near(Strength(h, r2) / Strength(h, r1), s2 / s1, 0.02) && Near(Strength(h, r3) / Strength(h, r1), s3 / s1, 0.02));
        Check("corridor: weaker the further from the front door", Strength(h, r1) > Strength(h, r2) && Strength(h, r2) > Strength(h, r3) && Strength(h, r3) > 0);
        Check("corridor: two rooms to pass through, the last gathers", Role(h, r1) == HBTopo.PASS_THROUGH && Role(h, r2) == HBTopo.PASS_THROUGH && Role(h, r3) is HBTopo.GATHERING or HBTopo.STAGNANT);
        Check("corridor: what goes into the last room is what settles there", Near(HBTopo.Value(h.Q, r3, HBTopo.N_IN), HBTopo.Value(h.Q, r3, HBTopo.N_STAY), 1e-12));
        // the same with a back door at the far end, straight ahead
        var c2 = Corridor(); int back = c2.H.Open(c2.N, 1550, 900, BA, 2032, 0); var h2 = Whole("corridor with a back door in line", c2);
        Check($"a back door in line takes much ({FlowOf(h2, back):P0})", FlowOf(h2, back) > 0.4 && Near(FlowOf(h2, back), h2.Q[HBTopo.Q_RUN], 1e-12));
        Check("and the rooms get less than without it", Strength(h2, At(h2, c2.G, 2000, 6000)) < Strength(h, r2));
        Check("the last room leaks", Role(h2, At(h2, c2.G, 2000, 10000)) == HBTopo.LEAKING);
        c2 = Corridor(); back = c2.H.Open(c2.E, 9500, 900, BA, 2032, 0); h2 = Whole("back door round the corner", c2); Check($"out of line it takes little ({FlowOf(h2, back):P0})", FlowOf(h2, back) is > 0.01 and < 0.2 && h2.Q[HBTopo.Q_RUN] == 0);
        c2 = Corridor(); foreach (int y in new[] { 1000, 5000, 9000 }) c2.H.Open(c2.E, y, 1500, W, 1200, 900); h2 = Whole("windows aside", c2); Check($"three windows aside take next to nothing ({h2.Q[HBTopo.Q_WINDOWS]:P1})", h2.Q[HBTopo.Q_WINDOWS] is > 0 and < 0.03);
        c2 = Corridor(); int pane = c2.H.Open(c2.N, 1250, 1500, W, 1200, 900); h2 = Whole("window ahead", c2); Check($"a window ahead takes a part, less than a back door ({FlowOf(h2, pane):P0})", FlowOf(h2, pane) is > 0.1 and < 0.4);
        // four rooms round a cross of walls, a door in each: a ring. The two beside the entrance room are alike, but for the door's place.
        Box Ring(bool closed) { var c = new Box(8000, 8000); c.H.Open(c.S, 1550, 900, EN, 2032, 0); int[] w = { c.Wall(4000, 0, 4000, 4000), c.Wall(4000, 4000, 4000, 8000), c.Wall(0, 4000, 4000, 4000), c.Wall(4000, 4000, 8000, 4000) }; for (int i = 0; i < (closed ? 4 : 3); i++) c.H.Open(w[i], 1550, 900, D, 2032, 0); return c; }
        b = Ring(true); h = Whole("ring", b); int p1 = At(h, b.G, 2000, 2000), p2 = At(h, b.G, 6000, 2000), p3 = At(h, b.G, 2000, 6000), p4 = At(h, b.G, 6000, 6000);
        Check("ring: all four on a loop, both ways round alike", new[] { p1, p2, p3, p4 }.All(n => Role(h, n) == HBTopo.LOOP) && Near(Strength(h, p2), Strength(h, p3), 0.01));
        b = Ring(false); var open = Whole("ring cut open", b); Check("cut open: no loop, and the last room gets less", Enumerable.Range(1, 4).All(n => Role(open, n) != HBTopo.LOOP) && Strength(open, At(open, b.G, 6000, 2000)) > Strength(open, At(open, b.G, 6000, 6000)) && Strength(open, At(open, b.G, 6000, 6000)) < Strength(h, p4));
        // two loops with a corridor between them: the corridor is on none
        b = new Box(12000, 4000); b.H.Open(b.S, 500, 900, EN, 2032, 0); foreach (int x in new[] { 3000, 6000, 9000 }) { int w = b.Wall(x, 0, x, 4000); b.H.Open(w, 300, 900, D, 2032, 0); if (x != 6000) b.H.Open(w, 2500, 900, D, 2032, 0); } h = Whole("two loops", b);
        int link = Enumerable.Range(0, h.G[HBTopo.G_EDGES]).Single(e => HBTopo.Edge(h.G, e, HBTopo.E_X) == 6000); Check("the door between two loops is on none", (HBTopo.Edge(h.G, link, HBTopo.E_FLAGS) & HBTopo.EF_LOOP) == 0 && Enumerable.Range(1, 4).All(n => Role(h, n) == HBTopo.LOOP));
        // two storeys
        b = new Box().Entry(); int st = b.H.Stair(b.G, 8000, 2000, 90, 1000, 3600, 15), low = b.G; b.G = b.H.Level(2740, 2440, 300); b.Shell(10000, 8000); b.H.Floor(b.G, 7500, 2000, 8500, 5600, true); h = Whole("two storeys", b); int u = At(h, b.G, 2000, 2000), d = At(h, low, 2000, 2000);
        Check($"upstairs lives off the stair ({FlowOf(h, st):P0})", Near(FlowOf(h, st), HBTopo.Value(h.Q, u, HBTopo.N_STAY), 1e-12) && Strength(h, u) < Strength(h, d) && Strength(h, u) > 0.2);
        // a cellar under it: the front door is on the middle level
        var cellar = new Box(); cellar.H.Stair(cellar.G, 8000, 2000, 90, 1000, 3600, 15); int deep = cellar.G; cellar.G = cellar.H.Level(2740, 2440, 300); cellar.Shell(10000, 8000); cellar.H.Floor(cellar.G, 7500, 2000, 8500, 5600, true); cellar.Entry(); h = Whole("cellar", cellar);
        Check("qi goes down into a cellar", h.On[deep].M[HBFlow.SOURCES] == 1 && h.On[deep].M[HBFlow.SEALED] == 0 && Strength(h, At(h, deep, 2000, 2000)) > 0.2 && Enumerable.Range(0, h.G[HBTopo.G_EDGES]).Any(e => HBTopo.Edge(h.G, e, HBTopo.E_KIND) == HBTopo.STAIR && HBTopo.Flow(h.Q, e) < -0.2));
        // no way in, two ways in, a room without a door
        b = new Box(); h = Whole("no front door", b); Check("no front door: nothing moves, no points", h.Q[HBTopo.Q_TOTAL] == 0 && Role(h, 1) == HBTopo.CUT_OFF && h.Score == 0);
        b = new Box(); b.H.OpenAt(b.S, 2000, 915, EN); int side = b.H.OpenAt(b.E, 3000, 800, EN); h = Whole("two front doors", b); Check($"two front doors: the wide one is the main one ({1 - FlowOf(h, side):P0})", h.G[HBTopo.G_MOUTHS] == 2 && FlowOf(h, side) is > 0.1 and < 0.35 && HBTopo.Edge(h.G, h.G[HBTopo.G_MAIN], HBTopo.E_ID) != side);
        b = new Box(); b.H.OpenAt(b.S, 2000, 1000, EN); int far = b.H.OpenAt(b.N, 2000, 900, EN); h = Whole("two front doors in line", b); Check("the second one in line with the first is a way out", h.G[HBTopo.G_MOUTHS] == 1 && FlowOf(h, far) > 0.4);
        b = new Box().Entry(); b.Wall(5000, 4000, 10000, 4000); b.Wall(5000, 4000, 5000, 8000); h = Whole("sealed room", b); int shut = At(h, b.G, 7500, 6000); Check("a room without a door is cut off and takes nothing", Role(h, shut) == HBTopo.CUT_OFF && Strength(h, shut) == 0 && Near(h.Q[HBTopo.Q_KEPT], 1));
        Check("and its cells are grey", h.On[b.G].Cls[HBFlow.CellAt(h.On[b.G].M, 7500, 6000)] == HBFlow.C_SEALED);
        b = Bedroom(); double clear = Strength(HouseRun.Of(b.H.T), 2); b.Put(TABLE, 5900, 4550, 90, 2200, 900); h = Whole("table in the doorway", b); Check("furniture in a doorway holds qi back", Strength(h, 2) < 0.9 * clear);
        b = Bedroom(); int loo = b.Put(TOILET, 9500, 7500, 270); h = Whole("toilet", b); Check($"a toilet takes a little ({FlowOf(h, loo):P1})", FlowOf(h, loo) is > 0.005 and < 0.05);
        // bits and pieces: random plans must stay in balance, and must not be solved wrongly when the net is large
        var rnd = new Random(7); double worst = 0; int most = 0;
        for (int i = 0; i < 60; i++)
        {
            int nx = 2 + rnd.Next(5), ny = 2 + rnd.Next(5); b = new Box(nx * 2500, ny * 2500); if (rnd.Next(10) > 0) b.H.OpenAt(b.S, 800, 900, EN); if (rnd.Next(2) == 0) b.H.OpenAt(b.N, 800, 900, BA); if (rnd.Next(3) == 0) b.H.OpenAt(b.E, 700, 1100, EN);
            for (int x = 1; x < nx; x++) for (int y = 0; y < ny; y++) { int w = b.Wall(x * 2500, y * 2500, x * 2500, y * 2500 + 2500); if (rnd.Next(5) < 3) b.H.Open(w, 800, 800, D, 2032, 0); }
            for (int y = 1; y < ny; y++) for (int x = 0; x < nx; x++) { int w = b.Wall(x * 2500, y * 2500, x * 2500 + 2500, y * 2500); if (rnd.Next(5) < 3) b.H.Open(w, 800, 800, P, 2032, 0); }
            h = HouseRun.Of(b.H.T); worst = Math.Max(worst, Leftover(h)); most = Math.Max(most, h.G[HBTopo.G_NODES]);
            // which rooms can be reached, found the plain way
            var seen = new HashSet<int>(); bool more = true; var edges = Enumerable.Range(0, h.G[HBTopo.G_EDGES]).Select(e => (k: HBTopo.Edge(h.G, e, 0), a: HBTopo.Edge(h.G, e, 2), b: HBTopo.Edge(h.G, e, 3))).ToList(); foreach (var e in edges) if (e.k == HBTopo.MOUTH) seen.Add(e.b);
            while (more) { more = false; foreach (var e in edges) if (e.k == HBTopo.INNER && seen.Contains(e.a) != seen.Contains(e.b)) { seen.Add(e.a); seen.Add(e.b); more = true; } }
            for (int n = 1; n <= h.G[HBTopo.G_NODES]; n++) { if (seen.Contains(n) != (Role(h, n) != HBTopo.CUT_OFF) || seen.Contains(n) != Strength(h, n) > 0 || Strength(h, n) > 1) Check($"random plan {i}, room {n}", false); }
            // a door is on a loop when its two rooms still hang together without it
            for (int k0 = 0; k0 < edges.Count; k0++)
            {
                if (edges[k0].k != HBTopo.INNER || !seen.Contains(edges[k0].a)) continue; var got = new HashSet<int> { edges[k0].a }; more = true;
                while (more) { more = false; for (int j = 0; j < edges.Count; j++) if (j != k0 && edges[j].k == HBTopo.INNER && got.Contains(edges[j].a) != got.Contains(edges[j].b)) { got.Add(edges[j].a); got.Add(edges[j].b); more = true; } }
                if (got.Contains(edges[k0].b) != ((HBTopo.Edge(h.G, k0, HBTopo.E_FLAGS) & HBTopo.EF_LOOP) != 0)) Check($"random plan {i}, door {k0} on a loop", false);
            }
        }
        Check($"60 random plans of up to {most} rooms in balance ({worst:E1})", worst < 1e-11 && most > 25);
        // the ways end outside, a metre beyond the door
        c2 = Corridor(); back = c2.H.Open(c2.N, 1550, 900, BA, 2032, 0); h = HouseRun.Of(c2.H.T); var run = h.On[c2.G]; var path = new int[400]; int edge = Enumerable.Range(0, h.G[HBTopo.G_EDGES]).Single(e => HBTopo.Edge(h.G, e, HBTopo.E_ID) == back), len = HBTopo.Way(h.G, h.Q, run.M, run.Pull, run.Phi, edge, path);
        Check($"the way out starts at the front door and ends outside", len > 20 && path[1] < 500 && path[len * 2 - 1] == 13000);
    }

    // The findings that come out of the net, each once where it must and once where it must not appear.
    static void NetRules()
    {
        void Case(string what, Box b, int rule, bool fires, int level = 0)
        {
            var h = HouseRun.Of(b.H.T); var f = Found(h.On[level == 0 ? b.G : level]); bool ok = f.Any(x => x.rule == rule) == fires; tried[rule] |= fires ? 1 : 2;
            Check($"{what}: {HBAdvice.Name(rule)} {(fires ? "should fire" : "should not fire")}; found {string.Join("; ", f.Select(x => HBAdvice.Name(x.rule)))}; strengths {string.Join(" ", Enumerable.Range(1, h.G[HBTopo.G_NODES]).Select(n => Strength(h, n).ToString("F2")))}", ok);
        }
        int R = HBAdvice.LEAKS_AWAY;
        Box Gap(int width, int kind) => With(new Box(6000, 5000).Entry(1000), b => b.H.OpenAt(b.E, 1500, width, kind));
        Case("a wide hole in the side wall", Gap(2000, P), R, true); Case("a back door in the side wall", Gap(900, BA), R, false);
        Case("a back door ahead has its own rule", With(new Box().Entry(), b => b.H.OpenAt(b.N, 2000, 915, BA)), R, false);
        // a hall from front to back door with rooms on both sides
        Box Hall(int at) => With(new Box(12000, 9000), b => { b.H.OpenAt(b.S, 5550, 915, EN); b.H.OpenAt(b.N, at, 915, BA); int w = b.Wall(5000, 0, 5000, 9000), e = b.Wall(7000, 0, 7000, 9000); b.H.OpenAt(w, 3000, 813, D); b.H.OpenAt(e, 5000, 813, D); });
        R = HBAdvice.PASSED_BY; Case("rooms beside a straight run", Hall(5550), R, true); Case("back door elsewhere", With(Hall(5550), b => b.Put(WARDROBE, 6000, 4500, 90, 1500)), R, false);
        // bedroom that is only reached through the bathroom, and one with a door of its own
        Box Behind(bool own) => With(new Box().Entry(1000), b => { int w = b.Wall(5000, 0, 5000, 8000), v = b.Wall(5000, 3000, 10000, 3000); b.H.OpenAt(w, 1000, 762, D); b.H.OpenAt(v, 8000, 762, D); b.Put(TOILET, 9500, 1000, 180); if (own) b.H.OpenAt(w, 5000, 813, D); });
        R = HBAdvice.BEHIND_BATH; Case("bedroom behind the bathroom", Behind(false), R, true); Case("bedroom with its own door", Behind(true), R, false);
        Box Up(int width, int doorAt) => With(new Box().Entry(1000), b => { if (doorAt > 0) { int w = b.Wall(6500, 0, 6500, 8000); b.H.Open(w, doorAt, width, D, 2032, 0); } b.H.Stair(b.G, 8000, 2000, 90, width, 3600, 15); b.H.OpenAt(b.E, 500, 2000, P); b.G = b.H.Level(2740, 2440, 300); b.Shell(10000, 8000); b.H.Floor(b.G, 7500, 2000, 8500, 5600, true); });
        R = HBAdvice.UPSTAIRS_STARVED; Case("a narrow stair behind a narrow door, beside a hole in the wall", Up(600, 5000), R, true); Case("a wide stair in the open", With(new Box().Entry(1000), b => { b.H.Stair(b.G, 8000, 2000, 90, 1200, 3600, 15); b.G = b.H.Level(2740, 2440, 300); b.Shell(10000, 8000); b.H.Floor(b.G, 7400, 2000, 8600, 5600, true); }), R, false);
        Box Row(int rooms) => With(new Box(3000, rooms * 3000), b => { b.H.OpenAt(b.S, 300, 900, EN); for (int i = 1; i < rooms; i++) b.H.OpenAt(b.Wall(0, i * 3000, 3000, i * 3000), i % 2 == 0 ? 300 : 1800, 650, D); });
        R = HBAdvice.ROOM_STALE; Case("the last of six rooms one behind the other", Row(6), R, true); Case("the last of two", Row(2), R, false);
        R = HBAdvice.NO_WAY_IN; Case("a room without a door", With(new Box().Entry(), b => { b.Wall(5000, 4000, 10000, 4000); b.Wall(5000, 4000, 5000, 8000); }), R, true); Case("all rooms have doors", Bedroom(), R, false);
    }

    static void Edges()
    {
        var h = new HouseMaker(HBGrid.SQUARE, 50); int g = h.Level(0, 2440, 300); var r = Run(h.T, g); Check("empty plot", r.M[HBFlow.NX] == 0 && HBAdvice.Count(r.Job) == 0 && r.M[HBFlow.SETTLED_YET] == 1);
        h.Floor(g, 0, 0, 5000, 5000); r = Run(h.T, g); Check("bare slab", r.M[HBFlow.SOURCES] == 0 && HBAdvice.Count(r.Job) == 0);
        var b = new Box(); b.Put(BED, 5000, 4000, 0); r = Run(b.H.T, b.G); Check("no front door: rooms stay grey, bed rules still run", r.M[HBFlow.SOURCES] == 0 && r.M[HBFlow.SEALED] > 1000 && Found(r).Any(x => x.rule == HBAdvice.BED_NO_WALL) && Found(r).All(x => x.rule != HBAdvice.BED_NO_SIGHT));
        b = new Box().Entry(); b.H.OpenAt(b.E, 3000, 915, EN); r = Run(b.H.T, b.G); Check("two front doors", r.M[HBFlow.SOURCES] == 2 && Found(r).All(x => x.rule != HBAdvice.THROUGH_DOOR));
        b = new Box().Entry(); b.H.OpenAt(b.N, 2000, 915, EN); r = Run(b.H.T, b.G); Check("two front doors in line", Found(r).Any(x => x.rule == HBAdvice.THROUGH_DOOR));
        b = new Box().Entry(); b.H.Floor(b.G, 500, -2000, 4500, 0); r = Run(b.H.T, b.G); Check("a porch is outside", r.M[HBFlow.SOURCES] == 1 && r.M[HBFlow.SEALED] == 0 && r.Cls[HBFlow.CellAt(r.M, 2400, -1000)] == HBFlow.C_OUT && r.Cls[HBFlow.CellAt(r.M, 2400, 1500)] >= HBFlow.C_CALM);
        h = new HouseMaker(HBGrid.SQUARE, 50); g = h.Level(0, 2440, 300); h.Floor(g, 0, 0, 5000, 5000); h.Open(h.Wall(g, 0, 0, 5000, 0, true), 2000, 915, EN); r = Run(h.T, g); Check("one wall up, more to come", r.M[HBFlow.SOURCES] == 1 && r.M[HBFlow.REACHED] > 300);
        b = new Box().Entry(); b.H.Stair(b.G, 8000, 2000, 90, 1000, 3600, 15); int low = b.G; b.G = b.H.Level(2740, 2440, 300); b.Shell(10000, 8000); b.H.Floor(b.G, 7500, 2000, 8500, 5600, true); r = Run(b.H.T, b.G); Check("upstairs qi comes up the stair", r.M[HBFlow.SOURCES] == 1 && r.M[HBFlow.REACHED] > 1000);
        var hex = HouseMaker.Hexagon(); r = Run(hex.T, Levels(hex.T).First()); Check("hexagon runs", r.M[HBFlow.REACHED] > 500); Draw(hex.T, r, Path.Combine(pics, "hexagon.png"));
    }

    // Layouts the sources describe as good or bad; see docs/FLOW.md.
    static void Textbook()
    {
        void Book(string name, Box b, int[] must, params int[] mayNot)
        {
            var r = Run(b.H.T, b.G); var f = Found(r); Draw(b.H.T, r, Path.Combine(pics, "book-" + name + ".png"));
            Console.WriteLine($"  {name}: {(f.Count == 0 ? "nothing against the rules" : string.Join("; ", f.Select(x => HBAdvice.Name(x.rule) + " (" + HBAdvice.Severity(x.sev) + ")")))}");
            if (must == null) Check(name + " is good: nothing serious or worth fixing", f.All(x => x.sev < 2)); else foreach (int k in must) Check($"{name} shows {HBAdvice.Name(k)}", f.Any(x => x.rule == k));
        }
        // bad: a row of rooms one behind the other, all doors in line
        var s = new Box(4500, 16000); s.H.OpenAt(s.S, 2800, 915, EN); s.H.OpenAt(s.N, 2800, 915, BA); foreach (int y in new[] { 4500, 8500, 12500 }) s.H.OpenAt(s.Wall(0, y, 4500, y), 2850, 813, D);
        s.Put(SOFA, 600, 2200, 0); s.Put(BED, 1100, 6500, 0); s.Put(BED, 1100, 10500, 0); s.Put(STOVE, 450, 14200, 0); s.Put(SINK, 400, 13000, 0); Book("bad-row-house", s, new[] { HBAdvice.THROUGH_DOOR, HBAdvice.THREE_DOORS });
        // bad: the hall with the stair at the door, bathroom in the middle of the house behind it
        s = new Box(11000, 9000); s.H.OpenAt(s.S, 5050, 915, EN); s.Wall(4300, 0, 4300, 9000); int e = s.Wall(6700, 0, 6700, 9000); s.H.OpenAt(e, 1000, 900, D); s.H.OpenAt(e, 7800, 813, D); s.H.Stair(s.G, 5500, 2600, 90, 1000, 3600, 15);
        int bw = s.Wall(6700, 3500, 8700, 3500); s.Wall(8700, 3500, 8700, 5600); s.Wall(6700, 5600, 8700, 5600); s.H.OpenAt(bw, 7300, 762, D); s.Put(TOILET, 7100, 5000, 0); Book("bad-stair-hall", s, new[] { HBAdvice.STAIR_FACES, HBAdvice.CENTRE_TAKEN });
        // bad: a flat where the door looks at stove, bathroom and balcony at once
        s = new Box(9000, 9000); s.Entry(4000); s.H.Open(s.N, 3700, 1800, W, 2050, 50); s.Put(STOVE, 5600, 8550, 270); s.Put(SINK, 6400, 8600, 270); int c = s.Wall(0, 5000, 3500, 5000); s.Wall(3500, 5000, 3500, 9000); s.H.OpenAt(c, 1000, 813, D); s.Put(BED, 1420, 7850, 270);
        Book("bad-flat", s, new[] { HBAdvice.THROUGH_WINDOW, HBAdvice.STOVE_SEEN, HBAdvice.STOVE_WATER, HBAdvice.BED_IN_LINE });
        // good: the gate off the axis and a screen wall behind it, as in a courtyard house
        s = new Box(12000, 12000); s.H.OpenAt(s.S, 10000, 1000, EN); s.H.OpenAt(s.Wall(0, 2600, 12000, 2600), 5400, 1200, P);
        s.H.OpenAt(s.Wall(0, 8500, 12000, 8500), 3000, 1000, P); s.H.OpenAt(s.N, 8000, 1500, W); s.Put(SOFA, 6500, 11400, 270); Book("good-screen-wall", s, null);
        // good: a small foyer that turns aside, furniture in the commanding position
        s = new Box(12000, 9000); s.H.OpenAt(s.S, 5500, 915, EN); s.Wall(4600, 0, 4600, 1000); s.Wall(4600, 3000, 7400, 3000); int side = s.Wall(7400, 0, 7400, 3000); s.H.OpenAt(side, 1500, 813, D);
        int north = s.Wall(7000, 5000, 12000, 5000); s.Wall(7000, 5000, 7000, 9000); s.H.OpenAt(north, 7300, 813, D); s.Put(BED, 10300, 7850, 270); s.Put(SOFA, 550, 6500, 0); s.H.OpenAt(s.We, 2000, 1500, W); s.H.OpenAt(s.E, 6000, 1500, W); s.Put(DESK, 11000, 1500, 180); Book("good-foyer", s, null);
        // good: stair along the outside wall, out of sight of the door
        s = new Box(11000, 9000); s.H.OpenAt(s.S, 1500, 915, EN); int k1 = s.Wall(6000, 0, 6000, 9000); s.H.OpenAt(k1, 6500, 1500, P); s.H.Stair(s.G, 10400, 1500, 90, 1000, 3600, 15); s.Put(STOVE, 8500, 450, 90); s.Put(SINK, 6500, 2500, 0); s.Put(SOFA, 3500, 8400, 270); s.H.OpenAt(s.We, 4000, 1500, W); Book("good-stair-aside", s, null);
    }
}

/// The whole house: every level's picture and rules, the net of rooms over all of them, and what follows from it.
public class HouseRun
{
    public int[] G = HBTopo.NewGraph(); public double[] Q = HBTopo.NewValues(); public Dictionary<int, FlowRun> On = new(); public int[] Bad = new int[4];
    public int Score => HBTopo.Score(Q, Bad[3], Bad[2], Bad[1]);
    public static HouseRun Of(int[] t)
    {
        var h = new HouseRun(); var tmp = HBAdvice.NewTmp(); HBTopo.Begin(t, h.G);
        for (int i = 0; i < HBTopo.Levels(h.G); i++) { var r = FlowRun.Settle(t, HBTopo.LevelId(h.G, i)); r.Advise(t); h.On[HBTopo.LevelId(h.G, i)] = r; while (!HBTopo.Gather(t, r.M, r.F, r.Pull, r.Fix, r.Job, tmp, h.G, h.Q)) { } }
        while (!HBTopo.Step(h.G, h.Q, 500)) { }
        foreach (var r in h.On.Values)
        {
            HBAdvice.Net(h.G, h.Q, r.Job, r.Found); h.G[HBTopo.G_PAINT] = 0; while (!HBTopo.Paint(h.G, h.Q, r.M, r.Cls, r.Right, r.Up, r.Pull, r.Phi, r.Speed, 500)) { }
            for (int k = 0; k < HBAdvice.Count(r.Job); k++) h.Bad[r.Found[k * HBAdvice.FSTRIDE + HBAdvice.F_SEV]]++;
        }
        return h;
    }
}
