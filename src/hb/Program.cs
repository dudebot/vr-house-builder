using System.Text;
using HouseBuilder;

const string Usage = @"hb sample two-storey|hexagon|bad-luck OUT.json   write a sample layout
hb info LAYOUT.json                     counts, floor area, bytes for sync and saving, advice
hb feng LAYOUT.json [level] [DIR]       feng shui: what each rule finds; with DIR also a picture of every level
hb topo LAYOUT.json                     the rooms as a net: what streams where, what stays, what leaves, the score
hb fengtest DIR                         the rules against small plans whose answer is known, with pictures
hb draft LAYOUT.json [summer] [out=-5] [wind=4] ...   air, warmth and draughts: rooms, openings, advice
hb drafttest                            the same model on cases whose answer is known, and on random houses
hb looks all                            every look and size of every piece, door and window: drawn, in place, no two alike
hb services LAYOUT.json|cabin [OUT.json] press plumbing and wiring once each, check and count the result
hb export LAYOUT.json DIR              plan (PDF, DXF), panel book, BTLx, cut list, boards to buy
hb pack LAYOUT.json OUT.bin             the bytes that are synced and saved in the world; OUT.txt the same as text, for Data/two-storey.txt
hb code LAYOUT.json OUT.txt [exact]     the code to paste into the world; exact also writes every drawn line of wiring and pipes
hb codetest N                           N random houses written as a code and read back, and damaged codes refused
hb unpack IN.bin|CODE.txt|output_log.txt OUT.json   back to JSON, also from a VRChat log or pasted code";

if (args.Length < 2 && !(args.Length == 1 && args[0] == "drafttest")) { Console.WriteLine(Usage); return 2; }
try
{
    switch (args[0])
    {
        case "sample": return SampleCmd(args[1], args[2]);
        case "info": return Info(args[1]);
        case "flow": case "feng": return FengShui.Print(args[1], args.Length > 2 && int.TryParse(args[2], out int lv) ? lv : 0, args.Length > 2 && !int.TryParse(args[^1], out _) ? args[^1] : null);
        case "topo": return FengShui.Topo(args[1]);
        case "fengtest": return FengShui.Test(args[1]);
        case "draft": return Draft.Print(args[1], args[2..]);
        case "drafttest": return Draft.Test();
        case "pack": { var t = LayoutJson.Read(File.ReadAllText(args[1]), out _); var b = HBPack.Pack(t); if (args[2].EndsWith(".txt")) File.WriteAllText(args[2], HBPack.ToText(b, 0, b.Length) + "\n"); else File.WriteAllBytes(args[2], b); return 0; }
        case "export": { var t = LayoutJson.Read(File.ReadAllText(args[1]), out var nm); new Export(t, nm).All(args[2]); return 0; }
        case "looks": return Looks.Run();
        case "services": if (args[1] == "house") { File.WriteAllText(args[3], LayoutJson.Write(Services.House(int.Parse(args[2]), true), "random " + args[2])); return 0; } return args[1] == "random" ? Services.Random(int.Parse(args[2]), args.Length > 3 ? int.Parse(args[3]) : -1, args.Length > 4 ? args[4] : null) : Services.File(args[1], args.Length > 2 ? args[2] : null);
        case "wirebench": return WiringBench.Run(args[1], args[2], int.Parse(args[3]));
        case "leaks": return Leaks(int.Parse(args[1]));
        case "digest": return Digest.Run(args[1]);
        case "code": { var t = LayoutJson.Read(File.ReadAllText(args[1]), out _); File.WriteAllText(args[2], HBCode.Write(t, args.Length > 3 && args[3] == "exact" ? 1 : 0) + "\n"); return 0; }
        case "codetest": return CodeTest.Random(int.Parse(args[1]));
        case "unpack": return Unpack(args[1], args[2]);
        default: Console.WriteLine(Usage); return 2;
    }
}
catch (Exception e) when (e is FormatException or IOException or KeyNotFoundException or System.Text.Json.JsonException) { Console.Error.WriteLine("error: " + e.Message); return 1; }

