namespace HouseBuilder;

/// A two-storey house of about 200 m², built through the same edits a player would make.
public class HouseMaker
{
    public readonly int[] T;
    readonly int[] ops = HBEdit.NewBatch(HBEdit.MAX_OPS), undo = HBEdit.NewBatch(HBEdit.MAX_OPS);
    public int EditCount, EditBytes, BiggestEdit;

    public HouseMaker(int grid = HBGrid.SQUARE, int size = 100) { T = HBStore.Create(LayoutJson.Capacity, grid, size); }

    public int Commit()
    {
        int c = HBEdit.Apply(T, ops, undo);
        if (c != HBRules.OK) throw new Exception("sample edit refused: " + HBRules.Text(c));
        int b = HBEdit.ToBytes(ops).Length; EditCount++; EditBytes += b; BiggestEdit = Math.Max(BiggestEdit, b);
        int id = ops[2]; ops[0] = 0;
        return id;
    }
    int Rec(int kind, int level, params int[] f) { int r = HBEdit.Add(ops, HBEdit.OP_PUT, 0, kind, level); f.CopyTo(ops, r + HBSchema.F); return Commit(); }

    public int Level(int elev, int height, int depth) => Rec(HBSchema.K_LEVEL, 0, elev, height, depth);
    public int Wall(int lv, int x0, int y0, int x1, int y1, bool ext = false, int thick = 0) =>
        Rec(HBSchema.K_WALL, lv, x0, y0, x1, y1, T[HBStore.Find(T, lv) + HBSchema.LV_HEIGHT], thick > 0 ? thick : ext ? 170 : 115, ext ? 1 : 0);
    public int Open(int wall, int at, int width, int type, int height = 0, int sill = 0)
    {
        int lv = T[HBStore.Find(T, wall) + HBSchema.LEVEL];
        if (type == HBSchema.OP_WINDOW) { if (height == 0) height = 1200; if (sill == 0) sill = 900; }
        return Rec(HBSchema.K_OPENING, lv, wall, at, width, height == 0 ? 2080 : height, sill, type, 0);
    }
    /// Places an opening by the lower world coordinate of its span, whichever way the wall was drawn.
    public int OpenAt(int wall, int low, int width, int type, int height = 0, int sill = 0)
    {
        int o = HBStore.Find(T, wall); bool alongX = T[o + HBSchema.Y0] == T[o + HBSchema.Y1];
        int a = T[o + (alongX ? HBSchema.X0 : HBSchema.Y0)], b = T[o + (alongX ? HBSchema.X1 : HBSchema.Y1)];
        return Open(wall, b > a ? low - a : a - low - width, width, type, height, sill);
    }
    public int Floor(int lv, int x0, int y0, int x1, int y1, bool hole = false, int skewL = 0, int skewR = 0) => Rec(HBSchema.K_FLOOR, lv, x0, y0, x1, y1, hole ? 1 : 0, skewL, skewR);
    public int Stair(int lv, int x, int y, int dir, int width, int run, int steps) => Rec(HBSchema.K_STAIR, lv, x, y, dir, width, run, steps);
    public int Put(int lv, int type, int x, int y, int face, int w = 0, int d = 0) =>
        Rec(HBSchema.K_FURNITURE, lv, x, y, face, type, w > 0 ? w : HBSchema.FurnitureSize(type, 0), d > 0 ? d : HBSchema.FurnitureSize(type, 1), HBSchema.FurnitureSize(type, 2));
    public int Device(int lv, int type, int x, int y, int z, int circuit) => Rec(HBSchema.K_ELECTRICAL, lv, x, y, z, x, y, z, type, circuit);
    void Run(int kind, int lv, int type, int size, int[] xyz)
    {
        for (int i = 0; i + 5 < xyz.Length; i += 3)
            if (xyz[i] != xyz[i + 3] || xyz[i + 1] != xyz[i + 4] || xyz[i + 2] != xyz[i + 5]) { int r = HBEdit.Add(ops, HBEdit.OP_PUT, 0, kind, lv); new[] { xyz[i], xyz[i + 1], xyz[i + 2], xyz[i + 3], xyz[i + 4], xyz[i + 5], type, size }.CopyTo(ops, r + HBSchema.F); }
        Commit();
    }
    public void Cable(int lv, int circuit, params int[] xyz) => Run(HBSchema.K_ELECTRICAL, lv, HBSchema.EL_CABLE, circuit, xyz);
    public void Pipe(int lv, int type, int dia, params int[] xyz) => Run(HBSchema.K_PLUMBING, lv, type, dia, xyz);

