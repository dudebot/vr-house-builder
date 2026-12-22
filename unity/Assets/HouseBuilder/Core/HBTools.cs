namespace HouseBuilder
{
    /// What a hand (or a mouse) needs: snapping, picking and the batches behind each tool.
    public static class HBTools
    {
        /// Where a new point goes: an existing wall end within reach, else the grid.
        public static void SnapPoint(int[] t, int level, double x, double y, int reach, int[] xy)
        {
            double best = (double)reach * reach;
            bool found = false;
            int end = HBStore.At(t[HBSchema.COUNT]);
            for (int w = HBSchema.HEADER; w < end; w += HBSchema.STRIDE)
            {
                if (t[w + HBSchema.KIND] != HBSchema.K_WALL || t[w + HBSchema.LEVEL] != level) continue;
                for (int e = 0; e < 2; e++)
                {
                    int px = t[w + (e == 0 ? HBSchema.X0 : HBSchema.X1)], py = t[w + (e == 0 ? HBSchema.Y0 : HBSchema.Y1)];
                    double dx = px - x, dy = py - y, d = dx * dx + dy * dy;
                    if (d < best) { best = d; xy[0] = px; xy[1] = py; found = true; }
                }
            }
            if (!found) HBGrid.Snap(t[HBSchema.GRID_KIND], t[HBSchema.GRID_SIZE], x, y, xy);
        }

        /// End of a wall being drawn: a wall end within reach, else along a grid direction from the start.
        public static void SnapWallEnd(int[] t, int level, int x0, int y0, double x, double y, int reach, int[] xy)
        {
            SnapPoint(t, level, x, y, reach, xy);
            double dx = xy[0] - x, dy = xy[1] - y;
            bool onEnd = false;
            int end = HBStore.At(t[HBSchema.COUNT]);
            if (dx * dx + dy * dy <= (double)reach * reach)
                for (int w = HBSchema.HEADER; w < end && !onEnd; w += HBSchema.STRIDE)
                    if (t[w + HBSchema.KIND] == HBSchema.K_WALL && t[w + HBSchema.LEVEL] == level && ((t[w + HBSchema.X0] == xy[0] && t[w + HBSchema.Y0] == xy[1]) || (t[w + HBSchema.X1] == xy[0] && t[w + HBSchema.Y1] == xy[1]))) onEnd = true;
            if (onEnd && (xy[0] != x0 || xy[1] != y0)) return;
            int grid = t[HBSchema.GRID_KIND], size = t[HBSchema.GRID_SIZE];
            int[] on = new int[2];
            HBGrid.Snap(grid, size, x0, y0, on);
            if (on[0] == x0 && on[1] == y0) { HBGrid.SnapEnd(grid, size, x0, y0, x, y, xy); return; }
            // starting off the grid, for instance from an old wall end: keep the direction, step by the grid size
            HBGrid.SnapEnd(grid, size, 0, 0, x - x0, y - y0, xy);
            xy[0] += x0; xy[1] += y0;
        }

        /// Record offset of the wall nearest to a point, or -1. along[0] is the distance along it.
        public static int NearestWall(int[] t, int level, double x, double y, double reach, double[] along)
        {
            int best = -1;
            double[] s = new double[1];
            int end = HBStore.At(t[HBSchema.COUNT]);
            for (int w = HBSchema.HEADER; w < end; w += HBSchema.STRIDE)
            {
                if (t[w + HBSchema.KIND] != HBSchema.K_WALL || t[w + HBSchema.LEVEL] != level) continue;
                double d = HBRules.WallDistance(t, w, x, y, s);
                if (d < reach) { reach = d; best = w; along[0] = s[0]; }
            }
            return best;
        }

        /// Width, height and sill for a new opening. which: 0 width, 1 height, 2 sill.
        public static int OpeningSize(int type, int which)
        {
            if (type == HBSchema.OP_WINDOW) return which == 0 ? 1200 : which == 1 ? 1200 : 900;
            if (type == HBSchema.OP_PASSAGE) return which == 0 ? 1500 : which == 1 ? 2130 : 0;
            return which == 0 ? (type == HBSchema.OP_DOOR ? 813 : 915) : which == 1 ? 2080 : 0;
        }

        /// Offset for an opening centred near along, leaving room for framing at the wall ends and its
        /// neighbours; -1 when it does not fit there.
        public static int FitOpening(int[] t, int w, double along, int width)
        {
            const int MARGIN = 115;
            int len = (int)System.Math.Floor(HBStore.WallLength(t, w));
            if (len < width + 2 * MARGIN) return -1;
            int at = HBGrid.Round((along - width * 0.5) / 50) * 50;
            at = System.Math.Max(MARGIN, System.Math.Min(len - width - MARGIN, at));
            int[] ops = new int[HBSchema.MAX_OPENINGS];
            int n = HBGeom.WallOpenings(t, t[w], ops);
            for (int i = 0; i < n; i++)
            {
                int a = t[ops[i] + HBSchema.O_OFFSET], b = a + t[ops[i] + HBSchema.O_WIDTH];
                if (at < b + 2 * HBFrame.PLY && a - 2 * HBFrame.PLY < at + width) return -1;
            }
            return at;
        }

        /// The hole an opening makes, as one solid a little proud of the wall. Returns the new count.
        public static int OpeningOutline(int[] t, int o, int[] b, int n)
        {
            int w = HBStore.Find(t, t[o + HBSchema.O_WALL]), p = n * HBGeom.BSTRIDE;
            if (w < 0 || p + HBGeom.BSTRIDE > b.Length) return n;
            double len = HBStore.WallLength(t, w);
            double ux = (t[w + HBSchema.X1] - t[w + HBSchema.X0]) / len, uy = (t[w + HBSchema.Y1] - t[w + HBSchema.Y0]) / len;
            int a = t[o + HBSchema.O_OFFSET], e = a + t[o + HBSchema.O_WIDTH];
            int z = HBGeom.Elevation(t, t[o + HBSchema.LEVEL]) + t[o + HBSchema.O_SILL];
            b[p] = HBGeom.BAR; b[p + 1] = HBSchema.K_OPENING; b[p + 2] = t[o];
            b[p + 3] = HBGrid.Round(t[w + HBSchema.X0] + ux * a); b[p + 4] = HBGrid.Round(t[w + HBSchema.Y0] + uy * a); b[p + 5] = z;
            b[p + 6] = HBGrid.Round(t[w + HBSchema.X0] + ux * e); b[p + 7] = HBGrid.Round(t[w + HBSchema.Y0] + uy * e); b[p + 8] = z + t[o + HBSchema.O_HEIGHT];
            b[p + 9] = t[w + HBSchema.W_THICK] + 20; b[p + 10] = HBGeom.M_DOOR;
            return n + 1;
        }

        /// A straight stair from (x, y) climbing in direction dir, with comfortable steps for the height of
        /// this level, and the hole it needs in the floor above when there is one.
        public static void AddStair(int[] t, int[] ops, int level, int x, int y, int dir)
        {
            const int WIDTH = 1000, TREAD = 260, RISER = 190;
            int r = HBEdit.Add(ops, HBEdit.OP_PUT, 0, HBSchema.K_STAIR, level);
            int here = HBStore.Find(t, level);
            if (r < 0 || here < 0) return;
            int up = HBGeom.LevelAbove(t, level);
            int rise = up >= 0 ? t[up + HBSchema.LV_ELEV] - t[here + HBSchema.LV_ELEV] : t[here + HBSchema.LV_HEIGHT] + 300;
            int steps = (rise + RISER - 1) / RISER, run = (steps - 1) * TREAD;
            ops[r + HBSchema.X0] = x; ops[r + HBSchema.Y0] = y; ops[r + HBSchema.S_DIR] = dir;
            ops[r + HBSchema.S_WIDTH] = WIDTH; ops[r + HBSchema.S_RUN] = run; ops[r + HBSchema.S_STEPS] = steps;
            int[] hole = new int[4];
            if (up < 0 || !StairHole(ops, r, rise, t[up + HBSchema.LV_DEPTH], hole)) return; // Audit reminds of a stair without a hole
            if (!HBGeom.OnFloor(t, t[up], x + run * 0.7 * HBStore.Cos(dir), y + run * 0.7 * HBStore.Sin(dir))) return;
            int h = HBEdit.Add(ops, HBEdit.OP_PUT, 0, HBSchema.K_FLOOR, t[up]);
            if (h < 0) return;
            System.Array.Copy(hole, 0, ops, h + HBSchema.X0, 4);
            ops[h + HBSchema.FL_TYPE] = HBSchema.FLOOR_VOID;
        }

        /// How far before the lowest step the floor above has to be open at most, and how far the way to the stairs
        /// stays free of walls: a step and a half, and the body.
        public const int STAIR_FOOT = 550;

        /// The hole the stair at a[o] needs in a floor that lies rise higher and is depth thick, so that nobody
        /// bumps their head on the way up or down. False for stairs that are not square to the plan.
        public static bool StairHole(int[] a, int o, int rise, int depth, int[] hole)
        {
            // A body 1900 tall is lifted by up to 500 when it climbs a step, and reaches 300 to each side of its
            // middle. People walk on a slope that begins one tread before the first step (HBView).
            const int TALL = 2400, REACH = 300;
            int dir = a[o + HBSchema.S_DIR], steps = a[o + HBSchema.S_STEPS], run = a[o + HBSchema.S_RUN];
            if (dir % 90 != 0) return false;
            double tread = (double)run / (steps - 1), room = System.Math.Max(0, rise - depth - TALL);
            double start = System.Math.Floor((room * (run + tread) / rise - tread - REACH) / 10) * 10;
            start = System.Math.Max(-STAIR_FOOT, System.Math.Min(run * 0.5, start));
            double c = HBStore.Cos(dir), s = HBStore.Sin(dir), from = start, half = a[o + HBSchema.S_WIDTH] * 0.5;
            double ax = a[o + HBSchema.X0] + from * c, ay = a[o + HBSchema.Y0] + from * s, bx = a[o + HBSchema.X0] + run * c, by = a[o + HBSchema.Y0] + run * s;
            double sideX = System.Math.Abs(s) * half, sideY = System.Math.Abs(c) * half;
            hole[0] = HBGrid.Round(System.Math.Min(ax, bx) - sideX); hole[2] = HBGrid.Round(System.Math.Max(ax, bx) + sideX);
            hole[1] = HBGrid.Round(System.Math.Min(ay, by) - sideY); hole[3] = HBGrid.Round(System.Math.Max(ay, by) + sideY);
            return true;
        }

        /// Id of an opening without a door, or a hole in the floor, at a point of the plan. They have no
        /// solid to point at, so this is how a hand or a mouse gets hold of them. 0 when there is none.
        public static int EmptyAt(int[] t, int level, double x, double y)
        {
            int end = HBStore.At(t[HBSchema.COUNT]);
            double[] s = new double[1];
            for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
            {
                if (t[o + HBSchema.LEVEL] != level) continue;
                if (t[o + HBSchema.KIND] == HBSchema.K_OPENING && t[o + HBSchema.O_TYPE] == HBSchema.OP_PASSAGE)
                {
                    int w = HBStore.Find(t, t[o + HBSchema.O_WALL]);
                    if (HBRules.WallDistance(t, w, x, y, s) < t[w + HBSchema.W_THICK] * 0.5 + 150 && s[0] > t[o + HBSchema.O_OFFSET] && s[0] < t[o + HBSchema.O_OFFSET] + t[o + HBSchema.O_WIDTH]) return t[o];
                }
                else if (t[o + HBSchema.KIND] == HBSchema.K_FLOOR && t[o + HBSchema.FL_TYPE] == HBSchema.FLOOR_VOID
                    && y > t[o + HBSchema.Y0] && y < t[o + HBSchema.Y1] && x > HBGeom.FloorEdge(t, o, 0, y) && x < HBGeom.FloorEdge(t, o, 1, y)) return t[o];
            }
            return 0;
        }

        /// Slides a wall by a vector and takes along what touches it. For callers that think in vectors;
        /// HBRoom.MoveWall says why when it cannot. False when the move is not possible; ops is then empty.
        public static bool MoveWall(int[] t, int[] ops, int id, int dx, int dy)
        {
            int o = HBStore.Find(t, id);
            if (o < 0 || (dx == 0 && dy == 0)) return true;
            double len = HBStore.WallLength(t, o);
            double d = (dy * (double)(t[o + HBSchema.X1] - t[o + HBSchema.X0]) - dx * (double)(t[o + HBSchema.Y1] - t[o + HBSchema.Y0])) / len;
            int code = HBRoom.MoveWall(t, ops, id, HBGrid.Round(d));
            return code == HBRules.OK || code == HBRules.NOTHING;
        }
    }
}
