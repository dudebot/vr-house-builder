using System.Diagnostics;
using System.Globalization;
using HouseBuilder;

/// `hb draft` prints air, warmth and advice for a layout; `hb drafttest` tries the model on cases whose answer is known.
public class DraftRun
{
    public readonly int[] S = HBDraft.NewSettings(), M = HBDraft.NewInts(), C = HBDraft.NewCells(), Found = HBDraftAir.NewFound();
    public readonly double[] D = HBDraft.NewDoubles(), F = HBDraftAir.NewDoubles();

    public DraftRun Run(int[] t, int budget = 1000000) { HBDraft.Begin(t, S, M, D); while (HBDraft.Step(t, S, M, D, C, F, Found, budget) != HBDraft.DONE) { } return this; }

    public int Zones => M[HBDraft.M_ZONES];
    public int Links => M[HBDraft.M_LINKS];
    public double Z(int z, int f) => D[HBDraft.ZD + z * HBDraft.ZD_ROW + f];
    public int ZI(int z, int f) => M[HBDraft.ZI + z * HBDraft.ZI_ROW + f];
    public double L(int k, int f) => D[HBDraft.LD + k * HBDraft.LD_ROW + f];
    public int LI(int k, int f) => M[HBDraft.LI + k * HBDraft.LI_ROW + f];
    public int LinkOf(int id) => Enumerable.Range(0, Links).First(k => LI(k, HBDraft.LI_KIND) <= 4 && LI(k, HBDraft.LI_ID) == id);
    public int At(int[] t, int level, double x, double y) => HBDraft.ZoneAt(M, C, HBDraft.LevelIndex(M, level), x, y);
    public string Name(int z) => z == 0 ? "outdoors" : $"{HBDraft.UseName(ZI(z, HBDraft.ZI_USE))} {z}";
    public IEnumerable<(int Rule, int Sev, int Id, int Other, int Zone, double Value, double Value2)> Advice => Enumerable.Range(0, M[HBDraft.M_FOUND]).Select(i => i * HBDraftAir.FSTRIDE).Select(o => (Found[o], Found[o + 1], Found[o + 2], Found[o + 3], Found[o + 4], Found[o + 5] / 10.0, Found[o + 6] / 10.0));
    /// Largest difference in any room between the air that comes in and goes out, m3/h, added up again from what is reported.
    public double WorstLeft => Zones < 2 ? 0 : Enumerable.Range(1, Zones - 1).Max(z => Math.Abs(Enumerable.Range(0, Zones).Sum(j => HBDraft.Between(D, j, z) - HBDraft.Between(D, z, j))));
    /// What the energy sum of the whole house is off by, W.
    public double EnergyLeft => D[HBDraft.H_HEATING] - D[HBDraft.H_COOLING] + D[HBDraft.H_SUN] + D[HBDraft.H_GAINS] - D[HBDraft.H_FABRIC] - D[HBDraft.H_VENT];
}

public static class Draft
{
    static readonly (string Name, int Field, double Scale)[] Words =
    {
        ("out", HBDraft.S_OUT, 10), ("in", HBDraft.S_IN, 10), ("cool", HBDraft.S_COOL, 10), ("wind", HBDraft.S_WIND, 10), ("from", HBDraft.S_FROM, 1), ("shelter", HBDraft.S_SHELTER, 1), ("month", HBDraft.S_MONTH, 1), ("hour", HBDraft.S_HOUR, 1),
        ("sun", HBDraft.S_SUN, 1), ("lat", HBDraft.S_LAT, 1), ("windows", HBDraft.S_WINDOWS, 1), ("doors", HBDraft.S_DOORS, 1), ("insulation", HBDraft.S_INSUL, 1), ("tight", HBDraft.S_TIGHT, 1), ("hvac", HBDraft.S_HVAC, 1), ("fans", HBDraft.S_FANS, 1),
        ("fire", HBDraft.S_FIRE, 1), ("gains", HBDraft.S_GAINS, 1), ("ground", HBDraft.S_GROUND, 10), ("design", HBDraft.S_DESIGN, 10),
    };

    static string N(double v, string f = "F1") => v.ToString(f, CultureInfo.InvariantCulture);

