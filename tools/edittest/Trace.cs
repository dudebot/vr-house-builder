using System.Reflection;
using System.Security.Cryptography;
using HouseBuilder;
using static HouseBuilder.HBSchema;

/// Writes random calls with their answers to a file; replay.mjs makes the same calls on the JavaScript kernel.
static class Trace
{
    public static int Write(string path, int calls)
    {
        var r = new Random(7); using var f = new StreamWriter(path); int[] ops = HBEdit.NewBatch(HBEdit.MAX_OPS), undo = HBEdit.NewBatch(HBEdit.MAX_OPS); int done = 0;
        var t = HBStore.Create(1500, 0, 100); ops[0] = 0; int l = HBEdit.Add(ops, 1, 0, K_LEVEL, 0); ops[l + LV_HEIGHT] = 2440; ops[l + LV_DEPTH] = 300; HBEdit.Apply(t, ops, undo);
        int S(int m) => (r.Next(2 * m + 1) - m) * 100; int Id(int k) { var a = Enumerable.Range(0, t[COUNT]).Select(HBStore.At).Where(o => t[o + KIND] == k).Select(o => t[o]).ToArray(); return a.Length == 0 ? 0 : a[r.Next(a.Length)]; }
        for (int i = 0; i < calls; i++)
        {
            int lv = Id(K_LEVEL), w = Id(K_WALL), p = Id(K_OPENING), u = Id(K_FURNITURE), x = S(80), y = S(80), rot = -(100 + r.Next(24) * 15);
            if (w > 0 && r.Next(2) == 0) { int o = HBStore.Find(t, w); lv = t[o + LEVEL]; x = (t[o + X0] + t[o + X1]) / 2 + S(3); y = (t[o + Y0] + t[o + Y1]) / 2 + S(3); }
            var (c, n, a) = r.Next(22) switch
            {
                0 or 1 or 2 => ("HBRoom", "Room", new[] { lv, x, y, x + S(60), y + S(60) }), 3 or 4 => ("HBRoom", "Wall", new[] { lv, x, y, x + S(60), r.Next(2) == 0 ? y : y + S(60), -1 }),
                5 or 6 or 7 => ("HBRoom", "MoveWall", new[] { w, S(20) }), 8 => ("HBRoom", "MoveWallEnd", new[] { w, r.Next(2), x, y }), 9 => ("HBRoom", "CopyUp", new[] { lv, r.Next(3) }),
                10 => ("HBRoom", "Delete", new[] { r.Next(3) == 0 ? w : r.Next(2) == 0 ? p : u }), 11 => ("HBRoom", "DeleteSection", new[] { w, r.Next(5000) }), 12 => ("HBRoom", "Floor", new[] { lv, x, y, x + S(40), y + S(40), r.Next(2) }),
                13 or 14 => ("HBPlace", "Opening", new[] { lv, x, y, r.Next(-1, 5) }), 15 => ("HBPlace", "OpeningSpan", new[] { w, r.Next(6000), r.Next(6000), 700, 1900, r.Next(-1, 5) }), 16 => ("HBPlace", "OpeningMove", new[] { p, x, y }),
                17 or 18 => ("HBPlace", "Furniture", new[] { lv, r.Next(25), x, y, rot, 0, 0 }), 19 => ("HBPlace", "FurnitureSpan", new[] { lv, r.Next(25), x, y, x + S(30), y + S(30), 90 }), 20 => ("HBPlace", "FurnitureMove", new[] { u, x, y, r.Next(2) == 0 ? -2 : rot }),
                _ => ("HBPlace", "Stair", new[] { lv, x, y, r.Next(2) == 0 ? -1 : r.Next(4) * 90 }),
            };
            var m = Type.GetType("HouseBuilder." + c).GetMethod(n); var ps = m.GetParameters();
            int code = (int)m.Invoke(null, new object[] { t, ops }.Concat(a.Select((v, k) => ps[k + 2].ParameterType == typeof(double) ? (object)(double)v : v)).ToArray());
            if (code == 0) { HBEdit.Apply(t, ops, undo); done++; }
            f.WriteLine($"{c} {n} {string.Join(",", a)} {code} {Convert.ToHexString(SHA256.HashData(HBPack.Pack(t)))[..16].ToLower()}");
        }
        Console.WriteLine($"{calls} calls, {done} of them edits, to {path}"); return 0;
    }
}
