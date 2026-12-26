namespace HouseBuilder
{
    /// Hard rules refuse an edit. Advice (Audit) never does: it lists what to look at.
    public static class HBRules
    {
        public const int OK = 0, UNKNOWN_KIND = 1, NO_LEVEL = 2, OUT_OF_RANGE = 3, WALL_SHORT = 4, WALL_OVERLAP = 5,
            NO_WALL = 6, OPENING_OUTSIDE = 7, OPENING_OVERLAP = 8, BAD_TYPE = 9, BAD_SIZE = 10, IN_USE = 11, TABLE_FULL = 12, NO_SUCH_ID = 13, STALE = 14, BAD_EDIT = 15, OTHER_HOUSE = 16, BUSY = 17, WALL_FULL = 18,
            NOTHING = 19, ROOM_SMALL = 20, LOOSE = 21, IN_THE_WAY = 22, NO_ROOM = 23, TOO_MUCH = 24, FAR_FROM_WALL = 25, LEVEL_BUILT = 26, LAST_LEVEL = 27, OPENING_BLOCKS = 28, NO_FLOOR = 29, OUTSIDE_DOOR_UP = 30, STAIR_ROOM = 31, STAIRS_HERE = 32, HOLE_TAKEN = 33;

        public const int LIMIT = 30000; // 30 m from the origin each way

        public static string Text(int code)
        {
            switch (code)
            {
                case OK: return "Done.";
                case UNKNOWN_KIND: return "That did not work. Try again.";
                case NO_LEVEL: return "That floor does not exist.";
                case OUT_OF_RANGE: return "That is outside the plot.";
                case WALL_SHORT: return "Too short. Drag further.";
                case WALL_OVERLAP: return "There is a wall here already.";
                case NO_WALL: return "Doors and windows need a wall.";
                case OPENING_OUTSIDE: return "No room here. Try the middle of the wall.";
                case OPENING_OVERLAP: return "Too close to the next door or window.";
                case BAD_TYPE: return "That did not work. Try again.";
                case BAD_SIZE: return "That size is not possible.";
                case IN_USE: return "Something still stands on it.";
                case TABLE_FULL: return "The house is full. Delete something first.";
                case NO_SUCH_ID: return "Someone else deleted that.";
                case STALE: return "Someone else changed that.";
                case OTHER_HOUSE: return "The house was just replaced.";
                case BUSY: return "One moment, try again.";
                case WALL_FULL: return "This wall has no room for more.";
                case BAD_EDIT: return "That did not work. Try again.";
                case NOTHING: return "That is there already.";
                case ROOM_SMALL: return "A room needs at least 0.6 m each way.";
                case LOOSE: return "As far as it goes. A wall would come loose.";
                case IN_THE_WAY: return "Another wall is in the way.";
                case NO_ROOM: return "Something is in the way.";
                case TOO_MUCH: return "Too much at once. Delete parts first.";
                case FAR_FROM_WALL: return "Point at a wall.";
                case LEVEL_BUILT: return "The floor above already has walls. Delete them first.";
                case LAST_LEVEL: return "A house needs at least one floor.";
                case OPENING_BLOCKS: return "A door or window is in the way.";
                case NO_FLOOR: return "There is no floor here.";
                case OUTSIDE_DOOR_UP: return "No outside doors up here. Try a window.";
                case STAIRS_HERE: return "The stairs come up here. Keep the hole free.";
                case HOLE_TAKEN: return "Something stands where the floor above must open.";
                case STAIR_ROOM: return "Not enough room for stairs here.";
                default: return "That did not work. Try again.";
            }
        }

        static bool In(int v, int lo, int hi) { return v >= lo && v <= hi; }
        static bool Spot(int[] t, int o) { return In(t[o], -LIMIT, LIMIT) && In(t[o + 1], -LIMIT, LIMIT); }

        /// Checks one record against the rest of the table.
        public static int CheckRecord(int[] t, int o)
        {
            int kind = t[o + HBSchema.KIND];
            int n = HBSchema.FieldCount(kind);
            if (n == 0) return UNKNOWN_KIND;
            for (int f = HBSchema.F; f < HBSchema.F + n; f++)
            {
                int c = HBSchema.EnumCount(kind, f);
                if (c > 0 && !In(t[o + f], 0, c - 1)) return BAD_TYPE;
            }
            if (kind == HBSchema.K_LEVEL)
            {
                if (t[o + HBSchema.LEVEL] != 0) return NO_LEVEL;
                if (!In(t[o + HBSchema.LV_ELEV], -10000, 20000) || !In(t[o + HBSchema.LV_HEIGHT], 2000, 6000) || !In(t[o + HBSchema.LV_DEPTH], 0, 1000)) return BAD_SIZE;
                return OK;
            }
            if (t[o + HBSchema.R_AUTO] != 0 && (t[o + HBSchema.R_AUTO] != 1 || kind < HBSchema.K_FURNITURE)) return BAD_TYPE;
            if (kind == HBSchema.K_OPENING && !In(t[o + HBSchema.O_STYLE], 0, HBSchema.MAX_STYLES - 1)) return BAD_TYPE;
            if (kind == HBSchema.K_FURNITURE && !In(t[o + HBSchema.U_STYLE], 0, HBSchema.MAX_STYLES - 1)) return BAD_TYPE;
            int lv = HBStore.Find(t, t[o + HBSchema.LEVEL]);
            if (lv < 0 || t[lv + HBSchema.KIND] != HBSchema.K_LEVEL) return NO_LEVEL;
            if (kind == HBSchema.K_WALL) return CheckWall(t, o);
            if (kind == HBSchema.K_OPENING) return CheckOpening(t, o);
            if (!Spot(t, o + HBSchema.X0)) return OUT_OF_RANGE;
            if (kind == HBSchema.K_FLOOR)
            {
                if (!Spot(t, o + HBSchema.X1)) return OUT_OF_RANGE;
                if (t[o + HBSchema.X1] - t[o + HBSchema.X0] < 100 || t[o + HBSchema.Y1] - t[o + HBSchema.Y0] < 100) return BAD_SIZE;
                int a = t[o + HBSchema.X0] + t[o + HBSchema.FL_SKEW0], b = t[o + HBSchema.X1] + t[o + HBSchema.FL_SKEW1];
                if (a > b || !In(a, -LIMIT, LIMIT) || !In(b, -LIMIT, LIMIT)) return BAD_SIZE;
            }
            else if (kind == HBSchema.K_STAIR)
            {
                if (t[o + HBSchema.S_DIR] % 15 != 0 || !In(t[o + HBSchema.S_DIR], 0, 345)) return BAD_SIZE;
                if (!In(t[o + HBSchema.S_WIDTH], 600, 3000) || !In(t[o + HBSchema.S_RUN], 500, 10000) || !In(t[o + HBSchema.S_STEPS], 2, 40)) return BAD_SIZE;
            }
            else if (kind == HBSchema.K_FURNITURE)
            {
                if (t[o + HBSchema.U_ROT] % 15 != 0 || !In(t[o + HBSchema.U_ROT], 0, 345)) return BAD_SIZE;
                if (!In(t[o + HBSchema.U_W], 100, 6000) || !In(t[o + HBSchema.U_D], 20, 6000) || !In(t[o + HBSchema.U_H], 10, 4000)) return BAD_SIZE;
            }
            else if (kind != HBSchema.K_ROOM)
            {
                if (!Spot(t, o + HBSchema.R_X1)) return OUT_OF_RANGE;
                if (!In(t[o + HBSchema.R_Z0], -2000, 8000) || !In(t[o + HBSchema.R_Z1], -2000, 8000)) return OUT_OF_RANGE;
                if (kind == HBSchema.K_ELECTRICAL && !In(t[o + HBSchema.R_SIZE], 0, 99)) return BAD_SIZE;
                if (kind == HBSchema.K_PLUMBING && !In(t[o + HBSchema.R_SIZE], 6, 200)) return BAD_SIZE;
            }
            return OK;
        }

        static int CheckWall(int[] t, int o)
        {
            if (!Spot(t, o + HBSchema.X0) || !Spot(t, o + HBSchema.X1)) return OUT_OF_RANGE;
            if (!In(t[o + HBSchema.W_HEIGHT], 300, 6000) || !In(t[o + HBSchema.W_THICK], 50, 500)) return BAD_SIZE;
            if (HBStore.WallLength(t, o) < 100) return WALL_SHORT;
            int end = HBStore.At(t[HBSchema.COUNT]);
            for (int w = HBSchema.HEADER; w < end; w += HBSchema.STRIDE)
            {
                if (w == o || t[w + HBSchema.KIND] != HBSchema.K_WALL || t[w + HBSchema.LEVEL] != t[o + HBSchema.LEVEL]) continue;
                // Asked both ways: a short wall can lie along a long one that sticks out far past it, and the
                // answer must not depend on which of them came last.
                if (LiesAlong(t, o, w) || LiesAlong(t, w, o)) return WALL_OVERLAP;
            }
            return OK;
        }

        /// Both ends of wall w are on the line of wall o, and they share some length.
        public static bool LiesAlong(int[] t, int o, int w)
        {
            int x0 = t[o + HBSchema.X0], y0 = t[o + HBSchema.Y0];
            double dx = t[o + HBSchema.X1] - x0, dy = t[o + HBSchema.Y1] - y0;
            double ax = t[w + HBSchema.X0] - x0, ay = t[w + HBSchema.Y0] - y0;
            double len = System.Math.Sqrt(dx * dx + dy * dy);
            double off = (dx * ay - dy * ax) / len;
            if (off > 40 || off < -40) return false;
            double bx = t[w + HBSchema.X1] - x0, by = t[w + HBSchema.Y1] - y0;
            off = (dx * by - dy * bx) / len;
            if (off > 40 || off < -40) return false;
            double a = (ax * dx + ay * dy) / len, b = (bx * dx + by * dy) / len;
            return System.Math.Min(len, System.Math.Max(a, b)) - System.Math.Max(0, System.Math.Min(a, b)) > 45;
        }

        static int CheckOpening(int[] t, int o)
        {
            int w = HBStore.Find(t, t[o + HBSchema.O_WALL]);
            if (w < 0 || t[w + HBSchema.KIND] != HBSchema.K_WALL || t[w + HBSchema.LEVEL] != t[o + HBSchema.LEVEL]) return NO_WALL;
            int off = t[o + HBSchema.O_OFFSET], wid = t[o + HBSchema.O_WIDTH];
            if (!In(wid, 300, 6000) || !In(t[o + HBSchema.O_HEIGHT], 300, 4000)) return BAD_SIZE;
            if (off < 0 || t[o + HBSchema.O_SILL] < 0 || off + wid > HBStore.WallLength(t, w)) return OPENING_OUTSIDE;
            if (t[o + HBSchema.O_SILL] + t[o + HBSchema.O_HEIGHT] > t[w + HBSchema.W_HEIGHT]) return OPENING_OUTSIDE;
            int end = HBStore.At(t[HBSchema.COUNT]), others = 0;
            for (int p = HBSchema.HEADER; p < end; p += HBSchema.STRIDE)
            {
                if (p == o || t[p + HBSchema.KIND] != HBSchema.K_OPENING || t[p + HBSchema.O_WALL] != t[o + HBSchema.O_WALL]) continue;
                others++;
                if (others >= HBSchema.MAX_OPENINGS) return WALL_FULL;
                int a = t[p + HBSchema.O_OFFSET];
                if (off < a + t[p + HBSchema.O_WIDTH] && a < off + wid) return OPENING_OVERLAP;
            }
            return OK;
        }

        /// Every record of a house from outside must pass before anyone builds on it.
        public static bool CheckAll(int[] t)
        {
            int end = HBStore.At(t[HBSchema.COUNT]);
            for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE) if (CheckRecord(t, o) != OK) return false;
            return true;
        }

        /// True when something refers to this id.
        public static bool InUse(int[] t, int id)
        {
            int end = HBStore.At(t[HBSchema.COUNT]);
            for (int p = HBSchema.HEADER; p < end; p += HBSchema.STRIDE)
            {
                if (t[p + HBSchema.LEVEL] == id) return true;
                if (t[p + HBSchema.KIND] == HBSchema.K_OPENING && t[p + HBSchema.O_WALL] == id) return true;
            }
            return false;
        }

        // ---- advice ----
        public const int A_OPEN_END = 1, A_CROSSING = 2, A_NO_ENTRY = 3, A_CORNER = 4, A_STEEP = 5, A_TREAD = 6, A_OFF_WALL = 7, A_NO_FLOOR = 8, A_FLOATING = 9, A_STAIR_VOID = 10;

        public static string AdviceText(int code)
        {
            switch (code)
            {
                case A_OPEN_END: return "wall end does not meet another wall";
                case A_CROSSING: return "walls cross without a joint; split one of them";
                case A_NO_ENTRY: return "the house has no entry door";
                case A_CORNER: return "opening is within 115 mm of the wall end, no room for its framing";
                case A_STEEP: return "stair risers are taller than 196 mm";
                case A_TREAD: return "stair treads are shorter than 254 mm";
                case A_OFF_WALL: return "outlet or switch is not on a wall";
                case A_NO_FLOOR: return "level has no floor";
                case A_FLOATING: return "furniture stands in a wall";
                case A_STAIR_VOID: return "stair arrives under a floor with no opening";
                default: return "";
            }
        }

        /// Distance in mm from a point to a wall's centre line; along[0] is how far along it.
        public static double WallDistance(int[] t, int w, double x, double y, double[] along)
        {
            double len = HBStore.WallLength(t, w);
            double ux = (t[w + HBSchema.X1] - t[w + HBSchema.X0]) / len, uy = (t[w + HBSchema.Y1] - t[w + HBSchema.Y0]) / len;
            double px = x - t[w + HBSchema.X0], py = y - t[w + HBSchema.Y0];
            double s = px * ux + py * uy;
            double c = s < 0 ? 0 : s > len ? len : s;
            double dx = px - c * ux, dy = py - c * uy;
            along[0] = s;
            return System.Math.Sqrt(dx * dx + dy * dy);
        }

        static int Note(int[] list, int n, int code, int id)
        {
            if (n * 2 + 1 < list.Length) { list[n * 2] = code; list[n * 2 + 1] = id; }
            return n + 1;
        }

        /// Fills list with pairs (advice code, id). Returns how many there are.
        public static int Audit(int[] t, int[] list)
        {
            int n = 0;
            int end = HBStore.At(t[HBSchema.COUNT]);
            bool entry = false;
            double[] s = new double[1];
            for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
            {
                int kind = t[o + HBSchema.KIND], id = t[o], level = t[o + HBSchema.LEVEL];
                if (kind == HBSchema.K_LEVEL)
                {
                    bool has = false;
                    for (int p = HBSchema.HEADER; p < end; p += HBSchema.STRIDE) if (t[p + HBSchema.KIND] == HBSchema.K_FLOOR && t[p + HBSchema.LEVEL] == id) has = true;
                    if (!has) n = Note(list, n, A_NO_FLOOR, id);
                }
                else if (kind == HBSchema.K_WALL)
                {
                    bool a = false, b = false, cross = false;
                    double len = HBStore.WallLength(t, o);
                    for (int w = HBSchema.HEADER; w < end; w += HBSchema.STRIDE)
                    {
                        if (w == o || t[w + HBSchema.KIND] != HBSchema.K_WALL || t[w + HBSchema.LEVEL] != level) continue;
                        double reach = t[w + HBSchema.W_THICK] * 0.5 + 5;
                        if (WallDistance(t, w, t[o + HBSchema.X0], t[o + HBSchema.Y0], s) <= reach) a = true;
                        if (WallDistance(t, w, t[o + HBSchema.X1], t[o + HBSchema.Y1], s) <= reach) b = true;
                        if (t[w] > id && Crosses(t, o, w)) cross = true;
                    }
                    if (!a || !b) n = Note(list, n, A_OPEN_END, id);
                    if (cross) n = Note(list, n, A_CROSSING, id);
                }
                else if (kind == HBSchema.K_OPENING)
                {
                    if (t[o + HBSchema.O_TYPE] == HBSchema.OP_ENTRY) entry = true;
                    int w = HBStore.Find(t, t[o + HBSchema.O_WALL]);
                    double rest = HBStore.WallLength(t, w) - t[o + HBSchema.O_OFFSET] - t[o + HBSchema.O_WIDTH];
                    if (t[o + HBSchema.O_OFFSET] < 115 || rest < 115) n = Note(list, n, A_CORNER, id);
                }
                else if (kind == HBSchema.K_STAIR)
                {
                    int steps = t[o + HBSchema.S_STEPS];
                    if (HBGeom.StairRise(t, o) > 196.0 * steps) n = Note(list, n, A_STEEP, id);
                    if (t[o + HBSchema.S_RUN] < 254.0 * (steps - 1)) n = Note(list, n, A_TREAD, id);
                    if (!HBGeom.StairHasVoid(t, o)) n = Note(list, n, A_STAIR_VOID, id);
                }
                else if (kind == HBSchema.K_FURNITURE || (kind == HBSchema.K_ELECTRICAL && (t[o + HBSchema.R_TYPE] == HBSchema.EL_OUTLET || t[o + HBSchema.R_TYPE] == HBSchema.EL_SWITCH)))
                {
                    bool on = false;
                    for (int w = HBSchema.HEADER; w < end && !on; w += HBSchema.STRIDE)
                        if (t[w + HBSchema.KIND] == HBSchema.K_WALL && t[w + HBSchema.LEVEL] == level && WallDistance(t, w, t[o + HBSchema.X0], t[o + HBSchema.Y0], s) <= t[w + HBSchema.W_THICK] * 0.5 + 30) on = true;
                    if (kind == HBSchema.K_FURNITURE && on) n = Note(list, n, A_FLOATING, id);
                    if (kind == HBSchema.K_ELECTRICAL && !on) n = Note(list, n, A_OFF_WALL, id);
                }
            }
            if (!entry) n = Note(list, n, A_NO_ENTRY, 0);
            return n;
        }

        /// True when two walls cross in the middle of both.
        public static bool Crosses(int[] t, int a, int b)
        {
            double ax = t[a + HBSchema.X0], ay = t[a + HBSchema.Y0], rx = t[a + HBSchema.X1] - ax, ry = t[a + HBSchema.Y1] - ay;
            double bx = t[b + HBSchema.X0], by = t[b + HBSchema.Y0], sx = t[b + HBSchema.X1] - bx, sy = t[b + HBSchema.Y1] - by;
            double d = rx * sy - ry * sx;
            if (d == 0) return false;
            double u = ((bx - ax) * sy - (by - ay) * sx) / d, v = ((bx - ax) * ry - (by - ay) * rx) / d;
            double la = HBStore.WallLength(t, a), lb = HBStore.WallLength(t, b);
            double ma = 105 / la, mb = 105 / lb; // a little more than the shortest wall, so rounding cannot leave a cross that no cut could mend
            return u > ma && u < 1 - ma && v > mb && v < 1 - mb;
        }
    }
}