    public static int Print(string path, string[] args)
    {
        var t = LayoutJson.Read(File.ReadAllText(path), out var name); var r = new DraftRun(); bool all = false;
        foreach (var a in args)
        {
            if (a == "summer") { HBDraft.SummerNight(r.S); continue; }
            if (a == "all") { all = true; continue; }
            var p = a.Split('='); if (p.Length != 2) throw new FormatException($"not a setting: {a}");
            if (p[0] == "id") { if (r.S[HBDraft.S_LISTED] < HBDraft.MAX_LISTED) r.S[HBDraft.S_LIST + r.S[HBDraft.S_LISTED]++] = int.Parse(p[1]); continue; }
            var w = Words.FirstOrDefault(x => x.Name == p[0]); if (w.Name == null) throw new FormatException($"no setting called {p[0]}; there are: summer, all, id, {string.Join(", ", Words.Select(x => x.Name))}");
            r.S[w.Field] = (int)Math.Round(double.Parse(p[1], CultureInfo.InvariantCulture) * w.Scale);
        }
        var clock = Stopwatch.StartNew(); r.Run(t); var ms = clock.Elapsed.TotalMilliseconds;
        if (HBDraft.Text(r.M[HBDraft.M_CODE]) != "") Console.WriteLine(HBDraft.Text(r.M[HBDraft.M_CODE]));
        double H(int f) => r.D[f];
        Console.WriteLine($"{name}: outdoors {N(r.S[0] / 10.0)} C, wind {N(r.S[3] / 10.0)} m/s from {r.S[4]} degrees; a sketch-level estimate, see docs/DRAFTS.md");
        Console.WriteLine($"  {N(H(HBDraft.H_AREA), "F0")} m2, {N(H(HBDraft.H_VOLUME), "F0")} m3, fresh air {N(H(HBDraft.H_ACH), "F2")} changes an hour, tightness {N(H(HBDraft.H_ACH50))} at 50 Pa, windows open {N(H(HBDraft.H_AIRING), "F0")}");
        Console.WriteLine($"  loses {N(H(HBDraft.H_FABRIC), "F0")} W through walls, {N(H(HBDraft.H_VENT), "F0")} W with air; sun {N(H(HBDraft.H_SUN), "F0")} W, people {N(H(HBDraft.H_GAINS), "F0")} W; heating {N(H(HBDraft.H_HEATING), "F0")} W, coldest day {N(H(HBDraft.H_DESIGN), "F0")} W");
        Console.WriteLine($"  {"room",-20}{"m2",6}{"C",7}{"changes/h",11}{"fresh m3/h",12}{"loss W",9}{"heat W",9}{"night ppm",11}{"aired/h",9}{"draughty %",12}");
        for (int z = 1; z < r.Zones; z++) Console.WriteLine($"  {r.Name(z),-20}{N(r.Z(z, HBDraft.Z_AREA)),6}{N(r.Z(z, HBDraft.Z_T)),7}{N(r.Z(z, HBDraft.Z_ACH), "F2"),11}{N(r.Z(z, HBDraft.Z_FRESH)),12}{N(r.Z(z, HBDraft.Z_FABRIC) + r.Z(z, HBDraft.Z_VENT), "F0"),9}{N(r.Z(z, HBDraft.Z_HEATING), "F0"),9}{N(r.Z(z, HBDraft.Z_CO2), "F0"),11}{N(r.Z(z, HBDraft.Z_AIRING)),9}{N(r.Z(z, HBDraft.Z_DR), "F0"),12}");
        for (int k = 0; k < r.Links; k++)
        {
            int kind = r.LI(k, HBDraft.LI_KIND); if (!all && kind is HBDraft.L_CRACKS or HBDraft.L_ROOF) continue;
            Console.WriteLine($"  {HBDraft.KindName(kind)} #{r.LI(k, HBDraft.LI_ID)}{(r.LI(k, HBDraft.LI_OPEN) == 1 ? " (open)" : "")}: {r.Name(r.LI(k, HBDraft.LI_A))} > {r.Name(r.LI(k, HBDraft.LI_B))} {N(r.L(k, HBDraft.L_AB))} m3/h, back {N(r.L(k, HBDraft.L_BA))}, {N(r.L(k, HBDraft.L_SPEED), "F2")} m/s");
        }
        foreach (var a in r.Advice) Console.WriteLine($"  {"good,note,warn,BAD".Split(',')[a.Sev]}: {HBDraftAir.Text(a.Rule)} ({r.Name(a.Zone).Replace("outdoors", "house")}{(a.Id > 0 ? $", #{a.Id}" : "")}{(a.Other > 0 ? $" from #{a.Other}" : "")}, {N(a.Value)}). {HBDraftAir.Fix(a.Rule)}");
        Console.WriteLine($"  worked out in {N(ms)} ms: {r.M[HBDraft.M_OUTER]} rounds, imbalance {H(HBDraft.H_IMBALANCE):E1} kg/s, energy off by {N(r.EnergyLeft, "F3")} W");
        return r.M[HBDraft.M_STUCK] == 0 ? 0 : 1;
    }

    // ---------- tests ----------
    const int W = HBSchema.OP_WINDOW, D = HBSchema.OP_DOOR, H = 2440;
    static int bad, count;
    static void Say(string what, bool ok, string more = "") { count++; if (!ok) bad++; Console.WriteLine($"{(ok ? "ok   " : "WRONG")} {what}{(more == "" ? "" : ": " + more)}"); }
    static void Near(string what, double got, double want, double share) => Say(what, Math.Abs(got - want) <= Math.Abs(want) * share + 1e-9, $"{N(got, "G5")}, expected {N(want, "G5")}");

    /// Nothing but what a test sets: no leaks, sun, people or warmth, still air, 20 degrees everywhere.
    static DraftRun Bare() { var r = new DraftRun(); r.S[HBDraft.S_OUT] = r.S[HBDraft.S_IN] = r.S[HBDraft.S_GROUND] = 200; r.S[HBDraft.S_WIND] = 0; r.S[HBDraft.S_SUN] = 0; r.S[HBDraft.S_GAINS] = 0; r.S[HBDraft.S_TIGHT] = 4; r.S[HBDraft.S_SHELTER] = 0; r.S[HBDraft.S_HVAC] = HBDraft.HV_OFF; return r; }

    static (HouseMaker H, int G, int S, int E, int N, int W) Box(int w = 6000, int d = 5000)
    {
        var h = new HouseMaker(); int g = h.Level(0, H, 300); h.Floor(g, 0, 0, w, d);
        return (h, g, h.Wall(g, 0, 0, w, 0, true), h.Wall(g, w, 0, w, d, true), h.Wall(g, w, d, 0, d, true), h.Wall(g, 0, d, 0, 0, true));
    }

    public static int Test()
    {
        bad = count = 0; var clock = Stopwatch.StartNew();
        // arithmetic
        double worst = 0; for (int i = -720; i < 720; i++) { double a = i * 0.77; worst = Math.Max(worst, Math.Abs(HBDraft.Sin(a) - Math.Sin(a * Math.PI / 180))); double x = Math.Cos(a * Math.PI / 180), y = Math.Sin(a * Math.PI / 180), e = Math.Abs(HBDraft.Angle(y, x) - (a % 360 + 360) % 360); worst = Math.Max(worst, Math.Min(e, 360 - e)); }
        Say("sine and angle", worst < 1e-6, $"off by {worst:E1} at most");
        Near("leak exponent", HBDraft.Pow65(7.3), Math.Pow(7.3, 21 / 32.0), 1e-12);
        Near("draught rating, 0.2 m/s at 20 C", HBDraftAir.Rating(0.2, 20), 14 * Math.Pow(0.15, 0.62) * (0.37 * 0.2 * 40 + 3.14), 0.02);
        Say("sun: south at noon, east in the morning, none at night", HBDraft.SunOn(1, 12, 40, 1, 180) > 600 && HBDraft.SunOn(7, 8, 40, 1, 90) > 2 * HBDraft.SunOn(7, 8, 40, 1, 270) && HBDraft.SunOn(1, 22, 40, 1, 180) == 0, $"{N(HBDraft.SunOn(1, 12, 40, 1, 180), "F0")} W/m2 south, January noon");

        // two windows in series under wind: Q = Cd A sqrt(2 dp / rho) / sqrt(1/A1^2 + 1/A2^2)
        {
            var b = Box(); int win = b.H.Open(b.W, 1000, 1000, W), lee = b.H.Open(b.E, 1000, 2000, W); var r = Bare(); r.S[HBDraft.S_WIND] = 50; r.S[HBDraft.S_FROM] = 270; r.S[HBDraft.S_WINDOWS] = 1; r.Run(b.H.T);
            double dp = (0.7 + 0.2) * 0.5 * 1.2 * 25, a1 = 0.6, a2 = 1.2, want = 0.6 * Math.Sqrt(2 * dp / 1.2) / Math.Sqrt(1 / a1 / a1 + 1 / a2 / a2) * 3600;
            int k = r.LinkOf(win), j = r.LinkOf(lee); Near("two windows in series, west wind 5 m/s", Math.Max(r.L(k, HBDraft.L_AB), r.L(k, HBDraft.L_BA)), want, 0.001);
            Say("in at the west, out at the east", (r.LI(k, HBDraft.LI_A) == 0 ? r.L(k, HBDraft.L_AB) : r.L(k, HBDraft.L_BA)) > 100 && (r.LI(j, HBDraft.LI_A) == 0 ? r.L(j, HBDraft.L_BA) : r.L(j, HBDraft.L_AB)) > 100);
            double last = 0; bool more = true; for (int v = 5; v <= 150; v += 5) { r.S[HBDraft.S_WIND] = v; r.Run(b.H.T); more &= r.D[HBDraft.H_ACH] > last; last = r.D[HBDraft.H_ACH]; } Say("more wind, more air", more);
            // the plan turned by a quarter against north, and the wind with it
            r.S[HBDraft.S_WIND] = 50; r.Run(b.H.T); double was = r.D[HBDraft.H_ACH]; b.H.T[HBSchema.NORTH] = 90; r.S[HBDraft.S_FROM] = 0; r.Run(b.H.T); Near("north 90 degrees round: wind from the north now meets the same wall", r.D[HBDraft.H_ACH], was, 1e-9);
        }
        // only warmth: two storeys, a window low and one high, no wind
        {
            var b = Box(); var h = b.H; int u = h.Level(H + 300, H, 300); h.Floor(u, 0, 0, 6000, 5000); h.Floor(u, 2000, 2000, 4000, 4000, true);
            h.Wall(u, 0, 0, 6000, 0, true); int ue = h.Wall(u, 6000, 0, 6000, 5000, true); h.Wall(u, 6000, 5000, 0, 5000, true); h.Wall(u, 0, 5000, 0, 0, true);
            int low = h.Open(b.S, 1000, 1000, W, 400, 1000), high = h.Open(ue, 1000, 1000, W, 400, 1000);
            var r = Bare(); r.S[HBDraft.S_OUT] = -50; r.S[HBDraft.S_WINDOWS] = 1; r.S[HBDraft.S_HVAC] = HBDraft.HV_BOTH; r.S[HBDraft.S_IN] = r.S[HBDraft.S_COOL] = 200; r.Run(h.T);
            double dp = (HBDraft.Density(-5) - HBDraft.Density(20)) * 9.81 * 2.74, a = 0.2, hole = r.L(Enumerable.Range(0, r.Links).First(k => r.LI(k, 0) == HBDraft.L_HOLE), HBDraft.L_AREA), want = 0.6 * Math.Sqrt(2 * dp / 1.2) / Math.Sqrt(2 / a / a + 1 / hole / hole) * 3600;
            int kl = r.LinkOf(low), kh = r.LinkOf(high); double inLow = r.LI(kl, HBDraft.LI_A) == 0 ? r.L(kl, HBDraft.L_AB) : r.L(kl, HBDraft.L_BA), outHigh = r.LI(kh, HBDraft.LI_A) == 0 ? r.L(kh, HBDraft.L_BA) : r.L(kh, HBDraft.L_AB);
            Near("chimney effect: in at the low window", inLow, want, 0.01); Near("the same out at the high one", outHigh, want, 0.01);
            // room pressure against outdoors is 0 half way between two equal windows
            double At(int z, double m) => r.Z(z, HBDraft.Z_P) + (HBDraft.Density(-5) - HBDraft.Density(20)) * 9.81 * m; int g0 = r.At(h.T, b.G, 1000, 1000), u0 = r.At(h.T, u, 1000, 1000);
            Near("as much suction at the low window as push at the high one", -At(g0, 1.2), At(u0, 1.2 + 2.74), 0.01);
            Say("the hole in the floor, counted in cells, is about as large as drawn", Math.Abs(hole - 4) < 0.6, $"{N(hole, "F2")} of 4 m2");
        }
        // one open door, no wind: cold in below, warm out above. Q = Cd W H^1.5 / 3 sqrt(g dT / T)
        {
            var b = Box(); int door = b.H.Open(b.S, 1000, 900, HBSchema.OP_BACKDOOR, 2000); var r = Bare(); r.S[HBDraft.S_OUT] = 100; r.S[HBDraft.S_HVAC] = HBDraft.HV_HEAT; r.S[HBDraft.S_IN] = 200; r.S[HBDraft.S_LISTED] = 1; r.S[HBDraft.S_LIST] = door; r.Run(b.H.T); int k = r.LinkOf(door);
            Near("open door, 10 degrees between: both ways at once", r.L(k, HBDraft.L_AB), 0.6 * 0.9 * Math.Pow(2, 1.5) / 3 * Math.Sqrt(9.81 * 10 / 288.15) * 3600, 0.04); Near("as much out as in", r.L(k, HBDraft.L_AB), r.L(k, HBDraft.L_BA), 1e-6);
        }
        // a sealed box
        {
            var b = Box(); b.H.Open(b.S, 1000, 1000, W); var r = Bare(); r.S[HBDraft.S_WIND] = 120; r.S[HBDraft.S_OUT] = -100; r.Run(b.H.T); Say("sealed box, storm outside: no flow", r.D[HBDraft.H_ACH] < 1e-9 && r.WorstLeft < 1e-9);
            r.S[HBDraft.S_GROUND] = -100; r.Run(b.H.T); Near("and unheated it takes on the temperature outdoors", r.Z(1, HBDraft.Z_T), -10, 1e-6);
            r = Bare(); r.S[HBDraft.S_OUT] = 0; r.S[HBDraft.S_GROUND] = 0; r.S[HBDraft.S_HVAC] = HBDraft.HV_HEAT; r.Run(b.H.T); double wall = 22 * 2.44 - 1.2, floor = r.Z(1, HBDraft.Z_AREA);
            Near("heating a closed box is U times A times 20 degrees", r.D[HBDraft.H_HEATING], 20 * (wall * 0.34 + 1.2 * 1.7 + floor * (0.15 + 0.3)), 0.001); Say("floor area of the box", Math.Abs(floor - 30) < 0.8, $"{N(floor, "F2")} of 30 m2");
        }
        // left and right alike
        {
            var b = Box(8000, 5000); int mid = b.H.Wall(b.G, 4000, 0, 4000, 5000); int l = b.H.Open(b.S, 1000, 1000, W), q = b.H.Open(b.S, 6000, 1000, W), l2 = b.H.Open(b.N, 1000, 1000, W), q2 = b.H.Open(b.N, 6000, 1000, W); b.H.Open(mid, 2000, 813, D);
            var r = Bare(); r.S[HBDraft.S_WIND] = 40; r.S[HBDraft.S_FROM] = 180; r.S[HBDraft.S_WINDOWS] = 1; r.S[HBDraft.S_TIGHT] = 1; r.S[HBDraft.S_OUT] = 0; r.S[HBDraft.S_HVAC] = HBDraft.HV_HEAT; r.Run(b.H.T);
            Near("a house alike left and right: the same through both windows", r.L(r.LinkOf(l), HBDraft.L_BA) + r.L(r.LinkOf(l), HBDraft.L_AB), r.L(r.LinkOf(q), HBDraft.L_BA) + r.L(r.LinkOf(q), HBDraft.L_AB), 0.02);
            int door = Enumerable.Range(0, r.Links).First(k => r.LI(k, 0) == D); Say("and next to nothing through the door between", Math.Abs(r.L(door, HBDraft.L_AB) - r.L(door, HBDraft.L_BA)) < 40, $"{N(r.L(door, HBDraft.L_AB) - r.L(door, HBDraft.L_BA))} m3/h");
        }
        Findings();
        Several();
        Console.WriteLine($"{(bad == 0 ? "ok   " : "WRONG")} {count} tests, {bad} failed, {N(clock.Elapsed.TotalSeconds)} s");
        return bad == 0 ? 0 : 1;
    }

    // small plans with one thing wrong or right each
    static void Findings()
    {
        void Has(string what, DraftRun r, int rule, bool want = true, int id = 0) => Say(what, r.Advice.Any(a => a.Rule == rule && (id == 0 || a.Id == id)) == want, HBDraftAir.Text(rule));
        {
            var b = Box(); int win = b.H.Open(b.S, 1500, 1800, W, 1800, 300), bed = b.H.Put(b.G, HBSchema.FU_BED, 2400, 1150, 270); int far = b.H.Put(b.G, HBSchema.FU_SOFA, 2400, 4400, 270);
            var r = new DraftRun(); r.S[HBDraft.S_OUT] = -150; r.S[HBDraft.S_INSUL] = 0; r.Run(b.H.T); Has("a bed under a large old window", r, HBDraftAir.BED_DRAUGHT, true, bed); Has("the sofa at the far wall is not in it", r, HBDraftAir.SEAT_DRAUGHT, false, far);
            Say("and it knows which window", r.Advice.First(a => a.Rule == HBDraftAir.BED_DRAUGHT).Other == win);
            double before = r.F.Skip(HBDraftAir.F_DR).Take(HBDraft.MAX_CELLS).Max(); b.H.Put(b.G, HBSchema.FU_RADIATOR, 2400, 150, 90); r.Run(b.H.T); double after = r.F.Skip(HBDraftAir.F_DR).Take(HBDraft.MAX_CELLS).Max();
            Say("a radiator under the window ends it", after < before * 0.3 && r.Advice.All(a => a.Rule != HBDraftAir.BED_DRAUGHT), $"worst {N(before, "F0")} %, then {N(after, "F0")} %"); Has("and is praised for it", r, HBDraftAir.GOOD_HEATER);
        }
        {
            var b = Box(8000, 5000); int mid = b.H.Wall(b.G, 4000, 0, 4000, 5000); b.H.Open(mid, 2000, 813, D); int entry = b.H.Open(b.S, 1000, 915, HBSchema.OP_ENTRY); b.H.Put(b.G, HBSchema.FU_SOFA, 1500, 4400, 270); b.H.Put(b.G, HBSchema.FU_BED, 6500, 3800, 270); b.H.Open(b.W, 2000, 1000, W); b.H.Put(b.G, HBSchema.FU_RADIATOR, 100, 2500, 0);
            var r = new DraftRun().Run(b.H.T); Has("front door into the living room", r, HBDraftAir.ENTRY_LIVING, true, entry); Has("a bedroom without a window", r, HBDraftAir.NO_WINDOW); Has("which is stuffy", r, HBDraftAir.STUFFY); Has("and has no heater while the living room has", r, HBDraftAir.COLD_ROOM); Has("windows on one side only", r, HBDraftAir.NO_CROSS);
            int bedroom = r.At(b.H.T, b.G, 6500, 2500), living = r.At(b.H.T, b.G, 1500, 2500); Say("the cold room is the one without a heater", r.Z(bedroom, HBDraft.Z_T) < r.Z(living, HBDraft.Z_T) - 1, $"{N(r.Z(bedroom, HBDraft.Z_T))} and {N(r.Z(living, HBDraft.Z_T))} C");
            b.H.Open(b.E, 2000, 1000, W); r.Run(b.H.T); Has("a window opposite: the house is blown through", r, HBDraftAir.GOOD_CROSS); Has("and nobody complains of still air", r, HBDraftAir.STILL_AIR, false);
        }
        {
            var b = Box(); b.H.Open(b.S, 1000, 900, HBSchema.OP_ENTRY); b.H.Put(b.G, HBSchema.FU_STOVE, 5000, 4600, 270); int hood = b.H.Put(b.G, HBSchema.FU_RANGE_HOOD, 5000, 4700, 270); b.H.Put(b.G, HBSchema.FU_FIREPLACE, 300, 2500, 0);
            var r = new DraftRun(); r.S[HBDraft.S_TIGHT] = 3; r.Run(b.H.T); Has("a strong hood in a tight house with a fireplace", r, HBDraftAir.NO_MAKEUP, true, hood); double tight = r.Advice.First(a => a.Rule == HBDraftAir.NO_MAKEUP).Value;
            r.S[HBDraft.S_TIGHT] = 0; r.Run(b.H.T); Say("a leaky house gives it air", r.Advice.Where(a => a.Rule == HBDraftAir.NO_MAKEUP).All(a => a.Value < tight * 0.3), $"{N(tight, "F0")} Pa when tight"); Has("but it is leaky", r, HBDraftAir.LEAKY);
            r.S[HBDraft.S_TIGHT] = 3; r.S[HBDraft.S_FIRE] = 1; r.S[HBDraft.S_FANS] = 1; r.Run(b.H.T); Has("with the hood on, air comes down the open chimney", r, HBDraftAir.SMOKE_BACK);
            r.S[HBDraft.S_FANS] = 0; r.S[HBDraft.S_TIGHT] = 1; r.Run(b.H.T); int k = Enumerable.Range(0, r.Links).First(i => r.LI(i, 0) == HBDraft.L_FLUE); Say("without it the chimney draws", r.L(k, HBDraft.L_AB) > 10 && r.L(k, HBDraft.L_BA) == 0, $"{N(r.L(k, HBDraft.L_AB), "F0")} m3/h");
        }
        { var h = new HouseMaker(); int g = h.Level(0, H, 300); h.Floor(g, 0, 0, 5000, 5000); h.Wall(g, 0, 0, 5000, 0, true); var r = new DraftRun().Run(h.T); Say("a single wall is no house", r.M[HBDraft.M_CODE] == HBDraft.NO_HOUSE); }
    }

    // random houses under random weather: always an answer, and its sums are right
    static void Several()
    {
        const int Houses = 400; var clock = Stopwatch.StartNew(); double mass = 0, energy = 0, slowest = 0, spread = 0; int stuck = 0, rounds = 0, slow = 0, steps = 0, off = 0, done = 0, big = 0; var where = new List<int>(); object door = new();
        Parallel.For(0, Houses, k =>
        {
            int[] t; try { t = Services.House(k); } catch (Exception) { return; }
            var q = new Random(k); t[HBSchema.NORTH] = q.Next(360); var r = new DraftRun(); var s = r.S;
            s[HBDraft.S_OUT] = q.Next(-250, 350); s[HBDraft.S_WIND] = q.Next(0, 150); s[HBDraft.S_FROM] = q.Next(360); s[HBDraft.S_SHELTER] = q.Next(3); s[HBDraft.S_MONTH] = q.Next(1, 13); s[HBDraft.S_HOUR] = q.Next(24); s[HBDraft.S_SUN] = q.Next(101); s[HBDraft.S_WINDOWS] = q.Next(2); s[HBDraft.S_DOORS] = q.Next(2);
            s[HBDraft.S_INSUL] = q.Next(4); s[HBDraft.S_TIGHT] = q.Next(5); s[HBDraft.S_HVAC] = q.Next(4); s[HBDraft.S_FANS] = q.Next(2); s[HBDraft.S_FIRE] = q.Next(3);
            var one = Stopwatch.StartNew(); r.Run(t); double ms = one.Elapsed.TotalMilliseconds;
            // the same in small steps gives the same numbers
            bool same = true; if (k % 20 == 0) { var u = new DraftRun(); s.CopyTo(u.S, 0); u.Run(t, 40); same = u.D.AsSpan(HBDraft.ZD, HBDraft.PD - HBDraft.ZD).SequenceEqual(r.D.AsSpan(HBDraft.ZD, HBDraft.PD - HBDraft.ZD)) && u.F.AsSpan(HBDraftAir.F_DR, HBDraft.MAX_CELLS).SequenceEqual(r.F.AsSpan(HBDraftAir.F_DR, HBDraft.MAX_CELLS)); }
            lock (door)
            {
                done++; mass = Math.Max(mass, r.WorstLeft); energy = Math.Max(energy, Math.Abs(r.EnergyLeft)); slowest = Math.Max(slowest, ms); rounds = Math.Max(rounds, r.M[HBDraft.M_OUTER]); if (r.M[HBDraft.M_OUTER] >= 60) { slow++; Console.WriteLine($"  house {k} at 60 rounds, last change {N(r.D[HBDraft.H_LAST], "F3")}"); } if (!same) steps++; if (r.M[HBDraft.M_CODE] != 0) big++;
                if (r.M[HBDraft.M_STUCK] > 0) { stuck++; where.Add(k); }
                if (r.D.Any(double.IsNaN) || r.D[HBDraft.H_TMIN] < -40 || r.D[HBDraft.H_TMAX] > 90) { off++; where.Add(k); } spread = Math.Max(spread, r.D[HBDraft.H_TMAX]);
            }
        });
        Say($"{done} random houses in random weather all settle", stuck == 0 && off == 0 && big == 0 && done > Houses / 2, $"{stuck} stuck, {off} with absurd numbers, {big} too large{(where.Count > 0 ? ", houses " + string.Join(" ", where.Take(20)) : "")}; at most {rounds} rounds, slowest {N(slowest, "F0")} ms, {N(clock.Elapsed.TotalSeconds)} s in all");
        Say("air in equals air out in every room", mass < 1e-5, $"off by {mass:E1} m3/h at most"); Say("warmth in equals warmth out", energy < 0.01, $"off by {energy:E1} W at most"); Say("small steps give the same numbers", steps == 0);
    }
}
