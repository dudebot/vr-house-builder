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
    public int Open(int wall, int at, int width, int type, int height = 0, int sill = 0, int hinge = 0)
    {
        int lv = T[HBStore.Find(T, wall) + HBSchema.LEVEL];
        if (type == HBSchema.OP_WINDOW) { if (height == 0) height = 1200; if (sill == 0) sill = 900; }
        return Rec(HBSchema.K_OPENING, lv, wall, at, width, height == 0 ? 2080 : height, sill, type, hinge);
    }
    /// Places an opening by the lower world coordinate of its span, whichever way the wall was drawn.
    public int OpenAt(int wall, int low, int width, int type, int height = 0, int sill = 0, int hinge = 0)
    {
        int o = HBStore.Find(T, wall); bool alongX = T[o + HBSchema.Y0] == T[o + HBSchema.Y1];
        int a = T[o + (alongX ? HBSchema.X0 : HBSchema.Y0)], b = T[o + (alongX ? HBSchema.X1 : HBSchema.Y1)];
        return Open(wall, b > a ? low - a : a - low - width, width, type, height, sill, hinge);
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

    // ---- strokes: what one press or drag of the hand does, planned by the same kernel functions ----
    int strokeLevel, facing = 90;
    public int Strokes;
    void Stroke(int code)
    {
        if (code != HBRules.OK) throw new Exception($"stroke {Strokes + 1} refused: {HBRules.Text(code)}");
        Strokes++; Commit();
    }
    void Room(int x0, int y0, int x1, int y1) => Stroke(HBRoom.Room(T, ops, strokeLevel, x0, y0, x1, y1));
    void Partition(int x0, int y0, int x1, int y1) => Stroke(HBRoom.Wall(T, ops, strokeLevel, x0, y0, x1, y1, -1));
    int WallAt(int x, int y) => HBTools.NearestWall(T, strokeLevel, x, y, 200, new double[1]);
    void Door(int x, int y) => Stroke(HBPlace.Opening(T, ops, strokeLevel, x, y, -1));
    void Window(int x, int y) => Stroke(HBPlace.Opening(T, ops, strokeLevel, x, y, HBSchema.OP_WINDOW));
    /// Drag along a wall from one point to another.
    void Span(int type, int x0, int y0, int x1, int y1)
    {
        int w = WallAt((x0 + x1) / 2, (y0 + y1) / 2);
        Stroke(HBPlace.OpeningSpan(T, ops, T[w], Math.Abs(x0 - T[w + HBSchema.X0]) + Math.Abs(y0 - T[w + HBSchema.Y0]), Math.Abs(x1 - T[w + HBSchema.X0]) + Math.Abs(y1 - T[w + HBSchema.Y0]), 0, 0, type));
    }
    void Turned() { int f = HBPlace.Facing(ops); if (f >= 0) facing = f; }
    /// One press: back to the nearest wall by itself, else the way the last piece looks.
    void Piece(int type, int x, int y) { int c = HBPlace.Furniture(T, ops, strokeLevel, type, x, y, -(100 + facing), 0, 0); if (c == HBRules.OK) Turned(); Stroke(c); }
    void PieceSpan(int type, int x0, int y0, int x1, int y1) { int c = HBPlace.FurnitureSpan(T, ops, strokeLevel, type, x0, y0, x1, y1, facing); if (c == HBRules.OK) Turned(); Stroke(c); }

    /// The Pipes or Wiring button.
    void Press(int what) { var p = Services.Run(T, what); if (p.Code != HBServices.READY) throw new Exception("services: " + p.Say); Strokes++; }

    /// The example house: 12 x 9 m, every wall on the 500 mm grid, wet rooms over each other in the
    /// south-east corner. Stroke for stroke what docs/WALKTHROUGH.md tells a player to do.
    public static HouseMaker TwoStorey()
    {
        const int W = HBSchema.OP_WINDOW;
        var h = new HouseMaker();
        h.strokeLevel = h.Level(0, 2440, 300);

        h.Room(0, 0, 12000, 9000); h.Room(4500, 0, 7000, 9000); h.Room(7000, 0, 12000, 3000);   // outside; hall and study; bath and utility
        h.Partition(4500, 6500, 7000, 6500); h.Partition(9500, 0, 9500, 3000);
        h.Door(5200, 0); h.Door(12000, 4850); h.Span(HBSchema.OP_PASSAGE, 4500, 2500, 4500, 4000); // front, back, open doorway to the living room
        h.Door(6400, 6500); h.Door(7000, 600); h.Door(7000, 5850); h.Door(11450, 3000);         // study, guest bath, kitchen, utility
        h.Span(W, 1300, 0, 3100, 0); h.Span(W, 7900, 0, 8500, 0); h.Span(W, 10700, 0, 11300, 0); h.Span(W, 12000, 6200, 12000, 8600);
        h.Window(5800, 9000); h.Span(W, 800, 9000, 2600, 9000); h.Window(0, 7000);
        h.Stroke(HBPlace.Stair(h.T, h.ops, h.strokeLevel, 6400, 4700, 270));

        h.Piece(HBSchema.FU_TOILET, 7550, 2500); h.Piece(HBSchema.FU_SINK, 9200, 900); h.Piece(HBSchema.FU_BATH, 9050, 2800);
        h.Piece(HBSchema.FU_STOVE, 10200, 3500); h.Piece(HBSchema.FU_SINK, 8800, 3500); h.Piece(HBSchema.FU_DISHWASHER, 9500, 3500);
        h.Piece(HBSchema.FU_FRIDGE, 7500, 3300); h.PieceSpan(HBSchema.FU_CABINET, 8000, 3500, 8400, 3500); h.Piece(HBSchema.FU_TABLE, 9600, 7300);
        h.PieceSpan(HBSchema.FU_CABINET, 10600, 3500, 11000, 3500); h.Piece(HBSchema.FU_CABINET, 9400, 5300);
        h.Piece(HBSchema.FU_SOFA, 500, 1400); h.Piece(HBSchema.FU_TV, 4200, 1400); h.Piece(HBSchema.FU_COFFEE_TABLE, 1750, 1400);
        h.Piece(HBSchema.FU_ARMCHAIR, 500, 5900); h.Piece(HBSchema.FU_BOOKSHELF, 4300, 6600); h.Piece(HBSchema.FU_ARMCHAIR, 500, 8100); h.Piece(HBSchema.FU_BOOKSHELF, 4300, 7550);
        h.Piece(HBSchema.FU_DESK, 5200, 8200); h.Piece(HBSchema.FU_BOOKSHELF, 5150, 6700);
        h.Piece(HBSchema.FU_WASHER, 9900, 2500); h.Piece(HBSchema.FU_DRYER, 9900, 1750); h.Piece(HBSchema.FU_WATER_HEATER, 9800, 1000);

        h.Stroke(HBRoom.CopyUp(h.T, h.ops, h.strokeLevel, 1));                                   // walls, windows, doors and the bath
        h.strokeLevel = h.T[HBGeom.LevelAbove(h.T, h.strokeLevel)];
        h.Stroke(HBRoom.Delete(h.T, h.ops, h.T[h.WallAt(5200, 6500)]));                          // opens the landing to the north window
        h.Partition(0, 4500, 4500, 4500); h.Door(4500, 7100);
        h.Piece(HBSchema.FU_DESK, 700, 8200); h.Piece(HBSchema.FU_SOFA, 6600, 7600);
        h.Piece(HBSchema.FU_BED, 600, 1700); h.Piece(HBSchema.FU_WARDROBE, 4100, 1300);
        h.Piece(HBSchema.FU_BED, 2000, 5000); h.Piece(HBSchema.FU_WARDROBE, 4100, 5500);
        h.Piece(HBSchema.FU_BED, 8900, 8600); h.Piece(HBSchema.FU_WARDROBE, 8000, 3400); h.Piece(HBSchema.FU_NIGHTSTAND, 7800, 8700); h.Piece(HBSchema.FU_NIGHTSTAND, 10000, 8700); h.Piece(HBSchema.FU_WARDROBE, 9550, 3400);
        h.Piece(HBSchema.FU_TOILET, 9900, 1500); h.Piece(HBSchema.FU_SINK, 9800, 700); h.Piece(HBSchema.FU_SHOWER, 9900, 2450);
        h.Press(HBServices.PLUMBING); h.Press(HBServices.ELECTRIC);
        return h;
    }

    /// Everything the advice warns about, on purpose, in a house that is otherwise built correctly.
    /// It is the counterpart of TwoStorey: the same tools, no thought.
    public static HouseMaker BadLuck()
    {
        const int D = HBSchema.OP_DOOR, W = HBSchema.OP_WINDOW, H = 2440;
        var h = new HouseMaker();
        int g = h.Level(0, H, 300), u = h.Level(H + 300, H, 300);
        // an L: the north-east corner is missing. Returns south, east, north of the wing, north, west, hall left, hall right
        int[] Shell(int lv)
        {
            h.Floor(lv, 0, 0, 10000, 5000); h.Floor(lv, 0, 5000, 6000, 8000);
            return new[] { h.Wall(lv, 0, 0, 10000, 0, true), h.Wall(lv, 10000, 0, 10000, 5000, true), h.Wall(lv, 10000, 5000, 6000, 5000, true), h.Wall(lv, 6000, 8000, 0, 8000, true),
                h.Wall(lv, 0, 8000, 0, 0, true), h.Wall(lv, 3500, 0, 3500, 8000), h.Wall(lv, 6000, 0, 6000, 5000), h.Wall(lv, 6000, 5000, 6000, 8000, true) };
        }
        int[] a = Shell(g);
        h.Stair(g, 5430, 3000, 90, 1000, 3640, 15);                                             // foot towards the front door, in the middle of the house
        h.OpenAt(a[0], 4300, 915, HBSchema.OP_ENTRY); h.OpenAt(a[3], 4000, 915, HBSchema.OP_BACKDOOR); // in at the front, out at the back
        h.OpenAt(a[5], 1200, 813, D, hinge: 1); h.OpenAt(a[6], 1200, 813, D, hinge: 2);
        h.OpenAt(a[0], 1000, 1800, W); h.OpenAt(a[4], 4500, 1800, W); h.OpenAt(a[3], 800, 1800, W); h.OpenAt(a[1], 900, 1500, W); h.OpenAt(a[2], 7300, 1200, W);
        h.Put(g, HBSchema.FU_CABINET, 4750, 1000, 270, 900, 350);                               // the first thing one walks into
        h.Put(g, HBSchema.FU_SOFA, 2300, 1600, 180); h.Put(g, HBSchema.FU_TV, 300, 1600, 0);     // back to the door, nothing behind it
        h.Put(g, HBSchema.FU_DESK, 1700, 6300, 90);                                             // the same
        h.Put(g, HBSchema.FU_STOVE, 9580, 1600, 180); h.Put(g, HBSchema.FU_SINK, 9620, 2370, 180); h.Put(g, HBSchema.FU_FRIDGE, 9530, 740, 180); // cook's back to the door, window behind the flames, water and cold right beside
        h.Put(g, HBSchema.FU_TABLE, 7800, 4000, 90, 1600, 800);

        int[] b = Shell(u); h.Floor(u, 4930, 3520, 5930, 6640, true);
        int bath = h.Wall(u, 3500, 2200, 6000, 2200), ens = h.Wall(u, 8200, 0, 8200, 5000); h.Wall(u, 0, 4000, 3500, 4000);
        h.OpenAt(bath, 3800, 762, D);
        h.OpenAt(b[5], 2400, 813, D, hinge: 1); h.OpenAt(b[6], 2400, 813, D, hinge: 2); h.OpenAt(ens, 2400, 762, D, hinge: 2); // three doors in a row, two bedrooms face to face
        h.OpenAt(b[5], 5900, 813, D);
        h.OpenAt(b[0], 1000, 1200, W); h.OpenAt(b[0], 4900, 600, W); h.OpenAt(b[4], 5700, 1200, W); h.OpenAt(b[2], 6500, 1200, W); h.OpenAt(b[1], 3500, 600, W); h.OpenAt(b[3], 4000, 1200, W);
        h.Put(u, HBSchema.FU_TOILET, 3930, 1000, 0); h.Put(u, HBSchema.FU_SINK, 5690, 340, 180, 500, 480); h.Put(u, HBSchema.FU_BATH, 5550, 1370, 90);  // over the front door
        h.Put(u, HBSchema.FU_BED, 2400, 1000, 180);                                             // toilet behind the head, door out of sight
        h.Put(u, HBSchema.FU_BED, 1120, 6300, 0);                                               // under the window, feet to the door
        h.Put(u, HBSchema.FU_BED, 7100, 1130, 90, 1400);
        h.Put(u, HBSchema.FU_TOILET, 9550, 1600, 180); h.Put(u, HBSchema.FU_SHOWER, 9450, 540, 180); h.Put(u, HBSchema.FU_SINK, 9670, 2500, 180, 600, 480); // over the stove
        return h;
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
