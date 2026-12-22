using System.Globalization;
using System.Text;
namespace HouseBuilder;

/// AutoCAD R12 text drawing, the form every CAD program reads. Millimetres.
public class Dxf
{
    readonly StringBuilder e = new(); readonly SortedDictionary<string, int> layers = new();
    static string N(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);
    void G(int c, string v) => e.Append(c).Append('\n').Append(v).Append('\n');
    public void Layer(string n, int colour) => layers[n] = colour;
    void Start(string type, string layer) { if (!layers.ContainsKey(layer)) layers[layer] = 7; G(0, type); G(8, layer); }
    public void Line(string l, double a, double b, double c, double d) { Start("LINE", l); G(10, N(a)); G(20, N(b)); G(30, "0"); G(11, N(c)); G(21, N(d)); G(31, "0"); }
    public void Poly(string l, params double[] p)
    {
        Start("POLYLINE", l); G(66, "1"); G(70, "1"); G(10, "0"); G(20, "0"); G(30, "0");
        for (int i = 0; i < p.Length; i += 2) { G(0, "VERTEX"); G(8, l); G(10, N(p[i])); G(20, N(p[i + 1])); G(30, "0"); }
        G(0, "SEQEND"); G(8, l);
    }
    public void Arc(string l, double x, double y, double r, double fromDeg, double toDeg) { Start("ARC", l); G(10, N(x)); G(20, N(y)); G(30, "0"); G(40, N(r)); G(50, N(fromDeg)); G(51, N(toDeg)); }
    public void Text(string l, double x, double y, double h, string s, double deg = 0) { Start("TEXT", l); G(10, N(x)); G(20, N(y)); G(30, "0"); G(40, N(h)); G(1, s); G(50, N(deg)); G(72, "1"); G(11, N(x)); G(21, N(y)); G(31, "0"); }
    public override string ToString()
    {
        var s = new StringBuilder("0\nSECTION\n2\nHEADER\n9\n$ACADVER\n1\nAC1009\n9\n$INSUNITS\n70\n4\n0\nENDSEC\n0\nSECTION\n2\nTABLES\n");
        s.Append($"0\nTABLE\n2\nLAYER\n70\n{layers.Count}\n"); foreach (var l in layers) s.Append($"0\nLAYER\n2\n{l.Key}\n70\n0\n62\n{l.Value}\n6\nCONTINUOUS\n");
        return s.Append("0\nENDTAB\n0\nENDSEC\n0\nSECTION\n2\nENTITIES\n").Append(e).Append("0\nENDSEC\n0\nEOF\n").ToString();
    }
}