    public static HouseMaker TwoStorey()
    {
        const int D = HBSchema.OP_DOOR, W = HBSchema.OP_WINDOW, P = HBSchema.OP_PASSAGE;
        const int X = 12200, Y = 8200, H = 2440;
        var h = new HouseMaker();
        int g = h.Level(0, H, 300), u = h.Level(H + 300, H, 300);

        // ---- ground floor: hall and stair in the middle, living left, kitchen and dining right ----
        h.Floor(g, 0, 0, X, Y);
        int gs = h.Wall(g, 0, 0, X, 0, true), ge = h.Wall(g, X, 0, X, Y, true), gn = h.Wall(g, X, Y, 0, Y, true), gw = h.Wall(g, 0, Y, 0, 0, true);
        int hallL = h.Wall(g, 4800, 0, 4800, 5000), hallR = h.Wall(g, 7000, 0, 7000, 5000);
        int study = h.Wall(g, 7000, 3000, X, 3000), bath = h.Wall(g, 7000, 5000, 9200, 5000), bathE = h.Wall(g, 9200, 3000, 9200, 5000);
        h.OpenAt(gs, 5450, 915, HBSchema.OP_ENTRY); h.OpenAt(gn, 5500, 915, HBSchema.OP_BACKDOOR);
        h.OpenAt(gs, 1200, 1800, W); h.OpenAt(gs, 8400, 1500, W); h.OpenAt(ge, 900, 1200, W); h.OpenAt(ge, 5600, 1500, W);
        h.OpenAt(gn, 1000, 1800, W); h.OpenAt(gn, 7000, 1200, W); h.OpenAt(gn, 8900, 1200, W, 1050, 1050);
        h.OpenAt(gw, 1800, 1500, W); h.OpenAt(gw, 5600, 1500, W);
        h.OpenAt(hallL, 900, 1500, P, 2130); h.OpenAt(hallR, 1200, 813, D); h.OpenAt(bath, 7900, 762, D);
        h.Stair(g, 6430, 2900, 90, 1000, 3600, 15);
        h.Put(g, HBSchema.FU_SOFA, 700, 2650, 0); h.Put(g, HBSchema.FU_TABLE, 2100, 2650, 0, 1100, 600); h.Put(g, HBSchema.FU_CABINET, 4430, 3600, 180, 1800, 450);
        h.Put(g, HBSchema.FU_DESK, 10900, 1000, 180); h.Put(g, HBSchema.FU_CABINET, 9900, 2700, 270, 1800, 350);
        h.Put(g, HBSchema.FU_TABLE, 8400, 6700, 90); h.Put(g, HBSchema.FU_CABINET, 10000, 3370, 90, 1400); h.Put(g, HBSchema.FU_STOVE, 11110, 3390, 90);
        h.Put(g, HBSchema.FU_SINK, 9350, 7800, 270); h.Put(g, HBSchema.FU_CABINET, 11150, 7780, 270, 1700); h.Put(g, HBSchema.FU_FRIDGE, 11720, 4600, 180);
        h.Put(g, HBSchema.FU_TOILET, 8780, 3700, 180); h.Put(g, HBSchema.FU_SINK, 7700, 3340, 90, 600, 450);

        // ---- upper floor: landing, three bedrooms, two bathrooms ----
        h.Floor(u, 0, 0, X, Y); h.Floor(u, 5900, 3300, 7000, 6500, true);
        int us = h.Wall(u, 0, 0, X, 0, true), ue = h.Wall(u, X, 0, X, Y, true), un = h.Wall(u, X, Y, 0, Y, true), uw = h.Wall(u, 0, Y, 0, 0, true);
        int uL = h.Wall(u, 4800, 0, 4800, Y), uR = h.Wall(u, 7000, 0, 7000, Y);
        int uLmid = h.Wall(u, 0, 4200, 4800, 4200), uRa = h.Wall(u, 7000, 4600, X, 4600), closet = h.Wall(u, 7000, 1900, 9300, 1900), ens = h.Wall(u, 9300, 0, 9300, 1900);
        int landBath = h.Wall(u, 4800, 2400, 7000, 2400);
        h.OpenAt(us, 1500, 1500, W); h.OpenAt(us, 5750, 750, W, 750, 1350); h.OpenAt(us, 7900, 750, W, 750, 1350); h.OpenAt(us, 9900, 1200, W);
        h.OpenAt(ue, 700, 1200, W); h.OpenAt(ue, 5000, 900, W);
        h.OpenAt(un, 1600, 1500, W); h.OpenAt(un, 5300, 1200, W); h.OpenAt(un, 8700, 1500, W);
        h.OpenAt(uw, 2900, 900, W); h.OpenAt(uw, 7100, 750, W);
        h.OpenAt(uL, 3200, 813, D); h.OpenAt(uL, 6600, 813, D); h.OpenAt(uR, 6700, 813, D); h.OpenAt(uR, 2470, 813, D); h.OpenAt(landBath, 5000, 762, D); h.OpenAt(closet, 7300, 762, D);
        h.Put(u, HBSchema.FU_BED, 1100, 1700, 0); h.Put(u, HBSchema.FU_WARDROBE, 2600, 3850, 270);
        h.Put(u, HBSchema.FU_BED, 1100, 6100, 0, 1400); h.Put(u, HBSchema.FU_DESK, 3500, 6950, 270);
        h.Put(u, HBSchema.FU_BED, 11100, 3250, 180, 1800); h.Put(u, HBSchema.FU_WARDROBE, 10500, 400, 90, 1800);
        h.Put(u, HBSchema.FU_BED, 11050, 6900, 180, 1400); h.Put(u, HBSchema.FU_DESK, 8700, 6900, 270);
        h.Put(u, HBSchema.FU_TOILET, 5250, 500, 90); h.Put(u, HBSchema.FU_SINK, 5250, 1350, 0, 600, 480); h.Put(u, HBSchema.FU_BATH, 6530, 1200, 270, 760, 1500);
        h.Put(u, HBSchema.FU_SHOWER, 8780, 1380, 180); h.Put(u, HBSchema.FU_TOILET, 7450, 500, 90); h.Put(u, HBSchema.FU_SINK, 7370, 1400, 0, 600, 480);

        h.Services(g, u);
        return h;
    }