static int SampleCmd(string which, string path)
{
    var h = which switch { "hexagon" => HouseMaker.Hexagon(), "joints" => HouseMaker.Joints(), "bad-luck" => HouseMaker.BadLuck(), "two-storey" => HouseMaker.TwoStorey(), _ => throw new FormatException("no sample called " + which) };
    File.WriteAllText(path, LayoutJson.Write(h.T, which switch { "hexagon" => "Hexagon cabin", "joints" => "Awkward joints", "bad-luck" => "Bad luck house", _ => "Example house" }));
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
    Console.WriteLine($"  house code {HBCode.Write(t, 0).Length} characters, with every drawn line {HBCode.Write(t, 1).Length}");
    var list = new int[400]; int a = HBRules.Audit(t, list);
    Console.WriteLine($"  advice: {(a == 0 ? "none" : "")}");
    for (int i = 0; i < a; i++) Console.WriteLine($"    {(list[i * 2 + 1] > 0 ? "#" + list[i * 2 + 1] + ": " : "")}{HBRules.AdviceText(list[i * 2])}");
    return 0;
}

// The world writes "HOUSE i/n code" lines; the newest complete set wins. A bare code works too, and so do the bytes of a save.
static int Unpack(string path, string to)
{
    var raw = File.ReadAllBytes(path); var t = HBStore.Create(LayoutJson.Capacity, 0, 100);
    if (HBPack.Check(raw) == HBPack.OK) { int code = HBPack.Unpack(raw, t); if (code != HBPack.OK) throw new FormatException("house data is damaged, code " + code); }
    else
    {
        string text = Encoding.UTF8.GetString(raw);
        var parts = new Dictionary<int, string>(); int want = 0; bool found = false;
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(text, @"HOUSE (\d+)/(\d+) ([A-Za-z0-9._-]+)"))
        {
            int i = int.Parse(m.Groups[1].Value), n = int.Parse(m.Groups[2].Value);
            if (i == 1) { parts.Clear(); want = n; }
            if (n != want) continue;
            parts[i] = m.Groups[3].Value;
            if (parts.Count != want) continue;
            if (HBCode.Read(string.Concat(Enumerable.Range(1, want).Select(k => parts.GetValueOrDefault(k, ""))), t) == HBPack.OK) found = true; else Console.Error.WriteLine("skipping a damaged copy in the log");
        }
        if (!found && want > 0) throw new FormatException($"the log has only {parts.Count} of {want} parts of a house");
        if (!found && HBCode.Read(text, t) is var said && said != HBPack.OK) throw new FormatException(said == HBPack.TRUNCATED && text.Contains(HBCode.PREFIX) ? "the code is not complete" : "no house found in " + path);
    }
    if (!HBRules.CheckAll(t)) throw new FormatException("the house breaks the rules");
    File.WriteAllText(to, LayoutJson.Write(t, Path.GetFileNameWithoutExtension(to)));
    Console.WriteLine($"{to}: {HBStore.Count(t)} records{(HBCode.Missing(t) == 0 ? "" : "; pipes or wiring are asked for but not drawn, hb services draws them")}");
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

public class FlowRun
{
    public int[] M = HBFlow.NewMeta(), Cls = new int[HBFlow.MAX_CELLS], List = new int[HBFlow.MAX_CELLS];
    public double[] F = new double[HBFlow.FMETA], Right = new double[HBFlow.MAX_CELLS], Up = new double[HBFlow.MAX_CELLS], Fix = new double[HBFlow.MAX_CELLS], Pull = new double[HBFlow.MAX_CELLS], Phi = new double[HBFlow.MAX_CELLS], Speed = new double[HBFlow.MAX_CELLS];
    public int Step(int[] t, int budget) => HBFlow.Step(t, M, F, Cls, Right, Up, Fix, Pull, Phi, Speed, List, budget);
    public void Again(int[] t, int level, int budget = 1000) { HBFlow.Begin(t, level, M, Phi); while (Step(t, budget) != HBFlow.DONE) { } }
    public static FlowRun Settle(int[] t, int level) { var r = new FlowRun(); r.Again(t, level); return r; }
    // the rules, on the finished picture
    public int[] Job = HBAdvice.NewJob(), Found = HBAdvice.NewFound(); readonly double[] tmp = HBAdvice.NewTmp();
    public void Advise(int[] t) { HBAdvice.Begin(M[HBFlow.LEVEL], Job); while (!HBAdvice.Step(t, M, F, Pull, Job, tmp, Found)) { } HBAdvice.PaintRuns(Job, Found, M, Cls, Right, Up, Speed); }
}
