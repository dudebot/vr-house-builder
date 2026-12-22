using System.Text;
using HouseBuilder;

const string Usage = @"hb sample two-storey|hexagon OUT.json    write a sample layout
hb info LAYOUT.json                     counts, floor area, bytes for sync and saving, advice
hb flow LAYOUT.json [level]             settle the feng shui flow and draw it as text
hb export LAYOUT.json DIR              plan (PDF, DXF), panel book, BTLx, cut list, boards to buy
hb pack LAYOUT.json OUT.bin             the bytes that are synced and saved in the world
hb code LAYOUT.json OUT.txt             the same as text, to paste into the world
hb unpack IN.bin|CODE.txt|output_log.txt OUT.json   back to JSON, also from a VRChat log or pasted code";

if (args.Length < 2) { Console.WriteLine(Usage); return 2; }
try
{
    switch (args[0])
    {
        case "sample": return SampleCmd(args[1], args[2]);
        case "info": return Info(args[1]);
        case "flow": return Flow(args[1], args.Length > 2 ? int.Parse(args[2]) : 0);
        case "pack": { var t = LayoutJson.Read(File.ReadAllText(args[1]), out _); File.WriteAllBytes(args[2], HBPack.Pack(t)); return 0; }
        case "export": { var t = LayoutJson.Read(File.ReadAllText(args[1]), out var nm); new Export(t, nm).All(args[2]); return 0; }
        case "leaks": return Leaks(int.Parse(args[1]));
        case "digest": return Digest.Run(args[1]);
        case "code": { var t = LayoutJson.Read(File.ReadAllText(args[1]), out _); var b = HBPack.Pack(t); File.WriteAllText(args[2], HBPack.ToText(b, 0, b.Length) + "\n"); return 0; }
        case "unpack": return Unpack(args[1], args[2]);
        default: Console.WriteLine(Usage); return 2;
    }
}
catch (Exception e) when (e is FormatException or IOException or KeyNotFoundException or System.Text.Json.JsonException) { Console.Error.WriteLine("error: " + e.Message); return 1; }

static int SampleCmd(string which, string path)
{
    var h = which switch { "hexagon" => HouseMaker.Hexagon(), "joints" => HouseMaker.Joints(), "two-storey" => HouseMaker.TwoStorey(), _ => throw new FormatException("no sample called " + which) };
    File.WriteAllText(path, LayoutJson.Write(h.T, which switch { "hexagon" => "Hexagon cabin", "joints" => "Awkward joints", _ => "Two-storey sample" }));
    Console.WriteLine($"{path}: {HBStore.Count(h.T)} records from {h.EditCount} edits, average edit {(double)h.EditBytes / h.EditCount:F1} bytes, largest {h.BiggestEdit}");
    return 0;
}

