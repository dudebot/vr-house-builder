using System.Text;
using System.Text.Json;
namespace HouseBuilder;

/// The JSON form. Names come from HBSchema, so C#, the browser and the file can not drift apart.
public static class LayoutJson
{
    public const string Format = "vr-house-layout";
    public const int Capacity = 2000;

    public static string Write(int[] t, string name)
    {
        var s = new StringBuilder();
        s.Append("{\n  \"format\": \"" + Format + "\",\n  \"version\": 1,\n  \"units\": \"mm\",\n  \"name\": " + JsonSerializer.Serialize(name) + ",\n");
        s.Append($"  \"grid\": {{ \"kind\": \"{(t[HBSchema.GRID_KIND] == HBGrid.HEX ? "hex" : "square")}\", \"size\": {t[HBSchema.GRID_SIZE]} }},\n");
        if (t[HBSchema.NORTH] != 0) s.Append($"  \"north\": {t[HBSchema.NORTH]},\n");
        if (t[HBSchema.WANTS] != 0) s.Append($"  \"services\": {t[HBSchema.WANTS]},\n");
        for (int k = 1; k < HBSchema.KINDS; k++)
        {
            s.Append($"  \"{HBSchema.KindName(k)}\": [");
            var names = HBSchema.FieldNames(k).Split(',');
            bool first = true;
            for (int i = 0; i < HBStore.Count(t); i++)
            {
                int o = HBStore.At(i);
                if (t[o + HBSchema.KIND] != k) continue;
                s.Append(first ? "\n    { " : ",\n    { "); first = false;
                s.Append($"\"id\": {t[o]}");
                if (k != HBSchema.K_LEVEL) s.Append($", \"level\": {t[o + HBSchema.LEVEL]}");
                for (int f = 0; f < names.Length; f++)
                {
                    var words = HBSchema.EnumNames(k, HBSchema.F + f);
                    int v = t[o + HBSchema.F + f];
                    if (v == 0 && HBSchema.Optional(k, HBSchema.F + f)) continue;
                    s.Append($", \"{names[f]}\": ").Append(words == "" ? v.ToString() : "\"" + words.Split(',')[v] + "\"");
                }
                if (t[o + HBSchema.R_AUTO] == 1 && k >= HBSchema.K_FURNITURE) s.Append(", \"auto\": 1"); // drawn by HBServices
                s.Append(" }");
            }
            s.Append(first ? "]" : "\n  ]").Append(k < HBSchema.KINDS - 1 ? ",\n" : "\n");
        }
        return s.Append("}\n").ToString();
    }

    public static int[] Read(string json, out string name)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        if (root.GetProperty("format").GetString() != Format) throw new FormatException("not a " + Format + " file");
        if (root.GetProperty("version").GetInt32() != 1) throw new FormatException("unknown version");
        if (root.TryGetProperty("units", out var un) && un.GetString() != "mm") throw new FormatException("lengths must be in mm, not " + un.GetString());
        name = root.TryGetProperty("name", out var nm) ? nm.GetString() : "";
        var g = root.GetProperty("grid");
        if (g.GetProperty("kind").GetString() is not ("square" or "hex")) throw new FormatException("unknown grid kind");
        if (g.GetProperty("size").GetInt32() is < 10 or > 2000) throw new FormatException("grid size out of range");
        var t = HBStore.Create(Capacity, g.GetProperty("kind").GetString() == "hex" ? HBGrid.HEX : HBGrid.SQUARE, g.GetProperty("size").GetInt32());
        if (root.TryGetProperty("north", out var north)) t[HBSchema.NORTH] = north.GetInt32() is >= 0 and < 360 ? north.GetInt32() : throw new FormatException("north must be 0 to 359");
        if (root.TryGetProperty("services", out var wants)) t[HBSchema.WANTS] = wants.GetInt32() & 3;
        var rec = new int[HBSchema.STRIDE];
        int top = 0;
        for (int k = 1; k < HBSchema.KINDS; k++)
        {
            if (!root.TryGetProperty(HBSchema.KindName(k), out var list)) continue;
            var names = HBSchema.FieldNames(k).Split(',');
            foreach (var e in list.EnumerateArray())
            {
                Array.Clear(rec);
                rec[HBSchema.ID] = e.GetProperty("id").GetInt32(); rec[HBSchema.KIND] = k;
                rec[HBSchema.LEVEL] = k == HBSchema.K_LEVEL ? 0 : e.GetProperty("level").GetInt32();
                for (int f = 0; f < names.Length; f++)
                {
                    var words = HBSchema.EnumNames(k, HBSchema.F + f);
                    if (!e.TryGetProperty(names[f], out var v)) { if (HBSchema.Optional(k, HBSchema.F + f)) continue; throw new KeyNotFoundException($"{HBSchema.KindName(k)} {rec[0]}: {names[f]} is missing"); }
                    int n = words == "" ? v.GetInt32() : Array.IndexOf(words.Split(','), v.GetString());
                    if (n < 0 && words != "") throw new FormatException($"{HBSchema.KindName(k)} {rec[0]}: unknown {names[f]} \"{v}\"");
                    rec[HBSchema.F + f] = n;
                }
                if (k >= HBSchema.K_FURNITURE && e.TryGetProperty("auto", out var au)) rec[HBSchema.R_AUTO] = au.GetInt32() == 1 ? 1 : 0;
                if (rec[0] < 1 || rec[0] > 65000 || HBStore.Find(t, rec[0]) >= 0) throw new FormatException($"{HBSchema.KindName(k)}: id {rec[0]} is out of range or used twice");
                if (!HBStore.Put(t, rec, 0)) throw new FormatException("too many records");
                top = Math.Max(top, rec[0]);
            }
        }
        t[HBSchema.NEXT_ID] = top + 1;
        for (int i = 0; i < HBStore.Count(t); i++)
        {
            int o = HBStore.At(i), c = HBRules.CheckRecord(t, o);
            if (c != HBRules.OK) throw new FormatException($"{HBSchema.KindName(t[o + HBSchema.KIND])} {t[o]}: {HBRules.Text(c)}");
        }
        return t;
    }
}