    // Circuits run from the panel up into the ceiling and down the wall to each device.
    void Services(int g, int u)
    {
        const int top = 2520, outlet = 400, sw = 1150;
        const int PX = 12120, PY = 7300;
        Device(g, HBSchema.EL_PANEL, PX, PY, 1500, 0);
        void Drop(int lv, int circuit, int type, int hub, int[] pts)
        {
            // each point hangs off a straight ceiling run at y = hub
            for (int i = 0; i < pts.Length; i += 2)
            {
                int z = type == HBSchema.EL_LIGHT ? 2410 : type == HBSchema.EL_SWITCH ? sw : outlet;
                Device(lv, type, pts[i], pts[i + 1], z, circuit);
                Cable(lv, circuit, pts[i], hub, top, pts[i], pts[i + 1], top, pts[i], pts[i + 1], z);
            }
        }
        void Feed(int lv, int circuit, int hub, int toX)
        {
            if (lv == g) Cable(g, circuit, PX, PY, 1850, PX, PY, top, PX, hub, top, toX, hub, top);
            else { Cable(g, circuit, PX, PY, 1850, PX, PY, 2740); Cable(u, circuit, PX, PY, 0, PX, PY, top, PX, hub, top, toX, hub, top); }
        }
        Feed(g, 1, 150, 60); Drop(g, 1, HBSchema.EL_OUTLET, 150, new[] { 60, 400, 3600, 60, 4860, 400, 7700, 60, 10700, 60, 12140, 2500, 60, 4000 });
        Feed(g, 2, 5150, 60); Drop(g, 2, HBSchema.EL_OUTLET, 5150, new[] { 60, 6900, 3500, 8140, 4860, 4800, 7300, 8140, 10700, 8140, 12140, 5200, 9800, 3060, 11800, 3060 });
        Feed(g, 3, 4100, 2400); Drop(g, 3, HBSchema.EL_LIGHT, 4100, new[] { 2400, 2100, 2400, 6300, 5400, 2500, 8300, 6600, 10600, 5800, 9900, 1500, 8100, 4000 });
        Drop(g, 3, HBSchema.EL_SWITCH, 4100, new[] { 4860, 2700, 7060, 1000, 8000, 5060, 6700, 60 });
        Feed(u, 4, 4300, 60); Drop(u, 4, HBSchema.EL_OUTLET, 4300, new[] { 60, 700, 3400, 60, 60, 5000, 3300, 8140, 4740, 1000, 12140, 4900, 9800, 8140, 12140, 2200, 9900, 60, 8000, 4540 });
        Feed(u, 5, 4400, 2400); Drop(u, 5, HBSchema.EL_LIGHT, 4400, new[] { 2400, 2100, 2400, 6200, 5400, 4300, 5900, 1200, 8100, 950, 9900, 3200, 9600, 6400 });
        Drop(u, 5, HBSchema.EL_SWITCH, 4400, new[] { 4740, 4100, 4740, 6500, 7060, 7300, 7060, 3900 });
        // water main and heater in the kitchen corner; wet walls at x = 7000 and y = 0
        const int C = HBSchema.PL_COLD, HO = HBSchema.PL_HOT, DR = HBSchema.PL_DRAIN, V = HBSchema.PL_VENT;
        Pipe(g, C, 22, 11900, 8130, -200, 11900, 8130, 600, 9450, 8130, 600); Pipe(g, HO, 22, 11700, 8130, 700, 9250, 8130, 700);
        Pipe(g, C, 22, 9450, 8130, 600, 9450, 8130, -150, 7050, 8130, -150, 7050, 3100, -150, 7050, 3100, 2740); Pipe(g, HO, 22, 9250, 8130, 700, 9250, 8130, -100, 6950, 8130, -100, 6950, 3100, -100, 6950, 3100, 2740);
        Pipe(g, C, 16, 7050, 3100, 550, 7700, 3060, 550); Pipe(g, HO, 16, 6950, 3100, 600, 7600, 3060, 600); Pipe(g, C, 16, 7700, 3060, 550, 9140, 3060, 550, 9140, 3700, 550);
        Pipe(g, DR, 50, 9350, 8130, 450, 9350, 8130, -300, 9000, 4300, -350); Pipe(g, DR, 100, 8780, 3700, -50, 8780, 3700, -350, 7000, 3700, -380); Pipe(g, DR, 40, 7700, 3060, 450, 7700, 3060, -300, 7700, 3700, -360);
        Pipe(g, DR, 100, 7000, 3700, -380, 7000, 300, -430, 7000, -600, -450); Pipe(g, DR, 80, 7000, 700, 2740, 7000, 700, -420);
        Pipe(u, C, 22, 7050, 3100, 0, 7050, 3100, 500, 7050, 60, 500); Pipe(u, HO, 22, 6950, 3100, 0, 6950, 3100, 600, 6950, 60, 600);
        Pipe(u, C, 16, 7050, 60, 500, 5250, 60, 500, 4860, 60, 500, 4860, 1350, 500); Pipe(u, HO, 16, 6950, 60, 600, 4940, 60, 600, 4940, 1350, 600); Pipe(u, C, 16, 7050, 1400, 500, 7050, 1840, 500, 9240, 1840, 500, 9240, 1380, 1100); Pipe(u, HO, 16, 6950, 1840, 600, 9240, 1800, 600, 9240, 1300, 1100);
        Pipe(u, DR, 80, 5250, 500, -50, 5250, 700, -120, 7000, 700, -160); Pipe(u, DR, 50, 5250, 1350, 450, 5250, 1350, -100, 5250, 700, -120); Pipe(u, DR, 50, 6530, 500, -40, 6530, 700, -150);
        Pipe(u, DR, 80, 7450, 500, -50, 7450, 700, -140, 7000, 700, -160); Pipe(u, DR, 50, 8780, 1380, -40, 8780, 700, -100, 7450, 700, -140); Pipe(u, DR, 40, 7370, 1400, 450, 7370, 1400, -80, 7450, 700, -140);
        Pipe(u, V, 50, 7000, 700, -160, 7000, 700, 2900); Pipe(g, V, 40, 9350, 8130, 450, 9350, 8130, 2740); Pipe(u, V, 40, 9350, 8130, 0, 9350, 8130, 2900);
    }