static int Info(string path)
{
    var t = LayoutJson.Read(File.ReadAllText(path), out var name);
    Console.WriteLine($"{name}: {HBStore.Count(t)} records");
    double area = 0;
    for (int k = 1; k < HBSchema.KINDS; k++)
    {
        int n = 0;
        for (int i = 0; i < HBStore.Count(t); i++)
        {
            int o = HBStore.At(i);
            if (t[o + HBSchema.KIND] != k) continue;
            n++;
            if (k == HBSchema.K_FLOOR) area += (t[o + HBSchema.FL_TYPE] == 0 ? 1 : -1) * (t[o + HBSchema.X1] - t[o + HBSchema.X0] + (t[o + HBSchema.FL_SKEW1] - t[o + HBSchema.FL_SKEW0]) * 0.5) * (t[o + HBSchema.Y1] - t[o + HBSchema.Y0]) / 1e6;
        }
        Console.WriteLine($"  {HBSchema.KindName(k),-11}{n}");
    }
    Console.WriteLine($"  floor area {area:F1} m2");
    var b = HBPack.Pack(t);
    int raw = 4 * HBStore.Count(t) * HBSchema.STRIDE;
    Console.WriteLine($"  packed {b.Length} bytes ({(double)b.Length / Math.Max(1, HBStore.Count(t)):F1} a record; as plain int[] {raw})");
    using (var ms = new MemoryStream()) { using (var z = new System.IO.Compression.DeflateStream(ms, System.IO.Compression.CompressionLevel.Optimal, true)) z.Write(b); Console.WriteLine($"  deflated {ms.Length} bytes"); }
    Console.WriteLine($"  share of the 280496 byte manual sync limit {100.0 * b.Length / 280496:F1} %, of the 100 KB save limit {100.0 * b.Length / 100000:F1} %, time on an 11 KB/s link {b.Length / 11000.0:F2} s");
    Console.WriteLine($"  as text to copy {HBPack.ToText(b, 0, b.Length).Length} characters");
    var list = new int[400]; int a = HBRules.Audit(t, list);
    Console.WriteLine($"  advice: {(a == 0 ? "none" : "")}");
    for (int i = 0; i < a; i++) Console.WriteLine($"    {(list[i * 2 + 1] > 0 ? "#" + list[i * 2 + 1] + ": " : "")}{HBRules.AdviceText(list[i * 2])}");
    return 0;
}

// The world writes "HOUSE i/n code" lines; the newest complete set wins. A bare code works too.
static int Unpack(string path, string to)
{
    var raw = File.ReadAllBytes(path);
    byte[] best = HBPack.Check(raw) == HBPack.OK ? raw : null;
    if (best == null)
    {
        string text = Encoding.UTF8.GetString(raw);
        var parts = new Dictionary<int, string>(); int want = 0;
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(text, @"HOUSE (\d+)/(\d+) ([A-Za-z0-9_-]+)"))
        {
            int i = int.Parse(m.Groups[1].Value), n = int.Parse(m.Groups[2].Value);
            if (i == 1) { parts.Clear(); want = n; }
            if (n != want) continue;
            parts[i] = m.Groups[3].Value;
            if (parts.Count != want) continue;
            var b = HBPack.FromText(string.Concat(Enumerable.Range(1, want).Select(k => parts.GetValueOrDefault(k, ""))));
            if (HBPack.Check(b) == HBPack.OK) best = b; else Console.Error.WriteLine("skipping a damaged copy in the log");
        }
        if (best == null && want == 0) { var b = HBPack.FromText(text.Trim()); if (HBPack.Check(b) == HBPack.OK) best = b; }
        if (best == null) throw new FormatException(want > 0 ? $"the log has only {parts.Count} of {want} parts of a house" : "no house found in " + path);
    }
    var t = HBStore.Create(LayoutJson.Capacity, 0, 100);
    int code = HBPack.Unpack(best, t);
    if (code != HBPack.OK) throw new FormatException("house data is damaged, code " + code);
    File.WriteAllText(to, LayoutJson.Write(t, Path.GetFileNameWithoutExtension(to)));
    Console.WriteLine($"{to}: {HBStore.Count(t)} records, revision {t[HBSchema.REVISION]}");
    return 0;
}

// A straight wall right across a room, at many angles: nothing may get to the other side.
static int Leaks(int tries)
{
    var r = new Random(5); int leaks = 0, cells = 0;
    for (int k = 0; k < tries; k++)
    {
        var h = new HouseMaker(HBGrid.SQUARE, 50); int g = h.Level(0, 2440, 300); h.Floor(g, 0, 0, 5000, 5000);
        int south = h.Wall(g, 0, 0, 5000, 0, true); h.Wall(g, 5000, 0, 5000, 5000, true); h.Wall(g, 5000, 5000, 0, 5000, true); h.Wall(g, 0, 5000, 0, 0, true); h.Open(south, 2000, 915, HBSchema.OP_ENTRY);
        int a = k == 0 ? 0 : 1000 + r.Next(80) * 50, b = k == 0 ? 5000 : 1000 + r.Next(80) * 50; if (k == 0) a = 0; // the first is the exact diagonal
        h.Wall(g, 0, a, 5000, b); if (a < 200 && k > 0) continue;
        var f = FlowRun.Settle(h.T, g);
        for (int c = 0; c < f.M[HBFlow.LIVE]; c++) { int i = f.List[c]; double x = HBFlow.CentreX(f.M, i), y = HBFlow.CentreY(f.M, i), wall = a + (b - a) * x / 5000; cells++; if (y > wall + 20 && !(k == 0 && f.M[HBFlow.REACHED] < 1)) { leaks++; break; } }
    }
    Console.WriteLine($"{(leaks == 0 ? "ok   " : "WRONG")} {tries} walls across a room at different angles, {leaks} let the flow through ({cells} cells looked at)");
    return leaks == 0 ? 0 : 1;
}

