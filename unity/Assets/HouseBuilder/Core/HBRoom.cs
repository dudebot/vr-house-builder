namespace HouseBuilder
{
    /// Rooms, walls and floors by gesture. Every planner looks at the house t, never changes it, and leaves
    /// one batch in ops: one undo step, one network event. It answers with a rule code; OK means the batch
    /// will be accepted by this house. Inside, a planner works on a copy of the house (w) and notes the ids
    /// it touches (log); Finish turns the difference into operations.
    public static class HBRoom
    {
        public const int INNER = 115, OUTER = 170;   // wall thickness
        const int ALONG = 40;                        // two walls this close to one line count as one line (as in HBRules)
        const int SHORT = 100, LEAST_ROOM = 600, PULL = 150;

        // ---------------------------------------------------------------- the working copy

        public static int[] Copy(int[] t)
        {
            int[] w = new int[t.Length];
            System.Array.Copy(t, 0, w, 0, t.Length);
            return w;
        }

        public static int[] NewLog() { return new int[HBEdit.MAX_OPS + 2]; }

        /// Notes that a record is about to change.
        public static void Mark(int[] log, int id)
        {
            int n = log[0];
            for (int i = n; i > 0; i--) if (log[i] == id) return;
            if (n > HBEdit.MAX_OPS || n < 0) return; // one more than fits already says so
            log[0] = n + 1;
            log[n + 1] = id;
        }

        /// A new empty record. Offset, or -1 when the table is full. Records already there keep their offsets.
        public static int New(int[] w, int[] log, int kind, int level)
        {
            int n = w[HBSchema.COUNT];
            if (n >= HBStore.Capacity(w)) log[0] = -1;
            if (log[0] < 0) return -1;
            int o = HBStore.At(n), id = w[HBSchema.NEXT_ID];
            w[HBSchema.COUNT] = n + 1;
            w[HBSchema.NEXT_ID] = id + 1;
            for (int i = 0; i < HBSchema.STRIDE; i++) w[o + i] = 0;
            w[o] = id; w[o + HBSchema.KIND] = kind; w[o + HBSchema.LEVEL] = level;
            if (log[0] <= HBEdit.MAX_OPS) { log[0] = log[0] + 1; log[log[0]] = id; }
            return o;
        }

        /// Offsets behind this record move down by one.
        public static void Remove(int[] w, int[] log, int id)
        {
            Mark(log, id);
            HBStore.Delete(w, id);
        }

        /// Writes the difference between t and w into ops and checks it.
        public static int Finish(int[] t, int[] w, int[] log, int[] ops)
        {
            ops[0] = 0;
            if (log[0] < 0) return HBRules.TABLE_FULL;
            if (log[0] > HBEdit.MAX_OPS) return HBRules.TOO_MUCH;
            int next = t[HBSchema.NEXT_ID], n = log[0], code = HBRules.OK;
            for (int i = 1; i <= n; i++)
            {
                int id = log[i];
                if (id >= next || HBStore.Find(w, id) >= 0) continue;
                if (HBEdit.Add(ops, HBEdit.OP_DELETE, id, 0, 0) < 0) { ops[0] = 0; return HBRules.TOO_MUCH; }
            }
            for (int i = 1; i <= n && code == HBRules.OK; i++)
            {
                int id = log[i], o = HBStore.Find(w, id);
                if (o < 0) continue;
                if (id < next) { int was = HBStore.Find(t, id); if (was >= 0 && HBStore.Same(t, was, w, o)) continue; }
                int r = HBEdit.Add(ops, HBEdit.OP_PUT, 0, 0, 0);
                if (r < 0) { ops[0] = 0; return HBRules.TOO_MUCH; }
                System.Array.Copy(w, o, ops, r, HBSchema.STRIDE);
                if (id >= next) ops[r] = -id;
                if (ops[r + HBSchema.LEVEL] >= next) ops[r + HBSchema.LEVEL] = -ops[r + HBSchema.LEVEL];
                if (ops[r + HBSchema.KIND] == HBSchema.K_OPENING && ops[r + HBSchema.O_WALL] >= next) ops[r + HBSchema.O_WALL] = -ops[r + HBSchema.O_WALL];
                code = HBRules.CheckRecord(w, o);
            }
            if (code == HBRules.OK && ops[0] == 0) return HBRules.NOTHING;
            for (int i = 1; i <= n && code == HBRules.OK; i++) code = OverHole(t, w, log[i]);
            if (code == HBRules.OK && HBEdit.TooBig(t, ops)) code = HBRules.TOO_MUCH;
            if (code != HBRules.OK) ops[0] = 0;
            return code;
        }

        /// Refuses what the edit from t to w puts over a hole in the floor: a wall or piece moved over a hole, or a
        /// hole opened under one. What was like that before may stay.
        public static int OverHole(int[] t, int[] w, int id)
        {
            int o = HBStore.Find(w, id);
            if (o < 0) return HBRules.OK;
            int kind = w[o + HBSchema.KIND], end = HBStore.At(w[HBSchema.COUNT]);
            bool hole = kind == HBSchema.K_FLOOR && w[o + HBSchema.FL_TYPE] == HBSchema.FLOOR_VOID;
            if (!hole && kind != HBSchema.K_WALL && kind != HBSchema.K_FURNITURE) return HBRules.OK;
            for (int p = HBSchema.HEADER; p < end; p += HBSchema.STRIDE)
            {
                if (w[p + HBSchema.LEVEL] != w[o + HBSchema.LEVEL]) continue;
                int other = w[p + HBSchema.KIND];
                if (hole ? other != HBSchema.K_WALL && other != HBSchema.K_FURNITURE : other != HBSchema.K_FLOOR || w[p + HBSchema.FL_TYPE] != HBSchema.FLOOR_VOID) continue;
                int h = hole ? o : p, thing = hole ? p : o;
                if (!StandsOver(w, thing, h)) continue;
                int h0 = HBStore.Find(t, w[h]), thing0 = HBStore.Find(t, w[thing]);
                if (h0 >= 0 && thing0 >= 0 && StandsOver(t, thing0, h0)) continue;
                return hole ? HBRules.HOLE_TAKEN : HBRules.STAIRS_HERE;
            }
            return HBRules.OK;
        }

        /// Whether a wall's middle line or a piece of furniture reaches more than 20 mm into a hole.
        static bool StandsOver(int[] t, int o, int h)
        {
            int x0 = t[h + HBSchema.X0] + 20, y0 = t[h + HBSchema.Y0] + 20, x1 = t[h + HBSchema.X1] - 20, y1 = t[h + HBSchema.Y1] - 20;
            if (t[o + HBSchema.KIND] == HBSchema.K_WALL) return Clip(t, o, x0, y0, x1, y1, new double[4]);
            double c = System.Math.Abs(HBStore.Cos(t[o + HBSchema.U_ROT])), s = System.Math.Abs(HBStore.Sin(t[o + HBSchema.U_ROT]));
            double hx = (c * t[o + HBSchema.U_D] + s * t[o + HBSchema.U_W]) * 0.5, hy = (s * t[o + HBSchema.U_D] + c * t[o + HBSchema.U_W]) * 0.5;
            return t[o + HBSchema.X0] + hx > x0 && t[o + HBSchema.X0] - hx < x1 && t[o + HBSchema.Y0] + hy > y0 && t[o + HBSchema.Y0] - hy < y1;
        }

        // ---------------------------------------------------------------- small questions

        /// On a solid floor of this level. A hole in the floor still counts.
        public static bool FloorAt(int[] t, int level, double x, double y)
        {
            int end = HBStore.At(t[HBSchema.COUNT]);
            for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
            {
                if (t[o + HBSchema.KIND] != HBSchema.K_FLOOR || t[o + HBSchema.LEVEL] != level || t[o + HBSchema.FL_TYPE] != HBSchema.FLOOR_SOLID) continue;
                if (y < t[o + HBSchema.Y0] || y > t[o + HBSchema.Y1]) continue;
                if (x >= HBGeom.FloorEdge(t, o, 0, y) && x <= HBGeom.FloorEdge(t, o, 1, y)) return true;
            }
            return false;
        }

        /// How many sides of a wall have house behind them, at a distance s along it: 2 makes it an inner wall.
        /// House is floor with another wall beyond it; floor that only ends is a terrace.
        public static int Sides(int[] t, int o, double s)
        {
            double len = HBStore.WallLength(t, o);
            double ux = (t[o + HBSchema.X1] - t[o + HBSchema.X0]) / len, uy = (t[o + HBSchema.Y1] - t[o + HBSchema.Y0]) / len;
            double x = t[o + HBSchema.X0] + ux * s, y = t[o + HBSchema.Y0] + uy * s;
            int level = t[o + HBSchema.LEVEL], end = HBStore.At(t[HBSchema.COUNT]), n = 0;
            for (int side = -1; side < 2; side += 2)
            {
                if (!FloorAt(t, level, x - uy * 200 * side, y + ux * 200 * side)) continue;
                bool wall = false;
                for (int q = HBSchema.HEADER; q < end && !wall; q += HBSchema.STRIDE)
                    if (q != o && t[q + HBSchema.KIND] == HBSchema.K_WALL && t[q + HBSchema.LEVEL] == level) wall = CrossAt(t, q, x, y, -uy * side, ux * side, 0) > 150;
                if (wall) n++;
            }
            return n;
        }

        static void SetRole(int[] w, int[] log, int o, int role)
        {
            int was = w[o + HBSchema.W_ROLE];
            if (was == role) return;
            Mark(log, w[o]);
            w[o + HBSchema.W_ROLE] = role;
            if (w[o + HBSchema.W_THICK] == (was == HBSchema.ROLE_INTERIOR ? INNER : OUTER)) w[o + HBSchema.W_THICK] = role == HBSchema.ROLE_INTERIOR ? INNER : OUTER;
            if (role != HBSchema.ROLE_INTERIOR) return;
            // the way out is now a door between two rooms
            int id = w[o], end = HBStore.At(w[HBSchema.COUNT]);
            for (int p = HBSchema.HEADER; p < end; p += HBSchema.STRIDE)
                if (w[p + HBSchema.KIND] == HBSchema.K_OPENING && w[p + HBSchema.O_WALL] == id && (w[p + HBSchema.O_TYPE] == HBSchema.OP_ENTRY || w[p + HBSchema.O_TYPE] == HBSchema.OP_BACKDOOR))
                {
                    Mark(log, w[p]);
                    w[p + HBSchema.O_TYPE] = HBSchema.OP_DOOR;
                }
        }

        static int RoleOf(int[] w, int o)
        {
            return Sides(w, o, HBStore.WallLength(w, o) * 0.5) == 2 ? HBSchema.ROLE_INTERIOR : HBSchema.ROLE_EXTERIOR;
        }

        /// Cuts a wall in two at a distance s from its start. Returns the id of the second part, or 0 when an
        /// opening is in the way or a part would be too short.
        static int Split(int[] w, int[] log, int id, double s)
        {
            int o = HBStore.Find(w, id);
            double len = HBStore.WallLength(w, o);
            if (s < SHORT || len - s < SHORT) return 0;
            int[] list = new int[HBSchema.MAX_OPENINGS];
            int n = HBGeom.WallOpenings(w, id, list), at = HBGrid.Round(s);
            for (int i = 0; i < n; i++) if (w[list[i] + HBSchema.O_OFFSET] < at && w[list[i] + HBSchema.O_OFFSET] + w[list[i] + HBSchema.O_WIDTH] > at) return 0;
            int x = HBGrid.Round(w[o + HBSchema.X0] + (w[o + HBSchema.X1] - w[o + HBSchema.X0]) * s / len);
            int y = HBGrid.Round(w[o + HBSchema.Y0] + (w[o + HBSchema.Y1] - w[o + HBSchema.Y0]) * s / len);
            Mark(log, id);
            int q = New(w, log, HBSchema.K_WALL, w[o + HBSchema.LEVEL]);
            if (q < 0) return 0;
            System.Array.Copy(w, o + HBSchema.F, w, q + HBSchema.F, HBSchema.FIELDS);
            w[q + HBSchema.X0] = x; w[q + HBSchema.Y0] = y;
            w[o + HBSchema.X1] = x; w[o + HBSchema.Y1] = y;
            for (int i = 0; i < n; i++)
            {
                int p = list[i];
                if (w[p + HBSchema.O_OFFSET] < at) continue;
                Mark(log, w[p]);
                w[p + HBSchema.O_WALL] = w[q];
                w[p + HBSchema.O_OFFSET] -= at;
            }
            return w[q];
        }

        /// Distance along the line from (x0, y0) in direction (ux, uy) where wall q crosses it, or -1.
        /// margin: how far from its own ends the wall has to be crossed.
        static double CrossAt(int[] w, int q, double x0, double y0, double ux, double uy, double margin)
        {
            double ax = w[q + HBSchema.X0] - x0, ay = w[q + HBSchema.Y0] - y0, bx = w[q + HBSchema.X1] - x0, by = w[q + HBSchema.Y1] - y0;
            double a = ux * ay - uy * ax, b = ux * by - uy * bx; // distances from the line, with sign
            if ((a > 0) == (b > 0)) return -1;
            double k = a / (a - b);
            if (margin > 0)
            {
                double len = HBStore.WallLength(w, q);
                if (k * len < margin || (1 - k) * len < margin) return -1;
            }
            return (ax + (bx - ax) * k) * ux + (ay + (by - ay) * k) * uy;
        }

        // ---------------------------------------------------------------- walls along a line

        /// Adds walls from (x0, y0) to (x1, y1) wherever there is none yet, split where they cross another.
        static void AddSegment(int[] w, int[] log, int level, int x0, int y0, int x1, int y1, int height, int thick, int role)
        {
            double dx = x1 - x0, dy = y1 - y0, len = System.Math.Sqrt(dx * dx + dy * dy);
            if (len < SHORT) return;
            double ux = dx / len, uy = dy / len;
            double[] from = new double[64], to = new double[64], cut = new double[64];
            int[] who = new int[64];
            int n = 0, cuts = 0, end = HBStore.At(w[HBSchema.COUNT]);
            // stretches that have a wall, in order
            for (int q = HBSchema.HEADER; q < end; q += HBSchema.STRIDE)
            {
                if (w[q + HBSchema.KIND] != HBSchema.K_WALL || w[q + HBSchema.LEVEL] != level) continue;
                double ax = w[q + HBSchema.X0] - x0, ay = w[q + HBSchema.Y0] - y0, bx = w[q + HBSchema.X1] - x0, by = w[q + HBSchema.Y1] - y0;
                double offA = ux * ay - uy * ax, offB = ux * by - uy * bx;
                if ((offA > ALONG && offB > ALONG) || (offA < -ALONG && offB < -ALONG)) continue;
                if (offA <= ALONG && offA >= -ALONG && offB <= ALONG && offB >= -ALONG)
                {
                    double a = ax * ux + ay * uy, b = bx * ux + by * uy;
                    if (a > b) { double k = a; a = b; b = k; }
                    if (b < -5 || a > len + 5 || n >= 64) continue;
                    int i = n;
                    while (i > 0 && from[i - 1] > a) { from[i] = from[i - 1]; to[i] = to[i - 1]; who[i] = who[i - 1]; i--; }
                    from[i] = a; to[i] = b; who[i] = q;
                    n++;
                    continue;
                }
                double s = CrossAt(w, q, x0, y0, ux, uy, SHORT - 5); // a little less than what counts as crossing, for rounding
                if (s < SHORT || s > len - SHORT || cuts >= 64) continue;
                int c = cuts;
                while (c > 0 && cut[c - 1] > s) { cut[c] = cut[c - 1]; c--; }
                cut[c] = s;
                cuts++;
            }
            double at = 0;
            for (int i = 0; i <= n; i++)
            {
                double stop = i < n ? from[i] : len;
                if (stop > len) stop = len;
                if (stop - at > 2 && stop - at < SHORT)
                {
                    // too short for a wall of its own: the wall next to it grows over the gap
                    if (i < n) Stretch(w, log, who[i], x0 + ux * stop, y0 + uy * stop, x0 + ux * at, y0 + uy * at);
                    else if (n > 0) Stretch(w, log, who[n - 1], x0 + ux * at, y0 + uy * at, x0 + ux * stop, y0 + uy * stop);
                }
                else if (stop - at >= SHORT)
                {
                    double a = at;
                    for (int c = 0; c <= cuts; c++)
                    {
                        double b = c < cuts ? cut[c] : stop;
                        if (b - a < SHORT || (c < cuts && stop - b < SHORT)) continue;
                        int o = New(w, log, HBSchema.K_WALL, level);
                        if (o < 0) return;
                        w[o + HBSchema.X0] = HBGrid.Round(x0 + ux * a); w[o + HBSchema.Y0] = HBGrid.Round(y0 + uy * a);
                        w[o + HBSchema.X1] = HBGrid.Round(x0 + ux * b); w[o + HBSchema.Y1] = HBGrid.Round(y0 + uy * b);
                        w[o + HBSchema.W_HEIGHT] = height; w[o + HBSchema.W_THICK] = thick; w[o + HBSchema.W_ROLE] = role;
                        a = b;
                    }
                }
                if (i < n && to[i] > at) at = to[i];
            }
        }

        /// Moves the end of wall q that is at (ax, ay) to (bx, by), on the same line.
        static void Stretch(int[] w, int[] log, int q, double ax, double ay, double bx, double by)
        {
            double d0 = System.Math.Abs(w[q + HBSchema.X0] - ax) + System.Math.Abs(w[q + HBSchema.Y0] - ay), d1 = System.Math.Abs(w[q + HBSchema.X1] - ax) + System.Math.Abs(w[q + HBSchema.Y1] - ay);
            int e = d0 < d1 ? HBSchema.X0 : HBSchema.X1, id = w[q];
            double was = HBStore.WallLength(w, q);
            Mark(log, id);
            w[q + e] = HBGrid.Round(w[q + e] + bx - ax); w[q + e + 1] = HBGrid.Round(w[q + e + 1] + by - ay);
            if (e == HBSchema.X1) return;
            int grown = HBGrid.Round(HBStore.WallLength(w, q) - was), end = HBStore.At(w[HBSchema.COUNT]);
            for (int p = HBSchema.HEADER; p < end; p += HBSchema.STRIDE)
                if (w[p + HBSchema.KIND] == HBSchema.K_OPENING && w[p + HBSchema.O_WALL] == id) { Mark(log, w[p]); w[p + HBSchema.O_OFFSET] += grown; }
        }

        /// Gives every wall made by this plan its role from the floors beside it.
        static void RolesOfNew(int[] w, int[] log, int first)
        {
            int n = log[0];
            for (int i = 1; i <= n && i < log.Length; i++)
            {
                if (log[i] < first) continue;
                int o = HBStore.Find(w, log[i]);
                if (o >= 0 && w[o + HBSchema.KIND] == HBSchema.K_WALL) SetRole(w, log, o, RoleOf(w, o));
            }
        }

        /// Looks again at the older walls along a line after the floor beside it changed: outer walls that got
        /// house on both sides become inner walls and, when back is set, the other way round. A wall that only
        /// partly changed is cut, unless a door or window sits on the cut.
        static void Retune(int[] w, int[] log, int level, int x0, int y0, int x1, int y1, int before, bool back)
        {
            int[] ids = new int[64];
            int n = 0, end = HBStore.At(w[HBSchema.COUNT]);
            double dx = x1 - x0, dy = y1 - y0, len = System.Math.Sqrt(dx * dx + dy * dy);
            double ux = dx / len, uy = dy / len;
            for (int q = HBSchema.HEADER; q < end && n < 64; q += HBSchema.STRIDE)
            {
                if (w[q + HBSchema.KIND] != HBSchema.K_WALL || w[q + HBSchema.LEVEL] != level || w[q] >= before) continue;
                if (Off(w, q, HBSchema.X0, x0, y0, ux, uy) > ALONG || Off(w, q, HBSchema.X1, x0, y0, ux, uy) > ALONG) continue;
                ids[n] = w[q]; n++;
            }
            for (int i = 0; i < n; i++)
            {
                int id = ids[i], q = HBStore.Find(w, id);
                double wl = HBStore.WallLength(w, q);
                double vx = (w[q + HBSchema.X1] - w[q + HBSchema.X0]) / wl, vy = (w[q + HBSchema.Y1] - w[q + HBSchema.Y0]) / wl;
                double a = (x0 - w[q + HBSchema.X0]) * vx + (y0 - w[q + HBSchema.Y0]) * vy, b = (x1 - w[q + HBSchema.X0]) * vx + (y1 - w[q + HBSchema.Y0]) * vy;
                if (a > b) { double k = a; a = b; b = k; }
                if (a < 300) a = 0;
                if (b > wl - 300) b = wl;
                if (b - a < SHORT) continue;
                int role = Sides(w, q, (a + b) * 0.5) == 2 ? HBSchema.ROLE_INTERIOR : HBSchema.ROLE_EXTERIOR;
                if (role == w[q + HBSchema.W_ROLE] || (!back && role == HBSchema.ROLE_EXTERIOR)) continue;
                if (b < wl && Split(w, log, id, b) == 0) continue;
                if (a > 0) { id = Split(w, log, id, a); if (id == 0) continue; }
                SetRole(w, log, HBStore.Find(w, id), role);
            }
        }

        /// Distance of a wall's end from a line.
        static double Off(int[] w, int q, int e, double x0, double y0, double ux, double uy)
        {
            return System.Math.Abs(ux * (w[q + e + 1] - y0) - uy * (w[q + e] - x0));
        }

        // ---------------------------------------------------------------- floors

        /// Takes a rectangle out of n rectangles in r (x0, y0, x1, y1 each). Returns the new number.
        static int Without(int[] r, int n, int x0, int y0, int x1, int y1)
        {
            int m = 0;
            int[] old = new int[n * 4];
            System.Array.Copy(r, 0, old, 0, n * 4);
            for (int i = 0; i < n; i++)
            {
                int a = old[i * 4], b = old[i * 4 + 1], c = old[i * 4 + 2], d = old[i * 4 + 3];
                if (x0 >= c || x1 <= a || y0 >= d || y1 <= b) { m = Keep(r, m, a, b, c, d); continue; }
                m = Keep(r, m, a, b, x0, d);
                m = Keep(r, m, x1, b, c, d);
                m = Keep(r, m, System.Math.Max(a, x0), b, System.Math.Min(c, x1), y0);
                m = Keep(r, m, System.Math.Max(a, x0), y1, System.Math.Min(c, x1), d);
            }
            return m;
        }

        static int Keep(int[] r, int m, int x0, int y0, int x1, int y1)
        {
            if (x1 - x0 < SHORT || y1 - y0 < SHORT || m * 4 + 4 > r.Length) return m;
            r[m * 4] = x0; r[m * 4 + 1] = y0; r[m * 4 + 2] = x1; r[m * 4 + 3] = y1;
            return m + 1;
        }

        /// Floor over a rectangle, only where there is none.
        static void AddFloor(int[] w, int[] log, int level, int x0, int y0, int x1, int y1)
        {
            int[] r = new int[256];
            int n = Keep(r, 0, x0, y0, x1, y1), end = HBStore.At(w[HBSchema.COUNT]);
            for (int o = HBSchema.HEADER; o < end && n > 0; o += HBSchema.STRIDE)
            {
                if (w[o + HBSchema.KIND] != HBSchema.K_FLOOR || w[o + HBSchema.LEVEL] != level || w[o + HBSchema.FL_TYPE] != HBSchema.FLOOR_SOLID) continue;
                // of a slanted floor only the upright rectangle inside it counts
                int a = w[o + HBSchema.X0] + System.Math.Max(0, w[o + HBSchema.FL_SKEW0]), b = w[o + HBSchema.X1] + System.Math.Min(0, w[o + HBSchema.FL_SKEW1]);
                if (a < b) n = Without(r, n, a, w[o + HBSchema.Y0], b, w[o + HBSchema.Y1]);
            }
            for (int i = 0; i < n; i++)
            {
                int o = New(w, log, HBSchema.K_FLOOR, level);
                if (o < 0) return;
                System.Array.Copy(r, i * 4, w, o + HBSchema.X0, 4);
            }
        }

        /// Takes a rectangle out of one floor.
        static void CutFloor(int[] w, int[] log, int id, int x0, int y0, int x1, int y1)
        {
            int o = HBStore.Find(w, id), level = w[o + HBSchema.LEVEL];
            int[] r = new int[64];
            int n = Keep(r, 0, w[o + HBSchema.X0], w[o + HBSchema.Y0], w[o + HBSchema.X1], w[o + HBSchema.Y1]);
            n = Without(r, n, x0, y0, x1, y1);
            if (n == 0) { Remove(w, log, id); return; }
            Mark(log, id);
            System.Array.Copy(r, 0, w, o + HBSchema.X0, 4);
            for (int i = 1; i < n; i++)
            {
                int q = New(w, log, HBSchema.K_FLOOR, level);
                if (q < 0) return;
                System.Array.Copy(r, i * 4, w, q + HBSchema.X0, 4);
            }
        }

        /// The hole above a stair, as an id, or 0.
        public static int HoleOf(int[] w, int o)
        {
            int up = HBGeom.LevelAbove(w, w[o + HBSchema.LEVEL]);
            if (up < 0) return 0;
            double run = w[o + HBSchema.S_RUN] * 0.7;
            double x = w[o + HBSchema.X0] + run * HBStore.Cos(w[o + HBSchema.S_DIR]), y = w[o + HBSchema.Y0] + run * HBStore.Sin(w[o + HBSchema.S_DIR]);
            int end = HBStore.At(w[HBSchema.COUNT]);
            for (int p = HBSchema.HEADER; p < end; p += HBSchema.STRIDE)
                if (w[p + HBSchema.KIND] == HBSchema.K_FLOOR && w[p + HBSchema.LEVEL] == w[up] && w[p + HBSchema.FL_TYPE] == HBSchema.FLOOR_VOID
                    && x >= w[p + HBSchema.X0] && x <= w[p + HBSchema.X1] && y >= w[p + HBSchema.Y0] && y <= w[p + HBSchema.Y1]) return w[p];
            return 0;
        }

        /// Opens the floor of a level over every stair that comes up to it and has no hole yet.
        public static void StairHoles(int[] w, int[] log, int level)
        {
            int below = HBGeom.LevelBelow(w, level), here = HBStore.Find(w, level), end = HBStore.At(w[HBSchema.COUNT]);
            if (below < 0) return;
            int[] hole = new int[4];
            for (int p = HBSchema.HEADER; p < end; p += HBSchema.STRIDE)
            {
                if (w[p + HBSchema.KIND] != HBSchema.K_STAIR || w[p + HBSchema.LEVEL] != w[below] || HoleOf(w, p) > 0) continue;
                if (!HBTools.StairHole(w, p, w[here + HBSchema.LV_ELEV] - w[below + HBSchema.LV_ELEV], w[here + HBSchema.LV_DEPTH], hole)) continue;
                if (!FloorAt(w, level, (hole[0] + hole[2]) * 0.5, (hole[1] + hole[3]) * 0.5)) continue;
                int q = New(w, log, HBSchema.K_FLOOR, level);
                if (q < 0) return;
                System.Array.Copy(hole, 0, w, q + HBSchema.X0, 4);
                w[q + HBSchema.FL_TYPE] = HBSchema.FLOOR_VOID;
            }
        }

        // ---------------------------------------------------------------- drawing

        static bool OnPlot(int x, int y) { return x >= -HBRules.LIMIT && x <= HBRules.LIMIT && y >= -HBRules.LIMIT && y <= HBRules.LIMIT; }

        /// A room from corner to corner: floor and four walls. What is already there stays and is used: walls
        /// are never doubled, a side that crosses another wall is cut there, a side that nearly lies on a wall
        /// moves onto it, and an outer wall that now has a room on both sides becomes an inner wall.
        public static int Room(int[] t, int[] ops, int level, int ax, int ay, int bx, int by)
        {
            ops[0] = 0;
            int lv = HBStore.Find(t, level);
            if (lv < 0) return HBRules.NO_LEVEL;
            if (!OnPlot(ax, ay) || !OnPlot(bx, by)) return HBRules.OUT_OF_RANGE;
            int[] e = new int[4];
            e[0] = System.Math.Min(ax, bx); e[1] = System.Math.Min(ay, by); e[2] = System.Math.Max(ax, bx); e[3] = System.Math.Max(ay, by);
            for (int k = 0; k < 4; k++) e[k] = Pulled(t, level, e, k);
            if (e[2] - e[0] < LEAST_ROOM || e[3] - e[1] < LEAST_ROOM) return HBRules.ROOM_SMALL;
            int[] w = Copy(t), log = NewLog();
            int first = t[HBSchema.NEXT_ID], high = t[lv + HBSchema.LV_HEIGHT];
            AddFloor(w, log, level, e[0], e[1], e[2], e[3]);
            AddSegment(w, log, level, e[0], e[1], e[2], e[1], high, OUTER, HBSchema.ROLE_EXTERIOR);
            AddSegment(w, log, level, e[2], e[1], e[2], e[3], high, OUTER, HBSchema.ROLE_EXTERIOR);
            AddSegment(w, log, level, e[2], e[3], e[0], e[3], high, OUTER, HBSchema.ROLE_EXTERIOR);
            AddSegment(w, log, level, e[0], e[3], e[0], e[1], high, OUTER, HBSchema.ROLE_EXTERIOR);
            RolesOfNew(w, log, first);
            RetuneBox(w, log, level, e, first, false);
            StairHoles(w, log, level);
            return Finish(t, w, log, ops);
        }

        static void RetuneBox(int[] w, int[] log, int level, int[] e, int before, bool back)
        {
            Retune(w, log, level, e[0], e[1], e[2], e[1], before, back);
            Retune(w, log, level, e[2], e[1], e[2], e[3], before, back);
            Retune(w, log, level, e[2], e[3], e[0], e[3], before, back);
            Retune(w, log, level, e[0], e[3], e[0], e[1], before, back);
        }

        /// Side k of the rectangle e (0 west, 1 south, 2 east, 3 north), moved onto a wall that nearly is that side.
        static int Pulled(int[] t, int level, int[] e, int k)
        {
            int axis = k % 2, best = PULL + 1, at = e[k], end = HBStore.At(t[HBSchema.COUNT]);
            int lo = e[1 - axis], hi = e[3 - axis];
            for (int q = HBSchema.HEADER; q < end; q += HBSchema.STRIDE)
            {
                if (t[q + HBSchema.KIND] != HBSchema.K_WALL || t[q + HBSchema.LEVEL] != level || t[q + HBSchema.X0 + axis] != t[q + HBSchema.X1 + axis]) continue;
                int d = System.Math.Abs(t[q + HBSchema.X0 + axis] - e[k]);
                if (d >= best) continue;
                int a = t[q + HBSchema.X0 + 1 - axis], b = t[q + HBSchema.X1 + 1 - axis];
                if (System.Math.Min(System.Math.Max(a, b), hi) - System.Math.Max(System.Math.Min(a, b), lo) < 45) continue;
                best = d; at = t[q + HBSchema.X0 + axis];
            }
            return at;
        }

        /// A wall from point to point. Its ends snap onto a wall they nearly touch, stretches that have a wall
        /// already are left out, and it is cut where it crosses another wall. role -1: outer or inner by itself.
        public static int Wall(int[] t, int[] ops, int level, int x0, int y0, int x1, int y1, int role)
        {
            ops[0] = 0;
            int lv = HBStore.Find(t, level);
            if (lv < 0) return HBRules.NO_LEVEL;
            if (!OnPlot(x0, y0) || !OnPlot(x1, y1)) return HBRules.OUT_OF_RANGE;
            double dx = x1 - x0, dy = y1 - y0, len = System.Math.Sqrt(dx * dx + dy * dy);
            if (len < SHORT) return HBRules.WALL_SHORT;
            int[] a = new int[2], b = new int[2];
            OntoWall(t, level, 0, x0, y0, dx / len, dy / len, a);
            OntoWall(t, level, 0, x1, y1, dx / len, dy / len, b);
            double ex = b[0] - a[0], ey = b[1] - a[1];
            if (ex * dx + ey * dy < SHORT * len) return HBRules.WALL_SHORT;
            int[] w = Copy(t), log = NewLog();
            int kind = role == HBSchema.ROLE_INTERIOR ? HBSchema.ROLE_INTERIOR : HBSchema.ROLE_EXTERIOR;
            AddSegment(w, log, level, a[0], a[1], b[0], b[1], t[lv + HBSchema.LV_HEIGHT], kind == HBSchema.ROLE_INTERIOR ? INNER : OUTER, kind);
            if (role < 0) RolesOfNew(w, log, t[HBSchema.NEXT_ID]);
            return Finish(t, w, log, ops);
        }

        /// Slides a wall end along its direction onto the centre line of a wall it nearly touches. not: a wall to leave out.
        static void OntoWall(int[] t, int level, int not, int x, int y, double ux, double uy, int[] xy)
        {
            double best = 1000, move = 0;
            double[] s = new double[1];
            int end = HBStore.At(t[HBSchema.COUNT]);
            for (int q = HBSchema.HEADER; q < end; q += HBSchema.STRIDE)
            {
                if (t[q + HBSchema.KIND] != HBSchema.K_WALL || t[q + HBSchema.LEVEL] != level || t[q] == not) continue;
                double d = HBRules.WallDistance(t, q, x, y, s);
                if (d > t[q + HBSchema.W_THICK] * 0.5 + 60 || d >= best) continue;
                double len = HBStore.WallLength(t, q);
                double nx = -(t[q + HBSchema.Y1] - t[q + HBSchema.Y0]) / len, ny = (t[q + HBSchema.X1] - t[q + HBSchema.X0]) / len;
                double k = ux * nx + uy * ny;
                if (k < 0.4 && k > -0.4) continue; // too flat an angle: it would slide far
                best = d;
                move = ((t[q + HBSchema.X0] - x) * nx + (t[q + HBSchema.Y0] - y) * ny) / k;
            }
            xy[0] = HBGrid.Round(x + ux * move); xy[1] = HBGrid.Round(y + uy * move);
        }

        /// Floor (only where there is none) or a hole in it, from corner to corner.
        public static int Floor(int[] t, int[] ops, int level, int ax, int ay, int bx, int by, int type)
        {
            ops[0] = 0;
            if (HBStore.Find(t, level) < 0) return HBRules.NO_LEVEL;
            if (!OnPlot(ax, ay) || !OnPlot(bx, by)) return HBRules.OUT_OF_RANGE;
            int[] e = new int[4];
            e[0] = System.Math.Min(ax, bx); e[1] = System.Math.Min(ay, by); e[2] = System.Math.Max(ax, bx); e[3] = System.Math.Max(ay, by);
            if (e[2] - e[0] < SHORT || e[3] - e[1] < SHORT) return HBRules.WALL_SHORT;
            int[] w = Copy(t), log = NewLog();
            if (type == HBSchema.FLOOR_VOID)
            {
                if (!FloorAt(t, level, (e[0] + e[2]) * 0.5, (e[1] + e[3]) * 0.5)) return HBRules.NO_FLOOR;
                int o = New(w, log, HBSchema.K_FLOOR, level);
                if (o >= 0) { System.Array.Copy(e, 0, w, o + HBSchema.X0, 4); w[o + HBSchema.FL_TYPE] = HBSchema.FLOOR_VOID; }
            }
            else
            {
                AddFloor(w, log, level, e[0], e[1], e[2], e[3]);
                RetuneBox(w, log, level, e, t[HBSchema.NEXT_ID], false);
                StairHoles(w, log, level);
            }
            return Finish(t, w, log, ops);
        }

        // ---------------------------------------------------------------- moving a wall

        /// Moves a wall dist mm to the left of its direction (negative: right). The whole straight run it belongs
        /// to moves; walls that touch it stretch along their own direction; openings stay where they are in the
        /// house unless pushed; devices, cable ends, floor edges and furniture backed to the wall come along.
        /// On the line of another wall the two become one.
        public static int MoveWall(int[] t, int[] ops, int id, int dist) { return Shift(t, ops, id, dist, true); }

        /// unite: may land on the line of another wall and become one with it.
        static int Shift(int[] t, int[] ops, int id, int dist, bool unite)
        {
            ops[0] = 0;
            int o = HBStore.Find(t, id);
            if (o < 0 || t[o + HBSchema.KIND] != HBSchema.K_WALL) return HBRules.NO_SUCH_ID;
            if (dist == 0) return HBRules.NOTHING;
            int level = t[o + HBSchema.LEVEL], n = 0, end = HBStore.At(t[HBSchema.COUNT]), all = 0;
            for (int q = HBSchema.HEADER; q < end; q += HBSchema.STRIDE) if (t[q + HBSchema.KIND] == HBSchema.K_WALL && t[q + HBSchema.LEVEL] == level) all++;
            int[] at = new int[all], part = new int[all]; // offsets of the walls here; part: 1 moves whole, 2 stretches, 3 stretches and will vanish
            double[] far = new double[all], s0 = new double[all], s1 = new double[all]; // distance from the moving line, and where its ends are along it
            double len = HBStore.WallLength(t, o);
            double x0 = t[o + HBSchema.X0], y0 = t[o + HBSchema.Y0], ux = (t[o + HBSchema.X1] - x0) / len, uy = (t[o + HBSchema.Y1] - y0) / len;
            double nx = -uy, ny = ux;
            int vx = HBGrid.Round(nx * dist), vy = HBGrid.Round(ny * dist);
            for (int q = HBSchema.HEADER; q < end; q += HBSchema.STRIDE)
            {
                if (t[q + HBSchema.KIND] != HBSchema.K_WALL || t[q + HBSchema.LEVEL] != level) continue;
                at[n] = q;
                double ax = t[q + HBSchema.X0] - x0, ay = t[q + HBSchema.Y0] - y0, bx = t[q + HBSchema.X1] - x0, by = t[q + HBSchema.Y1] - y0;
                double fa = ax * nx + ay * ny, fb = bx * nx + by * ny, sa = ax * ux + ay * uy, sb = bx * ux + by * uy;
                far[n] = System.Math.Abs(fa - fb) <= ALONG && System.Math.Abs(sa - sb) > ALONG ? (fa + fb) * 0.5 : 1e9; // only walls parallel to it have a distance
                s0[n] = System.Math.Min(sa, sb); s1[n] = System.Math.Max(sa, sb);
                if (q == o) part[n] = 1;
                n++;
            }
            // the straight run: walls that continue it end to end
            double lo = 0, hi = len;
            bool more = true;
            while (more)
            {
                more = false;
                for (int i = 0; i < n; i++)
                    if (part[i] == 0 && far[i] <= ALONG && far[i] >= -ALONG && s0[i] <= hi + 60 && s1[i] >= lo - 60)
                    {
                        part[i] = 1; more = true;
                        if (s0[i] < lo) lo = s0[i];
                        if (s1[i] > hi) hi = s1[i];
                    }
            }
            int[] w = Copy(t), log = NewLog();
            // ends of the run slide along the wall they meet, or straight on when they meet none
            double[] px = new double[n * 2], py = new double[n * 2], mx = new double[n * 2], my = new double[n * 2];
            double[] s = new double[1];
            int joints = 0;
            for (int i = 0; i < n; i++)
            {
                if (part[i] != 1) continue;
                Mark(log, t[at[i]]);
                for (int e = 0; e < 2; e++)
                {
                    int c = at[i] + (e == 0 ? HBSchema.X0 : HBSchema.X1);
                    double gx = vx, gy = vy, best = 0.2;
                    for (int g = 0; g < n; g++)
                    {
                        if (part[g] == 1 || far[g] < 1e8) continue;
                        int q = at[g];
                        if (HBRules.WallDistance(t, q, t[c], t[c + 1], s) > t[q + HBSchema.W_THICK] * 0.5 + 5) continue;
                        double gl = HBStore.WallLength(t, q), dx = (t[q + HBSchema.X1] - t[q + HBSchema.X0]) / gl, dy = (t[q + HBSchema.Y1] - t[q + HBSchema.Y0]) / gl;
                        double k = dx * nx + dy * ny;
                        if (System.Math.Abs(k) <= best + 0.001) continue;
                        best = System.Math.Abs(k);
                        gx = dx * dist / k; gy = dy * dist / k;
                    }
                    px[joints] = t[c]; py[joints] = t[c + 1]; mx[joints] = gx; my[joints] = gy;
                    joints++;
                    w[c] = HBGrid.Round(t[c] + gx); w[c + 1] = HBGrid.Round(t[c + 1] + gy);
                }
            }
            // walls that touch the run
            double half = t[o + HBSchema.W_THICK] * 0.5 + 5;
            for (int i = 0; i < n; i++)
            {
                if (part[i] == 1 || far[i] < 1e8) continue; // a parallel one lies beside it, it does not end on it
                int q = at[i];
                double gl = HBStore.WallLength(t, q), dx = (t[q + HBSchema.X1] - t[q + HBSchema.X0]) / gl, dy = (t[q + HBSchema.Y1] - t[q + HBSchema.Y0]) / gl;
                double k = dx * nx + dy * ny;
                for (int e = 0; e < 2; e++)
                {
                    int c = q + (e == 0 ? HBSchema.X0 : HBSchema.X1);
                    double cs = (t[c] - x0) * ux + (t[c + 1] - y0) * uy, cf = (t[c] - x0) * nx + (t[c + 1] - y0) * ny;
                    if (cf > half || cf < -half || cs < lo - half || cs > hi + half) continue;
                    double gx = vx, gy = vy;
                    bool corner = false;
                    for (int j = 0; j < joints && !corner; j++)
                        if (System.Math.Abs(px[j] - t[c]) + System.Math.Abs(py[j] - t[c + 1]) <= 60) { gx = mx[j]; gy = my[j]; corner = true; }
                    if (!corner && System.Math.Abs(k) > 0.2) { gx = dx * dist / k; gy = dy * dist / k; }
                    Mark(log, t[q]);
                    part[i] = 2;
                    w[c] = HBGrid.Round(t[c] + gx); w[c + 1] = HBGrid.Round(t[c + 1] + gy);
                }
            }
            // parallel walls: land on one and the two become one; never stop just beside it or jump over it
            int onto = 0;
            for (int i = 0; i < n; i++)
            {
                if (part[i] != 0 || far[i] > 1e8) continue;
                if (System.Math.Min(s1[i], hi) - System.Math.Max(s0[i], lo) <= 45) continue;
                double gap = far[i] - dist, room = (t[at[i] + HBSchema.W_THICK] + t[o + HBSchema.W_THICK]) * 0.5 + 50;
                if (System.Math.Abs(gap) <= ALONG && unite) { onto = t[at[i]]; continue; }
                if (far[i] * gap < 0) return HBRules.IN_THE_WAY;
                if (System.Math.Abs(gap) < room && System.Math.Abs(gap) < System.Math.Abs(far[i])) return HBRules.IN_THE_WAY;
            }
            for (int i = 0; i < n; i++)
            {
                if (part[i] == 0) continue;
                int q = at[i];
                double ox = t[q + HBSchema.X1] - t[q + HBSchema.X0], oy = t[q + HBSchema.Y1] - t[q + HBSchema.Y0], wx = w[q + HBSchema.X1] - w[q + HBSchema.X0], wy = w[q + HBSchema.Y1] - w[q + HBSchema.Y0];
                double now = System.Math.Sqrt(wx * wx + wy * wy);
                if (now < SHORT && onto != 0 && part[i] == 2) { part[i] = 3; continue; }
                if (now < SHORT || ox * wx + oy * wy < 0) return HBRules.IN_THE_WAY;
            }
            int code = Joints(t, w, at, part, n);
            if (code != HBRules.OK) return code;
            for (int i = 0; i < n; i++)
                if (part[i] == 1 || part[i] == 2)
                    if (!Refit(t, w, log, at[i], part[i] == 1 ? vx : 0, part[i] == 1 ? vy : 0)) return HBRules.OPENING_BLOCKS;
            code = Riders(t, w, log, o, at, part, n, lo, hi, dist, vx, vy);
            if (code != HBRules.OK) return code;
            if (!FloorEdges(t, w, log, level, x0, y0, ux, uy, lo, hi, dist, vx, vy, onto != 0)) return HBRules.ROOM_SMALL;
            if (onto != 0)
            {
                code = Unite(t, w, log, at, part, n);
                if (code != HBRules.OK) return code;
                int q = HBStore.Find(w, onto);
                SetRole(w, log, q, RoleOf(w, q));
                if (LooseEnds(w, level) > LooseEnds(t, level)) return HBRules.IN_THE_WAY; // the last room folded into one wall
            }
            return Finish(t, w, log, ops);
        }

        static int LooseEnds(int[] t, int level)
        {
            int n = 0, end = HBStore.At(t[HBSchema.COUNT]);
            double[] s = new double[1];
            for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
            {
                if (t[o + HBSchema.KIND] != HBSchema.K_WALL || t[o + HBSchema.LEVEL] != level) continue;
                for (int e = HBSchema.X0; e <= HBSchema.X1; e += 2)
                {
                    bool loose = true;
                    for (int q = HBSchema.HEADER; q < end && loose; q += HBSchema.STRIDE)
                        if (q != o && t[q + HBSchema.KIND] == HBSchema.K_WALL && t[q + HBSchema.LEVEL] == level && HBRules.WallDistance(t, q, t[o + e], t[o + e + 1], s) <= t[q + HBSchema.W_THICK] * 0.5 + 8) loose = false;
                    if (loose) n++;
                }
            }
            return n;
        }

        /// Everything that touched a wall before must still touch it, and nothing new may cross.
        static int Joints(int[] t, int[] w, int[] at, int[] part, int n)
        {
            double[] s = new double[1];
            for (int i = 0; i < n; i++)
            {
                if (part[i] == 0) continue;
                int c = at[i];
                double reachC = t[c + HBSchema.W_THICK] * 0.5 + 5;
                // where this wall was and is; a wall that stays and is far from both cannot matter
                int cx0 = System.Math.Min(System.Math.Min(t[c + HBSchema.X0], t[c + HBSchema.X1]), System.Math.Min(w[c + HBSchema.X0], w[c + HBSchema.X1])) - 300;
                int cx1 = System.Math.Max(System.Math.Max(t[c + HBSchema.X0], t[c + HBSchema.X1]), System.Math.Max(w[c + HBSchema.X0], w[c + HBSchema.X1])) + 300;
                int cy0 = System.Math.Min(System.Math.Min(t[c + HBSchema.Y0], t[c + HBSchema.Y1]), System.Math.Min(w[c + HBSchema.Y0], w[c + HBSchema.Y1])) - 300;
                int cy1 = System.Math.Max(System.Math.Max(t[c + HBSchema.Y0], t[c + HBSchema.Y1]), System.Math.Max(w[c + HBSchema.Y0], w[c + HBSchema.Y1])) + 300;
                for (int j = 0; j < n; j++)
                {
                    int g = at[j];
                    if (j == i || (part[j] != 0 && j < i)) continue; // pairs that both change are looked at once
                    if (part[j] == 0)
                    {
                        if ((w[g + HBSchema.X0] < cx0 && w[g + HBSchema.X1] < cx0) || (w[g + HBSchema.X0] > cx1 && w[g + HBSchema.X1] > cx1)) continue;
                        if ((w[g + HBSchema.Y0] < cy0 && w[g + HBSchema.Y1] < cy0) || (w[g + HBSchema.Y0] > cy1 && w[g + HBSchema.Y1] > cy1)) continue;
                    }
                    double reachG = t[g + HBSchema.W_THICK] * 0.5 + 5;
                    for (int e = 0; e < 4; e++)
                    {
                        int from = e < 2 ? c : g, on = e < 2 ? g : c, p = from + (e % 2 == 0 ? HBSchema.X0 : HBSchema.X1);
                        double reach = e < 2 ? reachG : reachC;
                        if (HBRules.WallDistance(t, on, t[p], t[p + 1], s) > reach) continue;
                        if (HBStore.WallLength(w, on) < 1)
                        {
                            if (System.Math.Abs(w[p] - w[on + HBSchema.X0]) + System.Math.Abs(w[p + 1] - w[on + HBSchema.Y0]) > reach + 3) return HBRules.LOOSE;
                        }
                        else if (HBRules.WallDistance(w, on, w[p], w[p + 1], s) > reach + 3) return HBRules.LOOSE;
                    }
                    if (part[i] == 3 || part[j] == 3) continue;
                    if (HBRules.Crosses(w, c, g) && !HBRules.Crosses(t, c, g)) return HBRules.IN_THE_WAY;
                }
            }
            return HBRules.OK;
        }

        /// Keeps the openings of a wall in place while its ends move, pushing them along where the wall gets too
        /// short. (sx, sy) is how far the wall itself moved. False when they no longer fit.
        static bool Refit(int[] t, int[] w, int[] log, int q, double sx, double sy)
        {
            int[] list = new int[HBSchema.MAX_OPENINGS];
            int n = HBGeom.WallOpenings(t, t[q], list);
            if (n == 0) return true;
            double was = HBStore.WallLength(t, q), len = HBStore.WallLength(w, q);
            double ux = (w[q + HBSchema.X1] - w[q + HBSchema.X0]) / len, uy = (w[q + HBSchema.Y1] - w[q + HBSchema.Y0]) / len;
            int slip = HBGrid.Round((t[q + HBSchema.X0] + sx - w[q + HBSchema.X0]) * ux + (t[q + HBSchema.Y0] + sy - w[q + HBSchema.Y0]) * uy);
            int[] pos = new int[n];
            int last = list[n - 1];
            int least = System.Math.Min(115, t[list[0] + HBSchema.O_OFFSET]); // room for framing, or what there was
            int stop = (int)System.Math.Floor(len) - System.Math.Max(0, System.Math.Min(115, (int)System.Math.Floor(was) - t[last + HBSchema.O_OFFSET] - t[last + HBSchema.O_WIDTH]));
            int free = least;
            for (int i = 0; i < n; i++)
            {
                pos[i] = System.Math.Max(t[list[i] + HBSchema.O_OFFSET] + slip, free);
                free = pos[i] + t[list[i] + HBSchema.O_WIDTH] + Between(t, list, i, n);
            }
            free = stop;
            for (int i = n - 1; i >= 0; i--)
            {
                pos[i] = System.Math.Min(pos[i], free - t[list[i] + HBSchema.O_WIDTH]);
                if (i > 0) free = pos[i] - Between(t, list, i - 1, n);
            }
            if (pos[0] < least) return false;
            for (int i = 0; i < n; i++)
            {
                if (pos[i] == t[list[i] + HBSchema.O_OFFSET]) continue;
                Mark(log, t[list[i]]);
                w[HBStore.Find(w, t[list[i]]) + HBSchema.O_OFFSET] = pos[i];
            }
            return true;
        }

        /// Least distance to keep behind opening i: two studs, or what there is when that is less.
        static int Between(int[] t, int[] list, int i, int n)
        {
            if (i + 1 >= n) return 0;
            return System.Math.Min(2 * HBFrame.PLY, t[list[i + 1] + HBSchema.O_OFFSET] - t[list[i] + HBSchema.O_OFFSET] - t[list[i] + HBSchema.O_WIDTH]);
        }

        /// Devices and pipe ends in the wall, and furniture that stands against it or would be run over.
        static int Riders(int[] t, int[] w, int[] log, int o, int[] at, int[] part, int n, double lo, double hi, int dist, int vx, int vy)
        {
            double len = HBStore.WallLength(t, o), x0 = t[o + HBSchema.X0], y0 = t[o + HBSchema.Y0];
            double ux = (t[o + HBSchema.X1] - x0) / len, uy = (t[o + HBSchema.Y1] - y0) / len, nx = -uy, ny = ux;
            double half = t[o + HBSchema.W_THICK] * 0.5, band = half + 30, way = System.Math.Abs(dist);
            double[] s = new double[1];
            int level = t[o + HBSchema.LEVEL], end = HBStore.At(t[HBSchema.COUNT]);
            for (int p = HBSchema.HEADER; p < end; p += HBSchema.STRIDE)
            {
                int kind = t[p + HBSchema.KIND];
                if (kind < HBSchema.K_FURNITURE || t[p + HBSchema.LEVEL] != level) continue;
                if (kind == HBSchema.K_FURNITURE)
                {
                    double q = (t[p + HBSchema.X0] - x0) * nx + (t[p + HBSchema.Y0] - y0) * ny, a = (t[p + HBSchema.X0] - x0) * ux + (t[p + HBSchema.Y0] - y0) * uy;
                    if (System.Math.Abs(q) > 7000 + way) continue;
                    double c = HBStore.Cos(t[p + HBSchema.U_ROT]), d = HBStore.Sin(t[p + HBSchema.U_ROT]);
                    double front = c * nx + d * ny, side = c * ny - d * nx; // which way its front looks, seen from the wall
                    double gap = System.Math.Abs(q) - half - (System.Math.Abs(front) * t[p + HBSchema.U_D] + System.Math.Abs(side) * t[p + HBSchema.U_W]) * 0.5;
                    double wide = (System.Math.Abs(front) * t[p + HBSchema.U_W] + System.Math.Abs(side) * t[p + HBSchema.U_D]) * 0.5 - 10, push = 0;
                    if (a + wide < lo || a - wide > hi) continue;
                    if (a >= lo && a <= hi && gap <= 100 && gap > -half && front * q > 0 && System.Math.Abs(front) > 0.9) push = dist;
                    else if (q * dist > 0 && gap < way) push = dist > 0 ? dist - System.Math.Max(0, gap) : dist + System.Math.Max(0, gap);
                    if (push == 0) continue;
                    double ex = t[p + HBSchema.X0] + nx * push, ey = t[p + HBSchema.Y0] + ny * push;
                    if (push * q > 0)
                        for (int i = 0; i < n; i++) // pushed through a wall that stays: there is no room left for it
                            if (part[i] == 0 && PassesWall(t, at[i], t[p + HBSchema.X0], t[p + HBSchema.Y0], ex, ey)) return HBRules.NO_ROOM;
                    Mark(log, t[p]);
                    w[p + HBSchema.X0] = HBGrid.Round(ex); w[p + HBSchema.Y0] = HBGrid.Round(ey);
                    continue;
                }
                for (int e = 0; e < 2; e++)
                {
                    int c = p + (e == 0 ? HBSchema.X0 : HBSchema.R_X1);
                    double q = (t[c] - x0) * nx + (t[c + 1] - y0) * ny, a = (t[c] - x0) * ux + (t[c + 1] - y0) * uy;
                    if (a < lo - band || a > hi + band) continue;
                    bool goes = q <= band && q >= -band;
                    if (!goes && q * dist > 0 && System.Math.Abs(q) < way + band)
                        for (int i = 0; i < n && !goes; i++) // in the piece of a joining wall that disappears
                        {
                            double reach = t[at[i] + HBSchema.W_THICK] * 0.5 + 30;
                            goes = part[i] == 2 && HBRules.WallDistance(t, at[i], t[c], t[c + 1], s) <= reach && HBRules.WallDistance(w, at[i], t[c], t[c + 1], s) > reach;
                        }
                    if (!goes) continue;
                    Mark(log, t[p]);
                    w[c] = t[c] + vx; w[c + 1] = t[c + 1] + vy;
                }
            }
            return HBRules.OK;
        }

        /// True when the way from (ax, ay) to (bx, by) leads through wall q.
        static bool PassesWall(int[] t, int q, double ax, double ay, double bx, double by)
        {
            double len = System.Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
            if (len < 1) return false;
            double s = CrossAt(t, q, ax, ay, (bx - ax) / len, (by - ay) / len, 0);
            return s >= 0 && s <= len;
        }

        /// The run arrived on the line of other walls: what those cover goes, the rest stays, and the walls
        /// between the two, now without length, go too.
        static int Unite(int[] t, int[] w, int[] log, int[] at, int[] part, int n)
        {
            int[] list = new int[HBSchema.MAX_OPENINGS], ids = new int[n], r = new int[HBSchema.STRIDE];
            for (int i = 0; i < n; i++) ids[i] = t[at[i]];
            for (int i = 0; i < n; i++)
            {
                if (part[i] != 1 && part[i] != 3) continue;
                if (HBGeom.WallOpenings(w, ids[i], list) > 0) return HBRules.OPENING_BLOCKS;
                System.Array.Copy(w, HBStore.Find(w, ids[i]), r, 0, HBSchema.STRIDE);
                Remove(w, log, ids[i]);
                if (part[i] == 1) AddSegment(w, log, r[HBSchema.LEVEL], r[HBSchema.X0], r[HBSchema.Y0], r[HBSchema.X1], r[HBSchema.Y1], r[HBSchema.W_HEIGHT], r[HBSchema.W_THICK], r[HBSchema.W_ROLE]);
            }
            return HBRules.OK;
        }

        /// Floors that end under the moving run end under it afterwards. A floor that reaches past the run is cut
        /// or gets a new piece instead, so other rooms on the same floor keep theirs.
        static bool FloorEdges(int[] t, int[] w, int[] log, int level, double x0, double y0, double ux, double uy, double lo, double hi, int dist, int vx, int vy, bool closing)
        {
            bool upright = System.Math.Abs(ux) < 0.0001, flat = System.Math.Abs(uy) < 0.0001;
            double nx = -uy, ny = ux;
            int end = HBStore.At(t[HBSchema.COUNT]), strips = 0;
            int[] strip = new int[64];
            // floors that lose ground first, so those that gain it find it free
            for (int turn = 0; turn < 2; turn++)
            for (int p = HBSchema.HEADER; p < end; p += HBSchema.STRIDE)
            {
                if (t[p + HBSchema.KIND] != HBSchema.K_FLOOR || t[p + HBSchema.LEVEL] != level || t[p + HBSchema.FL_TYPE] != HBSchema.FLOOR_SOLID) continue;
                int o = HBStore.Find(w, t[p]);
                for (int k = 0; k < 4 && o >= 0; k++)
                {
                    // the two ends of side k: west, south, east, north
                    double ax = k == 2 ? t[p + HBSchema.X1] : t[p + HBSchema.X0], ay = k == 3 ? t[p + HBSchema.Y1] : t[p + HBSchema.Y0];
                    double bx = k == 0 ? t[p + HBSchema.X0] : t[p + HBSchema.X1], by = k == 1 ? t[p + HBSchema.Y0] : t[p + HBSchema.Y1];
                    if (k == 0) bx += t[p + HBSchema.FL_SKEW0];
                    if (k == 2) bx += t[p + HBSchema.FL_SKEW1];
                    if (k == 3) { ax += t[p + HBSchema.FL_SKEW0]; bx += t[p + HBSchema.FL_SKEW1]; }
                    if (System.Math.Abs((ax - x0) * nx + (ay - y0) * ny) > ALONG || System.Math.Abs((bx - x0) * nx + (by - y0) * ny) > ALONG) continue;
                    double a = (ax - x0) * ux + (ay - y0) * uy, b = (bx - x0) * ux + (by - y0) * uy;
                    if (a > b) { double h = a; a = b; b = h; }
                    if (System.Math.Min(b, hi) - System.Math.Max(a, lo) <= 45) continue;
                    bool plain = t[p + HBSchema.FL_SKEW0] == 0 && t[p + HBSchema.FL_SKEW1] == 0;
                    bool grows = k == 0 ? nx * dist < 0 : k == 1 ? ny * dist < 0 : k == 2 ? nx * dist > 0 : ny * dist > 0;
                    if (grows != (turn == 1)) continue;
                    if (plain && (upright || flat))
                    {
                        double from = System.Math.Max(a, lo - 200), to = System.Math.Min(b, hi + 200);
                        double bx0 = upright ? ax : x0, by0 = upright ? y0 : ay; // the floor's own edge, which may lie a little off the wall's line
                        double cx = bx0 + ux * from, cy = by0 + uy * from, dx = bx0 + ux * to + nx * dist, dy = by0 + uy * to + ny * dist;
                        int qx0 = HBGrid.Round(System.Math.Min(cx, dx)), qx1 = HBGrid.Round(System.Math.Max(cx, dx)), qy0 = HBGrid.Round(System.Math.Min(cy, dy)), qy1 = HBGrid.Round(System.Math.Max(cy, dy));
                        // the whole side is under the run, and nobody else's floor is in the way
                        if (a >= lo - 200 && b <= hi + 200 && (!grows || !AnyFloor(w, level, t[p], qx0, qy0, qx1, qy1))) { w[o + (k == 0 ? HBSchema.X0 : k == 1 ? HBSchema.Y0 : k == 2 ? HBSchema.X1 : HBSchema.Y1)] += upright ? vx : vy; Mark(log, t[p]); continue; }
                        if (!grows) { CutFloor(w, log, t[p], qx0, qy0, qx1, qy1); o = HBStore.Find(w, t[p]); }
                        else if (strips < 16) { strip[strips * 4] = qx0; strip[strips * 4 + 1] = qy0; strip[strips * 4 + 2] = qx1; strip[strips * 4 + 3] = qy1; strips++; }
                        continue;
                    }
                    Mark(log, t[p]);
                    if (k == 0 || k == 2) w[o + (k == 0 ? HBSchema.X0 : HBSchema.X1)] += upright ? vx : HBGrid.Round(dist / nx);
                    else
                    {
                        // slanted sides keep their lines
                        double tall = t[p + HBSchema.Y1] - t[p + HBSchema.Y0];
                        int l = HBGrid.Round(t[p + HBSchema.FL_SKEW0] * vy / tall), r = HBGrid.Round(t[p + HBSchema.FL_SKEW1] * vy / tall);
                        if (k == 1) { w[o + HBSchema.Y0] += vy; w[o + HBSchema.X0] += l; w[o + HBSchema.X1] += r; w[o + HBSchema.FL_SKEW0] -= l; w[o + HBSchema.FL_SKEW1] -= r; }
                        else { w[o + HBSchema.Y1] += vy; w[o + HBSchema.FL_SKEW0] += l; w[o + HBSchema.FL_SKEW1] += r; }
                    }
                }
                if (o < 0) continue;
                if (w[o + HBSchema.X1] - w[o + HBSchema.X0] < SHORT || w[o + HBSchema.Y1] - w[o + HBSchema.Y0] < SHORT)
                {
                    if (!closing) return false;
                    Remove(w, log, t[p]);
                }
            }
            for (int i = 0; i < strips; i++) AddFloor(w, log, level, strip[i * 4], strip[i * 4 + 1], strip[i * 4 + 2], strip[i * 4 + 3]);
            return true;
        }

        static bool AnyFloor(int[] w, int level, int not, int x0, int y0, int x1, int y1)
        {
            int end = HBStore.At(w[HBSchema.COUNT]);
            for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
                if (w[o + HBSchema.KIND] == HBSchema.K_FLOOR && w[o + HBSchema.LEVEL] == level && w[o + HBSchema.FL_TYPE] == HBSchema.FLOOR_SOLID && w[o] != not
                    && w[o + HBSchema.X0] < x1 && w[o + HBSchema.X1] > x0 && w[o + HBSchema.Y0] < y1 && w[o + HBSchema.Y1] > y0) return true;
            return false;
        }

        /// As far as the house lets it: moves by dist, or by the largest multiple of step that is possible, and
        /// onto the line of a parallel wall when that is within 150 mm. got[0] is how far it went (0: not at all,
        /// ops is empty). Returns OK, or why it stopped short.
        public static int MoveWallFar(int[] t, int[] ops, int id, int dist, int step, int[] got)
        {
            got[0] = 0;
            ops[0] = 0;
            int o = HBStore.Find(t, id);
            if (o < 0 || t[o + HBSchema.KIND] != HBSchema.K_WALL) return HBRules.NO_SUCH_ID;
            if (dist == 0) return HBRules.NOTHING;
            // onto another wall only when the hand is close to it: anywhere else the wall stops short of it
            int line = OntoLine(t, o, dist), code = HBRules.OK;
            if (line != 0)
            {
                code = Shift(t, ops, id, line, true);
                if (code == HBRules.OK) { got[0] = line; return code; }
            }
            if (step > 1) dist = HBGrid.Round((double)dist / step) * step;
            if (dist == 0) { ops[0] = 0; return HBRules.NOTHING; }
            code = Shift(t, ops, id, dist, false);
            if (code == HBRules.OK) { got[0] = dist; return code; }
            if (code == HBRules.TABLE_FULL || code == HBRules.TOO_MUCH || step < 1) return code;
            int way = dist > 0 ? step : -step, good = 0, bad = (System.Math.Abs(dist) + step - 1) / step;
            while (bad - good > 1)
            {
                int mid = (good + bad) / 2;
                if (Shift(t, ops, id, mid * way, false) == HBRules.OK) good = mid; else bad = mid;
            }
            if (good > 0) Shift(t, ops, id, good * way, false); else ops[0] = 0;
            got[0] = good * way;
            return code;
        }

        /// The distance to a parallel wall's line within 150 mm of dist, or 0.
        static int OntoLine(int[] t, int o, int dist)
        {
            double len = HBStore.WallLength(t, o), x0 = t[o + HBSchema.X0], y0 = t[o + HBSchema.Y0];
            double ux = (t[o + HBSchema.X1] - x0) / len, uy = (t[o + HBSchema.Y1] - y0) / len, best = PULL + 1;
            int end = HBStore.At(t[HBSchema.COUNT]), at = 0;
            for (int q = HBSchema.HEADER; q < end; q += HBSchema.STRIDE)
            {
                if (q == o || t[q + HBSchema.KIND] != HBSchema.K_WALL || t[q + HBSchema.LEVEL] != t[o + HBSchema.LEVEL]) continue;
                double a = ux * (t[q + HBSchema.Y0] - y0) - uy * (t[q + HBSchema.X0] - x0), b = ux * (t[q + HBSchema.Y1] - y0) - uy * (t[q + HBSchema.X1] - x0);
                if (System.Math.Abs(a - b) > 1 || (a <= ALONG && a >= -ALONG) || a * dist < 0 || System.Math.Abs(a - dist) >= best) continue;
                best = System.Math.Abs(a - dist);
                at = HBGrid.Round(a);
            }
            return at;
        }

        /// Stretches or shortens one end (0 or 1) of a wall towards a point, along the wall. Walls that end there
        /// must not lose it.
        public static int MoveWallEnd(int[] t, int[] ops, int id, int e, double x, double y)
        {
            ops[0] = 0;
            int o = HBStore.Find(t, id);
            if (o < 0 || t[o + HBSchema.KIND] != HBSchema.K_WALL) return HBRules.NO_SUCH_ID;
            double len = HBStore.WallLength(t, o);
            int f = o + (e == 0 ? HBSchema.X1 : HBSchema.X0), c = o + (e == 0 ? HBSchema.X0 : HBSchema.X1);
            double ux = (t[c] - t[f]) / len, uy = (t[c + 1] - t[f + 1]) / len;
            double s = (x - t[f]) * ux + (y - t[f + 1]) * uy;
            if (s < SHORT) return HBRules.WALL_SHORT;
            int[] w = Copy(t), log = NewLog(), xy = new int[2];
            OntoWall(t, t[o + HBSchema.LEVEL], id, HBGrid.Round(t[f] + ux * s), HBGrid.Round(t[f + 1] + uy * s), ux, uy, xy);
            if ((xy[0] - t[f]) * ux + (xy[1] - t[f + 1]) * uy < SHORT) return HBRules.WALL_SHORT;
            Mark(log, id);
            w[c] = xy[0]; w[c + 1] = xy[1];
            double[] along = new double[1];
            int end = HBStore.At(t[HBSchema.COUNT]);
            double reach = t[o + HBSchema.W_THICK] * 0.5 + 5;
            for (int q = HBSchema.HEADER; q < end; q += HBSchema.STRIDE)
            {
                if (q == o || t[q + HBSchema.KIND] != HBSchema.K_WALL || t[q + HBSchema.LEVEL] != t[o + HBSchema.LEVEL]) continue;
                for (int k = 0; k < 2; k++)
                {
                    int p = q + (k == 0 ? HBSchema.X0 : HBSchema.X1);
                    if (HBRules.WallDistance(t, o, t[p], t[p + 1], along) <= reach && HBRules.WallDistance(w, o, t[p], t[p + 1], along) > reach + 3) return HBRules.LOOSE;
                }
                if (HBRules.Crosses(w, o, q) && !HBRules.Crosses(t, o, q)) return HBRules.IN_THE_WAY;
            }
            if (!Refit(t, w, log, o, 0, 0)) return HBRules.OPENING_BLOCKS;
            if (Sides(w, o, HBStore.WallLength(w, o) * 0.5) == 2) SetRole(w, log, o, HBSchema.ROLE_INTERIOR);
            return Finish(t, w, log, ops);
        }

        /// The end (0 or 1) of a wall that touches no other wall and lies within reach of a point, or -1.
        public static int FreeEnd(int[] t, int id, double x, double y, int reach) { return EndNear(t, id, x, y, reach, true); }

        /// The same for an end that does touch another wall.
        public static int JoinedEnd(int[] t, int id, double x, double y, int reach) { return EndNear(t, id, x, y, reach, false); }

        static int EndNear(int[] t, int id, double x, double y, int reach, bool open)
        {
            int o = HBStore.Find(t, id), best = -1, end = HBStore.At(t[HBSchema.COUNT]);
            if (o < 0) return -1;
            double near = (double)reach * reach;
            double[] s = new double[1];
            for (int e = 0; e < 2; e++)
            {
                int px = t[o + (e == 0 ? HBSchema.X0 : HBSchema.X1)], py = t[o + (e == 0 ? HBSchema.Y0 : HBSchema.Y1)];
                double d = (px - x) * (px - x) + (py - y) * (py - y);
                if (d >= near) continue;
                bool free = true;
                for (int q = HBSchema.HEADER; q < end && free; q += HBSchema.STRIDE)
                    if (q != o && t[q + HBSchema.KIND] == HBSchema.K_WALL && t[q + HBSchema.LEVEL] == t[o + HBSchema.LEVEL] && HBRules.WallDistance(t, q, px, py, s) <= t[q + HBSchema.W_THICK] * 0.5 + 5) free = false;
                if (free == open) { near = d; best = e; }
            }
            return best;
        }

        // ---------------------------------------------------------------- deleting

        /// Takes a wall away with its openings, the devices on it and the cables and pipes inside it.
        static void DropWall(int[] w, int[] log, int id)
        {
            int o = HBStore.Find(w, id), level = w[o + HBSchema.LEVEL];
            int[] gone = new int[HBEdit.MAX_OPS];
            int n = 0, end = HBStore.At(w[HBSchema.COUNT]);
            double[] s = new double[1];
            double reach = w[o + HBSchema.W_THICK] * 0.5 + 30;
            for (int p = HBSchema.HEADER; p < end && n < gone.Length; p += HBSchema.STRIDE)
            {
                int kind = w[p + HBSchema.KIND];
                if (kind == HBSchema.K_OPENING) { if (w[p + HBSchema.O_WALL] == id) { gone[n] = w[p]; n++; } continue; }
                if ((kind != HBSchema.K_ELECTRICAL && kind != HBSchema.K_PLUMBING) || w[p + HBSchema.LEVEL] != level) continue;
                if (kind == HBSchema.K_ELECTRICAL && w[p + HBSchema.R_TYPE] == HBSchema.EL_LIGHT) continue; // hangs from the ceiling
                if (!InWall(w, o, p, reach, s)) continue;
                bool other = false; // a corner belongs to the next wall as well
                for (int q = HBSchema.HEADER; q < end && !other; q += HBSchema.STRIDE)
                    other = q != o && w[q + HBSchema.KIND] == HBSchema.K_WALL && w[q + HBSchema.LEVEL] == level && InWall(w, q, p, w[q + HBSchema.W_THICK] * 0.5 + 30, s);
                if (!other) { gone[n] = w[p]; n++; }
            }
            for (int i = 0; i < n; i++) Remove(w, log, gone[i]);
            Remove(w, log, id);
        }

        static bool InWall(int[] w, int q, int p, double reach, double[] s)
        {
            return HBRules.WallDistance(w, q, w[p + HBSchema.X0], w[p + HBSchema.Y0], s) <= reach && HBRules.WallDistance(w, q, w[p + HBSchema.R_X1], w[p + HBSchema.R_Y1], s) <= reach;
        }

        static int Drop(int[] w, int[] log, int id)
        {
            int o = HBStore.Find(w, id);
            if (o < 0) return HBRules.NO_SUCH_ID;
            int kind = w[o + HBSchema.KIND], end = HBStore.At(w[HBSchema.COUNT]);
            if (kind == HBSchema.K_WALL) DropWall(w, log, id);
            else if (kind == HBSchema.K_FLOOR)
            {
                int[] e = new int[4];
                System.Array.Copy(w, o + HBSchema.X0, e, 0, 4);
                int level = w[o + HBSchema.LEVEL], type = w[o + HBSchema.FL_TYPE];
                Remove(w, log, id);
                if (type == HBSchema.FLOOR_SOLID) RetuneBox(w, log, level, e, w[HBSchema.NEXT_ID], true);
            }
            else if (kind == HBSchema.K_STAIR)
            {
                int hole = HoleOf(w, o);
                if (hole > 0) Remove(w, log, hole);
                Remove(w, log, id);
            }
            else if (kind == HBSchema.K_LEVEL)
            {
                int levels = 0;
                for (int p = HBSchema.HEADER; p < end; p += HBSchema.STRIDE) if (w[p + HBSchema.KIND] == HBSchema.K_LEVEL) levels++;
                if (levels < 2) return HBRules.LAST_LEVEL;
                for (int p = end - HBSchema.STRIDE; p >= HBSchema.HEADER; p -= HBSchema.STRIDE) if (w[p + HBSchema.LEVEL] == id) Remove(w, log, w[p]);
                Remove(w, log, id);
            }
            else Remove(w, log, id);
            return HBRules.OK;
        }

        /// Deletes one thing with everything that makes no sense without it: a wall with its openings and
        /// devices, a stair with its hole, a level with all that is on it. A floor goes alone.
        public static int Delete(int[] t, int[] ops, int id)
        {
            int[] one = new int[1];
            one[0] = id;
            return DeleteMany(t, ops, one, 1);
        }

        /// The same for the first n of a list, in one step. Things that went with an earlier one are fine.
        public static int DeleteMany(int[] t, int[] ops, int[] ids, int n)
        {
            ops[0] = 0;
            int[] w = Copy(t), log = NewLog();
            for (int i = 0; i < n; i++)
            {
                if (HBStore.Find(t, ids[i]) < 0) return HBRules.NO_SUCH_ID;
                if (HBStore.Find(w, ids[i]) < 0) continue;
                int code = Drop(w, log, ids[i]);
                if (code != HBRules.OK) return code;
            }
            return Finish(t, w, log, ops);
        }

        /// Takes out only the stretch of a wall between the joints on either side of a point along it.
        public static int DeleteSection(int[] t, int[] ops, int id, double along)
        {
            ops[0] = 0;
            int o = HBStore.Find(t, id);
            if (o < 0 || t[o + HBSchema.KIND] != HBSchema.K_WALL) return HBRules.NO_SUCH_ID;
            double len = HBStore.WallLength(t, o), a = 0, b = len;
            double ux = (t[o + HBSchema.X1] - t[o + HBSchema.X0]) / len, uy = (t[o + HBSchema.Y1] - t[o + HBSchema.Y0]) / len;
            double[] s = new double[1];
            int end = HBStore.At(t[HBSchema.COUNT]);
            for (int q = HBSchema.HEADER; q < end; q += HBSchema.STRIDE)
            {
                if (q == o || t[q + HBSchema.KIND] != HBSchema.K_WALL || t[q + HBSchema.LEVEL] != t[o + HBSchema.LEVEL]) continue;
                double at = CrossAt(t, q, t[o + HBSchema.X0], t[o + HBSchema.Y0], ux, uy, SHORT);
                for (int e = 0; e < 2 && at < 0; e++)
                    if (HBRules.WallDistance(t, o, t[q + (e == 0 ? HBSchema.X0 : HBSchema.X1)], t[q + (e == 0 ? HBSchema.Y0 : HBSchema.Y1)], s) <= t[o + HBSchema.W_THICK] * 0.5 + 5) at = s[0];
                if (at < SHORT || at > len - SHORT) continue;
                if (at <= along && at > a) a = at;
                if (at > along && at < b) b = at;
            }
            if (b - a < SHORT) return HBRules.WALL_SHORT;
            int[] w = Copy(t), log = NewLog();
            int[] list = new int[HBSchema.MAX_OPENINGS], cut = new int[HBSchema.MAX_OPENINGS];
            int n = HBGeom.WallOpenings(t, id, list), k = 0;
            for (int i = 0; i < n; i++)
            {
                int p = list[i], from = t[p + HBSchema.O_OFFSET], to = from + t[p + HBSchema.O_WIDTH];
                if (from < b && to > a) { cut[k] = t[p]; k++; }
            }
            for (int i = 0; i < k; i++) Remove(w, log, cut[i]);
            int part = id;
            if (b < len) Split(w, log, id, b);
            if (a > 0) part = Split(w, log, id, a);
            if (part > 0) DropWall(w, log, part);
            return Finish(t, w, log, ops);
        }

        // ---------------------------------------------------------------- the floor above

        /// Copies a level to the one above, and makes that one when there is none. everything 0: outer walls with
        /// their windows, floor and stair holes. 1: all walls and openings, and the fixtures of bathrooms, so wet
        /// rooms stack. 2: all furniture as well. Doors to the outside turn into windows and open doorways into doors.
        public static int CopyUp(int[] t, int[] ops, int level, int everything)
        {
            ops[0] = 0;
            int o = HBStore.Find(t, level);
            if (o < 0 || t[o + HBSchema.KIND] != HBSchema.K_LEVEL) return HBRules.NO_LEVEL;
            int[] w = Copy(t), log = NewLog();
            int above = HBGeom.LevelAbove(t, level), end = HBStore.At(t[HBSchema.COUNT]);
            if (above >= 0)
            {
                for (int p = HBSchema.HEADER; p < end; p += HBSchema.STRIDE) if (t[p + HBSchema.KIND] == HBSchema.K_WALL && t[p + HBSchema.LEVEL] == t[above]) return HBRules.LEVEL_BUILT;
            }
            else
            {
                above = New(w, log, HBSchema.K_LEVEL, 0);
                if (above < 0) return HBRules.TABLE_FULL;
                w[above + HBSchema.LV_ELEV] = t[o + HBSchema.LV_ELEV] + t[o + HBSchema.LV_HEIGHT] + 300;
                w[above + HBSchema.LV_HEIGHT] = t[o + HBSchema.LV_HEIGHT]; w[above + HBSchema.LV_DEPTH] = 300;
            }
            int up = w[above], high = w[above + HBSchema.LV_HEIGHT];
            bool any = false;
            for (int p = HBSchema.HEADER; p < end; p += HBSchema.STRIDE)
            {
                if (t[p + HBSchema.LEVEL] != level) continue;
                int kind = t[p + HBSchema.KIND];
                if (kind == HBSchema.K_FLOOR && t[p + HBSchema.FL_TYPE] == HBSchema.FLOOR_SOLID)
                {
                    any = true;
                    if (t[p + HBSchema.FL_SKEW0] == 0 && t[p + HBSchema.FL_SKEW1] == 0) AddFloor(w, log, up, t[p + HBSchema.X0], t[p + HBSchema.Y0], t[p + HBSchema.X1], t[p + HBSchema.Y1]);
                    else CopyRecord(t, p, w, log, up);
                }
                else if (kind == HBSchema.K_WALL && (everything > 0 || t[p + HBSchema.W_ROLE] == HBSchema.ROLE_EXTERIOR))
                {
                    any = true;
                    int q = CopyRecord(t, p, w, log, up);
                    if (q < 0) return HBRules.TABLE_FULL;
                    w[q + HBSchema.W_HEIGHT] = high;
                    CopyOpenings(t, w, log, t[p], q, high);
                }
                else if (kind == HBSchema.K_FURNITURE && everything > 0 && (everything > 1 || InBathroom(t, p))) CopyRecord(t, p, w, log, up);
            }
            if (!any) return HBRules.NO_FLOOR;
            StairHoles(w, log, up);
            for (int p = HBStore.At(w[HBSchema.COUNT]) - HBSchema.STRIDE; p >= end; p -= HBSchema.STRIDE)
                if (w[p + HBSchema.KIND] == HBSchema.K_OPENING && w[p + HBSchema.O_HINGE] < 0) w[p + HBSchema.O_HINGE] = HBPlace.Swing(w, HBStore.Find(w, w[p + HBSchema.O_WALL]), w[p], w[p + HBSchema.O_OFFSET], w[p + HBSchema.O_WIDTH]);
            // furniture copied over a hole would hang in the air
            for (int h = HBStore.At(w[HBSchema.COUNT]) - HBSchema.STRIDE; h >= HBSchema.HEADER; h -= HBSchema.STRIDE)
            {
                if (w[h + HBSchema.KIND] != HBSchema.K_FLOOR || w[h + HBSchema.LEVEL] != up || w[h + HBSchema.FL_TYPE] != HBSchema.FLOOR_VOID) continue;
                for (int f = h - HBSchema.STRIDE; f >= end; f -= HBSchema.STRIDE)
                    if (w[f + HBSchema.KIND] == HBSchema.K_FURNITURE && StandsOver(w, f, h))
                    {
                        Remove(w, log, w[f]);
                        h -= HBSchema.STRIDE; // the hole itself moved down
                    }
            }
            return Finish(t, w, log, ops);
        }

        static int CopyRecord(int[] t, int p, int[] w, int[] log, int level)
        {
            int q = New(w, log, t[p + HBSchema.KIND], level);
            if (q >= 0) System.Array.Copy(t, p + HBSchema.F, w, q + HBSchema.F, 8); // not the last cell: a copy is the player's own
            return q;
        }

        static void CopyOpenings(int[] t, int[] w, int[] log, int from, int q, int high)
        {
            int[] list = new int[HBSchema.MAX_OPENINGS];
            int n = HBGeom.WallOpenings(t, from, list), wall = w[q], level = w[q + HBSchema.LEVEL];
            bool outside = w[q + HBSchema.W_ROLE] == HBSchema.ROLE_EXTERIOR;
            for (int i = 0; i < n; i++)
            {
                int p = list[i], type = t[p + HBSchema.O_TYPE];
                int r = CopyRecord(t, p, w, log, level);
                if (r < 0) return;
                w[r + HBSchema.O_WALL] = wall;
                if (outside && type != HBSchema.OP_WINDOW)
                {
                    w[r + HBSchema.O_TYPE] = HBSchema.OP_WINDOW; w[r + HBSchema.O_HINGE] = 0;
                    w[r + HBSchema.O_HEIGHT] = HBTools.OpeningSize(HBSchema.OP_WINDOW, 1); w[r + HBSchema.O_SILL] = HBTools.OpeningSize(HBSchema.OP_WINDOW, 2);
                }
                else if (type == HBSchema.OP_PASSAGE)
                {
                    int wide = HBTools.OpeningSize(HBSchema.OP_DOOR, 0);
                    if (t[p + HBSchema.O_WIDTH] > wide) { w[r + HBSchema.O_OFFSET] += (t[p + HBSchema.O_WIDTH] - wide) / 2; w[r + HBSchema.O_WIDTH] = wide; }
                    w[r + HBSchema.O_TYPE] = HBSchema.OP_DOOR; w[r + HBSchema.O_HEIGHT] = HBTools.OpeningSize(HBSchema.OP_DOOR, 1);
                    w[r + HBSchema.O_HINGE] = -1; // decided when the whole floor is there
                }
                if (w[r + HBSchema.O_SILL] + w[r + HBSchema.O_HEIGHT] > high - 100) w[r + HBSchema.O_HEIGHT] = System.Math.Max(300, high - 100 - w[r + HBSchema.O_SILL]);
            }
        }

        /// Toilet, sink, shower or bath in a room that has a toilet.
        static bool InBathroom(int[] t, int p)
        {
            int type = t[p + HBSchema.U_TYPE], level = t[p + HBSchema.LEVEL];
            if (type == HBSchema.FU_TOILET) return true;
            if (type != HBSchema.FU_SINK && type != HBSchema.FU_SHOWER && type != HBSchema.FU_BATH) return false;
            int end = HBStore.At(t[HBSchema.COUNT]);
            int[] rect = new int[8];
            for (int q = HBSchema.HEADER; q < end; q += HBSchema.STRIDE)
            {
                if (t[q + HBSchema.KIND] != HBSchema.K_FURNITURE || t[q + HBSchema.U_TYPE] != HBSchema.FU_TOILET || t[q + HBSchema.LEVEL] != level) continue;
                if (RoomAt(t, level, t[q + HBSchema.X0], t[q + HBSchema.Y0], rect) == 0) continue;
                if (t[p + HBSchema.X0] > rect[0] && t[p + HBSchema.X0] < rect[2] && t[p + HBSchema.Y0] > rect[1] && t[p + HBSchema.Y0] < rect[3]) return true;
            }
            return false;
        }

        // ---------------------------------------------------------------- the room around a point

        /// The part of a wall inside a rectangle, as a box in c. False when it stays outside.
        static bool Clip(int[] t, int q, double x0, double y0, double x1, double y1, double[] c)
        {
            double ax = t[q + HBSchema.X0], ay = t[q + HBSchema.Y0], dx = t[q + HBSchema.X1] - ax, dy = t[q + HBSchema.Y1] - ay, from = 0, to = 1;
            for (int k = 0; k < 4; k++)
            {
                double p = k == 0 ? -dx : k == 1 ? dx : k == 2 ? -dy : dy, r = k == 0 ? ax - x0 : k == 1 ? x1 - ax : k == 2 ? ay - y0 : y1 - ay;
                if (p == 0) { if (r < 0) return false; continue; }
                double u = r / p;
                if (p < 0) { if (u > from) from = u; } else if (u < to) to = u;
            }
            if (from >= to) return false;
            c[0] = System.Math.Min(ax + dx * from, ax + dx * to); c[2] = System.Math.Max(ax + dx * from, ax + dx * to);
            c[1] = System.Math.Min(ay + dy * from, ay + dy * to); c[3] = System.Math.Max(ay + dy * from, ay + dy * to);
            return true;
        }

        /// The largest rectangle between walls that holds a point. 0: no walls around it, 1: open somewhere,
        /// 2: closed. rect[0..3] = x0, y0, x1, y1 on the inner faces; rect[4..7] = id of the longest wall along the
        /// west, south, east and north side, 0 when that side is only the edge of the rectangle, as in an L-shaped room.
        public static int RoomAt(int[] t, int level, double x, double y, int[] rect)
        {
            double[] e = new double[4], c = new double[4];
            e[0] = -1e6; e[1] = -1e6; e[2] = 1e6; e[3] = 1e6;
            int end = HBStore.At(t[HBSchema.COUNT]);
            for (int i = 0; i < 8; i++) rect[i] = 0;
            for (int q = HBSchema.HEADER; q < end; q += HBSchema.STRIDE)
            {
                if (t[q + HBSchema.KIND] != HBSchema.K_WALL || t[q + HBSchema.LEVEL] != level) continue;
                double ax = t[q + HBSchema.X0], ay = t[q + HBSchema.Y0], bx = t[q + HBSchema.X1], by = t[q + HBSchema.Y1];
                if ((ay > y) != (by > y))
                {
                    double at = ax + (bx - ax) * (y - ay) / (by - ay);
                    if (at <= x) { if (at > e[0]) e[0] = at; } else if (at < e[2]) e[2] = at;
                }
                if ((ax > x) != (bx > x))
                {
                    double at = ay + (by - ay) * (x - ax) / (bx - ax);
                    if (at <= y) { if (at > e[1]) e[1] = at; } else if (at < e[3]) e[3] = at;
                }
            }
            if (e[0] < -1e5 || e[1] < -1e5 || e[2] > 1e5 || e[3] > 1e5) return 0;
            // walls that reach into the rectangle cut it back, each on the side that costs the least
            for (int q = HBSchema.HEADER; q < end; q += HBSchema.STRIDE)
            {
                if (t[q + HBSchema.KIND] != HBSchema.K_WALL || t[q + HBSchema.LEVEL] != level) continue;
                if (!Clip(t, q, e[0] + 60, e[1] + 60, e[2] - 60, e[3] - 60, c)) continue;
                double best = -1;
                int side = -1;
                for (int k = 0; k < 4; k++)
                {
                    double p = k % 2 == 0 ? x : y, line = k < 2 ? c[k + 2] : c[k - 2];
                    if (k < 2 ? line > p : line < p) continue;
                    double wide = k == 0 ? e[2] - line : k == 2 ? line - e[0] : e[2] - e[0], deep = k == 1 ? e[3] - line : k == 3 ? line - e[1] : e[3] - e[1];
                    if (wide * deep > best) { best = wide * deep; side = k; }
                }
                if (side >= 0) e[side] = side < 2 ? c[side + 2] : c[side - 2];
            }
            bool closed = true;
            for (int k = 0; k < 4; k++)
            {
                int axis = k % 2, thick = 0;
                double lo = e[1 - axis], hi = e[3 - axis], longest = 45, sum = 0;
                for (int q = HBSchema.HEADER; q < end; q += HBSchema.STRIDE)
                {
                    if (t[q + HBSchema.KIND] != HBSchema.K_WALL || t[q + HBSchema.LEVEL] != level) continue;
                    if (System.Math.Abs(t[q + HBSchema.X0 + axis] - e[k]) > ALONG || System.Math.Abs(t[q + HBSchema.X1 + axis] - e[k]) > ALONG) continue;
                    int a = t[q + HBSchema.X0 + 1 - axis], b = t[q + HBSchema.X1 + 1 - axis];
                    double share = System.Math.Min(hi, System.Math.Max(a, b)) - System.Math.Max(lo, System.Math.Min(a, b));
                    if (share <= 0) continue;
                    sum += share;
                    if (share > longest) { longest = share; rect[4 + k] = t[q]; }
                    if (t[q + HBSchema.W_THICK] > thick) thick = t[q + HBSchema.W_THICK];
                }
                rect[k] = HBGrid.Round(e[k] + (k < 2 ? thick * 0.5 : -thick * 0.5));
                if (sum < hi - lo - 200) closed = false;
            }
            return closed ? 2 : 1;
        }

        // ---------------------------------------------------------------- snapping

        static bool NearEnd(int[] t, int level, double x, double y, int reach, int[] xy)
        {
            double best = (double)reach * reach;
            bool found = false;
            int end = HBStore.At(t[HBSchema.COUNT]);
            for (int q = HBSchema.HEADER; q < end; q += HBSchema.STRIDE)
            {
                if (t[q + HBSchema.KIND] != HBSchema.K_WALL || t[q + HBSchema.LEVEL] != level) continue;
                for (int e = 0; e < 2; e++)
                {
                    int px = t[q + (e == 0 ? HBSchema.X0 : HBSchema.X1)], py = t[q + (e == 0 ? HBSchema.Y0 : HBSchema.Y1)];
                    double d = (px - x) * (px - x) + (py - y) * (py - y);
                    if (d < best) { best = d; xy[0] = px; xy[1] = py; found = true; }
                }
            }
            return found;
        }

        static int Within(int v, int a, int b)
        {
            return System.Math.Max(System.Math.Min(a, b), System.Math.Min(System.Math.Max(a, b), v));
        }

        /// Corner of a room: a wall end within reach, else each coordinate on the line of a wall nearby, else the
        /// grid. step 0 is the house's own grid.
        public static void SnapCorner(int[] t, int level, double x, double y, int reach, int step, int[] xy)
        {
            if (NearEnd(t, level, x, y, reach, xy)) return;
            HBGrid.Snap(t[HBSchema.GRID_KIND], step > 0 ? step : t[HBSchema.GRID_SIZE], x, y, xy);
            double bestX = reach, bestY = reach;
            int end = HBStore.At(t[HBSchema.COUNT]);
            for (int q = HBSchema.HEADER; q < end; q += HBSchema.STRIDE)
            {
                if (t[q + HBSchema.KIND] != HBSchema.K_WALL || t[q + HBSchema.LEVEL] != level) continue;
                int ax = t[q + HBSchema.X0], ay = t[q + HBSchema.Y0], bx = t[q + HBSchema.X1], by = t[q + HBSchema.Y1];
                if (ax == bx && System.Math.Abs(ax - x) < bestX && y > System.Math.Min(ay, by) - reach && y < System.Math.Max(ay, by) + reach) { bestX = System.Math.Abs(ax - x); xy[0] = ax; }
                if (ay == by && System.Math.Abs(ay - y) < bestY && x > System.Math.Min(ax, bx) - reach && x < System.Math.Max(ax, bx) + reach) { bestY = System.Math.Abs(ay - y); xy[1] = ay; }
            }
        }

        /// Start of a wall, or the end of a slanted one: a wall end within reach, else a point on a wall, else the grid.
        public static void SnapWall(int[] t, int level, double x, double y, int reach, int step, int[] xy)
        {
            if (NearEnd(t, level, x, y, reach, xy)) return;
            int size = step > 0 ? step : t[HBSchema.GRID_SIZE];
            HBGrid.Snap(t[HBSchema.GRID_KIND], size, x, y, xy);
            double[] s = new double[1];
            int q = HBTools.NearestWall(t, level, x, y, reach, s);
            if (q < 0) return;
            if (t[q + HBSchema.X0] == t[q + HBSchema.X1]) { xy[0] = t[q + HBSchema.X0]; xy[1] = Within(HBGrid.Round(y / size) * size, t[q + HBSchema.Y0], t[q + HBSchema.Y1]); }
            else if (t[q + HBSchema.Y0] == t[q + HBSchema.Y1]) { xy[1] = t[q + HBSchema.Y0]; xy[0] = Within(HBGrid.Round(x / size) * size, t[q + HBSchema.X0], t[q + HBSchema.X1]); }
            else
            {
                double len = HBStore.WallLength(t, q), k = System.Math.Max(0, System.Math.Min(len, HBGrid.Round(s[0] / size) * size)) / len;
                xy[0] = HBGrid.Round(t[q + HBSchema.X0] + (t[q + HBSchema.X1] - t[q + HBSchema.X0]) * k);
                xy[1] = HBGrid.Round(t[q + HBSchema.Y0] + (t[q + HBSchema.Y1] - t[q + HBSchema.Y0]) * k);
            }
        }

        /// End of a straight wall from (x0, y0): along a direction of the grid, stopping on a wall within reach.
        public static void SnapWallTo(int[] t, int level, int x0, int y0, double x, double y, int reach, int step, int[] xy)
        {
            HBGrid.SnapEnd(t[HBSchema.GRID_KIND], step > 0 ? step : t[HBSchema.GRID_SIZE], 0, 0, x - x0, y - y0, xy);
            double dx = xy[0], dy = xy[1], len = System.Math.Sqrt(dx * dx + dy * dy);
            xy[0] += x0; xy[1] += y0;
            if (len < 1) return;
            double ux = dx / len, uy = dy / len, want = (x - x0) * ux + (y - y0) * uy, best = reach;
            int end = HBStore.At(t[HBSchema.COUNT]);
            for (int q = HBSchema.HEADER; q < end; q += HBSchema.STRIDE)
            {
                if (t[q + HBSchema.KIND] != HBSchema.K_WALL || t[q + HBSchema.LEVEL] != level) continue;
                for (int e = 0; e < 3; e++)
                {
                    double s = -1;
                    if (e == 2) s = CrossAt(t, q, x0, y0, ux, uy, 0);
                    else
                    {
                        double ax = t[q + (e == 0 ? HBSchema.X0 : HBSchema.X1)] - x0, ay = t[q + (e == 0 ? HBSchema.Y0 : HBSchema.Y1)] - y0;
                        if (System.Math.Abs(ux * ay - uy * ax) <= 5) s = ax * ux + ay * uy;
                    }
                    if (s < SHORT || System.Math.Abs(s - want) >= best) continue;
                    best = System.Math.Abs(s - want);
                    xy[0] = HBGrid.Round(x0 + ux * s); xy[1] = HBGrid.Round(y0 + uy * s);
                }
            }
        }
    }
}
