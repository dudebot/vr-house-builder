using HouseBuilder;
using static HouseBuilder.HBSchema;

/// Small situations with a known answer.
static partial class Scenes
{
    static int[] ops = HBEdit.NewBatch(HBEdit.MAX_OPS), undo = HBEdit.NewBatch(HBEdit.MAX_OPS), got = new int[1];
    static int[] t; static int lv;
    public static int bad;
    static void New() { t = HBStore.Create(1500, 0, 100); ops[0] = 0; int r = HBEdit.Add(ops, 1, 0, K_LEVEL, 0); ops[r + LV_HEIGHT] = 2440; ops[r + LV_DEPTH] = 300; Do(0); lv = 1; }
    static int Do(int code) { if (code != 0) { bad++; Console.WriteLine("WRONG, refused: " + HBRules.Text(code) + " " + Environment.StackTrace.Split('\n')[2].Trim()); return code; } int c = HBEdit.Apply(t, ops, undo); if (c != 0) throw new Exception("planned but refused " + c); return 0; }
    static void Is(string what, object have, object want) { if (!Equals(have, want)) { bad++; Console.WriteLine($"WRONG {what}:\n    {have}\n  should be\n    {want}"); } }
    static List<int> All(int kind) { var l = new List<int>(); for (int i = 0; i < t[COUNT]; i++) if (t[HBStore.At(i) + KIND] == kind) l.Add(HBStore.At(i)); return l; }
    static string Set(string s) => string.Join(" ", s.Split(' ').OrderBy(x => x, StringComparer.Ordinal));
    static string Walls() => Set(string.Join(" ", All(K_WALL).Select(o => { var a = (t[o + X0], t[o + Y0]); var b = (t[o + X1], t[o + Y1]); if (a.CompareTo(b) > 0) (a, b) = (b, a); return $"{a.Item1},{a.Item2}-{b.Item1},{b.Item2}{(t[o + W_ROLE] == 1 ? "E" : "i")}"; })));
    static string Floors() => Set(string.Join(" ", All(K_FLOOR).Select(o => $"{t[o + X0]},{t[o + Y0]}-{t[o + X1]},{t[o + Y1]}{(t[o + FL_TYPE] == 1 ? "hole" : "")}")));
    static int WallAt(int x, int y) { var s = new double[1]; int o = HBTools.NearestWall(t, lv, x, y, 100, s); return o < 0 ? 0 : t[o]; }
    /// 1 when the wall there moves towards (dx, dy) with a positive distance, else -1.
    static int Way(int x, int y, int dx, int dy) { int o = HBStore.Find(t, WallAt(x, y)); return Math.Sign(-(t[o + Y1] - t[o + Y0]) * (long)dx + (t[o + X1] - t[o + X0]) * (long)dy); }

