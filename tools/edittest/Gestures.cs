using HouseBuilder;
using static HouseBuilder.HBSchema;

static class Gestures
{
    static int Pick(int[] t, Random r, int kind)
    {
        var ids = new List<int>(); for (int i = 0; i < t[COUNT]; i++) if (t[HBStore.At(i) + KIND] == kind) ids.Add(t[HBStore.At(i)]);
        return ids.Count == 0 ? 0 : ids[r.Next(ids.Count)];
    }
    static readonly int[] xy = new int[2], got = new int[1];

    public static (string, int) Random(int[] t, int[] ops, Random r)
    {
        int lv = Pick(t, r, K_LEVEL); int S(int span) => (r.Next(2 * span + 1) - span) * 100; double F(int span) => (r.NextDouble() * 2 - 1) * span;
        int dice = r.Next(100), id;
        if (dice < 22)
        {
            HBRoom.SnapCorner(t, lv, F(9000), F(9000), 300, 500, xy); int x = xy[0], y = xy[1];
            HBRoom.SnapCorner(t, lv, x + F(6000), y + F(6000), 300, 500, xy);
            return ($"Room {lv} {x},{y} {xy[0]},{xy[1]}", HBRoom.Room(t, ops, lv, x, y, xy[0], xy[1]));
        }
        if (dice < 26) { int x = S(90) + r.Next(-60, 60), y = S(90) + r.Next(-60, 60), a = S(90), b = S(90); return ($"RoomRough {lv} {x},{y} {a},{b}", HBRoom.Room(t, ops, lv, x, y, a, b)); }
        if (dice < 34)
        {
            HBRoom.SnapWall(t, lv, F(9000), F(9000), 300, 500, xy); int x = xy[0], y = xy[1];
            if (r.Next(4) == 0) HBRoom.SnapWall(t, lv, F(9000), F(9000), 300, 500, xy); else HBRoom.SnapWallTo(t, lv, x, y, x + F(6000), y + F(6000), 300, 500, xy);
            return ($"Wall {lv} {x},{y} {xy[0]},{xy[1]}", HBRoom.Wall(t, ops, lv, x, y, xy[0], xy[1], -1));
        }
        if (dice < 60)
        {
            id = Pick(t, r, K_WALL); int d = S(30);
            if (r.Next(3) == 0) return ($"MoveWall {id} {d}", HBRoom.MoveWall(t, ops, id, d));
            int c = HBRoom.MoveWallFar(t, ops, id, d, 100, got); if (got[0] != 0) c = 0;
            return ($"MoveWallFar {id} {d} got {got[0]}", c);
        }
        if (dice < 63) { id = Pick(t, r, K_WALL); int e = r.Next(2); double x = F(9000), y = F(9000); return ($"MoveWallEnd {id} {e} {x:F0},{y:F0}", HBRoom.MoveWallEnd(t, ops, id, e, x, y)); }
        if (dice < 65) return ($"Floor {lv}", HBRoom.Floor(t, ops, lv, S(80), S(80), S(80), S(80), r.Next(3) == 0 ? 1 : 0));
        if (dice < 67) { id = Pick(t, r, K_LEVEL); int e = r.Next(3); return ($"CopyUp {id} {e}", HBRoom.CopyUp(t, ops, id, e)); }
        if (dice < 72)
        {
            var ids = new int[3]; int k = r.Next(8); int kind = k < 4 ? K_WALL : k == 4 ? K_FLOOR : k == 5 ? K_FURNITURE : k == 6 ? K_OPENING : r.Next(6) == 0 ? K_LEVEL : K_STAIR;
            for (int i = 0; i < 3; i++) ids[i] = Pick(t, r, kind);
            if (ids[0] == 0) return ("Delete", HBRules.NO_SUCH_ID);
            return ($"Delete {ids[0]} {ids[1]} {ids[2]}", HBRoom.DeleteMany(t, ops, ids, 1 + r.Next(3)));
        }
        if (dice < 74) { id = Pick(t, r, K_WALL); double a = r.NextDouble() * 6000; return ($"DeleteSection {id} {a:F0}", HBRoom.DeleteSection(t, ops, id, a)); }
        return More(t, ops, r, lv, dice);
    }

