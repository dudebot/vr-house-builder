using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
namespace HouseBuilder;

/// Everything a framer might be sent: plan.pdf, plan.dxf, panels.pdf, panels.btlx, cutlist.csv, stock.csv.
public class Export
{
    public const string Warning = "NOT ENGINEERED - NOT FOR CONSTRUCTION WITHOUT REVIEW BY A QUALIFIED PROFESSIONAL";
    readonly int[] t; readonly string name; readonly List<FramedWall> walls;
    readonly CultureInfo C = CultureInfo.InvariantCulture;
    public Export(int[] table, string title) { t = table; name = title; walls = Framing.All(t); }

    IEnumerable<int> Of(int kind, int level = 0) { for (int i = 0; i < HBStore.Count(t); i++) { int o = HBStore.At(i); if (t[o + 1] == kind && (level == 0 || t[o + 2] == level)) yield return o; } }
    static string Both(double mm) => $"{Framing.Feet(mm)} ({Math.Round(mm)})";
    string Word(int o, int field) => HBSchema.EnumNames(t[o + 1], field).Split(',')[t[o + field]];

    public void All(string dir)
    {
        // work everything out first: a house that cannot be exported must not leave half a set behind
        var (stock, cutting) = Stock();
        var files = new (string, byte[])[] { ("plan.pdf", Plan()), ("plan.dxf", Encoding.ASCII.GetBytes(DxfPlan())), ("panels.pdf", PanelBook()), ("panels.btlx", Btlx()), ("cutlist.csv", Encoding.UTF8.GetBytes(CutList())), ("stock.csv", Encoding.UTF8.GetBytes(stock)), ("cutting.csv", Encoding.UTF8.GetBytes(cutting)) };
        Directory.CreateDirectory(dir);
        foreach (var (f, b) in files) { File.WriteAllBytes(Path.Combine(dir, f), b); Console.WriteLine($"  {f,-14}{b.Length,9} bytes"); }
        int panels = walls.Sum(w => w.Panels.Count), members = walls.Sum(w => w.Panels.Sum(p => p.Members.Count));
        Console.WriteLine($"  {walls.Count} walls, {panels} panels, {members} members");
        foreach (var w in walls.Where(w => w.Problem != 0)) Console.WriteLine($"  check {w.Name}: {Framing.ProblemText(w.Problem)}");
        Console.WriteLine("  " + Warning);
    }

    // ---- geometry shared by the plan drawings ----
    record struct Seg(double X, double Y, double Ux, double Uy, double Len, double Half)
    {
        public (double, double) At(double s, double off) => (X + Ux * s - Uy * off, Y + Uy * s + Ux * off);
    }
    Seg SegOf(int o)
    {
        double len = HBStore.WallLength(t, o), x = t[o + 3], y = t[o + 4];
        return new Seg(x, y, (t[o + 5] - x) / len, (t[o + 6] - y) / len, len, t[o + HBSchema.W_THICK] / 2.0);
    }
    int[] Openings(int wall) { var l = new int[64]; int n = HBGeom.WallOpenings(t, wall, l); return l[..n]; }
    static double[] Quad(Seg s, double a, double b, double h0, double h1) { var p = new[] { s.At(a, h0), s.At(b, h0), s.At(b, h1), s.At(a, h1) }; return p.SelectMany(q => new[] { q.Item1, q.Item2 }).ToArray(); }

    /// Marks to dimension along one side of the plan: every wall line that meets it and every opening edge in it.
    List<List<double>> Chains(int level, bool alongX, bool far, double lo, double hi, double side)
    {
        var wallsAt = new SortedSet<double> { lo, hi }; var opens = new SortedSet<double> { lo, hi };
        foreach (int o in Of(HBSchema.K_WALL, level))
        {
            var s = SegOf(o); int a = alongX ? 0 : 1; double p0 = alongX ? t[o + 4] : t[o + 3], p1 = alongX ? t[o + 6] : t[o + 5], q0 = t[o + 3 + a], q1 = t[o + 5 + a];
            if (Math.Abs(p0 - p1) < 1 && Math.Abs(p0 - side) < 5) foreach (int p in Openings(t[o])) for (int e = 0; e < 2; e++) opens.Add(Math.Round(q0 + (q1 > q0 ? 1 : -1) * (t[p + 4] + e * t[p + 5])));
            else if (Math.Abs(q0 - q1) < 1 && (Math.Abs(p0 - side) < 5 || Math.Abs(p1 - side) < 5 || alongX == !far && false)) wallsAt.Add(q0);
        }
        // walls that do not reach this side are placed from the near side (south and west) only
        if (!far) foreach (int o in Of(HBSchema.K_WALL, level)) { double q0 = alongX ? t[o + 3] : t[o + 4], q1 = alongX ? t[o + 5] : t[o + 6]; if (Math.Abs(q0 - q1) < 1) wallsAt.Add(q0); }
        var r = new List<List<double>>(); if (opens.Count > 2) r.Add(opens.ToList()); if (wallsAt.Count > 2) r.Add(wallsAt.ToList()); r.Add(new() { lo, hi });
        return r;
    }

