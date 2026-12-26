namespace HouseBuilder;

/// Checks every look and size of every piece, door and window: names there, sizes allowed, a shape and a plan symbol that
/// stay where they should, no two looks alike. Whether they look good is for the eye: web/test/looks.mjs draws them.
public static class Looks
{
    static int bad, right;
    static void Check(string what, bool ok, object got = null) { if (ok) { right++; return; } bad++; if (bad < 60) Console.WriteLine($"WRONG {what}{(got == null ? "" : ": " + got)}"); }

    // How far something may stick out of the block the record gives it, in mm: to the front, back, sides, up and down.
    // Handles and taps always; chairs at a table, headboards, pipes and ducts where a piece has them.
    static (int front, int back, int side, int up, int down) Out(int type, int style) => type switch
    {
        HBSchema.FU_BED => (30, 15, 30, style == 2 ? 1600 : 700, 0),
        HBSchema.FU_DESK => (10, 520, 10, 550, 0),
        HBSchema.FU_TABLE => (315, 315, 315, 300, 10),
        HBSchema.FU_STOVE => (50, 5, 5, 180, 0),
        HBSchema.FU_SINK => (30, 5, 5, style == 0 ? 1100 : 350, 0),
        HBSchema.FU_TOILET => (5, 5, 5, 360, 0),
        HBSchema.FU_BATH => (10, 10, 10, style == 4 ? 1550 : 345, 0),
        HBSchema.FU_WATER_HEATER => (90, 60, 100, 430, 270),
        HBSchema.FU_WASHER or HBSchema.FU_DRYER => (30, 80, 5, 430, 0),
        HBSchema.FU_FURNACE => (20, 5, 205, 530, 0),
        HBSchema.FU_HEAT_PUMP => (60, 5, 80, 20, 0),
        HBSchema.FU_RADIATOR => (65, 15, 105, 5, 95),
        HBSchema.FU_FIREPLACE => (5, 5, 5, style == 2 ? 1700 : 200, 0),
        HBSchema.FU_CRIB => (5, 5, 5, 340, 0),
        HBSchema.FU_DRESSER => (30, 5, 12, 960, 0),
        HBSchema.FU_CONSOLE => (20, 5, 5, 560, 0),
        HBSchema.FU_COAT_RACK => (style == 2 ? 80 : 5, 5, 20, 40, 750),
        HBSchema.FU_PIANO => (5, 5, 5, style == 1 ? 600 : 240, 0),
        HBSchema.FU_CAR => (15, 5, 70, 25, 0),
        HBSchema.FU_WORKBENCH => (130, 5, 65, 910, 0),
        HBSchema.FU_POOL_TABLE => (30, 5, 105, 250, 0),
        HBSchema.FU_ISLAND => (5, 5, 5, 280, 0),
        HBSchema.FU_MIRROR => (60, 5, 5, 10, 5),
        HBSchema.FU_OTTOMAN or HBSchema.FU_SOFA or HBSchema.FU_ARMCHAIR or HBSchema.FU_SECTIONAL => (10, 5, 20, 110, 0),
        HBSchema.FU_CABINET or HBSchema.FU_UPPER_CABINET or HBSchema.FU_FRIDGE or HBSchema.FU_DISHWASHER or HBSchema.FU_WARDROBE or HBSchema.FU_NIGHTSTAND or HBSchema.FU_BOOKSHELF or HBSchema.FU_MICROWAVE => (60, 5, 12, 12, 10),
        HBSchema.FU_COFFEE_TABLE => (5, 5, 5, 290, 0),
        HBSchema.FU_SHOWER => (40, 5, 5, 5, 0),
        _ => (30, 15, 35, 40, 12),
    };

