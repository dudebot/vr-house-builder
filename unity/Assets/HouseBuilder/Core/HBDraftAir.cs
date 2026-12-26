namespace HouseBuilder
{
    /// The second half of HBDraft: how the air moves inside each room, where somebody would feel it, and the
    /// advice. The flow through every opening is known by now. Between the openings of a room the air spreads
    /// like water in a flat pan (potential flow); on top of that come the streams that reach into a room from
    /// an open window or door, and the cold air that slides down a window and out over the floor.
    /// Furniture does not stand in the way of any of it.
    public static class HBDraftAir
    {
        // f[]: one number per cell in each part
        public const int F_COLD = 0, F_VX = 24576, F_VY = 49152, F_SPEED = 73728, F_DR = 98304, DOUBLES = 147456; // K below the room; m/s; m/s; percent who would feel a draught
        const int F_SRC = 122880, F_PHI = 0;

        public static double[] NewDoubles() { return new double[DOUBLES]; }

        const double REACH = 4;         // a stream keeps its speed for this many times the root of its area
        const double TURBULENCE = 40;   // percent, usual in rooms with mixed air

        // ---------- advice, found[] ----------
        public const int RULE = 0, SEV = 1, ID = 2, OTHER = 3, ZONE = 4, VALUE = 5, VALUE2 = 6, LEVEL = 7, FSTRIDE = 8, MAX_FOUND = 80; // values: tenths
        public const int GOOD = 0, NOTE = 1, WARN = 2, BAD = 3;
        public const int BED_DRAUGHT = 1, SEAT_DRAUGHT = 2, COLD_ROOM = 3, STILL_AIR = 4, NO_CROSS = 5, STUFFY = 6, STAIR_CHIMNEY = 7, ENTRY_LIVING = 8, HEATER_FAR = 9, NO_MAKEUP = 10, SMOKE_BACK = 11, COLD_GLASS = 12, NO_WINDOW = 13, NOT_CLOSED = 14, LEAKY = 15, HOT_ROOM = 16,
            GOOD_CROSS = 20, GOOD_HEATER = 21, GOOD_LOBBY = 22, GOOD_CALM = 23;

        public static int[] NewFound() { return new int[MAX_FOUND * FSTRIDE]; }

        /// Share of people, in percent, who would complain of a draught at this air speed (m/s) and temperature:
        /// the draught rating of ISO 7730 with a fixed 40 % turbulence and 5/8 for the power 0.62.
        public static double Rating(double speed, double celsius)
        {
            if (speed <= 0.05 || celsius >= 34) return 0;
            double a = System.Math.Sqrt(speed - 0.05), power = a * System.Math.Sqrt(System.Math.Sqrt(a));
            return System.Math.Min(100, (34 - System.Math.Max(5, celsius)) * power * (0.37 * speed * TURBULENCE + 3.14));
        }

        public static int Step(int[] t, int[] s, int[] m, double[] d, int[] c, double[] f, int budget)
        {
            int ph = m[HBDraft.M_PHASE];
            if (ph == HBDraft.AIR) return m[HBDraft.M_SUB] == 0 ? StepList(m, d, c, f, budget) : StepSources(m, d, c, f);
            if (ph == HBDraft.SPREAD) return m[HBDraft.M_SUB] == 0 ? StepSpread(m, c, f, budget) : StepSpeeds(m, d, c, f, budget);
            return m[HBDraft.M_SUB] == 0 ? StepJets(m, d, c, f) : StepRating(m, d, c, f, budget);
        }

        static int StepList(int[] m, double[] d, int[] c, double[] f, int budget)
        {
            int n = m[HBDraft.M_NX] * m[HBDraft.M_NY] * m[HBDraft.M_LEVELS], i = m[HBDraft.M_CURSOR], stop = System.Math.Min(n, i + budget), used = stop - i;
            if (i == 0) { m[HBDraft.M_HEAD] = 0; for (int z = 0; z < m[HBDraft.M_ZONES]; z++) { d[HBDraft.Row(z) + HBDraft.Z_SRC] = 0; d[HBDraft.Row(z) + HBDraft.Z_DR] = 0; } }
            for (; i < stop; i++)
            {
                f[F_PHI + i] = 0; f[F_VX + i] = 0; f[F_VY + i] = 0; f[F_SPEED + i] = 0; f[F_DR + i] = 0; f[F_SRC + i] = 0;
                if (c[i] > 0) { c[HBDraft.C_LIST + m[HBDraft.M_HEAD]] = i; m[HBDraft.M_HEAD] = m[HBDraft.M_HEAD] + 1; }
            }
            m[HBDraft.M_CURSOR] = i;
            if (i >= n) { m[HBDraft.M_SUB] = 1; m[HBDraft.M_CURSOR] = 0; }
            return used + 1;
        }

        static void Source(double[] d, double[] f, int cell, int zone, double flow)
        {
            f[F_SRC + cell] = f[F_SRC + cell] + flow;
            d[HBDraft.Row(zone) + HBDraft.Z_SRC] = d[HBDraft.Row(zone) + HBDraft.Z_SRC] + flow;
        }

        // Where air enters and leaves the pan, m3/s, one link per call. Cracks come last: evenly over the room.
        static int StepSources(int[] m, double[] d, int[] c, double[] f)
        {
            int k = m[HBDraft.M_CURSOR], size = m[HBDraft.M_SIZE], per = m[HBDraft.M_NX] * m[HBDraft.M_NY];
            if (k >= m[HBDraft.M_LINKS])
            {
                for (int i = 0; i < m[HBDraft.M_HEAD]; i++) { int o = c[HBDraft.C_LIST + i], z = c[o]; f[F_SRC + o] = f[F_SRC + o] - d[HBDraft.Row(z) + HBDraft.Z_SRC] / m[HBDraft.ZI + z * HBDraft.ZI_ROW + HBDraft.ZI_CELLS]; }
                m[HBDraft.M_SWEEP] = 0; HBDraft.Next(m, HBDraft.SPREAD);
                return m[HBDraft.M_HEAD];
            }
            m[HBDraft.M_CURSOR] = k + 1;
            int l = HBDraft.LI + k * HBDraft.LI_ROW, q = HBDraft.LD + k * HBDraft.LD_ROW, kind = m[l + HBDraft.LI_KIND], level = m[l + HBDraft.LI_LEVEL];
            double net = (d[q + HBDraft.L_AB] - d[q + HBDraft.L_BA]) / 3600;
            if (net == 0 || kind == HBDraft.L_CRACKS || kind == HBDraft.L_ROOF) return 1;
            int a = m[l + HBDraft.LI_A], b = m[l + HBDraft.LI_B];
            double x = m[l + HBDraft.LI_X], y = m[l + HBDraft.LI_Y];
            if (kind == HBDraft.L_HOLE)
            {
                double share = net * size * size * 0.000001 / d[q + HBDraft.L_AREA];
                for (int i = level * per; i < (level + 1) * per; i++)
                    if (c[i] == b && (c[HBDraft.C_BITS + i] & HBDraft.HOLE) != 0 && c[i - per] == a) { Source(d, f, i, b, share); Source(d, f, i - per, a, -share); }
                return per;
            }
            if (kind > 4)
            {
                int i = HBDraft.CellAt(m, level, x, y);
                if (i >= 0 && c[i] == a) Source(d, f, i, a, -net);
                return 2;
            }
            double nx = d[q + HBDraft.L_NX], ny = d[q + HBDraft.L_NY], wide = d[q + HBDraft.L_W] * 1000, off = size * 1.1;
            int n = (int)System.Math.Ceiling(wide * 2 / size);
            for (int j = 0; j < n; j++)
            {
                double at = ((j + 0.5) / n - 0.5) * wide, px = x - ny * at, py = y + nx * at;
                int ia = HBDraft.CellAt(m, level, px - nx * off, py - ny * off), ib = HBDraft.CellAt(m, level, px + nx * off, py + ny * off);
                if (a > 0 && ia >= 0 && c[ia] == a) Source(d, f, ia, a, -net / n);
                if (b > 0 && ib >= 0 && c[ib] == b) Source(d, f, ib, b, net / n);
            }
            return n * 2;
        }

        // Over-relaxation, cell after cell. The answer only has to look right, so it stops when changes get small.
        static int StepSpread(int[] m, int[] c, double[] f, int budget)
        {
            int nx = m[HBDraft.M_NX], n = m[HBDraft.M_HEAD], k = m[HBDraft.M_CURSOR], stop = System.Math.Min(n, k + System.Math.Max(1, budget / 2)), used = stop - k;
            double w = 2 / (1 + 3.2 / System.Math.Sqrt(m[HBDraft.M_BIGGEST] + 1)), most = k == 0 ? 0 : f[F_PHI]; // cell 0 is always outdoors: a place to keep the largest change
            for (; k < stop; k++)
            {
                int i = c[HBDraft.C_LIST + k], z = c[i], bits = c[HBDraft.C_BITS + i], sides = 0;
                double sum = f[F_SRC + i];
                if ((bits & HBDraft.NO_RIGHT) == 0 && c[i + 1] == z) { sum += f[F_PHI + i + 1]; sides++; }
                if ((bits & HBDraft.NO_UP) == 0 && c[i + nx] == z) { sum += f[F_PHI + i + nx]; sides++; }
                if ((c[HBDraft.C_BITS + i - 1] & HBDraft.NO_RIGHT) == 0 && c[i - 1] == z) { sum += f[F_PHI + i - 1]; sides++; }
                if ((c[HBDraft.C_BITS + i - nx] & HBDraft.NO_UP) == 0 && c[i - nx] == z) { sum += f[F_PHI + i - nx]; sides++; }
                if (sides == 0) continue;
                double by = w * (sum / sides - f[F_PHI + i]);
                f[F_PHI + i] = f[F_PHI + i] + by;
                by = System.Math.Abs(by);
                if (by > most) most = by;
            }
            f[F_PHI] = most; m[HBDraft.M_CURSOR] = k;
            if (k < n) return used * 2 + 1;
            m[HBDraft.M_CURSOR] = 0; m[HBDraft.M_SWEEP] = m[HBDraft.M_SWEEP] + 1;
            if (most < 0.0001 || m[HBDraft.M_SWEEP] >= 200) m[HBDraft.M_SUB] = 1;
            return used * 2 + 1;
        }

        static int StepSpeeds(int[] m, double[] d, int[] c, double[] f, int budget)
        {
            int nx = m[HBDraft.M_NX], n = m[HBDraft.M_HEAD], k = m[HBDraft.M_CURSOR], stop = System.Math.Min(n, k + budget), used = stop - k;
            for (; k < stop; k++)
            {
                int i = c[HBDraft.C_LIST + k], z = c[i], bits = c[HBDraft.C_BITS + i];
                double p = f[F_PHI + i], vx = 0, vy = 0;
                if ((bits & HBDraft.NO_RIGHT) == 0 && c[i + 1] == z) vx += p - f[F_PHI + i + 1];
                if ((c[HBDraft.C_BITS + i - 1] & HBDraft.NO_RIGHT) == 0 && c[i - 1] == z) vx += f[F_PHI + i - 1] - p;
                if ((bits & HBDraft.NO_UP) == 0 && c[i + nx] == z) vy += p - f[F_PHI + i + nx];
                if ((c[HBDraft.C_BITS + i - nx] & HBDraft.NO_UP) == 0 && c[i - nx] == z) vy += f[F_PHI + i - nx] - p;
                double face = 2 * m[HBDraft.M_SIZE] * 0.001 * d[HBDraft.Row(z) + HBDraft.Z_HEIGHT];
                f[F_VX + i] = vx / face; f[F_VY + i] = vy / face;
                f[F_SPEED + i] = (vx * vx + vy * vy) / (face * face);
            }
            m[HBDraft.M_CURSOR] = k;
            if (k < n) return used + 1;
            for (int j = 0; j < n; j++) f[F_COLD + c[HBDraft.C_LIST + j]] = 0; // the pressures are done with: from here on the same place holds how cold a stream is
            f[F_COLD] = 0;
            HBDraft.Next(m, HBDraft.JETS);
            return used + n;
        }

        /// Speed in m/s at a place in a room of the stream that a link sends into it, walls in between not looked at.
        /// far and side: metres into the room and along the wall from the middle of the opening.
        static double Stream(int[] m, double[] d, int k, int zone, double far, double side)
        {
            int l = HBDraft.LI + k * HBDraft.LI_ROW, q = HBDraft.LD + k * HBDraft.LD_ROW, kind = m[l + HBDraft.LI_KIND];
            if (kind > 4 || far <= 0) return 0;
            double half = d[q + HBDraft.L_W] * 0.5, wing = System.Math.Abs(side);
            if (m[l + HBDraft.LI_OPEN] == 0)
            {
                // cold air sliding down the glass and out over the floor (Heiselberg)
                double drop = d[q + HBDraft.L_GLASS] * d[q + HBDraft.L_H];
                if (kind != HBDraft.L_WINDOW || drop <= 0 || d[q + HBDraft.L_WARMED] == 1) return 0;
                double v = System.Math.Sqrt(drop) * (far < 0.4 ? 0.055 : far < 2 ? 0.095 / (far + 1.32) : 0.028) * Fade(far);
                wing -= half + 0.1 * far;
                return wing > 0.5 ? 0 : wing > 0 ? v * (1 - wing / 0.5) : v;
            }
            bool into = m[l + HBDraft.LI_B] == zone;
            double flow = d[q + (into ? HBDraft.L_AB : HBDraft.L_BA)] / 3600, part = into ? d[q + HBDraft.L_PART] : 1 - d[q + HBDraft.L_PART];
            if (flow <= 0) return 0;
            double area = d[q + HBDraft.L_AREA] * System.Math.Max(0.1, part), v0 = flow / area, core = REACH * System.Math.Sqrt(area);
            double off = (wing - half * System.Math.Max(0, 1 - far / core)) / (0.1 + 0.2 * far);
            if (off < 0) off = 0;
            return v0 * System.Math.Min(1, core / far) / ((1 + off * off) * (1 + off * off));
        }

        // The cold air on the floor is followed for four metres and let go gently over the last two.
        static double Fade(double far) { return far < 2 ? 1 : System.Math.Max(0, (4 - far) * 0.5); }

        // How cold a stream still is, K below the room: it warms up as it slows down.
        static double Chill(int[] m, double[] d, int k, int zone, double far, double v)
        {
            int l = HBDraft.LI + k * HBDraft.LI_ROW, q = HBDraft.LD + k * HBDraft.LD_ROW, a = m[l + HBDraft.LI_A], b = m[l + HBDraft.LI_B];
            if (m[l + HBDraft.LI_OPEN] == 0) { double middle = Stream(m, d, k, zone, far, 0); return middle <= 0 ? 0 : (0.3 - 0.034 * far) * d[q + HBDraft.L_GLASS] * Fade(far) * v / middle; }
            double from = d[HBDraft.Row(a == zone ? b : a) + HBDraft.Z_T];
            return System.Math.Max(0, d[HBDraft.Row(zone) + HBDraft.Z_T] - from) * System.Math.Min(1, v / System.Math.Max(0.05, d[q + HBDraft.L_SPEED]));
        }

        // Whether a straight line from an opening to a cell stays in the room.
        static bool Sees(int[] m, int[] c, int level, int zone, double x0, double y0, double x1, double y1)
        {
            double dx = x1 - x0, dy = y1 - y0;
            int n = (int)(System.Math.Sqrt(dx * dx + dy * dy) / (m[HBDraft.M_SIZE] * 0.9));
            for (int j = 1; j < n; j++) if (HBDraft.ZoneAt(m, c, level, x0 + dx * j / n, y0 + dy * j / n) != zone) return false;
            return true;
        }

        static int StepJets(int[] m, double[] d, int[] c, double[] f)
        {
            int e = m[HBDraft.M_CURSOR], k = e / 2, used = 1;
            if (k >= m[HBDraft.M_LINKS]) { m[HBDraft.M_SUB] = 1; m[HBDraft.M_CURSOR] = 0; return 1; }
            m[HBDraft.M_CURSOR] = e + 1;
            int l = HBDraft.LI + k * HBDraft.LI_ROW, q = HBDraft.LD + k * HBDraft.LD_ROW, z = m[l + (e % 2 == 0 ? HBDraft.LI_A : HBDraft.LI_B)], level = m[l + HBDraft.LI_LEVEL], size = m[HBDraft.M_SIZE];
            if (z <= 0 || m[l + HBDraft.LI_KIND] > 4 || Stream(m, d, k, z, 0.01, 0) < 0.02) return 1;
            double x = m[l + HBDraft.LI_X], y = m[l + HBDraft.LI_Y], nx = d[q + HBDraft.L_NX], ny = d[q + HBDraft.L_NY];
            if (e % 2 == 0) { nx = -nx; ny = -ny; }
            double reach = 500, half = d[q + HBDraft.L_W] * 500;
            while (reach < 12000 && Stream(m, d, k, z, reach * 0.001, 0) >= 0.02) reach += 500;
            double box = reach + half + 400;
            for (double py = y - box; py <= y + box; py += size)
                for (double px = x - box; px <= x + box; px += size)
                {
                    int i = HBDraft.CellAt(m, level, px, py);
                    used++;
                    if (i < 0 || c[i] != z) continue;
                    double cx = m[HBDraft.M_OX] + (i % m[HBDraft.M_NX] + 0.5) * size - x, cy = m[HBDraft.M_OY] + (i / m[HBDraft.M_NX] - level * m[HBDraft.M_NY] + 0.5) * size - y;
                    double far = (cx * nx + cy * ny) * 0.001, side = (cy * nx - cx * ny) * 0.001, v = Stream(m, d, k, z, far, side);
                    if (v < 0.01 || far * 1000 > reach) continue;
                    int seen = 0; // from the nearest part of the opening and a little to its sides, so a corner throws a soft shadow
                    for (int j = -1; j <= 1; j++)
                    {
                        double at = System.Math.Max(-half * 0.8, System.Math.Min(half * 0.8, side * 1000 + j * half * 0.5));
                        if (Sees(m, c, level, z, x - ny * at + nx * size, y + nx * at + ny * size, x + cx, y + cy)) seen++;
                    }
                    if (seen == 0) continue;
                    v = v * seen / 3;
                    f[F_SPEED + i] = f[F_SPEED + i] + v * v;
                    f[F_VX + i] = f[F_VX + i] + nx * v; f[F_VY + i] = f[F_VY + i] + ny * v;
                    f[F_COLD + i] = System.Math.Max(f[F_COLD + i], Chill(m, d, k, z, far, v));
                    used += 30;
                }
            return used;
        }

        static int StepRating(int[] m, double[] d, int[] c, double[] f, int budget)
        {
            int n = m[HBDraft.M_HEAD], k = m[HBDraft.M_CURSOR], stop = System.Math.Min(n, k + budget), used = stop - k;
            for (; k < stop; k++)
            {
                int i = c[HBDraft.C_LIST + k], q = HBDraft.Row(c[i]);
                double v = System.Math.Sqrt(f[F_SPEED + i]), dr = Rating(v, d[q + HBDraft.Z_T] - f[F_COLD + i]);
                f[F_SPEED + i] = v; f[F_DR + i] = dr;
                if (dr >= 20) d[q + HBDraft.Z_DR] = d[q + HBDraft.Z_DR] + 100.0 / m[HBDraft.ZI + c[i] * HBDraft.ZI_ROW + HBDraft.ZI_CELLS]; // percent of the floor
            }
            m[HBDraft.M_CURSOR] = k;
            if (k >= n) { HBDraft.Next(m, HBDraft.ADVICE); m[HBDraft.M_CURSOR] = HBSchema.HEADER; m[HBDraft.M_FOUND] = 0; }
            return used + 1;
        }

        // ---------- advice ----------
        static void Add(int[] m, int[] found, int rule, int sev, int id, int other, int zone, double value, double value2)
        {
            int n = m[HBDraft.M_FOUND];
            if (n >= MAX_FOUND) return;
            m[HBDraft.M_FOUND] = n + 1;
            int o = n * FSTRIDE, level = zone > 0 ? m[HBDraft.ZI + zone * HBDraft.ZI_ROW + HBDraft.ZI_LEVEL] : 0;
            // worst first; the good ones at the end
            while (o > 0 && found[o - FSTRIDE + SEV] < sev) { for (int i = 0; i < FSTRIDE; i++) found[o + i] = found[o - FSTRIDE + i]; o -= FSTRIDE; }
            found[o] = rule; found[o + SEV] = sev; found[o + ID] = id; found[o + OTHER] = other; found[o + ZONE] = zone; found[o + VALUE] = HBGrid.Round(value * 10); found[o + VALUE2] = HBGrid.Round(value2 * 10);
            found[o + LEVEL] = m[HBDraft.LV + level * HBDraft.LV_ROW];
        }

        /// Rooms people stay in for long.
        public static bool Lived(int use, double area)
        {
            return use == HBSchema.USE_BEDROOM || use == HBSchema.USE_NURSERY || use == HBSchema.USE_LIVING || use == HBSchema.USE_DINING || use == HBSchema.USE_KITCHEN || use == HBSchema.USE_STUDY || use == HBSchema.USE_ANY && area >= 7;
        }

        // Cold enough outdoors for moving air to be a nuisance and not a relief.
        static bool Chilly(int[] s) { return s[HBDraft.S_OUT] <= s[HBDraft.S_IN] - 60; }

        public static int StepAdvice(int[] t, int[] s, int[] m, double[] d, int[] c, double[] f, int[] found)
        {
            int o = m[HBDraft.M_CURSOR];
            if (o < HBStore.At(t[HBSchema.COUNT]))
            {
                m[HBDraft.M_CURSOR] = o + HBSchema.STRIDE;
                if (t[o + HBSchema.KIND] != HBSchema.K_FURNITURE) return 1;
                Furniture(t, s, m, d, c, f, found, o);
                return 40;
            }
            if (m[HBDraft.M_SUB] == 0) { RoomAdvice(s, m, d, found); m[HBDraft.M_SUB] = 1; return m[HBDraft.M_ZONES] * m[HBDraft.M_LINKS] + 1; }
            HouseAdvice(s, m, d, found);
            HBDraft.Next(m, HBDraft.DONE);
            return m[HBDraft.M_LINKS] * 3;
        }

        static void Furniture(int[] t, int[] s, int[] m, double[] d, int[] c, double[] f, int[] found, int o)
        {
            int type = t[o + HBSchema.U_TYPE], level = HBDraft.LevelIndex(m, t[o + HBSchema.LEVEL]);
            bool bed = type == HBSchema.FU_BED || type == HBSchema.FU_BUNK_BED || type == HBSchema.FU_CRIB;
            bool seat = type == HBSchema.FU_SOFA || type == HBSchema.FU_SECTIONAL || type == HBSchema.FU_ARMCHAIR || type == HBSchema.FU_DESK || type == HBSchema.FU_TABLE || type == HBSchema.FU_OFFICE_CHAIR;
            double x = t[o + HBSchema.X0], y = t[o + HBSchema.Y0];
            int zone = HBDraft.ZoneAt(m, c, level, x, y);
            if (zone <= 0) return;
            if (type == HBSchema.FU_RADIATOR) { Heater(s, m, d, found, t[o], zone, x, y); return; }
            if (!bed && !seat || !Chilly(s)) return;
            // the draughtiest quarter of the piece, so that one cold corner does not count for all of it
            double cos = HBStore.Cos(t[o + HBSchema.U_ROT]), sin = HBStore.Sin(t[o + HBSchema.U_ROT]), worst = 0, bx = x, by = y;
            for (int u = 0; u < 3; u++)
                for (int v = 0; v < 3; v++)
                {
                    double sum = 0;
                    for (int j = 0; j < 4; j++)
                    {
                        double a = ((u + (j % 2) + 0.5) / 4 - 0.5) * t[o + HBSchema.U_D], b = ((v + j / 2 + 0.5) / 4 - 0.5) * t[o + HBSchema.U_W];
                        int i = HBDraft.CellAt(m, level, x + cos * a - sin * b, y + sin * a + cos * b);
                        if (i >= 0 && c[i] == zone) sum += f[F_DR + i] * 0.25;
                    }
                    if (sum <= worst) continue;
                    double ma = ((u + 1) / 4.0 - 0.5) * t[o + HBSchema.U_D], mb = ((v + 1) / 4.0 - 0.5) * t[o + HBSchema.U_W];
                    worst = sum; bx = x + cos * ma - sin * mb; by = y + sin * ma + cos * mb;
                }
            if (worst < 15) return;
            // where it comes from: the strongest stream there
            int cause = 0; double most = 0;
            for (int k = 0; k < m[HBDraft.M_LINKS]; k++)
            {
                int l = HBDraft.LI + k * HBDraft.LI_ROW, q = HBDraft.LD + k * HBDraft.LD_ROW;
                if (m[l + HBDraft.LI_KIND] > 4 || m[l + HBDraft.LI_LEVEL] != level || m[l + HBDraft.LI_A] != zone && m[l + HBDraft.LI_B] != zone) continue;
                double way = m[l + HBDraft.LI_B] == zone ? 1 : -1, nx = d[q + HBDraft.L_NX] * way, ny = d[q + HBDraft.L_NY] * way, dx = bx - m[l + HBDraft.LI_X], dy = by - m[l + HBDraft.LI_Y];
                double v = Stream(m, d, k, zone, (dx * nx + dy * ny) * 0.001, (dy * nx - dx * ny) * 0.001);
                if (v > most) { most = v; cause = m[l + HBDraft.LI_ID]; }
            }
            Add(m, found, bed ? BED_DRAUGHT : SEAT_DRAUGHT, worst >= 30 ? BAD : worst >= 20 ? WARN : NOTE, t[o], cause, zone, worst, most);
        }

        // Is a radiator under the window that needs it?
        static void Heater(int[] s, int[] m, double[] d, int[] found, int id, int zone, double x, double y)
        {
            if (!Chilly(s)) return;
            int cold = 0; double most = 0;
            for (int k = 0; k < m[HBDraft.M_LINKS]; k++)
            {
                int l = HBDraft.LI + k * HBDraft.LI_ROW, q = HBDraft.LD + k * HBDraft.LD_ROW;
                if (m[l + HBDraft.LI_KIND] != HBDraft.L_WINDOW || m[l + HBDraft.LI_A] + m[l + HBDraft.LI_B] != zone || m[l + HBDraft.LI_A] != 0 && m[l + HBDraft.LI_B] != 0) continue;
                double dx = m[l + HBDraft.LI_X] - x, dy = m[l + HBDraft.LI_Y] - y, reach = 500 + d[q + HBDraft.L_W] * 500;
                if (dx * dx + dy * dy < reach * reach) { Add(m, found, GOOD_HEATER, GOOD, id, m[l + HBDraft.LI_ID], zone, 0, 0); return; }
                double v = d[q + HBDraft.L_WARMED] == 1 ? 0 : 0.055 * System.Math.Sqrt(System.Math.Max(0, d[q + HBDraft.L_GLASS] * d[q + HBDraft.L_H]));
                if (v > most) { most = v; cold = m[l + HBDraft.LI_ID]; }
            }
            if (most > 0.12) Add(m, found, HEATER_FAR, NOTE, id, cold, zone, most, 0);
        }

        static void RoomAdvice(int[] s, int[] m, double[] d, int[] found)
        {
            double set = s[HBDraft.S_IN] * 0.1;
            bool heating = s[HBDraft.S_HVAC] != HBDraft.HV_OFF, chilly = Chilly(s);
            for (int z = 1; z < m[HBDraft.M_ZONES]; z++)
            {
                int i = HBDraft.ZI + z * HBDraft.ZI_ROW, q = HBDraft.Row(z), use = m[i + HBDraft.ZI_USE], windows = 0, id = 0;
                double area = d[q + HBDraft.Z_AREA], t = d[q + HBDraft.Z_T];
                bool lived = Lived(use, area);
                for (int k = 0; k < m[HBDraft.M_LINKS]; k++)
                {
                    int l = HBDraft.LI + k * HBDraft.LI_ROW;
                    if (m[l + HBDraft.LI_KIND] != HBDraft.L_WINDOW || m[l + HBDraft.LI_A] + m[l + HBDraft.LI_B] != z || m[l + HBDraft.LI_A] != 0 && m[l + HBDraft.LI_B] != 0) continue;
                    windows++; id = m[l + HBDraft.LI_ID];
                }
                if (heating && chilly && (lived || use == HBSchema.USE_BATHROOM) && t < set - 1) Add(m, found, COLD_ROOM, t < set - 4 ? BAD : t < set - 2 ? WARN : NOTE, 0, 0, z, t, set);
                if (!chilly && lived && t > 28) Add(m, found, HOT_ROOM, t > 31 ? BAD : WARN, id, 0, z, t, 0);
                if (lived && windows == 0 && area > 0) Add(m, found, NO_WINDOW, use == HBSchema.USE_BEDROOM || use == HBSchema.USE_NURSERY ? WARN : NOTE, 0, 0, z, 0, 0);
                else if (lived && d[q + HBDraft.Z_AIRING] < 5) Add(m, found, STILL_AIR, NOTE, id, 0, z, d[q + HBDraft.Z_AIRING], windows);
                if ((use == HBSchema.USE_BEDROOM || use == HBSchema.USE_NURSERY) && d[q + HBDraft.Z_CO2] > 1200) Add(m, found, STUFFY, d[q + HBDraft.Z_CO2] > 2500 ? BAD : d[q + HBDraft.Z_CO2] > 1600 ? WARN : NOTE, m[i + HBDraft.ZI_BED], 0, z, d[q + HBDraft.Z_CO2], d[q + HBDraft.Z_NIGHT]);
            }
        }

        static void HouseAdvice(int[] s, int[] m, double[] d, int[] found)
        {
            bool chilly = Chilly(s), flue = (m[HBDraft.M_PLACED] & 2) != 0;
            int inlet = -1, outlet = -1, glass = -1, fan = -1; double glassMost = 0.15;
            for (int k = 0; k < m[HBDraft.M_LINKS]; k++)
            {
                int l = HBDraft.LI + k * HBDraft.LI_ROW, q = HBDraft.LD + k * HBDraft.LD_ROW, kind = m[l + HBDraft.LI_KIND], a = m[l + HBDraft.LI_A], b = m[l + HBDraft.LI_B], id = m[l + HBDraft.LI_ID];
                bool outer = a == 0 || b == 0;
                if (kind == HBDraft.L_WINDOW && outer)
                {
                    double air = a == 0 ? d[q + HBDraft.L_AIR] : -d[q + HBDraft.L_AIR];
                    if (air > 0 && (inlet < 0 || air > System.Math.Abs(d[HBDraft.LD + inlet * HBDraft.LD_ROW + HBDraft.L_AIR]))) inlet = k;
                    if (air < 0 && (outlet < 0 || -air > System.Math.Abs(d[HBDraft.LD + outlet * HBDraft.LD_ROW + HBDraft.L_AIR]))) outlet = k;
                    double v = m[l + HBDraft.LI_OPEN] == 1 || d[q + HBDraft.L_WARMED] == 1 ? 0 : 0.055 * System.Math.Sqrt(System.Math.Max(0, d[q + HBDraft.L_GLASS] * d[q + HBDraft.L_H]));
                    if (v > glassMost) { glassMost = v; glass = k; }
                }
                if (kind == HBSchema.OP_ENTRY && outer && chilly)
                {
                    int z = a + b, use = m[HBDraft.ZI + z * HBDraft.ZI_ROW + HBDraft.ZI_USE]; bool stairs = false;
                    for (int j = 0; j < m[HBDraft.M_LINKS]; j++) if (m[HBDraft.LI + j * HBDraft.LI_ROW] == HBDraft.L_HOLE && m[HBDraft.LI + j * HBDraft.LI_ROW + HBDraft.LI_A] == z) stairs = true;
                    if (Lived(use, d[HBDraft.Row(z) + HBDraft.Z_AREA]) || stairs) Add(m, found, ENTRY_LIVING, NOTE, id, 0, z, d[HBDraft.Row(z) + HBDraft.Z_AREA], 0);
                    else Add(m, found, GOOD_LOBBY, GOOD, id, 0, z, 0, 0);
                }
                if (kind == HBDraft.L_HOLE && chilly && d[q + HBDraft.L_AB] > 100) Add(m, found, STAIR_CHIMNEY, d[q + HBDraft.L_AB] > 300 ? WARN : NOTE, id, 0, a, d[q + HBDraft.L_AB], d[HBDraft.Row(b) + HBDraft.Z_T] - d[HBDraft.Row(a) + HBDraft.Z_T]);
                if (kind == HBDraft.L_FAN && (fan < 0 || d[HBDraft.Row(a) + HBDraft.Z_SUCK] < d[HBDraft.Row(m[HBDraft.LI + fan * HBDraft.LI_ROW + HBDraft.LI_A]) + HBDraft.Z_SUCK])) fan = k;
                if (kind == HBDraft.L_FLUE)
                {
                    flue = true;
                    if (m[l + HBDraft.LI_OPEN] == 1 && d[q + HBDraft.L_BA] > 1) Add(m, found, SMOKE_BACK, BAD, id, 0, a, d[q + HBDraft.L_BA], 0);
                }
            }
            if (fan >= 0)
            {
                int l = HBDraft.LI + fan * HBDraft.LI_ROW, z = m[l + HBDraft.LI_A]; double suck = -d[HBDraft.Row(z) + HBDraft.Z_SUCK];
                if (suck > (flue ? 5 : 15)) Add(m, found, NO_MAKEUP, flue ? BAD : suck > 30 ? WARN : NOTE, m[l + HBDraft.LI_ID], 0, z, suck, 0);
            }
            if (glass >= 0 && chilly) { int l = HBDraft.LI + glass * HBDraft.LI_ROW; Add(m, found, COLD_GLASS, NOTE, m[l + HBDraft.LI_ID], 0, m[l + HBDraft.LI_A] + m[l + HBDraft.LI_B], glassMost, 0); }
            if (d[HBDraft.H_ACH50] > 5) Add(m, found, LEAKY, d[HBDraft.H_ACH50] > 10 ? WARN : NOTE, 0, 0, 0, d[HBDraft.H_ACH50], 0);
            if (m[HBDraft.M_BARE] * (double)m[HBDraft.M_SIZE] * m[HBDraft.M_SIZE] > 6000000) Add(m, found, NOT_CLOSED, NOTE, 0, 0, 0, m[HBDraft.M_BARE] * (double)m[HBDraft.M_SIZE] * m[HBDraft.M_SIZE] * 0.000001, 0);
            if (inlet >= 0 && outlet >= 0 && d[HBDraft.H_AIRING] >= 8)
            {
                int l = HBDraft.LI + inlet * HBDraft.LI_ROW;
                Add(m, found, GOOD_CROSS, GOOD, m[l + HBDraft.LI_ID], m[HBDraft.LI + outlet * HBDraft.LI_ROW + HBDraft.LI_ID], m[l + HBDraft.LI_A] + m[l + HBDraft.LI_B], d[HBDraft.H_AIRING], 0);
            }
            else if (inlet >= 0 || outlet >= 0) Add(m, found, NO_CROSS, WARN, m[HBDraft.LI + (inlet >= 0 ? inlet : outlet) * HBDraft.LI_ROW + HBDraft.LI_ID], 0, 0, d[HBDraft.H_AIRING], 0);
            bool calm = chilly;
            for (int i = 0; i < m[HBDraft.M_FOUND]; i++) if (found[i * FSTRIDE] == BED_DRAUGHT || found[i * FSTRIDE] == SEAT_DRAUGHT) calm = false;
            if (calm) Add(m, found, GOOD_CALM, GOOD, 0, 0, 0, 0, 0);
        }

        /// What was found, in a few words. The host puts the room and the number next to it, see Unit.
        public static string Text(int rule)
        {
            switch (rule)
            {
                case BED_DRAUGHT: return "The bed stands in a draught";
                case SEAT_DRAUGHT: return "People sit in a draught here";
                case COLD_ROOM: return "This room stays cold";
                case STILL_AIR: return "Air hardly moves here, even with the windows open";
                case NO_CROSS: return "Open windows do not blow the house through";
                case STUFFY: return "Stuffy by morning with the door shut";
                case STAIR_CHIMNEY: return "The stair works like a chimney";
                case ENTRY_LIVING: return "The front door lets the cold straight in";
                case HEATER_FAR: return "The radiator is not under the cold window";
                case NO_MAKEUP: return "The fan pulls more than the house lets in";
                case SMOKE_BACK: return "Air comes down the chimney";
                case COLD_GLASS: return "Cold air slides down this window";
                case NO_WINDOW: return "No window in this room";
                case NOT_CLOSED: return "Part of the floor has no walls round it";
                case LEAKY: return "The house is leaky";
                case HOT_ROOM: return "This room gets hot";
                case GOOD_CROSS: return "Open windows blow the house through";
                case GOOD_HEATER: return "The radiator stops the cold air from the window";
                case GOOD_LOBBY: return "The front door has a hall of its own";
                case GOOD_CALM: return "No bed or seat stands in a draught";
                default: return "";
            }
        }

        /// What to do about it.
        public static string Fix(int rule)
        {
            switch (rule)
            {
                case BED_DRAUGHT: return "Move the bed out of the stream, away from the window or door, or put a radiator under the window.";
                case SEAT_DRAUGHT: return "Move it out of the stream, shut the door it comes from, or warm the window from below.";
                case COLD_ROOM: return "Give the room a heater of its own, a smaller window or better insulation.";
                case STILL_AIR: return "Add a window in another outer wall, or a door opposite the window.";
                case NO_CROSS: return "Put windows on opposite sides of the house, with doors between them.";
                case STUFFY: return "Leave the door ajar, add a grille over it, or give the room its own supply of fresh air.";
                case STAIR_CHIMNEY: return "Put a door at the foot or the head of the stair, and seal the ceiling upstairs first.";
                case ENTRY_LIVING: return "Wall off a small lobby: two doors, and only one of them open at a time.";
                case HEATER_FAR: return "Put it under the window: the warm air going up stops the cold air coming down.";
                case NO_MAKEUP: return "Add an air inlet near the fan, or open a window when it runs. With a fire or a gas furnace in the house, fumes can come back in.";
                case SMOKE_BACK: return "Do not light it like this. Shut the damper, or bring outdoor air to the fire.";
                case COLD_GLASS: return "Put a radiator under it, choose a lower window or better glass, and keep beds and seats a few steps away.";
                case NO_WINDOW: return "Add a window in an outer wall, or open the room to one that has a window.";
                case NOT_CLOSED: return "Close the walls if this is meant to be indoors. A porch is fine as it is.";
                case LEAKY: return "Seal the ceiling, the sills and the windows. It is the cheapest warmth there is.";
                case HOT_ROOM: return "Shade the windows to the south and west, or open windows on two sides at night.";
                case GOOD_CROSS: return "Air comes in at one window and leaves at another across the house.";
                case GOOD_LOBBY: return "Cold air stays there when somebody comes in.";
                default: return "";
            }
        }

        /// What the number of a finding is: 0 none, 1 percent who feel it, 2 temperature, 3 air changes an hour, 4 ppm, 5 m3/h, 6 m2, 7 m/s, 8 Pa.
        public static int Unit(int rule)
        {
            switch (rule)
            {
                case BED_DRAUGHT: case SEAT_DRAUGHT: return 1;
                case COLD_ROOM: case HOT_ROOM: return 2;
                case STILL_AIR: case NO_CROSS: case GOOD_CROSS: case LEAKY: return 3;
                case STUFFY: return 4;
                case STAIR_CHIMNEY: case SMOKE_BACK: return 5;
                case ENTRY_LIVING: case NOT_CLOSED: return 6;
                case HEATER_FAR: case COLD_GLASS: return 7;
                case NO_MAKEUP: return 8;
                default: return 0;
            }
        }
    }
}