    (double x0, double y0, double x1, double y1) Bounds(int level = 0)
    {
        var xs = Of(HBSchema.K_WALL, level).SelectMany(o => new double[] { t[o + 3], t[o + 5] }).ToList(); var ys = Of(HBSchema.K_WALL, level).SelectMany(o => new double[] { t[o + 4], t[o + 6] }).ToList();
        if (xs.Count == 0 && level != 0) return Bounds();
        if (xs.Count == 0) throw new FormatException("nothing to export: the layout has no walls");
        return (xs.Min(), ys.Min(), xs.Max(), ys.Max());
    }

    static readonly (double mm, string text)[] Scales = { (24, "1/2\" = 1'-0\"  (1:24)"), (48, "1/4\" = 1'-0\"  (1:48)"), (64, "3/16\" = 1'-0\"  (1:64)"), (96, "1/8\" = 1'-0\"  (1:96)"), (192, "1/16\" = 1'-0\"  (1:192)"), (384, "1/32\" = 1'-0\"  (1:384)") };

    void Frame(Pdf d, string title, string note)
    {
        d.Colour(0, 0, 0); d.Pen(1); d.Box(24, 24, 1176, 744); d.Line(24, 60, 1200, 60);
        d.Text(34, 38, 13, $"{name}   {title}", bold: true); d.Text(900, 38, 9, note, 1);
        d.Colour(0.75, 0.05, 0.05); d.Text(612, 753, 10, Warning, 0.5, bold: true); d.Colour(0, 0, 0);
    }

