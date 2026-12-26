namespace HouseBuilder
{
    /// Turns records into simple solids for drawing. Two shapes only: an upright bar (a footprint
    /// line with a width, from z0 to z1) and a round rod between two points.
    public static class HBGeom
    {
        public const int BAR = 0, ROD = 1;
        public const int BSTRIDE = 11, B_SHAPE = 0, B_KIND = 1, B_ID = 2, B_X0 = 3, B_Y0 = 4, B_Z0 = 5, B_X1 = 6, B_Y1 = 7, B_Z1 = 8, B_WIDTH = 9, B_MAT = 10;

        public const int M_INTERIOR = 0, M_EXTERIOR = 1, M_FLOOR = 2, M_STAIR = 3, M_GLASS = 4, M_DOOR = 5, M_ENTRY = 6, M_FURNITURE = 7,
            M_CABLE = 8, M_DEVICE = 9, M_LIGHT = 10, M_PANEL = 11, M_COLD = 12, M_HOT = 13, M_DRAIN = 14, M_VENT = 15, M_STUD = 16, M_HEADER = 17, M_PLATE = 18;
        public const int MATERIALS = 19;

        static int Emit(int[] b, int n, int shape, int kind, int id, double x0, double y0, int z0, double x1, double y1, int z1, int width, int mat)
        {
            int p = n * BSTRIDE;
            if (p + BSTRIDE > b.Length) return n;
            b[p] = shape; b[p + 1] = kind; b[p + 2] = id;
            b[p + 3] = HBGrid.Round(x0); b[p + 4] = HBGrid.Round(y0); b[p + 5] = z0;
            b[p + 6] = HBGrid.Round(x1); b[p + 7] = HBGrid.Round(y1); b[p + 8] = z1;
            b[p + 9] = width; b[p + 10] = mat;
            return n + 1;
        }

        public static int Elevation(int[] t, int level)
        {
            int o = HBStore.Find(t, level);
            return o < 0 ? 0 : t[o + HBSchema.LV_ELEV];
        }

        /// The next level up from this one, as a record offset, or -1.
        public static int LevelAbove(int[] t, int level)
        {
            int z = Elevation(t, level), best = -1;
            int end = HBStore.At(t[HBSchema.COUNT]);
            for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
                if (t[o + HBSchema.KIND] == HBSchema.K_LEVEL && t[o + HBSchema.LV_ELEV] > z && (best < 0 || t[o + HBSchema.LV_ELEV] < t[best + HBSchema.LV_ELEV])) best = o;
            return best;
        }

        /// The next level down, as a record offset, or -1.
        public static int LevelBelow(int[] t, int level)
        {
            int z = Elevation(t, level), best = -1;
            int end = HBStore.At(t[HBSchema.COUNT]);
            for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
                if (t[o + HBSchema.KIND] == HBSchema.K_LEVEL && t[o + HBSchema.LV_ELEV] < z && (best < 0 || t[o + HBSchema.LV_ELEV] > t[best + HBSchema.LV_ELEV])) best = o;
            return best;
        }

        /// Id of the lowest level, or 0.
        public static int LowestLevel(int[] t)
        {
            int best = -1, end = HBStore.At(t[HBSchema.COUNT]);
            for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
                if (t[o + HBSchema.KIND] == HBSchema.K_LEVEL && (best < 0 || t[o + HBSchema.LV_ELEV] < t[best + HBSchema.LV_ELEV])) best = o;
            return best < 0 ? 0 : t[best];
        }

        /// Floor to floor height a stair has to climb.
        public static int StairRise(int[] t, int o)
        {
            int up = LevelAbove(t, t[o + HBSchema.LEVEL]);
            int here = HBStore.Find(t, t[o + HBSchema.LEVEL]);
            if (up >= 0) return t[up + HBSchema.LV_ELEV] - t[here + HBSchema.LV_ELEV];
            return t[here + HBSchema.LV_HEIGHT] + 300;
        }

        /// True when the floor above has a void over the upper half of the stair, or there is no floor above.
        public static bool StairHasVoid(int[] t, int o)
        {
            int up = LevelAbove(t, t[o + HBSchema.LEVEL]);
            if (up < 0) return true;
            double run = t[o + HBSchema.S_RUN] * 0.7;
            return !OnFloor(t, t[up], t[o + HBSchema.X0] + run * HBStore.Cos(t[o + HBSchema.S_DIR]), t[o + HBSchema.Y0] + run * HBStore.Sin(t[o + HBSchema.S_DIR]));
        }

        /// x of a floor's left (0) or right (1) edge at a given y.
        public static double FloorEdge(int[] t, int o, int side, double y)
        {
            double k = (y - t[o + HBSchema.Y0]) / (t[o + HBSchema.Y1] - t[o + HBSchema.Y0]);
            return t[o + (side == 0 ? HBSchema.X0 : HBSchema.X1)] + k * t[o + (side == 0 ? HBSchema.FL_SKEW0 : HBSchema.FL_SKEW1)];
        }

        /// Inside a solid floor of the level and not in a void.
        public static bool OnFloor(int[] t, int level, double x, double y)
        {
            bool on = false;
            int end = HBStore.At(t[HBSchema.COUNT]);
            for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
            {
                if (t[o + HBSchema.KIND] != HBSchema.K_FLOOR || t[o + HBSchema.LEVEL] != level) continue;
                if (y < t[o + HBSchema.Y0] || y > t[o + HBSchema.Y1] || x < FloorEdge(t, o, 0, y) || x > FloorEdge(t, o, 1, y)) continue;
                if (t[o + HBSchema.FL_TYPE] == HBSchema.FLOOR_VOID) return false;
                on = true;
            }
            return on;
        }

        /// Solids of one record, appended after the first n. Returns the new count.
        public static int RecordBoxes(int[] t, int o, int[] b, int n)
        {
            int kind = t[o + HBSchema.KIND], id = t[o];
            if (kind == HBSchema.K_LEVEL || kind == HBSchema.K_OPENING || kind == HBSchema.K_ROOM) return n; // openings are drawn with their wall, a room tag not at all
            int z = Elevation(t, t[o + HBSchema.LEVEL]);
            if (kind == HBSchema.K_WALL) return WallBoxes(t, o, b, n, z);
            if (kind == HBSchema.K_FLOOR) return FloorBoxes(t, o, b, n, z);
            double x = t[o + HBSchema.X0], y = t[o + HBSchema.Y0];
            if (kind == HBSchema.K_STAIR)
            {
                int steps = t[o + HBSchema.S_STEPS], rise = StairRise(t, o), run = t[o + HBSchema.S_RUN];
                double c = HBStore.Cos(t[o + HBSchema.S_DIR]), s = HBStore.Sin(t[o + HBSchema.S_DIR]);
                int treads = steps - 1; // the top riser lands on the floor above
                for (int i = 0; i < treads; i++)
                {
                    double a = (double)run * i / treads, e = (double)run * (i + 1) / treads;
                    int top = z + rise * (i + 1) / steps;
                    n = Emit(b, n, BAR, kind, id, x + a * c, y + a * s, top - 180 < z ? z : top - 180, x + e * c, y + e * s, top, t[o + HBSchema.S_WIDTH], M_STAIR);
                }
                return n;
            }
            if (kind == HBSchema.K_FURNITURE)
            {
                double c = HBStore.Cos(t[o + HBSchema.U_ROT]), s = HBStore.Sin(t[o + HBSchema.U_ROT]), h = t[o + HBSchema.U_D] * 0.5; z += HBProps.MountAt(t, o);
                return Emit(b, n, BAR, kind, id, x - h * c, y - h * s, z, x + h * c, y + h * s, z + t[o + HBSchema.U_H], t[o + HBSchema.U_W], M_FURNITURE);
            }
            int type = t[o + HBSchema.R_TYPE], z0 = z + t[o + HBSchema.R_Z0];
            if (kind == HBSchema.K_ELECTRICAL && type != HBSchema.EL_CABLE)
            {
                int size = type == HBSchema.EL_PANEL ? 400 : type == HBSchema.EL_LIGHT ? 200 : 90;
                int tall = type == HBSchema.EL_PANEL ? 700 : type == HBSchema.EL_LIGHT ? 60 : 120;
                int mat = type == HBSchema.EL_PANEL ? M_PANEL : type == HBSchema.EL_LIGHT ? M_LIGHT : M_DEVICE;
                return Emit(b, n, BAR, kind, id, x - size * 0.5, y, z0 - tall / 2, x + size * 0.5, y, z0 + tall / 2, size, mat);
            }
            int width = kind == HBSchema.K_ELECTRICAL ? 14 : t[o + HBSchema.R_SIZE];
            int m = kind == HBSchema.K_ELECTRICAL ? M_CABLE : M_COLD + type;
            return Emit(b, n, ROD, kind, id, x, y, z0, t[o + HBSchema.R_X1], t[o + HBSchema.R_Y1], z + t[o + HBSchema.R_Z1], width, m);
        }

        /// Openings of a wall sorted by offset, as record offsets. Returns how many.
        public static int WallOpenings(int[] t, int wall, int[] list)
        {
            int n = 0;
            int end = HBStore.At(t[HBSchema.COUNT]);
            for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
            {
                if (t[o + HBSchema.KIND] != HBSchema.K_OPENING || t[o + HBSchema.O_WALL] != wall || n >= list.Length) continue;
                int i = n;
                while (i > 0 && t[list[i - 1] + HBSchema.O_OFFSET] > t[o + HBSchema.O_OFFSET]) { list[i] = list[i - 1]; i--; }
                list[i] = o;
                n++;
            }
            return n;
        }

        static int WallBoxes(int[] t, int o, int[] b, int n, int z)
        {
            int[] ops = new int[HBSchema.MAX_OPENINGS];
            int id = t[o], count = WallOpenings(t, id, ops);
            double len = HBStore.WallLength(t, o);
            double x = t[o + HBSchema.X0], y = t[o + HBSchema.Y0];
            double ux = (t[o + HBSchema.X1] - x) / len, uy = (t[o + HBSchema.Y1] - y) / len;
            int thick = t[o + HBSchema.W_THICK], top = z + t[o + HBSchema.W_HEIGHT];
            int mat = t[o + HBSchema.W_ROLE] == HBSchema.ROLE_EXTERIOR ? M_EXTERIOR : M_INTERIOR;
            double from = -thick * 0.5; // reach into the corner so there is no notch
            for (int i = 0; i < count; i++)
            {
                int p = ops[i];
                double a = t[p + HBSchema.O_OFFSET], e = a + t[p + HBSchema.O_WIDTH];
                int sill = z + t[p + HBSchema.O_SILL], head = sill + t[p + HBSchema.O_HEIGHT];
                if (a > from) n = Emit(b, n, BAR, HBSchema.K_WALL, id, x + from * ux, y + from * uy, z, x + a * ux, y + a * uy, top, thick, mat);
                if (sill > z) n = Emit(b, n, BAR, HBSchema.K_WALL, id, x + a * ux, y + a * uy, z, x + e * ux, y + e * uy, sill, thick, mat);
                if (head < top) n = Emit(b, n, BAR, HBSchema.K_WALL, id, x + a * ux, y + a * uy, head, x + e * ux, y + e * uy, top, thick, mat);
                int type = t[p + HBSchema.O_TYPE];
                if (type != HBSchema.OP_PASSAGE)
                    n = Emit(b, n, BAR, HBSchema.K_OPENING, t[p], x + a * ux, y + a * uy, sill, x + e * ux, y + e * uy, head,
                        type == HBSchema.OP_WINDOW ? 24 : 44, type == HBSchema.OP_WINDOW ? M_GLASS : type == HBSchema.OP_DOOR ? M_DOOR : M_ENTRY);
                from = e;
            }
            double to = len + thick * 0.5;
            return Emit(b, n, BAR, HBSchema.K_WALL, id, x + from * ux, y + from * uy, z, x + to * ux, y + to * uy, top, thick, mat);
        }

        static int FloorBoxes(int[] t, int o, int[] b, int n, int z)
        {
            if (t[o + HBSchema.FL_TYPE] == HBSchema.FLOOR_VOID) return n;
            // Slanted edges are drawn as strips; the steps stay hidden under the outer wall.
            bool slant = t[o + HBSchema.FL_SKEW0] != 0 || t[o + HBSchema.FL_SKEW1] != 0;
            int y = t[o + HBSchema.Y0], stop = t[o + HBSchema.Y1];
            while (y < stop)
            {
                int to = slant && y + 250 < stop ? y + 250 : stop;
                double mid = (y + to) * 0.5;
                n = SlabBoxes(t, o, HBGrid.Round(FloorEdge(t, o, 0, mid)), y, HBGrid.Round(FloorEdge(t, o, 1, mid)), to, b, n, z);
                y = to;
            }
            return n;
        }

        static int SlabBoxes(int[] t, int o, int sx0, int sy0, int sx1, int sy1, int[] b, int n, int z)
        {
            int[] r = new int[256]; // rectangles left of this slab once the voids are cut out
            int count = 1;
            r[0] = sx0; r[1] = sy0; r[2] = sx1; r[3] = sy1;
            int end = HBStore.At(t[HBSchema.COUNT]);
            for (int v = HBSchema.HEADER; v < end; v += HBSchema.STRIDE)
            {
                if (t[v + HBSchema.KIND] != HBSchema.K_FLOOR || t[v + HBSchema.LEVEL] != t[o + HBSchema.LEVEL] || t[v + HBSchema.FL_TYPE] != HBSchema.FLOOR_VOID) continue;
                int have = count;
                for (int i = 0; i < have; i++)
                {
                    int q = i * 4;
                    int x0 = r[q], y0 = r[q + 1], x1 = r[q + 2], y1 = r[q + 3];
                    int cx0 = System.Math.Max(x0, t[v + HBSchema.X0]), cy0 = System.Math.Max(y0, t[v + HBSchema.Y0]);
                    int cx1 = System.Math.Min(x1, t[v + HBSchema.X1]), cy1 = System.Math.Min(y1, t[v + HBSchema.Y1]);
                    if (cx0 >= cx1 || cy0 >= cy1) continue;
                    r[q + 2] = cx0; // left part stays in this slot, possibly empty
                    if (count + 3 > 64) continue;
                    count = Rect(r, count, cx1, y0, x1, y1);
                    count = Rect(r, count, cx0, y0, cx1, cy0);
                    count = Rect(r, count, cx0, cy1, cx1, y1);
                }
            }
            int lv = HBStore.Find(t, t[o + HBSchema.LEVEL]);
            int depth = System.Math.Max(20, t[lv + HBSchema.LV_DEPTH]);
            for (int i = 0; i < count; i++)
            {
                int q = i * 4;
                if (r[q + 2] <= r[q] || r[q + 3] <= r[q + 1]) continue;
                double mid = (r[q + 1] + r[q + 3]) * 0.5;
                n = Emit(b, n, BAR, HBSchema.K_FLOOR, t[o], r[q], mid, z - depth, r[q + 2], mid, z, r[q + 3] - r[q + 1], M_FLOOR);
            }
            return n;
        }

        static int Rect(int[] r, int n, int x0, int y0, int x1, int y1)
        {
            if (x0 >= x1 || y0 >= y1) return n;
            int q = n * 4;
            r[q] = x0; r[q + 1] = y0; r[q + 2] = x1; r[q + 3] = y1;
            return n + 1;
        }

        /// Solids of a whole level, or of every level when level is 0.
        public static int LevelBoxes(int[] t, int level, int[] b)
        {
            int n = 0;
            int end = HBStore.At(t[HBSchema.COUNT]);
            for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
                if (level == 0 || t[o + HBSchema.LEVEL] == level) n = RecordBoxes(t, o, b, n);
            return n;
        }
    }
}
