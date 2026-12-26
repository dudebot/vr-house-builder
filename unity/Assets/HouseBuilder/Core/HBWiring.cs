namespace HouseBuilder
{
    /// Measures the wiring and pipes that are drawn, by HBServices or by hand: how much cable each circuit takes, what it
    /// carries, breaker and wire, voltage drop, the wait for hot water, and what is missing. ROUGH FIGURES to learn from:
    /// loads are usual ones, not those of real appliances, and nothing here replaces an electrician or a plumber.
    ///
    /// Begin, then Step until it is not 0. w is the memory of HBServices (rooms and doors are found there), m from New.
    public static class HBWiring
    {
        // ---- results ----
        public const int CIRCUITS = 0, CABLE = 1, DRAWN = 2, BOXES = 3, SPLICES = 4, OUTLETS = 5, LIGHTS = 6, SWITCHES = 7, UNWIRED = 8, HOUSE_VA = 9, SERVICE_A = 10,
            COLD_PIPE = 11, HOT_PIPE = 12, DRAIN_PIPE = 13, VENT_PIPE = 14, WARNINGS = 15, TAPS = 16, AREA = 17, GFCI = 18, PANEL_ID = 19, LONGEST_WAIT = 20;
        // one row for each circuit number 0..99
        public const int CS = 20, C_CABLE = 0, C_DRAWN = 1, C_HOME = 2, C_FAR = 3, C_OUTLETS = 4, C_LIGHTS = 5, C_SWITCHES = 6, C_VA = 7, C_VOLTS = 8, C_AMPS = 9, C_BREAKER = 10, C_GAUGE = 11,
            C_DROP = 12, C_LOAD = 13, C_AFCI = 14, C_GFCI = 15, C_PIECE = 16, C_LINES = 17, C_SPLICES = 18, C_WET = 19;
        // C_HOME panel to the first box, C_FAR to the last, C_AMPS tenths, C_DROP tenths of a percent, C_LOAD percent of the breaker, C_PIECE the one appliance, see PieceType
        public const int WS = 6, W_CODE = 0, W_ID = 1, W_LEVEL = 2, W_X = 3, W_Y = 4, W_VALUE = 5, MAXW = 150;
        public const int NO_PANEL = 1, LOOSE_BOX = 2, NO_OUTLET = 3, FAR_WALL = 4, NO_LIGHT = 5, NO_SWITCH = 6, OVERLOAD = 7, LONG_RUN = 8, MANY = 9, SLOW_HOT = 10;
        // taps with hot water: the piece, mm of pipe from the heater, tenths of a second until it is warm
        public const int TS = 3, MAXT = 60;

        // ---- devices ----
        public const int DS = 6, D_REC = 0, D_CIRCUIT = 1, D_ROOM = 2, D_VA = 3, D_PIECE = 4, D_GFCI = 5, MAXD = 500;

        const int LMAX = 400, LS = 8, PMAX = 1000, PS = 8, EMAX = 1500, ES = 4, HOT_NET = 100;
        // scalars after the results
        const int PH = 24, I = 25, J = 26, NDEV = 27, NLINE = 28, NPT = 29, NEDGE = 30, NET = 31, ROOMS = 32, PANELX = 33, PANELY = 34, PANELZ = 35, HEATER = 36, STATE = 37, REV = 38, MORE = 40;
        const int CR = 48, WN = CR + 100 * CS, TP = WN + MAXW * WS, DV = TP + MAXT * TS, LN = DV + MAXD * DS, PT = LN + LMAX * LS, EG = PT + PMAX * PS, SIZE = EG + EMAX * ES;
        const int FAR = 1000000000;
        // a point: x, y, z, how far to the nearest box, how far from the start, ml of water on the way, lines that meet, box + 1
        const int P_NEAR = 3, P_DIST = 4, P_ML = 5, P_DEG = 6, P_BOX = 7;

        public static int[] New() { return new int[SIZE]; }

        public static void Begin(int[] t, int[] w, int[] m)
        {
            for (int i = 0; i < DV; i++) m[i] = 0;
            HBServices.Begin(t, w, HBServices.ELECTRIC, HBServices.LOOK);
            m[REV] = t[HBSchema.REVISION];
        }

        /// 0 not done yet, 1 done, 2 the house changed meanwhile.
        public static int Step(int[] t, int[] w, int[] m, int budget)
        {
            if (m[STATE] != 0) return m[STATE];
            if (m[REV] != t[HBSchema.REVISION]) { m[STATE] = 2; return 2; }
            if (m[PH] == 0)
            {
                int r = HBServices.Step(t, w, budget);
                if (r == HBServices.WORKING) return 0;
                m[ROOMS] = r == HBServices.READY ? HBServices.RoomCount(w) : 0;
                m[PH] = 1;
                return 0;
            }
            int used = 0;
            while (used < budget && m[STATE] == 0) used += Work(t, w, m);
            return m[STATE];
        }

        static int Next(int[] m, int phase) { m[PH] = phase; m[I] = 0; m[J] = 0; return 1; }

        static int Work(int[] t, int[] w, int[] m)
        {
            int ph = m[PH], i = m[I];
            if (ph == 1)
            {
                // devices, and how much pipe there is
                if (i >= t[HBSchema.COUNT]) { if (m[PANEL_ID] == 0 && m[NDEV] > 0) Warn(m, NO_PANEL, 0, 0, 0, 0, 0); return Next(m, 2); }
                m[I] = i + 1;
                return Read(t, w, m, HBStore.At(i));
            }
            if (ph == 2)
            {
                if (i >= t[HBSchema.COUNT]) { m[NET] = 0; return Next(m, 3); }
                m[I] = i + 1;
                return Appliance(t, m, HBStore.At(i));
            }
            if (ph == 3)
            {
                if (m[NET] > HOT_NET) return Next(m, 4);
                return Network(t, m);
            }
            if (ph == 4)
            {
                if (i >= m[NDEV]) return Next(m, 5);
                m[I] = i + 1;
                return Count(t, w, m, i);
            }
            if (ph == 5)
            {
                if (i >= 100) return Next(m, 6);
                m[I] = i + 1;
                return Schedule(m, i);
            }
            if (i < m[ROOMS] && m[NDEV] > 0) { m[I] = i + 1; return Room(t, w, m, i); }
            House(m);
            m[STATE] = 1;
            return 20;
        }

        static void Warn(int[] m, int code, int id, int level, int x, int y, int value)
        {
            if (m[WARNINGS] >= MAXW) return;
            int q = WN + m[WARNINGS] * WS;
            m[q] = code; m[q + 1] = id; m[q + 2] = level; m[q + 3] = x; m[q + 4] = y; m[q + 5] = value;
            m[WARNINGS] = m[WARNINGS] + 1;
        }

        // ---- the pieces of an electrical estimate ----

        /// What an appliance of this look takes, in VA; 0 when it needs nothing worth counting.
        public static int Takes(int type, int style)
        {
            int needs = HBCatalog.Needs(type, style);
            if ((needs & (HBCatalog.N_120 | HBCatalog.N_240)) == 0) return 0;
            bool big = (needs & HBCatalog.N_240) != 0;
            switch (type)
            {
                case HBSchema.FU_STOVE: return big ? 8000 : 100; // gas: only the lighter and the lamp
                case HBSchema.FU_DRYER: return 5000;
                case HBSchema.FU_WATER_HEATER: return big ? 4500 : 150;
                case HBSchema.FU_HEAT_PUMP: return 4000;
                case HBSchema.FU_FURNACE: return big ? 10000 : 600; // gas: only the fan
                case HBSchema.FU_RADIATOR: return 1500;
                case HBSchema.FU_MICROWAVE: return 1500;
                case HBSchema.FU_TREADMILL: return 1500;
                case HBSchema.FU_DISHWASHER: return 1200;
                case HBSchema.FU_WASHER: return big ? 5000 : 1200;
                case HBSchema.FU_FRIDGE: return 700;
                case HBSchema.FU_WORKBENCH: return 800;
                case HBSchema.FU_RANGE_HOOD: return 300;
                case HBSchema.FU_DESK: return 300;
                case HBSchema.FU_TV: return 200;
                default: return 0;
            }
        }
        public static int Volts(int type, int style) { return (HBCatalog.Needs(type, style) & HBCatalog.N_240) != 0 ? 240 : 120; }
        // a piece in one number, 0 for none
        static int Piece(int type, int style) { return 1 + type + 64 * style; }
        public static int PieceType(int piece) { return piece == 0 ? -1 : (piece - 1) % 64; }
        public static int PieceStyle(int piece) { return piece == 0 ? 0 : (piece - 1) / 64; }

        const int EACH_OUTLET = 180, EACH_LIGHT = 100;

        static int Gauge(int breaker) { return breaker <= 15 ? 14 : breaker <= 20 ? 12 : breaker <= 30 ? 10 : breaker <= 40 ? 8 : breaker <= 50 ? 6 : 4; }
        /// Copper, thousandths of an ohm for each metre of one wire.
        static double Ohms(int gauge) { return gauge == 14 ? 10.1 : gauge == 12 ? 6.33 : gauge == 10 ? 3.97 : gauge == 8 ? 2.51 : gauge == 6 ? 1.61 : 1.01; }

        static int Elevation(int[] t, int o) { int l = HBStore.Find(t, t[o + HBSchema.LEVEL]); return l < 0 ? 0 : t[l + HBSchema.LV_ELEV]; }

        static int Read(int[] t, int[] w, int[] m, int o)
        {
            int kind = t[o + HBSchema.KIND], type = t[o + HBSchema.R_TYPE];
            if (kind == HBSchema.K_PLUMBING)
            {
                double dx = t[o + HBSchema.R_X1] - t[o + HBSchema.X0], dy = t[o + HBSchema.R_Y1] - t[o + HBSchema.Y0], dz = t[o + HBSchema.R_Z1] - t[o + HBSchema.R_Z0];
                int to = type == HBSchema.PL_COLD ? COLD_PIPE : type == HBSchema.PL_HOT ? HOT_PIPE : type == HBSchema.PL_DRAIN ? DRAIN_PIPE : VENT_PIPE;
                m[to] = m[to] + HBGrid.Round(System.Math.Sqrt(dx * dx + dy * dy + dz * dz));
                return 6;
            }
            if (kind == HBSchema.K_FURNITURE && t[o + HBSchema.U_TYPE] == HBSchema.FU_WATER_HEATER && m[HEATER] == 0) m[HEATER] = o;
            if (kind != HBSchema.K_ELECTRICAL || type == HBSchema.EL_CABLE) return 2;
            if (m[NDEV] >= MAXD) return 2;
            int q = DV + m[NDEV] * DS;
            m[q + D_REC] = o; m[q + D_CIRCUIT] = -1; m[q + D_ROOM] = m[ROOMS] > 0 ? HBServices.DeviceRoom(w, m[NDEV]) : -1; m[q + D_VA] = 0; m[q + D_PIECE] = 0; m[q + D_GFCI] = 0;
            m[NDEV] = m[NDEV] + 1;
            if (type == HBSchema.EL_PANEL && m[PANEL_ID] == 0) { m[PANEL_ID] = t[o]; m[PANELX] = t[o + HBSchema.R_X1]; m[PANELY] = t[o + HBSchema.R_Y1]; m[PANELZ] = t[o + HBSchema.R_Z1] + Elevation(t, o); }
            return 6;
        }

        /// How far a point is from the outline of a piece, seen from above; 0 inside it.
        static double Off(int[] t, int o, double x, double y)
        {
            double c = HBStore.Cos(t[o + HBSchema.U_ROT]), s = HBStore.Sin(t[o + HBSchema.U_ROT]), dx = x - t[o + HBSchema.X0], dy = y - t[o + HBSchema.Y0];
            double a = System.Math.Max(0.0, System.Math.Abs(dx * c + dy * s) - t[o + HBSchema.U_D] * 0.5), b = System.Math.Max(0.0, System.Math.Abs(dy * c - dx * s) - t[o + HBSchema.U_W] * 0.5);
            return System.Math.Sqrt(a * a + b * b);
        }

        /// Gives an appliance to the outlet it is plugged into: the nearest one that has none yet. Marks outlets near water.
        static int Appliance(int[] t, int[] m, int o)
        {
            if (t[o + HBSchema.KIND] != HBSchema.K_FURNITURE) return 1;
            int type = t[o + HBSchema.U_TYPE], style = t[o + HBSchema.U_STYLE], va = Takes(type, style), best = -1;
            bool water = type == HBSchema.FU_SINK || (type == HBSchema.FU_ISLAND && (HBCatalog.Needs(type, style) & HBCatalog.N_DRAIN) != 0) || type == HBSchema.FU_SHOWER || type == HBSchema.FU_BATH;
            if (va == 0 && !water) return 2;
            double least = 1200;
            for (int d = 0; d < m[NDEV]; d++)
            {
                int q = DV + d * DS, r = m[q + D_REC];
                if (t[r + HBSchema.R_TYPE] != HBSchema.EL_OUTLET || t[r + HBSchema.LEVEL] != t[o + HBSchema.LEVEL]) continue;
                double off = Off(t, o, t[r + HBSchema.X0], t[r + HBSchema.Y0]);
                if (water) { if (off < 1829) m[q + D_GFCI] = 1; continue; }
                if (m[q + D_PIECE] != 0) continue;
                // an outlet at the height this one usually has comes first: the range's is low, the hood's high
                int z = t[r + HBSchema.R_Z0], want = HBProps.MountAt(t, o) > 0 ? HBProps.MountAt(t, o) + t[o + HBSchema.U_H] / 2 : type == HBSchema.FU_STOVE ? HBServices.Z_RANGE : type == HBSchema.FU_DISHWASHER || type == HBSchema.FU_DRYER || type == HBSchema.FU_FRIDGE ? HBServices.Z_OUTLET : type == HBSchema.FU_WASHER || type == HBSchema.FU_WATER_HEATER || type == HBSchema.FU_FURNACE || type == HBSchema.FU_MICROWAVE ? HBServices.Z_COUNTER : z;
                off += (z > want ? z - want : want - z) * 0.5;
                if (off < least) { least = off; best = d; }
            }
            if (water) return 5 + 4 * m[NDEV];
            if (best >= 0) { m[DV + best * DS + D_PIECE] = Piece(type, style); m[DV + best * DS + D_VA] = va; }
            else if (va >= 600 && m[NDEV] > 0 && m[ROOMS] > 0) Warn(m, NO_OUTLET, t[o], t[o + HBSchema.LEVEL], t[o + HBSchema.X0], t[o + HBSchema.Y0], type);
            return 5 + 6 * m[NDEV];
        }

        // ---- a circuit, or the hot water, as a net of lines ----

        static int Point(int[] m, int x, int y, int z)
        {
            for (int k = 0; k < m[NPT]; k++)
            {
                int p = PT + k * PS;
                double dx = m[p] - x, dy = m[p + 1] - y, dz = m[p + 2] - z;
                if (dx * dx + dy * dy + dz * dz < 25) return k;
            }
            if (m[NPT] >= PMAX) return 0;
            int q = PT + m[NPT] * PS;
            m[q] = x; m[q + 1] = y; m[q + 2] = z; m[q + P_NEAR] = FAR; m[q + P_DIST] = FAR; m[q + P_ML] = 0; m[q + P_DEG] = 0; m[q + P_BOX] = 0;
            m[NPT] = m[NPT] + 1;
            return m[NPT] - 1;
        }

        /// Where on a line (0..1) a point lies, or -1 when it is further than this from it.
        static double On(int[] m, int l, double x, double y, double z, double within)
        {
            int q = LN + l * LS;
            double ux = m[q + 3] - m[q], uy = m[q + 4] - m[q + 1], uz = m[q + 5] - m[q + 2], vx = x - m[q], vy = y - m[q + 1], vz = z - m[q + 2], l2 = ux * ux + uy * uy + uz * uz;
            if (l2 == 0) return -1;
            double k = (ux * vx + uy * vy + uz * vz) / l2;
            if (k < 0) k = 0;
            if (k > 1) k = 1;
            vx -= k * ux; vy -= k * uy; vz -= k * uz;
            return vx * vx + vy * vy + vz * vz <= within * within ? k : -1;
        }

        static int Network(int[] t, int[] m)
        {
            int net = m[NET], i = m[I], sub = m[J];
            if (sub == 0)
            {
                // its lines, 40 records at a time
                if (i == 0) { m[NLINE] = 0; m[NPT] = 0; m[NEDGE] = 0; }
                int end = System.Math.Min(t[HBSchema.COUNT], i + 40);
                for (; i < end; i++)
                {
                    int o = HBStore.At(i);
                    if (net == HOT_NET ? t[o + HBSchema.KIND] != HBSchema.K_PLUMBING || t[o + HBSchema.R_TYPE] != HBSchema.PL_HOT : t[o + HBSchema.KIND] != HBSchema.K_ELECTRICAL || t[o + HBSchema.R_TYPE] != HBSchema.EL_CABLE || t[o + HBSchema.R_SIZE] != net) continue;
                    if (m[NLINE] >= LMAX) continue;
                    int q = LN + m[NLINE] * LS, z = Elevation(t, o);
                    m[q] = t[o + HBSchema.X0]; m[q + 1] = t[o + HBSchema.Y0]; m[q + 2] = t[o + HBSchema.R_Z0] + z; m[q + 3] = t[o + HBSchema.R_X1]; m[q + 4] = t[o + HBSchema.R_Y1]; m[q + 5] = t[o + HBSchema.R_Z1] + z; m[q + 6] = t[o + HBSchema.R_SIZE];
                    m[NLINE] = m[NLINE] + 1;
                }
                m[I] = i;
                if (i >= t[HBSchema.COUNT]) { m[I] = 0; m[J] = 1; if (m[NLINE] == 0) { m[J] = 0; m[NET] = net + 1; } }
                return 60;
            }
            if (sub == 1)
            {
                // boxes whose cable is one of these
                if (net == HOT_NET || i >= m[NDEV]) { m[I] = 0; m[J] = 2; return 1; }
                m[I] = i + 1;
                int q = DV + i * DS, o = m[q + D_REC], x = t[o + HBSchema.R_X1], y = t[o + HBSchema.R_Y1], z = t[o + HBSchema.R_Z1] + Elevation(t, o);
                if (t[o + HBSchema.R_TYPE] == HBSchema.EL_PANEL || (t[o + HBSchema.R_AUTO] == 1 && t[o + HBSchema.R_SIZE] != net)) return 2; // one placed by hand may carry any number
                for (int l = 0; l < m[NLINE]; l++)
                    if (On(m, l, x, y, z, 5) >= 0)
                    {
                        int p = Point(m, x, y, z);
                        m[PT + p * PS + P_BOX] = i + 1; m[PT + p * PS + P_NEAR] = 0;
                        if (m[q + D_CIRCUIT] < 0) m[q + D_CIRCUIT] = net;
                        break;
                    }
                return 5 + 6 * m[NLINE];
            }
            if (sub == 2)
            {
                // the points: ends, crossings, and where it starts
                if (i >= m[NLINE]) { m[I] = 0; m[J] = 3; return 1; }
                m[I] = i + 1;
                int q = LN + i * LS;
                Point(m, m[q], m[q + 1], m[q + 2]); Point(m, m[q + 3], m[q + 4], m[q + 5]);
                for (int o = 0; o < i; o++) Cross(m, i, o);
                if (net < HOT_NET && m[PANEL_ID] != 0)
                {
                    double k = On(m, i, m[PANELX], m[PANELY], m[PANELZ], 260);
                    if (k >= 0)
                    {
                        int p = PT + PS * Point(m, HBGrid.Round(m[q] + k * (m[q + 3] - m[q])), HBGrid.Round(m[q + 1] + k * (m[q + 4] - m[q + 1])), HBGrid.Round(m[q + 2] + k * (m[q + 5] - m[q + 2])));
                        m[p + P_DIST] = 0; m[p + P_NEAR] = 0;
                    }
                }
                else if (net == HOT_NET && m[HEATER] != 0)
                    for (int end = 0; end < 2; end++)
                    {
                        int e = q + 3 * end;
                        if (Off(t, m[HEATER], m[e], m[e + 1]) <= 5) m[PT + Point(m, m[e], m[e + 1], m[e + 2]) * PS + P_DIST] = 0;
                    }
                return 20 + 12 * i + 4 * m[NPT];
            }
            if (sub == 3)
            {
                // the pieces of each line between its points, in order along it
                if (i >= m[NLINE]) { m[I] = 0; m[J] = 4; return 1; }
                m[I] = i + 1;
                int q = LN + i * LS, last = -1;
                double at = -1, dx = m[q + 3] - m[q], dy = m[q + 4] - m[q + 1], dz = m[q + 5] - m[q + 2], len = System.Math.Sqrt(dx * dx + dy * dy + dz * dz);
                for (int guard = 0; guard < m[NPT]; guard++)
                {
                    int next = -1;
                    double least = 2;
                    for (int k = 0; k < m[NPT]; k++)
                    {
                        int p = PT + k * PS;
                        double u = On(m, i, m[p], m[p + 1], m[p + 2], 5);
                        if (u < 0 || k == last || (u == at && k < last)) continue;
                        if (u >= at && u < least) { least = u; next = k; }
                    }
                    if (next < 0) break;
                    if (last >= 0) Edge(m, last, next, HBGrid.Round((least - at) * len), m[q + 6]);
                    last = next; at = least;
                }
                return 10 + 25 * m[NPT];
            }
            if (sub == 4)
            {
                // spread the distances until nothing gets shorter
                if (i >= m[NEDGE])
                {
                    m[I] = 0;
                    if (m[MORE] == 0) m[J] = 5;
                    m[MORE] = 0;
                    return 1;
                }
                m[I] = i + 1;
                int e = EG + i * ES, a = PT + m[e] * PS, b = PT + m[e + 1] * PS, l = m[e + 2], ml = HBGrid.Round(l * (m[e + 3] >= 20 ? 0.285 : 0.127)); // a metre holds 0.29 l in the 22 mm main, 0.13 l in a 16 mm branch
                if (m[a + P_NEAR] + l < m[b + P_NEAR]) { m[b + P_NEAR] = m[a + P_NEAR] + l; m[MORE] = 1; }
                if (m[b + P_NEAR] + l < m[a + P_NEAR]) { m[a + P_NEAR] = m[b + P_NEAR] + l; m[MORE] = 1; }
                if (m[a + P_DIST] + l < m[b + P_DIST]) { m[b + P_DIST] = m[a + P_DIST] + l; m[b + P_ML] = m[a + P_ML] + ml; m[MORE] = 1; }
                if (m[b + P_DIST] + l < m[a + P_DIST]) { m[a + P_DIST] = m[b + P_DIST] + l; m[a + P_ML] = m[b + P_ML] + ml; m[MORE] = 1; }
                return 4;
            }
            m[I] = 0; m[J] = 0; m[NET] = net + 1; m[MORE] = 0;
            return net == HOT_NET ? Waits(t, m) : Lengths(m, net);
        }

        static void Edge(int[] m, int a, int b, int l, int size)
        {
            for (int k = 0; k < m[NEDGE]; k++) { int e = EG + k * ES; if ((m[e] == a && m[e + 1] == b) || (m[e] == b && m[e + 1] == a)) return; } // two lines over each other are one cable here
            if (m[NEDGE] >= EMAX) return;
            int q = EG + m[NEDGE] * ES;
            m[q] = a; m[q + 1] = b; m[q + 2] = l; m[q + 3] = size;
            m[NEDGE] = m[NEDGE] + 1;
            m[PT + a * PS + P_DEG] = m[PT + a * PS + P_DEG] + 1; m[PT + b * PS + P_DEG] = m[PT + b * PS + P_DEG] + 1;
        }

        /// Adds the point where two lines cross in the middle of both.
        static void Cross(int[] m, int i, int o)
        {
            int p = LN + i * LS, q = LN + o * LS;
            double ux = m[p + 3] - m[p], uy = m[p + 4] - m[p + 1], uz = m[p + 5] - m[p + 2], vx = m[q + 3] - m[q], vy = m[q + 4] - m[q + 1], vz = m[q + 5] - m[q + 2], wx = m[p] - m[q], wy = m[p + 1] - m[q + 1], wz = m[p + 2] - m[q + 2];
            double a = ux * ux + uy * uy + uz * uz, b = ux * vx + uy * vy + uz * vz, c = vx * vx + vy * vy + vz * vz, d = ux * wx + uy * wy + uz * wz, e = vx * wx + vy * wy + vz * wz, den = a * c - b * b;
            if (den < 1e-6 * a * c || den <= 0) return;
            double s = (b * e - c * d) / den, u = (a * e - b * d) / den;
            if (s < 0 || s > 1 || u < 0 || u > 1) return;
            double x = wx + s * ux - u * vx, y = wy + s * uy - u * vy, z = wz + s * uz - u * vz;
            if (x * x + y * y + z * z < 16) Point(m, HBGrid.Round(m[p] + s * ux), HBGrid.Round(m[p + 1] + s * uy), HBGrid.Round(m[p + 2] + s * uz));
        }

        /// Joints belong in boxes. Where lines branch anywhere else, every branch beyond the first is counted on to the nearest
        /// box and back, the way it would be pulled.
        static int Lengths(int[] m, int net)
        {
            int c = CR + net * CS, drawn = 0, extra = 0, splices = 0, home = FAR, far = 0;
            for (int k = 0; k < m[NEDGE]; k++) drawn += m[EG + k * ES + 2];
            for (int k = 0; k < m[NPT]; k++)
            {
                int p = PT + k * PS;
                if (m[p + P_BOX] != 0 && m[p + P_DIST] < FAR) { home = System.Math.Min(home, m[p + P_DIST]); far = System.Math.Max(far, m[p + P_DIST]); }
                if (m[p + P_DEG] < 3 || m[p + P_NEAR] == 0 || m[p + P_NEAR] >= FAR) continue;
                splices += m[p + P_DEG] - 2; extra += (m[p + P_DEG] - 2) * m[p + P_NEAR];
            }
            m[c + C_LINES] = m[NLINE]; m[c + C_DRAWN] = drawn; m[c + C_CABLE] = drawn + extra; m[c + C_SPLICES] = splices; m[c + C_HOME] = home >= FAR ? 0 : home; m[c + C_FAR] = far;
            m[CIRCUITS] = m[CIRCUITS] + 1; m[CABLE] = m[CABLE] + drawn + extra; m[DRAWN] = m[DRAWN] + drawn; m[SPLICES] = m[SPLICES] + splices;
            return m[NEDGE] + 3 * m[NPT];
        }

        /// How long each tap runs before it is warm, at 6 litres a minute.
        static int Waits(int[] t, int[] m)
        {
            int cost = 5;
            for (int i = 0; i < t[HBSchema.COUNT]; i++)
            {
                int o = HBStore.At(i), type = t[o + HBSchema.U_TYPE], best = -1;
                cost++;
                if (t[o + HBSchema.KIND] != HBSchema.K_FURNITURE || (type != HBSchema.FU_SINK && type != HBSchema.FU_SHOWER && type != HBSchema.FU_BATH) || m[TAPS] >= MAXT) continue;
                int z0 = Elevation(t, o);
                for (int k = 0; k < m[NPT]; k++)
                {
                    int p = PT + k * PS;
                    if (m[p + P_DEG] != 1 || m[p + P_DIST] >= FAR || m[p + 2] < z0 || m[p + 2] > z0 + 2000 || Off(t, o, m[p], m[p + 1]) > 5) continue;
                    if (best < 0 || m[p + P_DIST] < m[PT + best * PS + P_DIST]) best = k;
                }
                cost += 4 * m[NPT];
                if (best < 0) continue;
                int q = TP + m[TAPS] * TS, wait = m[PT + best * PS + P_ML] / 10; // 100 ml a second, in tenths
                m[q] = t[o]; m[q + 1] = m[PT + best * PS + P_DIST]; m[q + 2] = wait;
                m[TAPS] = m[TAPS] + 1;
                m[LONGEST_WAIT] = System.Math.Max(m[LONGEST_WAIT], wait);
                if (wait > 300) Warn(m, SLOW_HOT, t[o], t[o + HBSchema.LEVEL], t[o + HBSchema.X0], t[o + HBSchema.Y0], wait);
            }
            return cost;
        }

        // ---- what a circuit carries ----

        static int Count(int[] t, int[] w, int[] m, int d)
        {
            int q = DV + d * DS, o = m[q + D_REC], type = t[o + HBSchema.R_TYPE], r = m[q + D_ROOM], use = r >= 0 ? HBServices.RoomUse(w, r) : HBSchema.USE_ANY;
            if (type == HBSchema.EL_PANEL) return 1;
            m[BOXES] = m[BOXES] + 1;
            int total = type == HBSchema.EL_OUTLET ? OUTLETS : type == HBSchema.EL_LIGHT ? LIGHTS : SWITCHES;
            m[total] = m[total] + 1;
            bool wet = m[ROOMS] > 0 && (r < 0 || use == HBSchema.USE_BATHROOM || use == HBSchema.USE_KITCHEN || use == HBSchema.USE_GARAGE || use == HBSchema.USE_UTILITY);
            if (type != HBSchema.EL_OUTLET || (m[q + D_PIECE] != 0 && Volts(PieceType(m[q + D_PIECE]), PieceStyle(m[q + D_PIECE])) == 240)) m[q + D_GFCI] = 0;
            else if (wet) m[q + D_GFCI] = 1;
            if (m[q + D_GFCI] != 0) m[GFCI] = m[GFCI] + 1;
            if (m[q + D_CIRCUIT] < 0)
            {
                m[UNWIRED] = m[UNWIRED] + 1;
                Warn(m, LOOSE_BOX, t[o], t[o + HBSchema.LEVEL], t[o + HBSchema.X0], t[o + HBSchema.Y0], type);
                return 8;
            }
            int c = CR + m[q + D_CIRCUIT] * CS, n = c + (type == HBSchema.EL_OUTLET ? C_OUTLETS : type == HBSchema.EL_LIGHT ? C_LIGHTS : C_SWITCHES);
            m[n] = m[n] + 1;
            if (type == HBSchema.EL_OUTLET)
            {
                if (m[q + D_VA] == 0) m[q + D_VA] = EACH_OUTLET;
                if (m[q + D_PIECE] != 0) { m[c + C_PIECE] = m[q + D_PIECE]; if (Volts(PieceType(m[q + D_PIECE]), PieceStyle(m[q + D_PIECE])) == 240) m[c + C_VOLTS] = 240; }
                if (m[q + D_GFCI] != 0) m[c + C_GFCI] = m[c + C_GFCI] + 1;
                if (wet && r >= 0) m[c + C_WET] = 1;
            }
            else if (type == HBSchema.EL_LIGHT) m[q + D_VA] = EACH_LIGHT;
            m[c + C_VA] = m[c + C_VA] + m[q + D_VA];
            if (r >= 0 && use != HBSchema.USE_BATHROOM && use != HBSchema.USE_GARAGE) m[c + C_AFCI] = 1;
            return 10;
        }

        static int Schedule(int[] m, int c)
        {
            int q = CR + c * CS, outlets = m[q + C_OUTLETS];
            if (m[q + C_LINES] == 0) return 1;
            if (m[q + C_VOLTS] == 0) m[q + C_VOLTS] = 120;
            if (m[q + C_VOLTS] == 240) m[q + C_AFCI] = 0;
            double amps = (double)m[q + C_VA] / m[q + C_VOLTS];
            int need = HBGrid.Round(amps / 0.8 + 0.49), breaker; // a breaker is loaded to 80 %
            if (m[q + C_VOLTS] == 240) breaker = need <= 20 ? 20 : need <= 30 ? 30 : need <= 40 ? 40 : need <= 50 ? 50 : 60;
            else breaker = (outlets > 0 && m[q + C_WET] != 0) || need > 15 ? 20 : 15;
            int gauge = Gauge(breaker), load = HBGrid.Round(amps * 100 / breaker);
            m[q + C_AMPS] = HBGrid.Round(amps * 10);
            // the load is taken to be spread evenly from the first box to the last, and of several outlets half to be in use at once.
            // Millivolts in a volt are tenths of a percent
            if (outlets > 2) amps *= 0.5;
            double way = (m[q + C_HOME] + m[q + C_FAR]) * 0.0005;
            m[q + C_BREAKER] = breaker; m[q + C_GAUGE] = gauge; m[q + C_LOAD] = load; m[q + C_DROP] = HBGrid.Round(2 * way * amps * Ohms(gauge) / m[q + C_VOLTS]);
            if (load > 100) Warn(m, OVERLOAD, 0, 0, 0, 0, c); // not all of it is on at once, so 80 % is no reason to warn
            if (outlets > 13 || m[q + C_LIGHTS] > 13) Warn(m, MANY, 0, 0, 0, 0, c);
            if (m[q + C_DROP] > 30) Warn(m, LONG_RUN, 0, 0, 0, 0, c);
            return 20;
        }

        /// What a room lacks.
        static int Room(int[] t, int[] w, int[] m, int r)
        {
            int use = HBServices.RoomUse(w, r), level = HBServices.RoomLevel(w, r);
            bool lit = false, works = false;
            for (int d = 0; d < m[NDEV]; d++)
            {
                int q = DV + d * DS, o = m[q + D_REC];
                if (m[q + D_ROOM] != r) continue;
                if (t[o + HBSchema.R_TYPE] == HBSchema.EL_LIGHT) lit = true;
                if (t[o + HBSchema.R_TYPE] == HBSchema.EL_SWITCH) works = true;
            }
            HBServices.RoomPoint(w, r);
            if (!lit) Warn(m, NO_LIGHT, 0, level, HBServices.LastX(w), HBServices.LastY(w), use);
            else if (!works) Warn(m, NO_SWITCH, 0, level, HBServices.LastX(w), HBServices.LastY(w), use);
            int gap = HBServices.WorstGap(t, w, r);
            if (gap > 1860) Warn(m, FAR_WALL, 0, level, HBServices.LastX(w), HBServices.LastY(w), gap);
            if (use != HBSchema.USE_GARAGE) m[AREA] = m[AREA] + HBServices.RoomArea(w, r) / 100;
            return 300 + 4 * m[NDEV];
        }

        /// The usual estimate for a house: 33 VA for each m2 (3 for a square foot), 1500 for each of two kitchen circuits and the
        /// laundry, the first 3000 in full and the rest at 35 %; appliances at 75 % when there are four or more.
        static void House(int[] m)
        {
            if (m[AREA] == 0) return;
            int general = HBGrid.Round(m[AREA] * 0.33) + 4500, others = 0, n = 0, big = 0; // AREA is in dm2
            if (general > 3000) general = 3000 + (general - 3000) * 35 / 100;
            for (int d = 0; d < m[NDEV]; d++)
            {
                int type = PieceType(m[DV + d * DS + D_PIECE]), va = Takes(type, PieceStyle(m[DV + d * DS + D_PIECE]));
                if (type < 0 || m[DV + d * DS + D_CIRCUIT] < 0) continue;
                if (type == HBSchema.FU_STOVE || type == HBSchema.FU_DRYER || type == HBSchema.FU_HEAT_PUMP || type == HBSchema.FU_RADIATOR) big += va;
                else if (type != HBSchema.FU_DESK && type != HBSchema.FU_TV && type != HBSchema.FU_WASHER && type != HBSchema.FU_FRIDGE && type != HBSchema.FU_WORKBENCH) { others += va; n++; }
            }
            if (n >= 4) others = others * 75 / 100;
            m[HOUSE_VA] = general + others + big;
            m[SERVICE_A] = m[HOUSE_VA] <= 24000 ? 100 : m[HOUSE_VA] <= 36000 ? 150 : m[HOUSE_VA] <= 48000 ? 200 : 400;
        }

        // ================================================================ reading it

        public static int Circuit(int[] m, int c, int what) { return m[CR + c * CS + what]; }
        public static int Warning(int[] m, int i, int what) { return m[WN + i * WS + what]; }
        public static int DeviceCount(int[] m) { return m[NDEV]; }
        public static int Device(int[] m, int i, int what) { return m[DV + i * DS + what]; }
        /// what: 0 the piece, 1 mm of pipe from the heater, 2 tenths of a second.
        public static int Tap(int[] m, int i, int what) { return m[TP + i * TS + what]; }
        /// Drawn by HBServices as one of two or more switches that work the same light.
        public static bool TwoWay(int[] t, int o) { return t[o + HBSchema.KIND] == HBSchema.K_ELECTRICAL && t[o + HBSchema.R_TYPE] == HBSchema.EL_SWITCH && t[o + HBSchema.R_Z1] - t[o + HBSchema.R_Z0] == HBServices.TWO_WAY; }

        public static string RoomWord(int use)
        {
            switch (use)
            {
                case HBSchema.USE_BEDROOM: return "bedroom";
                case HBSchema.USE_BATHROOM: return "bathroom";
                case HBSchema.USE_KITCHEN: return "kitchen";
                case HBSchema.USE_LIVING: return "living room";
                case HBSchema.USE_DINING: return "dining room";
                case HBSchema.USE_STUDY: return "study";
                case HBSchema.USE_UTILITY: return "utility room";
                case HBSchema.USE_HALL: return "hall";
                case HBSchema.USE_CLOSET: return "closet";
                case HBSchema.USE_GARAGE: return "garage";
                case HBSchema.USE_NURSERY: return "nursery";
                default: return "room";
            }
        }

        public static string PieceWord(int type)
        {
            switch (type)
            {
                case HBSchema.FU_STOVE: return "range";
                case HBSchema.FU_DRYER: return "dryer";
                case HBSchema.FU_WATER_HEATER: return "water heater";
                case HBSchema.FU_HEAT_PUMP: return "heat pump";
                case HBSchema.FU_MICROWAVE: return "microwave";
                case HBSchema.FU_TREADMILL: return "treadmill";
                case HBSchema.FU_DISHWASHER: return "dishwasher";
                case HBSchema.FU_WASHER: return "washer";
                case HBSchema.FU_FRIDGE: return "fridge";
                case HBSchema.FU_FURNACE: return "furnace";
                case HBSchema.FU_WORKBENCH: return "workbench";
                case HBSchema.FU_RANGE_HOOD: return "range hood";
                case HBSchema.FU_RADIATOR: return "heater";
                case HBSchema.FU_DESK: return "desk";
                case HBSchema.FU_TV: return "television";
                default: return "appliance";
            }
        }

        /// What a circuit is for: its appliance, or lights or outlets and the rooms they are in.
        public static string CircuitText(int[] t, int[] w, int[] m, int c)
        {
            int q = CR + c * CS;
            if (m[q + C_OUTLETS] == 1 && m[q + C_PIECE] != 0) return PieceWord(PieceType(m[q + C_PIECE]));
            string s = m[q + C_OUTLETS] == 0 ? "lights" : m[q + C_LIGHTS] == 0 ? "outlets" : "outlets and lights";
            int said = 0, bits = 0;
            for (int d = 0; d < m[NDEV]; d++)
            {
                int p = DV + d * DS, r = m[p + D_ROOM];
                if (m[p + D_CIRCUIT] != c || t[m[p + D_REC] + HBSchema.R_TYPE] == HBSchema.EL_SWITCH) continue;
                int use = r < 0 ? HBSchema.USES : HBServices.RoomUse(w, r);
                if ((bits & (1 << use)) != 0) continue;
                bits = bits | (1 << use);
                said++;
                if (said < 4) s = s + (said == 1 ? ": " : ", ") + (use == HBSchema.USES ? "outside" : RoomWord(use));
            }
            return said > 3 ? s + " and more" : s;
        }

        /// Metres with one decimal, from mm.
        public static string Metres(int mm) { int d = (mm + 50) / 100; return HBServices.Num(d / 10) + "." + HBServices.Num(d % 10) + " m"; }

        public static string WarningText(int[] m, int i)
        {
            int q = WN + i * WS, v = m[q + W_VALUE];
            switch (m[q])
            {
                case NO_PANEL: return "There is no panel, so nothing has power.";
                case LOOSE_BOX: return (v == HBSchema.EL_OUTLET ? "An outlet" : v == HBSchema.EL_SWITCH ? "A switch" : "A light") + " has no cable.";
                case NO_OUTLET: return "No outlet near the " + PieceWord(v) + ".";
                case FAR_WALL: return "A wall is " + Metres(v) + " from the next outlet; 1.8 m (6 ft) is usual.";
                case NO_LIGHT: return "The " + RoomWord(v) + " has no light.";
                case NO_SWITCH: return "The " + RoomWord(v) + " has a light but no switch in it.";
                case OVERLOAD: return "Circuit " + HBServices.Num(v) + " carries " + HBServices.Num(m[CR + v * CS + C_LOAD]) + " % of its breaker if everything is on.";
                case LONG_RUN: return "Circuit " + HBServices.Num(v) + " is long: " + HBServices.Num(m[CR + v * CS + C_DROP] / 10) + "." + HBServices.Num(m[CR + v * CS + C_DROP] % 10) + " % voltage drop, up to 3 % is usual.";
                case MANY: return "Circuit " + HBServices.Num(v) + " has many devices.";
                case SLOW_HOT: return "Hot water takes " + HBServices.Num((v + 5) / 10) + " s to get here.";
                default: return "";
            }
        }
    }
}