    static (string, int) More(int[] t, int[] ops, Random r, int lv, int dice)
    {
        double x = (r.NextDouble() * 2 - 1) * 8000, y = (r.NextDouble() * 2 - 1) * 8000, x1 = x + (r.NextDouble() * 2 - 1) * 4000, y1 = y + (r.NextDouble() * 2 - 1) * 4000; int id, type;
        int w = Pick(t, r, K_WALL); int wo = w > 0 ? HBStore.Find(t, w) : -1; double k = r.NextDouble();
        if (wo >= 0 && r.Next(3) > 0) { lv = t[wo + LEVEL]; x = t[wo + X0] + (t[wo + X1] - t[wo + X0]) * k + r.Next(-600, 600); y = t[wo + Y0] + (t[wo + Y1] - t[wo + Y0]) * k + r.Next(-600, 600); }
        double len = wo >= 0 ? HBStore.WallLength(t, wo) : 0, a = r.NextDouble() * len, b = r.NextDouble() * len; string at = $"{lv} {x:F0},{y:F0}";
        int FU() => r.Next(FURNITURE_TYPES); int rot() => r.Next(3) == 0 ? r.Next(24) * 15 : -(100 + r.Next(24) * 15);
        switch (dice)
        {
            case < 78: type = r.Next(-1, 5); return ($"Opening {at} {type}", HBPlace.Opening(t, ops, lv, x, y, type));
            case < 81: type = r.Next(-1, 5); return ($"OpeningSpan {w} {a:F0}..{b:F0} {type}", HBPlace.OpeningSpan(t, ops, w, a, b, r.Next(2) * 700, r.Next(2) * 1900, type));
            case < 83: id = Pick(t, r, K_OPENING); return ($"OpeningMove {id} {at}", HBPlace.OpeningMove(t, ops, id, x, y));
            case < 85: id = Pick(t, r, K_OPENING); return ($"OpeningResize {id} {a:F0}", HBPlace.OpeningResize(t, ops, id, r.Next(2), a));
            case 85: id = Pick(t, r, K_OPENING); return ($"OpeningShape {id}", HBPlace.OpeningShape(t, ops, id, r.Next(3) * 700, r.Next(-1, 2) * 900, r.Next(3) * 600));
            case 86: id = Pick(t, r, K_OPENING); return ($"Hinge {id}", HBPlace.Hinge(t, ops, id));
            case < 91: type = FU(); id = rot(); return ($"Furniture {at} {type} {id}", HBPlace.Furniture(t, ops, lv, type, x, y, id, 0, 0));
            case < 93: type = FU(); return ($"FurnitureSpan {at} {x1:F0},{y1:F0} {type}", HBPlace.FurnitureSpan(t, ops, lv, type, x, y, x1, y1, 90));
            case < 95: id = Pick(t, r, K_FURNITURE); return ($"FurnitureMove {id} {at}", HBPlace.FurnitureMove(t, ops, id, x, y, r.Next(2) == 0 ? -2 : rot()));
            case 95: id = Pick(t, r, K_FURNITURE); return ($"FurnitureTurn {id}", HBPlace.FurnitureTurn(t, ops, id, 90));
            case 96: id = Pick(t, r, K_FURNITURE); return r.Next(2) == 0 ? ($"FurnitureSize {id}", HBPlace.FurnitureSize(t, ops, id, r.Next(3000), r.Next(1200), 0)) : ($"FurnitureStretch {id} {x:F0},{y:F0}", HBPlace.FurnitureStretch(t, ops, id, r.Next(2), x, y));
            case 97: return ($"Stair {at}", HBPlace.Stair(t, ops, lv, x, y, r.Next(-1, 24) * 15 is var d && d < 0 ? -1 : d));
            case 98 when r.Next(2) == 0: id = Pick(t, r, r.Next(2) == 0 ? K_FURNITURE : K_OPENING); type = r.Next(9); return HBStore.Find(t, id) is var h && h >= 0 && t[h + KIND] == K_OPENING ? ($"OpeningStyle {id} {type}", HBPlace.OpeningStyle(t, ops, id, type)) : ($"FurnitureStyle {id} {type}", HBPlace.FurnitureStyle(t, ops, id, type));
            case 98: id = Pick(t, r, K_STAIR); return ($"StairMove {id} {at}", HBPlace.StairMove(t, ops, id, x, y, -1));
            default:
                if (r.Next(2) == 0) { ops[0] = 0; int o = HBEdit.Add(ops, 1, 0, K_ELECTRICAL, lv); ops[o + X0] = ops[o + R_X1] = HBGrid.Round(x); ops[o + Y0] = ops[o + R_Y1] = HBGrid.Round(y); ops[o + R_Z0] = ops[o + R_Z1] = 400; ops[o + R_TYPE] = 1 + r.Next(3); ops[o + R_AUTO] = r.Next(2); return ($"Device {at}", Math.Abs(x) > 29000 ? 3 : 0); }
                id = Pick(t, r, K_ELECTRICAL); return ($"DeviceMove {id} {at}", HBPlace.DeviceMove(t, ops, id, x, y, 1000));
        }
    }
}

