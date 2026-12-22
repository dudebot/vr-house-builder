namespace HouseBuilder
{
    /// The feng shui flow. A teaching aid, not airflow engineering.
    ///
    /// The plan is cut into square cells. Something enters at the front door and leaves at windows, back
    /// doors and stairs. Between cells it moves from high to low "pressure" phi, and phi settles so that
    /// what enters a cell also leaves it. Walls cut the links between cells, so a wall thinner than a
    /// cell still blocks and an angled wall does not leak.
    ///
    /// Udon is slow, so the work is a list of phases done in small steps: call Begin after an edit, then
    /// Step with a budget each frame until it returns DONE. phi survives between edits, which is what
    /// makes it settle quickly while a wall is being moved.
    public static class HBFlow
    {
        public const int MAX_SIDE = 64, MAX_CELLS = 4096, CELL = 250;

        // m[]: the job and its results
        public const int NX = 0, NY = 1, OX = 2, OY = 3, SIZE = 4, LEVEL = 5, PHASE = 6, CURSOR = 7, LIVE = 8, SWEEPS = 9, HEAD = 10, SOURCES = 11, SINKS = 12, REACHED = 13, SEALED = 14, DEAD = 15, RUSH = 16, SUBCURSOR = 17, SINK_TAIL = 18, LIMIT = 19, SETTLED_YET = 20, ROW = 21;
        public const int META = 24;
        public const int IDLE = 0, LINKS = 1, WALLS = 2, THINGS = 3, INDEX = 4, REACH = 5, OUTSIDE = 6, SOLVE = 7, SPEED = 8, DONE = 9;
        public const int MAX_SWEEPS = 400;

        // f[]: numbers that go with the job
        public const int F_CHANGE = 0, F_ENTRY = 1, F_ENTRYW = 2;
        public const int FMETA = 4;

        // cell classes
        public const int C_OUT = 0, C_SEALED = 1, C_DEAD = 2, C_CALM = 3, C_LIVELY = 4, C_RUSH = 5;
        // Speeds are relative to an even flow: what comes in, spread over the width of a square of the same
        // floor area. That makes the classes mean the same in a cabin and in a mansion.
        public const double DEAD_BELOW = 0.12, LIVELY_ABOVE = 1.0, RUSH_ABOVE = 3.0;

        const double WINDOW_PULL = 0.08, STAIR_PULL = 0.3, OVER_RELAX = 1.88, SETTLED = 0.0002;

        public static int[] NewMeta() { return new int[META]; }

        /// Starts over for a level after an edit. Keeps phi when the cell grid did not move.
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
            if (nx != m[NX] || ny != m[NY] || ox != m[OX] || oy != m[OY] || size != m[SIZE] || level != m[LEVEL])
                for (int i = 0; i < phi.Length; i++) phi[i] = 0.5;
            m[NX] = nx; m[NY] = ny; m[OX] = ox; m[OY] = oy; m[SIZE] = size; m[LEVEL] = level;
            m[CURSOR] = 0; m[SUBCURSOR] = 0; m[ROW] = 0; m[LIVE] = 0; m[SWEEPS] = 0; m[SOURCES] = 0; m[SINKS] = 0; m[REACHED] = 0; m[SEALED] = 0; m[DEAD] = 0; m[RUSH] = 0;
            m[LIMIT] = MAX_SWEEPS; m[SETTLED_YET] = any ? 0 : 1;
            m[PHASE] = any ? LINKS : DONE;
        }

        /// For a quick first picture: call after Begin with a small number of sweeps, and after DONE call
        /// Refine to carry on from there until m[SETTLED_YET] is 1.
        public static void Draft(int[] m, int sweeps) { m[LIMIT] = sweeps; }

        public static void Refine(int[] m, int sweeps)
        {
            if (m[SETTLED_YET] == 1 || m[PHASE] != DONE) return;
            m[LIMIT] = System.Math.Min(MAX_SWEEPS, m[SWEEPS] + sweeps);
            Next(m, SOLVE);
        }

        public static double CentreX(int[] m, int i) { return m[OX] + (i % m[NX] + 0.5) * m[SIZE]; }
        public static double CentreY(int[] m, int i) { return m[OY] + (i / m[NX] + 0.5) * m[SIZE]; }

        /// Cell index at a position, or -1.
        public static int CellAt(int[] m, double x, double y)
        {
            int ix = (int)System.Math.Floor((x - m[OX]) / m[SIZE]), iy = (int)System.Math.Floor((y - m[OY]) / m[SIZE]);
            if (ix < 0 || iy < 0 || ix >= m[NX] || iy >= m[NY]) return -1;
            return iy * m[NX] + ix;
        }

        /// Does up to about budget cells' worth of work. Arrays are MAX_CELLS long: cell class, link to the
        /// cell on the right, link to the cell above, pull towards fixed values and the sum of those pulls,
        /// phi, speed, a work list. Returns the phase it stopped in.
        public static int Step(int[] t, int[] m, double[] f, int[] cls, double[] right, double[] up, double[] fix, double[] pull, double[] phi, double[] speed, int[] list, int budget)
        {
            while (budget > 0 && m[PHASE] != DONE && m[PHASE] != IDLE)
            {
                int ph = m[PHASE];
                if (ph == LINKS) budget -= StepLinks(t, m, cls, right, up, fix, pull, speed, budget);
                else if (ph == WALLS) budget -= StepWalls(t, m, f, cls, right, up, fix, pull);
                else if (ph == THINGS) budget -= StepThings(t, m, cls, right, up, fix, pull);
                else if (ph == INDEX) budget -= StepIndex(m, cls, right, up, fix, speed, list, budget);
                else if (ph == REACH) budget -= StepReach(m, cls, right, up, list, budget);
                else if (ph == OUTSIDE) budget -= StepOutside(m, cls, right, up, speed, list, budget);
                else if (ph == SOLVE) budget -= StepSolve(m, f, right, up, fix, pull, phi, list, budget);
                else budget -= StepSpeed(m, f, cls, right, up, fix, pull, phi, speed, list);
            }
            return m[PHASE];
        }

        static void Next(int[] m, int phase) { m[PHASE] = phase; m[CURSOR] = 0; m[SUBCURSOR] = 0; m[ROW] = 0; }

        // Which cells are floor: their centre is on a slab and not in a void.
        static int StepLinks(int[] t, int[] m, int[] cls, double[] right, double[] up, double[] fix, double[] pull, double[] speed, int budget)
        {
            int n = m[NX] * m[NY];
            if (m[SUBCURSOR] == 0)
            {
                int stop0 = System.Math.Min(n, m[CURSOR] + budget);
                for (int i = m[CURSOR]; i < stop0; i++) { cls[i] = 0; right[i] = 1; up[i] = 1; fix[i] = 0; pull[i] = 0; speed[i] = 0; }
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

        // One wall per call: close the links it crosses, then reopen or connect at its openings.
        static int StepWalls(int[] t, int[] m, double[] f, int[] cls, double[] right, double[] up, double[] fix, double[] pull)
        {
            if (m[CURSOR] == HBSchema.HEADER) { f[F_ENTRYW] = 0; f[F_ENTRY] = 0; }
            int end = HBStore.At(t[HBSchema.COUNT]);
            int o = m[CURSOR];
            while (o < end && !(t[o + HBSchema.KIND] == HBSchema.K_WALL && t[o + HBSchema.LEVEL] == m[LEVEL])) o += HBSchema.STRIDE;
            if (o >= end) { Next(m, THINGS); m[CURSOR] = HBSchema.HEADER; return 10; }
            m[CURSOR] = o + HBSchema.STRIDE;
            double len = HBStore.WallLength(t, o);
            double x = t[o + HBSchema.X0], y = t[o + HBSchema.Y0];
            double ux = (t[o + HBSchema.X1] - x) / len, uy = (t[o + HBSchema.Y1] - y) / len;
            double e = t[o + HBSchema.W_THICK] * 0.5 + 5; // reach the face of a wall it butts against
            int cost = Cut(m, right, up, x - ux * e, y - uy * e, x + ux * (len + e), y + uy * (len + e), 0, 0, 0, cls, fix, pull);
            int[] ops = new int[HBSchema.MAX_OPENINGS];
            int n = HBGeom.WallOpenings(t, t[o], ops);
            for (int i = 0; i < n; i++)
            {
                int p = ops[i];
                double a = t[p + HBSchema.O_OFFSET], w = t[p + HBSchema.O_WIDTH];
                double ax = x + ux * a, ay = y + uy * a, bx = x + ux * (a + w), by = y + uy * (a + w);
                int hits = Cut(m, right, up, ax, ay, bx, by, 1, 0, 0, cls, fix, pull);
                cost += hits * 2 + 10;
                if (hits == 0) continue; // cannot happen while openings are wider than a cell
                int type = t[p + HBSchema.O_TYPE];
                // Which side is indoors? Look a little way off each face, past any slab edge under the wall.
                double mx = (ax + bx) * 0.5, my = (ay + by) * 0.5, off = t[o + HBSchema.W_THICK] * 0.5 + 300;
                bool leftIn = HBGeom.OnFloor(t, m[LEVEL], mx - uy * off, my + ux * off), rightIn = HBGeom.OnFloor(t, m[LEVEL], mx + uy * off, my - ux * off);
                if (!leftIn && !rightIn) continue;
                int side = leftIn && rightIn ? 0 : leftIn ? 1 : -1;
                if (side == 0 && type == HBSchema.OP_WINDOW) continue; // a window between two rooms stays shut
                double share = w / (m[SIZE] * (double)hits); // so a door counts by its width, not by how cells fall
                double value = type == HBSchema.OP_ENTRY ? 1 : 0;
                double g = type == HBSchema.OP_WINDOW ? WINDOW_PULL : 1;
                Cut(m, right, up, ax, ay, bx, by, side == 0 ? 2 : side == 1 ? 3 : 4, share * g, value, cls, fix, pull);
                if (side == 0) continue;
                if (type == HBSchema.OP_ENTRY) { m[SOURCES] = m[SOURCES] + 1; f[F_ENTRYW] = f[F_ENTRYW] + w / m[SIZE]; }
                else m[SINKS] = m[SINKS] + 1;
            }
            return cost + 20;
        }

        // Walks the links crossed by a line and returns how many. mode 0 closes them, 1 only counts, 2 opens
        // them with strength g (a door between rooms), 3 and 4 tie the cell on the left or right of the line to
        // value: 1 at the entry, 0 where the flow leaves.
        static int Cut(int[] m, double[] right, double[] up, double ax, double ay, double bx, double by, int mode, double g, double value, int[] cls, double[] fix, double[] pull)
        {
            int nx = m[NX], ny = m[NY], size = m[SIZE], hits = 0;
            double ox = m[OX] + size * 0.5, oy = m[OY] + size * 0.5; // centre of cell 0
            // A line exactly through a cell centre would count as passing it on both sides and let the flow
            // slip through a diagonal wall. Plans are in whole mm, so a hair to the side settles it.
            ax += 0.013; bx += 0.013;
            double dx = bx - ax, dy = by - ay;
            double lox = System.Math.Min(ax, bx), hix = System.Math.Max(ax, bx), loy = System.Math.Min(ay, by), hiy = System.Math.Max(ay, by);
            // links to the right: horizontal, on each row the line passes
            if (hix > lox || hiy > loy)
            {
                int r0 = Clamp((int)System.Math.Ceiling((loy - oy) / size), 0, ny), r1 = Clamp((int)System.Math.Floor((hiy - oy) / size), -1, ny - 1);
                if (dy != 0)
                    for (int r = r0; r <= r1; r++)
                    {
                        double cx = ax + (oy + r * size - ay) / dy * dx;
                        int c = (int)System.Math.Floor((cx - ox) / size);
                        if (c < 0 || c >= nx - 1) continue;
                        hits++;
                        int i = r * nx + c;
                        if (mode == 0) right[i] = 0;
                        else if (mode == 2) right[i] = g;
                        else if (mode > 2) Tie(cls, fix, pull, (dy > 0) == (mode == 3) ? i : i + 1, g, value);
                    }
                int c0 = Clamp((int)System.Math.Ceiling((lox - ox) / size), 0, nx), c1 = Clamp((int)System.Math.Floor((hix - ox) / size), -1, nx - 1);
                if (dx != 0)
                    for (int c = c0; c <= c1; c++)
                    {
                        double cy = ay + (ox + c * size - ax) / dx * dy;
                        int r = (int)System.Math.Floor((cy - oy) / size);
                        if (r < 0 || r >= ny - 1) continue;
                        hits++;
                        int i = r * nx + c;
                        if (mode == 0) up[i] = 0;
                        else if (mode == 2) up[i] = g;
                        else if (mode > 2) Tie(cls, fix, pull, (dx > 0) == (mode == 3) ? i + nx : i, g, value);
                    }
            }
            return hits;
        }

        static void Tie(int[] cls, double[] fix, double[] pull, int k, double g, double value)
        {
            if (cls[k] == C_OUT) return;
            pull[k] = pull[k] + g; fix[k] = fix[k] + g * value;
        }

        // Furniture slows or blocks; stairs draw flow up from below and deliver it above.
        static int StepThings(int[] t, int[] m, int[] cls, double[] right, double[] up, double[] fix, double[] pull)
        {
            int end = HBStore.At(t[HBSchema.COUNT]);
            int o = m[CURSOR], nx = m[NX], size = m[SIZE];
            while (o < end && t[o + HBSchema.KIND] != HBSchema.K_FURNITURE && t[o + HBSchema.KIND] != HBSchema.K_STAIR) o += HBSchema.STRIDE;
            if (o >= end) { Next(m, INDEX); return 10; }
            m[CURSOR] = o + HBSchema.STRIDE;
            bool here = t[o + HBSchema.LEVEL] == m[LEVEL];
            double x = t[o + HBSchema.X0], y = t[o + HBSchema.Y0], halfW, halfD, keep = 1;
            bool stair = t[o + HBSchema.KIND] == HBSchema.K_STAIR;
            double c, s;
            if (stair)
            {
                int above = HBGeom.LevelAbove(t, t[o + HBSchema.LEVEL]);
                if (!here && !(above >= 0 && t[above] == m[LEVEL])) return 10;
                c = HBStore.Cos(t[o + HBSchema.S_DIR]); s = HBStore.Sin(t[o + HBSchema.S_DIR]);
                halfW = t[o + HBSchema.S_WIDTH] * 0.5; halfD = size;
                double at = here ? -halfD * 0.5 : t[o + HBSchema.S_RUN] + halfD * 0.5; // just before the first step, just past the last
                x += c * at; y += s * at;
            }
            else
            {
                if (!here) return 5;
                c = HBStore.Cos(t[o + HBSchema.U_ROT]); s = HBStore.Sin(t[o + HBSchema.U_ROT]);
                halfW = t[o + HBSchema.U_W] * 0.5; halfD = t[o + HBSchema.U_D] * 0.5;
                keep = t[o + HBSchema.U_H] >= 1200 ? 0.05 : 0.45;
            }
            double reach = halfW + halfD;
            int ax = Clamp((int)System.Math.Floor((x - reach - m[OX]) / size), 0, nx - 1), bx = Clamp((int)System.Math.Floor((x + reach - m[OX]) / size), 0, nx - 1);
            int ay = Clamp((int)System.Math.Floor((y - reach - m[OY]) / size), 0, m[NY] - 1), by = Clamp((int)System.Math.Floor((y + reach - m[OY]) / size), 0, m[NY] - 1);
            int hit = 0;
            for (int iy = ay; iy <= by; iy++)
                for (int ix = ax; ix <= bx; ix++)
                {
                    double px = m[OX] + (ix + 0.5) * size - x, py = m[OY] + (iy + 0.5) * size - y;
                    double a = px * c + py * s, b = py * c - px * s;
                    if (a < -halfD || a > halfD || b < -halfW || b > halfW) continue;
                    int i = iy * nx + ix;
                    if (cls[i] == C_OUT) continue;
                    hit++;
                    if (stair)
                    {
                        pull[i] = pull[i] + STAIR_PULL * 0.5;
                        if (!here) fix[i] = fix[i] + STAIR_PULL * 0.5;
                        continue;
                    }
                    right[i] = right[i] * keep; up[i] = up[i] * keep;
                    if (ix > 0) right[i - 1] = right[i - 1] * keep;
                    if (iy > 0) up[i - nx] = up[i - nx] * keep;
                }
            if (stair && hit > 0) { if (here) m[SINKS] = m[SINKS] + 1; else m[SOURCES] = m[SOURCES] + 1; }
            return (bx - ax + 1) * (by - ay + 1) + 10;
        }

        // Drop links that lead off the floor and seed the search with the cells the flow enters at.
        // list[0..LIVE) grows from the sources; the neighbours found join its end.
        static int StepIndex(int[] m, int[] cls, double[] right, double[] up, double[] fix, double[] speed, int[] list, int budget)
        {
            int nx = m[NX], n = nx * m[NY];
            int stop = System.Math.Min(n, m[CURSOR] + budget);
            for (int i = m[CURSOR]; i < stop; i++)
            {
                // A link off the floor that no wall has cut is a bare floor edge; remember it in speed[].
                if (cls[i] == C_OUT)
                {
                    if (right[i] > 0 && cls[i + 1] != C_OUT) speed[i + 1] = 1;
                    if (up[i] > 0 && cls[i + nx] != C_OUT) speed[i + nx] = 1;
                    right[i] = 0; up[i] = 0;
                    continue;
                }
                if (cls[i + 1] == C_OUT) { if (right[i] > 0) speed[i] = 1; right[i] = 0; }
                if (cls[i + nx] == C_OUT) { if (up[i] > 0) speed[i] = 1; up[i] = 0; }
                if (fix[i] > 0) { cls[i] = C_CALM; list[m[LIVE]] = i; m[LIVE] = m[LIVE] + 1; }
            }
            int used = stop - m[CURSOR];
            m[CURSOR] = stop;
            if (stop >= n) Next(m, REACH);
            return used + 1;
        }

        static int StepReach(int[] m, int[] cls, double[] right, double[] up, int[] list, int budget)
        {
            int nx = m[NX], c = m[CURSOR], live = m[LIVE], used = 0;
            while (c < live && used < budget)
            {
                int i = list[c];
                c++; used++;
                if (right[i] > 0 && cls[i + 1] == C_SEALED) { cls[i + 1] = C_CALM; list[live] = i + 1; live++; }
                if (up[i] > 0 && cls[i + nx] == C_SEALED) { cls[i + nx] = C_CALM; list[live] = i + nx; live++; }
                if (i > 0 && right[i - 1] > 0 && cls[i - 1] == C_SEALED) { cls[i - 1] = C_CALM; list[live] = i - 1; live++; }
                if (i >= nx && up[i - nx] > 0 && cls[i - nx] == C_SEALED) { cls[i - nx] = C_CALM; list[live] = i - nx; live++; }
            }
            m[LIVE] = live; m[CURSOR] = c;
            if (c >= live)
            {
                m[REACHED] = live;
                Next(m, OUTSIDE);
            }
            return used + 1;
        }

        // Floor nothing reached is either a closed room or the slab sticking out past the walls. The second
        // kind has a bare edge: spread from there and call it outside. Same list, after the live cells.
        static int StepOutside(int[] m, int[] cls, double[] right, double[] up, double[] speed, int[] list, int budget)
        {
            int nx = m[NX], n = nx * m[NY];
            if (m[SUBCURSOR] == 0)
            {
                int stop = System.Math.Min(n, m[CURSOR] + budget), used0 = stop - m[CURSOR], tail = m[SINK_TAIL];
                if (m[CURSOR] == 0) tail = m[LIVE];
                for (int i = m[CURSOR]; i < stop; i++)
                {
                    if (cls[i] == C_SEALED) { if (speed[i] > 0) { cls[i] = C_OUT; list[tail] = i; tail++; } else m[SEALED] = m[SEALED] + 1; }
                    speed[i] = 0;
                }
                m[SINK_TAIL] = tail; m[CURSOR] = stop;
                if (stop >= n) { m[SUBCURSOR] = 1; m[CURSOR] = m[LIVE]; }
                return used0 + 1;
            }
            int c = m[CURSOR], end = m[SINK_TAIL], used = 0, first = end;
            while (c < end && used < budget)
            {
                int i = list[c];
                c++; used++;
                if (right[i] > 0 && cls[i + 1] == C_SEALED) { cls[i + 1] = C_OUT; list[end] = i + 1; end++; }
                if (up[i] > 0 && cls[i + nx] == C_SEALED) { cls[i + nx] = C_OUT; list[end] = i + nx; end++; }
                if (i > 0 && right[i - 1] > 0 && cls[i - 1] == C_SEALED) { cls[i - 1] = C_OUT; list[end] = i - 1; end++; }
                if (i >= nx && up[i - nx] > 0 && cls[i - nx] == C_SEALED) { cls[i - nx] = C_OUT; list[end] = i - nx; end++; }
            }
            m[CURSOR] = c; m[SINK_TAIL] = end;
            m[SEALED] = m[SEALED] - (end - first); // what was just found to be outside is not a sealed room
            if (c >= end) Next(m, SOLVE);
            return used + 1;
        }

        static int StepSolve(int[] m, double[] f, double[] right, double[] up, double[] fix, double[] pull, double[] phi, int[] list, int budget)
        {
            int nx = m[NX], live = m[LIVE], c = m[CURSOR];
            int stop = System.Math.Min(live, c + budget);
            int used = stop - c;
            double worst = c == 0 ? 0 : f[F_CHANGE];
            for (; c < stop; c++)
            {
                int i = list[c];
                double r = right[i], u = up[i], l = right[i - 1], d = up[i - nx], old = phi[i];
                double sum = r + u + l + d + pull[i];
                if (sum <= 0) continue;
                double v = (r * phi[i + 1] + u * phi[i + nx] + l * phi[i - 1] + d * phi[i - nx] + fix[i]) / sum;
                double step = (v - old) * OVER_RELAX;
                phi[i] = old + step;
                if (step < 0) step = -step;
                if (step > worst) worst = step;
            }
            f[F_CHANGE] = worst;
            m[CURSOR] = c;
            if (c >= live)
            {
                m[CURSOR] = 0;
                m[SWEEPS] = m[SWEEPS] + 1;
                if (worst < SETTLED || m[SWEEPS] >= MAX_SWEEPS) m[SETTLED_YET] = 1;
                if (m[SETTLED_YET] == 1 || m[SWEEPS] >= m[LIMIT]) Next(m, SPEED);
            }
            return used + 1;
        }

        // Speed of every reached cell, then relative to an even flow, then the classes.
        static int StepSpeed(int[] m, double[] f, int[] cls, double[] right, double[] up, double[] fix, double[] pull, double[] phi, double[] speed, int[] list)
        {
            int nx = m[NX], live = m[LIVE], c = m[CURSOR];
            int stop = System.Math.Min(live, c + 200), used = stop - c;
            if (m[SUBCURSOR] == 0)
            {
                if (c == 0) { f[F_ENTRY] = 0; m[DEAD] = 0; m[RUSH] = 0; }
                for (; c < stop; c++)
                {
                    int i = list[c];
                    double p = phi[i];
                    double a = right[i] * (p - phi[i + 1]), b = right[i - 1] * (phi[i - 1] - p);
                    double g = up[i] * (p - phi[i + nx]), h = up[i - nx] * (phi[i - nx] - p);
                    double x = (a + b) * 0.5, y = (g + h) * 0.5;
                    double s = System.Math.Sqrt(x * x + y * y);
                    // a cell next to an opening also feels what passes through that opening
                    double through = pull[i] * p - fix[i];
                    if (through < 0) { f[F_ENTRY] = f[F_ENTRY] - through; through = -through; }
                    speed[i] = System.Math.Max(s, through * 0.5);
                }
                m[CURSOR] = c;
                if (c >= live) { m[CURSOR] = 0; m[SUBCURSOR] = 1; }
                return used + 1;
            }
            double even = f[F_ENTRY] / System.Math.Sqrt(System.Math.Max(1, m[REACHED]));
            for (; c < stop; c++)
            {
                int i = list[c];
                double s = even > 0.0000001 ? speed[i] / even : 0;
                speed[i] = s;
                cls[i] = s < DEAD_BELOW ? C_DEAD : s < LIVELY_ABOVE ? C_CALM : s < RUSH_ABOVE ? C_LIVELY : C_RUSH;
                if (s < DEAD_BELOW) m[DEAD] = m[DEAD] + 1;
                if (s >= RUSH_ABOVE) m[RUSH] = m[RUSH] + 1;
            }
            m[CURSOR] = c;
            if (c >= live) m[PHASE] = DONE;
            return used + 1;
        }

        /// Follows the flow from (x, y) and writes x, y pairs in mm. Returns the number of points.
        public static int Trace(int[] m, int[] cls, double[] right, double[] up, double[] phi, double x, double y, int[] path)
        {
            int nx = m[NX], n = 0, max = path.Length / 2;
            double step = m[SIZE] * 0.5;
            while (n < max)
            {
                path[n * 2] = HBGrid.Round(x); path[n * 2 + 1] = HBGrid.Round(y);
                n++;
                int i = CellAt(m, x, y);
                if (i < 0 || cls[i] < C_DEAD) break;
                double p = phi[i];
                // blend the fluxes on the cell's sides by where the point sits between them
                double tx = (x - m[OX]) / m[SIZE] - i % nx, ty = (y - m[OY]) / m[SIZE] - i / nx;
                double vx = right[i] * (p - phi[i + 1]) * tx + right[i - 1] * (phi[i - 1] - p) * (1 - tx);
                double vy = up[i] * (p - phi[i + nx]) * ty + up[i - nx] * (phi[i - nx] - p) * (1 - ty);
                double s = System.Math.Sqrt(vx * vx + vy * vy);
                if (s < 0.0000001) break;
                x += vx / s * step; y += vy / s * step;
                int j = CellAt(m, x, y);
                if (j < 0 || cls[j] < C_DEAD) break;
            }
            return n;
        }
    }
}