    byte[] Plan()
    {
        var d = new Pdf(); var (x0, y0, x1, y1) = Bounds(); int num = 0;
        foreach (int l in Framing.Levels(t))
        {
            num++; d.New();
            var (den, stext) = Scales.First(q => q.mm == 384 || ((x1 - x0) / 25.4 * 72 / q.mm < 900 && (y1 - y0) / 25.4 * 72 / q.mm < 510));
            double k = 72 / 25.4 / den, ox = 612 - (x0 + x1) / 2 * k, oy = 405 - (y0 + y1) / 2 * k;
            double X(double v) => ox + v * k; double Y(double v) => oy + v * k;
            double[] P(double[] q) { var r = new double[q.Length]; for (int i = 0; i < q.Length; i += 2) { r[i] = X(q[i]); r[i + 1] = Y(q[i + 1]); } return r; }
            Frame(d, $"Level {num} floor plan", $"Scale {stext} on 17 x 11 in.  Dimensions to wall centre lines and opening edges, feet-inches (mm).");
            // furniture and stairs, light
            d.Pen(0.4); d.Colour(0.6, 0.6, 0.6);
            foreach (int o in Of(HBSchema.K_FURNITURE, t[l]))
            {
                double c = HBStore.Cos(t[o + 5]), s = HBStore.Sin(t[o + 5]), h = t[o + 8] / 2.0; var g = new Seg(t[o + 3] - c * h, t[o + 4] - s * h, c, s, 2 * h, 0);
                d.Poly(P(Quad(g, 0, 2 * h, -t[o + 7] / 2.0, t[o + 7] / 2.0)), false); d.Text(X(t[o + 3]), Y(t[o + 4]) - 2, 5.5, Word(o, HBSchema.U_TYPE), 0.5);
            }
            foreach (int o in Of(HBSchema.K_STAIR))
            {
                int up = HBGeom.LevelAbove(t, t[o + 2]); bool from = t[o + 2] == t[l]; if (!from && !(up >= 0 && t[up] == t[l])) continue;
                double c = HBStore.Cos(t[o + 5]), s = HBStore.Sin(t[o + 5]); int n = t[o + 8] - 1; var g = new Seg(t[o + 3], t[o + 4], c, s, t[o + 7], 0); double w = t[o + 6] / 2.0;
                for (int i = 0; i < n; i++) d.Poly(P(Quad(g, g.Len * i / n, g.Len * (i + 1) / n, -w, w)), false);
                var (ax, ay) = g.At(200, 0); d.Text(X(ax), Y(ay) + 2, 6, from ? $"UP {t[o + 8]} R" : "DN", 0.5);
            }
            foreach (int o in Of(HBSchema.K_FLOOR, t[l])) if (t[o + HBSchema.FL_TYPE] == HBSchema.FLOOR_VOID) { d.Pen(0.5, "4 3"); d.Box(X(t[o + 3]), Y(t[o + 4]), (t[o + 5] - t[o + 3]) * k, (t[o + 6] - t[o + 4]) * k); }
            // walls
            d.Pen(0.6); d.Colour(0.15, 0.15, 0.15);
            foreach (var w in walls.Where(w => w.Level == t[l]))
            {
                var s = SegOf(w.Offset); double from = -s.Half; var ops = Openings(w.Id);
                foreach (int p in ops) { if (t[p + 4] > from) d.Poly(P(Quad(s, from, t[p + 4], -s.Half, s.Half)), true); from = t[p + 4] + t[p + 5]; }
                if (s.Len + s.Half > from) d.Poly(P(Quad(s, from, s.Len + s.Half, -s.Half, s.Half)), true);
            }
            foreach (var w in walls.Where(w => w.Level == t[l]))
            {
                var s = SegOf(w.Offset);
                foreach (int p in Openings(w.Id))
                {
                    double a = t[p + 4], b = a + t[p + 5]; int type = t[p + HBSchema.O_TYPE]; d.Colour(0.1, 0.3, 0.6); d.Pen(0.6);
                    if (type == HBSchema.OP_WINDOW) { d.Poly(P(Quad(s, a, b, -s.Half, s.Half)), false); d.Poly(P(Quad(s, a, b, -10, 10)), false); }
                    else if (type != HBSchema.OP_PASSAGE)
                    {
                        bool atEnd = t[p + HBSchema.O_HINGE] == 1; var h = s.At(atEnd ? b : a, s.Half); double dir = Math.Atan2(s.Uy, s.Ux) + (atEnd ? Math.PI : 0), turn = atEnd ? -Math.PI / 2 : Math.PI / 2, r = b - a;
                        d.Line(X(h.Item1), Y(h.Item2), X(h.Item1 + r * Math.Cos(dir + turn)), Y(h.Item2 + r * Math.Sin(dir + turn))); d.Arc(X(h.Item1), Y(h.Item2), r * k, dir, dir + turn);
                    }
                    var m = s.At((a + b) / 2, -s.Half - 170); d.Colour(0.1, 0.3, 0.6); d.Text(X(m.Item1), Y(m.Item2) - 2, 5.5, "#" + t[p], 0.5);
                }
                d.Colour(0.45, 0.1, 0.45); var q = s.At(s.Len * 0.5, s.Half + 60); double ang = Math.Atan2(s.Uy, s.Ux); if (ang > 1.6 || ang <= -1.5) { ang += Math.PI; q = s.At(s.Len * 0.5, s.Half + 60 + 6 / k); }
                bool square = Math.Abs(s.Ux) < 1e-9 || Math.Abs(s.Uy) < 1e-9; d.Text(X(q.Item1), Y(q.Item2), 5.5, w.Name[3..] + (square ? "" : " " + Both(s.Len)), 0.5, ang);
            }
            // dimension strings on the four sides of this level
            d.Colour(0, 0, 0); var (bx0, by0, bx1, by1) = Bounds(t[l]);
            for (int side = 0; side < 4; side++)
            {
                bool alongX = side < 2, far = side % 2 == 1; double lo = alongX ? bx0 : by0, hi = alongX ? bx1 : by1, pos = alongX ? (far ? by1 : by0) : (far ? bx1 : bx0); double off = 38;
                foreach (var chain in Chains(t[l], alongX, far, lo, hi, pos))
                {
                    double at = (alongX ? Y(pos) : X(pos)) + (far ? off : -off); d.Pen(0.4); double last = -1e9; int tier = 0;
                    void L(double a, double b, double c, double e) { if (alongX) d.Line(a, b, c, e); else d.Line(b, a, e, c); }
                    double T(double v) => alongX ? X(v) : Y(v);
                    L(T(chain[0]), at, T(chain[^1]), at);
                    foreach (double v in chain) { L(T(v), at - 3, T(v), at + 3); L(T(v) - 2, at - 2, T(v) + 2, at + 2); }
                    for (int i = 0; i + 1 < chain.Count; i++)
                    {
                        double mid = (T(chain[i]) + T(chain[i + 1])) / 2, room = T(chain[i + 1]) - T(chain[i]); string s = Both(chain[i + 1] - chain[i]); double w = Pdf.Width(s, 5.5);
                        tier = w > room - 2 && mid - w / 2 < last ? (tier + 1) % 2 : 0; last = mid + w / 2 + 2;
                        double lift = 3 + tier * 6.5;
                        if (alongX) d.Text(mid, at + lift, 5.5, s, 0.5); else d.Text(at - lift, mid, 5.5, s, 0.5, Math.PI / 2);
                    }
                    off += 24;
                }
            }
        }
        // schedules: everything needed to redraw the plan without scaling it
        var rows = new List<string[]> { new[] { "Wall", "Role", "From x, y", "To x, y", "Length", "Height", "Thickness", "Studs" } };
        foreach (var w in walls) { int o = w.Offset; rows.Add(new[] { w.Name, Word(o, HBSchema.W_ROLE), $"{t[o + 3]}, {t[o + 4]}", $"{t[o + 5]}, {t[o + 6]}", Both(HBStore.WallLength(t, o)), Both(t[o + 7]), t[o + 8] + " mm", w.Panels[0].Depth > 100 ? "2x6 @ 16\" o.c." : "2x4 @ 16\" o.c." }); }
        Table(d, "Wall schedule", "Coordinates in mm from the plan origin, x east, y north, to wall centre lines.", rows, new double[] { 34, 110, 180, 290, 400, 540, 680, 780 });
        rows = new() { new[] { "Opening", "Type", "Wall", "From wall start", "Width", "Height", "Sill above floor", "Placeholder header" } };
        foreach (int o in Of(HBSchema.K_OPENING)) rows.Add(new[] { "#" + t[o], Word(o, HBSchema.O_TYPE), walls.First(w => w.Id == t[o + 3]).Name, Both(t[o + 4]), Both(t[o + 5]), Both(t[o + 6]), Both(t[o + 7]), HeaderText(t[o]) });
        Table(d, "Opening schedule", "Rough opening sizes: the framing leaves exactly this hole.", rows, new double[] { 34, 100, 180, 260, 390, 520, 650, 800 });
        d.Each((i, n) => { d.Text(1190, 38, 9, $"Sheet {i} of {n}", 1); });
        return d.Bytes();
    }