static class Promises
{
    public static bool SameHouse(int[] a, int[] b) => a[COUNT] == b[COUNT] && a.AsSpan(HEADER, a[COUNT] * STRIDE).SequenceEqual(b.AsSpan(HEADER, b[COUNT] * STRIDE)) && a[GRID_KIND] == b[GRID_KIND] && a[GRID_SIZE] == b[GRID_SIZE];

    static IEnumerable<int> All(int[] t, int kind) { for (int i = 0; i < t[COUNT]; i++) if (t[HBStore.At(i) + KIND] == kind) yield return HBStore.At(i); }

    /// null, or which promise the house t broke with the edit that led from before to t.
    public static string Broken(int[] before, int[] t, string name)
    {
        // no doubled or tiny walls, openings inside walls, ids and levels in order: the kernel's own rules over the whole house
        for (int i = 0; i < t[COUNT]; i++) { int o = HBStore.At(i), c = HBRules.CheckRecord(t, o); if (c != 0) return $"record {t[o]} kind {t[o + KIND]} breaks a rule: {c} {HBRules.Text(c)}"; if (i > 0 && t[o] <= t[o - STRIDE]) return "ids out of order"; }
        var walls = All(t, K_WALL).ToList();
        foreach (int a in walls) foreach (int b in walls)
            if (a < b && t[a + LEVEL] == t[b + LEVEL] && HBRules.Crosses(t, a, b) && !Had(before, t[a], t[b])) return $"walls {t[a]} and {t[b]} cross without a joint";
        // floors of one level never overlap, unless a slanted one is involved
        var floors = All(t, K_FLOOR).Where(o => t[o + FL_TYPE] == 0 && t[o + FL_SKEW0] == 0 && t[o + FL_SKEW1] == 0).ToList();
        foreach (int a in floors) foreach (int b in floors)
            if (a < b && t[a + LEVEL] == t[b + LEVEL] && Math.Min(t[a + X1], t[b + X1]) - Math.Max(t[a + X0], t[b + X0]) > 0 && Math.Min(t[a + Y1], t[b + Y1]) - Math.Max(t[a + Y0], t[b + Y0]) > 0) return $"floors {t[a]} and {t[b]} overlap";
        foreach (int o in walls.Concat(All(t, K_FURNITURE)).Concat(All(t, K_FLOOR))) { int c = HBRoom.OverHole(before, t, t[o]); if (c != 0) return $"{KindName(t[o + KIND])} {t[o]}: {HBRules.Text(c)}"; }
        // whatever ended on a wall still does, unless walls were deleted or drawn into the open
        if (name.StartsWith("MoveWall") && name != "MoveWallEnd" || name.StartsWith("Room") || name == "Opening")
        {
            int open0 = Open(before, 4), open1 = Open(t, 9);
            if (open1 > open0) return $"loose wall ends: {open0} before, {open1} after";
        }
        if (name is "Furniture" or "FurnitureMove" or "FurnitureSpan" or "FurnitureTurn" or "FurnitureStretch" or "FurnitureSize" or "FurnitureStyle")
            foreach (int f in All(t, K_FURNITURE))
            {
                int was = HBStore.Find(before, t[f]); if (t[f + U_TYPE] == FU_RUG || was >= 0 && HBStore.Same(before, was, t, f)) continue;
                var me = Box(t, f);
                foreach (int o in walls.Concat(All(t, K_FURNITURE)).Concat(All(t, K_STAIR)))
                {
                    if (o == f || t[o + LEVEL] != t[f + LEVEL] || t[o + KIND] == K_FURNITURE && (t[o + U_TYPE] == FU_RUG || !SameHeight(t, f, o))) continue;
                    double deep = Overlap(me, Box(t, o)); if (deep > 12 && !(was >= 0 && HBStore.Find(before, t[o]) is var q && q >= 0 && Overlap(Box(before, was), Box(before, q)) > 12)) return $"furniture {t[f]} stands {deep:F0} mm in {KindName(t[o + KIND])} {t[o]}";
                }
            }
        return null;
    }
    // checked apart from the kernel's own way of looking for room: corners of two boxes against each other's sides
    static (double x, double y, double ux, double uy, double a, double b) Box(int[] t, int o)
    {
        double R(int deg) => deg * Math.PI / 180;
        if (t[o + KIND] == K_WALL) { double l = HBStore.WallLength(t, o); return ((t[o + X0] + t[o + X1]) / 2.0, (t[o + Y0] + t[o + Y1]) / 2.0, (t[o + X1] - t[o + X0]) / l, (t[o + Y1] - t[o + Y0]) / l, l / 2, t[o + W_THICK] / 2.0); }
        if (t[o + KIND] == K_STAIR) { double c = Math.Cos(R(t[o + S_DIR])), s = Math.Sin(R(t[o + S_DIR])), h = t[o + S_RUN] / 2.0; return (t[o + X0] + c * h, t[o + Y0] + s * h, c, s, h, t[o + S_WIDTH] / 2.0); }
        return (t[o + X0], t[o + Y0], Math.Cos(R(t[o + U_ROT])), Math.Sin(R(t[o + U_ROT])), t[o + U_D] / 2.0, t[o + U_W] / 2.0);
    }
    // a cabinet on the wall may be over a counter: only what shares some height can be in the way
    static bool SameHeight(int[] t, int a, int b)
    {
        int la = HBProps.MountAt(t, a), lb = HBProps.MountAt(t, b);
        return la < lb + t[b + U_H] && lb < la + t[a + U_H];
    }

