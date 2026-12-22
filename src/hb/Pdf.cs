using System.Globalization;
using System.Text;
namespace HouseBuilder;

/// Just enough PDF for drawings: lines, filled shapes, arcs and Helvetica. Units are points, y up.
public class Pdf
{
    public class Page { public double W, H; public readonly StringBuilder S = new(); }
    readonly List<Page> pages = new();
    Page p;
    static string N(double v) => Math.Round(v, 2).ToString(CultureInfo.InvariantCulture);
    public Page New(double w = 1224, double h = 792) { p = new Page { W = w, H = h }; pages.Add(p); return p; }
    public int Count => pages.Count;
    public void Colour(double r, double g, double b) => p.S.Append($"{N(r)} {N(g)} {N(b)} RG {N(r)} {N(g)} {N(b)} rg\n");
    public void Pen(double w, string dash = "") => p.S.Append($"{N(w)} w [{dash}] 0 d\n");
    public void Line(double a, double b, double c, double d) => p.S.Append($"{N(a)} {N(b)} m {N(c)} {N(d)} l S\n");
    public void Poly(double[] q, bool fill) { for (int i = 0; i < q.Length; i += 2) p.S.Append($"{N(q[i])} {N(q[i + 1])} {(i == 0 ? "m" : "l")} "); p.S.Append(fill ? "h f\n" : "h S\n"); }
    public void Box(double x, double y, double w, double h, bool fill = false) => p.S.Append($"{N(x)} {N(y)} {N(w)} {N(h)} re {(fill ? "f" : "S")}\n");
    public void Arc(double cx, double cy, double r, double from, double to)
    {
        const int n = 12;
        for (int i = 0; i <= n; i++) { double a = from + (to - from) * i / n; p.S.Append($"{N(cx + r * Math.Cos(a))} {N(cy + r * Math.Sin(a))} {(i == 0 ? "m" : "l")} "); }
        p.S.Append("S\n");
    }
    // Helvetica advance widths, characters 32 to 126, in thousandths
    static readonly int[] Wd = { 278,278,355,556,556,889,667,191,333,333,389,584,278,333,278,278,556,556,556,556,556,556,556,556,556,556,278,278,584,584,584,556,1015,667,667,722,722,667,611,778,722,278,500,667,556,833,722,778,667,778,722,667,611,722,667,944,667,667,611,278,278,278,469,556,333,556,556,500,556,556,278,556,556,222,222,500,222,833,556,556,556,556,333,500,278,556,500,722,500,500,500,334,260,334,584 };
    public static double Width(string s, double size) => s.Sum(c => c >= 32 && c <= 126 ? Wd[c - 32] : 556) * size / 1000;
    /// align: 0 left, 0.5 centred, 1 right. angle in radians.
    public void Text(double x, double y, double size, string s, double align = 0, double angle = 0, bool bold = false)
    {
        double w = Width(s, size) * (bold ? 1.06 : 1) * align, c = Math.Cos(angle), n = Math.Sin(angle);
        var e = new StringBuilder(); foreach (char ch in s) e.Append(ch is '(' or ')' or '\\' ? "\\" + ch : ch > 126 ? $"\\{Convert.ToString(ch < 256 ? ch : '?', 8)}" : ch.ToString());
        p.S.Append($"BT /{(bold ? "F2" : "F1")} {N(size)} Tf {c.ToString("F5", CultureInfo.InvariantCulture)} {n.ToString("F5", CultureInfo.InvariantCulture)} {(-n).ToString("F5", CultureInfo.InvariantCulture)} {c.ToString("F5", CultureInfo.InvariantCulture)} {N(x - w * c)} {N(y - w * n)} Tm ({e}) Tj ET\n");
    }
    /// Runs once per page at the end, for sheet numbers.
    public void Each(Action<int, int> draw) { for (int i = 0; i < pages.Count; i++) { p = pages[i]; draw(i + 1, pages.Count); } }

    public byte[] Bytes()
    {
        var o = new MemoryStream(); var at = new List<long>();
        void W(string s) { var b = Encoding.Latin1.GetBytes(s); o.Write(b); }
        void Obj(string s) { at.Add(o.Position); W($"{at.Count} 0 obj\n{s}\nendobj\n"); }
        W("%PDF-1.4\n");
        Obj("<< /Type /Catalog /Pages 2 0 R >>");
        Obj($"<< /Type /Pages /Count {pages.Count} /Kids [{string.Join(" ", pages.Select((_, i) => $"{5 + i * 2} 0 R"))}] >>");
        Obj("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");
        Obj("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>");
        foreach (var q in pages)
        {
            Obj($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {N(q.W)} {N(q.H)}] /Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {at.Count + 2} 0 R >>");
            Obj($"<< /Length {Encoding.Latin1.GetByteCount(q.S.ToString())} >>\nstream\n{q.S}endstream");
        }
        long x = o.Position;
        W($"xref\n0 {at.Count + 1}\n0000000000 65535 f \n"); foreach (var a in at) W($"{a:D10} 00000 n \n");
        W($"trailer << /Size {at.Count + 1} /Root 1 0 R >>\nstartxref\n{x}\n%%EOF\n");
        return o.ToArray();
    }
}