    // what the panels really got, not what the width alone would ask for
    string HeaderText(int opening) { var h = walls.SelectMany(w => w.Panels).SelectMany(p => p.Members).FirstOrDefault(m => m.Opening == opening && m.Role == HBFrame.R_HEADER); return h == null ? "none fits" : $"{h.Plies} x {h.Lumber}, {h.Face} mm deep{(h.Rip == "" ? "" : ", ripped")}"; }

    void Table(Pdf d, string title, string note, List<string[]> rows, double[] cols)
    {
        double y = 0;
        for (int i = 1; i < rows.Count; i++)
        {
            if (i == 1 || y < 80) { d.New(); Frame(d, title, note); y = 725; for (int c = 0; c < cols.Length; c++) d.Text(cols[c], y, 8.5, rows[0][c], bold: true); d.Pen(0.5); d.Line(30, y - 4, 1194, y - 4); y -= 15; }
            for (int c = 0; c < cols.Length; c++) d.Text(cols[c], y, 8, rows[i][c]); y -= 12;
        }
    }

    string DxfPlan()
    {
        var d = new Dxf(); foreach (var (l, c) in new[] { ("WALLS", 7), ("OPENINGS", 5), ("FURNITURE", 8), ("STAIRS", 8), ("DIMENSIONS", 3), ("NOTES", 1), ("ELECTRICAL", 6), ("PLUMBING", 4), ("PANEL_SEAMS", 2) }) d.Layer(l, c);
        var (x0, y0, x1, y1) = Bounds(); double shift = 0; int num = 0;
        foreach (int l in Framing.Levels(t))
        {
            num++; double S = shift; double[] Mv(double[] q) => q.Select((v, i) => i % 2 == 0 ? v + S : v).ToArray();
            d.Text("NOTES", S + (x0 + x1) / 2, y1 + 3200, 250, $"{name} - LEVEL {num}"); d.Text("NOTES", S + (x0 + x1) / 2, y1 + 2850, 150, Warning);
            foreach (var w in walls.Where(w => w.Level == t[l]))
            {
                var s = SegOf(w.Offset); double from = -s.Half; var ops = Openings(w.Id);
                foreach (int p in ops)
                {
                    double a = t[p + 4], b = a + t[p + 5]; if (a > from) d.Poly("WALLS", Mv(Quad(s, from, a, -s.Half, s.Half))); from = b;
                    int type = t[p + HBSchema.O_TYPE];
                    if (type == HBSchema.OP_WINDOW) { var g = Mv(Quad(s, a, b, 0, 0)); d.Line("OPENINGS", g[0], g[1], g[2], g[3]); d.Poly("OPENINGS", Mv(Quad(s, a, b, -s.Half, s.Half))); }
                    else if (type != HBSchema.OP_PASSAGE) { bool e = t[p + HBSchema.O_HINGE] == 1; var h = s.At(e ? b : a, s.Half); double dir = Math.Atan2(s.Uy, s.Ux) * 180 / Math.PI + (e ? 180 : 0), end = dir + (e ? -90 : 90), r = b - a; d.Line("OPENINGS", h.Item1 + S, h.Item2, h.Item1 + S + r * Math.Cos(end * Math.PI / 180), h.Item2 + r * Math.Sin(end * Math.PI / 180)); d.Arc("OPENINGS", h.Item1 + S, h.Item2, r, ((e ? end : dir) + 720) % 360, ((e ? dir : end) + 720) % 360); }
                    var m = s.At((a + b) / 2, -s.Half - 150); d.Text("OPENINGS", m.Item1 + S, m.Item2, 90, $"#{t[p]} {t[p + 5]}x{t[p + 6]}", Math.Atan2(s.Uy, s.Ux) * 180 / Math.PI);
                }
                if (s.Len + s.Half > from) d.Poly("WALLS", Mv(Quad(s, from, s.Len + s.Half, -s.Half, s.Half)));
                var q = s.At(s.Len / 2, s.Half + 60); d.Text("NOTES", q.Item1 + S, q.Item2, 90, $"{w.Name} L={Math.Round(s.Len)}", Math.Atan2(s.Uy, s.Ux) * 180 / Math.PI);
                foreach (var p in w.Panels.Skip(1)) { var g = Mv(Quad(s, p.From, p.From, -s.Half - 80, s.Half + 80)); d.Line("PANEL_SEAMS", g[0], g[1], g[4], g[5]); }
            }
            foreach (int o in Of(HBSchema.K_FURNITURE, t[l])) { double c = HBStore.Cos(t[o + 5]), s = HBStore.Sin(t[o + 5]), h = t[o + 8] / 2.0; d.Poly("FURNITURE", Mv(Quad(new Seg(t[o + 3] - c * h, t[o + 4] - s * h, c, s, 2 * h, 0), 0, 2 * h, -t[o + 7] / 2.0, t[o + 7] / 2.0))); d.Text("FURNITURE", t[o + 3] + S, t[o + 4], 90, Word(o, HBSchema.U_TYPE)); }
            foreach (int o in Of(HBSchema.K_STAIR, t[l])) { double c = HBStore.Cos(t[o + 5]), s = HBStore.Sin(t[o + 5]); int n = t[o + 8] - 1; for (int i = 0; i < n; i++) d.Poly("STAIRS", Mv(Quad(new Seg(t[o + 3], t[o + 4], c, s, t[o + 7], 0), (double)t[o + 7] * i / n, (double)t[o + 7] * (i + 1) / n, -t[o + 6] / 2.0, t[o + 6] / 2.0))); }
            foreach (int kind in new[] { HBSchema.K_ELECTRICAL, HBSchema.K_PLUMBING }) foreach (int o in Of(kind, t[l]))
                { string la = kind == HBSchema.K_ELECTRICAL ? "ELECTRICAL" : "PLUMBING"; if (kind == HBSchema.K_ELECTRICAL && t[o + 9] != 0) d.Text(la, t[o + 3] + S, t[o + 4], 70, Word(o, HBSchema.R_TYPE)); else if (t[o + 3] != t[o + 6] || t[o + 4] != t[o + 7]) d.Line(la, t[o + 3] + S, t[o + 4], t[o + 6] + S, t[o + 7]); }
            var (bx0, by0, bx1, by1) = Bounds(t[l]);
            for (int side = 0; side < 4; side++)
            {
                bool alongX = side < 2, far = side % 2 == 1; double pos = alongX ? (far ? by1 : by0) : (far ? bx1 : bx0), off = 600;
                foreach (var ch in Chains(t[l], alongX, far, alongX ? bx0 : by0, alongX ? bx1 : by1, pos))
                {
                    double at = pos + (far ? off : -off); void L(double a, double b, double c, double e) { if (alongX) d.Line("DIMENSIONS", a + S, b, c + S, e); else d.Line("DIMENSIONS", b + S, a, e + S, c); }
                    L(ch[0], at, ch[^1], at); foreach (double v in ch) L(v, at - 60, v, at + 60);
                    for (int i = 0; i + 1 < ch.Count; i++) { double m = (ch[i] + ch[i + 1]) / 2; string s = Math.Round(ch[i + 1] - ch[i]).ToString(C); if (alongX) d.Text("DIMENSIONS", m + S, at + 40, 90, s); else d.Text("DIMENSIONS", at - 40 + S, m, 90, s, 90); }
                    off += 450;
                }
            }
            shift += x1 - x0 + 8000;
        }
        return d.ToString();
    }