    /// Every awkward joint and opening found so far, so the export check meets them each time.
    public static HouseMaker Joints()
    {
        const int H = 2440;
        var h = new HouseMaker(HBGrid.SQUARE, 50);
        int u = h.Level(H + 300, H, 300), g = h.Level(0, H, 300); // upper level first: numbering must go by height
        h.Floor(g, 0, 0, 14000, 9000); h.Floor(u, 2000, 2000, 8000, 8000);
        int s = h.Wall(g, 0, 0, 14000, 0, true), e = h.Wall(g, 14000, 0, 14000, 9000, true), n = h.Wall(g, 14000, 9000, 0, 9000, true), w = h.Wall(g, 0, 9000, 0, 0, true);
        h.Wall(g, 3000, 3000, 5000, 3000); h.Wall(g, 5000, 3000, 7000, 3000);       // two walls in one line ...
        h.Wall(g, 5000, 3000, 5000, 0);                                            // ... and one that ends where they meet
        h.Wall(g, 3000, 6000, 5000, 6000); h.Wall(g, 5000, 6000, 7000, 6000); h.Wall(g, 5000, 6000, 5000, 7500); h.Wall(g, 5000, 4500, 5000, 6000); // a cross of four
        h.Wall(g, 9000, 4000, 13000, 4000); h.Wall(g, 11000, 4040, 11000, 6000);   // ends 40 mm past the other's centre line
        int sliver = h.Wall(g, 8500, 7500, 12500, 7500); h.Open(sliver, 500, 1500, HBSchema.OP_WINDOW); h.Open(sliver, 2200, 1650, HBSchema.OP_WINDOW);
        h.Open(s, 1000, 1000, HBSchema.OP_WINDOW, 1400, 900);                      // head at 2300: no room for a full header
        h.Open(s, 6500, 915, HBSchema.OP_ENTRY, 2100); h.Open(s, 9000, 2400, HBSchema.OP_WINDOW, 1000, 1000);
        h.Open(n, 2000, 915, HBSchema.OP_BACKDOOR); h.Open(e, 3000, 1200, HBSchema.OP_WINDOW); h.Open(w, 5000, 1200, HBSchema.OP_PASSAGE, 2130);
        int a = h.Wall(u, 2000, 2000, 8000, 2000, true); h.Wall(u, 8000, 2000, 8000, 8000, true); h.Wall(u, 8000, 8000, 2000, 8000, true); h.Wall(u, 2000, 8000, 2000, 2000, true);
        h.Open(a, 2000, 1500, HBSchema.OP_WINDOW);
        return h;
    }

