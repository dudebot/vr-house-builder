using HouseBuilder;
using static HouseBuilder.HBSchema;

static partial class Scenes
{
    static (int x, int y, int rot, int w) Piece() { int o = HBEdit.OpAt(0) + 1; return (ops[o + X0], ops[o + Y0], ops[o + U_ROT], ops[o + U_W]); }
    static (int at, int w, int type, int hinge) Hole() { int o = HBEdit.OpAt(0) + 1; return (ops[o + O_OFFSET], ops[o + O_WIDTH], ops[o + O_TYPE], ops[o + O_HINGE]); }

    static partial void More()
    {
        // a house saved before format 2
        string old = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "version1.txt")); var b = HBPack.FromText(old); t = HBStore.Create(1500, 0, 100);
        Is("version of the old house", (int)b[2], 1); Is("the old house loads", HBPack.Unpack(b, t), HBPack.OK); Is("all of it", t[COUNT], 295); Is("and passes the rules", HBRules.CheckAll(t), true);
        var again = HBStore.Create(1500, 0, 100); Is("saved anew it is the same house", HBPack.Unpack(HBPack.Pack(t), again) == 0 && again.AsSpan().SequenceEqual(t), true);

        // doors
        New(); Do(HBRoom.Room(t, ops, lv, 0, 0, 8000, 6000)); Do(HBRoom.Room(t, ops, lv, 0, 0, 5000, 6000));
        Do(HBPlace.Opening(t, ops, lv, 1000, 0, -1)); Is("the first outside door is the front door", Hole().type, OP_ENTRY); int front = ops[2];
        Do(HBPlace.Opening(t, ops, lv, 7000, 0, -1)); Is("the next a back door", Hole().type, OP_BACKDOOR);
        Do(HBPlace.Opening(t, ops, lv, 5000, 3000, -1)); Is("inside it is a door", Hole().type, OP_DOOR);
        Do(HBPlace.OpeningSpan(t, ops, WallAt(3000, 6000), 1000, 2500, 0, 0, -1)); Is("pulled wide it is a doorway", (Hole().w, Hole().type), (1500, OP_PASSAGE));
        Do(HBPlace.OpeningMove(t, ops, front, 0, 3000)); Is("slid to another wall", t[HBStore.Find(t, front) + O_WALL], WallAt(0, 3000));
        Is("not on top of another", HBPlace.OpeningSpan(t, ops, WallAt(0, 3000), 3000, 4000, 0, 0, OP_WINDOW), HBRules.OPENING_OVERLAP);
        Is("no door into the air", Up(() => HBPlace.Opening(t, ops, lv, 1000, 0, -1)), HBRules.OUTSIDE_DOOR_UP);

        // furniture
        New(); Do(HBRoom.Room(t, ops, lv, 0, 0, 5000, 4000));
        Do(HBPlace.Furniture(t, ops, lv, FU_SOFA, 600, 2000, -100, 0, 0)); Is("a sofa turns its back to the wall", Piece(), (85 + 15 + 450, 2000, 0, 2100));
        Do(HBPlace.Furniture(t, ops, lv, FU_CABINET, 700, 3300, -100, 0, 0)); Is("a cabinet fits itself in the corner of the other wall", (Piece().rot, HBPlace.Blocked(t, lv, ops[2], FU_CABINET, Piece().x, Piece().y, Piece().rot, 1800, 610, 914)), (270, false));
        Do(HBPlace.FurnitureSpan(t, ops, lv, FU_CABINET, 4900, 300, 4900, 2300, 0)); Is("a counter as long as the drag", (Piece().rot, Piece().w), (180, 2000)); int counter = ops[2];
        Do(HBPlace.FurnitureStretch(t, ops, counter, HBPlace.FurnitureGrip(t, counter, 4600, 2250, 200), 4600, 2800)); Is("pulled longer", Piece().w > 2300, true);
        Is("a bed in the middle of nowhere keeps the direction given", Far(() => HBPlace.Furniture(t, ops, lv, FU_BED, 20000, 20000, -370, 0, 0), () => Piece().rot), 270);
        Do(HBPlace.Furniture(t, ops, lv, FU_RUG, 2500, 2000, -100, 0, 0)); Do(HBPlace.Furniture(t, ops, lv, FU_COFFEE_TABLE, 2500, 2000, -100, 0, 0)); Is("a table stands on a rug", (Piece().x, Piece().y), (2500, 2000));
        var list = new int[8]; int n = HBPlace.Pick(t, lv, 2500, 2000, 0, 50, 0, list); Is("point at table on rug: table, rug, floor", string.Join(" ", list.Take(n).Select(i => KindName(t[HBStore.Find(t, i) + KIND]))), "furniture furniture floors");

        // things that hang, and looks
        New(); Do(HBRoom.Room(t, ops, lv, 0, 0, 5000, 4000)); Do(HBPlace.Furniture(t, ops, lv, FU_CABINET, 1500, 300, -100, 0, 0));
        Do(HBPlace.Furniture(t, ops, lv, FU_UPPER_CABINET, 1500, 200, -100, 0, 0)); Is("a wall cabinet hangs over the counter", (Piece().x, Piece().rot, HBProps.MountAt(t, HBStore.Find(t, ops[2]))), (1500, 90, 1372));
        Is("not over a fridge", Far(() => { Do(HBPlace.Furniture(t, ops, lv, FU_FRIDGE, 3800, 300, -100, 0, 0)); return HBPlace.Blocked(t, lv, 0, FU_UPPER_CABINET, 3800, 260, 90, 900, 330, 760) ? 0 : 1; }, () => 0), 0);
        Do(HBPlace.FurnitureAs(t, ops, lv, FU_BED, 4, 300, 2500, -100, 0, 0, 0)); Is("a daybed comes in its own size", (Piece().w, t[HBStore.Find(t, ops[2]) + U_STYLE]), (2030, 4)); int daybed = ops[2];
        Do(HBPlace.FurnitureStyle(t, ops, daybed, 1)); Is("and as another bed in a bed's", (Piece().w, t[HBStore.Find(t, daybed) + U_STYLE], t[HBStore.Find(t, daybed) + U_D]), (1600, 1, 2050));
        Do(HBPlace.OpeningAs(t, ops, lv, 2500, 4000, OP_BACKDOOR, HBCatalog.B_PATIO, 0, 0, -1)); Is("a patio door is wide", (Hole().w, Hole().type, t[HBStore.Find(t, ops[2]) + O_STYLE]), (1830, OP_BACKDOOR, HBCatalog.B_PATIO)); int patio = ops[2];
        Do(HBPlace.OpeningResize(t, ops, patio, 1, t[HBStore.Find(t, patio) + O_OFFSET] + 2100)); Is("and may be wider without turning into a doorway", (Hole().w, Hole().type), (2100, OP_BACKDOOR));
        Do(HBPlace.OpeningStyle(t, ops, patio, HBCatalog.B_SOLID)); Is("with one leaf it is narrow again", Hole().w, 915);
        Do(HBPlace.OpeningResize(t, ops, patio, 1, t[HBStore.Find(t, patio) + O_OFFSET] + 1500)); Is("pulled wide it loses its look with its leaf", (Hole().type, t[HBStore.Find(t, patio) + O_STYLE]), (OP_PASSAGE, 0));

        // a kitchen row by hand, aimed roughly
        New(); Do(HBRoom.Room(t, ops, lv, 0, 0, 5000, 4000)); int left = 0;
        foreach (var (type, at) in new[] { (FU_FRIDGE, 480), (FU_CABINET, 0), (FU_SINK, 1750), (FU_DISHWASHER, 2480), (FU_STOVE, 3200), (FU_CABINET, 1) })
            if (type == FU_CABINET) { int x = at == 0 ? 1100 : 3600; Do(HBPlace.FurnitureSpan(t, ops, lv, type, x, 300, x + 320, 300, 0)); } else Do(HBPlace.Furniture(t, ops, lv, type, at, 400, -100, 0, 0));
        foreach (int o in All(K_FURNITURE).OrderBy(o => t[o + X0])) { int a = t[o + X0] - t[o + U_W] / 2; if (left > 0) Is("no gap in the row", Math.Abs(a - left) <= 1, true); left = a + t[o + U_W]; }
        // the tap that landed 50 mm off
        New(); Do(HBRoom.Room(t, ops, lv, 0, 0, 12000, 9000)); Do(HBRoom.Room(t, ops, lv, 7000, 0, 12000, 3000)); Do(HBRoom.Wall(t, ops, lv, 9500, 0, 9500, 3000, -1)); Do(HBPlace.Opening(t, ops, lv, 11400, 3000, -1)); Is("a door where it was tapped", Hole().at, 200);

        // walls take along what belongs to them
        New(); Do(HBRoom.Room(t, ops, lv, 0, 0, 5000, 4000)); Do(HBPlace.Furniture(t, ops, lv, FU_SOFA, 600, 2000, -100, 0, 0)); int sofa = ops[2];
        ops[0] = 0; int d = HBEdit.Add(ops, 1, 0, K_ELECTRICAL, lv); ops[d + X0] = 85; ops[d + Y0] = 1000; ops[d + R_X1] = 0; ops[d + R_Y1] = 1000; ops[d + R_Z0] = ops[d + R_Z1] = 400; ops[d + R_TYPE] = EL_OUTLET; ops[d + R_AUTO] = 1; Do(0); int plug = ops[2];
        Do(HBRoom.MoveWall(t, ops, WallAt(0, 2000), Way(0, 2000, 1, 0) * -700)); Is("the sofa stays at its wall", t[HBStore.Find(t, sofa) + X0], 550 - 700); Is("the outlet too, still drawn by the services", (t[HBStore.Find(t, plug) + X0], t[HBStore.Find(t, plug) + R_AUTO]), (85 - 700, 1));
        Do(HBRoom.Delete(t, ops, WallAt(-700, 2000))); Is("a wall takes its outlet along", HBStore.Find(t, plug), -1); Is("not the sofa", HBStore.Find(t, sofa) > 0, true);

        // stairs
        New(); Do(HBRoom.Room(t, ops, lv, 0, 0, 8000, 6000)); Do(HBRoom.CopyUp(t, ops, lv, 1)); Do(HBPlace.Stair(t, ops, lv, 600, 1500, -1)); int stair = ops[2];
        Is("stairs climb along the wall", HBPlace.Facing(ops) % 180, 90); Is("with a hole", HBRoom.HoleOf(t, HBStore.Find(t, stair)) > 0, true);
        Do(HBPlace.StairMove(t, ops, stair, 7400, 1500, -1)); Is("moved with the hole", (HBRoom.HoleOf(t, HBStore.Find(t, stair)) > 0, All(K_FLOOR).Count(o => t[o + FL_TYPE] == 1)), (true, 1));
        // head room: a body 1900 tall, lifted 500 by a step, 300 to each side of its middle, on the slope of HBView, everywhere from before the foot to the top
        foreach (int high in new[] { 2440, 2700, 3000, 3600 })
        {
            New(); t[HEADER + LV_HEIGHT] = high; Do(HBRoom.Room(t, ops, lv, 0, 0, 12000, 9000)); Do(HBPlace.Stair(t, ops, lv, 6000, 6500, 270)); Do(HBRoom.CopyUp(t, ops, lv, 1));
            int st = All(K_STAIR)[0], ho = All(K_FLOOR).First(o => t[o + FL_TYPE] == 1); double tread = t[st + S_RUN] / (t[st + S_STEPS] - 1.0), foot = t[st + Y0], least = 1e9;
            for (double q = -3000; q <= t[st + S_RUN]; q += 5)
            {
                double feet = Math.Max(0, (q + tread) * (high + 300) / (t[st + S_RUN] + tread)), y = foot - q; if (y + 300 > t[ho + Y1]) least = Math.Min(least, high - feet);
            }
            Is($"head room under a {high} ceiling", least >= 2400, true); Is("the hole is not longer than it must be", t[ho + Y1] - foot <= HBTools.STAIR_FOOT, true);
        }
        Is("no wall across the stairs upstairs", Up2(() => HBRoom.Wall(t, ops, lv, 0, 5000, 12000, 5000, -1)), HBRules.STAIRS_HERE);
        New(); Do(HBRoom.Room(t, ops, lv, 0, 0, 12000, 9000)); Do(HBRoom.CopyUp(t, ops, lv, 1)); Up2(() => { Do(HBRoom.Wall(t, ops, lv, 0, 5000, 12000, 5000, -1)); return 0; });
        Is("no stairs under a wall upstairs", HBPlace.Stair(t, ops, lv, 6000, 6500, 270), HBRules.HOLE_TAKEN);
        Is("no stairs in a cupboard", Far(() => { Do(HBRoom.Room(t, ops, lv, 20000, 20000, 21500, 21500)); return 0; }, () => HBPlace.Stair(t, ops, lv, 20700, 20700, -1)), HBRules.STAIR_ROOM);
    }
    static int Up(Func<int> f) { Do(HBRoom.CopyUp(t, ops, lv, 1)); int was = lv; lv = t[HBGeom.LevelAbove(t, lv)]; int c = f(); lv = was; return c; }
    static int Up2(Func<int> f) { int was = lv; lv = t[HBGeom.LevelAbove(t, lv)]; int c = f(); lv = was; return c; }
    static T Far<T>(Func<int> f, Func<T> g) { int c = f(); if (c != 0) Is("placing", HBRules.Text(c), "Done."); return g(); }
}