    // Pieces to cut: members that are the same piece of wood count together. A header is several plies.
    record Cut(string Lumber, int Len, string Role, int Qty, string Rip, int Across, int Through);
    static IEnumerable<Cut> Cuts(IEnumerable<Member> ms) => ms.GroupBy(m => (m.Lumber, m.Len, m.Role_, m.Rip, m.Face, Through: m.Role == HBFrame.R_HEADER ? HBFrame.PLY : m.Depth)).Select(g => new Cut(g.Key.Lumber, g.Key.Len, g.Key.Role_, g.Sum(m => m.Plies), g.Key.Rip, g.Key.Face, g.Key.Through)).OrderBy(c => c.Lumber.Length).ThenBy(c => c.Lumber).ThenByDescending(c => c.Len).ThenBy(c => c.Role);

    byte[] PanelBook()
    {
        var d = new Pdf();
        foreach (var w in walls) foreach (var p in w.Panels)
        {
            d.New(); Frame(d, $"Panel {p.Name}", $"Wall #{w.Id}. Seen from the left side of the wall as drawn. Cap plate shown; it laps the seams and goes on after the panels stand.");
            double k = Math.Min(700.0 / p.Length, 480.0 / p.Height), ox = 90, oy = 170; double X(double v) => ox + (v - p.From) * k; double Y(double v) => oy + v * k;
            // cap plates belong to the panel they start on, but every panel shows the caps that lie on it
            foreach (var m in p.Members.Where(m => m.Role != HBFrame.R_CAP).Concat(w.Panels.SelectMany(q => q.Members).Where(m => m.Role == HBFrame.R_CAP)))
            {
                double wx = m.Lying ? m.Len : m.Face, hz = m.Lying ? m.Face : m.Len; var c = m.Role switch { HBFrame.R_HEADER => (0.93, 0.75, 0.45), HBFrame.R_KING or HBFrame.R_JACK => (0.80, 0.88, 0.70), HBFrame.R_CRIPPLE or HBFrame.R_SILL or HBFrame.R_FLAT => (0.80, 0.86, 0.95), HBFrame.R_BACKER => (0.92, 0.80, 0.90), _ => (0.96, 0.92, 0.82) };
                // the cap plate may run past this panel; show the part over it
                double a = Math.Max(m.X, p.From), b = Math.Min(m.X + wx, p.To); if (b <= a) continue;
                d.Colour(c.Item1, c.Item2, c.Item3); d.Box(X(a), Y(m.Z), (b - a) * k, hz * k, true); d.Colour(0, 0, 0); d.Pen(0.4); d.Box(X(a), Y(m.Z), (b - a) * k, hz * k);
            }
            // running dimensions to the near face of every upright, and the overall sizes
            var marks = p.Members.Where(m => !m.Lying).Select(m => m.X).Distinct().OrderBy(v => v).ToList(); d.Pen(0.3); double last = -99; int tier = 0;
            foreach (int v in marks) { double at = X(v); tier = at - last < 7 ? (tier + 1) % 3 : 0; last = at; d.Line(at, oy - 2, at, oy - 8 - tier * 30); d.Text(at + 2, oy - 10 - tier * 30, 5, Framing.Feet(v - p.From), 1, Math.PI / 2); }
            d.Pen(0.5); double yb = oy - 102; d.Line(X(p.From), yb, X(p.To), yb); d.Line(X(p.From), yb - 4, X(p.From), yb + 4); d.Line(X(p.To), yb - 4, X(p.To), yb + 4); d.Text((X(p.From) + X(p.To)) / 2, yb + 3, 8, Both(p.Length), 0.5);
            d.Line(ox - 25, Y(0), ox - 25, Y(p.Height)); d.Text(ox - 29, (Y(0) + Y(p.Height)) / 2, 8, Both(p.Height), 0.5, Math.PI / 2);
            double y = 715; d.Text(830, y, 9, "Cut list", bold: true); y -= 14; d.Text(830, y, 7.5, "Qty", bold: true); d.Text(860, y, 7.5, "Lumber", bold: true); d.Text(905, y, 7.5, "Length", bold: true); d.Text(1030, y, 7.5, "Use", bold: true); y -= 11;
            foreach (var c in Cuts(p.Members)) { d.Text(830, y, 7.5, c.Qty.ToString()); d.Text(860, y, 7.5, c.Lumber); d.Text(905, y, 7.5, Both(c.Len)); d.Text(1030, y, 7.5, c.Role + (c.Rip == "" ? "" : ", " + c.Rip)); y -= 10; }
            y -= 8; foreach (int op in p.Members.Where(m => m.Opening > 0).Select(m => m.Opening).Distinct()) { int o = HBStore.Find(t, op); d.Text(830, y, 7.5, $"Opening #{op} {Word(o, HBSchema.O_TYPE)}: {t[o + 5]} x {t[o + 6]} mm, sill {t[o + 7]}"); y -= 10; }
            if (w.Problem != 0) { d.Colour(0.75, 0.05, 0.05); d.Text(830, y - 6, 7.5, "Check: " + Framing.ProblemText(w.Problem)); d.Colour(0, 0, 0); }
        }
        d.Each((i, n) => d.Text(1190, 38, 9, $"Sheet {i} of {n}", 1));
        return d.Bytes();
    }

