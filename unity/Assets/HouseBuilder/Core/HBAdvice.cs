namespace HouseBuilder
{
    /// What feng shui says about a plan, one named rule at a time. Only rules about shape: the ones that need
    /// a compass or a birth date are left out. Every rule, who holds it and where schools disagree is in
    /// docs/FLOW.md; the wording there and here must agree.
    ///
    /// Run HBFlow for the level first, because the rules need to know the rooms. Then Begin, and Step until it
    /// returns true; each step looks at one thing. Findings are sorted, the most serious first:
    /// found[k * FSTRIDE + ...] = rule, severity 1..3, id of what offends, id of what it is seen against
    /// (0 for none), and a line x0, y0, x1, y1 in mm on the plan that shows it.
    public static class HBAdvice
    {
        public const int THROUGH_DOOR = 0, THROUGH_WINDOW = 1, STAIR_FACES = 2, BATH_FACES = 3, STOVE_SEEN = 4, NO_ARRIVAL = 5, DOOR_BLOCKED = 6, THREE_DOORS = 7, CENTRE_TAKEN = 8, CORNER_MISSING = 9, DOORS_FACE = 10,
            BED_IN_LINE = 11, BED_BATH_DOOR = 12, BED_NO_SIGHT = 13, BED_NO_WALL = 14, BED_WINDOW = 15, BED_TOILET_WALL = 16, BED_CORNER = 17,
            DESK_BACK = 18, DESK_IN_LINE = 19, DESK_NO_WALL = 20, SOFA_BACK = 21, SOFA_NO_WALL = 22,
            STOVE_BACK = 23, STOVE_IN_LINE = 24, STOVE_NO_WALL = 25, STOVE_WATER = 26, STOVE_FRIDGE = 27, BATH_ABOVE = 28,
            LEAKS_AWAY = 29, PASSED_BY = 30, BEHIND_BATH = 31, UPSTAIRS_STARVED = 32, ROOM_STALE = 33, NO_WAY_IN = 34; // from the net of rooms, see HBTopo and Net below
        public const int RULES = 35;

        public const int FSTRIDE = 8, F_RULE = 0, F_SEV = 1, F_ID = 2, F_OTHER = 3, F_X0 = 4, F_Y0 = 5, F_X1 = 6, F_Y1 = 7;
        public const int MAX_FOUND = 40;

        // job[]: progress, then the level's walls, openings and things, packed so that looking along a line is quick
        const int J_LEVEL = 0, J_PHASE = 1, J_AT = 2, J_FOUND = 3, J_WALLS = 4, J_OPENINGS = 5, J_THINGS = 6, J_FULL = 7, J_SUB = 9, J_OUTLINE = 10;
        public const int WALLS_AT = 24, WS = 8, MAX_WALLS = 110, W_Y = 1, W_DX = 2, W_DY = 3, W_HALF = 4, W_LEN = 5, W_ID = 6, W_FIRST = 7;
        public const int OPEN_AT = 904, OS = 12, MAX_OPENINGS = 160, O_Y = 1, O_WALL = 2, O_FROM = 3, O_TO = 4, O_TYPE = 5, O_ID = 6, O_NEXT = 7, O_LEFT = 8, O_RIGHT = 9, O_SILL = 10;
        public const int THING_AT = 2824, TS = 8, MAX_THINGS = 140, T_TYPE = 1, T_X = 2, T_Y = 3, T_ROT = 4, T_HALFW = 5, T_HALFD = 6, T_TALL = 7; // type -1: a stair, middle of its run
        const int USES_AT = 3944; // per room: 1 bathroom, 2 bedroom, 4 kitchen
        const int NINTHS_AT = 4008; // floor cells in each ninth of the outline
        public const int JOB = 4020;
        public const int TMP = 16;

        public static int[] NewJob() { return new int[JOB]; }
        public static double[] NewTmp() { return new double[TMP]; }
        public static int[] NewFound() { return new int[MAX_FOUND * FSTRIDE]; }
        /// What HBTopo needs of a level is known: walls, openings, things and what the rooms are used for.
        public static bool Ready(int[] job) { return job[J_PHASE] > 2; }
        public static int Openings(int[] job) { return job[J_OPENINGS]; }
        public static int Things(int[] job) { return job[J_THINGS]; }
        public static int Uses(int[] job, int room) { return job[USES_AT + room]; } // 1 bathroom, 2 bedroom, 4 kitchen
        /// Does a front door look straight at an opening? Both as places in job. tmp gets the line 0..3 and its length 4.
        public static bool InLine(int[] job, int entry, int o, double[] tmp) { int side = Indoors(job, entry); return side != 0 && Ahead(job, entry, o, side, true, tmp); }

        public static int Count(int[] job) { return job[J_FOUND]; }
        /// True when the level has more walls or furniture than fit; the rest was not looked at.
        public static bool TooBig(int[] job) { return job[J_FULL] == 1; }

        public static void Begin(int level, int[] job)
        {
            for (int i = 0; i < WALLS_AT; i++) job[i] = 0;
            for (int i = USES_AT; i < JOB; i++) job[i] = 0;
            job[J_LEVEL] = level; job[J_AT] = HBSchema.HEADER;
        }

        /// Looks at one more thing. m, f and pull are HBFlow's, finished for the same level. True when done.
        public static bool Step(int[] t, int[] m, double[] f, double[] pull, int[] job, double[] tmp, int[] found)
        {
            int ph = job[J_PHASE];
            if (ph == 0) StepWalls(t, job);
            else if (ph == 1) StepOpenings(t, m, f, pull, job);
            else if (ph == 2) StepThings(t, m, f, pull, job);
            else if (ph == 3) StepOutline(m, f, pull, job, found);
            else if (ph == 4) StepEntries(job, tmp, found);
            else if (ph == 5) StepDoors(job, tmp, found);
            else if (ph == 6) StepFurniture(m, f, pull, job, tmp, found);
            else if (ph == 7) StepBelow(t, m, f, pull, job, found);
            return job[J_PHASE] > 7;
        }

        static void Next(int[] job, int at) { job[J_PHASE] = job[J_PHASE] + 1; job[J_AT] = at; job[J_SUB] = 0; }

        static void Add(int[] job, int[] found, int rule, int sev, int id, int other, double x0, double y0, double x1, double y1)
        {
            int n = job[J_FOUND];
            if (n == MAX_FOUND) { if (found[(n - 1) * FSTRIDE + F_SEV] >= sev) return; n--; }
            int i = n;
            while (i > 0 && found[(i - 1) * FSTRIDE + F_SEV] < sev) { System.Array.Copy(found, (i - 1) * FSTRIDE, found, i * FSTRIDE, FSTRIDE); i--; }
            int p = i * FSTRIDE;
            found[p] = rule; found[p + F_SEV] = sev; found[p + F_ID] = id; found[p + F_OTHER] = other;
            found[p + F_X0] = HBGrid.Round(x0); found[p + F_Y0] = HBGrid.Round(y0); found[p + F_X1] = HBGrid.Round(x1); found[p + F_Y1] = HBGrid.Round(y1);
            job[J_FOUND] = n + 1;
        }

        // ---------- gathering ----------

        // Some records a call.
        static void StepWalls(int[] t, int[] job)
        {
            int end = HBStore.At(t[HBSchema.COUNT]), o = job[J_AT];
            for (int k = 0; k < 40 && o < end; k++)
            {
                int r = o;
                o += HBSchema.STRIDE;
                if (t[r + HBSchema.KIND] != HBSchema.K_WALL || t[r + HBSchema.LEVEL] != job[J_LEVEL]) continue;
                int n = job[J_WALLS];
                if (n == MAX_WALLS) { job[J_FULL] = 1; continue; }
                int w = WALLS_AT + n * WS;
                job[w] = t[r + HBSchema.X0]; job[w + W_Y] = t[r + HBSchema.Y0];
                job[w + W_DX] = t[r + HBSchema.X1] - t[r + HBSchema.X0]; job[w + W_DY] = t[r + HBSchema.Y1] - t[r + HBSchema.Y0];
                job[w + W_HALF] = t[r + HBSchema.W_THICK] / 2; job[w + W_LEN] = HBGrid.Round(HBStore.WallLength(t, r)); job[w + W_ID] = t[r]; job[w + W_FIRST] = -1;
                job[J_WALLS] = n + 1;
            }
            job[J_AT] = o;
            if (o >= end) Next(job, HBSchema.HEADER);
        }

        static void StepOpenings(int[] t, int[] m, double[] f, double[] pull, int[] job)
        {
            int end = HBStore.At(t[HBSchema.COUNT]), o = job[J_AT];
            for (int k = 0; k < 40 && o < end; k++)
            {
                int r = o;
                o += HBSchema.STRIDE;
                if (t[r + HBSchema.KIND] != HBSchema.K_OPENING || t[r + HBSchema.LEVEL] != job[J_LEVEL]) continue;
                int n = job[J_OPENINGS], w = WALLS_AT, last = WALLS_AT + job[J_WALLS] * WS;
                while (w < last && job[w + W_ID] != t[r + HBSchema.O_WALL]) w += WS;
                if (w >= last || n == MAX_OPENINGS) { job[J_FULL] = 1; continue; }
                int q = OPEN_AT + n * OS;
                double from = t[r + HBSchema.O_OFFSET], to = from + t[r + HBSchema.O_WIDTH], len = job[w + W_LEN], ux = job[w + W_DX] / len, uy = job[w + W_DY] / len;
                double x = job[w] + ux * (from + to) * 0.5, y = job[w + W_Y] + uy * (from + to) * 0.5, off = job[w + W_HALF] + 250;
                job[q] = HBGrid.Round(x); job[q + O_Y] = HBGrid.Round(y); job[q + O_WALL] = w; job[q + O_FROM] = t[r + HBSchema.O_OFFSET]; job[q + O_TO] = HBGrid.Round(to);
                job[q + O_TYPE] = t[r + HBSchema.O_TYPE]; job[q + O_ID] = t[r]; job[q + O_SILL] = t[r + HBSchema.O_SILL];
                job[q + O_LEFT] = HBFlow.RoomAt(m, f, pull, x - uy * off, y + ux * off); job[q + O_RIGHT] = HBFlow.RoomAt(m, f, pull, x + uy * off, y - ux * off);
                job[q + O_NEXT] = job[w + W_FIRST]; job[w + W_FIRST] = q;
                job[J_OPENINGS] = n + 1;
                k += 5;
            }
            job[J_AT] = o;
            if (o >= end) Next(job, HBSchema.HEADER);
        }

        static void StepThings(int[] t, int[] m, double[] f, double[] pull, int[] job)
        {
            int end = HBStore.At(t[HBSchema.COUNT]), o = job[J_AT];
            for (int k = 0; k < 40 && o < end; k++)
            {
                int r = o, kind = t[o + HBSchema.KIND];
                o += HBSchema.STRIDE;
                if (kind != HBSchema.K_FURNITURE && kind != HBSchema.K_STAIR || t[r + HBSchema.LEVEL] != job[J_LEVEL]) continue;
                int n = job[J_THINGS], q = THING_AT + n * TS;
                if (n == MAX_THINGS) { job[J_FULL] = 1; continue; }
                k += 3;
                double x = t[r + HBSchema.X0], y = t[r + HBSchema.Y0];
                job[q] = t[r];
                if (kind == HBSchema.K_STAIR)
                {
                    double half = t[r + HBSchema.S_RUN] * 0.5;
                    job[q + T_TYPE] = -1; job[q + T_ROT] = t[r + HBSchema.S_DIR]; job[q + T_HALFW] = t[r + HBSchema.S_WIDTH] / 2; job[q + T_HALFD] = HBGrid.Round(half); job[q + T_TALL] = 0;
                    x += HBStore.Cos(t[r + HBSchema.S_DIR]) * half; y += HBStore.Sin(t[r + HBSchema.S_DIR]) * half;
                }
                else
                {
                    if (t[r + HBSchema.U_H] < 100) continue; // a rug
                    int type = t[r + HBSchema.U_TYPE], use = type == HBSchema.FU_TOILET || type == HBSchema.FU_SHOWER || type == HBSchema.FU_BATH ? 1 : type == HBSchema.FU_BED ? 2 : type == HBSchema.FU_STOVE ? 4 : 0;
                    job[q + T_TYPE] = type; job[q + T_ROT] = t[r + HBSchema.U_ROT]; job[q + T_HALFW] = t[r + HBSchema.U_W] / 2; job[q + T_HALFD] = t[r + HBSchema.U_D] / 2; job[q + T_TALL] = t[r + HBSchema.U_H] >= HBFlow.TALL ? 1 : 0;
                    int room = HBFlow.RoomAt(m, f, pull, x, y);
                    if (room > 0) job[USES_AT + room] = job[USES_AT + room] | use;
                }
                job[q + T_X] = HBGrid.Round(x); job[q + T_Y] = HBGrid.Round(y);
                job[J_THINGS] = n + 1;
            }
            job[J_AT] = o;
            if (o >= end) Next(job, 0);
        }

        static bool Bath(int[] job, int room) { return room > 0 && (job[USES_AT + room] & 1) != 0; }

        // ---------- looking along lines ----------

        // Can one look from a to b? Walls stop the look, tall furniture too when tall is true. open: 0 all doors
        // shut, 1 doors open. The two walls named are left out: the ones the line starts and ends in.
        static bool Clear(int[] job, double ax, double ay, double bx, double by, int open, bool tall, int skipA, int skipB)
        {
            double rx = bx - ax, ry = by - ay;
            int end = WALLS_AT + job[J_WALLS] * WS;
            for (int w = WALLS_AT; w < end; w += WS)
            {
                if (w == skipA || w == skipB) continue;
                double sx = job[w + W_DX], sy = job[w + W_DY], d = rx * sy - ry * sx;
                if (d == 0) continue;
                double qx = job[w] - ax, qy = job[w + W_Y] - ay, u = (qx * sy - qy * sx) / d;
                if (u < 0 || u > 1) continue;
                double v = (qx * ry - qy * rx) / d;
                if (v < 0 || v > 1) continue;
                if (OpeningAt(job, w, v * job[w + W_LEN], open) < 0) return false;
            }
            if (!tall) return true;
            end = THING_AT + job[J_THINGS] * TS;
            for (int q = THING_AT; q < end; q += TS)
            {
                if (job[q + T_TALL] == 0) continue;
                double c = HBStore.Cos(job[q + T_ROT]), s = HBStore.Sin(job[q + T_ROT]), hx = job[q + T_HALFD], hy = job[q + T_HALFW];
                double px = ax - job[q + T_X], py = ay - job[q + T_Y];
                // clip the line to the thing's own rectangle
                double x = px * c + py * s, y = py * c - px * s, dx = rx * c + ry * s, dy = ry * c - rx * s, lo = 0, hi = 1;
                if (dx == 0) { if (x < -hx || x > hx) continue; }
                else { double g = (-hx - x) / dx, h = (hx - x) / dx; lo = System.Math.Max(lo, System.Math.Min(g, h)); hi = System.Math.Min(hi, System.Math.Max(g, h)); }
                if (dy == 0) { if (y < -hy || y > hy) continue; }
                else { double g = (-hy - y) / dy, h = (hy - y) / dy; lo = System.Math.Max(lo, System.Math.Min(g, h)); hi = System.Math.Min(hi, System.Math.Max(g, h)); }
                if (lo < hi) return false;
            }
            return true;
        }

        // The opening of a wall at a distance along it, or -1. open: 0 only openings without a door, 1 also doors, 2 also windows.
        static int OpeningAt(int[] job, int w, double at, int open)
        {
            for (int o = job[w + W_FIRST]; o >= 0; o = job[o + O_NEXT])
            {
                if (at < job[o + O_FROM] || at > job[o + O_TO]) continue;
                int type = job[o + O_TYPE];
                if (open == 2 || type == HBSchema.OP_PASSAGE || open == 1 && type != HBSchema.OP_WINDOW) return o;
            }
            return -1;
        }

        const double OVERLAP = 200; // mm two things must share before they count as in line

        // Is opening b straight ahead of opening a, looking along side * (normal of a)? Then tmp gets the line
        // 0..3 and its length 4. Three lanes are tried; two of them must be clear.
        static bool Ahead(int[] job, int a, int b, int side, bool tall, double[] tmp)
        {
            int wa = job[a + O_WALL], wb = job[b + O_WALL];
            if (wa == wb) return false;
            double la = job[wa + W_LEN], lb = job[wb + W_LEN], ux = job[wa + W_DX] / la, uy = job[wa + W_DY] / la, nx = -uy * side, ny = ux * side;
            double vx = job[wb + W_DX] / lb, vy = job[wb + W_DY] / lb, par = System.Math.Abs(ux * vx + uy * vy);
            if (par < 0.86) return false;
            double dx = job[b] - job[a], dy = job[b + O_Y] - job[a + O_Y], far = dx * nx + dy * ny, lat = dx * ux + dy * uy;
            if (far < 300) return false;
            double ha = (job[a + O_TO] - job[a + O_FROM]) * 0.5, hb = (job[b + O_TO] - job[b + O_FROM]) * 0.5 * par;
            return Lanes(job, job[a], job[a + O_Y], ux, uy, nx, ny, System.Math.Max(-ha, lat - hb), System.Math.Min(ha, lat + hb), job[wa + W_HALF] + 10, far - job[wb + W_HALF] - 10, 1, tall, wa, wb, tmp);
        }

        // Three lanes between lo and hi, sideways from (x, y); from and to are distances ahead.
        static bool Lanes(int[] job, double x, double y, double ux, double uy, double nx, double ny, double lo, double hi, double from, double to, int open, bool tall, int wa, int wb, double[] tmp)
        {
            if (hi - lo < OVERLAP || to <= from) return false;
            int clear = 0;
            double sum = 0;
            for (int k = 1; k <= 3; k++)
            {
                double at = lo + (hi - lo) * 0.25 * k, sx = x + ux * at, sy = y + uy * at;
                if (!Clear(job, sx + nx * from, sy + ny * from, sx + nx * to, sy + ny * to, open, tall, wa, wb)) continue;
                clear++; sum += at;
            }
            if (clear < 2) return false;
            sum = sum / clear;
            tmp[0] = x + ux * sum; tmp[1] = y + uy * sum; tmp[2] = tmp[0] + nx * to; tmp[3] = tmp[1] + ny * to; tmp[4] = to;
            return true;
        }

        // Is thing q in the strip straight in front of opening a, on that side? Doors shut: only in the same room.
        static bool InStrip(int[] job, int a, int q, int side, double[] tmp)
        {
            int wa = job[a + O_WALL];
            double la = job[wa + W_LEN], ux = job[wa + W_DX] / la, uy = job[wa + W_DY] / la, nx = -uy * side, ny = ux * side;
            double c = HBStore.Cos(job[q + T_ROT]), s = HBStore.Sin(job[q + T_ROT]), hd = job[q + T_HALFD], hw = job[q + T_HALFW];
            double dx = job[q + T_X] - job[a], dy = job[q + T_Y] - job[a + O_Y];
            double far = dx * nx + dy * ny, lat = dx * ux + dy * uy;
            double deep = System.Math.Abs(c * nx + s * ny) * hd + System.Math.Abs(c * ny - s * nx) * hw, wide = System.Math.Abs(c * ux + s * uy) * hd + System.Math.Abs(c * uy - s * ux) * hw;
            double ha = (job[a + O_TO] - job[a + O_FROM]) * 0.5;
            if (far <= 0) return false;
            return Lanes(job, job[a], job[a + O_Y], ux, uy, nx, ny, System.Math.Max(-ha, lat - wide), System.Math.Min(ha, lat + wide), job[wa + W_HALF] + 10, System.Math.Max(far - deep - 10, job[wa + W_HALF] + 11), 0, false, wa, -1, tmp);
        }

        // ---------- the outline and its middle ----------

        static void StepOutline(int[] m, double[] f, double[] pull, int[] job, int[] found)
        {
            // the outline: smallest rectangle round all rooms, in cells
            int nx = m[HBFlow.NX], ny = m[HBFlow.NY], row = job[J_AT], sub = job[J_SUB];
            int bx0 = J_OUTLINE, by0 = J_OUTLINE + 1, bx1 = J_OUTLINE + 2, by1 = J_OUTLINE + 3;
            if (sub == 0)
            {
                if (row == 0) { job[bx0] = nx; job[by0] = ny; job[bx1] = -1; job[by1] = -1; }
                for (int k = 0; k < 8 && row < ny; k++)
                {
                    int a = row * nx, b = a + nx - 1, y = row;
                    row++;
                    while (a <= b && NoRoom(f, pull, a)) a++;
                    if (a > b) continue;
                    while (NoRoom(f, pull, b)) b--;
                    job[bx0] = System.Math.Min(job[bx0], a - y * nx); job[bx1] = System.Math.Max(job[bx1], b - y * nx);
                    job[by0] = System.Math.Min(job[by0], y); job[by1] = y;
                }
                job[J_AT] = row;
                if (row >= ny) { if (job[bx1] < 0) { Next(job, 0); return; } job[J_AT] = job[by0]; job[J_SUB] = 1; }
                return;
            }
            double w = job[bx1] + 1 - job[bx0], h = job[by1] + 1 - job[by0], ox = m[HBFlow.OX] + job[bx0] * (double)m[HBFlow.SIZE], oy = m[HBFlow.OY] + job[by0] * (double)m[HBFlow.SIZE];
            double wmm = w * m[HBFlow.SIZE], hmm = h * m[HBFlow.SIZE];
            if (sub == 1)
            {
                for (int k = 0; k < 5 && row <= job[by1]; k++)
                {
                    int third = (int)((row + 0.5 - job[by0]) * 3 / h);
                    for (int x = job[bx0]; x <= job[bx1]; x++)
                    {
                        if (NoRoom(f, pull, row * nx + x)) continue;
                        int c = NINTHS_AT + third * 3 + (int)((x + 0.5 - job[bx0]) * 3 / w);
                        job[c] = job[c] + 1;
                    }
                    row++;
                }
                job[J_AT] = row;
                if (row > job[by1]) job[J_SUB] = 2;
                return;
            }
            // a corner counts as missing when more than a third of its ninth is not there
            double full = w * h / 9, worst = 1;
            int gone = 0, which = 0;
            for (int k = 0; k < 4; k++)
            {
                double have = job[NINTHS_AT + (k < 2 ? 0 : 6) + (k % 2 == 0 ? 0 : 2)] / full;
                if (have > 0.62) continue; // two thirds, less what the grid may be out by
                gone++;
                if (have < worst) { worst = have; which = k; }
            }
            if (gone > 0 && w > 5 && h > 5)
            {
                double cx = ox + (which % 2 == 0 ? 0 : wmm), cy = oy + (which < 2 ? 0 : hmm);
                Add(job, found, CORNER_MISSING, worst < 0.15 ? 2 : 1, 0, 0, cx, cy, cx + (which % 2 == 0 ? wmm : -wmm) / 3, cy + (which < 2 ? hmm : -hmm) / 3);
            }
            // what stands in the middle ninth: by its own middle, or a quarter of it at the edge, which is minor;
            // a bathroom also when it covers the very centre
            double mx = ox + wmm * 0.5, my = oy + hmm * 0.5;
            int room = HBFlow.RoomAt(m, f, pull, mx, my), bath = -1, stove = -1, stair = -1, sevS = 0, sevT = 0, end = THING_AT + job[J_THINGS] * TS;
            for (int q = THING_AT; q < end; q += TS)
            {
                int type = job[q + T_TYPE];
                bool wet = type == HBSchema.FU_TOILET || type == HBSchema.FU_SHOWER || type == HBSchema.FU_BATH;
                bool mid = System.Math.Abs(job[q + T_X] - mx) * 6 < wmm && System.Math.Abs(job[q + T_Y] - my) * 6 < hmm;
                if (wet && bath < 0 && (mid || Bath(job, room) && HBFlow.RoomAt(m, f, pull, job[q + T_X], job[q + T_Y]) == room)) bath = q;
                if (type != -1 && type != HBSchema.FU_STOVE) continue;
                int sev = mid ? 2 : InMiddle(job, q, mx, my, wmm / 6, hmm / 6) >= 0.25 ? 1 : 0;
                if (type == -1) { if (sev > sevT) { sevT = sev; stair = q; } }
                else if (sev > sevS) { sevS = sev; stove = q; }
            }
            if (bath >= 0) Add(job, found, CENTRE_TAKEN, Bath(job, room) ? 3 : 2, job[bath], 0, mx, my, job[bath + T_X], job[bath + T_Y]);
            if (stove >= 0) Add(job, found, CENTRE_TAKEN, sevS, job[stove], 0, mx, my, job[stove + T_X], job[stove + T_Y]);
            if (stair >= 0) Add(job, found, CENTRE_TAKEN, sevT, job[stair], 0, mx, my, job[stair + T_X], job[stair + T_Y]);
            Next(job, 0);
        }

        // The share of a thing that lies within halfX and halfY of a point.
        static double InMiddle(int[] job, int q, double x, double y, double halfX, double halfY)
        {
            double c = System.Math.Abs(HBStore.Cos(job[q + T_ROT])), s = System.Math.Abs(HBStore.Sin(job[q + T_ROT])), hx = c * job[q + T_HALFD] + s * job[q + T_HALFW], hy = s * job[q + T_HALFD] + c * job[q + T_HALFW];
            double w = System.Math.Min(x + halfX, job[q + T_X] + hx) - System.Math.Max(x - halfX, job[q + T_X] - hx), h = System.Math.Min(y + halfY, job[q + T_Y] + hy) - System.Math.Max(y - halfY, job[q + T_Y] - hy);
            return w <= 0 || h <= 0 ? 0 : w * h / (4 * hx * hy);
        }

        static bool NoRoom(double[] f, double[] pull, int cell) { int r = HBFlow.RoomOf(pull, cell); return r == 0 || f[r * HBFlow.FR_ROW + HBFlow.FR_OPEN] > 0; }

        // ---------- what the front door looks at ----------

        // Which side of an entry is indoors: 1 left of its wall, -1 right, 0 neither or both.
        static int Indoors(int[] job, int o) { bool l = job[o + O_LEFT] > 0, r = job[o + O_RIGHT] > 0; return l == r ? 0 : l ? 1 : -1; }

        // One entry against one part of the house a call.
        static void StepEntries(int[] job, double[] tmp, int[] found)
        {
            int n = job[J_OPENINGS], i = job[J_AT];
            while (i < n && job[OPEN_AT + i * OS + O_TYPE] != HBSchema.OP_ENTRY) i++;
            job[J_AT] = i;
            if (i >= n) { Next(job, 0); return; }
            int e = OPEN_AT + i * OS, sub = job[J_SUB], side = Indoors(job, e), w = job[e + O_WALL], opens = OPEN_AT + n * OS;
            if (side == 0 || sub > 3) { job[J_AT] = i + 1; job[J_SUB] = 0; return; }
            job[J_SUB] = sub + 1;
            double len = job[w + W_LEN], ux = job[w + W_DX] / len, uy = job[w + W_DY] / len, nx = -uy * side, ny = ux * side, half = (job[e + O_TO] - job[e + O_FROM]) * 0.5;
            if (sub == 0)
            {
                // straight through to a back door, and to the window most directly ahead
                double best = 0, wx0 = 0, wy0 = 0, wx1 = 0, wy1 = 0;
                int window = -1;
                for (int o = OPEN_AT; o < opens; o += OS)
                {
                    if (o == e || job[o + O_LEFT] > 0 && job[o + O_RIGHT] > 0) continue;
                    if (!Ahead(job, e, o, side, true, tmp)) continue;
                    if (job[o + O_TYPE] != HBSchema.OP_WINDOW) { Add(job, found, THROUGH_DOOR, tmp[4] <= 12000 ? 3 : 2, job[o + O_ID], job[e + O_ID], tmp[0], tmp[1], tmp[2], tmp[3]); continue; }
                    double score = job[o + O_TO] - job[o + O_FROM] - System.Math.Abs((job[o] - job[e]) * ux + (job[o + O_Y] - job[e + O_Y]) * uy);
                    if (window >= 0 && score <= best) continue;
                    window = o; best = score; wx0 = tmp[0]; wy0 = tmp[1]; wx1 = tmp[2]; wy1 = tmp[3];
                }
                if (window >= 0) Add(job, found, THROUGH_WINDOW, job[window + O_SILL] < 300 ? 2 : 1, job[window + O_ID], job[e + O_ID], wx0, wy0, wx1, wy1);
            }
            else if (sub == 1)
            {
                int end = THING_AT + job[J_THINGS] * TS;
                double from = job[w + W_HALF] + 10;
                for (int q = THING_AT; q < end; q += TS)
                {
                    int type = job[q + T_TYPE];
                    if (type == -1)
                    {
                        // the lowest step, with the stair climbing away from the door
                        double c = HBStore.Cos(job[q + T_ROT]), s = HBStore.Sin(job[q + T_ROT]);
                        if (c * nx + s * ny < 0.86) continue;
                        double fx = job[q + T_X] - c * job[q + T_HALFD] - job[e], fy = job[q + T_Y] - s * job[q + T_HALFD] - job[e + O_Y], far = fx * nx + fy * ny, lat = fx * ux + fy * uy;
                        if (far > 6000) continue;
                        if (Lanes(job, job[e], job[e + O_Y], ux, uy, nx, ny, System.Math.Max(-half, lat - job[q + T_HALFW]), System.Math.Min(half, lat + job[q + T_HALFW]), from, far - 10, 1, true, w, -1, tmp))
                            Add(job, found, STAIR_FACES, far <= 4000 ? 3 : 2, job[q], job[e + O_ID], tmp[0], tmp[1], tmp[2], tmp[3]);
                    }
                    else if (type == HBSchema.FU_STOVE)
                    {
                        double dx = job[q + T_X] - job[e], dy = job[q + T_Y] - job[e + O_Y], dist = System.Math.Sqrt(dx * dx + dy * dy);
                        if (dx * nx + dy * ny < 0.7 * dist) continue; // well off to the side is not the first thing one sees
                        if (Clear(job, job[e] + nx * from, job[e + O_Y] + ny * from, job[q + T_X], job[q + T_Y], 1, true, w, -1)) Add(job, found, STOVE_SEEN, 2, job[q], job[e + O_ID], job[e], job[e + O_Y], job[q + T_X], job[q + T_Y]);
                    }
                }
            }
            else if (sub == 2)
            {
                for (int o = OPEN_AT; o < opens; o += OS)
                    if (o != e && job[o + O_TYPE] != HBSchema.OP_WINDOW && Bath(job, job[o + O_LEFT]) != Bath(job, job[o + O_RIGHT]) && Ahead(job, e, o, side, true, tmp)) Add(job, found, BATH_FACES, 2, job[o + O_ID], job[e + O_ID], tmp[0], tmp[1], tmp[2], tmp[3]);
            }
            else
            {
                // a metre to arrive in: no furniture, and no wall straight ahead
                int q = Standing(job, e, side, 1000, 0);
                double x = job[e], y = job[e + O_Y], from = job[w + W_HALF] + 10;
                if (q >= 0) { Add(job, found, NO_ARRIVAL, 2, job[q], job[e + O_ID], x, y, job[q + T_X], job[q + T_Y]); return; }
                int hit = FirstWall(job, x + nx * from, y + ny * from, x + nx * (from + 1000), y + ny * (from + 1000), w, tmp);
                if (hit >= 0) Add(job, found, NO_ARRIVAL, 1, job[hit + W_ID], job[e + O_ID], x, y, x + nx * (from + 1000 * tmp[5]), y + ny * (from + 1000 * tmp[5]));
            }
        }

        // Furniture standing in the doorway's strip closer than reach, or -1.
        static int Standing(int[] job, int o, int side, double reach, double inset)
        {
            int w = job[o + O_WALL], end = THING_AT + job[J_THINGS] * TS;
            double len = job[w + W_LEN], ux = job[w + W_DX] / len, uy = job[w + W_DY] / len, nx = -uy * side, ny = ux * side, half = (job[o + O_TO] - job[o + O_FROM]) * 0.5 - inset;
            for (int q = THING_AT; q < end; q += TS)
            {
                if (job[q + T_TYPE] == -1) continue;
                double dx = job[q + T_X] - job[o], dy = job[q + T_Y] - job[o + O_Y], far = dx * nx + dy * ny, lat = System.Math.Abs(dx * ux + dy * uy);
                if (far <= 0 || far > reach + 2500 || lat > half + 2500) continue;
                double c = HBStore.Cos(job[q + T_ROT]), s = HBStore.Sin(job[q + T_ROT]), hd = job[q + T_HALFD], hw = job[q + T_HALFW];
                double deep = System.Math.Abs(c * nx + s * ny) * hd + System.Math.Abs(c * ny - s * nx) * hw, wide = System.Math.Abs(c * ux + s * uy) * hd + System.Math.Abs(c * uy - s * ux) * hw;
                if (far - deep < job[w + W_HALF] + reach && lat < half + wide - 50) return q;
            }
            return -1;
        }

        // The first wall between two points, or -1; tmp[5] how far along it is, 0..1, tmp[6] where on the wall.
        static int FirstWall(int[] job, double ax, double ay, double bx, double by, int skip, double[] tmp)
        {
            double rx = bx - ax, ry = by - ay, best = 2;
            int hit = -1, end = WALLS_AT + job[J_WALLS] * WS;
            for (int w = WALLS_AT; w < end; w += WS)
            {
                if (w == skip) continue;
                double sx = job[w + W_DX], sy = job[w + W_DY], d = rx * sy - ry * sx;
                if (d == 0) continue;
                double qx = job[w] - ax, qy = job[w + W_Y] - ay, u = (qx * sy - qy * sx) / d;
                if (u < 0 || u > 1 || u >= best) continue;
                double v = (qx * ry - qy * rx) / d;
                if (v < 0 || v > 1) continue;
                best = u; hit = w; tmp[5] = u; tmp[6] = v * job[w + W_LEN];
            }
            return hit;
        }

        // ---------- doors ----------

        // One opening a call: blocked, face to face with another bedroom door, first of three in a row.
        static void StepDoors(int[] job, double[] tmp, int[] found)
        {
            int n = job[J_OPENINGS], i = job[J_AT];
            while (i < n && job[OPEN_AT + i * OS + O_TYPE] == HBSchema.OP_WINDOW) i++;
            job[J_AT] = i + 1;
            if (i >= n) { Next(job, 0); return; }
            int a = OPEN_AT + i * OS, w = job[a + O_WALL], end = OPEN_AT + n * OS;
            if (job[a + O_TYPE] != HBSchema.OP_ENTRY)
                for (int side = -1; side <= 1; side += 2)
                {
                    if (RoomBeside(job, a, side) == 0) continue;
                    int q = Standing(job, a, side, 500, 100);
                    if (q >= 0) Add(job, found, DOOR_BLOCKED, 2, job[q], job[a + O_ID], job[a], job[a + O_Y], job[q + T_X], job[q + T_Y]);
                }
            if (Gap(job, a)) return;
            // look one way only, so each row is met once: east, or north from doors in walls that run east
            double len = job[w + W_LEN], nx = -job[w + W_DY] / len, ny = job[w + W_DX] / len;
            int look = nx > 0.001 || nx > -0.001 && ny > 0 ? 1 : -1, last = a, count = 1;
            double x0 = 0, y0 = 0, x1 = 0, y1 = 0, had = 0;
            for (int b = OPEN_AT; b < end; b += OS)
                if (b != a && job[b + O_TYPE] != HBSchema.OP_WINDOW && !Gap(job, b) && Ahead(job, a, b, -look, false, tmp)) return; // not the first of its row
            // walk from door to door: the nearest one still in line with the first
            for (int k = 0; k < 6; k++)
            {
                int near = -1; double best = 0;
                for (int b = OPEN_AT; b < end; b += OS)
                {
                    if (b == a || job[b + O_TYPE] == HBSchema.OP_WINDOW || Gap(job, b)) continue;
                    double far = ((job[b] - job[a]) * nx + (job[b + O_Y] - job[a + O_Y]) * ny) * look;
                    if (far <= had + 300 || near >= 0 && far >= best) continue;
                    if (!Ahead(job, a, b, look, false, tmp)) continue;
                    near = b; best = far; x0 = tmp[0]; y0 = tmp[1]; x1 = tmp[2]; y1 = tmp[3];
                }
                if (near < 0) break;
                if (count == 1 && best <= 3000 && !Beds(job, a, look) && Beds(job, a, -look) && Beds(job, near, look)) Add(job, found, DOORS_FACE, 1, job[a + O_ID], job[near + O_ID], x0, y0, x1, y1);
                last = near; had = best; count++;
            }
            if (count >= 3) Add(job, found, THREE_DOORS, 2, job[last + O_ID], job[a + O_ID], x0, y0, x1, y1);
        }

        // Too wide to be a door: a room that opens into the next.
        static bool Gap(int[] job, int o) { return job[o + O_TYPE] == HBSchema.OP_PASSAGE && job[o + O_TO] - job[o + O_FROM] > 1200; }
        static int RoomBeside(int[] job, int o, int side) { return job[o + (side == 1 ? O_LEFT : O_RIGHT)]; }
        static bool Beds(int[] job, int o, int side) { int r = RoomBeside(job, o, side); return r > 0 && (job[USES_AT + r] & 2) != 0; }

        // ---------- beds, desks, sofas, stoves ----------

        const int NOTHING = 0, SOLID = 1, WINDOW = 2;

        // What is behind a thing's back within reach: tried at three places across its width. tmp[7] the wall,
        // tmp[8] the window's id.
        static int Behind(int[] job, int q, double reach, double[] tmp)
        {
            double c = HBStore.Cos(job[q + T_ROT]), s = HBStore.Sin(job[q + T_ROT]), hd = job[q + T_HALFD], hw = job[q + T_HALFW];
            int solid = 0, window = 0; tmp[7] = -1; tmp[8] = 0;
            for (int k = -1; k <= 1; k++)
            {
                double x = job[q + T_X] - c * (hd - 60) - s * hw * 0.7 * k, y = job[q + T_Y] - s * (hd - 60) + c * hw * 0.7 * k;
                int w = FirstWall(job, x, y, x - c * (reach + 60), y - s * (reach + 60), -1, tmp);
                if (w < 0) continue;
                int o = OpeningAt(job, w, tmp[6], 2);
                if (o < 0) { solid++; tmp[7] = w; }
                else if (job[o + O_TYPE] == HBSchema.OP_WINDOW) { window++; tmp[7] = w; tmp[8] = job[o + O_ID]; }
            }
            return window > 0 ? WINDOW : solid >= 2 ? SOLID : NOTHING;
        }

        static bool Judged(int type) { return type == HBSchema.FU_BED || type == HBSchema.FU_DESK || type == HBSchema.FU_STOVE || type == HBSchema.FU_SOFA; }

        // One bed, desk, sofa or stove a call. The person lies with the head at the back of a bed, sits at the
        // back of a desk looking over it, sits on a sofa looking out, and stands in front of a stove looking at it.
        static void StepFurniture(int[] m, double[] f, double[] pull, int[] job, double[] tmp, int[] found)
        {
            int n = job[J_THINGS], i = job[J_AT];
            while (i < n && !Judged(job[THING_AT + i * TS + T_TYPE])) i++;
            job[J_AT] = i + 1;
            if (i >= n) { Next(job, HBSchema.HEADER); return; }
            int q = THING_AT + i * TS, type = job[q + T_TYPE], id = job[q];
            double x = job[q + T_X], y = job[q + T_Y], c = HBStore.Cos(job[q + T_ROT]), s = HBStore.Sin(job[q + T_ROT]), hd = job[q + T_HALFD];
            int room = HBFlow.RoomAt(m, f, pull, x, y);
            if (room == 0) return;
            bool bed = type == HBSchema.FU_BED, desk = type == HBSchema.FU_DESK, stove = type == HBSchema.FU_STOVE;
            double at = bed ? -hd + 300 : desk ? -hd - 350 : stove ? hd + 350 : 0, look = stove ? -1 : 1, px = x + c * at, py = y + s * at;

            // the doors of this room
            bool doors = false, sees = false, line = false, wet = false; int back = -1, end = OPEN_AT + job[J_OPENINGS] * OS;
            for (int o = OPEN_AT; o < end; o += OS)
            {
                if (job[o + O_TYPE] == HBSchema.OP_WINDOW || job[o + O_LEFT] == job[o + O_RIGHT]) continue;
                int side = job[o + O_LEFT] == room ? 1 : job[o + O_RIGHT] == room ? -1 : 0;
                if (side == 0) continue;
                bool bath = Bath(job, RoomBeside(job, o, -side)) && !Bath(job, room);
                double vx = job[o] - px, vy = job[o + O_Y] - py, dist = System.Math.Sqrt(vx * vx + vy * vy) + 1, ahead = (vx * c + vy * s) * look / dist;
                if (!bath)
                {
                    doors = true;
                    bool visible = Clear(job, px, py, job[o], job[o + O_Y], 0, false, job[o + O_WALL], -1);
                    if (visible && ahead > -0.25) sees = true; // in front or to the side
                    if (visible && ahead < -0.7) back = o;
                }
                if (type == HBSchema.FU_SOFA || Gap(job, o) || !InStrip(job, o, q, side, tmp)) continue;
                if (bed && bath) { if (!wet) Add(job, found, BED_BATH_DOOR, 2, id, job[o + O_ID], tmp[0], tmp[1], tmp[2], tmp[3]); wet = true; }
                else if (!bath && !line)
                {
                    line = true;
                    // feet straight at the door is the worst of it
                    double wx = job[o] - x, wy = job[o + O_Y] - y, feet = (wx * c + wy * s) / (System.Math.Sqrt(wx * wx + wy * wy) + 1);
                    if (bed) Add(job, found, BED_IN_LINE, feet > 0.8 ? 3 : 2, id, job[o + O_ID], tmp[0], tmp[1], tmp[2], tmp[3]);
                    else if (desk) Add(job, found, DESK_IN_LINE, 1, id, job[o + O_ID], tmp[0], tmp[1], tmp[2], tmp[3]);
                    else Add(job, found, STOVE_IN_LINE, 2, id, job[o + O_ID], tmp[0], tmp[1], tmp[2], tmp[3]);
                }
            }
            int behind = Behind(job, q, desk ? 1500 : stove ? 300 : 450, tmp), wall = (int)tmp[7], window = (int)tmp[8];
            double bx = x - c * hd, by = y - s * hd;
            if (bed)
            {
                if (doors && !sees) Add(job, found, BED_NO_SIGHT, 2, id, 0, px, py, px + c * 900, py + s * 900);
                if (behind == NOTHING) Add(job, found, BED_NO_WALL, 2, id, 0, px, py, bx - c * 450, by - s * 450);
                if (behind == WINDOW) Add(job, found, BED_WINDOW, 2, id, window, px, py, bx - c * 200, by - s * 200);
                if (behind != NOTHING) BathBehind(m, f, pull, job, found, q, wall, bx, by, c, s, room);
                Corner(job, found, id, px, py);
            }
            else if (desk)
            {
                if (doors && (back >= 0 || !sees)) Add(job, found, DESK_BACK, 2, id, back >= 0 ? job[back + O_ID] : 0, px, py, back >= 0 ? job[back] : px - c * 900, back >= 0 ? job[back + O_Y] : py - s * 900);
                else if (behind != SOLID) Add(job, found, DESK_NO_WALL, 1, id, window, px, py, px - c * 900, py - s * 900);
            }
            else if (stove)
            {
                if (back >= 0) Add(job, found, STOVE_BACK, 1, id, job[back + O_ID], px, py, job[back], job[back + O_Y]);
                if (behind != SOLID) Add(job, found, STOVE_NO_WALL, 1, id, window, px, py, bx, by);
                Water(m, f, pull, job, found, q, room, c, s);
            }
            else if (back >= 0) Add(job, found, SOFA_BACK, 1, id, job[back + O_ID], px, py, job[back], job[back + O_Y]);
            else if (behind != SOLID) Add(job, found, SOFA_NO_WALL, 1, id, window, px, py, bx - c * 450, by - s * 450);
        }

        // A toilet, bath or shower on the other side of the wall at the bed's head.
        static void BathBehind(int[] m, double[] f, double[] pull, int[] job, int[] found, int bed, int wall, double bx, double by, double c, double s, int room)
        {
            int end = THING_AT + job[J_THINGS] * TS, best = -1, worst = 0;
            for (int q = THING_AT; q < end; q += TS)
            {
                int type = job[q + T_TYPE], sev = type == HBSchema.FU_TOILET ? 2 : type == HBSchema.FU_BATH || type == HBSchema.FU_SHOWER ? 1 : 0;
                if (sev <= worst) continue;
                double dx = job[q + T_X] - bx, dy = job[q + T_Y] - by, past = -(dx * c + dy * s), lat = System.Math.Abs(dy * c - dx * s);
                double k = System.Math.Abs(HBStore.Cos(job[q + T_ROT]) * c + HBStore.Sin(job[q + T_ROT]) * s), deep = k * job[q + T_HALFD] + (1 - k) * job[q + T_HALFW], wide = k * job[q + T_HALFW] + (1 - k) * job[q + T_HALFD];
                if (past < 0 || past - deep > 2 * job[wall + W_HALF] + 450 || lat > job[bed + T_HALFW] + wide) continue;
                if (HBFlow.RoomAt(m, f, pull, job[q + T_X], job[q + T_Y]) == room) continue;
                worst = sev; best = q;
            }
            if (best >= 0) Add(job, found, BED_TOILET_WALL, worst, job[bed], job[best], bx, by, job[best + T_X], job[best + T_Y]);
        }

        // A corner of the walls, or of a tall cupboard, that points at the pillow from close by.
        static void Corner(int[] job, int[] found, int id, double px, double py)
        {
            int walls = WALLS_AT + job[J_WALLS] * WS;
            for (int w = WALLS_AT; w < walls; w += WS)
                for (int k = 0; k < 2; k++)
                {
                    double ex = job[w] + k * (double)job[w + W_DX], ey = job[w + W_Y] + k * (double)job[w + W_DY], vx = px - ex, vy = py - ey, dist = System.Math.Sqrt(vx * vx + vy * vy);
                    if (dist > 2500 || dist < 200) continue;
                    // the directions in which walls leave this point: exactly two at right angles make a corner,
                    // and it sticks out towards the side where neither goes
                    double sx = 0, sy = 0, near = job[w + W_HALF] + 60; int count = 0; bool other = false;
                    for (int v = WALLS_AT; v < walls && !other; v += WS)
                    {
                        double ax = job[v] - ex, ay = job[v + W_Y] - ey, len = job[v + W_LEN], ux = job[v + W_DX] / len, uy = job[v + W_DY] / len;
                        double along = -(ax * ux + ay * uy), off = System.Math.Abs(ay * ux - ax * uy);
                        if (off > near || along < -near || along > len + near) continue;
                        if (along > near && along < len - near || v < w) { other = true; continue; } // meets the side of a wall, or was seen from the other wall
                        double way = along <= near ? 1 : -1;
                        sx += ux * way; sy += uy * way; count++;
                    }
                    double size = System.Math.Sqrt(sx * sx + sy * sy);
                    if (other || count != 2 || size < 1.3 || size > 1.6) continue;
                    if (-(vx * sx + vy * sy) < 0.94 * dist * size) continue; // aimed within 20 degrees
                    if (!Clear(job, ex + vx * 0.15, ey + vy * 0.15, px, py, 0, true, -1, -1)) continue;
                    Add(job, found, BED_CORNER, 1, id, job[w + W_ID], ex, ey, px, py);
                    return;
                }
            int end = THING_AT + job[J_THINGS] * TS;
            for (int q = THING_AT; q < end; q += TS)
            {
                if (job[q + T_TALL] == 0 || job[q + T_HALFW] + job[q + T_HALFD] < 600) continue; // a lamp or a plant has no edge to speak of
                double c = HBStore.Cos(job[q + T_ROT]), s = HBStore.Sin(job[q + T_ROT]);
                for (int k = 0; k < 4; k++)
                {
                    double a = k < 2 ? 1 : -1, b = k % 2 == 0 ? 1 : -1, ex = job[q + T_X] + c * a * job[q + T_HALFD] - s * b * job[q + T_HALFW], ey = job[q + T_Y] + s * a * job[q + T_HALFD] + c * b * job[q + T_HALFW];
                    double vx = px - ex, vy = py - ey, dist = System.Math.Sqrt(vx * vx + vy * vy), aim = (vx * (c * a - s * b) + vy * (s * a + c * b)) * 0.7071;
                    if (dist > 1500 || dist < 200 || aim < 0.96 * dist) continue;
                    if (!Clear(job, ex + vx * 0.05, ey + vy * 0.05, px, py, 0, false, -1, -1)) continue;
                    Add(job, found, BED_CORNER, 1, id, job[q], ex, ey, px, py);
                    return;
                }
            }
        }

        // Sinks and fridges beside or straight opposite a stove.
        static void Water(int[] m, double[] f, double[] pull, int[] job, int[] found, int stove, int room, double c, double s)
        {
            int end = THING_AT + job[J_THINGS] * TS;
            for (int q = THING_AT; q < end; q += TS)
            {
                bool sink = job[q + T_TYPE] == HBSchema.FU_SINK;
                if (!sink && job[q + T_TYPE] != HBSchema.FU_FRIDGE) continue;
                double dx = job[q + T_X] - job[stove + T_X], dy = job[q + T_Y] - job[stove + T_Y];
                double k = System.Math.Abs(HBStore.Cos(job[q + T_ROT]) * c + HBStore.Sin(job[q + T_ROT]) * s), deep = k * job[q + T_HALFD] + (1 - k) * job[q + T_HALFW], wide = k * job[q + T_HALFW] + (1 - k) * job[q + T_HALFD];
                double ahead = dx * c + dy * s, lat = System.Math.Abs(dy * c - dx * s), gapA = ahead - deep - job[stove + T_HALFD], gapL = lat - wide - job[stove + T_HALFW];
                bool beside = gapL >= -50 && System.Math.Abs(ahead) < deep + job[stove + T_HALFD] && gapL < (sink ? 590 : 290);
                bool facing = gapA >= 0 && gapL < -100 && gapA < (sink ? 1200 : 1000);
                if (!beside && !facing || HBFlow.RoomAt(m, f, pull, job[q + T_X], job[q + T_Y]) != room) continue;
                Add(job, found, sink ? STOVE_WATER : STOVE_FRIDGE, sink ? 2 : 1, job[stove], job[q], job[stove + T_X], job[stove + T_Y], job[q + T_X], job[q + T_Y]);
            }
        }

        // ---------- what lies under a bathroom ----------

        static void StepBelow(int[] t, int[] m, double[] f, double[] pull, int[] job, int[] found)
        {
            int below = HBGeom.LevelBelow(t, job[J_LEVEL]), end = HBStore.At(t[HBSchema.COUNT]), o = job[J_AT];
            if (below < 0) { Next(job, 0); return; }
            for (int k = 0; k < 40 && o < end; k++)
            {
                int r = o, kind = t[o + HBSchema.KIND];
                o += HBSchema.STRIDE;
                if (t[r + HBSchema.LEVEL] != t[below]) continue;
                double x = t[r + HBSchema.X0], y = t[r + HBSchema.Y0];
                if (kind == HBSchema.K_OPENING && t[r + HBSchema.O_TYPE] == HBSchema.OP_ENTRY)
                {
                    // half a metre inside the front door
                    int w = HBStore.Find(t, t[r + HBSchema.O_WALL]);
                    double len = HBStore.WallLength(t, w), ux = (t[w + HBSchema.X1] - t[w + HBSchema.X0]) / len, uy = (t[w + HBSchema.Y1] - t[w + HBSchema.Y0]) / len, at = t[r + HBSchema.O_OFFSET] + t[r + HBSchema.O_WIDTH] * 0.5;
                    x = t[w + HBSchema.X0] + ux * at - uy * 500; y = t[w + HBSchema.Y0] + uy * at + ux * 500;
                    if (!HBGeom.OnFloor(t, t[below], x, y)) { x += uy * 1000; y -= ux * 1000; }
                }
                else if (kind != HBSchema.K_FURNITURE || t[r + HBSchema.U_TYPE] != HBSchema.FU_BED && t[r + HBSchema.U_TYPE] != HBSchema.FU_STOVE) continue;
                k += 5;
                int room = HBFlow.RoomAt(m, f, pull, x, y), best = -1, things = THING_AT + job[J_THINGS] * TS;
                if (!Bath(job, room)) continue;
                for (int q = THING_AT; q < things && best < 0; q += TS)
                {
                    int type = job[q + T_TYPE];
                    if ((type == HBSchema.FU_TOILET || type == HBSchema.FU_BATH || type == HBSchema.FU_SHOWER) && HBFlow.RoomAt(m, f, pull, job[q + T_X], job[q + T_Y]) == room) best = q;
                }
                if (best >= 0) Add(job, found, BATH_ABOVE, 2, job[best], t[r], job[best + T_X], job[best + T_Y], x, y);
            }
            job[J_AT] = o;
            if (o >= end) Next(job, 0);
        }

        // ---------- the net of rooms ----------

        const double BIG = 4; // m2: smaller rooms are closets, where qi may rest

        /// Adds what the net of the whole house says about the level of job. Call once, after the last Step here and when HBTopo is done.
        /// That qi leaks, starves or goes stale is the tradition's idea; how much is too much comes from our own numbers.
        public static void Net(int[] g, double[] q, int[] job, int[] found)
        {
            int level = job[J_LEVEL], li = HBTopo.LevelIndex(g, level), edges = g[HBTopo.G_EDGES], nodes = g[HBTopo.G_NODES], stair = -1, passed = 0, cut = 0;
            if (li < 0 || q[HBTopo.Q_TOTAL] == 0) return;
            for (int e = 0; e < edges; e++)
            {
                int kind = HBTopo.Edge(g, e, HBTopo.E_KIND);
                double v = HBTopo.Flow(q, e);
                // a way out that is not in line with the front door, or it would have a finding of its own
                if (kind == HBTopo.EXIT && HBTopo.Edge(g, e, HBTopo.E_LEVEL) == level && v >= 0.2 && (HBTopo.Edge(g, e, HBTopo.E_FLAGS) & HBTopo.EF_RUN) == 0) ByEdge(g, q, job, found, LEAKS_AWAY, 2, e, HBTopo.Edge(g, e, HBTopo.E_A));
                if (kind == HBTopo.STAIR && v > 0 && HBTopo.Node(g, HBTopo.Edge(g, e, HBTopo.E_B), HBTopo.N_LEVEL) == level && (stair < 0 || v > HBTopo.Flow(q, stair))) stair = e;
            }
            bool starved = stair >= 0 && li > 0 && q[HBTopo.LEVELAREA_AT + li] > BIG && q[HBTopo.LEVELMEAN_AT + li] < 0.4 * q[HBTopo.LEVELMEAN_AT + li - 1];
            if (starved) ByEdge(g, q, job, found, UPSTAIRS_STARVED, 2, stair, HBTopo.Edge(g, stair, HBTopo.E_B));
            bool any = false;
            for (int n = 1; n <= nodes; n++)
            {
                if (HBTopo.Node(g, n, HBTopo.N_LEVEL) != level) continue;
                double area = HBTopo.Value(q, n, HBTopo.N_AREA), s = HBTopo.Value(q, n, HBTopo.N_P);
                int role = HBTopo.Node(g, n, HBTopo.N_ROLE), via = HBTopo.Node(g, n, HBTopo.N_VIA), flags = HBTopo.Node(g, n, HBTopo.N_FLAGS);
                if (role == HBTopo.CUT_OFF) { if (area >= 1 && (cut == 0 || area > HBTopo.Value(q, cut, HBTopo.N_AREA))) cut = n; continue; }
                any = true;
                if (g[HBTopo.G_MOUTHS] == 1 && (HBTopo.Node(g, n, HBTopo.N_USES) & 1) != 0 && HBTopo.Value(q, n, HBTopo.N_BEHIND) >= BIG && via >= 0) ByEdge(g, q, job, found, BEHIND_BATH, 2, via, n);
                if (area < BIG || starved) continue;
                if (role == HBTopo.STAGNANT) { if ((HBTopo.Node(g, n, HBTopo.N_USES) & 1) == 0) ByEdge(g, q, job, found, ROOM_STALE, 1, via, n); continue; } // a bathroom may lie out of the way
                // beside the straight run, which takes the qi away: one finding for the largest such room
                if (q[HBTopo.Q_RUN] < 0.3 || s >= 0.5 || (flags & HBTopo.NF_RUN) != 0 || via < 0 || HBTopo.Edge(g, via, HBTopo.E_KIND) != HBTopo.INNER) continue;
                int from = HBTopo.Edge(g, via, HBTopo.E_A) == n ? HBTopo.Edge(g, via, HBTopo.E_B) : HBTopo.Edge(g, via, HBTopo.E_A);
                if ((HBTopo.Node(g, from, HBTopo.N_FLAGS) & HBTopo.NF_RUN) != 0 && (passed == 0 || area > HBTopo.Value(q, passed, HBTopo.N_AREA))) passed = n;
            }
            if (passed > 0) ByEdge(g, q, job, found, PASSED_BY, 1, HBTopo.Node(g, passed, HBTopo.N_VIA), passed);
            // one finding for the largest room; a whole floor without a stair is another matter, and said elsewhere
            if (cut > 0 && any) { double x = HBTopo.Value(q, cut, HBTopo.N_X), y = HBTopo.Value(q, cut, HBTopo.N_Y); Add(job, found, NO_WAY_IN, 2, 0, 0, x, y, x, y); }
        }

        // A finding about the edge a room hangs on, with a line from there to the middle of the room.
        static void ByEdge(int[] g, double[] q, int[] job, int[] found, int rule, int sev, int e, int room)
        {
            bool top = HBTopo.Edge(g, e, HBTopo.E_KIND) == HBTopo.STAIR && HBTopo.Edge(g, e, HBTopo.E_B) == room;
            Add(job, found, rule, sev, HBTopo.Edge(g, e, HBTopo.E_ID), 0, HBTopo.Edge(g, e, top ? HBTopo.E_X1 : HBTopo.E_X), HBTopo.Edge(g, e, top ? HBTopo.E_Y1 : HBTopo.E_Y), HBTopo.Value(q, room, HBTopo.N_X), HBTopo.Value(q, room, HBTopo.N_Y));
        }

        // ---------- words ----------

        /// Findings where qi is said to race along a line.
        public static bool IsRun(int rule) { return rule == THROUGH_DOOR || rule == THROUGH_WINDOW || rule == STAIR_FACES || rule == THREE_DOORS; }

        /// Paints every straight run among the findings into the flow picture. Call once, after the last Step.
        public static void PaintRuns(int[] job, int[] found, int[] m, int[] cls, double[] right, double[] up, double[] speed)
        {
            for (int k = 0; k < job[J_FOUND]; k++)
                if (IsRun(found[k * FSTRIDE])) HBFlow.Rush(m, cls, right, up, speed, found[k * FSTRIDE + F_X0], found[k * FSTRIDE + F_Y0], found[k * FSTRIDE + F_X1], found[k * FSTRIDE + F_Y1]);
        }

        public static string Severity(int sev) { return sev >= 3 ? "serious" : sev == 2 ? "worth fixing" : "minor"; }

        /// Short name of a rule, at most 34 characters.
        public static string Name(int rule)
        {
            switch (rule)
            {
                case THROUGH_DOOR: return "Front door looks at the back door";
                case THROUGH_WINDOW: return "Front door looks out of a window";
                case STAIR_FACES: return "Stairs face the front door";
                case BATH_FACES: return "Bathroom faces the front door";
                case STOVE_SEEN: return "Stove in view of the front door";
                case NO_ARRIVAL: return "No room to arrive";
                case DOOR_BLOCKED: return "Something stands in a doorway";
                case THREE_DOORS: return "Three doors in a row";
                case CENTRE_TAKEN: return "Middle of the house not kept free";
                case CORNER_MISSING: return "Missing corner";
                case DOORS_FACE: return "Bedroom doors face each other";
                case BED_IN_LINE: return "Bed in line with the door";
                case BED_BATH_DOOR: return "Bed faces the bathroom door";
                case BED_NO_SIGHT: return "Cannot see the door from bed";
                case BED_NO_WALL: return "No wall behind the bed";
                case BED_WINDOW: return "Bed under a window";
                case BED_TOILET_WALL: return "Bathroom behind the bed's head";
                case BED_CORNER: return "Sharp corner points at the bed";
                case DESK_BACK: return "Back to the door at the desk";
                case DESK_IN_LINE: return "Desk in line with the door";
                case DESK_NO_WALL: return "Nothing solid behind the desk";
                case SOFA_BACK: return "Sofa has its back to the door";
                case SOFA_NO_WALL: return "Nothing solid behind the sofa";
                case STOVE_BACK: return "Back to the door at the stove";
                case STOVE_IN_LINE: return "Stove in line with the door";
                case STOVE_NO_WALL: return "No solid wall behind the stove";
                case STOVE_WATER: return "Stove and sink too close";
                case STOVE_FRIDGE: return "Stove and fridge too close";
                case BATH_ABOVE: return "Bathroom above door, stove or bed";
                case LEAKS_AWAY: return "Much qi leaves by another door";
                case PASSED_BY: return "Qi passes this room by";
                case BEHIND_BATH: return "A bathroom is the way through";
                case UPSTAIRS_STARVED: return "Little qi gets upstairs";
                case ROOM_STALE: return "Qi hardly gets this far";
                case NO_WAY_IN: return "A room with no way in";
                default: return "";
            }
        }

        /// Why the tradition minds it, in plain words.
        public static string Says(int rule)
        {
            switch (rule)
            {
                case THROUGH_DOOR: return "Qi comes in and is gone again before it reaches the rooms.";
                case THROUGH_WINDOW: return "Qi heads straight for the glass instead of the rooms. Milder than a back door.";
                case STAIR_FACES: return "Qi races up, or down and out of the door, and passes the ground floor by.";
                case BATH_FACES: return "The first thing qi meets is the room where things drain away.";
                case STOVE_SEEN: return "The stove stands for the household's wealth and should not be on show.";
                case NO_ARRIVAL: return "Qi needs an open spot inside the front door to gather before it moves on.";
                case DOOR_BLOCKED: return "Qi cannot get into the room properly, and goes stale.";
                case THREE_DOORS: return "Qi speeds up along a straight line of doors.";
                case CENTRE_TAKEN: return "The middle is the heart of the house. Drains, fire and stairs unsettle it.";
                case CORNER_MISSING: return "A full rectangle is whole; a big bite out of it leaves a part of life without a place.";
                case DOORS_FACE: return "Doors mouth to mouth are said to make people quarrel.";
                case BED_IN_LINE: return "The sleeper lies in the stream from the door. Feet towards the door is the worst.";
                case BED_BATH_DOOR: return "Damp, used-up qi flows out towards the sleeper.";
                case BED_NO_SIGHT: return "You rest better when you can see who comes in.";
                case BED_NO_WALL: return "A solid wall at the head gives support.";
                case BED_WINDOW: return "Glass gives the head no support, and rest leaks away.";
                case BED_TOILET_WALL: return "Drains run behind the sleeper's head.";
                case BED_CORNER: return "A sharp edge sends a cutting line at the sleeper.";
                case DESK_BACK: return "You cannot see who comes in, so you are never at ease.";
                case DESK_IN_LINE: return "You sit in the stream from the door.";
                case DESK_NO_WALL: return "A solid wall behind you gives support.";
                case SOFA_BACK: return "People on it cannot see who comes in.";
                case SOFA_NO_WALL: return "A solid wall behind gives support.";
                case STOVE_BACK: return "The cook cannot see who comes in.";
                case STOVE_IN_LINE: return "The stream from the door disturbs the fire.";
                case STOVE_NO_WALL: return "The fire has no backing, and its gain blows away.";
                case STOVE_WATER: return "Water and fire clash.";
                case STOVE_FRIDGE: return "The fridge counts as cold and water, and clashes with fire.";
                case BATH_ABOVE: return "Water drains down onto the entrance, the fire or the sleeper.";
                case LEAKS_AWAY: return "Qi should go round the rooms before it leaves; here a large share is out again early.";
                case PASSED_BY: return "It runs straight on to the way out, and little turns aside into this room.";
                case BEHIND_BATH: return "Drains carry qi off, and here it must cross them to reach the rooms behind.";
                case UPSTAIRS_STARVED: return "The stairs carry qi to the floor above. Little arrives, so the rooms there go stale.";
                case ROOM_STALE: return "Qi that does not move goes stale, and this room lies at the far end of a single way.";
                case NO_WAY_IN: return "Qi comes in the way people do. No door, no qi.";
                default: return "";
            }
        }

        /// What to change, at most 40 characters.
        public static string Fix(int rule)
        {
            switch (rule)
            {
                case THROUGH_DOOR: return "Put a wall or tall shelf in between.";
                case THROUGH_WINDOW: return "Put a wall or tall shelf in between.";
                case STAIR_FACES: return "Turn the stairs, or screen them off.";
                case BATH_FACES: return "Move its door, or keep it shut.";
                case STOVE_SEEN: return "Move the stove, or screen it off.";
                case NO_ARRIVAL: return "Keep a metre clear inside the door.";
                case DOOR_BLOCKED: return "Move it half a metre from the door.";
                case THREE_DOORS: return "Move one door aside by its width.";
                case CENTRE_TAKEN: return "Move it towards an outside wall.";
                case CORNER_MISSING: return "Build in the corner, or plant a tree.";
                case DOORS_FACE: return "Move one door along, or keep them shut.";
                case BED_IN_LINE: return "Slide it out of the doorway's strip.";
                case BED_BATH_DOOR: return "Move the bed, or keep that door shut.";
                case BED_NO_SIGHT: return "Turn the bed, or hang a mirror.";
                case BED_NO_WALL: return "Push its head against a wall.";
                case BED_WINDOW: return "Use another wall, or a high headboard.";
                case BED_TOILET_WALL: return "Put its head against another wall.";
                case BED_CORNER: return "Move the bed, or put a plant there.";
                case DESK_BACK: return "Turn the desk, with a wall behind you.";
                case DESK_IN_LINE: return "Slide it out of the doorway's strip.";
                case DESK_NO_WALL: return "Put your back to a wall, no window.";
                case SOFA_BACK: return "Turn it, or put a low cabinet behind.";
                case SOFA_NO_WALL: return "Push it against a wall, no window.";
                case STOVE_BACK: return "Move it, or hang a mirror by the stove.";
                case STOVE_IN_LINE: return "Slide it out of the doorway's strip.";
                case STOVE_NO_WALL: return "Put it on a wall without a window.";
                case STOVE_WATER: return "Leave 60 cm of worktop between.";
                case STOVE_FRIDGE: return "Put a cupboard between them.";
                case BATH_ABOVE: return "Swap it with another room upstairs.";
                case LEAKS_AWAY: return "Move that door further from the front.";
                case PASSED_BY: return "Break the straight line to the way out.";
                case BEHIND_BATH: return "Give the rooms behind another way in.";
                case UPSTAIRS_STARVED: return "Widen the stairs, or open the way there.";
                case ROOM_STALE: return "Add a door, or clear and widen the way.";
                case NO_WAY_IN: return "Give the room a door.";
                default: return "";
            }
        }

        /// Who holds it.
        public static string Who(int rule)
        {
            switch (rule)
            {
                case THROUGH_DOOR: return "Most schools.";
                case THROUGH_WINDOW: return "Most schools; some call it minor.";
                case STAIR_FACES: return "Many; milder when the stairs are further off.";
                case BATH_FACES: return "Common in Chinese and Western practice.";
                case STOVE_SEEN: return "Chinese house feng shui.";
                case NO_ARRIVAL: return "Common practice; the one metre is ours.";
                case DOOR_BLOCKED: return "Common practice; the half metre is ours.";
                case THREE_DOORS: return "Popular practice.";
                case CENTRE_TAKEN: return "Chinese house feng shui and Western practice.";
                case CORNER_MISSING: return "Most schools, but they disagree on how much must be missing.";
                case DOORS_FACE: return "Chinese folk practice; many ignore it.";
                case BED_IN_LINE: return "Most schools.";
                case BED_BATH_DOOR: return "Chinese and Western practice.";
                case BED_NO_SIGHT: return "The commanding position of Western practice.";
                case BED_NO_WALL: return "Most schools.";
                case BED_WINDOW: return "Popular practice.";
                case BED_TOILET_WALL: return "Popular practice; some say it is out of date.";
                case BED_CORNER: return "Popular practice (poison arrows).";
                case DESK_BACK: return "The commanding position of Western practice.";
                case DESK_IN_LINE: return "The commanding position of Western practice.";
                case DESK_NO_WALL: return "The commanding position of Western practice.";
                case SOFA_BACK: return "Popular practice.";
                case SOFA_NO_WALL: return "Popular practice.";
                case STOVE_BACK: return "Western practice.";
                case STOVE_IN_LINE: return "Popular practice.";
                case STOVE_NO_WALL: return "Popular practice.";
                case STOVE_WATER: return "Common; they disagree on the distance.";
                case STOVE_FRIDGE: return "Some; others do not count a fridge as water.";
                case BATH_ABOVE: return "Popular practice.";
                case LEAKS_AWAY: return "Close to the back door rule; the measure is ours.";
                case PASSED_BY: return "Follows from the back door rule; the measure is ours.";
                case BEHIND_BATH: return "Drains: popular practice. Applied to a way through: ours.";
                case UPSTAIRS_STARVED: return "Popular practice for the stairs; the measure is ours.";
                case ROOM_STALE: return "Stale qi: most schools. The measure is ours.";
                case NO_WAY_IN: return "Follows from the idea of a front door; the check is ours.";
                default: return "";
            }
        }
    }
}