    public static void Run()
    {
        New(); Do(HBRoom.Room(t, ops, lv, 0, 0, 5000, 4000));
        Is("one room", Walls(), Set("0,0-0,4000E 0,0-5000,0E 0,4000-5000,4000E 5000,0-5000,4000E")); Is("its floor", Floors(), "0,0-5000,4000");
        Is("the same room again", HBRoom.Room(t, ops, lv, 5000, 4000, 0, 0), HBRules.NOTHING);
        Do(HBRoom.Room(t, ops, lv, 5000, 0, 9000, 6000));
        Is("a taller neighbour", Walls(), Set("0,0-0,4000E 0,0-5000,0E 0,4000-5000,4000E 5000,0-5000,4000i 5000,0-9000,0E 5000,4000-5000,6000E 5000,6000-9000,6000E 9000,0-9000,6000E"));
        Do(HBRoom.MoveWall(t, ops, WallAt(2500, 4000), Way(2500, 4000, 0, 1) * 1000));
        Is("the shorter one grows", Walls(), Set("0,0-0,5000E 0,0-5000,0E 0,5000-5000,5000E 5000,0-5000,5000i 5000,0-9000,0E 5000,5000-5000,6000E 5000,6000-9000,6000E 9000,0-9000,6000E")); Is("floor too", Floors(), "0,0-5000,5000 5000,0-9000,6000");
        HBRoom.MoveWallFar(t, ops, WallAt(2500, 5000), Way(2500, 5000, 0, 1) * 3000, 100, got);
        Is("as far as its neighbour reaches", Math.Abs(got[0]), 900);
        Do(HBRoom.MoveWall(t, ops, WallAt(5000, 2500), Way(5000, 2500, 1, 0) * 500)); Is("the wall between moves whole", Floors(), "0,0-5500,5000 5500,0-9000,6000");
        // part of a long wall becomes an inner wall
        New(); Do(HBRoom.Room(t, ops, lv, 0, 0, 12000, 9000)); Do(HBRoom.Room(t, ops, lv, 4000, 9000, 8000, 12000));
        Is("an annex on a long wall", Walls(), Set("0,0-0,9000E 0,0-12000,0E 0,9000-4000,9000E 12000,0-12000,9000E 4000,12000-8000,12000E 4000,9000-4000,12000E 4000,9000-8000,9000i 8000,9000-12000,9000E 8000,9000-8000,12000E"));
        New(); Do(HBRoom.Room(t, ops, lv, 0, 0, 12000, 9000)); Do(HBRoom.Room(t, ops, lv, 0, 0, 5000, 4000));
        Is("a room inside a house", Walls(), Set("0,0-0,9000E 0,0-12000,0E 0,4000-5000,4000i 0,9000-12000,9000E 12000,0-12000,9000E 5000,0-5000,4000i")); Is("no second floor", Floors(), "0,0-12000,9000");
        Do(HBRoom.Wall(t, ops, lv, 3000, 0, 3000, 9000, -1));
        Is("a wall across is cut", Walls().Contains("3000,0-3000,4000i 3000,4000-3000,9000i"), true);
        // terrace outside
        New(); Do(HBRoom.Floor(t, ops, lv, -5000, -4000, 5000, 4000, 0)); Do(HBRoom.Room(t, ops, lv, 0, 0, 12000, 9000)); Is("a terrace does not make inner walls", Walls().Contains('i'), false);
        // openings are pushed, and stop the wall when they cannot be
        New(); Do(HBRoom.Room(t, ops, lv, 0, 0, 5000, 4000)); int e = WallAt(5000, 2000); ops[0] = 0; HBEdit.AddOpening(ops, 0, lv, e, 2000, 1200, 1200, 900, OP_WINDOW); Do(0);
        int c = HBRoom.MoveWallFar(t, ops, WallAt(2500, 4000), Way(2500, 4000, 0, 1) * -3500, 100, got); Is("a window stops the wall", (c, Math.Abs(got[0])), (HBRules.OPENING_BLOCKS, 2500));
        Do(0); Is("and is still in it", HBRules.CheckAll(t), true);
        // land on a parallel wall
        New(); Do(HBRoom.Room(t, ops, lv, 0, 0, 5000, 4000)); Do(HBRoom.Room(t, ops, lv, 5000, 0, 7000, 4000));
        c = HBRoom.MoveWallFar(t, ops, WallAt(5000, 2000), Way(5000, 2000, 1, 0) * 1900, 100, got); Is("snaps to the wall beyond", (c, Math.Abs(got[0])), (0, 2000)); Do(c);
        Is("two walls become one", Walls(), Set("0,0-0,4000E 0,0-7000,0E 0,4000-7000,4000E 7000,0-7000,4000E")); Is("one floor left", Floors(), "0,0-7000,4000");
        // up, and over stairs
        New(); Do(HBRoom.Room(t, ops, lv, 0, 0, 8000, 6000)); ops[0] = 0; HBTools.AddStair(t, ops, lv, 2000, 1000, 90); Do(0); Do(HBRoom.CopyUp(t, ops, lv, 1)); Is("copied up with a stair hole", All(K_FLOOR).Count(o => t[o + FL_TYPE] == 1), 1);
        New(); Do(HBRoom.Room(t, ops, lv, 0, 0, 8000, 6000)); ops[0] = 0; HBTools.AddStair(t, ops, lv, 2000, 1000, 90); Do(0);
        ops[0] = 0; int l2 = HBEdit.Add(ops, 1, 0, K_LEVEL, 0); ops[l2 + LV_ELEV] = 2740; ops[l2 + LV_HEIGHT] = 2440; ops[l2 + LV_DEPTH] = 300; Do(0); int up = ops[2];
        Do(HBRoom.Room(t, ops, up, 0, 0, 8000, 6000)); Is("a room drawn over stairs keeps them open", All(K_FLOOR).Count(o => t[o + FL_TYPE] == 1), 1);
        Do(HBRoom.Delete(t, ops, up)); Is("a level goes with all on it", All(K_FLOOR).Count, 1); Is("the last one stays", HBRoom.Delete(t, ops, lv), HBRules.LAST_LEVEL);
        More();
        Console.WriteLine(bad == 0 ? "ok: the scenes" : $"WRONG: {bad} scenes");
    }
    static partial void More();
}
