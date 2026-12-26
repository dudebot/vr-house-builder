namespace HouseBuilder
{
    /// Air and warmth in the whole house: where air comes in, moves and leaves, and how warm each room gets.
    /// A small multizone network, the idea behind CONTAM: every closed room is one well mixed body of air (a
    /// zone), every door, window, crack, stair hole and flue is a link, wind and warm air drive the flow.
    /// A sketch-level estimate: see docs/DRAFTS.md for the model, the numbers in it and what it leaves out.
    ///
    /// How: walls cut the links of a cell grid laid over all storeys, the pieces left are the rooms. Newton's
    /// method finds the pressures at which no room gains or loses air; then a heat balance gives temperatures,
    /// which change the pressures; the two take turns until nothing moves. Afterwards a few "what if" flows
    /// (fans on, all doors shut, everything open), the air inside each room (HBDraftAir) and the advice.
    ///
    /// Begin after an edit, then Step with a budget until it returns DONE.
    public static class HBDraft
    {
        // ---------- settings, s[] ----------
        public const int S_OUT = 0, S_IN = 1, S_COOL = 2,   // 0.1 degrees C: outdoors, heated to, cooled down to
            S_WIND = 3, S_FROM = 4, S_SHELTER = 5,          // 0.1 m/s at roof height; compass degrees it comes from; 0 open land, 1 some shelter, 2 sheltered
            S_MONTH = 6, S_HOUR = 7, S_SUN = 8, S_LAT = 9,  // sun time; percent of a clear sky; degrees north
            S_WINDOWS = 10, S_DOORS = 11,                   // 1 all open; doors: 1 all shut
            S_INSUL = 12, S_TIGHT = 13,                     // 0 poor .. 3 very good; tight 4 has no leaks at all, for tests
            S_HVAC = 14, S_FANS = 15, S_FIRE = 16,          // HV_*; hood and bath fans running; 0 damper shut, 1 open, 2 burning
            S_GAINS = 17, S_GROUND = 18, S_DESIGN = 19,     // percent of usual people and appliances; 0.1 degrees: soil, coldest day to size heating for
            S_LISTED = 20, S_LIST = 24, MAX_LISTED = 40;    // openings that are the other way round than S_WINDOWS, S_DOORS and "outer doors are shut" say
        public const int SETTINGS = 64;
        public const int HV_AUTO = 0, HV_OFF = 1, HV_HEAT = 2, HV_BOTH = 3; // auto: the heaters in the plan, or every room to its temperature if there are none

        // ---------- m[]: the job, zones, links, paths ----------
        public const int M_PHASE = 0, M_CURSOR = 1, M_SUB = 2, M_CODE = 3, M_NX = 4, M_NY = 5, M_OX = 6, M_OY = 7, M_SIZE = 8, M_LEVELS = 9, M_ZONES = 10, M_LINKS = 11, M_PATHS = 12,
            M_HEAD = 13, M_TAIL = 14, M_MODE = 15, M_NEWTON = 16, M_OUTER = 17, M_ACTIVE = 18, M_LINE = 19, M_STEPS = 20, M_FOUND = 21, M_SWEEP = 22, M_LIST = 23, M_PLACED = 24, M_STUCK = 25, M_BARE = 26, M_BIGGEST = 27, M_ROW = 28;
        public const int IDLE = 0, GRID = 1, WALLS = 2, FLOORS = 3, ROOMS = 4, SURFACES = 5, OPENINGS = 6, SLABS = 7, THINGS = 8, SUN = 9, FLOW = 10, HEAT = 11, AIR = 12, SPREAD = 13, JETS = 14, ADVICE = 15, DONE = 16;
        public const int OK = 0, NO_HOUSE = 1, TOO_BIG = 2; // TOO_BIG: some rooms or openings were left out

        public const int MAX_LEVELS = 8, MAX_ZONES = 80, MAX_LINKS = 640, MAX_PATHS = 3000, MAX_CELLS = 24576, CELL = 150;
        public const int LV = 32, LV_ROW = 4; // level: id, elevation, height, -
        public const int ZI = 64, ZI_ROW = 8; // zone 0 is outdoors
        public const int ZI_LEVEL = 0, ZI_USE = 1, ZI_CELLS = 2, ZI_STATE = 3, ZI_HEATED = 4, ZI_BATH = 5, ZI_CELL = 6, ZI_BED = 7; // level index, HBSchema.USE_*, .., .., .., has a bathroom fixture, a cell near its middle, a bed's id
        public const int LI = 704, LI_ROW = 8;
        public const int LI_KIND = 0, LI_ID = 1, LI_A = 2, LI_B = 3, LI_OPEN = 4, LI_X = 5, LI_Y = 6, LI_LEVEL = 7; // from zone a to zone b
        public const int PI = 5824, PI_ROW = 5; // MAX_LINKS * LI_ROW further on
        const int PI_A = 0, PI_B = 1, PI_LINK = 2, PI_WHEN = 3, PI_LAW = 4;
        public const int INTS = 20824;

        // kinds of links; the first five are HBSchema.OP_*
        public const int L_WINDOW = 3, L_CRACKS = 5, L_ROOF = 6, L_HOLE = 7, L_FAN = 8, L_FLUE = 9;
        const int ALWAYS = 0, INNER_OPEN = 1, INNER_SHUT = 2, OUTER_OPEN = 3, OUTER_SHUT = 4, FAN_ON = 5, FLUE_OPEN = 6, FLUE_SHUT = 7;
        const int ORIFICE = 0, CRACK = 1, FAN = 2;
        // the flows worked out one after the other: as set; fans on and all shut; a night with the inner doors shut; everything open
        public const int AS_SET = 0, FANS_ON = 1, NIGHT = 2, AIRING = 3;

        // ---------- d[]: numbers ----------
        public const int H_ACH = 0, H_VOLUME = 1, H_AREA = 2, H_HEATING = 3, H_COOLING = 4, H_FABRIC = 5, H_VENT = 6, H_SUN = 7, H_GAINS = 8, H_DESIGN = 9, H_ACH50 = 10, H_Q50 = 11, H_IMBALANCE = 12, H_ENERGY = 13, H_WINDPA = 14,
            H_LAST = 15, H_EASE = 16, H_PHI0 = 17, H_LO = 18, H_HI = 19, H_S = 20, H_WMAX = 21, H_TMIN = 22, H_TMAX = 23, H_WORST = 24, H_AIRING = 25;
        public const int ZD = 32, ZD_ROW = 32;
        public const int Z_AREA = 0, Z_SPACE = 1, Z_HEIGHT = 2, Z_ELEV = 3, Z_X = 4, Z_Y = 5, Z_T = 6, Z_P = 7, Z_SUN = 8, Z_GAIN = 9, Z_CAP = 10, Z_COLD = 11, Z_HEATING = 12, Z_FABRIC = 13, Z_VENT = 14, Z_FRESH = 15, Z_ACH = 16,
            Z_ROOF = 17, Z_GROUND = 18, Z_PEOPLE = 19, Z_NIGHT = 20, Z_CO2 = 21, Z_AIRING = 22, Z_SUCK = 23, Z_KEEP = 24, Z_LOAD = 25, Z_DR = 26, Z_SRC = 27, Z_OUT = 28, Z_MIXED = 29; // volume is Z_SPACE * Z_HEIGHT
        public const int LD = 2592, LD_ROW = 20;
        public const int L_AREA = 0, L_W = 1, L_H = 2, L_Z = 3, L_CP = 4, L_NX = 5, L_NY = 6, L_AB = 7, L_BA = 8, L_PART = 9, L_SPEED = 10, L_MIX = 11, L_WARMED = 12, L_GLASS = 13, L_AIR = 14, L_WALL = 15, L_BEAR = 16, L_NET = 17; // n points from a to b; flows m3/h; part: share of the opening with flow from a to b
        public const int PD = 15392, PD_ROW = 5;
        const int P_Z = 0, P_C = 1, P_DP = 2, P_FLOW = 3, P_RISE = 4;
        const int G = 30392;            // warmth through walls and slabs between zones, W/K
        const int MF = 36792;           // air from zone row to zone column, kg/s
        const int A = 43192;            // the equations being solved
        const int R = 49592, X = 49672; // right side, answer
        public const int DOUBLES = 49752;

        // ---------- c[]: cells ----------
        public const int C_ZONE = 0, C_BITS = 24576, C_LIST = 49152, CELLINTS = 73728; // zone: -1 nothing there, 0 outdoors
        public const int NO_RIGHT = 1, NO_UP = 2, HOLE = 4, SLAB = 8;
        const int UNSEEN = -2;

        // ---------- physics; where the numbers come from is in docs/DRAFTS.md ----------
        const double GRAVITY = 9.81, RHO = 1.2, CP = 1006;
        const double CD = 0.6, CD2RHO = 0.9295160030897801;     // 0.6 * sqrt(2 * 1.2)
        const double SOFT = 0.001;                             // Pa: below this flow goes straight with pressure, so Newton has a slope
        const double WINDOW_OPENS = 0.5, UNDERCUT = 0.01, GAP = 0.0015;
        const double FAN_STALL = 150;                          // Pa at which a fan moves nothing
        const double INNER_WALL = 2, INNER_SLAB = 1.5;         // W/m2K
        const double INNER_CRACK = 1;                          // m3/h per m2 at 50 Pa
        const double STIR = 0.05;                              // m/s through half of an open doorway in still air
        const int SLICES = 8;

        public static int[] NewSettings() { int[] s = new int[SETTINGS]; Winter(s); return s; }
        public static int[] NewInts() { return new int[INTS]; }
        public static double[] NewDoubles() { return new double[DOUBLES]; }
        public static int[] NewCells() { return new int[CELLINTS]; }

        /// A cold windy winter night: what heating is sized for, and when draughts hurt.
        public static void Winter(int[] s)
        {
            for (int i = 0; i < SETTINGS; i++) s[i] = 0;
            s[S_OUT] = -50; s[S_IN] = 205; s[S_COOL] = 260; s[S_WIND] = 40; s[S_FROM] = 300; s[S_SHELTER] = 1; s[S_MONTH] = 1; s[S_HOUR] = 22; s[S_SUN] = 60; s[S_LAT] = 40;
            s[S_INSUL] = 2; s[S_TIGHT] = 2; s[S_GAINS] = 50; s[S_GROUND] = 100; s[S_DESIGN] = -120;
        }

        /// The same house on a mild summer night with the windows open.
        public static void SummerNight(int[] s)
        {
            Winter(s);
            s[S_OUT] = 190; s[S_WIND] = 25; s[S_FROM] = 225; s[S_MONTH] = 7; s[S_HOUR] = 22; s[S_WINDOWS] = 1; s[S_HVAC] = HV_OFF; s[S_GROUND] = 150;
        }

        public static bool Listed(int[] s, int id) { for (int i = 0; i < s[S_LISTED]; i++) if (s[S_LIST + i] == id) return true; return false; }

        /// Whether an opening stands open under these settings.
        public static bool IsOpen(int[] s, int type, bool outer, int id)
        {
            if (type == HBSchema.OP_PASSAGE) return true;
            bool open = type == HBSchema.OP_WINDOW ? s[S_WINDOWS] == 1 : !outer && s[S_DOORS] == 0;
            return Listed(s, id) ? !open : open;
        }

        // U-values in W/m2K by insulation level
        public static double UWall(int level) { return level <= 0 ? 1.7 : level == 1 ? 0.6 : level == 2 ? 0.34 : 0.13; }
        public static double UWindow(int level) { return level <= 0 ? 5 : level == 1 ? 2.8 : level == 2 ? 1.7 : 0.8; }
        public static double UDoor(int level) { return level <= 0 ? 3 : level == 1 ? 2.2 : level == 2 ? 1.8 : 0.8; }
        public static double URoof(int level) { return level <= 0 ? 2 : level == 1 ? 0.35 : level == 2 ? 0.15 : 0.1; }
        public static double UGround(int level) { return level <= 0 ? 0.8 : level == 1 ? 0.5 : level == 2 ? 0.3 : 0.13; }
        static double Glass(int level) { return level <= 0 ? 0.6 : level == 1 ? 0.52 : 0.38; } // share of the sun that gets in, frame taken off
        // leaks at 50 Pa: m3/h per m2 of outer wall and roof, and per metre round windows and doors
        static double LeakArea(int tight) { return tight <= 0 ? 12 : tight == 1 ? 6 : tight == 2 ? 2.2 : tight == 3 ? 0.45 : 0; }
        static double LeakEdge(int tight) { return tight <= 0 ? 8 : tight == 1 ? 4 : tight == 2 ? 1.5 : tight == 3 ? 0.3 : 0; }

        // ---------- arithmetic every host does alike ----------
        /// x to the power 21/32 = 0.656, near the 0.65 usual for cracks, out of square roots.
        public static double Pow65(double x) { double a = System.Math.Sqrt(x), b = System.Math.Sqrt(System.Math.Sqrt(a)); return a * b * System.Math.Sqrt(System.Math.Sqrt(b)); }

        public static double Sin(double deg)
        {
            double v = deg - 360 * System.Math.Floor(deg / 360);
            if (v > 270) v -= 360; else if (v > 90) v = 180 - v;
            double x = v * 0.017453292519943295, q = x * x, term = x, sum = x;
            for (int k = 2; k < 18; k += 2) { term = -term * q / (k * (k + 1)); sum += term; }
            return sum;
        }

        public static double Cos(double deg) { return Sin(deg + 90); }

        /// Angle of a direction in degrees, 0 along +x, counter-clockwise, 0 to 360.
        public static double Angle(double y, double x)
        {
            double ax = System.Math.Abs(x), ay = System.Math.Abs(y), hi = System.Math.Max(ax, ay);
            if (hi == 0) return 0;
            double z = System.Math.Min(ax, ay) / hi, plus = 0;
            if (z > 0.41421356237309503) { z = (z - 1) / (z + 1); plus = 45; }
            double q = z * z, term = z, sum = z;
            for (int k = 3; k < 21; k += 2) { term = -term * q; sum += term / k; }
            double a = sum * 57.29577951308232 + plus;
            if (ay > ax) a = 90 - a;
            if (x < 0) a = 180 - a;
            if (y < 0) a = 360 - a;
            return a >= 360 ? a - 360 : a;
        }

        /// Wind pressure on a wall as a share of the wind's own, by the angle between the wind and the way the wall faces.
        public static double WallCp(int shelter, double off)
        {
            double a = System.Math.Abs(off - 360 * System.Math.Floor(off / 360));
            if (a > 180) a = 360 - a;
            int k = System.Math.Min(3, (int)(a / 45));
            double t = a / 45 - k;
            return CpAt(shelter, k) * (1 - t) + CpAt(shelter, k + 1) * t;
        }

        static double CpAt(int shelter, int k)
        {
            if (shelter <= 0) return k == 0 ? 0.7 : k == 1 ? 0.35 : k == 2 ? -0.5 : k == 3 ? -0.4 : -0.2;
            if (shelter == 1) return k == 0 ? 0.4 : k == 1 ? 0.1 : k == 2 ? -0.3 : k == 3 ? -0.35 : -0.2;
            return k == 0 ? 0.2 : k == 1 ? 0.05 : k == 2 ? -0.25 : k == 3 ? -0.3 : -0.25;
        }

        public static double Density(double celsius) { return 353.05 / (celsius + 273.15); }

        // ---------- the job ----------
        public static void Begin(int[] t, int[] s, int[] m, double[] d)
        {
            for (int i = 0; i < LI; i++) m[i] = 0;
            for (int i = 0; i < LD; i++) d[i] = 0;
            int end = HBStore.At(t[HBSchema.COUNT]), x0 = 0, y0 = 0, x1 = 0, y1 = 0, n = 0;
            bool any = false;
            int o = LowestLevel(t);
            while (o >= 0 && n < MAX_LEVELS)
            {
                int q = LV + n * LV_ROW;
                m[q] = t[o]; m[q + 1] = t[o + HBSchema.LV_ELEV]; m[q + 2] = t[o + HBSchema.LV_HEIGHT];
                n++;
                o = HBGeom.LevelAbove(t, t[o]);
            }
            for (o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
            {
                if (t[o + HBSchema.KIND] != HBSchema.K_WALL) continue;
                int lx = System.Math.Min(t[o + HBSchema.X0], t[o + HBSchema.X1]), hx = System.Math.Max(t[o + HBSchema.X0], t[o + HBSchema.X1]);
                int ly = System.Math.Min(t[o + HBSchema.Y0], t[o + HBSchema.Y1]), hy = System.Math.Max(t[o + HBSchema.Y0], t[o + HBSchema.Y1]);
                if (!any || lx < x0) x0 = lx;
                if (!any || ly < y0) y0 = ly;
                if (!any || hx > x1) x1 = hx;
                if (!any || hy > y1) y1 = hy;
                any = true;
            }
            if (!any || n == 0) { m[M_CODE] = NO_HOUSE; m[M_PHASE] = DONE; return; }
            int size = CELL, nx = 0, ny = 0;
            while (true)
            {
                nx = (x1 - x0) / size + 6; ny = (y1 - y0) / size + 6;
                if (nx < 2000 && ny < 2000 && nx * ny * n <= MAX_CELLS) break;
                size += 10;
            }
            m[M_NX] = nx; m[M_NY] = ny; m[M_SIZE] = size; m[M_LEVELS] = n;
            m[M_OX] = x0 - 2 * size - 7; m[M_OY] = y0 - 2 * size - 7; // 7 mm off, so walls on the usual grids never run through cell centres
            m[M_ZONES] = 1;
            d[ZD + Z_T] = s[S_OUT] * 0.1;
            d[H_WINDPA] = Dynamic(s[S_WIND] * 0.1);
            Next(m, GRID);
        }

        static int LowestLevel(int[] t) { int id = HBGeom.LowestLevel(t); return id > 0 ? HBStore.Find(t, id) : -1; }
        static double Dynamic(double speed) { return 0.5 * RHO * speed * speed; }
        public static void Next(int[] m, int phase) { m[M_PHASE] = phase; m[M_CURSOR] = 0; m[M_SUB] = 0; }
        public static int Row(int zone) { return ZD + zone * ZD_ROW; }
        public static int LevelIndex(int[] m, int id) { for (int i = 0; i < m[M_LEVELS]; i++) if (m[LV + i * LV_ROW] == id) return i; return -1; }

        /// Index in c[] and f[] of the cell at a place on a storey (an index, not an id), or -1.
        public static int CellAt(int[] m, int level, double x, double y)
        {
            if (level < 0 || m[M_NX] == 0) return -1;
            int ix = (int)System.Math.Floor((x - m[M_OX]) / m[M_SIZE]), iy = (int)System.Math.Floor((y - m[M_OY]) / m[M_SIZE]);
            if (ix < 0 || iy < 0 || ix >= m[M_NX] || iy >= m[M_NY]) return -1;
            return (level * m[M_NY] + iy) * m[M_NX] + ix;
        }

        /// Room at a place: 0 outdoors, -1 none.
        public static int ZoneAt(int[] m, int[] c, int level, double x, double y) { int i = CellAt(m, level, x, y); return i < 0 ? 0 : c[C_ZONE + i]; }

        /// Does up to about budget units of work, but always one piece, and returns the phase. f[] is for HBDraftAir, found[] for the advice.
        public static int Step(int[] t, int[] s, int[] m, double[] d, int[] c, double[] f, int[] found, int budget)
        {
            while (budget > 0 && m[M_PHASE] != DONE && m[M_PHASE] != IDLE)
            {
                int ph = m[M_PHASE], used;
                if (ph == GRID) used = StepGrid(m, c, budget);
                else if (ph == WALLS) used = StepWalls(t, m, c);
                else if (ph == FLOORS) used = StepFloors(t, m, c);
                else if (ph == ROOMS) used = StepRooms(m, d, c, budget);
                else if (ph == SURFACES) used = StepSurfaces(t, s, m, d, c);
                else if (ph == OPENINGS) used = StepOpenings(t, s, m, d, c);
                else if (ph == SLABS) used = StepSlabs(s, m, d, c, budget);
                else if (ph == THINGS) used = StepThings(t, s, m, d, c);
                else if (ph == SUN) used = StepSun(t, s, m, d);
                else if (ph == FLOW) used = StepFlow(s, m, d);
                else if (ph == HEAT) used = StepHeat(s, m, d);
                else if (ph == ADVICE) used = HBDraftAir.StepAdvice(t, s, m, d, c, f, found);
                else used = HBDraftAir.Step(t, s, m, d, c, f, budget);
                budget -= used;
                m[M_STEPS] = m[M_STEPS] + 1;
            }
            return m[M_PHASE];
        }

        // ---------- rooms ----------
        static int StepGrid(int[] m, int[] c, int budget)
        {
            int n = m[M_NX] * m[M_NY] * m[M_LEVELS], i = m[M_CURSOR], stop = System.Math.Min(n, i + budget), used = stop - i;
            for (; i < stop; i++) { c[C_ZONE + i] = UNSEEN; c[C_BITS + i] = 0; }
            m[M_CURSOR] = i;
            if (i >= n) { Next(m, WALLS); m[M_CURSOR] = HBSchema.HEADER; }
            return used + 1;
        }

        /// A low wall or a railing does not close a room.
        static bool Closes(int[] t, int o)
        {
            if (t[o + HBSchema.KIND] != HBSchema.K_WALL) return false;
            int l = HBStore.Find(t, t[o + HBSchema.LEVEL]);
            return l >= 0 && t[o + HBSchema.W_HEIGHT] * 4 >= t[l + HBSchema.LV_HEIGHT] * 3 && HBStore.WallLength(t, o) >= 1;
        }

        static int StepWalls(int[] t, int[] m, int[] c)
        {
            int o = m[M_CURSOR];
            if (o >= HBStore.At(t[HBSchema.COUNT])) { Next(m, FLOORS); m[M_CURSOR] = HBSchema.HEADER; return 1; }
            m[M_CURSOR] = o + HBSchema.STRIDE;
            if (!Closes(t, o)) return 1;
            int level = LevelIndex(m, t[o + HBSchema.LEVEL]);
            if (level < 0) return 1;
            double len = HBStore.WallLength(t, o), x = t[o + HBSchema.X0], y = t[o + HBSchema.Y0];
            double ux = (t[o + HBSchema.X1] - x) / len, uy = (t[o + HBSchema.Y1] - y) / len, e = t[o + HBSchema.W_THICK] * 0.5 + 5; // reach the face of a wall it butts against
            return Cut(m, c, level, x - ux * e, y - uy * e, x + ux * (len + e), y + uy * (len + e)) + 10;
        }

        // Shuts every link between cell centres that a line crosses.
        static int Cut(int[] m, int[] c, int level, double ax, double ay, double bx, double by)
        {
            int nx = m[M_NX], ny = m[M_NY], size = m[M_SIZE], hits = 0, at = C_BITS + level * nx * ny;
            double ox = m[M_OX] + size * 0.5, oy = m[M_OY] + size * 0.5;
            ax += 0.013; bx += 0.013; // plans are in whole mm: a hair to the side, and no line goes exactly through a centre
            double dx = bx - ax, dy = by - ay;
            int r0 = System.Math.Max(0, (int)System.Math.Ceiling((System.Math.Min(ay, by) - oy) / size)), r1 = System.Math.Min(ny - 1, (int)System.Math.Floor((System.Math.Max(ay, by) - oy) / size));
            if (dy != 0)
                for (int r = r0; r <= r1; r++)
                {
                    int q = (int)System.Math.Floor((ax + (oy + r * size - ay) / dy * dx - ox) / size);
                    if (q < 0 || q >= nx - 1) continue;
                    c[at + r * nx + q] = c[at + r * nx + q] | NO_RIGHT;
                    hits++;
                }
            int c0 = System.Math.Max(0, (int)System.Math.Ceiling((System.Math.Min(ax, bx) - ox) / size)), c1 = System.Math.Min(nx - 1, (int)System.Math.Floor((System.Math.Max(ax, bx) - ox) / size));
            if (dx != 0)
                for (int q = c0; q <= c1; q++)
                {
                    int r = (int)System.Math.Floor((ay + (ox + q * size - ax) / dx * dy - oy) / size);
                    if (r < 0 || r >= ny - 1) continue;
                    c[at + r * nx + q] = c[at + r * nx + q] | NO_UP;
                    hits++;
                }
            return hits;
        }

        static int StepFloors(int[] t, int[] m, int[] c)
        {
            int o = m[M_CURSOR];
            if (o >= HBStore.At(t[HBSchema.COUNT])) { Next(m, ROOMS); return 1; }
            m[M_CURSOR] = o + HBSchema.STRIDE;
            if (t[o + HBSchema.KIND] != HBSchema.K_FLOOR) return 1;
            int level = LevelIndex(m, t[o + HBSchema.LEVEL]);
            if (level < 0) return 1;
            int size = m[M_SIZE], nx = m[M_NX], bit = t[o + HBSchema.FL_TYPE] == HBSchema.FLOOR_VOID ? HOLE : SLAB, used = 5;
            for (int r = 0; r < m[M_NY]; r++)
            {
                double y = m[M_OY] + (r + 0.5) * size;
                if (y < t[o + HBSchema.Y0] || y > t[o + HBSchema.Y1]) continue;
                double left = HBGeom.FloorEdge(t, o, 0, y), right = HBGeom.FloorEdge(t, o, 1, y);
                int q0 = System.Math.Max(0, (int)System.Math.Ceiling((left - m[M_OX]) / size - 0.5)), q1 = System.Math.Min(nx - 1, (int)System.Math.Floor((right - m[M_OX]) / size - 0.5));
                int at = C_BITS + (level * m[M_NY] + r) * nx;
                for (int q = q0; q <= q1; q++) { c[at + q] = c[at + q] | bit; used++; }
            }
            return used;
        }

        // Fills from the corner of each storey first: that is outdoors. What is left hangs together in rooms.
        static int StepRooms(int[] m, double[] d, int[] c, int budget)
        {
            int nx = m[M_NX], per = nx * m[M_NY], level = m[M_SUB], head = m[M_HEAD], tail = m[M_TAIL], used = 0, z = m[M_LIST];
            int first = level * per, stop = first + per;
            while (used < budget)
            {
                if (head < tail)
                {
                    int i = c[C_LIST + head], x = i % nx, bits = c[C_BITS + i];
                    head++; used += 2;
                    if (x < nx - 1 && (bits & NO_RIGHT) == 0 && c[C_ZONE + i + 1] == UNSEEN) { c[C_ZONE + i + 1] = z; c[C_LIST + tail] = i + 1; tail++; }
                    if (x > 0 && (c[C_BITS + i - 1] & NO_RIGHT) == 0 && c[C_ZONE + i - 1] == UNSEEN) { c[C_ZONE + i - 1] = z; c[C_LIST + tail] = i - 1; tail++; }
                    if (i + nx < stop && (bits & NO_UP) == 0 && c[C_ZONE + i + nx] == UNSEEN) { c[C_ZONE + i + nx] = z; c[C_LIST + tail] = i + nx; tail++; }
                    if (i - nx >= first && (c[C_BITS + i - nx] & NO_UP) == 0 && c[C_ZONE + i - nx] == UNSEEN) { c[C_ZONE + i - nx] = z; c[C_LIST + tail] = i - nx; tail++; }
                    if (head == tail) { CloseRoom(m, d, c, z, level, tail); used += tail; head = 0; tail = 0; }
                    continue;
                }
                // look for the next cell nobody has reached
                int k = m[M_CURSOR];
                if (k == 0) { z = 0; k = first; }
                else
                {
                    while (k < stop && c[C_ZONE + k] != UNSEEN) { k++; used++; }
                    z = m[M_ZONES];
                }
                m[M_CURSOR] = k + 1;
                if (k >= stop)
                {
                    level++; m[M_SUB] = level; m[M_CURSOR] = 0; first += per; stop += per;
                    if (level < m[M_LEVELS]) continue;
                    int n = m[M_ZONES];
                    for (int i = 0; i < n * MAX_ZONES; i++) d[G + i] = 0;
                    Next(m, SURFACES); m[M_CURSOR] = HBSchema.HEADER; m[M_HEAD] = 0; m[M_TAIL] = 0; m[M_LIST] = 0;
                    return used + 1;
                }
                if (z >= MAX_ZONES) { z = -1; m[M_CODE] = TOO_BIG; }
                c[C_ZONE + k] = z; c[C_LIST] = k; head = 0; tail = 1; used++;
            }
            m[M_HEAD] = head; m[M_TAIL] = tail; m[M_LIST] = z;
            return used;
        }

        static void CloseRoom(int[] m, double[] d, int[] c, int z, int level, int n)
        {
            int nx = m[M_NX], per = nx * m[M_NY], size = m[M_SIZE];
            double cell = size * (double)size * 0.000001;
            if (z == 0) // floor with no walls round it: a porch, or a house still being built
            {
                for (int k = 0; k < n; k++) if ((c[C_BITS + c[C_LIST + k]] & (SLAB | HOLE)) == SLAB) m[M_BARE] = m[M_BARE] + 1;
                return;
            }
            if (z < 0) return;
            if (n * cell < 0.4) { for (int k = 0; k < n; k++) c[C_ZONE + c[C_LIST + k]] = -1; return; } // the gap between two walls
            int q = Row(z), w = ZI + z * ZI_ROW, l = LV + level * LV_ROW, solid = 0;
            double sx = 0, sy = 0;
            for (int i = 0; i < ZD_ROW; i++) d[q + i] = 0;
            for (int i = 0; i < ZI_ROW; i++) m[w + i] = 0;
            for (int k = 0; k < n; k++) { int i = c[C_LIST + k]; sx += i % nx; sy += (i - level * per) / nx; if ((c[C_BITS + i] & HOLE) == 0) solid++; }
            sx = sx / n; sy = sy / n;
            double near = 0;
            for (int k = 0; k < n; k++) // the middle may lie outside an L, so the nearest cell to it
            {
                int i = c[C_LIST + k]; double ax = i % nx - sx, ay = (i - level * per) / nx - sy, far = ax * ax + ay * ay;
                if (k == 0 || far < near) { near = far; m[w + ZI_CELL] = i; }
            }
            m[w + ZI_LEVEL] = level; m[w + ZI_CELLS] = n;
            d[q + Z_SPACE] = n * cell; d[q + Z_AREA] = solid * cell; d[q + Z_HEIGHT] = m[l + 2] * 0.001; d[q + Z_ELEV] = m[l + 1] * 0.001;
            d[q + Z_X] = m[M_OX] + (m[w + ZI_CELL] % nx + 0.5) * size; d[q + Z_Y] = m[M_OY] + ((m[w + ZI_CELL] - level * per) / nx + 0.5) * size;
            d[H_VOLUME] = d[H_VOLUME] + n * cell * d[q + Z_HEIGHT]; d[H_AREA] = d[H_AREA] + solid * cell;
            if (n > m[M_BIGGEST]) m[M_BIGGEST] = n;
            m[M_ZONES] = z + 1;
        }

        // ---------- links ----------
        static int AddLink(int[] m, double[] d, int kind, int id, int a, int b, int level, double x, double y)
        {
            int k = m[M_LINKS];
            if (k >= MAX_LINKS) { m[M_CODE] = TOO_BIG; return -1; }
            m[M_LINKS] = k + 1;
            int l = LI + k * LI_ROW, q = LD + k * LD_ROW;
            m[l + LI_KIND] = kind; m[l + LI_ID] = id; m[l + LI_A] = a; m[l + LI_B] = b; m[l + LI_OPEN] = 0; m[l + LI_X] = HBGrid.Round(x); m[l + LI_Y] = HBGrid.Round(y); m[l + LI_LEVEL] = level;
            for (int i = 0; i < LD_ROW; i++) d[q + i] = 0;
            return k;
        }

        static void AddPath(int[] m, double[] d, int link, int when, int law, double z, double coefficient)
        {
            int k = m[M_PATHS];
            if (coefficient <= 0) return;
            if (k >= MAX_PATHS) { m[M_CODE] = TOO_BIG; return; }
            m[M_PATHS] = k + 1;
            int p = PI + k * PI_ROW, q = PD + k * PD_ROW, l = LI + link * LI_ROW;
            m[p + PI_A] = m[l + LI_A]; m[p + PI_B] = m[l + LI_B]; m[p + PI_LINK] = link; m[p + PI_WHEN] = when; m[p + PI_LAW] = law;
            d[q + P_Z] = z; d[q + P_C] = coefficient; d[q + P_DP] = 0; d[q + P_FLOW] = 0; d[q + P_RISE] = 0;
        }

        // kg/s at 1 Pa for a leak given in m3/h at 50 Pa
        static double CrackOf(double q50) { return q50 * RHO / 3600 / Pow65(50); }

        // Compass bearing a wall faces when its outward normal is x, y in the plan.
        static double Bearing(int[] t, double x, double y) { double a = 90 + t[HBSchema.NORTH] - Angle(y, x); return a - 360 * System.Math.Floor(a / 360); }

        static void Conduct(double[] d, int a, int b, double wk) { d[G + a * MAX_ZONES + b] = d[G + a * MAX_ZONES + b] + wk; d[G + b * MAX_ZONES + a] = d[G + b * MAX_ZONES + a] + wk; }

        // One wall per call: which rooms lie on its two sides, in pieces as long as a cell.
        static int StepSurfaces(int[] t, int[] s, int[] m, double[] d, int[] c)
        {
            int o = m[M_CURSOR];
            if (o >= HBStore.At(t[HBSchema.COUNT])) { Next(m, OPENINGS); m[M_CURSOR] = HBSchema.HEADER; return 1; }
            m[M_CURSOR] = o + HBSchema.STRIDE;
            if (!Closes(t, o)) return 1;
            int level = LevelIndex(m, t[o + HBSchema.LEVEL]), first = m[M_LINKS];
            if (level < 0) return 1;
            double len = HBStore.WallLength(t, o), x = t[o + HBSchema.X0], y = t[o + HBSchema.Y0], ux = (t[o + HBSchema.X1] - x) / len, uy = (t[o + HBSchema.Y1] - y) / len;
            double off = t[o + HBSchema.W_THICK] * 0.5 + m[M_SIZE] * 0.75, high = m[LV + level * LV_ROW + 2] * 0.001, elev = m[LV + level * LV_ROW + 1] * 0.001;
            int n = (int)System.Math.Ceiling(len / m[M_SIZE]);
            double piece = len / n * 0.001 * high;
            for (int k = 0; k < n; k++)
            {
                double at = (k + 0.5) * len / n, px = x + ux * at, py = y + uy * at;
                int a = ZoneAt(m, c, level, px - uy * off, py + ux * off), b = ZoneAt(m, c, level, px + uy * off, py - ux * off);
                if (a == b || a < 0 || b < 0) continue;
                Conduct(d, a, b, piece * (a == 0 || b == 0 ? UWall(s[S_INSUL]) : INNER_WALL));
                int link = first;
                while (link < m[M_LINKS] && !(m[LI + link * LI_ROW + LI_A] == a && m[LI + link * LI_ROW + LI_B] == b)) link++;
                if (link == m[M_LINKS])
                {
                    link = AddLink(m, d, L_CRACKS, t[o], a, b, level, px, py);
                    if (link < 0) return n;
                    Face(t, s, m, d, link, uy, -ux);
                }
                int q = LD + link * LD_ROW;
                d[q + L_AREA] = d[q + L_AREA] + piece;
            }
            for (int link = first; link < m[M_LINKS]; link++)
            {
                int l = LI + link * LI_ROW;
                bool outer = m[l + LI_A] == 0 || m[l + LI_B] == 0;
                double q50 = d[LD + link * LD_ROW + L_AREA] * (outer ? LeakArea(s[S_TIGHT]) : INNER_CRACK);
                if (outer) d[H_Q50] = d[H_Q50] + q50;
                // low and high, so that warm air can leave above while cold air comes in below
                AddPath(m, d, link, ALWAYS, CRACK, elev + high * 0.2, CrackOf(q50 * 0.5));
                AddPath(m, d, link, ALWAYS, CRACK, elev + high * 0.8, CrackOf(q50 * 0.5));
            }
            return n * 2 + 5;
        }

        // Normal, bearing and wind pressure share of a link in a wall. x, y point from a to b.
        static void Face(int[] t, int[] s, int[] m, double[] d, int link, double x, double y)
        {
            int l = LI + link * LI_ROW, q = LD + link * LD_ROW;
            d[q + L_NX] = x; d[q + L_NY] = y;
            if (m[l + LI_A] != 0 && m[l + LI_B] != 0) return;
            double bear = m[l + LI_B] == 0 ? Bearing(t, x, y) : Bearing(t, -x, -y);
            d[q + L_BEAR] = bear; d[q + L_CP] = WallCp(s[S_SHELTER], bear - s[S_FROM]);
        }

        static int StepOpenings(int[] t, int[] s, int[] m, double[] d, int[] c)
        {
            int o = m[M_CURSOR];
            if (o >= HBStore.At(t[HBSchema.COUNT])) { Next(m, SLABS); return 1; }
            m[M_CURSOR] = o + HBSchema.STRIDE;
            if (t[o + HBSchema.KIND] != HBSchema.K_OPENING) return 1;
            int w = HBStore.Find(t, t[o + HBSchema.O_WALL]);
            if (w < 0 || !Closes(t, w)) return 1;
            int level = LevelIndex(m, t[w + HBSchema.LEVEL]), type = t[o + HBSchema.O_TYPE];
            if (level < 0) return 1;
            double len = HBStore.WallLength(t, w), ux = (t[w + HBSchema.X1] - t[w + HBSchema.X0]) / len, uy = (t[w + HBSchema.Y1] - t[w + HBSchema.Y0]) / len;
            double mid = t[o + HBSchema.O_OFFSET] + t[o + HBSchema.O_WIDTH] * 0.5, x = t[w + HBSchema.X0] + ux * mid, y = t[w + HBSchema.Y0] + uy * mid, off = t[w + HBSchema.W_THICK] * 0.5 + m[M_SIZE] * 0.75;
            int a = ZoneAt(m, c, level, x - uy * off, y + ux * off), b = ZoneAt(m, c, level, x + uy * off, y - ux * off);
            if (a == b || a < 0 || b < 0) return 10;
            int link = AddLink(m, d, type, t[o], a, b, level, x, y);
            if (link < 0) return 10;
            Face(t, s, m, d, link, uy, -ux);
            bool outer = a == 0 || b == 0;
            int l = LI + link * LI_ROW, q = LD + link * LD_ROW;
            double wide = t[o + HBSchema.O_WIDTH] * 0.001, high = t[o + HBSchema.O_HEIGHT] * 0.001, sill = m[LV + level * LV_ROW + 1] * 0.001 + t[o + HBSchema.O_SILL] * 0.001, area = wide * high;
            bool window = type == HBSchema.OP_WINDOW, passage = type == HBSchema.OP_PASSAGE;
            m[l + LI_OPEN] = IsOpen(s, type, outer, t[o]) ? 1 : 0;
            double free = window ? area * WINDOW_OPENS : area; // a sash opens half of the window
            d[q + L_AREA] = free; d[q + L_W] = wide; d[q + L_H] = high; d[q + L_Z] = sill; d[q + L_WALL] = area; d[q + L_GLASS] = UWindow(s[S_INSUL]) / 7.7; // see Finish
            if (outer) Conduct(d, a, b, area * System.Math.Max(0, (window ? UWindow(s[S_INSUL]) : passage ? 0 : UDoor(s[S_INSUL])) - UWall(s[S_INSUL])));
            // open: slices one above the other, so that air can go in below and out above at the same time
            for (int k = 0; k < SLICES; k++) AddPath(m, d, link, passage ? ALWAYS : outer ? OUTER_OPEN : INNER_OPEN, ORIFICE, sill + (k + 0.5) * high / SLICES, free / SLICES * CD2RHO);
            if (passage) return 30;
            if (outer)
            {
                double q50 = 2 * (wide + high) * LeakEdge(s[S_TIGHT]);
                d[H_Q50] = d[H_Q50] + q50;
                AddPath(m, d, link, OUTER_SHUT, CRACK, sill + high * 0.1, CrackOf(q50 * 0.5));
                AddPath(m, d, link, OUTER_SHUT, CRACK, sill + high * 0.9, CrackOf(q50 * 0.5));
            }
            else
            {
                AddPath(m, d, link, INNER_SHUT, ORIFICE, sill + 0.005, wide * UNDERCUT * CD2RHO);
                AddPath(m, d, link, INNER_SHUT, ORIFICE, sill + high * 0.7, (wide + 2 * high) * GAP * CD2RHO);
            }
            return 30;
        }

        // What lies above and below every cell: a room, a hole into one, the roof, the ground.
        static int StepSlabs(int[] s, int[] m, double[] d, int[] c, int budget)
        {
            int per = m[M_NX] * m[M_NY], n = per * m[M_LEVELS], i = m[M_CURSOR], stop = System.Math.Min(n, i + budget), used = stop - i;
            double cell = m[M_SIZE] * (double)m[M_SIZE] * 0.000001;
            for (; i < stop; i++)
            {
                int z = c[C_ZONE + i];
                if (z <= 0) continue;
                int level = i / per, q = Row(z), above = i + per < n ? c[C_ZONE + i + per] : 0;
                if (above == 0) { d[q + Z_ROOF] = d[q + Z_ROOF] + cell; Conduct(d, z, 0, cell * URoof(s[S_INSUL])); }
                if (level == 0) { d[q + Z_GROUND] = d[q + Z_GROUND] + cell * UGround(s[S_INSUL]); continue; }
                int below = c[C_ZONE + i - per];
                if (below < 0) continue;
                if (below == 0) { Conduct(d, z, 0, cell * UGround(s[S_INSUL])); continue; } // a floor over open air
                if ((c[C_BITS + i] & HOLE) == 0) { Conduct(d, z, below, cell * INNER_SLAB); continue; }
                int link = m[M_LIST] > 0 ? m[M_LIST] - 1 : -1;
                if (link < 0 || m[LI + link * LI_ROW + LI_A] != below || m[LI + link * LI_ROW + LI_B] != z)
                {
                    link = m[M_LINKS] - 1;
                    while (link >= 0 && !(m[LI + link * LI_ROW + LI_KIND] == L_HOLE && m[LI + link * LI_ROW + LI_A] == below && m[LI + link * LI_ROW + LI_B] == z)) link--;
                    if (link < 0) link = AddLink(m, d, L_HOLE, 0, below, z, level, 0, 0);
                    if (link < 0) continue;
                    m[M_LIST] = link + 1;
                }
                int l = LD + link * LD_ROW;
                d[l + L_AREA] = d[l + L_AREA] + cell;
                d[l + L_W] = d[l + L_W] + m[M_OX] + (i % m[M_NX] + 0.5) * m[M_SIZE]; d[l + L_H] = d[l + L_H] + m[M_OY] + ((i - level * per) / m[M_NX] + 0.5) * m[M_SIZE];
            }
            m[M_CURSOR] = i;
            if (i < n) return used + 1;
            for (int k = m[M_LINKS] - 1; k >= 0; k--)
            {
                int l = LI + k * LI_ROW, q = LD + k * LD_ROW;
                if (m[l + LI_KIND] != L_HOLE) continue;
                int count = HBGrid.Round(d[q + L_AREA] / cell);
                m[l + LI_X] = HBGrid.Round(d[q + L_W] / count); m[l + LI_Y] = HBGrid.Round(d[q + L_H] / count); m[l + LI_OPEN] = 1;
                d[q + L_W] = 0; d[q + L_H] = 0; d[q + L_Z] = m[LV + m[l + LI_LEVEL] * LV_ROW + 1] * 0.001;
                AddPath(m, d, k, ALWAYS, ORIFICE, d[q + L_Z], d[q + L_AREA] * CD2RHO);
            }
            for (int z = 1; z < m[M_ZONES]; z++)
            {
                double roof = d[Row(z) + Z_ROOF], q50 = roof * LeakArea(s[S_TIGHT]);
                if (roof <= 0) continue;
                int link = AddLink(m, d, L_ROOF, 0, z, 0, m[ZI + z * ZI_ROW + ZI_LEVEL], d[Row(z) + Z_X], d[Row(z) + Z_Y]);
                if (link < 0) break;
                d[LD + link * LD_ROW + L_AREA] = roof; d[H_Q50] = d[H_Q50] + q50;
                AddPath(m, d, link, ALWAYS, CRACK, d[Row(z) + Z_ELEV] + d[Row(z) + Z_HEIGHT], CrackOf(q50)); // the loft over it is taken to have the pressure of still air
            }
            Next(m, THINGS); m[M_CURSOR] = HBSchema.HEADER;
            return used + m[M_LINKS] + 1;
        }

        // Stairs, room tags, and what furniture tells: what a room is for, heaters, fans, flues.
        static int StepThings(int[] t, int[] s, int[] m, double[] d, int[] c)
        {
            int o = m[M_CURSOR];
            if (o >= HBStore.At(t[HBSchema.COUNT])) { EndThings(s, m, d); Next(m, SUN); return m[M_ZONES]; }
            m[M_CURSOR] = o + HBSchema.STRIDE;
            int kind = t[o + HBSchema.KIND], level = LevelIndex(m, t[o + HBSchema.LEVEL]);
            if (level < 0) return 1;
            double x = t[o + HBSchema.X0], y = t[o + HBSchema.Y0];
            if (kind == HBSchema.K_ROOM)
            {
                int in0 = ZoneAt(m, c, level, x, y);
                if (in0 > 0 && t[o + HBSchema.T_USE] != HBSchema.USE_ANY && (m[ZI + in0 * ZI_ROW + ZI_USE] < 100 || m[ZI + in0 * ZI_ROW + ZI_USE] >= 1000)) m[ZI + in0 * ZI_ROW + ZI_USE] = 100 + t[o + HBSchema.T_USE]; // the first tag counts, before any guess; see Guess
                return 5;
            }
            if (kind == HBSchema.K_STAIR)
            {
                double cos = HBStore.Cos(t[o + HBSchema.S_DIR]), sin = HBStore.Sin(t[o + HBSchema.S_DIR]), run = t[o + HBSchema.S_RUN];
                for (int k = m[M_LINKS] - 1; k >= 0; k--)
                {
                    int l = LI + k * LI_ROW;
                    if (m[l + LI_KIND] != L_HOLE || m[l + LI_LEVEL] != level + 1) continue;
                    double dx = m[l + LI_X] - x, dy = m[l + LI_Y] - y, along = dx * cos + dy * sin, side = dy * cos - dx * sin;
                    if (along > -500 && along < run + 500 && side > -1500 && side < 1500) m[l + LI_ID] = t[o];
                }
                int foot = ZoneAt(m, c, level, x - cos * 300, y - sin * 300);
                if (foot > 0) Guess(m, foot, HBSchema.USE_HALL, 20);
                return 10;
            }
            if (kind != HBSchema.K_FURNITURE) return 1;
            int z = ZoneAt(m, c, level, x, y), type = t[o + HBSchema.U_TYPE];
            if (z <= 0) return 2;
            int q = Row(z), i = ZI + z * ZI_ROW;
            if (type == HBSchema.FU_BED || type == HBSchema.FU_BUNK_BED || type == HBSchema.FU_CRIB)
            {
                Guess(m, z, type == HBSchema.FU_CRIB ? HBSchema.USE_NURSERY : HBSchema.USE_BEDROOM, 90);
                if (m[i + ZI_BED] == 0) m[i + ZI_BED] = t[o];
                d[q + Z_PEOPLE] = d[q + Z_PEOPLE] + (type == HBSchema.FU_BUNK_BED || type == HBSchema.FU_BED && t[o + HBSchema.U_W] >= 1350 ? 2 : 1);
            }
            else if (type == HBSchema.FU_TOILET || type == HBSchema.FU_BATH || type == HBSchema.FU_SHOWER)
            {
                Guess(m, z, HBSchema.USE_BATHROOM, 80);
                if (m[i + ZI_BATH] == 0) { m[i + ZI_BATH] = 1; Fan(t, m, d, o, z, level, 90); }
            }
            else if (type == HBSchema.FU_STOVE) Guess(m, z, HBSchema.USE_KITCHEN, 70);
            else if (type == HBSchema.FU_RANGE_HOOD) Fan(t, m, d, o, z, level, 350);
            else if (type == HBSchema.FU_CAR) Guess(m, z, HBSchema.USE_GARAGE, 95);
            else if (type == HBSchema.FU_SOFA || type == HBSchema.FU_SECTIONAL || type == HBSchema.FU_TV) Guess(m, z, HBSchema.USE_LIVING, 60);
            else if (type == HBSchema.FU_WASHER || type == HBSchema.FU_WATER_HEATER) Guess(m, z, HBSchema.USE_UTILITY, 50);
            else if (type == HBSchema.FU_TABLE) Guess(m, z, HBSchema.USE_DINING, 40);
            else if (type == HBSchema.FU_DESK) Guess(m, z, HBSchema.USE_STUDY, 45);
            else if (type == HBSchema.FU_RADIATOR)
            {
                d[q + Z_CAP] = d[q + Z_CAP] + t[o + HBSchema.U_W] * 0.001 * t[o + HBSchema.U_H] * 0.002 * 1000;
                m[M_PLACED] = m[M_PLACED] | 1;
                for (int k = 0; k < m[M_LINKS]; k++) // warm air going up in front of a window stops the cold air coming down
                {
                    int l = LI + k * LI_ROW;
                    if (m[l + LI_KIND] != L_WINDOW || m[l + LI_LEVEL] != level || m[l + LI_A] != z && m[l + LI_B] != z) continue;
                    double dx = m[l + LI_X] - x, dy = m[l + LI_Y] - y, reach = 500 + d[LD + k * LD_ROW + L_W] * 500;
                    if (dx * dx + dy * dy < reach * reach) d[LD + k * LD_ROW + L_WARMED] = 1;
                }
                return 20;
            }
            else if (type == HBSchema.FU_FURNACE) m[M_PLACED] = m[M_PLACED] | 2;
            else if (type == HBSchema.FU_HEAT_PUMP) m[M_PLACED] = m[M_PLACED] | 4;
            else if (type == HBSchema.FU_FIREPLACE)
            {
                Guess(m, z, HBSchema.USE_LIVING, 30);
                if (s[S_FIRE] == 2) d[q + Z_CAP] = d[q + Z_CAP] + 4000;
                int link = AddLink(m, d, L_FLUE, t[o], z, 0, level, x, y);
                if (link < 0) return 5;
                int top = LV + (m[M_LEVELS] - 1) * LV_ROW;
                double hearth = d[q + Z_ELEV] + 0.4, rise = (m[top + 1] + m[top + 2]) * 0.001 + 1.5 - hearth;
                d[LD + link * LD_ROW + L_AREA] = 0.05; d[LD + link * LD_ROW + L_Z] = hearth; d[LD + link * LD_ROW + L_CP] = -0.5; // the wind sucks at a chimney whichever way it blows
                m[LI + link * LI_ROW + LI_OPEN] = s[S_FIRE] > 0 ? 1 : 0;
                int p = m[M_PATHS];
                AddPath(m, d, link, FLUE_OPEN, ORIFICE, hearth, 0.05 * CD2RHO); // a 250 mm flue
                AddPath(m, d, link, FLUE_SHUT, ORIFICE, hearth, 0.003 * CD2RHO); // a damper never shuts tight
                for (; p < m[M_PATHS]; p++) d[PD + p * PD_ROW + P_RISE] = rise;
            }
            return 5;
        }

        // A guess is kept as 1000 + 100 * weight + use, a tag as 100 + use, until EndThings.
        static void Guess(int[] m, int z, int use, int weight)
        {
            int i = ZI + z * ZI_ROW + ZI_USE, now = m[i];
            if (now >= 100 && now < 200) return;
            if (weight > (now >= 1000 ? (now - 1000) / 100 : 0)) m[i] = 1000 + weight * 100 + use;
        }

        static void Fan(int[] t, int[] m, double[] d, int o, int z, int level, double flow)
        {
            int link = AddLink(m, d, L_FAN, t[o], z, 0, level, t[o + HBSchema.X0], t[o + HBSchema.Y0]);
            if (link >= 0) AddPath(m, d, link, FAN_ON, FAN, d[Row(z) + Z_ELEV] + 2, flow * RHO / 3600);
        }

        static void EndThings(int[] s, int[] m, double[] d)
        {
            int placed = m[M_PLACED], hvac = s[S_HVAC];
            if (hvac == HV_AUTO && placed == 0) hvac = HV_HEAT;
            double total = 0;
            for (int z = 1; z < m[M_ZONES]; z++)
            {
                int i = ZI + z * ZI_ROW, q = Row(z), use = m[i + ZI_USE];
                use = use >= 1000 ? (use - 1000) % 100 : use >= 100 ? use - 100 : 0;
                if (use == 0) use = d[q + Z_AREA] < 2.5 ? HBSchema.USE_CLOSET : 0;
                m[i + ZI_USE] = use;
                if ((use == HBSchema.USE_BEDROOM || use == HBSchema.USE_NURSERY) && d[q + Z_PEOPLE] == 0) d[q + Z_PEOPLE] = use == HBSchema.USE_BEDROOM ? 2 : 1;
                m[i + ZI_HEATED] = use != HBSchema.USE_GARAGE && use != HBSchema.USE_CLOSET ? 1 : 0;
                d[q + Z_T] = m[i + ZI_HEATED] == 1 && hvac != HV_OFF ? s[S_IN] * 0.1 : (s[S_IN] + s[S_OUT]) * 0.05;
                d[q + Z_GAIN] = m[i + ZI_HEATED] * d[q + Z_AREA] * 5 * s[S_GAINS] * 0.01; // 5 W/m2 for people, light and appliances
                // what the room loses at 1 degree, walls and leaks: how a furnace shares its warmth out
                d[q + Z_LOAD] = m[i + ZI_HEATED] * (d[G + z * MAX_ZONES] + d[q + Z_GROUND] + 0.1 * d[q + Z_SPACE] * d[q + Z_HEIGHT]);
                total += d[q + Z_LOAD];
            }
            double shared = ((placed & 2) > 0 ? 15000 : 0) + ((placed & 4) > 0 ? 8000 : 0), cool = (placed & 4) > 0 ? 8000 : 0;
            for (int z = 1; z < m[M_ZONES]; z++)
            {
                int q = Row(z), heated = m[ZI + z * ZI_ROW + ZI_HEATED];
                double part = total > 0 ? d[q + Z_LOAD] / total : 0;
                if (hvac == HV_OFF) { d[q + Z_CAP] = 0; d[q + Z_COLD] = 0; }
                else if (hvac == HV_AUTO) { d[q + Z_CAP] = d[q + Z_CAP] + shared * part; d[q + Z_COLD] = cool * part; }
                else { d[q + Z_CAP] = heated * 1000000.0; d[q + Z_COLD] = hvac == HV_BOTH ? heated * 1000000.0 : 0; }
            }
        }

        // ---------- sun ----------
        /// Sun on an upright pane in W/m2 facing a compass bearing. Clear sky, by a curve that is about right.
        public static double SunOn(int month, double hour, double lat, double clear, double bearing)
        {
            double decl = month == 1 ? -20.9 : month == 2 ? -13 : month == 3 ? -2.4 : month == 4 ? 9.4 : month == 5 ? 18.8 : month == 6 ? 23.1 : month == 7 ? 21.2 : month == 8 ? 13.5 : month == 9 ? 2.2 : month == 10 ? -9.6 : month == 11 ? -18.9 : -23;
            double h = (hour - 12) * 15, up = Sin(lat) * Sin(decl) + Cos(lat) * Cos(decl) * Cos(h);
            if (up <= 0.02) return 0;
            double north = Cos(lat) * Sin(decl) - Sin(lat) * Cos(decl) * Cos(h), east = -Cos(decl) * Sin(h);
            double beam = 1000 * up / (up + 0.13), sky = 0.12 * beam, on = north * Cos(bearing) + east * Sin(bearing);
            double bright = beam * System.Math.Max(0, on) + 0.5 * sky + 0.1 * (beam * up + sky), grey = 75 * up;
            return clear * bright + (1 - clear) * grey;
        }

        static int StepSun(int[] t, int[] s, int[] m, double[] d)
        {
            for (int k = 0; k < m[M_LINKS]; k++)
            {
                int l = LI + k * LI_ROW, q = LD + k * LD_ROW, a = m[l + LI_A], b = m[l + LI_B];
                if (m[l + LI_KIND] != L_WINDOW || a != 0 && b != 0) continue;
                int z = Row(a + b);
                double w = d[q + L_WALL] * Glass(s[S_INSUL]) * SunOn(s[S_MONTH], s[S_HOUR], s[S_LAT], s[S_SUN] * 0.01, d[q + L_BEAR]);
                d[z + Z_SUN] = d[z + Z_SUN] + w; d[H_SUN] = d[H_SUN] + w;
            }
            double volume = System.Math.Max(1, d[H_VOLUME]), cold = (s[S_IN] - s[S_DESIGN]) * 0.1, load = 0;
            d[H_ACH50] = d[H_Q50] / volume;
            for (int z = 1; z < m[M_ZONES]; z++)
            {
                int q = Row(z);
                d[H_GAINS] = d[H_GAINS] + d[q + Z_GAIN];
                // garages and closets count as warm here: a simple upper figure
                load += d[G + z * MAX_ZONES] * cold + d[q + Z_GROUND] * (s[S_IN] - s[S_GROUND]) * 0.1;
            }
            d[H_DESIGN] = load + d[H_ACH50] / 20 * volume * RHO * CP / 3600 * cold; // leaks on a usual day are about a twentieth of those at 50 Pa
            d[H_EASE] = 1; d[H_LAST] = 1000;
            m[M_MODE] = AS_SET;
            Next(m, m[M_ZONES] > 1 ? FLOW : DONE);
            if (m[M_ZONES] <= 1) m[M_CODE] = NO_HOUSE;
            return m[M_LINKS] + 1;
        }

        // ---------- air: Newton on the pressures ----------
        static bool On(int[] s, int[] m, int p)
        {
            int when = m[p + PI_WHEN], mode = m[M_MODE];
            if (when == ALWAYS) return true;
            if (when == FAN_ON) return mode == FANS_ON || mode == AS_SET && s[S_FANS] == 1;
            bool open = m[LI + m[p + PI_LINK] * LI_ROW + LI_OPEN] == 1;
            if (when == FLUE_OPEN || when == FLUE_SHUT) { if (mode != AS_SET) open = false; return open == (when == FLUE_OPEN); }
            bool inner = when == INNER_OPEN || when == INNER_SHUT;
            if (mode == FANS_ON) { if (!inner) open = false; }
            else if (mode == NIGHT) { if (inner) open = false; }
            else if (mode == AIRING) open = inner || m[LI + m[p + PI_LINK] * LI_ROW + LI_KIND] == L_WINDOW;
            return open == (when == INNER_OPEN || when == OUTER_OPEN);
        }

        // Flow in kg/s at a pressure difference; Slope is its derivative.
        static double Flow(int law, double k, double dp)
        {
            if (law == FAN) return System.Math.Max(0, k * (1 + dp / FAN_STALL));
            double a = System.Math.Abs(dp);
            double v = law == CRACK ? (a < SOFT ? a * 10.746078283213178 : Pow65(a)) : (a < SOFT ? a * 31.622776601683793 : System.Math.Sqrt(a));
            return dp < 0 ? -k * v : k * v;
        }

        static double Slope(int law, double k, double dp)
        {
            if (law == FAN) return dp > -FAN_STALL ? k / FAN_STALL : 0;
            double a = System.Math.Abs(dp);
            if (law == CRACK) return k * (a < SOFT ? 10.746078283213178 : 0.65625 * Pow65(a) / a);
            return k * (a < SOFT ? 31.622776601683793 : 0.5 / System.Math.Sqrt(a));
        }

        // The pressure difference every path would see if all rooms had pressure 0 at height 0: weight of the air, and wind.
        static void Drive(int[] s, int[] m, double[] d)
        {
            int mode = m[M_MODE];
            double outer = d[ZD + Z_T], wind = mode == AIRING ? System.Math.Max(d[H_WINDPA], Dynamic(3)) : d[H_WINDPA], ro = Density(outer);
            for (int k = 0; k < m[M_PATHS]; k++)
            {
                int p = PI + k * PI_ROW, q = PD + k * PD_ROW, a = m[p + PI_A], b = m[p + PI_B];
                double ra = mode == AIRING ? ro : Density(d[Row(a) + Z_T]), rb = mode == AIRING ? ro : Density(d[Row(b) + Z_T]);
                double w = d[LD + m[p + PI_LINK] * LD_ROW + L_CP] * wind;
                double dp = (rb - ra) * GRAVITY * d[q + P_Z] + (a == 0 ? w : 0) - (b == 0 ? w : 0);
                if (d[q + P_RISE] > 0) dp += (ro - (s[S_FIRE] == 2 ? Density(120) : ra)) * GRAVITY * d[q + P_RISE];
                d[q + P_DP] = dp;
            }
        }

        // Sum over paths of flow times the change of its pressure difference: how the search for the best step sees the house.
        static double Along(int[] s, int[] m, double[] d, double step)
        {
            double sum = 0;
            for (int k = 0; k < m[M_PATHS]; k++)
            {
                int p = PI + k * PI_ROW, q = PD + k * PD_ROW, a = m[p + PI_A], b = m[p + PI_B];
                if (!On(s, m, p)) continue;
                double da = a == 0 ? 0 : d[X + a], db = b == 0 ? 0 : d[X + b];
                if (da == db) continue;
                sum += Flow(m[p + PI_LAW], d[q + P_C], d[Row(a) + Z_P] - d[Row(b) + Z_P] + d[q + P_DP] + step * (da - db)) * (da - db);
            }
            return sum;
        }

        // The flow in every path grows with its pressure difference, so the right pressures are the lowest point of
        // a bowl. Newton with a step chosen along its line cannot miss it.
        static int StepFlow(int[] s, int[] m, double[] d)
        {
            int n = m[M_ZONES], sub = m[M_SUB];
            if (sub == 0) { Drive(s, m, d); d[ZD + Z_P] = 0; m[M_NEWTON] = 0; m[M_SUB] = 1; return m[M_PATHS]; }
            if (sub == 1)
            {
                for (int i = 0; i < n; i++) { d[R + i] = 0; for (int j = 0; j < n; j++) d[A + i * MAX_ZONES + j] = 0; }
                for (int k = 0; k < m[M_PATHS]; k++)
                {
                    int p = PI + k * PI_ROW, q = PD + k * PD_ROW, a = m[p + PI_A], b = m[p + PI_B];
                    d[q + P_FLOW] = 0;
                    if (!On(s, m, p)) continue;
                    double dp = d[Row(a) + Z_P] - d[Row(b) + Z_P] + d[q + P_DP], v = Flow(m[p + PI_LAW], d[q + P_C], dp), g = Slope(m[p + PI_LAW], d[q + P_C], dp);
                    d[q + P_FLOW] = v;
                    d[R + a] = d[R + a] - v; d[R + b] = d[R + b] + v;
                    d[A + a * MAX_ZONES + a] = d[A + a * MAX_ZONES + a] + g; d[A + b * MAX_ZONES + b] = d[A + b * MAX_ZONES + b] + g;
                    d[A + a * MAX_ZONES + b] = d[A + a * MAX_ZONES + b] - g; d[A + b * MAX_ZONES + a] = d[A + b * MAX_ZONES + a] - g;
                }
                double worst = 0;
                for (int i = 1; i < n; i++) worst = System.Math.Max(worst, System.Math.Abs(d[R + i]));
                if (m[M_MODE] == AS_SET) d[H_IMBALANCE] = worst;
                m[M_NEWTON] = m[M_NEWTON] + 1;
                if (worst < 0.0000000001 || m[M_NEWTON] > 80) { if (worst >= 0.0000001) m[M_STUCK] = m[M_STUCK] + 1; Settle(s, m, d); return m[M_PATHS] * 2 + n * n; }
                for (int i = 1; i < n; i++) d[A + i * MAX_ZONES + i] = d[A + i * MAX_ZONES + i] + 0.000000001; // a room cut off from everything keeps its pressure
                m[M_SUB] = 2; m[M_ROW] = 1;
                return m[M_PATHS] * 2 + n * n;
            }
            if (sub == 2) { int used = Eliminate(m, d); if (m[M_ROW] >= n) m[M_SUB] = 3; return used; }
            if (sub == 3)
            {
                Substitute(m, d);
                d[H_PHI0] = Along(s, m, d, 0); d[H_LO] = 0; d[H_HI] = 1; d[H_S] = 1; m[M_LINE] = 0; m[M_SUB] = 4;
                return n * n + m[M_PATHS];
            }
            double at = d[H_S], phi = Along(s, m, d, at), goal = 0.3 * System.Math.Abs(d[H_PHI0]);
            m[M_LINE] = m[M_LINE] + 1;
            if (phi <= goal && (phi >= -goal || d[H_HI] == at && at >= 1) || m[M_LINE] > 40)
            {
                for (int i = 1; i < n; i++) d[Row(i) + Z_P] = d[Row(i) + Z_P] + at * d[X + i];
                m[M_SUB] = 1;
                return m[M_PATHS];
            }
            if (phi > 0) d[H_HI] = at; else d[H_LO] = at;
            d[H_S] = (d[H_LO] + d[H_HI]) * 0.5;
            return m[M_PATHS];
        }

        // Gauss without pivoting, one row per call: these equations have their weight on the diagonal.
        static int Eliminate(int[] m, double[] d)
        {
            int n = m[M_ZONES], i = m[M_ROW], ri = A + i * MAX_ZONES;
            for (int k = 1; k < i; k++)
            {
                int rk = A + k * MAX_ZONES;
                if (d[ri + k] == 0) continue;
                double w = d[ri + k] / d[rk + k];
                for (int j = k + 1; j < n; j++) d[ri + j] = d[ri + j] - w * d[rk + j];
                d[ri + k] = 0;
                d[R + i] = d[R + i] - w * d[R + k];
            }
            m[M_ROW] = i + 1;
            return i * n / 2 + 1;
        }

        static void Substitute(int[] m, double[] d)
        {
            int n = m[M_ZONES];
            for (int i = n - 1; i >= 1; i--)
            {
                double v = d[R + i];
                for (int j = i + 1; j < n; j++) v -= d[A + i * MAX_ZONES + j] * d[X + j];
                d[X + i] = v / d[A + i * MAX_ZONES + i];
            }
        }

        static void Move(double[] d, int from, int to, double kg) { d[MF + from * MAX_ZONES + to] = d[MF + from * MAX_ZONES + to] + kg; }
        /// Air from one zone to another, m3/h.
        public static double Between(double[] d, int from, int to) { return d[MF + from * MAX_ZONES + to] * 3600 / RHO; }
        /// Warmth that goes through walls and slabs between two zones at one degree, W/K.
        public static double Conducts(double[] d, int a, int b) { return d[G + a * MAX_ZONES + b]; }

        // The pressures are found. Adds up who sends how much air to whom, and says what comes next.
        static void Settle(int[] s, int[] m, double[] d)
        {
            int n = m[M_ZONES], mode = m[M_MODE];
            for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) d[MF + i * MAX_ZONES + j] = 0;
            for (int k = 0; k < m[M_LINKS]; k++) { int q = LD + k * LD_ROW; d[q + L_NET] = 0; d[q + L_MIX] = 0; if (mode == AS_SET) { d[q + L_AB] = 0; d[q + L_BA] = 0; d[q + L_PART] = 0; } }
            for (int k = 0; k < m[M_PATHS]; k++)
            {
                int p = PI + k * PI_ROW, a = m[p + PI_A], b = m[p + PI_B], q = LD + m[p + PI_LINK] * LD_ROW;
                double v = d[PD + k * PD_ROW + P_FLOW];
                if (v > 0) Move(d, a, b, v); else if (v < 0) Move(d, b, a, -v);
                d[q + L_NET] = d[q + L_NET] + v; d[q + L_MIX] = d[q + L_MIX] + System.Math.Abs(v);
                if (mode != AS_SET) continue;
                if (v > 0) { d[q + L_AB] = d[q + L_AB] + v; d[q + L_PART] = d[q + L_PART] + 1.0 / SLICES; } else d[q + L_BA] = d[q + L_BA] - v;
            }
            for (int z = 1; z < n; z++) d[Row(z) + Z_MIXED] = 0;
            for (int k = 0; k < m[M_LINKS]; k++) Mix(s, m, d, k);
            if (mode == AS_SET) { Next(m, HEAT); m[M_ACTIVE] = 0; return; }
            for (int z = 1; z < n; z++)
            {
                int q = Row(z);
                double all = -d[q + Z_MIXED], volume = d[q + Z_SPACE] * d[q + Z_HEIGHT];
                for (int j = 0; j < n; j++) all += d[MF + j * MAX_ZONES + z];
                double ach = all * 3600 / RHO / volume;
                if (mode == FANS_ON) d[q + Z_SUCK] = d[q + Z_P] - (Density(d[q + Z_T]) - Density(d[ZD + Z_T])) * GRAVITY * (d[q + Z_ELEV] + 0.4);
                else if (mode == NIGHT) d[q + Z_NIGHT] = ach;
                else { d[q + Z_AIRING] = ach; d[H_AIRING] = d[H_AIRING] + d[MF + z] * 3600 / RHO / d[H_VOLUME]; }
            }
            if (mode == NIGHT) Breath(m, d);
            if (mode == AIRING)
            {
                for (int k = 0; k < m[M_LINKS]; k++) d[LD + k * LD_ROW + L_AIR] = d[LD + k * LD_ROW + L_NET] * 3600 / RHO;
                for (int z = 1; z < n; z++) d[Row(z) + Z_P] = d[Row(z) + Z_KEEP];
                Finish(m, d); Next(m, AIR); return;
            }
            m[M_MODE] = mode + 1; Next(m, FLOW);
        }

        // Air that goes both ways at once where the network sees none: gusts at an open window (de Gids and Phaff),
        // cold air sinking through a stair hole while warm air rises (Epstein).
        static void Mix(int[] s, int[] m, double[] d, int k)
        {
            int l = LI + k * LI_ROW, q = LD + k * LD_ROW, kind = m[l + LI_KIND], a = m[l + LI_A], b = m[l + LI_B], mode = m[M_MODE];
            double through = d[q + L_MIX], net = System.Math.Abs(d[q + L_NET]), more = 0;
            d[q + L_MIX] = 0;
            if (kind == L_HOLE && mode != AIRING)
            {
                double ta = d[Row(a) + Z_T], tb = d[Row(b) + Z_T];
                if (ta <= tb) return;
                double wide = 1.1283791670955126 * System.Math.Sqrt(d[q + L_AREA]);
                more = System.Math.Max(0, 0.055 * wide * wide * System.Math.Sqrt(GRAVITY * wide * (ta - tb) / (ta + 273.15)) * RHO - net);
            }
            else if (a != 0 && b != 0)
            {
                // people, lamps and sun always stir a little air through an open doorway. It carries warmth and smells but is no draught, so it is left out of the flows shown
                if (kind > 4 || kind != HBSchema.OP_PASSAGE && (m[l + LI_OPEN] == 0 || mode == NIGHT)) return;
                more = System.Math.Max(0, 0.5 * d[q + L_AREA] * STIR * RHO - net);
                Move(d, a, b, more); Move(d, b, a, more);
                d[Row(a) + Z_MIXED] = d[Row(a) + Z_MIXED] + more; d[Row(b) + Z_MIXED] = d[Row(b) + Z_MIXED] + more;
                return;
            }
            else if (kind <= 4 && (a == 0 || b == 0) && (mode == AS_SET && m[l + LI_OPEN] == 1 || mode == AIRING && kind == L_WINDOW))
            {
                double wind2 = (mode == AIRING ? System.Math.Max(d[H_WINDPA], Dynamic(3)) : d[H_WINDPA]) / (0.5 * RHO), dt = mode == AIRING ? 0 : System.Math.Abs(d[Row(a) + Z_T] - d[Row(b) + Z_T]);
                double least = 0.5 * d[q + L_AREA] * System.Math.Sqrt(0.001 * wind2 + 0.0035 * d[q + L_H] * dt + 0.01) * RHO;
                more = System.Math.Max(0, least - (through + net) * 0.5); // (through + net) / 2 is the larger of in and out
            }
            if (more <= 0) return;
            Move(d, a, b, more); Move(d, b, a, more);
            d[q + L_MIX] = more;
            if (mode == AS_SET) { d[q + L_AB] = d[q + L_AB] + more; d[q + L_BA] = d[q + L_BA] + more; }
        }

        // ---------- warmth ----------
        // W the room gains at the temperatures in d[], heating not counted.
        static double Gain(int[] s, int[] m, double[] d, int z)
        {
            int q = Row(z);
            double t = d[q + Z_T], sum = d[q + Z_SUN] + d[q + Z_GAIN] + d[q + Z_GROUND] * (s[S_GROUND] * 0.1 - t);
            for (int j = 0; j < m[M_ZONES]; j++) if (j != z) sum += (d[G + z * MAX_ZONES + j] + CP * d[MF + j * MAX_ZONES + z]) * (d[Row(j) + Z_T] - t);
            return sum;
        }

        // Which rooms sit at their set temperature, which run their heater flat out, and which float: tried, solved, corrected.
        static int StepHeat(int[] s, int[] m, double[] d)
        {
            int n = m[M_ZONES], sub = m[M_SUB];
            if (sub == 0)
            {
                for (int z = 1; z < n; z++)
                {
                    int q = Row(z), r = A + z * MAX_ZONES, state = m[ZI + z * ZI_ROW + ZI_STATE];
                    for (int j = 1; j < n; j++) d[r + j] = 0;
                    if (m[M_ACTIVE] == 0) d[q + Z_KEEP] = d[q + Z_T];
                    if (state == 1 || state == 3) { d[r + z] = 1; d[R + z] = s[state == 1 ? S_IN : S_COOL] * 0.1; continue; }
                    double own = d[q + Z_GROUND], rhs = d[q + Z_SUN] + d[q + Z_GAIN] + d[q + Z_GROUND] * s[S_GROUND] * 0.1 + (state == 2 ? d[q + Z_CAP] : state == 4 ? -d[q + Z_COLD] : 0);
                    for (int j = 0; j < n; j++)
                    {
                        if (j == z) continue;
                        double g = d[G + z * MAX_ZONES + j] + CP * d[MF + j * MAX_ZONES + z];
                        own += g;
                        if (j == 0) rhs += g * d[ZD + Z_T]; else d[r + j] = -g;
                    }
                    if (own == 0) { own = 1; rhs = d[q + Z_T]; }
                    d[r + z] = own; d[R + z] = rhs;
                }
                m[M_SUB] = 1; m[M_ROW] = 1;
                return n * n;
            }
            if (sub == 1) { int used = Eliminate(m, d); if (m[M_ROW] >= n) m[M_SUB] = 2; return used; }
            Substitute(m, d);
            for (int z = 1; z < n; z++) d[Row(z) + Z_T] = d[X + z];
            bool again = false;
            for (int z = 1; z < n; z++)
            {
                int q = Row(z), i = ZI + z * ZI_ROW + ZI_STATE, state = m[i];
                double t = d[q + Z_T], low = s[S_IN] * 0.1, high = s[S_COOL] * 0.1, need = -Gain(s, m, d, z);
                if (state == 0) { if (d[q + Z_CAP] > 0 && t < low - 0.000001) state = 1; else if (d[q + Z_COLD] > 0 && t > high + 0.000001) state = 3; }
                else if (state == 1) { if (need < -0.0001) state = 0; else if (need > d[q + Z_CAP] + 0.0001) state = 2; }
                else if (state == 2) { if (t > low + 0.000001) state = 1; }
                else if (state == 3) { if (need > 0.0001) state = 0; else if (need < -d[q + Z_COLD] - 0.0001) state = 4; }
                else if (t < high - 0.000001) state = 3;
                if (state != m[i]) { m[i] = state; again = true; }
                d[q + Z_HEATING] = need;
            }
            m[M_ACTIVE] = m[M_ACTIVE] + 1;
            if (again && m[M_ACTIVE] < 30) { m[M_SUB] = 0; return n * n; }
            // temperatures for these flows are found; do they change the flows?
            double change = 0;
            for (int z = 1; z < n; z++) change = System.Math.Max(change, System.Math.Abs(d[Row(z) + Z_T] - d[Row(z) + Z_KEEP]));
            m[M_OUTER] = m[M_OUTER] + 1;
            if (change > d[H_LAST] * 0.8) d[H_EASE] = System.Math.Max(0.05, d[H_EASE] * 0.6); // going round in circles: smaller steps
            d[H_LAST] = change;
            if (change < 0.01 || m[M_OUTER] >= 60)
            {
                if (change >= 0.3) m[M_STUCK] = m[M_STUCK] + 1;
                Report(s, m, d);
                m[M_MODE] = FANS_ON; Next(m, FLOW);
                return n * n;
            }
            for (int z = 1; z < n; z++) { int q = Row(z); d[q + Z_T] = d[q + Z_KEEP] + d[H_EASE] * (d[q + Z_T] - d[q + Z_KEEP]); }
            Next(m, FLOW);
            return n * n;
        }

        // The numbers people read, for the house as it is set.
        static void Report(int[] s, int[] m, double[] d)
        {
            int n = m[M_ZONES];
            double fresh = 0, volume = d[H_VOLUME], energy = 0;
            for (int z = 1; z < n; z++)
            {
                int q = Row(z);
                double t = d[q + Z_T], all = -d[q + Z_MIXED], in0 = d[MF + z], out0 = d[MF + z * MAX_ZONES], room = d[q + Z_SPACE] * d[q + Z_HEIGHT];
                for (int j = 0; j < n; j++) all += d[MF + j * MAX_ZONES + z];
                d[q + Z_FRESH] = in0 * 3600 / RHO; d[q + Z_ACH] = all * 3600 / RHO / room; d[q + Z_OUT] = out0 * 3600 / RHO;
                d[q + Z_FABRIC] = d[G + z * MAX_ZONES] * (t - d[ZD + Z_T]) + d[q + Z_GROUND] * (t - s[S_GROUND] * 0.1);
                d[q + Z_VENT] = CP * in0 * (t - d[ZD + Z_T]);
                d[H_FABRIC] = d[H_FABRIC] + d[q + Z_FABRIC]; d[H_VENT] = d[H_VENT] + CP * out0 * (t - d[ZD + Z_T]);
                if (d[q + Z_HEATING] > 0) d[H_HEATING] = d[H_HEATING] + d[q + Z_HEATING]; else d[H_COOLING] = d[H_COOLING] - d[q + Z_HEATING];
                if (m[ZI + z * ZI_ROW + ZI_STATE] == 0) { energy = System.Math.Max(energy, System.Math.Abs(d[q + Z_HEATING])); d[q + Z_HEATING] = 0; } // a floating room needs nothing: what is left is the error
                if (z == 1 || t < d[H_TMIN]) d[H_TMIN] = t;
                if (z == 1 || t > d[H_TMAX]) d[H_TMAX] = t;
                fresh += in0 * 3600 / RHO;
                d[q + Z_KEEP] = d[q + Z_P];
            }
            d[H_ACH] = fresh / volume; d[H_ENERGY] = energy;
            for (int k = 0; k < m[M_LINKS]; k++)
            {
                int l = LI + k * LI_ROW, q = LD + k * LD_ROW;
                d[q + L_AB] = d[q + L_AB] * 3600 / RHO; d[q + L_BA] = d[q + L_BA] * 3600 / RHO;
                double area = d[q + L_AREA], part = d[q + L_PART];
                if (m[l + LI_OPEN] == 0 || area <= 0) continue;
                if (m[l + LI_KIND] > 4) part = d[q + L_AB] >= d[q + L_BA] ? 1 : 0;
                double ab = part > 0 ? d[q + L_AB] / 3600 / (area * part) : 0, ba = part < 1 ? d[q + L_BA] / 3600 / (area * (1 - part)) : 0;
                d[q + L_SPEED] = System.Math.Max(ab, ba);
                if (m[l + LI_KIND] <= 4 && d[q + L_SPEED] > d[H_WMAX]) d[H_WMAX] = d[q + L_SPEED];
            }
        }

        // Carbon dioxide after eight hours with every door shut, from the people in the beds: one long implicit step,
        // right for a room without any air and for one with plenty, a little low in between.
        static void Breath(int[] m, double[] d)
        {
            int n = m[M_ZONES];
            for (int z = 1; z < n; z++)
            {
                int r = A + z * MAX_ZONES;
                double own = d[Row(z) + Z_SPACE] * d[Row(z) + Z_HEIGHT] / 28800;
                for (int j = 0; j < n; j++) { if (j == z) continue; double v = d[MF + j * MAX_ZONES + z] / RHO; own += v; d[r + j] = -v; }
                d[r + z] = own; d[R + z] = d[Row(z) + Z_PEOPLE] * 12 / 3600 / 1000 * 1000000; // 12 litres an hour asleep; the answer is in ppm above outdoors
            }
            m[M_ROW] = 1;
            while (m[M_ROW] < n) Eliminate(m, d);
            Substitute(m, d);
            for (int z = 1; z < n; z++) d[Row(z) + Z_CO2] = 420 + d[X + z];
        }

        // After the last flow: how much colder the glass is than the room.
        static void Finish(int[] m, double[] d)
        {
            for (int k = 0; k < m[M_LINKS]; k++)
            {
                int l = LI + k * LI_ROW, a = m[l + LI_A], b = m[l + LI_B];
                if (m[l + LI_KIND] != L_WINDOW || a != 0 && b != 0) continue;
                d[LD + k * LD_ROW + L_GLASS] = (d[Row(a + b) + Z_T] - d[ZD + Z_T]) * d[LD + k * LD_ROW + L_GLASS];
            }
        }

        public static string Text(int code)
        {
            if (code == NO_HOUSE) return "No closed room yet. Close the outer walls, then air and warmth can be worked out.";
            if (code == TOO_BIG) return "This house is very large: some rooms or openings were left out.";
            return "";
        }

        public static string KindName(int kind)
        {
            switch (kind)
            {
                case HBSchema.OP_DOOR: return "Door";
                case HBSchema.OP_ENTRY: return "Front door";
                case HBSchema.OP_BACKDOOR: return "Back door";
                case HBSchema.OP_WINDOW: return "Window";
                case HBSchema.OP_PASSAGE: return "Open doorway";
                case L_CRACKS: return "Cracks in the wall";
                case L_ROOF: return "Cracks in the ceiling";
                case L_HOLE: return "Stair or opening in the floor";
                case L_FAN: return "Exhaust fan";
                default: return "Chimney";
            }
        }

        public static string UseName(int use)
        {
            switch (use)
            {
                case HBSchema.USE_BEDROOM: return "Bedroom";
                case HBSchema.USE_BATHROOM: return "Bathroom";
                case HBSchema.USE_KITCHEN: return "Kitchen";
                case HBSchema.USE_LIVING: return "Living room";
                case HBSchema.USE_DINING: return "Dining room";
                case HBSchema.USE_STUDY: return "Study";
                case HBSchema.USE_UTILITY: return "Utility room";
                case HBSchema.USE_HALL: return "Hall";
                case HBSchema.USE_CLOSET: return "Closet";
                case HBSchema.USE_GARAGE: return "Garage";
                case HBSchema.USE_NURSERY: return "Nursery";
                default: return "Room";
            }
        }
    }
}
