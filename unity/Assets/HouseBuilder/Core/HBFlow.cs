namespace HouseBuilder
{
    /// The picture of qi on one floor, drawn the way feng shui describes it: it comes in at the front door
    /// (upstairs: at the top of the stair, in a cellar: at its foot), goes through every open door, gathers in the rooms, and goes
    /// stale where furniture shuts a place off. A drawing of a tradition, not a simulation of air.
    ///
    /// Windows and back doors do not pull anything here. HBTopo works out for the whole house how much goes where
    /// and what leaves by which way, and then shades the rooms and paints the ways out into this picture; straight
    /// lines from the front door to a way out are found by HBAdvice and painted with Rush.
    ///
    /// How: the floor is cut into square cells and walls cut the links between them, so a wall thinner than
    /// a cell still blocks and an angled wall does not leak. Rooms are the pieces left with all doors shut.
    /// Then the easiest walk from the entrance to every cell is worked out, keeping clear of walls; walking
    /// over furniture costs so much that only places with no other way in are reached like that.
    ///
    /// Udon is slow, so the work is a list of phases done in small steps: call Begin after an edit, then
    /// Step with a budget each frame until it returns DONE. There is nothing to settle: the first picture
    /// is the final one.
    public static class HBFlow
    {
        public const int MAX_SIDE = 64, MAX_CELLS = 4096, CELL = 250;

        // m[]: the job and its results
        public const int NX = 0, NY = 1, OX = 2, OY = 3, SIZE = 4, LEVEL = 5, PHASE = 6, CURSOR = 7, LIVE = 8, HEAD = 9, SOURCES = 10, REACHED = 11, SEALED = 12, DEAD = 13, RUSH = 14, SUBCURSOR = 15, ROW = 16, SETTLED_YET = 17, ROOMS = 18, TAIL = 19, STAIR_CELL = 20, VISITS = 21;
        public const int META = 24;
        public const int IDLE = 0, LINKS = 1, WALLS = 2, FIND_ROOMS = 3, DOORS = 4, THINGS = 5, CLEAR = 6, SPREAD = 7, COLLECT = 8, POOL = 9, WAYS = 10, DONE = 11;

        // cell classes
        public const int C_OUT = 0, C_SEALED = 1, C_DEAD = 2, C_CALM = 3, C_LIVELY = 4, C_RUSH = 5;
        const int C_QUEUED = 9; // only while spreading
        // speed[] holds how strongly a cell shows, for smooth colours: 0.05 stale; 0.2 the far side of a room to
        // 0.9 the middle where qi gathers; from 1.1 on the way; from 3.2 rushing
        public const double DEAD_BELOW = 0.12, LIVELY_ABOVE = 1.0, RUSH_ABOVE = 3.0;

        /// Furniture at least this high stops qi and breaks a straight line; a coffee table does not.
        public const int TALL = 1200;
        const int FLAT = 100;                   // rugs: walked over
        public const double OVER = 1000000;     // cost of climbing over furniture; phi above this is a shut-off place

        // f[]: rooms, FR_ROW numbers each. Room 0 is "no room".
        public const int MAX_ROOMS = 60, FR_ROW = 7;
        public const int FR_AREA = 0, FR_OPEN = 1, FR_X = 2, FR_Y = 3, FR_CENTRE = 4, FR_BEST = 5, FR_WIDE = 6; // cells, has a bare edge, sums, best cell + 1, its score, cells of free floor around it
        public const int FMETA = 427;
        const int PACK = 8192; // pull[] holds room * PACK + parent cell + 1

        public static int[] NewMeta() { return new int[META]; }

        /// Room number of a cell, 0 for none. Valid once Step has returned DONE.
        public static int RoomOf(double[] pull, int cell) { return cell < 0 ? 0 : (int)(pull[cell] / PACK); }

        static int ParentOf(double[] pull, int cell) { return (int)(pull[cell] - (int)(pull[cell] / PACK) * (double)PACK) - 1; }

        /// Room at a position, 0 for none or for floor that is not closed in by walls.
        public static int RoomAt(int[] m, double[] f, double[] pull, double x, double y)
        {
            int r = RoomOf(pull, CellAt(m, x, y));
            return r > 0 && f[r * FR_ROW + FR_OPEN] > 0 ? 0 : r;
        }

        /// Starts over for a level after an edit.
        public static void Begin(int[] t, int level, int[] m, double[] phi)
        {
            int x0 = 0, y0 = 0, x1 = 0, y1 = 0;
            bool any = false;
            int end = HBStore.At(t[HBSchema.COUNT]);
            for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
            {
                int k = t[o + HBSchema.KIND];
                if (k != HBSchema.K_FLOOR || t[o + HBSchema.LEVEL] != level) continue;
                int left = System.Math.Min(t[o + HBSchema.X0], t[o + HBSchema.X0] + t[o + HBSchema.FL_SKEW0]), rightmost = System.Math.Max(t[o + HBSchema.X1], t[o + HBSchema.X1] + t[o + HBSchema.FL_SKEW1]);
                if (!any || left < x0) x0 = left;
                if (!any || t[o + HBSchema.Y0] < y0) y0 = t[o + HBSchema.Y0];
                if (!any || rightmost > x1) x1 = rightmost;
                if (!any || t[o + HBSchema.Y1] > y1) y1 = t[o + HBSchema.Y1];
                any = true;
            }
            int span = System.Math.Max(x1 - x0, y1 - y0);
            int size = System.Math.Max(CELL, (span + 3 * CELL) / (MAX_SIDE - 3) + 1);
            // 7 mm off the floor corner, so walls on the usual grids never run through cell centres
            int ox = x0 - size - 7, oy = y0 - size - 7;
            int nx = any ? (x1 - ox) / size + 2 : 0, ny = any ? (y1 - oy) / size + 2 : 0;
            m[NX] = nx; m[NY] = ny; m[OX] = ox; m[OY] = oy; m[SIZE] = size; m[LEVEL] = level;
            Next(m, any ? LINKS : DONE);
            m[LIVE] = 0; m[HEAD] = 0; m[TAIL] = 0; m[SOURCES] = 0; m[REACHED] = 0; m[SEALED] = 0; m[DEAD] = 0; m[RUSH] = 0; m[ROOMS] = 0; m[STAIR_CELL] = -1; m[VISITS] = 0;
            m[SETTLED_YET] = any ? 0 : 1;
        }

        public static double CentreX(int[] m, int i) { return m[OX] + (i % m[NX] + 0.5) * m[SIZE]; }
        public static double CentreY(int[] m, int i) { return m[OY] + (i / m[NX] + 0.5) * m[SIZE]; }

        /// Cell index at a position, or -1.
        public static int CellAt(int[] m, double x, double y)
        {
            if (m[NX] == 0) return -1;
            int ix = (int)System.Math.Floor((x - m[OX]) / m[SIZE]), iy = (int)System.Math.Floor((y - m[OY]) / m[SIZE]);
            if (ix < 0 || iy < 0 || ix >= m[NX] || iy >= m[NY]) return -1;
            return iy * m[NX] + ix;
        }

        /// Does up to about budget cells' worth of work. Arrays are MAX_CELLS long: cell class; link to the
        /// cell on the right and to the cell above (0 shut, 0.5 through a door, 1 open); fix 1 at an entrance,
        /// -1 under low and -2 under tall furniture; pull room and parent; phi length of the easiest walk from
        /// the entrance in mm, -1 where there is none; speed liveliness; list the reached cells, entrances first.
        public static int Step(int[] t, int[] m, double[] f, int[] cls, double[] right, double[] up, double[] fix, double[] pull, double[] phi, double[] speed, int[] list, int budget)
        {
            while (budget > 0 && m[PHASE] != DONE && m[PHASE] != IDLE)
            {
                int ph = m[PHASE];
                if (ph == LINKS) budget -= StepLinks(t, m, f, cls, right, up, fix, pull, phi, speed, budget);
                else if (ph == WALLS) budget -= StepWalls(t, m, right, up);
                else if (ph == FIND_ROOMS) budget -= StepRooms(m, f, cls, right, up, pull, list, budget);
                else if (ph == DOORS) budget -= StepDoors(t, m, f, right, up, fix, pull);
                else if (ph == THINGS) budget -= StepThings(t, m, cls, fix);
                else if (ph == CLEAR) budget -= StepClear(m, f, cls, right, up, fix, pull, phi, speed, list, budget);
                else if (ph == SPREAD) budget -= StepSpread(m, cls, right, up, fix, pull, phi, speed, list, budget);
                else if (ph == COLLECT) budget -= StepCollect(m, f, cls, fix, pull, phi, speed, list, budget);
                else if (ph == POOL) budget -= StepPool(m, f, cls, pull, phi, speed, list, budget);
                else budget -= StepWays(m, f, cls, right, up, pull, phi, speed);
            }
            return m[PHASE];
        }

        static void Next(int[] m, int phase) { m[PHASE] = phase; m[CURSOR] = 0; m[SUBCURSOR] = 0; m[ROW] = 0; }

        // Which cells are floor: their centre is on a slab and not in a void.
        static int StepLinks(int[] t, int[] m, double[] f, int[] cls, double[] right, double[] up, double[] fix, double[] pull, double[] phi, double[] speed, int budget)
        {
            int n = m[NX] * m[NY];
            if (m[SUBCURSOR] == 0)
            {
                if (m[CURSOR] == 0) for (int i = 0; i < FMETA; i++) f[i] = 0;
                int stop0 = System.Math.Min(n, m[CURSOR] + budget);
                for (int i = m[CURSOR]; i < stop0; i++) { cls[i] = 0; right[i] = 1; up[i] = 1; fix[i] = 0; pull[i] = 0; phi[i] = -1; speed[i] = 0; }
                int used = stop0 - m[CURSOR];
                m[CURSOR] = stop0;
                if (stop0 >= n) { m[CURSOR] = HBSchema.HEADER; m[SUBCURSOR] = 1; }
                return used + 1;
            }
            // solids first (pass 1), then voids (pass 2), one floor record per call
            int end = HBStore.At(t[HBSchema.COUNT]);
            int pass = m[SUBCURSOR], o = m[CURSOR];
            int want = pass == 1 ? HBSchema.FLOOR_SOLID : HBSchema.FLOOR_VOID;
            while (o < end && !(t[o + HBSchema.KIND] == HBSchema.K_FLOOR && t[o + HBSchema.LEVEL] == m[LEVEL] && t[o + HBSchema.FL_TYPE] == want)) o += HBSchema.STRIDE;
            if (o >= end)
            {
                if (pass == 1) { m[SUBCURSOR] = 2; m[CURSOR] = HBSchema.HEADER; return 10; }
                Next(m, WALLS); m[CURSOR] = HBSchema.HEADER;
                return 10;
            }
            int nx = m[NX], size = m[SIZE], cells = 0;
            int ay = Clamp((t[o + HBSchema.Y0] - m[OY]) / size, 0, m[NY] - 1), by = Clamp((t[o + HBSchema.Y1] - m[OY]) / size, 0, m[NY] - 1);
            // as many rows as the budget allows, the rest next time
            int row = System.Math.Max(ay, m[ROW]);
            for (; row <= by && cells < budget; row++)
            {
                int y = row;
                double cy = m[OY] + (y + 0.5) * size;
                if (cy < t[o + HBSchema.Y0] || cy > t[o + HBSchema.Y1]) continue;
                double left = HBGeom.FloorEdge(t, o, 0, cy), rightmost = HBGeom.FloorEdge(t, o, 1, cy);
                int ax = Clamp((int)((left - m[OX]) / size), 0, nx - 1), bx = Clamp((int)((rightmost - m[OX]) / size), 0, nx - 1);
                for (int x = ax; x <= bx; x++)
                {
                    double cx = m[OX] + (x + 0.5) * size;
                    if (cx < left || cx > rightmost) continue;
                    int i = y * nx + x;
                    cells++;
                    if (pass == 2) { cls[i] = C_OUT; right[i] = 0; up[i] = 0; right[i - 1] = 0; up[i - nx] = 0; continue; } // a railing, not a bare edge
                    cls[i] = C_SEALED; // inside, until something reaches it
                }
            }
            if (row <= by) { m[ROW] = row; m[CURSOR] = o; return cells + 5; }
            m[ROW] = 0;
            m[CURSOR] = o + HBSchema.STRIDE;
            return cells + 5;
        }

        static int Clamp(int v, int lo, int hi) { return v < lo ? lo : v > hi ? hi : v; }

        // One wall per call: close the links it crosses. Doors open later, once the rooms are known.
        static int StepWalls(int[] t, int[] m, double[] right, double[] up)
        {
            int end = HBStore.At(t[HBSchema.COUNT]);
            int o = m[CURSOR];
            while (o < end && !(t[o + HBSchema.KIND] == HBSchema.K_WALL && t[o + HBSchema.LEVEL] == m[LEVEL])) o += HBSchema.STRIDE;
            if (o >= end) { Next(m, FIND_ROOMS); return 10; }
            m[CURSOR] = o + HBSchema.STRIDE;
            double len = HBStore.WallLength(t, o);
            double x = t[o + HBSchema.X0], y = t[o + HBSchema.Y0];
            double ux = (t[o + HBSchema.X1] - x) / len, uy = (t[o + HBSchema.Y1] - y) / len;
            double e = t[o + HBSchema.W_THICK] * 0.5 + 5; // reach the face of a wall it butts against
            return Cut(m, right, up, x - ux * e, y - uy * e, x + ux * (len + e), y + uy * (len + e), 0) + 20;
        }

        // Sets every link crossed by a line to g and returns how many there were.
        static int Cut(int[] m, double[] right, double[] up, double ax, double ay, double bx, double by, double g)
        {
            int nx = m[NX], ny = m[NY], size = m[SIZE], hits = 0;
            double ox = m[OX] + size * 0.5, oy = m[OY] + size * 0.5; // centre of cell 0
            // A line exactly through a cell centre would count as passing it on both sides and let the flow
            // slip through a diagonal wall. Plans are in whole mm, so a hair to the side settles it.
            ax += 0.013; bx += 0.013;
            double dx = bx - ax, dy = by - ay;
            double lox = System.Math.Min(ax, bx), hix = System.Math.Max(ax, bx), loy = System.Math.Min(ay, by), hiy = System.Math.Max(ay, by);
            int r0 = Clamp((int)System.Math.Ceiling((loy - oy) / size), 0, ny), r1 = Clamp((int)System.Math.Floor((hiy - oy) / size), -1, ny - 1);
            if (dy != 0)
                for (int r = r0; r <= r1; r++)
                {
                    int c = (int)System.Math.Floor((ax + (oy + r * size - ay) / dy * dx - ox) / size);
                    if (c < 0 || c >= nx - 1) continue;
                    hits++;
                    right[r * nx + c] = g;
                }
            int c0 = Clamp((int)System.Math.Ceiling((lox - ox) / size), 0, nx), c1 = Clamp((int)System.Math.Floor((hix - ox) / size), -1, nx - 1);
            if (dx != 0)
                for (int c = c0; c <= c1; c++)
                {
                    int r = (int)System.Math.Floor((ay + (ox + c * size - ax) / dx * dy - oy) / size);
                    if (r < 0 || r >= ny - 1) continue;
                    hits++;
                    up[r * nx + c] = g;
                }
            return hits;
        }

        // Numbers the pieces of floor that hang together with every door shut. A piece with a bare edge, floor
        // that just stops with no wall, is not a closed room: a porch, or a house still being built.
        static int StepRooms(int[] m, double[] f, int[] cls, double[] right, double[] up, double[] pull, int[] list, int budget)
        {
            int nx = m[NX], n = nx * m[NY], head = m[HEAD], tail = m[TAIL], room = m[ROOMS], used = 0;
            while (used < budget)
            {
                if (head == tail)
                {
                    int i0 = m[CURSOR], stop = System.Math.Min(n, i0 + budget - used), from = i0;
                    while (i0 < stop && (cls[i0] == C_OUT || pull[i0] > 0)) i0++;
                    m[CURSOR] = i0;
                    used += i0 - from + 1;
                    if (i0 >= n) { m[HEAD] = 0; m[TAIL] = 0; m[ROOMS] = room; Next(m, DOORS); m[CURSOR] = HBSchema.HEADER; return used; }
                    if (i0 >= stop) break;
                    if (room < MAX_ROOMS) room++;
                    head = 0; tail = 1; list[0] = i0; pull[i0] = room * (double)PACK;
                }
                int i = list[head], q = room * FR_ROW;
                head++; used += 2;
                double tag = room * (double)PACK;
                f[q] = f[q] + 1; f[q + FR_X] = f[q + FR_X] + i % nx; f[q + FR_Y] = f[q + FR_Y] + i / nx;
                if (right[i] > 0) { if (cls[i + 1] == C_OUT) { f[q + FR_OPEN] = 1; right[i] = 0; } else if (pull[i + 1] == 0) { pull[i + 1] = tag; list[tail] = i + 1; tail++; } }
                if (up[i] > 0) { if (cls[i + nx] == C_OUT) { f[q + FR_OPEN] = 1; up[i] = 0; } else if (pull[i + nx] == 0) { pull[i + nx] = tag; list[tail] = i + nx; tail++; } }
                if (right[i - 1] > 0) { if (cls[i - 1] == C_OUT) { f[q + FR_OPEN] = 1; right[i - 1] = 0; } else if (pull[i - 1] == 0) { pull[i - 1] = tag; list[tail] = i - 1; tail++; } }
                if (up[i - nx] > 0) { if (cls[i - nx] == C_OUT) { f[q + FR_OPEN] = 1; up[i - nx] = 0; } else if (pull[i - nx] == 0) { pull[i - nx] = tag; list[tail] = i - nx; tail++; } }
            }
            m[HEAD] = head; m[TAIL] = tail; m[ROOMS] = room;
            return used;
        }

        // One opening per call. A door between two rooms opens. A front door with a room on one side is an
        // entrance. Everything else that leads outside stays shut.
        static int StepDoors(int[] t, int[] m, double[] f, double[] right, double[] up, double[] fix, double[] pull)
        {
            int end = HBStore.At(t[HBSchema.COUNT]);
            int o = m[CURSOR];
            while (o < end && !(t[o + HBSchema.KIND] == HBSchema.K_OPENING && t[o + HBSchema.LEVEL] == m[LEVEL] && t[o + HBSchema.O_TYPE] != HBSchema.OP_WINDOW)) o += HBSchema.STRIDE;
            if (o >= end) { Next(m, THINGS); m[CURSOR] = HBSchema.HEADER; return 10; }
            m[CURSOR] = o + HBSchema.STRIDE;
            int w = HBStore.Find(t, t[o + HBSchema.O_WALL]);
            double len = HBStore.WallLength(t, w), x = t[w + HBSchema.X0], y = t[w + HBSchema.Y0];
            double ux = (t[w + HBSchema.X1] - x) / len, uy = (t[w + HBSchema.Y1] - y) / len;
            double a = t[o + HBSchema.O_OFFSET], b = a + t[o + HBSchema.O_WIDTH], mid = (a + b) * 0.5, off = t[w + HBSchema.W_THICK] * 0.5 + m[SIZE];
            double mx = x + ux * mid, my = y + uy * mid;
            int cl = CellAt(m, mx - uy * off, my + ux * off), cr = CellAt(m, mx + uy * off, my - ux * off);
            int rl = RoomOf(pull, cl), rr = RoomOf(pull, cr);
            bool entry = t[o + HBSchema.O_TYPE] == HBSchema.OP_ENTRY;
            bool inL = rl > 0 && f[rl * FR_ROW + FR_OPEN] == 0, inR = rr > 0 && f[rr * FR_ROW + FR_OPEN] == 0;
            if (entry && inL != inR) { fix[inL ? cl : cr] = 1; m[SOURCES] = m[SOURCES] + 1; return 30; }
            if (entry && rl > 0 != rr > 0) { fix[rl > 0 ? cl : cr] = 1; m[SOURCES] = m[SOURCES] + 1; return 30; } // walls not finished yet
            if (inL && inR || rl > 0 && rr > 0 && !inL && !inR) return Cut(m, right, up, x + ux * a, y + uy * a, x + ux * b, y + uy * b, 0.5) + 30;
            return 30;
        }

        // Marks the cells under furniture and the cell where a stair begins or arrives.
        static int StepThings(int[] t, int[] m, int[] cls, double[] fix)
        {
            int end = HBStore.At(t[HBSchema.COUNT]);
            int o = m[CURSOR], nx = m[NX], size = m[SIZE];
            while (o < end && t[o + HBSchema.KIND] != HBSchema.K_FURNITURE && t[o + HBSchema.KIND] != HBSchema.K_STAIR) o += HBSchema.STRIDE;
            if (o >= end)
            {
                // a cellar: no front door and no stair up to it, so qi comes down the stair that begins here
                if (m[SOURCES] == 0 && m[STAIR_CELL] >= 0 && cls[m[STAIR_CELL]] != C_OUT) { fix[m[STAIR_CELL]] = 1; m[SOURCES] = 1; }
                Next(m, CLEAR); return 10;
            }
            m[CURSOR] = o + HBSchema.STRIDE;
            bool here = t[o + HBSchema.LEVEL] == m[LEVEL];
            double x = t[o + HBSchema.X0], y = t[o + HBSchema.Y0], halfW, halfD, mark = -1, c, s;
            if (t[o + HBSchema.KIND] == HBSchema.K_STAIR)
            {
                c = HBStore.Cos(t[o + HBSchema.S_DIR]); s = HBStore.Sin(t[o + HBSchema.S_DIR]);
                double run = t[o + HBSchema.S_RUN];
                if (!here)
                {
                    int above = HBGeom.LevelAbove(t, t[o + HBSchema.LEVEL]);
                    if (above < 0 || t[above] != m[LEVEL]) return 10;
                    // the first floor past the last step; up to a metre on, in case the hole is a little too long
                    for (int k = 1; k <= 4; k++)
                    {
                        int top = CellAt(m, x + c * (run + size * k), y + s * (run + size * k));
                        if (top < 0 || cls[top] == C_OUT) continue;
                        fix[top] = 1; m[SOURCES] = m[SOURCES] + 1;
                        break;
                    }
                    return 20;
                }
                m[STAIR_CELL] = CellAt(m, x - c * size, y - s * size);
                halfW = t[o + HBSchema.S_WIDTH] * 0.5; halfD = run * 0.5;
                x += c * halfD; y += s * halfD;
            }
            else
            {
                if (!here || t[o + HBSchema.U_H] < FLAT || HBProps.MountAt(t, o) > 0) return 5; // what hangs is walked under
                c = HBStore.Cos(t[o + HBSchema.U_ROT]); s = HBStore.Sin(t[o + HBSchema.U_ROT]);
                halfW = t[o + HBSchema.U_W] * 0.5; halfD = t[o + HBSchema.U_D] * 0.5;
                if (t[o + HBSchema.U_H] >= TALL) mark = -2;
            }
            double reach = halfW + halfD;
            int ax = Clamp((int)System.Math.Floor((x - reach - m[OX]) / size), 0, nx - 1), bx = Clamp((int)System.Math.Floor((x + reach - m[OX]) / size), 0, nx - 1);
            int ay = Clamp((int)System.Math.Floor((y - reach - m[OY]) / size), 0, m[NY] - 1), by = Clamp((int)System.Math.Floor((y + reach - m[OY]) / size), 0, m[NY] - 1);
            for (int iy = ay; iy <= by; iy++)
                for (int ix = ax; ix <= bx; ix++)
                {
                    double px = m[OX] + (ix + 0.5) * size - x, py = m[OY] + (iy + 0.5) * size - y;
                    double a = px * c + py * s, b = py * c - px * s;
                    if (a < -halfD || a > halfD || b < -halfW || b > halfW) continue;
                    int i = iy * nx + ix;
                    if (cls[i] != C_OUT && fix[i] <= 0 && mark < fix[i]) fix[i] = mark;
                }
            return (bx - ax + 1) * (by - ay + 1) + 10;
        }

        // How far each cell is from the nearest wall or furniture, in cells, by one pass up and one down; and
        // on the way down the middle of the open floor of every room.
        static int StepClear(int[] m, double[] f, int[] cls, double[] right, double[] up, double[] fix, double[] pull, double[] phi, double[] speed, int[] list, int budget)
        {
            int nx = m[NX], n = nx * m[NY], c = m[CURSOR], stop = System.Math.Min(n, c + budget), used = stop - c;
            if (m[SUBCURSOR] == 0)
            {
                for (; c < stop; c++)
                {
                    if (cls[c] == C_OUT || fix[c] < 0) continue;
                    double l = right[c - 1] > 0 ? speed[c - 1] : 0, d = up[c - nx] > 0 ? speed[c - nx] : 0;
                    speed[c] = System.Math.Min(l, d) + 1;
                }
                m[CURSOR] = c;
                if (c >= n) { m[CURSOR] = 0; m[SUBCURSOR] = 1; }
                return used + 1;
            }
            for (; c < stop; c++)
            {
                int i = n - 1 - c;
                if (cls[i] == C_OUT || fix[i] < 0) continue;
                double r = right[i] > 0 ? speed[i + 1] : 0, u = up[i] > 0 ? speed[i + nx] : 0;
                double v = System.Math.Min(speed[i], System.Math.Min(r, u) + 1);
                speed[i] = v;
                int q = RoomOf(pull, i) * FR_ROW;
                double area = f[q], dx = i % nx - f[q + FR_X] / area, dy = i / nx - f[q + FR_Y] / area;
                double score = 100 + v - 0.3 * System.Math.Sqrt(dx * dx + dy * dy);
                if (score > f[q + FR_BEST]) { f[q + FR_BEST] = score; f[q + FR_CENTRE] = i + 1; f[q + FR_WIDE] = v; }
                if (fix[i] > 0) { phi[i] = 0; cls[i] = C_QUEUED; list[m[TAIL]] = i; m[TAIL] = m[TAIL] + 1; }
            }
            m[CURSOR] = c;
            if (c >= n) Next(m, SPREAD);
            return used * 2 + 1;
        }

        // The easiest walk from an entrance to every cell. Cells whose walk got shorter wait in list[], used
        // as a ring; each is in it at most once.
        static int StepSpread(int[] m, int[] cls, double[] right, double[] up, double[] fix, double[] pull, double[] phi, double[] speed, int[] list, int budget)
        {
            int nx = m[NX], head = m[HEAD], tail = m[TAIL], size = m[SIZE], used = 0;
            while (head != tail && used < budget)
            {
                int i = list[head];
                head++; if (head == MAX_CELLS) head = 0;
                used += 4;
                m[VISITS] = m[VISITS] + 1;
                cls[i] = C_SEALED;
                double p = phi[i], low = fix[i];
                double r = right[i], u = up[i], l = right[i - 1], d = up[i - nx];
                for (int k = 0; k < 8; k++)
                {
                    int j; double far = size;
                    if (k == 0) { if (r == 0) continue; j = i + 1; }
                    else if (k == 1) { if (u == 0) continue; j = i + nx; }
                    else if (k == 2) { if (l == 0) continue; j = i - 1; }
                    else if (k == 3) { if (d == 0) continue; j = i - nx; }
                    else
                    {
                        // corner to corner only where both ways round are open
                        far = size * 1.4142;
                        if (k == 4) { if (r == 0 || u == 0 || up[i + 1] == 0 || right[i + nx] == 0) continue; j = i + nx + 1; }
                        else if (k == 5) { if (l == 0 || u == 0 || up[i - 1] == 0 || right[i + nx - 1] == 0) continue; j = i + nx - 1; }
                        else if (k == 6) { if (l == 0 || d == 0 || up[i - nx - 1] == 0 || right[i - nx - 1] == 0) continue; j = i - nx - 1; }
                        else { if (r == 0 || d == 0 || up[i - nx + 1] == 0 || right[i - nx] == 0) continue; j = i - nx + 1; }
                    }
                    double under = fix[j], wide = speed[j];
                    if (under < -1) continue; // tall furniture
                    double v = p + far * (wide < 1.5 ? 1.8 : wide < 2.5 ? 1.2 : 1);
                    if (under < 0 && low >= 0) v += OVER;
                    double old = phi[j];
                    if (old >= 0 && v >= old - 0.5) continue;
                    phi[j] = v;
                    pull[j] = (int)(pull[j] / PACK) * (double)PACK + i + 1;
                    if (cls[j] == C_QUEUED) continue;
                    cls[j] = C_QUEUED;
                    list[tail] = j;
                    tail++; if (tail == MAX_CELLS) tail = 0;
                }
            }
            m[HEAD] = head; m[TAIL] = tail;
            if (head == tail) Next(m, COLLECT);
            return used + 1;
        }

        // Classes, and list[] becomes the reached cells with the entrances first.
        static int StepCollect(int[] m, double[] f, int[] cls, double[] fix, double[] pull, double[] phi, double[] speed, int[] list, int budget)
        {
            int n = m[NX] * m[NY], c = m[CURSOR], stop = System.Math.Min(n, c + budget), used = stop - c, live = m[LIVE];
            bool first = m[SUBCURSOR] == 0;
            for (; c < stop; c++)
            {
                if (cls[c] == C_OUT) continue;
                if (first) { if (fix[c] > 0) { list[live] = c; live++; } continue; }
                double p = phi[c];
                if (p < 0)
                {
                    speed[c] = 0;
                    if (fix[c] < -1 || f[RoomOf(pull, c) * FR_ROW + FR_OPEN] > 0) cls[c] = C_OUT; // a wardrobe, a porch
                    else m[SEALED] = m[SEALED] + 1;
                    continue;
                }
                if (fix[c] <= 0) { list[live] = c; live++; }
                if (p >= OVER && fix[c] == 0) { cls[c] = C_DEAD; speed[c] = 0.05; m[DEAD] = m[DEAD] + 1; }
                else { cls[c] = C_CALM; speed[c] = 0.5; }
            }
            m[LIVE] = live; m[CURSOR] = c;
            if (c >= n)
            {
                m[CURSOR] = 0;
                if (first) m[SUBCURSOR] = 1;
                else { m[REACHED] = live; Next(m, POOL); }
            }
            return used + 1;
        }

        // Qi gathers in the middle of the open floor of a room and thins out towards its edges.
        static int StepPool(int[] m, double[] f, int[] cls, double[] pull, double[] phi, double[] speed, int[] list, int budget)
        {
            int nx = m[NX], c = m[CURSOR], live = m[LIVE], stop = System.Math.Min(live, c + budget), used = stop - c;
            for (; c < stop; c++)
            {
                int i = list[c], q = RoomOf(pull, i) * FR_ROW, mid = (int)f[q + FR_CENTRE] - 1;
                if (cls[i] != C_CALM || mid < 0 || phi[mid] >= OVER) continue;
                double dx = i % nx - mid % nx, dy = i / nx - mid / nx;
                speed[i] = System.Math.Max(0.2, 0.9 - 1.1 * System.Math.Sqrt((dx * dx + dy * dy) / f[q]));
            }
            m[CURSOR] = c;
            if (c >= live) { Next(m, WAYS); m[CURSOR] = 1; }
            return used * 2 + 1;
        }

        /// True when a room is worth a way of its own: big enough, and qi walks in.
        public static bool Fed(int[] m, double[] f, double[] phi, int room)
        {
            int q = room * FR_ROW, c = (int)f[q + FR_CENTRE] - 1;
            return c >= 0 && f[q] * m[SIZE] * m[SIZE] >= 1000000 && phi[c] >= 0 && phi[c] < OVER;
        }

        // The ways: from the middle of each room back to the entrance, one room per call; last the stair.
        static int StepWays(int[] m, double[] f, int[] cls, double[] right, double[] up, double[] pull, double[] phi, double[] speed)
        {
            int room = m[CURSOR], c = -1, used = 5;
            m[CURSOR] = room + 1;
            if (room > m[ROOMS] + 1) { m[PHASE] = DONE; m[SETTLED_YET] = 1; return 1; }
            if (room > m[ROOMS]) c = StairFoot(m, phi);
            else if (Fed(m, f, phi, room)) c = (int)f[room * FR_ROW + FR_CENTRE] - 1;
            return used + PaintWay(m, cls, right, up, pull, phi, speed, c);
        }

        /// Paints the way from the entrance to a cell. Returns the work done.
        public static int PaintWay(int[] m, int[] cls, double[] right, double[] up, double[] pull, double[] phi, double[] speed, int cell)
        {
            int nx = m[NX], c = cell >= 0 && phi[cell] >= 0 && phi[cell] < OVER ? cell : -1, used = 0;
            while (c >= 0)
            {
                used += 4;
                Paint(cls, speed, c, C_LIVELY, 1.4);
                if (right[c] == 1) Paint(cls, speed, c + 1, C_LIVELY, 1.1);
                if (up[c] == 1) Paint(cls, speed, c + nx, C_LIVELY, 1.1);
                if (right[c - 1] == 1) Paint(cls, speed, c - 1, C_LIVELY, 1.1);
                if (up[c - nx] == 1) Paint(cls, speed, c - nx, C_LIVELY, 1.1);
                c = ParentOf(pull, c);
            }
            return used;
        }

        static int StairFoot(int[] m, double[] phi) { int c = m[STAIR_CELL]; return c >= 0 && phi[c] >= 0 && phi[c] < OVER ? c : -1; }

        static void Paint(int[] cls, double[] speed, int i, int k, double v)
        {
            if (cls[i] < C_CALM) return;
            if (cls[i] < k) cls[i] = k;
            if (speed[i] < v) speed[i] = v;
        }

        /// Paints a straight run found by HBAdvice in the rushing colour, about as wide as a door.
        public static void Rush(int[] m, int[] cls, double[] right, double[] up, double[] speed, double x0, double y0, double x1, double y1)
        {
            double dx = x1 - x0, dy = y1 - y0, len = System.Math.Sqrt(dx * dx + dy * dy), step = m[SIZE] * 0.5;
            int nx = m[NX], last = -1;
            for (double at = step; at < len; at += step)
            {
                int c = CellAt(m, x0 + dx * at / len, y0 + dy * at / len);
                if (c < 0 || c == last || cls[c] < C_CALM) continue;
                last = c;
                if (cls[c] < C_RUSH) m[RUSH] = m[RUSH] + 1;
                Paint(cls, speed, c, C_RUSH, 5);
                if (right[c] == 1) Paint(cls, speed, c + 1, C_RUSH, 3.2);
                if (up[c] == 1) Paint(cls, speed, c + nx, C_RUSH, 3.2);
                if (right[c - 1] == 1) Paint(cls, speed, c - 1, C_RUSH, 3.2);
                if (up[c - nx] == 1) Paint(cls, speed, c - nx, C_RUSH, 3.2);
            }
        }

        /// The way qi takes from the entrance into a room (1..ROOMS), ending in a slow turn round its middle;
        /// room 0 is the way to the foot of the stair. Writes x, y pairs in mm, returns the number of points.
        public static int Route(int[] m, double[] f, double[] pull, double[] phi, int room, int[] path)
        {
            int max = path.Length / 2, n = 0, turn = room == 0 ? 0 : 30;
            int c = room == 0 ? StairFoot(m, phi) : Fed(m, f, phi, room) ? (int)f[room * FR_ROW + FR_CENTRE] - 1 : -1;
            if (c < 0) return 0;
            for (int i = c; i >= 0; i = ParentOf(pull, i)) n++;
            if (n + turn > max) return 0;
            int at = n;
            for (int i = c; i >= 0; i = ParentOf(pull, i)) { at--; path[at * 2] = HBGrid.Round(CentreX(m, i)); path[at * 2 + 1] = HBGrid.Round(CentreY(m, i)); }
            Smooth(path, n);
            if (turn == 0) return n;
            double r = System.Math.Min(900, (f[room * FR_ROW + FR_WIDE] - 0.8) * m[SIZE]), cx = CentreX(m, c), cy = CentreY(m, c);
            // drop the last bit inside the circle, then go round from where the way comes in
            while (n > 1 && (path[n * 2 - 2] - cx) * (path[n * 2 - 2] - cx) + (path[n * 2 - 1] - cy) * (path[n * 2 - 1] - cy) < r * r) n--;
            double best = -9, inX = n > 1 ? path[n * 2 - 2] - path[n * 2 - 4] : 0, inY = n > 1 ? path[n * 2 - 1] - path[n * 2 - 3] : 0; int angle = 0;
            for (int a = 0; a < 360; a += 15)
            {
                double dot = (path[n * 2 - 2] - cx) * HBStore.Cos(a) + (path[n * 2 - 1] - cy) * HBStore.Sin(a);
                if (a == 0 || dot > best) { best = dot; angle = a; }
            }
            int step = (path[n * 2 - 2] - cx) * inY - (path[n * 2 - 1] - cy) * inX >= 0 ? 15 : -15; // keep turning the way it came
            for (int k = 1; k <= turn; k++)
            {
                double q = r * (1 - k * 0.02);
                path[n * 2] = HBGrid.Round(cx + q * HBStore.Cos(angle + k * step)); path[n * 2 + 1] = HBGrid.Round(cy + q * HBStore.Sin(angle + k * step));
                n++;
            }
            Smooth(path, n);
            return n;
        }

        /// The way from the entrance to a cell and on to a last point, such as a metre outside a back door. Like Route.
        public static int WayTo(int[] m, double[] pull, double[] phi, int cell, double x, double y, int[] path)
        {
            if (cell < 0 || phi[cell] < 0 || phi[cell] >= OVER) return 0;
            int n = 1;
            for (int i = cell; i >= 0; i = ParentOf(pull, i)) n++;
            if (n > path.Length / 2) return 0;
            int at = n - 1;
            path[at * 2] = HBGrid.Round(x); path[at * 2 + 1] = HBGrid.Round(y);
            for (int i = cell; i >= 0; i = ParentOf(pull, i)) { at--; path[at * 2] = HBGrid.Round(CentreX(m, i)); path[at * 2 + 1] = HBGrid.Round(CentreY(m, i)); }
            Smooth(path, n);
            return n;
        }

        // Rounds off the corners the grid leaves. The ends stay.
        static void Smooth(int[] path, int n)
        {
            for (int pass = 0; pass < 4; pass++)
            {
                double px = path[0], py = path[1];
                for (int i = 1; i < n - 1; i++)
                {
                    double x = path[i * 2], y = path[i * 2 + 1];
                    path[i * 2] = HBGrid.Round((px + 2 * x + path[i * 2 + 2]) * 0.25); path[i * 2 + 1] = HBGrid.Round((py + 2 * y + path[i * 2 + 3]) * 0.25);
                    px = x; py = y;
                }
            }
        }
    }
}