    string CutList()
    {
        var s = new StringBuilder($"# {Warning}\npanel,wall_id,lumber,use,length_mm,length_ft_in,quantity,width_mm,thickness_mm,note\n");
        foreach (var w in walls) foreach (var p in w.Panels) foreach (var c in Cuts(p.Members)) s.Append($"{p.Name},{w.Id},{c.Lumber},{c.Role},{c.Len},\"{Framing.Feet(c.Len).Replace("\"", "\"\"")}\",{c.Qty},{c.Across},{c.Through},{c.Rip}\n");
        return s.ToString();
    }

    /// Boards to buy and how to cut them: longest pieces first, each into the first board with room, 3 mm lost per cut.
    (string stock, string cutting) Stock()
    {
        int[] stock = { 2438, 3048, 3658, 4267, 4877 };
        var s = new StringBuilder($"# {Warning}\nlumber,board_mm,board_ft,boards,offcut_percent\n"); var c = new StringBuilder($"# {Warning}\nlumber,board,board_mm,cuts_mm\n");
        foreach (var g in walls.SelectMany(w => w.Panels).SelectMany(p => p.Members).GroupBy(m => m.Lumber).OrderBy(g => g.Key.Length).ThenBy(g => g.Key))
        {
            var boards = new List<List<int>>(); int Used(List<int> b) => b.Sum() + 3 * (b.Count - 1);
            foreach (int len in g.SelectMany(m => Enumerable.Repeat(m.Len, m.Plies)).OrderByDescending(v => v))
            {
                if (len > stock[^1]) throw new FormatException($"a {g.Key} piece of {len} mm is longer than any board");
                var b = boards.FirstOrDefault(b => Used(b) + 3 + len <= stock[^1]);
                if (b == null) boards.Add(new() { len }); else b.Add(len);
            }
            foreach (var b in boards.GroupBy(b => stock.First(q => q >= Used(b))).OrderBy(b => b.Key)) s.Append($"{g.Key},{b.Key},{Math.Round(b.Key / 304.8)},{b.Count()},{(100.0 * (1 - b.Sum(x => x.Sum()) / (double)(b.Count() * b.Key))).ToString("F1", C)}\n");
            int n = 0; foreach (var b in boards) c.Append($"{g.Key},{++n},{stock.First(q => q >= Used(b))},{string.Join(" ", b)}\n");
        }
        return (s.ToString(), c.ToString());
    }

    /// BTLx 2.3.1: one Part per kind of piece per panel, with a placement for every copy.
    /// A part's own axes: x along the grain (Length), y across (Width), z through (Height).
    byte[] Btlx()
    {
        const string ns = "https://www.design2machine.com"; var ms = new MemoryStream();
        using (var x = XmlWriter.Create(ms, new XmlWriterSettings { Indent = true, Encoding = new UTF8Encoding(false) }))
        {
            string N(double v) => Math.Round(v, 4).ToString("0.####", C);
            x.WriteStartElement("BTLx", ns); x.WriteAttributeString("Version", "2.3.1"); x.WriteAttributeString("Language", "en");
            x.WriteStartElement("FileHistory", ns); x.WriteStartElement("InitialExportProgram", ns); x.WriteAttributeString("ProgramName", "vr-house-builder"); x.WriteAttributeString("Comment", Warning); x.WriteEndElement(); x.WriteEndElement();
            x.WriteStartElement("Project", ns); x.WriteAttributeString("Name", name); x.WriteAttributeString("Comment", Warning);
            x.WriteStartElement("Parts", ns); int num = 0;
            foreach (var w in walls) foreach (var p in w.Panels) foreach (var g in p.Members.GroupBy(m => (m.Role, m.Len, m.Face, m.Depth, m.Lying)))
            {
                num++; var s = SegOf(w.Offset); double z = HBGeom.Elevation(t, w.Level); var places = new List<double[]>(); bool header = g.Key.Role == HBFrame.R_HEADER;
                foreach (var m in g) for (int ply = 0; ply < m.Plies; ply++)
                {
                    // upright: x up, y along the wall, z to the left of it. lying: x along, y up, z to the right.
                    double half = m.Depth / 2.0; var o = m.Lying ? s.At(m.X, half - (header ? ply * HBFrame.PLY : 0)) : s.At(m.X, -half);
                    places.Add(m.Lying ? new[] { o.Item1, o.Item2, z + m.Z, s.Ux, s.Uy, 0, 0, 0, 1 } : new[] { o.Item1, o.Item2, z + m.Z, 0, 0, 1, s.Ux, s.Uy, 0 });
                }
                x.WriteStartElement("Part", ns);
                foreach (var (a, v) in new[] { ("Count", places.Count.ToString()), ("Length", N(g.Key.Len)), ("Width", N(g.Key.Face)), ("Height", N(header ? HBFrame.PLY : g.Key.Depth)), ("SingleMemberNumber", num.ToString()), ("Designation", HBFrame.RoleName(g.Key.Role)), ("Storey", w.Name[..2]), ("Group", w.Name), ("Material", g.First().Lumber + " softwood"), ("ElementNumber", p.Name) }) x.WriteAttributeString(a, v);
                x.WriteStartElement("Transformations", ns); int copy = 0;
                foreach (var q in places)
                {
                    x.WriteStartElement("Transformation", ns); x.WriteAttributeString("GUID", "{" + new Guid(MD5.HashData(Encoding.UTF8.GetBytes($"{name}/{p.Name}/{num}/{copy++}"))).ToString().ToUpperInvariant() + "}");
                    x.WriteStartElement("Position", ns);
                    foreach (var (e, i) in new[] { ("ReferencePoint", 0), ("XVector", 3), ("YVector", 6) }) { x.WriteStartElement(e, ns); x.WriteAttributeString("X", N(q[i])); x.WriteAttributeString("Y", N(q[i + 1])); x.WriteAttributeString("Z", N(q[i + 2])); x.WriteEndElement(); }
                    x.WriteEndElement(); x.WriteEndElement();
                }
                x.WriteEndElement(); x.WriteEndElement();
            }
            x.WriteEndElement(); x.WriteEndElement(); x.WriteEndElement();
        }
        return ms.ToArray();
    }
}