    /// A small house on the hex grid, to show the other lattice.
    public static HouseMaker Hexagon()
    {
        const int S = 500, side = 8;
        var h = new HouseMaker(HBGrid.HEX, S);
        int g = h.Level(0, 2440, 300);
        int[] at = { side, 0 }, p = new int[2], q = new int[2], st = new int[2];
        var walls = new int[6];
        h.Floor(g, -2000, -3464, 2000, 0, false, -2000, 2000); h.Floor(g, -4000, 0, 4000, 3464, false, 2000, -2000);
        for (int d = 0; d < 6; d++)
        {
            HBGrid.ToPoint(HBGrid.HEX, S, at[0], at[1], p);
            HBGrid.Step(HBGrid.HEX, (d + 2) % 6, st);
            at[0] += st[0] * side; at[1] += st[1] * side;
            HBGrid.ToPoint(HBGrid.HEX, S, at[0], at[1], q);
            walls[d] = h.Wall(g, p[0], p[1], q[0], q[1], true);
        }
        h.Open(walls[4], 1500, 915, HBSchema.OP_ENTRY); h.Open(walls[1], 1300, 1400, HBSchema.OP_WINDOW);
        h.Open(walls[0], 1200, 1500, HBSchema.OP_WINDOW); h.Open(walls[2], 1200, 1500, HBSchema.OP_WINDOW); h.Open(walls[3], 1500, 915, HBSchema.OP_BACKDOOR);
        HBGrid.ToPoint(HBGrid.HEX, S, 0, 0, p);
        int inner = h.Wall(g, 0, 0, 4000, 0); h.Open(inner, 1500, 813, HBSchema.OP_DOOR);
        int inner2 = h.Wall(g, 0, 0, -2000, 3464); h.Open(inner2, 400, 1200, HBSchema.OP_PASSAGE);
        h.Put(g, HBSchema.FU_BED, 1100, 1750, 60); h.Put(g, HBSchema.FU_STOVE, -3000, 300, 330);
        return h;
    }
}