    // The block round some solids: x0, y0, z0, x1, y1, z1. Rods and turned boards by their ends and half their thickness.
    static int[] Bounds(int[] b, int n)
    {
        var r = new[] { 99999, 99999, 99999, -99999, -99999, -99999 };
        for (int p = 0; p < n * HBGeom.BSTRIDE; p += HBGeom.BSTRIDE)
        {
            double dx = b[p + 6] - b[p + 3], dy = b[p + 7] - b[p + 4], dz = b[p + 8] - b[p + 5], half = b[p + 9] / 2.0; bool rod = b[p] == HBGeom.ROD;
            double l = Math.Sqrt(dx * dx + dy * dy + (rod ? dz * dz : 0)); if (l < 1) l = 1;
            double ex = half * (rod ? Math.Sqrt(Math.Max(0, 1 - dx * dx / l / l)) : Math.Abs(dy) / l), ey = half * (rod ? Math.Sqrt(Math.Max(0, 1 - dy * dy / l / l)) : Math.Abs(dx) / l), ez = rod ? half * Math.Sqrt(Math.Max(0, 1 - dz * dz / l / l)) : 0;
            for (int e = 0; e < 6; e += 3)
            {
                r[0] = Math.Min(r[0], (int)(b[p + 3 + e] - ex)); r[3] = Math.Max(r[3], (int)(b[p + 3 + e] + ex)); r[1] = Math.Min(r[1], (int)(b[p + 4 + e] - ey)); r[4] = Math.Max(r[4], (int)(b[p + 4 + e] + ey));
                r[2] = Math.Min(r[2], (int)(b[p + 5 + e] - ez)); r[5] = Math.Max(r[5], (int)(b[p + 5 + e] + ez));
            }
        }
        return r;
    }

    static int[] Bounds2(int[] q, int n)
    {
        var r = new[] { 99999, 99999, -99999, -99999 }; void At(double x, double y) { r[0] = Math.Min(r[0], (int)x); r[1] = Math.Min(r[1], (int)y); r[2] = Math.Max(r[2], (int)x); r[3] = Math.Max(r[3], (int)y); }
        for (int p = 0; p < n * HBSymbol.STRIDE; p += HBSymbol.STRIDE)
        {
            int op = q[p], x = q[p + 1], y = q[p + 2], x1 = q[p + 3], y1 = q[p + 4];
            if (op == HBSymbol.OVAL) { At(x - x1, y - y1); At(x + x1, y + y1); } else if (op == HBSymbol.ARC) for (int a = q[p + 6]; a <= q[p + 7]; a += 5) At(x + q[p + 5] * Math.Cos(a * Math.PI / 180), y + q[p + 5] * Math.Sin(a * Math.PI / 180));
            else { At(x, y); if (op == HBSymbol.LINE || op == HBSymbol.RECT) At(x1, y1); }
        }
        return r;
    }

    static void Symbol(string name, int[] q, int n)
    {
        bool open = false, sane = n > 0 && n < HBSymbol.MAX;
        for (int p = 0; p < n * HBSymbol.STRIDE; p += HBSymbol.STRIDE)
        {
            int op = q[p], pen = q[p + 8] & 7, fill = q[p + 8] >> 3; sane &= op is >= 1 and <= 6 && pen <= 4 && fill <= 7 && (pen > 0 || fill > 0) && (!open || op == HBSymbol.POINT);
            if (op == HBSymbol.POINT) open = q[p + 5] != 1; if (op == HBSymbol.ARC) sane &= q[p + 6] < q[p + 7] && q[p + 5] > 0; if (op == HBSymbol.TEXT) sane &= HBSymbol.Label(q[p + 6]) != "";
        }
        Check(name + ": the symbol is sound", sane && !open, n + " primitives");
    }