    static double Overlap((double x, double y, double ux, double uy, double a, double b) p, (double x, double y, double ux, double uy, double a, double b) q)
    {
        double least = 1e9;
        foreach (var (nx, ny) in new[] { (p.ux, p.uy), (-p.uy, p.ux), (q.ux, q.uy), (-q.uy, q.ux) })
        {
            double E((double x, double y, double ux, double uy, double a, double b) k) => Math.Abs(k.ux * nx + k.uy * ny) * k.a + Math.Abs(k.ux * ny - k.uy * nx) * k.b;
            least = Math.Min(least, E(p) + E(q) - Math.Abs((p.x - q.x) * nx + (p.y - q.y) * ny));
        }
        return least;
    }
    static bool Had(int[] t, int a, int b) { int x = HBStore.Find(t, a), y = HBStore.Find(t, b); return x >= 0 && y >= 0 && HBRules.Crosses(t, x, y); }
    static int Open(int[] t, int slack)
    {
        int n = 0; var walls = All(t, K_WALL).ToList(); var s = new double[1];
        foreach (int a in walls) for (int e = 0; e < 2; e++)
            if (!walls.Any(b => b != a && t[b + LEVEL] == t[a + LEVEL] && HBRules.WallDistance(t, b, t[a + (e == 0 ? X0 : X1)], t[a + (e == 0 ? Y0 : Y1)], s) <= (slack > 4 ? Math.Max(85, t[b + W_THICK] * 0.5) : t[b + W_THICK] * 0.5) + slack)) n++;
        return n;
    }
}