static int Flow(string path, int level)
{
    var t = LayoutJson.Read(File.ReadAllText(path), out _);
    for (int i = 0; i < HBStore.Count(t); i++)
    {
        int o = HBStore.At(i);
        if (t[o + HBSchema.KIND] != HBSchema.K_LEVEL || (level != 0 && t[o] != level)) continue;
        var r = FlowRun.Settle(t, t[o]);
        Console.WriteLine($"level {t[o]}: {r.M[HBFlow.NX]} x {r.M[HBFlow.NY]} cells of {r.M[HBFlow.SIZE]} mm, sources {r.M[HBFlow.SOURCES]}, ways out {r.M[HBFlow.SINKS]}, settled in {r.M[HBFlow.SWEEPS]} sweeps");
        Console.WriteLine($"  reached {r.M[HBFlow.REACHED]} cells, sealed {r.M[HBFlow.SEALED]}, dead {r.M[HBFlow.DEAD]}, rushing {r.M[HBFlow.RUSH]}");
        double inflow = 0, outflow = 0;
        for (int c = 0; c < r.M[HBFlow.LIVE]; c++) { int e = r.List[c]; double q = r.Pull[e] * r.Phi[e] - r.Fix[e]; if (q < 0) inflow -= q; else outflow += q; }
        Console.WriteLine($"  in {inflow:F4}, out {outflow:F4} (imbalance {100 * Math.Abs(inflow - outflow) / Math.Max(inflow, 1e-12):F2} %)");
        for (int y = r.M[HBFlow.NY] - 1; y >= 0; y--) { var s = new StringBuilder("  "); for (int x = 0; x < r.M[HBFlow.NX]; x++) s.Append(" x.-+#"[r.Cls[y * r.M[HBFlow.NX] + x]]); Console.WriteLine(s); }
        var lines = new int[60]; int n = HBAdvice.RushLines(t, t[o], lines);
        for (int k = 0; k < n; k++) Console.WriteLine($"  straight run from entry #{lines[k * 6]} to #{lines[k * 6 + 1]}");
        for (int j = 0; j < HBStore.Count(t); j++)
        {
            int f = HBStore.At(j);
            if (t[f + HBSchema.KIND] != HBSchema.K_FURNITURE || t[f + HBSchema.LEVEL] != t[o] || !HBAdvice.Judged(t[f + HBSchema.U_TYPE])) continue;
            int c = HBAdvice.Commanding(t, f);
            Console.WriteLine($"  {HBSchema.EnumNames(HBSchema.K_FURNITURE, HBSchema.U_TYPE).Split(',')[t[f + HBSchema.U_TYPE]]} #{t[f]}: " + string.Join(", ", new[] { 1, 2, 4, 8 }.Select(q => HBAdvice.CommandText(q, (c & q) != 0))));
        }
    }
    return 0;
}

public class FlowRun
{
    public int[] M = HBFlow.NewMeta(), Cls = new int[HBFlow.MAX_CELLS], List = new int[HBFlow.MAX_CELLS];
    public double[] F = new double[HBFlow.FMETA], Right = new double[HBFlow.MAX_CELLS], Up = new double[HBFlow.MAX_CELLS], Fix = new double[HBFlow.MAX_CELLS], Pull = new double[HBFlow.MAX_CELLS], Phi = new double[HBFlow.MAX_CELLS], Speed = new double[HBFlow.MAX_CELLS];
    public int Step(int[] t, int budget) => HBFlow.Step(t, M, F, Cls, Right, Up, Fix, Pull, Phi, Speed, List, budget);
    public void Again(int[] t, int level, int budget = 1000) { HBFlow.Begin(t, level, M, Phi); while (Step(t, budget) != HBFlow.DONE) { } }
    public static FlowRun Settle(int[] t, int level) { var r = new FlowRun(); r.Again(t, level); return r; }
}