    public static int Run()
    {
        var b = new int[HBProps.MAX_PARTS * HBGeom.BSTRIDE]; var q = new int[HBSymbol.STRIDE * HBSymbol.MAX]; var s = new int[HBProps.SHAPE]; int most = 0, shapes = 0; string mostName = "";
        for (int type = 0; type < HBSchema.FURNITURE_TYPES; type++)
        {
            string name = HBCatalog.Name(type); int styles = HBCatalog.Styles(type), presets = HBCatalog.Presets(type); var seen = new Dictionary<string, int>(); var names = new HashSet<string>();
            Check($"type {type} has a name", name.Length > 1); Check($"{name}: names for its {styles} looks", Enumerable.Range(0, styles).All(i => HBCatalog.StyleName(type, i).Length > 1 && names.Add(HBCatalog.StyleName(type, i))), string.Join(", ", names)); names.Clear();
            Check($"{name}: names for its {presets} sizes", Enumerable.Range(0, presets).All(i => HBCatalog.PresetName(type, i).Length > 1 && names.Add(HBCatalog.PresetName(type, i))), string.Join(", ", names));
            for (int k = 0; k < 3; k++) Check($"{name}: size 0 is the usual one", HBCatalog.PresetSize(type, 0, k) == HBSchema.FurnitureSize(type, k), HBCatalog.PresetSize(type, 0, k));
            Check($"{name}: in a group", HBCatalog.Group(type) >= 0 && HBCatalog.Group(type) < HBCatalog.Groups() && HBCatalog.InGroup(type, HBCatalog.Group(type)));
            Check($"{name}: an unknown look is the usual one", HBCatalog.StyleName(type, 31) == HBCatalog.StyleName(type, 0));
            for (int p = 0; p < presets; p++) for (int k = 0; k < 2; k++) { int v = HBCatalog.PresetSize(type, p, k); Check($"{name}, {HBCatalog.PresetName(type, p)}: {(k == 0 ? "width" : "depth")} {v} is allowed", v >= HBPlace.SizeLimit(type, k, 0) && v <= HBPlace.SizeLimit(type, k, 1)); }
            for (int style = 0; style < styles; style++)
            {
                var o = Out(type, style); string look = $"{name}, {HBCatalog.StyleName(type, style)}";
                // sizes: the ones without a look of their own, and the one this look comes in
                for (int p = 0; p < presets; p++)
                {
                    int of = HBCatalog.PresetLook(type, p); if (of >= 0 ? of != style : HBCatalog.PresetOf(type, style) != 0) continue;
                    int w = HBCatalog.PresetSize(type, p, 0), d = HBCatalog.PresetSize(type, p, 1), h = HBCatalog.PresetSize(type, p, 2); string at = $"{look}, {HBCatalog.PresetName(type, p)}"; shapes++;
                    s[0] = HBSchema.K_FURNITURE; s[1] = type; s[2] = w; s[3] = d; s[4] = h; s[5] = style; int n = HBProps.Parts(s, b); if (n > most) { most = n; mostName = at; }
                    Check(at + ": has a shape", n > 0 && n < 110, n + " parts"); var r = Bounds(b, n);
                    Check(at + ": stays in its place", r[3] <= d / 2 + o.front && r[0] >= -d / 2 - o.back && r[4] <= w / 2 + o.side && r[1] >= -w / 2 - o.side && r[5] <= h + o.up && r[2] >= -o.down, $"x {r[0]}..{r[3]} of {d / 2}, y {r[1]}..{r[4]} of {w / 2}, z {r[2]}..{r[5]} of {h}");
                    Check(at + ": fills its place", r[3] - r[0] >= d * 0.6 && r[4] - r[1] >= w * 0.6 && r[5] >= h * 0.7 , $"x {r[0]}..{r[3]} of {d / 2}, y {r[1]}..{r[4]} of {w / 2}, z {r[2]}..{r[5]} of {h}");
                    n = HBSymbol.Draw(HBSchema.K_FURNITURE, type, style, w, d, 0, q); Symbol(at, q, n); r = Bounds2(q, n);
                    Check(at + ": the symbol stays in its place", r[2] <= d / 2 + Math.Max(o.front, 120) && r[0] >= -d / 2 - Math.Max(o.back, 20) && r[3] <= w / 2 + Math.Max(o.side, 75) && r[1] >= -w / 2 - Math.Max(o.side, 75), $"x {r[0]}..{r[2]} of {d / 2}, y {r[1]}..{r[3]} of {w / 2}");
                }
                // all looks at one size: no two the same
                s[2] = HBSchema.FurnitureSize(type, 0); s[3] = HBSchema.FurnitureSize(type, 1); s[4] = HBSchema.FurnitureSize(type, 2); s[5] = style; int m = HBProps.Parts(s, b); string key = string.Join(",", b.Take(m * HBGeom.BSTRIDE));
                Check(look + ": not like another look", seen.TryAdd(key, style), m + " parts");
                foreach (int high in new[] { 2100, 2440, 3000 }) { int z = HBCatalog.MountOf(type, style, HBCatalog.SizeOf(type, style, 2), high); Check($"{look}: hangs between floor and ceiling", z >= 0 && (z == 0 || z + HBCatalog.SizeOf(type, style, 2) <= high) && (z == 0 || HBCatalog.Hangs(type, style)), z); }
            }
            // the smallest and largest a player can make must be drawn too
            for (int style = 0; style < styles; style++) for (int e = 0; e < 4; e++) { s[1] = type; s[2] = HBPlace.SizeLimit(type, 0, e & 1); s[3] = HBPlace.SizeLimit(type, 1, e >> 1); s[4] = HBSchema.FurnitureSize(type, 2); s[5] = style; int n = HBProps.Parts(s, b); Check($"{name}, {HBCatalog.StyleName(type, style)}, {s[2]} x {s[3]}: is drawn", n > 0 && n < HBProps.MAX_PARTS, n); n = HBSymbol.Draw(HBSchema.K_FURNITURE, type, style, s[2], s[3], 0, q); Symbol($"{name}, {HBCatalog.StyleName(type, style)}, {s[2]} x {s[3]}", q, n); }
        }
        for (int type = 0; type <= HBSchema.OP_PASSAGE; type++)
        {
            var seen = new HashSet<string>(); int styles = HBCatalog.OpeningStyles(type);
            for (int k = 0; k < 3; k++) Check($"opening {type}: look 0 has the usual size", HBCatalog.OpeningSizeOf(type, 0, k) == HBTools.OpeningSize(type, k));
            for (int style = 0; style < styles; style++)
            {
                string look = $"opening {type}, {HBCatalog.OpeningStyleName(type, style)}"; int w = HBCatalog.OpeningSizeOf(type, style, 0), h = HBCatalog.OpeningSizeOf(type, style, 1), least = HBCatalog.OpeningLimit(type, style, 0), top = HBCatalog.OpeningLimit(type, style, 1);
                Check(look + ": its size is allowed", w >= least && w <= top && HBCatalog.OpeningSizeOf(type, style, 2) + h <= 2440, w);
                foreach (int wide in new[] { w, least, top }) for (int swing = 0; swing < (type == HBSchema.OP_PASSAGE ? 1 : 4); swing++)
                {
                    s[0] = HBSchema.K_OPENING; s[1] = type; s[2] = wide; s[3] = 115; s[4] = h; s[5] = swing + 4 * style; int n = HBProps.Parts(s, b); if (n > most) { most = n; mostName = look; } shapes++;
                    var r = Bounds(b, n); Check($"{look}, {wide}: has a shape", n > 0 && n < 110, n); bool barn = type == HBSchema.OP_DOOR && style == HBCatalog.D_BARN; int side = barn ? wide + 90 : 100, deep = type == HBSchema.OP_WINDOW ? 640 : type == HBSchema.OP_PASSAGE ? 80 : wide + 130;
                    Check($"{look}, {wide}: stays in its place", r[1] >= -wide / 2 - side && r[4] <= wide / 2 + side && r[0] >= -deep && r[3] <= deep && r[5] <= h + (barn ? 250 : 100) && r[2] >= -130, string.Join(" ", r));
                    if (wide == w && swing == 0) Check(look + ": not like another look", seen.Add(string.Join(",", b.Take(n * HBGeom.BSTRIDE))));
                    n = HBSymbol.Draw(HBSchema.K_OPENING, type, style, wide, 115, s[5], q); Symbol($"{look}, {wide}", q, n); r = Bounds2(q, n); int far = type == HBSchema.OP_BACKDOOR && style == HBCatalog.B_GARAGE ? 2300 : Math.Max(700, wide + 80); if (type == HBSchema.OP_DOOR && style == HBCatalog.D_POCKET) side = wide;
                    Check($"{look}, {wide}: the symbol stays in its place", r[1] >= -wide / 2 - side && r[3] <= wide / 2 + side && r[0] >= -far && r[2] <= far, string.Join(" ", r));
                }
            }
        }
        for (int type = HBSchema.EL_OUTLET; type <= HBSchema.EL_PANEL; type++) Symbol("device " + type, q, HBSymbol.Draw(HBSchema.K_ELECTRICAL, type, 0, 0, 0, 0, q));
        Console.WriteLine($"{(bad == 0 ? "ok   " : "WRONG")} looks: {right} checks right, {bad} wrong; {shapes} shapes, the largest {mostName} with {most} parts");
        return bad == 0 ? 0 : 1;
    }

    /// Every shape and symbol as numbers, for the digest: C# and JavaScript must draw the same. checks/digest.mjs has the same loop.
    public static (int[] parts, int[] symbols, int[] sizes) All()
    {
        var parts = new List<int>(); var symbols = new List<int>(); var sizes = new List<int>(); var b = new int[HBProps.MAX_PARTS * HBGeom.BSTRIDE]; var q = new int[HBSymbol.STRIDE * HBSymbol.MAX]; var s = new int[HBProps.SHAPE];
        void Add() { int n = HBProps.Parts(s, b); parts.AddRange(b.Take(n * HBGeom.BSTRIDE)); n = HBSymbol.Draw(s[0], s[1], s[0] == HBSchema.K_OPENING ? s[5] / 4 : s[5], s[2], s[3], s[5], q); symbols.AddRange(q.Take(n * HBSymbol.STRIDE)); }
        for (int type = 0; type < HBSchema.FURNITURE_TYPES; type++)
        {
            for (int p = 0; p < HBCatalog.Presets(type); p++) for (int k = 0; k < 3; k++) sizes.Add(HBCatalog.PresetSize(type, p, k));
            for (int style = 0; style < HBCatalog.Styles(type); style++) { s[0] = HBSchema.K_FURNITURE; s[1] = type; for (int k = 0; k < 3; k++) s[2 + k] = HBCatalog.SizeOf(type, style, k); s[5] = style; Add(); sizes.Add(HBCatalog.MountOf(type, style, s[4], 2440)); sizes.Add(HBCatalog.Needs(type, style)); }
            for (int k = 0; k < 3; k++) sizes.Add(HBCatalog.Clearance(type, k));
        }
        for (int type = 0; type <= HBSchema.OP_PASSAGE; type++) for (int style = 0; style < HBCatalog.OpeningStyles(type); style++) for (int swing = 0; swing < 4; swing++) { s[0] = HBSchema.K_OPENING; s[1] = type; s[2] = HBCatalog.OpeningSizeOf(type, style, 0); s[3] = 170; s[4] = HBCatalog.OpeningSizeOf(type, style, 1); s[5] = swing + 4 * style; Add(); }
        return (parts.ToArray(), symbols.ToArray(), sizes.ToArray());
    }

    public static string Names() { var r = new System.Text.StringBuilder(); for (int t = 0; t < HBSchema.FURNITURE_TYPES; t++) { r.Append(HBCatalog.Name(t)); for (int i = 0; i < HBCatalog.Styles(t); i++) r.Append(',').Append(HBCatalog.StyleName(t, i)); for (int i = 0; i < HBCatalog.Presets(t); i++) r.Append(';').Append(HBCatalog.PresetName(t, i)); } return r.ToString(); }
}
