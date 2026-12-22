namespace HouseBuilder
{
    /// One press draws the wiring of the whole house, one press the plumbing, from the rooms, doors and
    /// fixtures that exist. A TEACHING PICTURE that follows common US practice (docs/SERVICES.md): not an
    /// electrical or plumbing design, and not checked against any code.
    ///
    /// How it works: walls become a graph of nodes and edges, and closed loops of edges are rooms. Every
    /// line runs along wall lines: cables in the ceiling space over the walls and down through the studs,
    /// pipes in the floor under the walls and up behind the fixture. A shortest path tree from the panel,
    /// the water main or the drain stack is the trunk, and each device or fixture is a tap on it. That is
    /// why nothing hangs in a room, whatever the shape of the house.
    ///
    /// All working memory is one int[], and Step does a small piece at a time, because Udon is slow.
    public static class HBServices
    {
        public const int ELECTRIC = 1, PLUMBING = 2;
        // what Step says
        public const int WORKING = 0, READY = 1, CHANGED = 2;
        public const int NO_HOUSE = -1, NO_ROOMS = -2, NO_FIXTURES = -3, NO_PANEL = -4, NO_HEATER = -5, FULL = -6, TOO_BIG = -7;

        // heights in mm above the floor
        public const int Z_OUTLET = 400, Z_COUNTER = 1120, Z_SWITCH = 1150, Z_PANEL = 1500, Z_RANGE = 200;
        // US spacing, less a margin so an outlet can slip off a corner: 12 ft apart, 6 ft from a door, 2 ft of wall counts
        const int APART = 3350, REACH = 1675, WALL_COUNTS = 610;
        const int PER_CIRCUIT = 10;
        // pipes in the floor: height of the cold and hot lines and the highest drain, sizes, and the most a drain falls in mm per metre
        const int LANE_COLD = -40, LANE_HOT = -90, DRAIN_TOP = -140, MAIN = 22, BRANCH = 16, SLOPE = 20;

        const int MAXL = 8, MAXN = 400, MAXE = 500, MAXW = 260, MAXO = 320, MAXV = 24, MAXR = 130, MAXU = 260, MAXD = 300, MAXT = 900, MAXB = 48, MAXC = 48, MAXS = 24, MAXA = 1000;

        // ---- working memory: single numbers ----
        const int WHAT = 0, CLEAR = 1, PH = 2, I = 3, J = 4, REV = 5, BASE = 6, NL = 7, NN = 8, NE = 9, NW = 10, NO = 11, NV = 12, NR = 13, NU = 14, ND = 15, NOUT = 16, NOLD = 17, NC = 18, NS = 19,
            PX = 20, PY = 21, SEG0 = 22, RET = 23, DL = 24, RE = 25, RS = 26, DBIT = 27, RLO = 28, RHI = 29, RSIZE = 30, NB = 31,
            QE = 32, QS = 33, UE = 34, US = 35, BEST = 36, TX = 37, TY = 38, CK = 39, CHALF = 40, CMODE = 41, AX = 42, AY = 43,
            HEAT = 45, PANEL = 46, LOOSE = 47, PASS = 48, ZR = 49, FALL = 50, PUTS = 51, GONE = 52, SENT = 53, RAWS = 54, ROOFS = 56, SERVED = 57, KP = 58, WAY = 59, NET = 61, SEED = 62, COL_RET = 63, XE = 65, XS = 66, XH = 67, OFFC = 68, STATE = 69, TIGHT = 70, KEPT = 71;
        const int META = 80;
        // ---- tables: first cell, cells per row, what is in a row ----
        const int LV = META, LS = 10, L_REC = 0, L_ID = 1, L_Z = 2, L_H = 3, L_GAP = 4, L_N0 = 5, L_N1 = 6, L_E0 = 7, L_E1 = 8, L_DEPTH = 9;
        const int WA = LV + MAXL * LS, WS = 6, W_REC = 0, W_LV = 1, W_O0 = 2, W_O1 = 3, W_A = 4, W_B = 5;
        const int OP = WA + MAXW * WS, OS = 6, O_REC = 0, O_S0 = 1, O_S1 = 2, O_Z0 = 3, O_Z1 = 4, O_TYPE = 5;
        const int VO = OP + MAXO * OS, VS = 5; // hole in a floor: level, x0, y0, x1, y1
        const int NO_ = VO + MAXV * VS, NSZ = 6, N_X = 0, N_Y = 1, N_DIST = 2, N_PREV = 3, N_DONE = 4, N_HOP = 5;
        const int ED = NO_ + MAXN * NSZ, ES = 14, E_A = 0, E_B = 1, E_W = 2, E_L = 3, E_S0 = 4, E_S1 = 5, E_OK = 6, E_CA = 7, E_CB = 8, E_DA = 9, E_DB = 10, E_HALF = 11, E_TOP = 12;
        const int HA = ED + MAXE * ES, HSZ = 3, H_NEXT = 0, H_ROOM = 1, H_U = 2; // half edge 2e runs a to b, 2e+1 back; the room is on its left
        const int RO = HA + 2 * MAXE * HSZ, RSZ = 8, R_START = 0, R_LEN = 1, R_LV = 2, R_AREA = 3, R_HAS = 4, R_DOORS = 5, R_KIND = 6, R_SW = 7;
        const int FU = RO + MAXR * RSZ, FS = 16, F_REC = 0, F_LV = 1, F_ROOM = 2, F_H = 3, F_S = 4, F_S0 = 5, F_S1 = 6, F_GAP = 7, F_TYPE = 8, F_SIN = 9, F_X = 10, F_Y = 11, F_HAVE = 12, F_VENT = 13, F_CL = 14, F_ROT = 15;
        const int DE = FU + MAXU * FS, DS = 14, D_TYPE = 0, D_LV = 1, D_H = 2, D_S = 3, D_X = 4, D_Y = 5, D_Z = 6, D_ZIN = 7, D_GROUP = 8, D_OWN = 9, D_ROOM = 10, D_C = 11, D_UP = 12;
        const int OU = DE + MAXD * DS, OSZ = 12; // finished records: kind, level, nine fields, and which old record it takes over
        const int BR = OU + MAXT * OSZ;          // pairs: stretches of a room's wall that take no outlet, or joints of a wall
        const int CI = BR + MAXB * 2, CSZ = 4, C_NO = 0, C_LV = 1, C_ROOT = 2, C_GROUP = 3;
        const int ST = CI + MAXC * CSZ, SSZ = 6, S_LV = 0, S_E = 1, S_S = 2, S_Z = 3, S_DONE = 4, S_TO = 5;
        const int CO = ST + MAXS * SSZ;          // per level: wall point below and above where lines go up a storey
        const int OL = CO + MAXL * 4, OLZ = 3;   // generated records of the last press: id, offset, taken
        const int SIZE = OL + MAXA * OLZ;

        const int CEIL = 1, DECK = 2;
        const int FAR = 1000000000;
        const int STAIR = 30; // stands in for a stair in the furniture table
        const int K_ROOM = 0, K_KITCHEN = 1, K_BATH = 2, K_HALL = 3, K_CLOSET = 4;
        const int G_KITCHEN = 0, G_RANGE = 1, G_HEATER = 2, G_DRYER = 3, G_BATH = 4, G_LIGHT = 5, G_ROOM = 6, GROUPS = 7, G_PANEL = 8;
        const int COL_STACK = 0, COL_WATER = 1, COL_CABLE = 2; // what a way up is for
        const int TO_ISLAND = 400;       // a fixture further than this from a wall is served through the floor
        const int LOST = -9;             // a fixture no pipe can reach
        const int COLD = 0, HOT = 1;

        // ---- steps ----
        const int P_LEVELS = 0, P_READ = 1, P_OPENINGS = 2, P_ENDS = 3, P_EDGES = 4, P_USABLE = 5, P_TURN = 6, P_ROOMS = 7, P_FURN = 8, P_KIND = 9,
            P_DEVICES = 10, P_OUTLETS = 11, P_SPECIAL = 12, P_SWITCH = 13, P_ROOMSWITCH = 14, P_LIGHT = 15, P_PANEL = 16, P_CIRCUITS = 17, P_WIRECOLS = 18, P_WIRETREE = 19, P_CABLE = 20, P_WIREUP = 21,
            P_HEATER = 30, P_FIXTURE = 31, P_CLUSTER = 32, P_STACKTREE = 33, P_DRAIN = 34, P_EXIT = 35, P_VENT = 36, P_WATERCOLS = 37, P_ENTRY = 38, P_NET = 39, P_NETDRAW = 40,
            P_TREE = 50, P_COLUMN = 51, P_MATCH = 60;

        public static int[] New() { return new int[SIZE]; }

        // ================================================================ for the caller

        public static string Text(int code)
        {
            switch (code)
            {
                case NO_HOUSE: return "there are no walls yet";
                case NO_ROOMS: return "no closed room yet; close the walls first";
                case NO_FIXTURES: return "nothing uses water yet; place a sink, toilet, shower or bath first";
                case NO_PANEL: return "no free stretch of wall for the panel; place one by hand";
                case NO_HEATER: return "no free spot for a water heater; place one by hand";
                case FULL: return "the house has too many parts to add this";
                case TOO_BIG: return "the house is too big for this";
                case CHANGED: return "the house changed meanwhile, try again";
                default: return "";
            }
        }

        /// One line for the player, once Step said READY.
        public static string Summary(int[] w)
        {
            bool wires = w[WHAT] == ELECTRIC;
            if (w[CLEAR] != 0)
            {
                if (w[NOLD] == 0) return "There was nothing drawn to take out.";
                return (wires ? "Drawn wiring" : "Drawn pipes") + " taken out. What was placed by hand stays.";
            }
            string s;
            if (wires) s = "Wiring drawn: " + Many(Outs(w, HBSchema.EL_OUTLET), "outlet") + ", " + Many(Outs(w, HBSchema.EL_SWITCH), "switch") + ", " + Many(Outs(w, HBSchema.EL_LIGHT), "light") + ", " + Many(w[NC], "circuit") + ".";
            else if (w[SERVED] == 0 && w[LOOSE] == 0) s = "Every fixture has its pipes already.";
            else s = "Pipes drawn to " + Many(w[SERVED], "fixture") + ", " + Many(w[ROOFS], "vent") + " through the roof.";
            if (w[KEPT] > 0) s = s + " " + Many(w[KEPT], "part") + " placed by hand kept.";
            if (w[LOOSE] > 0 && !wires) s = s + " " + Many(w[LOOSE], "fixture") + " could not be reached.";
            else if (w[LOOSE] > 0) s = s + " " + Num(w[LOOSE]) + " could not be wired.";
            if (w[PUTS] + w[GONE] == 0) s = s + " Nothing had to change.";
            return s + " A picture for learning, not a design to build from.";
        }

        /// Devices or fixtures left without a line.
        public static int Loose(int[] w) { return w[LOOSE]; }
        /// Operations all batches of this press hold together.
        public static int Changes(int[] w) { return w[PUTS] + w[GONE]; }

        static int Outs(int[] w, int type)
        {
            int n = 0;
            for (int i = 0; i < w[NOUT]; i++) if (w[OU + i * OSZ] == HBSchema.K_ELECTRICAL && w[OU + i * OSZ + HBSchema.R_TYPE - 1] == type) n++;
            return n;
        }

        static string Many(int n, string word) { return Num(n) + " " + word + (n == 1 ? "" : word == "switch" ? "es" : "s"); }

        /// Digits by hand, so C#, Udon and the browser write the same.
        static string Num(int n)
        {
            string digits = "0123456789", s = "";
            if (n == 0) return "0";
            while (n > 0) { s = digits[n % 10] + s; n = n / 10; }
            return s;
        }

        /// Starts a press. clear 1 only takes the generated records out.
        public static void Begin(int[] t, int[] w, int what, int clear)
        {
            for (int i = 0; i < META; i++) w[i] = 0;
            w[WHAT] = what; w[CLEAR] = clear;
            w[REV] = t[HBSchema.REVISION]; w[BASE] = t[HBSchema.BASELINE];
            w[PH] = P_LEVELS;
        }

        /// Works for about budget small units, then returns. Call it every frame until it is not WORKING.
        public static int Step(int[] t, int[] w, int budget)
        {
            if (w[STATE] != WORKING) return w[STATE];
            if (t[HBSchema.REVISION] != w[REV] || t[HBSchema.BASELINE] != w[BASE]) { w[STATE] = CHANGED; return CHANGED; }
            int used = 0;
            while (used < budget && w[STATE] == WORKING)
            {
                int ph = w[PH];
                if (ph < P_DEVICES) used += Survey(t, w, ph);
                else if (ph < P_HEATER) used += Wire(t, w, ph);
                else if (ph < P_TREE) used += Pipe(t, w, ph);
                else if (ph == P_TREE) used += TreeStep(w);
                else if (ph == P_COLUMN) used += ColumnStep(t, w);
                else used += Match(t, w);
            }
            return w[STATE];
        }

        /// Fills ops with the next changes and returns how many; 0 when all are out. ops decides the size.
        public static int NextBatch(int[] w, int[] ops)
        {
            ops[0] = 0;
            int room = (ops.Length - 1) / HBEdit.OPSTRIDE;
            while (ops[0] < room && w[SENT] < w[NOLD] + w[NOUT])
            {
                int i = w[SENT];
                w[SENT] = i + 1;
                if (i < w[NOLD])
                {
                    if (w[OL + i * OLZ + 2] == 0) HBEdit.Add(ops, HBEdit.OP_DELETE, w[OL + i * OLZ], 0, 0);
                    continue;
                }
                int o = OU + (i - w[NOLD]) * OSZ;
                if (w[o + 11] < 0) continue;
                int r = HBEdit.Add(ops, HBEdit.OP_PUT, w[o + 11], w[o], w[o + 1]);
                for (int f = 0; f < HBSchema.FIELDS; f++) ops[r + HBSchema.F + f] = w[o + 2 + f];
            }
            return ops[0];
        }

        static void Go(int[] w, int phase) { w[PH] = phase; w[I] = 0; w[J] = 0; }
        static int Stop(int[] w, int code) { w[STATE] = code; return 1; }

        /// Compares with the last press, so only the difference is sent and old numbers are used again.
        static int Match(int[] t, int[] w)
        {
            int i = w[I];
            if (w[J] == 0 && i == 0 && w[CLEAR] != 0) w[NOUT] = 0;
            if (i >= w[NOUT])
            {
                w[I] = 0; w[J] = w[J] + 1;
                if (w[J] < 2) return 1;
                w[GONE] = 0; w[PUTS] = 0;
                for (int k = 0; k < w[NOLD]; k++) if (w[OL + k * OLZ + 2] == 0) w[GONE] = w[GONE] + 1;
                int fresh = 0;
                for (int k = 0; k < w[NOUT]; k++) { int s = w[OU + k * OSZ + 11]; if (s >= 0) w[PUTS] = w[PUTS] + 1; if (s == 0) fresh++; }
                w[SENT] = 0;
                w[STATE] = t[HBSchema.COUNT] - w[GONE] + fresh > HBStore.Capacity(t) ? FULL : READY;
                return w[NOUT] + w[NOLD];
            }
            w[I] = i + 1;
            int q = OU + i * OSZ;
            if (w[q + 11] < 0) return 1;
            for (int k = 0; k < w[NOLD]; k++)
            {
                int a = OL + k * OLZ, o = w[a + 1];
                if (w[a + 2] != 0 || t[o + HBSchema.KIND] != w[q]) continue;
                if (w[J] == 0)
                {
                    bool same = t[o + HBSchema.LEVEL] == w[q + 1];
                    for (int c = 0; c < HBSchema.FIELDS && same; c++) if (t[o + HBSchema.F + c] != w[q + 2 + c]) same = false;
                    if (!same) continue;
                    w[q + 11] = -1;
                }
                else w[q + 11] = w[a];
                w[a + 2] = 1;
                return 5 + k;
            }
            return 5 + w[NOLD];
        }

        // ================================================================ the house as a graph

        static int Survey(int[] t, int[] w, int ph)
        {
            int i = w[I];
            if (ph == P_LEVELS)
            {
                int end = HBStore.At(t[HBSchema.COUNT]);
                for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
                {
                    if (t[o + HBSchema.KIND] != HBSchema.K_LEVEL) continue;
                    if (w[NL] >= MAXL) return Stop(w, TOO_BIG);
                    int k = w[NL];
                    while (k > 0 && w[LV + (k - 1) * LS + L_Z] > t[o + HBSchema.LV_ELEV]) { for (int c = 0; c < LS; c++) w[LV + k * LS + c] = w[LV + (k - 1) * LS + c]; k--; }
                    int l = LV + k * LS;
                    w[l + L_REC] = o; w[l + L_ID] = t[o]; w[l + L_Z] = t[o + HBSchema.LV_ELEV]; w[l + L_H] = t[o + HBSchema.LV_HEIGHT]; w[l + L_DEPTH] = t[o + HBSchema.LV_DEPTH];
                    w[NL] = w[NL] + 1;
                }
                for (int k = 0; k < w[NL]; k++) w[LV + k * LS + L_GAP] = k + 1 < w[NL] ? w[LV + (k + 1) * LS + L_Z] - w[LV + k * LS + L_Z] - w[LV + k * LS + L_H] : 300;
                Go(w, P_READ);
                return 100;
            }
            if (ph == P_READ)
            {
                if (i >= t[HBSchema.COUNT])
                {
                    if (w[CLEAR] != 0) { Go(w, P_MATCH); return 1; }
                    if (w[NW] == 0) return Stop(w, NO_HOUSE);
                    Go(w, P_OPENINGS);
                    return 1;
                }
                w[I] = i + 1;
                return Read(t, w, HBStore.At(i));
            }
            if (ph == P_OPENINGS)
            {
                if (i >= w[NW]) { Go(w, P_ENDS); w[LV + L_N0] = 0; w[LV + L_E0] = 0; return 1; }
                w[I] = i + 1;
                int wall = WA + i * WS, id = t[w[wall + W_REC]];
                w[wall + W_O0] = w[NO];
                for (int k = 0; k < w[RAWS]; k++)
                {
                    int o = w[OU + k];
                    if (t[o + HBSchema.O_WALL] != id) continue;
                    int q = OP + w[NO] * OS;
                    w[q + O_REC] = o; w[q + O_S0] = t[o + HBSchema.O_OFFSET]; w[q + O_S1] = t[o + HBSchema.O_OFFSET] + t[o + HBSchema.O_WIDTH];
                    w[q + O_Z0] = t[o + HBSchema.O_SILL]; w[q + O_Z1] = t[o + HBSchema.O_SILL] + t[o + HBSchema.O_HEIGHT]; w[q + O_TYPE] = t[o + HBSchema.O_TYPE];
                    w[NO] = w[NO] + 1;
                }
                w[wall + W_O1] = w[NO];
                return 5 + w[RAWS];
            }
            if (ph == P_ENDS || ph == P_EDGES)
            {
                // I = level, J = wall: first all wall ends of a level, then its edges
                int j = w[J];
                if (j >= w[NW])
                {
                    w[J] = 0;
                    if (ph == P_ENDS) { w[PH] = P_EDGES; return 1; }
                    w[LV + i * LS + L_N1] = w[NN]; w[LV + i * LS + L_E1] = w[NE];
                    if (i + 1 >= w[NL]) { Go(w, P_USABLE); return 1; }
                    w[LV + (i + 1) * LS + L_N0] = w[NN]; w[LV + (i + 1) * LS + L_E0] = w[NE];
                    w[I] = i + 1; w[PH] = P_ENDS;
                    return 1;
                }
                w[J] = j + 1;
                int wr = WA + j * WS;
                if (w[wr + W_LV] != i) return 1;
                if (ph == P_EDGES) return Split(t, w, j);
                int o = w[wr + W_REC];
                w[wr + W_A] = Node(w, i, t[o + HBSchema.X0], t[o + HBSchema.Y0]);
                w[wr + W_B] = Node(w, i, t[o + HBSchema.X1], t[o + HBSchema.Y1]);
                return 2 * (w[NN] - w[LV + i * LS + L_N0]) + 5;
            }
            if (ph == P_USABLE)
            {
                if (i >= w[NE]) { Go(w, P_TURN); return 1; }
                w[I] = i + 1;
                int e = ED + i * ES, a = NO_ + w[e + E_A] * NSZ, b = NO_ + w[e + E_B] * NSZ, lv = w[e + E_L], ok = 0;
                if (w[e + E_TOP] >= w[LV + lv * LS + L_H] - 150 && !InHole(w, lv + 1, w[a], w[a + 1], w[b], w[b + 1])) ok += CEIL;
                if (!InHole(w, lv, w[a], w[a + 1], w[b], w[b + 1])) ok += DECK;
                w[e + E_OK] = ok;
                return 10 + w[NV] * 4;
            }
            if (ph == P_TURN)
            {
                if (i >= 2 * w[NE]) { Go(w, P_ROOMS); return 1; }
                w[I] = i + 1;
                return Turn(w, i);
            }
            if (ph == P_ROOMS)
            {
                if (i >= 2 * w[NE]) { Go(w, P_FURN); return 1; }
                w[I] = i + 1;
                return w[HA + i * HSZ + H_ROOM] == -2 ? Trace(w, i) : 1;
            }
            if (ph == P_FURN)
            {
                if (i >= w[NU]) { Go(w, P_KIND); return 1; }
                w[I] = i + 1;
                return Attach(t, w, i);
            }
            // P_KIND
            if (i >= w[NR])
            {
                if (w[NR] == 0) return Stop(w, NO_ROOMS);
                Go(w, w[WHAT] == ELECTRIC ? P_DEVICES : P_FIXTURE);
                w[BEST] = FAR; w[QE] = -1; w[HEAT] = -1;
                return 1;
            }
            w[I] = i + 1;
            return Kind(w, i);
        }

        static int LevelIndex(int[] w, int id)
        {
            for (int k = 0; k < w[NL]; k++) if (w[LV + k * LS + L_ID] == id) return k;
            return -1;
        }

        static int Read(int[] t, int[] w, int o)
        {
            int kind = t[o + HBSchema.KIND];
            bool auto = t[o + HBSchema.R_AUTO] == 1 && (kind == HBSchema.K_ELECTRICAL || kind == HBSchema.K_PLUMBING || kind == HBSchema.K_FURNITURE);
            if (auto && (w[WHAT] == ELECTRIC) == (kind == HBSchema.K_ELECTRICAL))
            {
                // ours from the last press: it will be compared, used again or taken out
                if (w[NOLD] >= MAXA) return Stop(w, TOO_BIG);
                int a = OL + w[NOLD] * OLZ;
                w[a] = t[o]; w[a + 1] = o; w[a + 2] = 0;
                w[NOLD] = w[NOLD] + 1;
                return 4;
            }
            if (kind == (w[WHAT] == ELECTRIC ? HBSchema.K_ELECTRICAL : HBSchema.K_PLUMBING)) w[KEPT] = w[KEPT] + 1;
            if (w[CLEAR] != 0 || kind == HBSchema.K_LEVEL) return 2;
            int lv = LevelIndex(w, t[o + HBSchema.LEVEL]);
            if (lv < 0) return 2;
            if (kind == HBSchema.K_WALL)
            {
                if (w[NW] >= MAXW) return Stop(w, TOO_BIG);
                w[WA + w[NW] * WS + W_REC] = o; w[WA + w[NW] * WS + W_LV] = lv;
                w[NW] = w[NW] + 1;
            }
            else if (kind == HBSchema.K_OPENING)
            {
                if (w[RAWS] >= MAXO) return Stop(w, TOO_BIG);
                w[OU + w[RAWS]] = o; w[RAWS] = w[RAWS] + 1; // sorted by wall in the next step
            }
            else if (kind == HBSchema.K_FLOOR && t[o + HBSchema.FL_TYPE] == HBSchema.FLOOR_VOID)
            {
                if (w[NV] >= MAXV) return Stop(w, TOO_BIG);
                int v = VO + w[NV] * VS;
                w[v] = lv; w[v + 1] = t[o + HBSchema.X0]; w[v + 2] = t[o + HBSchema.Y0]; w[v + 3] = t[o + HBSchema.X1]; w[v + 4] = t[o + HBSchema.Y1];
                w[NV] = w[NV] + 1;
            }
            else if (kind == HBSchema.K_FURNITURE || kind == HBSchema.K_STAIR)
            {
                if (w[NU] >= MAXU) return Stop(w, TOO_BIG);
                int f = FU + w[NU] * FS;
                for (int c = 0; c < FS; c++) w[f + c] = 0;
                w[f + F_REC] = o; w[f + F_LV] = lv; w[f + F_X] = t[o + HBSchema.X0]; w[f + F_Y] = t[o + HBSchema.Y0];
                w[f + F_TYPE] = kind == HBSchema.K_STAIR ? STAIR : t[o + HBSchema.U_TYPE];
                w[f + F_ROT] = t[o + (kind == HBSchema.K_STAIR ? HBSchema.S_DIR : HBSchema.U_ROT)];
                if (kind == HBSchema.K_STAIR)
                {
                    double run = t[o + HBSchema.S_RUN] * 0.5;
                    w[f + F_X] = HBGrid.Round(t[o + HBSchema.X0] + run * HBStore.Cos(w[f + F_ROT])); w[f + F_Y] = HBGrid.Round(t[o + HBSchema.Y0] + run * HBStore.Sin(w[f + F_ROT]));
                }
                w[NU] = w[NU] + 1;
            }
            else if (kind == HBSchema.K_ELECTRICAL && t[o + HBSchema.R_TYPE] != HBSchema.EL_CABLE)
            {
                if (w[ND] >= MAXD) return Stop(w, TOO_BIG);
                int d = DE + w[ND] * DS;
                w[d + D_TYPE] = t[o + HBSchema.R_TYPE]; w[d + D_LV] = lv; w[d + D_OWN] = o;
                w[d + D_X] = t[o + HBSchema.R_X1]; w[d + D_Y] = t[o + HBSchema.R_Y1]; w[d + D_Z] = t[o + HBSchema.R_Z0]; w[d + D_ZIN] = t[o + HBSchema.R_Z1];
                w[d + D_H] = -1; w[d + D_S] = 0; w[d + D_ROOM] = -1; w[d + D_C] = -1; w[d + D_UP] = -1; w[d + D_GROUP] = -1;
                w[ND] = w[ND] + 1;
            }
            return 6;
        }

        /// Node of a level within 75 mm of a point, or a new one.
        static int Node(int[] w, int lv, double x, double y)
        {
            for (int n = w[LV + lv * LS + L_N0]; n < w[NN]; n++)
            {
                double dx = w[NO_ + n * NSZ] - x, dy = w[NO_ + n * NSZ + 1] - y;
                if (dx * dx + dy * dy <= 5625) return n;
            }
            if (w[NN] >= MAXN) { w[STATE] = TOO_BIG; return 0; }
            int q = NO_ + w[NN] * NSZ;
            w[q] = HBGrid.Round(x); w[q + 1] = HBGrid.Round(y);
            w[NN] = w[NN] + 1;
            return w[NN] - 1;
        }

        static void Joint(int[] w, int s, int node)
        {
            int n = w[NB];
            for (int k = 0; k < n; k++) if (w[BR + k * 2 + 1] == node) return;
            if (n >= MAXB) { w[STATE] = TOO_BIG; return; }
            while (n > 0 && w[BR + n * 2 - 2] > s) { w[BR + n * 2] = w[BR + n * 2 - 2]; w[BR + n * 2 + 1] = w[BR + n * 2 - 1]; n--; }
            w[BR + n * 2] = s; w[BR + n * 2 + 1] = node;
            w[NB] = w[NB] + 1;
        }

        /// Cuts a wall into edges wherever another wall ends on it or crosses it.
        static int Split(int[] t, int[] w, int j)
        {
            int wr = WA + j * WS, o = w[wr + W_REC], lv = w[wr + W_LV], a = w[wr + W_A], b = w[wr + W_B];
            if (a == b) return 3;
            double len = HBStore.WallLength(t, o), x = t[o + HBSchema.X0], y = t[o + HBSchema.Y0], ux = (t[o + HBSchema.X1] - x) / len, uy = (t[o + HBSchema.Y1] - y) / len;
            int whole = HBGrid.Round(len);
            double reach = System.Math.Max(60.0, t[o + HBSchema.W_THICK] * 0.5 + 10);
            w[NB] = 0;
            Joint(w, 0, a); Joint(w, whole, b);
            for (int k = 0; k < w[NW]; k++)
            {
                int q = WA + k * WS;
                if (k == j || w[q + W_LV] != lv) continue;
                bool met = false;
                for (int side = 0; side < 2; side++)
                {
                    int n = w[q + W_A + side];
                    if (n == a || n == b) { met = true; continue; }
                    double px = w[NO_ + n * NSZ] - x, py = w[NO_ + n * NSZ + 1] - y, s = px * ux + py * uy, off = ux * py - uy * px;
                    if (off > reach || off < -reach || s < -reach || s > len + reach) continue;
                    met = true;
                    int at = HBGrid.Round(s < 1 ? 1 : s > len - 1 ? len - 1 : s);
                    if (s > 60 && s < len - 60) { w[NO_ + n * NSZ] = HBGrid.Round(x + s * ux); w[NO_ + n * NSZ + 1] = HBGrid.Round(y + s * uy); }
                    Joint(w, at, n);
                }
                if (met) continue;
                int p = w[q + W_REC];
                double bx = t[p + HBSchema.X0] - x, by = t[p + HBSchema.Y0] - y, vx = t[p + HBSchema.X1] - t[p + HBSchema.X0], vy = t[p + HBSchema.Y1] - t[p + HBSchema.Y0];
                double den = ux * vy - uy * vx;
                if (den < 1 && den > -1) continue;
                double cut = (bx * vy - by * vx) / den, v = (bx * uy - by * ux) / den;
                if (cut > 60 && cut < len - 60 && v > 0 && v < 1) Joint(w, HBGrid.Round(cut), Node(w, lv, x + cut * ux, y + cut * uy));
            }
            for (int k = 1; k < w[NB]; k++)
            {
                if (w[NE] >= MAXE) return Stop(w, TOO_BIG);
                int e = w[NE], g = ED + e * ES;
                w[g + E_A] = w[BR + k * 2 - 1]; w[g + E_B] = w[BR + k * 2 + 1]; w[g + E_W] = j; w[g + E_L] = lv;
                w[g + E_S0] = w[BR + k * 2 - 2]; w[g + E_S1] = System.Math.Max(w[BR + k * 2], w[BR + k * 2 - 2] + 1);
                w[g + E_HALF] = t[o + HBSchema.W_THICK] / 2; w[g + E_TOP] = t[o + HBSchema.W_HEIGHT];
                w[HA + 2 * e * HSZ + H_ROOM] = -2; w[HA + (2 * e + 1) * HSZ + H_ROOM] = -2;
                w[NE] = e + 1;
            }
            return 10 + 6 * w[NW];
        }

        /// Does this line pass through a hole in the floor of a level? Along its rim does not count.
        static bool InHole(int[] w, int lv, double x0, double y0, double x1, double y1)
        {
            for (int k = 0; k < w[NV]; k++)
            {
                int v = VO + k * VS;
                if (w[v] != lv) continue;
                double a = 0, b = 1;
                bool miss = false;
                for (int axis = 0; axis < 2; axis++)
                {
                    double lo = w[v + 1 + axis] + 60, hi = w[v + 3 + axis] - 60, from = axis == 0 ? x0 : y0, d = axis == 0 ? x1 - x0 : y1 - y0;
                    if (d == 0) { if (from <= lo || from >= hi) miss = true; continue; }
                    double p = (lo - from) / d, q = (hi - from) / d;
                    a = System.Math.Max(a, System.Math.Min(p, q)); b = System.Math.Min(b, System.Math.Max(p, q));
                }
                if (!miss && a < b) return true;
            }
            return false;
        }

        static int From(int[] w, int h) { return w[ED + h / 2 * ES + (h % 2 == 0 ? E_A : E_B)]; }
        static int To(int[] w, int h) { return w[ED + h / 2 * ES + (h % 2 == 0 ? E_B : E_A)]; }

        /// Rising with the angle, 0 to 4, without trigonometry.
        static double Angle(double dx, double dy)
        {
            double p = dy / (System.Math.Abs(dx) + System.Math.Abs(dy));
            return dx < 0 ? 2 - p : dy < 0 ? 4 + p : p;
        }

        /// The next edge round a room: at the end of this one, the first to the right of straight back.
        static int Turn(int[] w, int h)
        {
            int v = To(w, h), u = From(w, h), lv = w[ED + h / 2 * ES + E_L], best = -1;
            double x = w[NO_ + v * NSZ], y = w[NO_ + v * NSZ + 1], back = Angle(w[NO_ + u * NSZ] - x, w[NO_ + u * NSZ + 1] - y), least = 9;
            int e0 = w[LV + lv * LS + L_E0], e1 = w[LV + lv * LS + L_E1];
            for (int e = e0; e < e1; e++)
                for (int side = 0; side < 2; side++)
                {
                    int g = 2 * e + side;
                    if (From(w, g) != v) continue;
                    double d = 4;
                    if (e != h / 2)
                    {
                        int n = To(w, g);
                        d = back - Angle(w[NO_ + n * NSZ] - x, w[NO_ + n * NSZ + 1] - y);
                        if (d <= 0) d += 4;
                    }
                    if (d < least) { least = d; best = g; }
                }
            w[HA + h * HSZ + H_NEXT] = best;
            return 5 + (e1 - e0) * 3;
        }

        static int Trace(int[] w, int start)
        {
            double area = 0;
            int h = start, n = 0, u = 0;
            while (n == 0 || (h != start && n < 2 * MAXE))
            {
                int a = NO_ + From(w, h) * NSZ, b = NO_ + To(w, h) * NSZ, e = ED + h / 2 * ES;
                area += ((double)w[a] * w[b + 1] - (double)w[b] * w[a + 1]) * 0.5;
                w[HA + h * HSZ + H_U] = u;
                w[HA + h * HSZ + H_ROOM] = -1;
                u += w[e + E_S1] - w[e + E_S0];
                h = w[HA + h * HSZ + H_NEXT];
                n++;
            }
            if (area < 400000) return n * 6; // the outside, or a sliver
            if (w[NR] >= MAXR) return Stop(w, TOO_BIG);
            int r = w[NR], q = RO + r * RSZ;
            w[q + R_START] = start; w[q + R_LEN] = u; w[q + R_LV] = w[ED + start / 2 * ES + E_L]; w[q + R_AREA] = HBGrid.Round(area / 100);
            w[q + R_HAS] = 0; w[q + R_DOORS] = 0; w[q + R_KIND] = 0; w[q + R_SW] = 0;
            for (int k = 0; k < n; k++) { w[HA + h * HSZ + H_ROOM] = r; h = w[HA + h * HSZ + H_NEXT]; }
            w[NR] = r + 1;
            return n * 8;
        }

        static bool InRoom(int[] w, int r, double x, double y)
        {
            int start = w[RO + r * RSZ + R_START], h = start;
            bool on = false, first = true;
            while (first || h != start)
            {
                first = false;
                int a = NO_ + From(w, h) * NSZ, b = NO_ + To(w, h) * NSZ;
                if ((w[a + 1] > y) != (w[b + 1] > y) && x < w[a] + (y - w[a + 1]) * (w[b] - w[a]) / (w[b + 1] - w[a + 1])) on = !on;
                h = w[HA + h * HSZ + H_NEXT];
            }
            return on;
        }

        static int RoomAt(int[] w, int lv, double x, double y)
        {
            for (int r = 0; r < w[NR]; r++) if (w[RO + r * RSZ + R_LV] == lv && InRoom(w, r, x, y)) return r;
            return -1;
        }

        /// Half the size of a piece along its facing (0) or across it (1).
        static double Half(int[] t, int[] w, int f, int which)
        {
            int o = w[FU + f * FS + F_REC];
            if (o < 0) return HBSchema.FurnitureSize(w[FU + f * FS + F_TYPE], 1 - which) * 0.5; // one this press adds
            if (w[FU + f * FS + F_TYPE] == STAIR) return t[o + (which == 0 ? HBSchema.S_RUN : HBSchema.S_WIDTH)] * 0.5;
            return t[o + (which == 0 ? HBSchema.U_D : HBSchema.U_W)] * 0.5;
        }

        static bool UsesWater(int type)
        {
            return type == HBSchema.FU_SINK || type == HBSchema.FU_TOILET || type == HBSchema.FU_SHOWER || type == HBSchema.FU_BATH || type == HBSchema.FU_WASHER || type == HBSchema.FU_DISHWASHER || type == HBSchema.FU_WATER_HEATER;
        }

        // unit vector from a half edge into its room
        static double FaceX(int[] w, int h)
        {
            int a = NO_ + From(w, h) * NSZ, b = NO_ + To(w, h) * NSZ;
            double dx = w[b] - w[a], dy = w[b + 1] - w[a + 1];
            return -dy / System.Math.Sqrt(dx * dx + dy * dy);
        }
        static double FaceY(int[] w, int h)
        {
            int a = NO_ + From(w, h) * NSZ, b = NO_ + To(w, h) * NSZ;
            double dx = w[b] - w[a], dy = w[b + 1] - w[a + 1];
            return dx / System.Math.Sqrt(dx * dx + dy * dy);
        }

        /// Finds the room of a piece of furniture and the wall at its back.
        static int Attach(int[] t, int[] w, int f)
        {
            int q = FU + f * FS, lv = w[q + F_LV], type = w[q + F_TYPE], cost = 20 + w[NR] * 6;
            int room = RoomAt(w, lv, w[q + F_X], w[q + F_Y]);
            w[q + F_ROOM] = room;
            if (room >= 0) w[RO + room * RSZ + R_HAS] = w[RO + room * RSZ + R_HAS] | (1 << type);
            double c = HBStore.Cos(w[q + F_ROT]), s = HBStore.Sin(w[q + F_ROT]), hd = Half(t, w, f, 0), hw = Half(t, w, f, 1), best = 1e9;
            w[q + F_H] = -1;
            for (int h = 2 * w[LV + lv * LS + L_E0]; h < 2 * w[LV + lv * LS + L_E1]; h++)
            {
                if (room >= 0 && w[HA + h * HSZ + H_ROOM] != room) continue;
                int e = ED + h / 2 * ES;
                if ((w[e + E_OK] & DECK) == 0) continue;
                cost += 20;
                int a = NO_ + From(w, h) * NSZ;
                double nx = FaceX(w, h), ny = FaceY(w, h), ux = ny, uy = -nx, len = w[e + E_S1] - w[e + E_S0];
                double px = w[q + F_X] - w[a], py = w[q + F_Y] - w[a + 1], along = px * ux + py * uy, off = px * nx + py * ny;
                if (off < 0) continue;
                double front = c * nx + s * ny, side = c * ux + s * uy;
                double gap = off - hd * System.Math.Abs(front) - hw * System.Math.Abs(side) - w[e + E_HALF], wide = hd * System.Math.Abs(side) + hw * System.Math.Abs(front);
                double score = System.Math.Abs(gap) + (1 - front) * 400 + (along < 0 ? -along : along > len ? along - len : 0);
                if (len < 200) score += 300;
                if (score >= best) continue;
                best = score;
                w[q + F_H] = h; w[q + F_GAP] = HBGrid.Round(gap);
                double at = h % 2 == 0 ? w[e + E_S0] + along : w[e + E_S1] - along;
                w[q + F_S] = HBGrid.Round(at); w[q + F_S0] = HBGrid.Round(at - wide); w[q + F_S1] = HBGrid.Round(at + wide);
            }
            return cost;
        }

        static bool Has(int[] w, int r, int type) { return (w[RO + r * RSZ + R_HAS] & (1 << type)) != 0; }

        static int Kind(int[] w, int r)
        {
            int q = RO + r * RSZ, start = w[q + R_START], h = start, doors = 0, cost = 5;
            bool first = true;
            while (first || h != start)
            {
                first = false;
                int e = ED + h / 2 * ES, wr = WA + w[e + E_W] * WS;
                for (int k = w[wr + W_O0]; k < w[wr + W_O1]; k++)
                {
                    int p = OP + k * OS, mid = (w[p + O_S0] + w[p + O_S1]) / 2;
                    if (w[p + O_TYPE] != HBSchema.OP_WINDOW && mid >= w[e + E_S0] && mid < w[e + E_S1]) doors++;
                }
                cost += 5 + 4 * (w[wr + W_O1] - w[wr + W_O0]);
                h = w[HA + h * HSZ + H_NEXT];
            }
            w[q + R_DOORS] = doors;
            bool wet = Has(w, r, HBSchema.FU_TOILET) || Has(w, r, HBSchema.FU_SHOWER) || Has(w, r, HBSchema.FU_BATH);
            bool lived = Has(w, r, HBSchema.FU_BED) || Has(w, r, HBSchema.FU_SOFA) || Has(w, r, HBSchema.FU_DESK) || Has(w, r, HBSchema.FU_TABLE) || Has(w, r, HBSchema.FU_WASHER) || Has(w, r, HBSchema.FU_TV);
            int kind = K_ROOM;
            if (Has(w, r, HBSchema.FU_STOVE) || Has(w, r, HBSchema.FU_FRIDGE) || (Has(w, r, HBSchema.FU_SINK) && !wet && Has(w, r, HBSchema.FU_CABINET))) kind = K_KITCHEN;
            else if (wet) kind = K_BATH;
            else if (lived) kind = K_ROOM;
            else if (Has(w, r, STAIR) || doors >= 3) kind = K_HALL;
            else if (w[q + R_AREA] < 25000) kind = K_CLOSET; // 2.5 m2
            w[q + R_KIND] = kind;
            return cost;
        }

        // ---- points on walls ----

        /// Point at s along an edge into PX, PY.
        static void At(int[] w, int e, int s)
        {
            int g = ED + e * ES, a = NO_ + w[g + E_A] * NSZ, b = NO_ + w[g + E_B] * NSZ;
            double k = (double)(s - w[g + E_S0]) / (w[g + E_S1] - w[g + E_S0]);
            w[PX] = HBGrid.Round(w[a] + (w[b] - w[a]) * k); w[PY] = HBGrid.Round(w[a + 1] + (w[b + 1] - w[a + 1]) * k);
        }

        /// The place on an edge nearest to a point, as s.
        static int Along(int[] w, int e, double x, double y)
        {
            int g = ED + e * ES, a = NO_ + w[g + E_A] * NSZ, b = NO_ + w[g + E_B] * NSZ;
            double dx = w[b] - w[a], dy = w[b + 1] - w[a + 1], k = ((x - w[a]) * dx + (y - w[a + 1]) * dy) / (dx * dx + dy * dy);
            if (k < 0) k = 0;
            if (k > 1) k = 1;
            return HBGrid.Round(w[g + E_S0] + k * (w[g + E_S1] - w[g + E_S0]));
        }

        /// s kept on the edge, and margin away from its ends where there is room.
        static int Keep(int[] w, int e, int s, int margin)
        {
            int g = ED + e * ES, lo = w[g + E_S0] + margin, hi = w[g + E_S1] - margin;
            return lo > hi ? (w[g + E_S0] + w[g + E_S1]) / 2 : s < lo ? lo : s > hi ? hi : s;
        }

        static double Off(int[] w, double x, double y) { double dx = w[PX] - x, dy = w[PY] - y; return System.Math.Sqrt(dx * dx + dy * dy); }

        /// No opening of this wall touches the rectangle s = lo..hi, z = z0..z1.
        static bool Free(int[] w, int e, int lo, int hi, int z0, int z1)
        {
            int wr = WA + w[ED + e * ES + E_W] * WS;
            for (int k = w[wr + W_O0]; k < w[wr + W_O1]; k++)
            {
                int p = OP + k * OS;
                if (w[p + O_S0] < hi && w[p + O_S1] > lo && w[p + O_Z0] < z1 && w[p + O_Z1] > z0) return false;
            }
            return true;
        }

        /// Where a line starting at (s, z) in a wall can go up to the top: s itself, or the nearest place it
        /// can reach sideways without meeting an opening. -1 when there is none.
        static int WayUp(int[] w, int e, int s, int z)
        {
            int g = ED + e * ES, lo = w[g + E_S0] + 90, hi = w[g + E_S1] - 90, top = w[g + E_TOP];
            bool left = true, right = true;
            for (int d = 0; d <= 2400 && (left || right); d += 60)
            {
                if (right) { if (s + d > hi || !Free(w, e, s, s + d + 20, z - 25, z + 25)) right = false; else if (Free(w, e, s + d - 20, s + d + 20, z, top)) return s + d; }
                if (left && d > 0) { if (s - d < lo || !Free(w, e, s - d - 20, s, z - 25, z + 25)) left = false; else if (Free(w, e, s - d - 20, s - d + 20, z, top)) return s - d; }
            }
            return -1;
        }

        /// A free place at a wall for the panel or the water heater: enough wall, nothing in front of it, not
        /// behind a door. half: half its width, deep: room it needs in front. Best one into QE, QS, XH.
        static int Spot(int[] t, int[] w, int h, int half, int deep, int panel)
        {
            int r = w[HA + h * HSZ + H_ROOM], e = h / 2, g = ED + e * ES, pass = w[PASS], cost = 10;
            if (r < 0 || (w[g + E_OK] & (CEIL + DECK)) != CEIL + DECK) return 1;
            int kind = w[RO + r * RSZ + R_KIND], score = 0;
            bool laundry = Has(w, r, HBSchema.FU_WASHER) || Has(w, r, HBSchema.FU_DRYER) || Has(w, r, HBSchema.FU_WATER_HEATER);
            if (panel != 0)
            {
                if (kind == K_BATH || (kind == K_CLOSET && pass == 0)) return 1; // never in a bathroom
                score = laundry ? 0 : kind == K_HALL ? 800 : kind == K_KITCHEN ? 1200 : 2000;
                if (w[HA + (h % 2 == 0 ? h + 1 : h - 1) * HSZ + H_ROOM] >= 0) score += 1500; // the supply comes in through an outside wall
            }
            else
            {
                score = laundry ? 0 : kind == K_CLOSET ? 200 : kind == K_KITCHEN ? 800 : kind == K_BATH ? 900 : kind == K_HALL ? 1500 : 3000;
                if (w[HA + (h % 2 == 0 ? h + 1 : h - 1) * HSZ + H_ROOM] >= 0) score += 300;
            }
            double nx = FaceX(w, h), ny = FaceY(w, h), ux = ny, uy = -nx;
            int lo = w[g + E_S0] + half + 90, hi = w[g + E_S1] - half - 90;
            for (int s = lo; s <= hi; s += 100)
            {
                int c = score + System.Math.Min(s - lo, hi - s) / 10;
                if (c >= w[BEST]) continue;
                cost += 12 + w[NU] * 3;
                if (!Free(w, e, s - half - 40, s + half + 40, 0, w[g + E_TOP])) continue;
                At(w, e, s);
                double x = w[PX], y = w[PY], mx = x + nx * (w[g + E_HALF] + deep * 0.5), my = y + ny * (w[g + E_HALF] + deep * 0.5);
                bool ok = true;
                for (int f = 0; f < w[NU] && ok && pass < 2; f++)
                {
                    int q = FU + f * FS;
                    if (w[q + F_LV] != 0 || w[q + F_TYPE] == HBSchema.FU_RUG || (panel != 0 && pass > 0)) continue;
                    double cs = HBStore.Cos(w[q + F_ROT]), sn = HBStore.Sin(w[q + F_ROT]), hd = Half(t, w, f, 0), hw = Half(t, w, f, 1), dx = w[q + F_X] - mx, dy = w[q + F_Y] - my;
                    double along = System.Math.Abs(dx * ux + dy * uy) - hd * System.Math.Abs(cs * ux + sn * uy) - hw * System.Math.Abs(cs * uy - sn * ux) - half;
                    double away = System.Math.Abs(dx * nx + dy * ny) - hd * System.Math.Abs(cs * nx + sn * ny) - hw * System.Math.Abs(cs * ny - sn * nx) - deep * 0.5;
                    if (along < 0 && away < 0) ok = false;
                }
                for (int k = 0; k < w[NO] && ok && pass == 0; k++)
                {
                    // clear of the leaf of every door
                    int p = OP + k * OS, o = w[p + O_REC];
                    if (w[p + O_TYPE] == HBSchema.OP_WINDOW || t[o + HBSchema.LEVEL] != w[LV + L_ID]) continue;
                    int wall = HBStore.Find(t, t[o + HBSchema.O_WALL]);
                    double len = HBStore.WallLength(t, wall), m = (w[p + O_S0] + w[p + O_S1]) * 0.5 / len;
                    double dx = t[wall + HBSchema.X0] + m * (t[wall + HBSchema.X1] - t[wall + HBSchema.X0]) - mx, dy = t[wall + HBSchema.Y0] + m * (t[wall + HBSchema.Y1] - t[wall + HBSchema.Y0]) - my;
                    if (dx * dx + dy * dy < 810000) ok = false;
                }
                for (int d = 0; d < w[ND] && ok && panel == 0; d++)
                {
                    int q = DE + d * DS;
                    if (w[q + D_TYPE] == HBSchema.EL_PANEL && w[q + D_LV] == 0) { double dx = w[q + D_X] - x, dy = w[q + D_Y] - y; if (dx * dx + dy * dy < 810000) ok = false; }
                }
                if (!ok) continue;
                if (panel != 0 && w[NL] > 1)
                {
                    int u = Nearest(w, 1, x, y, CEIL);
                    bool above = false;
                    if (u >= 0) { int us = Along(w, u, x, y); At(w, u, us); above = Off(w, x, y) <= 60 && Free(w, u, us - 200, us + 200, 0, w[ED + u * ES + E_TOP]); }
                    if (!above) c += 1000;
                    if (c >= w[BEST]) continue;
                }
                w[BEST] = c; w[QE] = e; w[QS] = s; w[XH] = h;
            }
            return cost;
        }

        // ================================================================ the trunk: a shortest path tree along the walls

        /// Starts a tree on a level from the point s on edge e; edges must allow bit. Goes on at phase ret.
        static void Tree(int[] w, int lv, int e, int s, int bit, int ret)
        {
            w[DL] = lv; w[RE] = e; w[RS] = s; w[DBIT] = bit; w[RET] = ret; w[PH] = P_TREE;
            for (int n = w[LV + lv * LS + L_N0]; n < w[LV + lv * LS + L_N1]; n++) { int q = NO_ + n * NSZ; w[q + N_DIST] = FAR; w[q + N_PREV] = -1; w[q + N_DONE] = 0; w[q + N_HOP] = 0; }
            int g = ED + e * ES, a = NO_ + w[g + E_A] * NSZ, b = NO_ + w[g + E_B] * NSZ;
            w[a + N_DIST] = s - w[g + E_S0]; w[a + N_PREV] = e;
            w[b + N_DIST] = w[g + E_S1] - s; w[b + N_PREV] = e;
        }

        static int TreeStep(int[] w)
        {
            int lv = w[DL], n0 = w[LV + lv * LS + L_N0], n1 = w[LV + lv * LS + L_N1], best = -1, least = FAR;
            for (int n = n0; n < n1; n++) { int q = NO_ + n * NSZ; if (w[q + N_DONE] == 0 && w[q + N_DIST] < least) { least = w[q + N_DIST]; best = n; } }
            if (best < 0) return Bridge(w, n0, n1);
            w[NO_ + best * NSZ + N_DONE] = 1;
            int e0 = w[LV + lv * LS + L_E0], e1 = w[LV + lv * LS + L_E1], bit = w[DBIT];
            for (int e = e0; e < e1; e++)
            {
                int g = ED + e * ES, a = w[g + E_A], b = w[g + E_B];
                if ((a != best && b != best) || (w[g + E_OK] & bit) == 0) continue;
                int o = NO_ + (a == best ? b : a) * NSZ, d = least + w[g + E_S1] - w[g + E_S0];
                if (d < w[o + N_DIST]) { w[o + N_DIST] = d; w[o + N_PREV] = e; }
            }
            return 5 + (n1 - n0) + 2 * (e1 - e0);
        }

        /// Walls that touch nothing else are reached by a straight run in the floor or ceiling space.
        static int Bridge(int[] w, int n0, int n1)
        {
            int from = -1, to = -1, lv = w[DL], hole = w[DBIT] == CEIL ? lv + 1 : lv, cost = 20;
            double least = 1e18;
            for (int n = n0; n < n1; n++)
            {
                int q = NO_ + n * NSZ;
                if (w[q + N_DONE] != 0) continue;
                for (int m = n0; m < n1; m++)
                {
                    int p = NO_ + m * NSZ;
                    if (w[p + N_DONE] == 0) continue;
                    double dx = w[p] - w[q], dy = w[p + 1] - w[q + 1], d = dx * dx + dy * dy;
                    cost += 3;
                    if (d >= least || InHole(w, hole, w[p], w[p + 1], w[q], w[q + 1])) continue;
                    // it has to stay inside the house
                    cost += 30;
                    if (RoomAt(w, lv, w[p] - dx * 0.5, w[p + 1] - dy * 0.5) < 0 || RoomAt(w, lv, w[p] - dx * 0.2, w[p + 1] - dy * 0.2) < 0 || RoomAt(w, lv, w[p] - dx * 0.8, w[p + 1] - dy * 0.8) < 0) continue;
                    least = d; from = m; to = n;
                }
            }
            if (to < 0) { w[PH] = w[RET]; return cost; }
            w[NO_ + to * NSZ + N_DIST] = w[NO_ + from * NSZ + N_DIST] + HBGrid.Round(System.Math.Sqrt(least));
            w[NO_ + to * NSZ + N_PREV] = -2 - from;
            return cost;
        }

        /// How far the point s on edge e is from the root, along the tree. FAR when it cannot be reached.
        static int Dist(int[] w, int e, int s)
        {
            int g = ED + e * ES;
            if (w[g + E_L] != w[DL]) return FAR;
            if (e == w[RE]) return s > w[RS] ? s - w[RS] : w[RS] - s;
            if ((w[g + E_OK] & w[DBIT]) == 0) return FAR;
            int a = w[NO_ + w[g + E_A] * NSZ + N_DIST], b = w[NO_ + w[g + E_B] * NSZ + N_DIST];
            if (a >= FAR && b >= FAR) return FAR;
            return System.Math.Min(a + s - w[g + E_S0], b + w[g + E_S1] - s);
        }

        /// Forgets which parts of the tree are in use. at: where this line starts on the root edge.
        static void Uncover(int[] w, int at)
        {
            int lv = w[DL];
            for (int e = w[LV + lv * LS + L_E0]; e < w[LV + lv * LS + L_E1]; e++) { int g = ED + e * ES; w[g + E_CA] = w[g + E_S0]; w[g + E_CB] = w[g + E_S1]; w[g + E_DA] = 0; w[g + E_DB] = 0; }
            for (int n = w[LV + lv * LS + L_N0]; n < w[LV + lv * LS + L_N1]; n++) w[NO_ + n * NSZ + N_HOP] = 0;
            w[RLO] = at; w[RHI] = at; w[RSIZE] = 0; w[SEG0] = w[NOUT];
        }

        static void RootTo(int[] w, int s, int size)
        {
            if (s < w[RLO]) w[RLO] = s;
            if (s > w[RHI]) w[RHI] = s;
            if (size > w[RSIZE]) w[RSIZE] = size;
        }

        /// Brings a line of this size from the root to the point s on edge e.
        static void Tap(int[] w, int e, int s, int size)
        {
            int g = ED + e * ES;
            if (e == w[RE]) { RootTo(w, s, size); return; }
            int a = w[g + E_A], b = w[g + E_B], n;
            if (w[NO_ + a * NSZ + N_DIST] + s - w[g + E_S0] <= w[NO_ + b * NSZ + N_DIST] + w[g + E_S1] - s)
            {
                n = a;
                if (s > w[g + E_CA]) w[g + E_CA] = s;
                if (size > w[g + E_DA]) w[g + E_DA] = size;
            }
            else
            {
                n = b;
                if (s < w[g + E_CB]) w[g + E_CB] = s;
                if (size > w[g + E_DB]) w[g + E_DB] = size;
            }
            for (int guard = 0; guard < MAXN; guard++)
            {
                int q = NO_ + n * NSZ, pe = w[q + N_PREV];
                if (pe <= -2) { if (size > w[q + N_HOP]) w[q + N_HOP] = size; n = -2 - pe; continue; }
                int p = ED + pe * ES;
                if (pe == w[RE]) { RootTo(w, w[p + E_A] == n ? w[p + E_S0] : w[p + E_S1], size); return; }
                if (w[p + E_B] == n)
                {
                    if (w[p + E_CA] == w[p + E_S1] && w[p + E_DA] >= size) return;
                    w[p + E_CA] = w[p + E_S1];
                    if (size > w[p + E_DA]) w[p + E_DA] = size;
                    n = w[p + E_A];
                }
                else
                {
                    if (w[p + E_CB] == w[p + E_S0] && w[p + E_DB] >= size) return;
                    w[p + E_CB] = w[p + E_S0];
                    if (size > w[p + E_DB]) w[p + E_DB] = size;
                    n = w[p + E_B];
                }
            }
        }

        /// Height of the tree at a distance from its root: level for cables and water, rising for drains.
        static int Height(int[] w, int d) { return w[ZR] + HBGrid.Round(d * (double)w[FALL] / 1000); }

        /// Draws the parts of the tree in use. size 0: the size each part was tapped with.
        static void Draw(int[] w, int kind, int type, int size)
        {
            int lv = w[DL];
            if (w[RLO] < w[RS] && w[RLO] < w[RHI]) Piece(w, lv, w[RE], w[RLO], System.Math.Min(w[RS], w[RHI]), kind, type, size == 0 ? w[RSIZE] : size);
            if (w[RHI] > w[RS] && w[RLO] < w[RHI]) Piece(w, lv, w[RE], w[RHI], System.Math.Max(w[RS], w[RLO]), kind, type, size == 0 ? w[RSIZE] : size);
            for (int e = w[LV + lv * LS + L_E0]; e < w[LV + lv * LS + L_E1]; e++)
            {
                if (e == w[RE]) continue;
                int g = ED + e * ES;
                if (w[g + E_CA] > w[g + E_S0]) Piece(w, lv, e, w[g + E_CA], w[g + E_S0], kind, type, size == 0 ? w[g + E_DA] : size);
                if (w[g + E_CB] < w[g + E_S1]) Piece(w, lv, e, w[g + E_CB], w[g + E_S1], kind, type, size == 0 ? w[g + E_DB] : size);
            }
            for (int n = w[LV + lv * LS + L_N0]; n < w[LV + lv * LS + L_N1]; n++)
            {
                int q = NO_ + n * NSZ;
                if (w[q + N_HOP] == 0) continue;
                int p = NO_ + (-2 - w[q + N_PREV]) * NSZ;
                Seg(w, kind, lv, type, size == 0 ? w[q + N_HOP] : size, w[q], w[q + 1], Height(w, w[q + N_DIST]), w[p], w[p + 1], Height(w, w[p + N_DIST]));
            }
        }

        /// From the far end towards the root, so drains are written the way the water goes.
        static void Piece(int[] w, int lv, int e, int far, int near, int kind, int type, int size)
        {
            At(w, e, far);
            int x = w[PX], y = w[PY], z = Height(w, Dist(w, e, far));
            At(w, e, near);
            Seg(w, kind, lv, type, size, x, y, z, w[PX], w[PY], Height(w, Dist(w, e, near)));
        }

        /// Adds a line, joined to one of the same net when they run straight on, so a long wall is one record.
        static void Seg(int[] w, int kind, int lv, int type, int size, int x0, int y0, int z0, int x1, int y1, int z1)
        {
            if (x0 == x1 && y0 == y1 && z0 == z1) return;
            int id = w[LV + lv * LS + L_ID];
            for (int i = w[SEG0]; i < w[NOUT]; i++)
            {
                int q = OU + i * OSZ;
                if (w[q] != kind || w[q + 1] != id || w[q + 8] != type || w[q + 9] != size) continue;
                bool after = w[q + 5] == x0 && w[q + 6] == y0 && w[q + 7] == z0, before = w[q + 2] == x1 && w[q + 3] == y1 && w[q + 4] == z1;
                bool head = w[q + 2] == x0 && w[q + 3] == y0 && w[q + 4] == z0, tail = w[q + 5] == x1 && w[q + 6] == y1 && w[q + 7] == z1;
                if (!after && !before && !head && !tail) continue;
                if (!after && !before && kind == HBSchema.K_PLUMBING && type == HBSchema.PL_DRAIN) continue; // two drains that meet, not one that runs on
                // the shared point is s; a and b are the outer ends
                bool start = after || head, last = after || tail;
                int sx = start ? x0 : x1, sy = start ? y0 : y1, sz = start ? z0 : z1;
                int ax = last ? w[q + 2] : w[q + 5], ay = last ? w[q + 3] : w[q + 6], az = last ? w[q + 4] : w[q + 7];
                int bx = start ? x1 : x0, by = start ? y1 : y0, bz = start ? z1 : z0;
                double dx = bx - ax, dy = by - ay, dz = bz - az, l2 = dx * dx + dy * dy + dz * dz;
                if (l2 == 0) continue;
                double k = ((sx - ax) * dx + (sy - ay) * dy + (sz - az) * dz) / l2;
                if (k <= 0 || k >= 1) continue;
                double ex = ax + k * dx - sx, ey = ay + k * dy - sy, ez = az + k * dz - sz;
                if (ex * ex + ey * ey + ez * ez > 5) continue;
                // take the old one out and add the longer one, which may meet another; the direction stays
                w[NOUT] = w[NOUT] - 1;
                int end = OU + w[NOUT] * OSZ;
                for (int c = 0; c < OSZ; c++) w[q + c] = w[end + c];
                x0 = last ? ax : bx; y0 = last ? ay : by; z0 = last ? az : bz;
                x1 = last ? bx : ax; y1 = last ? by : ay; z1 = last ? bz : az;
                i = w[SEG0] - 1;
            }
            Out(w, kind, id, x0, y0, z0, x1, y1, z1, type, size);
        }

        static void Out(int[] w, int kind, int level, int a, int b, int c, int d, int e, int f, int g, int h)
        {
            if (w[NOUT] >= MAXT) { w[STATE] = FULL; return; }
            int q = OU + w[NOUT] * OSZ;
            w[q] = kind; w[q + 1] = level; w[q + 2] = a; w[q + 3] = b; w[q + 4] = c; w[q + 5] = d; w[q + 6] = e; w[q + 7] = f; w[q + 8] = g; w[q + 9] = h;
            w[q + 10] = 1; w[q + 11] = 0;
            w[NOUT] = w[NOUT] + 1;
        }

        // ---- from one storey to the next ----

        /// Looks for a wall point on level k near (TX, TY) where a line can go straight up through the wall,
        /// and the wall point on the level above that it meets. Results: QE, QS below, UE, US above, BEST.
        static void Column(int[] w, int k, int half, int mode, int ret)
        {
            w[CK] = k; w[CHALF] = half; w[CMODE] = mode; w[COL_RET] = ret; w[BEST] = FAR; w[QE] = -1;
            w[OFFC] = w[LV + k * LS + L_E0]; w[PH] = P_COLUMN;
        }

        static int ColumnStep(int[] t, int[] w)
        {
            int e = w[OFFC], k = w[CK], half = w[CHALF], mode = w[CMODE], cost = 5;
            if (e >= w[LV + k * LS + L_E1]) { w[PH] = w[COL_RET]; return 1; }
            w[OFFC] = e + 1;
            int g = ED + e * ES, need = mode == COL_CABLE ? CEIL : CEIL + DECK, lo = w[g + E_S0] + half, hi = w[g + E_S1] - half;
            if ((w[g + E_OK] & need) != need || lo > hi) return 1;
            int bit = mode == COL_CABLE ? CEIL : DECK, first = Along(w, e, w[TX], w[TY]);
            At(w, e, first);
            if (Off(w, w[TX], w[TY]) >= w[BEST]) return 5; // no point of this edge can be nearer
            first = Keep(w, e, first, half);
            for (int side = 0; side < 2; side++)
                for (int s = side == 0 ? first : first - 150; s >= lo && s <= hi; s += side == 0 ? 150 : -150)
                {
                    At(w, e, s);
                    int x = w[PX], y = w[PY];
                    double c = Off(w, w[TX], w[TY]);
                    if (c >= w[BEST]) break; // and it only gets worse this way
                    cost += 8;
                    if (!Free(w, e, s - half, s + half, 0, w[g + E_TOP]) || Upright(w, k, x, y, 0) == 2) continue;
                    if (mode == COL_WATER && Off(w, w[AX], w[AY]) < 260) continue;
                    int ue = Nearest(w, k + 1, x, y, bit);
                    cost += 2 * (w[LV + (k + 1) * LS + L_E1] - w[LV + (k + 1) * LS + L_E0]);
                    if (ue < 0) continue;
                    int us = Along(w, ue, x, y);
                    At(w, ue, us);
                    double link = Off(w, x, y);
                    if (link > 60 && InHole(w, k + 1, x, y, w[PX], w[PY])) continue;
                    if (mode == COL_CABLE)
                    {
                        // the wall above must be free too: along it under the floor until it is
                        int top = w[ED + ue * ES + E_TOP], u0 = w[ED + ue * ES + E_S0] + half, u1 = w[ED + ue * ES + E_S1] - half, to = -1;
                        for (int d = 0; d <= 1800 && to < 0; d += 100)
                        {
                            if (us + d >= u0 && us + d <= u1 && Free(w, ue, us + d - half, us + d + half, 0, top)) to = us + d;
                            else if (us - d >= u0 && us - d <= u1 && Free(w, ue, us - d - half, us - d + half, 0, top)) to = us - d;
                        }
                        cost += 10;
                        if (to < 0) c += 60000;
                        else { link += to > us ? to - us : us - to; us = to; }
                    }
                    c += 3 * link;
                    if (mode == COL_STACK && c < w[BEST] && !Clear(t, w, k + 1, ue, us, 0)) c += 3000;
                    if (c >= w[BEST]) continue;
                    w[BEST] = HBGrid.Round(c); w[QE] = e; w[QS] = s; w[UE] = ue; w[US] = us;
                }
            return cost;
        }

        /// Edge of a level nearest to a point, among those that allow bit; -1 when there is none.
        static int Nearest(int[] w, int lv, double x, double y, int bit)
        {
            int best = -1;
            double least = 1e18;
            for (int e = w[LV + lv * LS + L_E0]; e < w[LV + lv * LS + L_E1]; e++)
            {
                int g = ED + e * ES;
                if ((w[g + E_OK] & bit) != bit) continue;
                int a = NO_ + w[g + E_A] * NSZ, b = NO_ + w[g + E_B] * NSZ;
                double dx = w[b] - w[a], dy = w[b + 1] - w[a + 1], px = x - w[a], py = y - w[a + 1], k = (px * dx + py * dy) / (dx * dx + dy * dy);
                if (k < 0) k = 0;
                if (k > 1) k = 1;
                px -= k * dx; py -= k * dy;
                double d = px * px + py * py;
                if (d < least) { least = d; best = e; }
            }
            return best;
        }

        /// 0 no wall at this point of a level, 1 a wall that is free from z up, 2 an opening of some wall there.
        static int Upright(int[] w, int lv, double x, double y, int z)
        {
            int on = 0;
            for (int e = w[LV + lv * LS + L_E0]; e < w[LV + lv * LS + L_E1]; e++)
            {
                int g = ED + e * ES, a = NO_ + w[g + E_A] * NSZ, b = NO_ + w[g + E_B] * NSZ;
                if (x < System.Math.Min(w[a], w[b]) - 60 || x > System.Math.Max(w[a], w[b]) + 60 || y < System.Math.Min(w[a + 1], w[b + 1]) - 60 || y > System.Math.Max(w[a + 1], w[b + 1]) + 60) continue;
                int s = Along(w, e, x, y);
                At(w, e, s);
                if (Off(w, x, y) > 60) continue;
                if (!Free(w, e, s - 40, s + 40, z, w[g + E_TOP])) return 2;
                on = 1;
            }
            return on;
        }

        /// Can a vent go up from (s, z) in this wall and out of the roof without coming out in a room?
        static bool Clear(int[] t, int[] w, int lv, int e, int s, int z)
        {
            int g = ED + e * ES;
            if (s < w[g + E_S0] || s > w[g + E_S1] || !Free(w, e, s - 40, s + 40, z, w[g + E_TOP]) || (w[g + E_OK] & CEIL) == 0) return false;
            At(w, e, s);
            int x = w[PX], y = w[PY];
            if (Upright(w, lv, x, y, z) == 2) return false;
            for (int k = lv + 1; k < w[NL]; k++)
            {
                int up = Upright(w, k, x, y, 0);
                if (up == 2 || (up == 0 && (RoomAt(w, k, x, y) >= 0 || HBGeom.OnFloor(t, w[LV + k * LS + L_ID], x, y)))) return false;
            }
            return true;
        }

        // ================================================================ wiring

        static int Wire(int[] t, int[] w, int ph)
        {
            int i = w[I];
            if (ph == P_DEVICES)
            {
                if (i >= w[ND]) { w[RAWS] = w[ND]; Go(w, P_OUTLETS); return 1; } // RAWS: how many were placed by hand
                w[I] = i + 1;
                return Placed(t, w, i);
            }
            if (ph == P_OUTLETS)
            {
                if (i >= w[NR]) { Go(w, P_SPECIAL); return 1; }
                w[I] = i + 1;
                return Outlets(t, w, i);
            }
            if (ph == P_SPECIAL)
            {
                if (i >= w[NU]) { Go(w, P_SWITCH); return 1; }
                w[I] = i + 1;
                return Special(t, w, i);
            }
            if (ph == P_SWITCH)
            {
                if (i >= w[NE]) { Go(w, P_ROOMSWITCH); return 1; }
                w[I] = i + 1;
                return Switches(t, w, i);
            }
            if (ph == P_ROOMSWITCH)
            {
                if (i >= w[NR]) { Go(w, P_LIGHT); return 1; }
                w[I] = i + 1;
                return RoomSwitch(t, w, i);
            }
            if (ph == P_LIGHT)
            {
                if (i >= w[NR])
                {
                    Go(w, P_PANEL);
                    w[PANEL] = -1; w[BEST] = FAR; w[QE] = -1; w[PASS] = 0;
                    for (int d = 0; d < w[ND]; d++) if (w[PANEL] < 0 && w[DE + d * DS + D_TYPE] == HBSchema.EL_PANEL && w[DE + d * DS + D_H] >= 0) w[PANEL] = d;
                    return 1;
                }
                w[I] = i + 1;
                return Lights(w, i);
            }
            if (ph == P_PANEL)
            {
                if (w[PANEL] >= 0) { Go(w, P_CIRCUITS); return 1; }
                if (i < 2 * w[LV + L_E1]) { w[I] = i + 1; return Spot(t, w, i, 230, 914, 1); } // 36 inches of room in front
                if (w[QE] < 0) { w[PASS] = w[PASS] + 1; w[I] = 0; return w[PASS] > 1 ? Stop(w, NO_PANEL) : 1; }
                // take away outlets and switches that the panel would cover
                int n = w[RAWS];
                for (int d = w[RAWS]; d < w[ND]; d++)
                {
                    int q = DE + d * DS;
                    if (w[q + D_H] == w[XH] && w[q + D_S] - w[QS] < 320 && w[QS] - w[q + D_S] < 320 && w[q + D_Z] > 900) continue;
                    if (n != d) for (int c = 0; c < DS; c++) w[DE + n * DS + c] = w[q + c];
                    n++;
                }
                w[ND] = n;
                if (AddDevice(w, HBSchema.EL_PANEL, w[XH], w[QS], Z_PANEL, G_PANEL)) w[PANEL] = w[ND] - 1;
                else return Stop(w, NO_PANEL);
                return 5;
            }
            if (ph == P_CIRCUITS) return Circuits(w);
            if (ph == P_WIRECOLS)
            {
                // I = level: where the cables go up from it. J = 1 once the search is back.
                int kp = w[DE + w[PANEL] * DS + D_LV];
                if (w[J] == 1)
                {
                    if (w[BEST] >= 60000 && w[TIGHT] == 0) { w[TIGHT] = 1; w[J] = 0; return 1; } // look again with the cables closer together
                    KeepColumn(w, i); w[J] = 0; w[I] = i + 1;
                    return 2;
                }
                if (i + 1 >= w[NL]) { w[KP] = kp; w[I] = kp; w[WAY] = 1; w[PH] = P_WIRETREE; return 1; }
                if (kp <= i ? !Needed(w, i, 1) : !Needed(w, i + 1, -1)) { w[CO + i * 4] = -1; w[I] = i + 1; return 1; }
                w[TX] = w[DE + w[PANEL] * DS + D_X]; w[TY] = w[DE + w[PANEL] * DS + D_Y];
                w[J] = 1;
                Column(w, i, 40 + w[NC] * Pitch(w) / 2, COL_CABLE, P_WIRECOLS);
                return 2;
            }
            if (ph == P_WIRETREE)
            {
                // I = level, going up from the panel first and then down
                int e, s;
                if (i == w[KP]) { e = w[DE + w[PANEL] * DS + D_H] / 2; s = PanelS(w); }
                else { int c = CO + (w[WAY] > 0 ? i - 1 : i) * 4 + (w[WAY] > 0 ? 2 : 0); e = w[c]; s = w[c + 1]; }
                w[J] = 0;
                Tree(w, i, e, s, CEIL, P_CABLE);
                return w[NN];
            }
            if (ph == P_CABLE)
            {
                if (w[J] >= w[NC]) { w[PH] = P_WIREUP; return 1; }
                w[J] = w[J] + 1;
                return Cable(t, w, i, w[J] - 1);
            }
            // P_WIREUP: on to the next level
            if (w[WAY] > 0)
            {
                if (i + 1 < w[NL] && Needed(w, i, 1) && w[CO + i * 4] >= 0) { RiseUp(w, i); w[I] = i + 1; w[PH] = P_WIRETREE; return 60; }
                for (int k = i + 1; k < w[NL]; k++) MissLevel(w, k);
                w[WAY] = -1; i = w[KP];
            }
            if (i > 0 && Needed(w, i, -1) && w[CO + (i - 1) * 4] >= 0) { RiseDown(w, i); w[I] = i - 1; w[PH] = P_WIRETREE; return 60; }
            for (int k = i - 1; k >= 0; k--) MissLevel(w, k);
            Devices(w);
            Go(w, P_MATCH);
            return w[ND] * 4;
        }

        static void KeepColumn(int[] w, int k)
        {
            int c = CO + k * 4;
            w[c] = w[QE]; w[c + 1] = w[QS]; w[c + 2] = w[UE]; w[c + 3] = w[US];
        }

        static int PanelS(int[] w) { int p = DE + w[PANEL] * DS; return w[p + D_UP] >= 0 ? w[p + D_UP] : w[p + D_S]; }

        /// Is there a circuit above (way 1) or below (way -1) this level?
        static bool Needed(int[] w, int lv, int way)
        {
            for (int c = 0; c < w[NC]; c++) if ((w[CI + c * CSZ + C_LV] - lv) * way > 0) return true;
            return false;
        }

        static void MissLevel(int[] w, int k)
        {
            for (int d = 0; d < w[ND]; d++) if (w[DE + d * DS + D_LV] == k && w[DE + d * DS + D_C] >= 0) w[LOOSE] = w[LOOSE] + 1;
        }

        /// Distance between neighbouring circuits where they go up side by side, and a circuit's place there.
        static int Pitch(int[] w) { return System.Math.Min(30, (w[TIGHT] == 0 ? 380 : 130) / System.Math.Max(1, w[NC])); }
        static int Beside(int[] w, int c) { return (2 * c - w[NC] + 1) * Pitch(w) / 2; }

        /// Height of a circuit in the ceiling space of a level.
        static int Lane(int[] w, int k, int c)
        {
            int gap = w[LV + k * LS + L_GAP], h = w[LV + k * LS + L_H];
            if (gap < 100) return h - 160 + c * 100 / System.Math.Max(1, w[NC]); // no ceiling space: just under the top of the wall
            return h + 24 + c * System.Math.Min(16, (gap - 60) / System.Math.Max(1, w[NC]));
        }

        static int GroupOf(int[] w, int room)
        {
            int kind = room < 0 ? K_ROOM : w[RO + room * RSZ + R_KIND];
            return kind == K_KITCHEN ? G_KITCHEN : kind == K_BATH ? G_BATH : G_ROOM;
        }

        /// A device the player placed: which wall, which room, and is it wired already?
        static int Placed(int[] t, int[] w, int i)
        {
            int d = DE + i * DS, o = w[d + D_OWN], lv = w[d + D_LV], type = w[d + D_TYPE], cost = 20;
            double x = t[o + HBSchema.X0], y = t[o + HBSchema.Y0], best = 1e9;
            if (type == HBSchema.EL_LIGHT) w[d + D_ROOM] = RoomAt(w, lv, x, y);
            for (int h = 2 * w[LV + lv * LS + L_E0]; h < 2 * w[LV + lv * LS + L_E1]; h++)
            {
                int e = h / 2, a = NO_ + From(w, h) * NSZ;
                double off = (x - w[a]) * FaceX(w, h) + (y - w[a + 1]) * FaceY(w, h);
                cost += 6;
                if (off < -1 || off > w[ED + e * ES + E_HALF] + 60) continue;
                int s = Along(w, e, x, y);
                At(w, e, s);
                double miss = Off(w, x, y);
                if (miss > w[ED + e * ES + E_HALF] + 60 || miss >= best) continue;
                best = miss;
                w[d + D_H] = h; w[d + D_S] = s;
                if (type != HBSchema.EL_LIGHT) w[d + D_ROOM] = w[HA + h * HSZ + H_ROOM];
            }
            if (type == HBSchema.EL_LIGHT) { w[d + D_H] = -1; w[d + D_UP] = 0; }
            else if (w[d + D_H] >= 0) w[d + D_UP] = WayUp(w, w[d + D_H] / 2, w[d + D_S], w[d + D_ZIN]);
            w[d + D_GROUP] = type == HBSchema.EL_PANEL ? G_PANEL : type == HBSchema.EL_OUTLET ? GroupOf(w, w[d + D_ROOM]) : G_LIGHT;
            int end = HBStore.At(t[HBSchema.COUNT]);
            for (int c = HBSchema.HEADER; c < end; c += HBSchema.STRIDE)
            {
                if (t[c + HBSchema.KIND] != HBSchema.K_ELECTRICAL || t[c + HBSchema.R_TYPE] != HBSchema.EL_CABLE || t[c + HBSchema.R_AUTO] == 1 || t[c + HBSchema.LEVEL] != t[o + HBSchema.LEVEL]) continue;
                for (int side = 0; side < 2; side++)
                {
                    double dx = t[c + (side == 0 ? HBSchema.X0 : HBSchema.R_X1)] - x, dy = t[c + (side == 0 ? HBSchema.Y0 : HBSchema.R_Y1)] - y, dz = t[c + (side == 0 ? HBSchema.R_Z0 : HBSchema.R_Z1)] - w[d + D_Z];
                    if (type != HBSchema.EL_PANEL && dx * dx + dy * dy < 22500 && dz < 200 && dz > -200) w[d + D_GROUP] = -1; // the player wired it: leave it alone
                }
            }
            return cost + t[HBSchema.COUNT] * 2;
        }

        // ---- places on the way round a room ----

        static int UOf(int[] w, int h, int s) { int g = ED + h / 2 * ES; return w[HA + h * HSZ + H_U] + (h % 2 == 0 ? s - w[g + E_S0] : w[g + E_S1] - s); }

        /// Half edge at u along a room's walls into XH, place on it into XS.
        static void Find(int[] w, int r, int u)
        {
            int len = w[RO + r * RSZ + R_LEN], start = w[RO + r * RSZ + R_START], h = start;
            u = u % len;
            if (u < 0) u += len;
            bool first = true;
            while (first || h != start)
            {
                first = false;
                int g = ED + h / 2 * ES, d = u - w[HA + h * HSZ + H_U];
                if (d >= 0 && d < w[g + E_S1] - w[g + E_S0]) { w[XH] = h; w[XS] = h % 2 == 0 ? w[g + E_S0] + d : w[g + E_S1] - d; return; }
                h = w[HA + h * HSZ + H_NEXT];
            }
            w[XH] = start; w[XS] = w[ED + start / 2 * ES + (start % 2 == 0 ? E_S0 : E_S1)];
        }

        static bool AddDevice(int[] w, int type, int h, int s, int z, int group)
        {
            if (w[ND] >= MAXD) { w[STATE] = TOO_BIG; return false; }
            int d = DE + w[ND] * DS, e = h / 2, room = w[HA + h * HSZ + H_ROOM];
            // each room has its own height for the cable behind its outlets, so back to back rooms do not share a line
            int zin = type == HBSchema.EL_OUTLET && z == Z_OUTLET && room >= 0 ? z - 40 + 20 * (room % 5) : z;
            int up = WayUp(w, e, s, zin);
            if (up < 0) return false;
            At(w, e, s);
            w[d + D_TYPE] = type; w[d + D_LV] = w[ED + e * ES + E_L]; w[d + D_H] = h; w[d + D_S] = s; w[d + D_X] = w[PX]; w[d + D_Y] = w[PY]; w[d + D_Z] = z; w[d + D_ZIN] = zin;
            w[d + D_GROUP] = group; w[d + D_OWN] = -1; w[d + D_ROOM] = room; w[d + D_C] = -1; w[d + D_UP] = up;
            w[ND] = w[ND] + 1;
            return true;
        }

        /// Puts a device at u in a room if the wall is free there: no opening, corner, tall piece or other device.
        static bool Try(int[] t, int[] w, int r, int u, int type, int z, int group)
        {
            Find(w, r, u);
            int h = w[XH], s = w[XS], e = h / 2, g = ED + e * ES;
            if ((w[g + E_OK] & CEIL) == 0 || s < w[g + E_S0] + 130 || s > w[g + E_S1] - 130 || !Free(w, e, s - 60, s + 60, z - 90, z + 90)) return false;
            for (int d = 0; d < w[ND]; d++)
            {
                int q = DE + d * DS;
                if (w[q + D_H] != h || w[q + D_TYPE] == HBSchema.EL_LIGHT) continue;
                int near = w[q + D_TYPE] == HBSchema.EL_PANEL ? 330 : 150;
                if (w[q + D_S] - s < near && s - w[q + D_S] < near && w[q + D_Z] - z < near + 50 && z - w[q + D_Z] < near + 50) return false;
            }
            if (z > 1000 && w[PASS] == 0)
                for (int f = 0; f < w[NU]; f++)
                {
                    int q = FU + f * FS, k = w[q + F_TYPE];
                    if (w[q + F_H] != h || w[q + F_GAP] > 250 || s < w[q + F_S0] - 40 || s > w[q + F_S1] + 40 || k == STAIR || w[q + F_REC] < 0) continue;
                    if (t[w[q + F_REC] + HBSchema.U_H] > z - 60 || k == HBSchema.FU_BATH || k == HBSchema.FU_SHOWER) return false;
                }
            return AddDevice(w, type, h, s, z, group);
        }

        /// The same near u, up to reach away and between lo and hi.
        static bool Near(int[] t, int[] w, int r, int u, int lo, int hi, int reach, int type, int z, int group)
        {
            for (int d = 0; d <= reach; d += 50)
            {
                if (u + d <= hi && Try(t, w, r, u + d, type, z, group)) return true;
                if (d > 0 && u - d >= lo && Try(t, w, r, u - d, type, z, group)) return true;
            }
            return false;
        }

        /// Notes a stretch of the way round that is not wall space, in order.
        static void Break(int[] w, int a, int b)
        {
            int n = w[NB];
            if (n >= MAXB) return;
            while (n > 0 && w[BR + n * 2 - 2] > a) { w[BR + n * 2] = w[BR + n * 2 - 2]; w[BR + n * 2 + 1] = w[BR + n * 2 - 1]; n--; }
            w[BR + n * 2] = a; w[BR + n * 2 + 1] = b;
            w[NB] = w[NB] + 1;
        }

        /// Stands for good, so the wall behind it is not wall space.
        static bool Fixed(int[] t, int o, int type)
        {
            if (type == HBSchema.FU_CABINET) return t[o + HBSchema.U_D] >= 500;
            return type == HBSchema.FU_STOVE || type == HBSchema.FU_FRIDGE || (UsesWater(type) && type != HBSchema.FU_TOILET) || type == HBSchema.FU_DRYER || type == STAIR;
        }

        static int Outlets(int[] t, int[] w, int r)
        {
            int q = RO + r * RSZ, kind = w[q + R_KIND], start = w[q + R_START], h = start, len = w[q + R_LEN], cost = 10;
            if (kind == K_CLOSET || kind == K_BATH || (kind == K_HALL && len < 8000)) return 2;
            w[NB] = 0; w[PASS] = 0;
            bool first = true;
            while (first || h != start)
            {
                first = false;
                int g = ED + h / 2 * ES, wr = WA + w[g + E_W] * WS, u = w[HA + h * HSZ + H_U], s0 = w[g + E_S0], s1 = w[g + E_S1];
                if ((w[g + E_OK] & CEIL) == 0) Break(w, u, u + s1 - s0);
                else
                    for (int k = w[wr + W_O0]; k < w[wr + W_O1]; k++)
                    {
                        int p = OP + k * OS;
                        if (w[p + O_Z0] >= 500 || w[p + O_S1] <= s0 || w[p + O_S0] >= s1) continue;
                        int a = UOf(w, h, System.Math.Max(s0, w[p + O_S0])), b = UOf(w, h, System.Math.Min(s1, w[p + O_S1]));
                        Break(w, System.Math.Min(a, b), System.Math.Max(a, b));
                    }
                cost += 6;
                h = w[HA + h * HSZ + H_NEXT];
            }
            for (int f = 0; f < w[NU]; f++)
            {
                int p = FU + f * FS;
                if (w[p + F_ROOM] != r || w[p + F_H] < 0 || w[p + F_GAP] > 300 || !Fixed(t, w[p + F_REC], w[p + F_TYPE])) continue;
                int g = ED + w[p + F_H] / 2 * ES, s0 = System.Math.Max(w[g + E_S0], w[p + F_S0]), s1 = System.Math.Min(w[g + E_S1], w[p + F_S1]);
                if (s1 <= s0) continue;
                int a = UOf(w, w[p + F_H], s0), b = UOf(w, w[p + F_H], s1);
                Break(w, System.Math.Min(a, b), System.Math.Max(a, b));
            }
            cost += w[NU];
            if (w[NB] == 0) return cost + Span(t, w, r, 0, len, kind);
            int to = w[BR + 1], bestA = 0, bestB = 0;
            for (int k = 1; k <= w[NB]; k++)
            {
                int next = k < w[NB] ? w[BR + k * 2] : w[BR] + len;
                if (next > to)
                {
                    if (kind != K_HALL) cost += Span(t, w, r, to, next, kind);
                    else if (next - to > bestB - bestA) { bestA = to; bestB = next; }
                }
                if (k < w[NB] && w[BR + k * 2 + 1] > to) to = w[BR + k * 2 + 1];
            }
            if (bestB > bestA) cost += Span(t, w, r, bestA, bestB, kind);
            return cost;
        }

        /// Fills one unbroken stretch of wall, counting the outlets the player put there.
        static int Span(int[] t, int[] w, int r, int a, int b, int kind)
        {
            if (b - a < WALL_COUNTS) return 1;
            int len = w[RO + r * RSZ + R_LEN], pos = a, cost = 5;
            bool edge = true; // pos is the end of the wall space, not an outlet
            while (pos < b)
            {
                int next = b;
                for (int d = 0; d < w[RAWS]; d++)
                {
                    int q = DE + d * DS;
                    if (w[q + D_TYPE] != HBSchema.EL_OUTLET || w[q + D_ROOM] != r || w[q + D_H] < 0 || w[q + D_Z] > 800) continue;
                    int u = UOf(w, w[q + D_H], w[q + D_S]);
                    if (u < a) u += len;
                    if (u > pos && u < next) next = u;
                }
                int gap = next - pos, n;
                double first, step;
                if (edge && next == b) { n = (gap + APART - 1) / APART; step = (double)gap / n; first = step * 0.5; }
                else if (!edge && next < b) { n = (gap + APART - 1) / APART - 1; step = (double)gap / (n + 1); first = step; }
                else { n = gap <= REACH ? 0 : (gap - REACH + APART - 1) / APART; step = gap / (n + 0.5); first = edge ? step * 0.5 : step; }
                if (kind == K_HALL) { n = edge && next == b ? 1 : 0; first = gap * 0.5; } // a hall needs one
                for (int k = 0; k < n; k++) Near(t, w, r, pos + HBGrid.Round(first + k * step), a + 40, b - 40, kind == K_HALL ? gap : 900, HBSchema.EL_OUTLET, Z_OUTLET, GroupOf(w, r));
                cost += n * 60 + w[RAWS];
                pos = next; edge = false;
            }
            return cost;
        }

        /// An outlet of this room between u0 and u1 and between two heights.
        static bool HasOutlet(int[] w, int r, int u0, int u1, int z0, int z1)
        {
            int len = w[RO + r * RSZ + R_LEN];
            for (int d = 0; d < w[ND]; d++)
            {
                int q = DE + d * DS;
                if (w[q + D_TYPE] != HBSchema.EL_OUTLET || w[q + D_ROOM] != r || w[q + D_H] < 0 || w[q + D_Z] < z0 || w[q + D_Z] > z1) continue;
                int u = UOf(w, w[q + D_H], w[q + D_S]);
                if ((u >= u0 && u <= u1) || (u + len >= u0 && u + len <= u1) || (u - len >= u0 && u - len <= u1)) return true;
            }
            return false;
        }

        /// Outlets that belong to a piece: worktop, stove, fridge, basin, washer, dryer, water heater.
        static int Special(int[] t, int[] w, int f)
        {
            int q = FU + f * FS, r = w[q + F_ROOM], type = w[q + F_TYPE], h = w[q + F_H];
            w[PASS] = 0;
            if (r < 0 || h < 0 || type == STAIR || w[q + F_GAP] > 600) return 1;
            int kind = w[RO + r * RSZ + R_KIND], o = w[q + F_REC], mid = UOf(w, h, w[q + F_S]), wide = w[q + F_S1] - w[q + F_S0], lo = mid - wide / 2, hi = mid + wide / 2, outlet = HBSchema.EL_OUTLET;
            if (type == HBSchema.FU_CABINET && kind == K_KITCHEN && t[o + HBSchema.U_D] >= 500 && t[o + HBSchema.U_H] < 1050 && w[q + F_GAP] < 250 && wide >= 300)
            {
                // worktop: no point more than 2 ft from an outlet
                int n = (wide + 1218) / 1219;
                for (int k = 0; k < n; k++)
                {
                    int a = lo + wide * k / n, b = lo + wide * (k + 1) / n;
                    if (!HasOutlet(w, r, a, b, 900, 1500)) Near(t, w, r, (a + b) / 2, a + 40, b - 40, wide, outlet, Z_COUNTER, G_KITCHEN);
                }
                return 200;
            }
            if (kind == K_BATH && (type == HBSchema.FU_SINK || ((type == HBSchema.FU_TOILET || type == HBSchema.FU_SHOWER || type == HBSchema.FU_BATH) && !Has(w, r, HBSchema.FU_SINK))))
            {
                bool sink = type == HBSchema.FU_SINK;
                if (HasOutlet(w, r, lo - 914, hi + 914, 700, 1500)) return 20;
                // within 3 ft of the basin, first on one side and then on the other
                for (int d = 150; d <= (sink ? 900 : 6000); d += 50)
                    if (Try(t, w, r, hi + d, outlet, Z_COUNTER, G_BATH) || Try(t, w, r, lo - d, outlet, Z_COUNTER, G_BATH)) return 100;
                w[PASS] = 1;
                if (!Near(t, w, r, mid, lo - 900, hi + 900, 1500, outlet, Z_COUNTER, G_BATH)) Near(t, w, r, mid, lo - 900, hi + 900, 1500, outlet, Z_OUTLET, G_BATH);
                w[PASS] = 0;
                return 200;
            }
            int z = 0, group = 0, top = 1500, side = 0;
            if (type == HBSchema.FU_STOVE) { z = Z_RANGE; group = G_RANGE; top = 700; }
            else if (type == HBSchema.FU_FRIDGE) { z = Z_OUTLET; group = G_KITCHEN; }
            else if (type == HBSchema.FU_DISHWASHER) { z = Z_OUTLET; group = G_KITCHEN; top = 700; side = 300; }
            else if (type == HBSchema.FU_WASHER) { z = Z_COUNTER; group = G_BATH; }
            else if (type == HBSchema.FU_DRYER) { z = Z_OUTLET; group = G_DRYER; }
            else if (type == HBSchema.FU_WATER_HEATER) { z = Z_COUNTER; group = G_HEATER; }
            if (z == 0 || HasOutlet(w, r, lo - side, hi + side, 0, top)) return 10;
            w[PASS] = 1; // this one sits behind the piece itself
            Near(t, w, r, mid, lo - 300, hi + 300, 900, outlet, z, group);
            w[PASS] = 0;
            return 60;
        }

        /// A switch beside each door on this edge, on the latch side, in the room the door leads to.
        static int Switches(int[] t, int[] w, int e)
        {
            int g = ED + e * ES, wr = WA + w[g + E_W] * WS, cost = 2;
            w[PASS] = 0;
            for (int k = w[wr + W_O0]; k < w[wr + W_O1]; k++)
            {
                int p = OP + k * OS, mid = (w[p + O_S0] + w[p + O_S1]) / 2, type = w[p + O_TYPE];
                if (type == HBSchema.OP_WINDOW || type == HBSchema.OP_PASSAGE || mid < w[g + E_S0] || mid >= w[g + E_S1]) continue;
                int a = w[HA + 2 * e * HSZ + H_ROOM], b = w[HA + (2 * e + 1) * HSZ + H_ROOM], h = 2 * e;
                if (a < 0 && b < 0) continue;
                if (a < 0) h = 2 * e + 1;
                else if (b >= 0)
                {
                    int ra = RO + a * RSZ, rb = RO + b * RSZ;
                    bool hallA = w[ra + R_KIND] == K_HALL, hallB = w[rb + R_KIND] == K_HALL;
                    if (hallA != hallB) { if (hallA) h = 2 * e + 1; }
                    else if (w[ra + R_DOORS] != w[rb + R_DOORS]) { if (w[ra + R_DOORS] > w[rb + R_DOORS]) h = 2 * e + 1; }
                    else if (w[ra + R_AREA] > w[rb + R_AREA]) h = 2 * e + 1;
                }
                cost += 60;
                SwitchAt(t, w, h, p);
            }
            return cost;
        }

        static void SwitchAt(int[] t, int[] w, int h, int p)
        {
            int r = w[HA + h * HSZ + H_ROOM], a = UOf(w, h, w[p + O_S0]), b = UOf(w, h, w[p + O_S1]);
            int sw = RO + r * RSZ + R_SW, len = w[RO + r * RSZ + R_LEN], lo = System.Math.Min(a, b) - 700, hi = System.Math.Max(a, b) + 700;
            for (int d = 0; d < w[ND]; d++)
            {
                int q = DE + d * DS;
                if (w[q + D_TYPE] != HBSchema.EL_SWITCH || w[q + D_ROOM] != r || w[q + D_H] < 0) continue;
                int u = UOf(w, w[q + D_H], w[q + D_S]);
                if ((u > lo && u < hi) || (u + len > lo && u + len < hi) || (u - len > lo && u - len < hi)) { w[sw] = w[sw] + 1; return; } // one is there already
            }
            // hinge at the start of the opening: the latch is at its end
            bool ends = (t[w[p + O_REC] + HBSchema.O_HINGE] & 1) == 0;
            int latch = ends ? b : a, other = ends ? a : b, way = latch > other ? 1 : -1;
            for (int side = 0; side < 2; side++)
                for (int d = 130; d <= 1000; d += 50)
                    if (Try(t, w, r, side == 0 ? latch + way * d : other - way * d, HBSchema.EL_SWITCH, Z_SWITCH, G_LIGHT)) { w[sw] = w[sw] + 1; return; }
        }

        /// A room whose doors all lead elsewhere still gets a switch at one of them.
        static int RoomSwitch(int[] t, int[] w, int r)
        {
            int q = RO + r * RSZ, start = w[q + R_START], h = start, cost = 5 + w[ND];
            if (w[q + R_SW] > 0) return 1;
            for (int d = 0; d < w[ND]; d++) if (w[DE + d * DS + D_TYPE] == HBSchema.EL_SWITCH && w[DE + d * DS + D_ROOM] == r) return cost;
            bool first = true;
            while (first || h != start)
            {
                first = false;
                int g = ED + h / 2 * ES, wr = WA + w[g + E_W] * WS;
                for (int k = w[wr + W_O0]; k < w[wr + W_O1]; k++)
                {
                    int p = OP + k * OS, mid = (w[p + O_S0] + w[p + O_S1]) / 2;
                    if (w[p + O_TYPE] == HBSchema.OP_WINDOW || mid < w[g + E_S0] || mid >= w[g + E_S1]) continue;
                    SwitchAt(t, w, h, p);
                    cost += 60;
                    if (w[q + R_SW] > 0) return cost;
                }
                h = w[HA + h * HSZ + H_NEXT];
            }
            return cost;
        }

        /// Ceiling lights in the middle of the room: the place furthest from its walls, two in a long room.
        static int Lights(int[] w, int r)
        {
            int q = RO + r * RSZ, start = w[q + R_START], h = start, lv = w[q + R_LV], n = 0;
            for (int d = 0; d < w[ND]; d++) if (w[DE + d * DS + D_TYPE] == HBSchema.EL_LIGHT && w[DE + d * DS + D_ROOM] == r) return w[ND];
            int x0 = FAR, y0 = FAR, x1 = -FAR, y1 = -FAR;
            while (n == 0 || h != start)
            {
                int a = NO_ + From(w, h) * NSZ;
                x0 = System.Math.Min(x0, w[a]); x1 = System.Math.Max(x1, w[a]); y0 = System.Math.Min(y0, w[a + 1]); y1 = System.Math.Max(y1, w[a + 1]);
                h = w[HA + h * HSZ + H_NEXT]; n++;
            }
            bool wide = x1 - x0 >= y1 - y0;
            int parts = (wide ? x1 - x0 : y1 - y0) > 6500 && w[q + R_AREA] > 200000 ? 2 : 1;
            for (int part = 0; part < parts; part++)
            {
                double ax = x0, ay = y0, bx = x1, by = y1, best = -1e9;
                if (parts == 2)
                {
                    double m = wide ? (x0 + x1) * 0.5 : (y0 + y1) * 0.5;
                    if (wide) { if (part == 0) bx = m; else ax = m; }
                    else { if (part == 0) by = m; else ay = m; }
                }
                int lx = 0, ly = 0;
                for (int i = 1; i < 8; i++)
                    for (int j = 1; j < 8; j++)
                    {
                        double x = ax + (bx - ax) * i / 8, y = ay + (by - ay) * j / 8;
                        if (!InRoom(w, r, x, y) || InHole(w, lv + 1, x - 160, y - 160, x + 160, y + 160) || InHole(w, lv + 1, x + 160, y - 160, x - 160, y + 160)) continue;
                        double score = 1e9;
                        h = start;
                        for (int k = 0; k < n; k++)
                        {
                            At(w, h / 2, Along(w, h / 2, x, y));
                            score = System.Math.Min(score, Off(w, x, y));
                            h = w[HA + h * HSZ + H_NEXT];
                        }
                        if (score < 200) continue;
                        double cx = x - (ax + bx) * 0.5, cy = y - (ay + by) * 0.5;
                        score -= 0.4 * System.Math.Sqrt(cx * cx + cy * cy);
                        if (score > best) { best = score; lx = HBGrid.Round(x); ly = HBGrid.Round(y); }
                    }
                if (best < -1e8) continue;
                if (w[ND] >= MAXD) return Stop(w, TOO_BIG);
                int p = DE + w[ND] * DS;
                w[p + D_TYPE] = HBSchema.EL_LIGHT; w[p + D_LV] = lv; w[p + D_H] = -1; w[p + D_S] = 0; w[p + D_X] = lx; w[p + D_Y] = ly; w[p + D_Z] = w[LV + lv * LS + L_H]; w[p + D_ZIN] = w[p + D_Z];
                w[p + D_GROUP] = G_LIGHT; w[p + D_OWN] = -1; w[p + D_ROOM] = r; w[p + D_C] = -1; w[p + D_UP] = 0;
                w[ND] = w[ND] + 1;
            }
            return 150 * parts * n;
        }

        /// Shares the devices out over circuits: kitchen two, range, heater and dryer one each, baths one a
        /// storey, lights and the other rooms ten to a circuit.
        static int Circuits(int[] w)
        {
            int[] used = new int[GROUPS];
            for (int k = 0; k < w[NL]; k++)
                for (int g = 0; g < GROUPS; g++)
                {
                    int count = 0, first = w[NC], many = 0;
                    for (int d = 0; d < w[ND]; d++) if (w[DE + d * DS + D_LV] == k && w[DE + d * DS + D_GROUP] == g) many++;
                    for (int d = 0; d < w[ND]; d++)
                    {
                        int q = DE + d * DS;
                        if (w[q + D_LV] != k || w[q + D_GROUP] != g) continue;
                        if (w[q + D_H] < 0 && w[q + D_TYPE] != HBSchema.EL_LIGHT) { w[LOOSE] = w[LOOSE] + 1; continue; } // not on any wall
                        int c = first + (g == G_KITCHEN ? (many > 1 ? count % 2 : 0) : g == G_BATH ? 0 : count / PER_CIRCUIT);
                        while (w[NC] <= c)
                        {
                            if (w[NC] >= MAXC) return Stop(w, TOO_BIG);
                            int z = CI + w[NC] * CSZ, from = g == G_KITCHEN ? 1 : g == G_RANGE ? 3 : g == G_HEATER ? 4 : g == G_DRYER ? 5 : g == G_BATH ? 6 : g == G_LIGHT ? 10 : 20;
                            int most = g == G_KITCHEN ? 2 : g == G_BATH ? 4 : g == G_LIGHT ? 10 : g == G_ROOM ? 20 : 1;
                            w[z + C_NO] = from + System.Math.Min(used[g], most - 1); w[z + C_LV] = k; w[z + C_GROUP] = g; w[z + C_ROOT] = 0;
                            used[g] = used[g] + 1;
                            w[NC] = w[NC] + 1;
                        }
                        w[q + D_C] = c;
                        count++;
                    }
                }
            Go(w, P_WIRECOLS);
            return 2 * GROUPS * w[NL] * w[ND];
        }

        static void Line(int[] w, int k, int c, int x0, int y0, int z0, int x1, int y1, int z1) { Seg(w, HBSchema.K_ELECTRICAL, k, HBSchema.EL_CABLE, w[CI + c * CSZ + C_NO], x0, y0, z0, x1, y1, z1); }

        /// Everything circuit c has on level k: from the panel up, along the walls, down to each device.
        static int Cable(int[] t, int[] w, int k, int c)
        {
            int ci = CI + c * CSZ, lv = w[ci + C_LV], kp = w[KP], lane = Lane(w, k, c);
            if ((lv - k) * w[WAY] < 0 || (k == kp && lv < kp)) return 2; // not here
            if (k == kp) w[ci + C_ROOT] = Keep(w, w[RE], w[RS] + Beside(w, c), 20);
            w[ZR] = lane; w[FALL] = 0;
            Uncover(w, w[ci + C_ROOT]);
            if (k == kp)
            {
                At(w, w[RE], w[ci + C_ROOT]);
                Line(w, k, c, w[PX], w[PY], Z_PANEL, w[PX], w[PY], lane);
            }
            int cost = 60;
            if (lv != k)
            {
                // on its way to another storey
                if (w[WAY] > 0 && w[CO + k * 4] >= 0) { if (Dist(w, w[CO + k * 4], w[CO + k * 4 + 1]) < FAR) Tap(w, w[CO + k * 4], w[CO + k * 4 + 1] + Beside(w, c), 1); }
                if (w[WAY] < 0 && w[CO + (k - 1) * 4] >= 0) { int s = DownS(w, k); if (Dist(w, DownE(w, k), s) < FAR) Tap(w, DownE(w, k), Keep(w, DownE(w, k), s + Beside(w, c), 20), 1); }
            }
            int prev = -1;
            for (int d = 0; d < w[ND] && lv == k; d++)
            {
                int q = DE + d * DS;
                if (w[q + D_C] != c) continue;
                cost += 60;
                if (w[q + D_TYPE] == HBSchema.EL_LIGHT) { prev = -1; Hang(w, d, k, c, lane); continue; }
                int e = w[q + D_H] / 2, s = w[q + D_S], up = w[q + D_UP], z = w[q + D_ZIN];
                if (up < 0 || Dist(w, e, up) >= FAR) { w[LOOSE] = w[LOOSE] + 1; prev = -1; continue; }
                At(w, e, s);
                int x = w[PX], y = w[PY];
                Line(w, k, c, w[q + D_X], w[q + D_Y], z, x, y, z); // nothing, unless a player placed it
                if (prev >= 0 && w[DE + prev * DS + D_TYPE] == w[q + D_TYPE] && w[DE + prev * DS + D_ROOM] == w[q + D_ROOM] && w[q + D_ROOM] >= 0 && w[DE + prev * DS + D_ZIN] == z
                    && Chain(w, w[q + D_ROOM], UOf(w, w[DE + prev * DS + D_H], w[DE + prev * DS + D_S]), UOf(w, w[q + D_H], s), z, k, c)) { prev = d; continue; }
                At(w, e, up);
                Line(w, k, c, x, y, z, w[PX], w[PY], z);
                Line(w, k, c, w[PX], w[PY], z, w[PX], w[PY], lane);
                Tap(w, e, up, 1);
                prev = d;
            }
            Draw(w, HBSchema.K_ELECTRICAL, HBSchema.EL_CABLE, w[ci + C_NO]);
            return cost + 3 * (w[LV + k * LS + L_E1] - w[LV + k * LS + L_E0]);
        }

        // where cables for the storeys below leave a storey
        static int DownE(int[] w, int k) { return w[CO + (k - 1) * 4 + 2]; }
        static int DownS(int[] w, int k) { return w[CO + (k - 1) * 4 + 3]; }

        /// From one outlet to the next through the studs, when no door is in the way.
        static bool Chain(int[] w, int r, int ua, int ub, int z, int k, int c)
        {
            int len = w[RO + r * RSZ + R_LEN], way = ub - ua;
            if (way < 0) way += len;
            if (way > len - way) { ua = ub; way = len - way; }
            if (way > 6000 || way == 0) return false;
            for (int pass = 0; pass < 2; pass++)
            {
                int u = ua, left = way;
                while (left > 0)
                {
                    Find(w, r, u);
                    int h = w[XH], s = w[XS], e = h / 2, g = ED + e * ES, go = System.Math.Min(left, h % 2 == 0 ? w[g + E_S1] - s : s - w[g + E_S0]), to = h % 2 == 0 ? s + go : s - go;
                    if (go <= 0) return false;
                    if (pass == 0) { if (!Free(w, e, System.Math.Min(s, to) - 20, System.Math.Max(s, to) + 20, z - 25, z + 25)) return false; }
                    else { At(w, e, s); int x = w[PX], y = w[PY]; At(w, e, to); Line(w, k, c, x, y, z, w[PX], w[PY], z); }
                    u += go; left -= go;
                }
            }
            return true;
        }

        /// A light: straight across the ceiling space to the wall that is best placed for the trunk.
        static void Hang(int[] w, int d, int k, int c, int lane)
        {
            int q = DE + d * DS, r = w[q + D_ROOM], x = w[q + D_X], y = w[q + D_Y], be = -1, bs = 0;
            double best = 1e18;
            for (int e = w[LV + k * LS + L_E0]; e < w[LV + k * LS + L_E1]; e++)
            {
                if (r >= 0 && w[HA + 2 * e * HSZ + H_ROOM] != r && w[HA + (2 * e + 1) * HSZ + H_ROOM] != r) continue;
                int s = Along(w, e, x, y), far = Dist(w, e, s);
                if (far >= FAR || (w[ED + e * ES + E_OK] & CEIL) == 0) continue;
                At(w, e, s);
                double cost = Off(w, x, y) + far * 0.3;
                if (cost >= best || InHole(w, k + 1, x, y, w[PX], w[PY])) continue;
                if (r >= 0 && (!InRoom(w, r, x + (w[PX] - x) * 0.5, y + (w[PY] - y) * 0.5) || !InRoom(w, r, x + (w[PX] - x) * 0.9, y + (w[PY] - y) * 0.9))) continue;
                best = cost; be = e; bs = s;
            }
            if (be < 0) { w[LOOSE] = w[LOOSE] + 1; return; }
            At(w, be, bs);
            if (w[q + D_OWN] < 0) w[q + D_ZIN] = lane;
            Line(w, k, c, x, y, w[q + D_ZIN], x, y, lane); // nothing, unless a player placed it
            Line(w, k, c, x, y, lane, w[PX], w[PY], lane);
            Tap(w, be, bs, 1);
        }

        /// The circuits for the storeys above go up through the wall.
        static void RiseUp(int[] w, int k)
        {
            int o = CO + k * 4, dz = w[LV + (k + 1) * LS + L_Z] - w[LV + k * LS + L_Z];
            for (int c = 0; c < w[NC]; c++)
            {
                if (w[CI + c * CSZ + C_LV] <= k) continue;
                int lane = Lane(w, k, c);
                w[SEG0] = w[NOUT];
                At(w, w[o], w[o + 1]);
                int mx = w[PX], my = w[PY];
                At(w, w[o], w[o + 1] + Beside(w, c));
                int x = w[PX], y = w[PY];
                At(w, w[o + 2], w[o + 3]);
                int s = Along(w, w[o + 2], w[PX] + x - mx, w[PY] + y - my); // side by side above as below
                At(w, w[o + 2], s);
                Line(w, k, c, x, y, lane, w[PX], w[PY], lane);
                Line(w, k + 1, c, w[PX], w[PY], lane - dz, w[PX], w[PY], Lane(w, k + 1, c));
                w[CI + c * CSZ + C_ROOT] = s;
            }
        }

        /// And those for the storeys below go down.
        static void RiseDown(int[] w, int k)
        {
            int o = CO + (k - 1) * 4, dz = w[LV + k * LS + L_Z] - w[LV + (k - 1) * LS + L_Z];
            for (int c = 0; c < w[NC]; c++)
            {
                if (w[CI + c * CSZ + C_LV] >= k) continue;
                int below = Lane(w, k - 1, c), e = k == w[KP] ? w[DE + w[PANEL] * DS + D_H] / 2 : DownE(w, k), s = k == w[KP] ? PanelS(w) : DownS(w, k);
                w[SEG0] = w[NOUT];
                At(w, e, Keep(w, e, s + Beside(w, c), 20));
                int x = w[PX], y = w[PY], qs = w[o + 1] + Beside(w, c);
                Line(w, k, c, x, y, k == w[KP] ? Z_PANEL : Lane(w, k, c), x, y, below - dz);
                At(w, w[o], qs);
                Line(w, k - 1, c, x, y, below, w[PX], w[PY], below);
                w[CI + c * CSZ + C_ROOT] = qs;
            }
        }

        /// Writes the devices this press added: the plate on the wall face, and where the cable meets it.
        static void Devices(int[] w)
        {
            for (int d = 0; d < w[ND]; d++)
            {
                int q = DE + d * DS, id = w[LV + w[q + D_LV] * LS + L_ID];
                if (w[q + D_OWN] >= 0) continue;
                int x = w[q + D_X], y = w[q + D_Y], fx = x, fy = y;
                if (w[q + D_H] >= 0)
                {
                    int h = w[q + D_H];
                    double half = w[ED + h / 2 * ES + E_HALF];
                    fx = HBGrid.Round(x + FaceX(w, h) * half); fy = HBGrid.Round(y + FaceY(w, h) * half);
                }
                Out(w, HBSchema.K_ELECTRICAL, id, fx, fy, w[q + D_Z], x, y, w[q + D_ZIN], w[q + D_TYPE], w[q + D_C] < 0 ? 0 : w[CI + w[q + D_C] * CSZ + C_NO]);
            }
        }

        // ================================================================ plumbing

        static int Pipe(int[] t, int[] w, int ph)
        {
            int i = w[I];
            if (ph == P_HEATER) return Heater(t, w);
            if (ph == P_FIXTURE)
            {
                if (i >= w[NU]) { Go(w, P_HEATER); return 1; }
                w[I] = i + 1;
                return Fixture(t, w, i);
            }
            if (ph == P_CLUSTER) return Cluster(w);
            if (ph == P_STACKTREE)
            {
                int k = w[CK] + 1;
                if (w[QE] < 0)
                {
                    if (w[CHALF] > 50) { Column(w, k - 1, 50, COL_STACK, P_STACKTREE); return 1; } // a tighter squeeze
                    // no way down from here
                    if (w[SEED] >= 0) Lose(w, w[SEED]); else LoseStack(w, -1 - w[SEED]);
                    w[PH] = P_CLUSTER; w[I] = k;
                    return 1;
                }
                Tree(w, k, w[UE], w[US], DECK, P_DRAIN);
                return w[NN];
            }
            if (ph == P_DRAIN) return Drain(t, w);
            if (ph == P_EXIT || ph == P_ENTRY)
            {
                // I = half edge: where a pipe goes out through an outside wall, nearest to TX, TY
                if (i < 2 * w[LV + L_E1]) { w[I] = i + 1; return Outside(w, i); }
                bool entry = ph == P_ENTRY;
                if (w[QE] < 0)
                {
                    if (w[PASS] == 0) { w[PASS] = 1; w[I] = 0; return 1; }
                    if (!entry) { for (int f = 0; f < w[NU]; f++) if (w[FU + f * FS + F_LV] == 0 && w[FU + f * FS + F_CL] == 0) Lose(w, f); Go(w, P_WATERCOLS); return 5; }
                    Go(w, P_MATCH);
                    return 1;
                }
                At(w, w[QE], w[QS]);
                if (entry)
                {
                    int ox = HBGrid.Round(w[PX] + FaceX(w, w[XH]) * 900), oy = HBGrid.Round(w[PY] + FaceY(w, w[XH]) * 900);
                    w[SEG0] = w[NOUT];
                    Water(w, 0, COLD, MAIN, ox, oy, -650, w[PX], w[PY], -650);
                    Water(w, 0, COLD, MAIN, w[PX], w[PY], -650, w[PX], w[PY], LANE_COLD);
                    w[NET] = COLD; w[KP] = 0; w[WAY] = 1; w[XE] = w[QE]; w[XS] = w[QS];
                    Go(w, P_NET);
                    return 5;
                }
                w[AX] = w[PX]; w[AY] = w[PY];
                Tree(w, 0, w[QE], w[QS], DECK, P_DRAIN);
                return w[NN];
            }
            if (ph == P_VENT)
            {
                if (i >= w[NU]) { Go(w, P_WATERCOLS); return 1; }
                w[I] = i + 1;
                return Vent(t, w, i);
            }
            if (ph == P_WATERCOLS)
            {
                // I = level: where cold and hot go up from it, beside the drain stack when there is one
                if (w[J] == 1)
                {
                    if (w[QE] < 0 && w[CHALF] > 60) { Column(w, i, 60, COL_WATER, P_WATERCOLS); return 1; }
                    KeepColumn(w, i); w[J] = 0; w[I] = i + 1;
                    return 2;
                }
                if (i + 1 >= w[NL])
                {
                    Go(w, P_ENTRY);
                    int hf = FU + w[HEAT] * FS; // the main comes in near the heater, or else near whatever is first
                    for (int f = 0; f < w[NU] && w[HEAT] < 0; f++) if (Needs(w, f, HBSchema.PL_COLD)) hf = FU + f * FS;
                    w[TX] = w[hf + F_X]; w[TY] = w[hf + F_Y]; w[QE] = -1; w[BEST] = FAR; w[PASS] = 0;
                    return 1;
                }
                w[CO + i * 4] = -1;
                int want = -1;
                for (int f = 0; f < w[NU]; f++) if (Wet(w, f) && w[FU + f * FS + F_LV] > i && want < 0) want = f;
                if (want < 0) { w[I] = i + 1; return w[NU]; }
                w[TX] = w[FU + want * FS + F_X]; w[TY] = w[FU + want * FS + F_Y];
                int ax = -900000, ay = -900000;
                for (int k = 0; k < w[NS]; k++) if (w[ST + k * SSZ + S_LV] == i) { At(w, w[ST + k * SSZ + S_E], w[ST + k * SSZ + S_S]); ax = w[PX]; ay = w[PY]; w[TX] = ax; w[TY] = ay; }
                w[AX] = ax; w[AY] = ay;
                w[J] = 1;
                Column(w, i, 110, COL_WATER, P_WATERCOLS);
                return w[NU];
            }
            if (ph == P_NET) { Tree(w, i, w[XE], w[XS], DECK, P_NETDRAW); return w[NN]; }
            return Net(t, w, i); // P_NETDRAW
        }

        static bool Wet(int[] w, int f) { return UsesWater(w[FU + f * FS + F_TYPE]) && w[FU + f * FS + F_CL] != LOST; }
        static bool Needs(int[] w, int f, int type)
        {
            int k = w[FU + f * FS + F_TYPE];
            if (!Wet(w, f) || (w[FU + f * FS + F_HAVE] & (1 << type)) != 0) return false;
            if (type == HBSchema.PL_COLD) return k != HBSchema.FU_DISHWASHER;
            if (type == HBSchema.PL_HOT) return k != HBSchema.FU_TOILET && f != w[HEAT];
            return k != HBSchema.FU_WATER_HEATER; // drain
        }

        static void Lose(int[] w, int f)
        {
            if (w[FU + f * FS + F_CL] == LOST) return;
            w[FU + f * FS + F_CL] = LOST;
            w[LOOSE] = w[LOOSE] + 1;
            if (w[FU + f * FS + F_TYPE] != HBSchema.FU_WATER_HEATER) w[SERVED] = w[SERVED] - 1;
        }

        /// A stack that ends nowhere takes everything above it along.
        static void LoseStack(int[] w, int stack)
        {
            w[ST + stack * SSZ + S_DONE] = 1;
            for (int f = 0; f < w[NU]; f++)
            {
                if (w[FU + f * FS + F_CL] != 2 || w[FU + f * FS + F_LV] == 0) continue;
                int s = w[FU + f * FS + F_S1];
                while (s >= 0 && s != stack) s = w[ST + s * SSZ + S_TO];
                if (s == stack) Lose(w, f);
            }
        }

        static void Water(int[] w, int k, int type, int size, int x0, int y0, int z0, int x1, int y1, int z1) { Seg(w, HBSchema.K_PLUMBING, k, type, size, x0, y0, z0, x1, y1, z1); }

        /// Uses the water heater there is, or finds a place for one on the lowest storey.
        static int Heater(int[] t, int[] w)
        {
            int i = w[I];
            if (i == 0 && w[PASS] == 0)
            {
                int uses = 0;
                bool hot = false;
                for (int f = 0; f < w[NU]; f++) if (w[FU + f * FS + F_TYPE] == HBSchema.FU_WATER_HEATER && w[HEAT] < 0) w[HEAT] = f;
                w[SERVED] = 0;
                for (int f = 0; f < w[NU]; f++)
                {
                    int k = w[FU + f * FS + F_TYPE];
                    if (!UsesWater(k) || k == HBSchema.FU_WATER_HEATER) continue;
                    uses++;
                    if (Needs(w, f, HBSchema.PL_COLD) || Needs(w, f, HBSchema.PL_HOT) || Needs(w, f, HBSchema.PL_DRAIN)) w[SERVED] = w[SERVED] + 1;
                    if (Needs(w, f, HBSchema.PL_HOT)) hot = true;
                }
                if (uses == 0) return Stop(w, NO_FIXTURES);
                if (w[SERVED] == 0) { Go(w, P_MATCH); return w[NU]; } // the player has done it all
                if (w[HEAT] >= 0 || !hot) { ToDrains(w); return w[NU]; }
            }
            if (i < 2 * w[LV + L_E1]) { w[I] = i + 1; return Spot(t, w, i, 300, 1000, 0); }
            if (w[QE] < 0) { w[PASS] = w[PASS] + 1; w[I] = 0; return w[PASS] > 1 ? Stop(w, NO_HEATER) : 1; }
            if (w[NU] >= MAXU) return Stop(w, TOO_BIG);
            int q = FU + w[NU] * FS, h = w[XH], e = h / 2, type = HBSchema.FU_WATER_HEATER, size = HBSchema.FurnitureSize(type, 1), turn = 0;
            double nx = FaceX(w, h), ny = FaceY(w, h), best = -2, off = w[ED + e * ES + E_HALF] + 40 + size * 0.5;
            for (int r = 0; r < 360; r += 15) { double c = HBStore.Cos(r) * nx + HBStore.Sin(r) * ny; if (c > best) { best = c; turn = r; } }
            At(w, e, w[QS]);
            for (int c = 0; c < FS; c++) w[q + c] = 0;
            w[q + F_REC] = -1; w[q + F_TYPE] = type; w[q + F_ROOM] = w[HA + h * HSZ + H_ROOM]; w[q + F_H] = h; w[q + F_S] = w[QS]; w[q + F_S0] = w[QS] - 280; w[q + F_S1] = w[QS] + 280; w[q + F_GAP] = 40; w[q + F_ROT] = turn;
            w[q + F_X] = HBGrid.Round(w[PX] + nx * off); w[q + F_Y] = HBGrid.Round(w[PY] + ny * off);
            w[HEAT] = w[NU];
            w[NU] = w[NU] + 1;
            Out(w, HBSchema.K_FURNITURE, w[LV + L_ID], w[q + F_X], w[q + F_Y], turn, type, HBSchema.FurnitureSize(type, 0), size, HBSchema.FurnitureSize(type, 2), 0);
            ToDrains(w);
            return 100 + Fixture(t, w, w[HEAT]);
        }

        static void ToDrains(int[] w) { Go(w, P_CLUSTER); w[I] = w[NL] - 1; }

        /// Height at which water comes out of the wall for a fixture.
        static int StubZ(int type)
        {
            if (type == HBSchema.FU_TOILET) return 200;
            if (type == HBSchema.FU_SHOWER) return 1050;
            if (type == HBSchema.FU_WASHER) return 900;
            if (type == HBSchema.FU_BATH) return 480;
            if (type == HBSchema.FU_DISHWASHER) return 150;
            if (type == HBSchema.FU_WATER_HEATER) return 1400;
            return 520;
        }

        static int Fixture(int[] t, int[] w, int f)
        {
            int q = FU + f * FS, type = w[q + F_TYPE], lv = w[q + F_LV];
            if (!UsesWater(type)) return 1;
            w[q + F_CL] = 0; w[q + F_VENT] = 0; w[q + F_HAVE] = 0;
            if (w[q + F_H] < 0) { Lose(w, f); return 5; }
            int e = w[q + F_H] / 2, mid = Keep(w, e, w[q + F_S], 130), top = StubZ(type) + 40, cost = 40;
            w[q + F_SIN] = mid;
            if (w[q + F_GAP] <= TO_ISLAND)
            {
                bool found = false;
                for (int d = 0; d <= 600 && !found; d += 50)
                {
                    int a = Keep(w, e, mid + d, 130), b = Keep(w, e, mid - d, 130);
                    if (Free(w, e, a - 110, a + 110, 0, top)) { w[q + F_SIN] = a; found = true; }
                    else if (Free(w, e, b - 110, b + 110, 0, top)) { w[q + F_SIN] = b; found = true; }
                }
                if (!found) w[q + F_GAP] = TO_ISLAND + 1; // a window down to the floor behind it: up through the floor
            }
            // pipes the player brought here stay, and the fixture needs no second one
            double reach = System.Math.Max(Half(t, w, f, 0), Half(t, w, f, 1)) + 250;
            int end = HBStore.At(t[HBSchema.COUNT]), id = w[LV + lv * LS + L_ID];
            for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
            {
                if (t[o + HBSchema.KIND] != HBSchema.K_PLUMBING || t[o + HBSchema.R_AUTO] == 1 || t[o + HBSchema.LEVEL] != id) continue;
                for (int side = 0; side < 2; side++)
                {
                    double dx = t[o + (side == 0 ? HBSchema.X0 : HBSchema.R_X1)] - w[q + F_X], dy = t[o + (side == 0 ? HBSchema.Y0 : HBSchema.R_Y1)] - w[q + F_Y];
                    if (dx < reach && dx > -reach && dy < reach && dy > -reach && t[o + (side == 0 ? HBSchema.R_Z0 : HBSchema.R_Z1)] > -100) w[q + F_HAVE] = w[q + F_HAVE] | (1 << t[o + HBSchema.R_TYPE]);
                }
            }
            return cost + 2 * t[HBSchema.COUNT];
        }

        /// Point where a stub from the wall at s ends inside the fixture, into PX, PY. False when it stands
        /// too far off, or beside that part of the wall: then the pipe comes up through the floor.
        static bool Reach(int[] t, int[] w, int f, int s)
        {
            int q = FU + f * FS, h = w[q + F_H], e = h / 2;
            double c = HBStore.Cos(w[q + F_ROT]), sn = HBStore.Sin(w[q + F_ROT]), hd = Half(t, w, f, 0) - 60, hw = Half(t, w, f, 1) - 30, nx = FaceX(w, h), ny = FaceY(w, h);
            if (w[q + F_GAP] > TO_ISLAND) return false;
            At(w, e, s);
            double x = w[PX], y = w[PY];
            for (int d = w[ED + e * ES + E_HALF]; d <= w[ED + e * ES + E_HALF] + TO_ISLAND + 100; d += 20)
            {
                double px = x + nx * d - w[q + F_X], py = y + ny * d - w[q + F_Y];
                if (System.Math.Abs(px * c + py * sn) > hd || System.Math.Abs(py * c - px * sn) > hw) continue;
                w[PX] = HBGrid.Round(x + nx * d); w[PY] = HBGrid.Round(y + ny * d);
                return true;
            }
            return false;
        }

        static bool FromFloor(int type) { return type == HBSchema.FU_TOILET || type == HBSchema.FU_SHOWER || type == HBSchema.FU_BATH; }
        static int DrainSize(int type) { return type == HBSchema.FU_TOILET ? 80 : 50; }

        /// Picks the next group of upstairs fixtures that can share a stack, from the top storey down.
        static int Cluster(int[] w)
        {
            int k = w[I], seed = FAR;
            if (k == 0)
            {
                // everything left goes out through the outside wall
                for (int s = 0; s < w[NS]; s++) if (seed == FAR && w[ST + s * SSZ + S_LV] == 0) seed = -1 - s;
                for (int pass = 0; pass < 2; pass++)
                    for (int f = 0; f < w[NU]; f++) if (seed == FAR && w[FU + f * FS + F_LV] == 0 && Needs(w, f, HBSchema.PL_DRAIN) && (pass == 1 || w[FU + f * FS + F_TYPE] == HBSchema.FU_TOILET)) seed = f;
                if (seed == FAR) { Go(w, P_VENT); return 5; }
                w[SEED] = seed;
                Target(w, seed);
                Go(w, P_EXIT);
                w[QE] = -1; w[BEST] = FAR; w[PASS] = 0; w[AX] = -900000; w[AY] = -900000;
                return 5 + w[NU];
            }
            for (int s = 0; s < w[NS]; s++) if (seed == FAR && w[ST + s * SSZ + S_LV] == k && w[ST + s * SSZ + S_DONE] == 0) seed = -1 - s;
            for (int pass = 0; pass < 2; pass++)
                for (int f = 0; f < w[NU]; f++) if (seed == FAR && w[FU + f * FS + F_LV] == k && w[FU + f * FS + F_CL] == 0 && Needs(w, f, HBSchema.PL_DRAIN) && (pass == 1 || w[FU + f * FS + F_TYPE] == HBSchema.FU_TOILET)) seed = f;
            if (seed == FAR) { w[I] = k - 1; return 5 + w[NU]; }
            w[SEED] = seed;
            Target(w, seed);
            Column(w, k - 1, 90, COL_STACK, P_STACKTREE);
            return 5 + w[NU];
        }

        static void Target(int[] w, int seed)
        {
            if (seed < 0) At(w, w[ST + (-1 - seed) * SSZ + S_E], w[ST + (-1 - seed) * SSZ + S_S]);
            else At(w, w[FU + seed * FS + F_H] / 2, w[FU + seed * FS + F_SIN]);
            w[TX] = w[PX]; w[TY] = w[PY];
        }

        /// The distance a drain runs in the floor between a fixture and its wall.
        static int Across(int[] t, int[] w, int f)
        {
            int q = FU + f * FS, e = w[q + F_H] / 2, s = w[q + F_SIN];
            if (!FromFloor(w[q + F_TYPE]) && Reach(t, w, f, s)) return 0;
            At(w, e, s);
            return HBGrid.Round(Off(w, w[q + F_X], w[q + F_Y]));
        }

        /// The drains of one group, falling along the walls to the stack or, on the lowest storey, to the way out.
        static int Drain(int[] t, int[] w)
        {
            int k = w[DL], seed = w[SEED], cost = 50, far = 1, joined = 0;
            // who belongs: 1 = this group
            for (int f = 0; f < w[NU]; f++)
            {
                int q = FU + f * FS;
                if (w[q + F_LV] != k || w[q + F_CL] != 0 || !Needs(w, f, HBSchema.PL_DRAIN)) continue;
                cost += 40;
                int e = w[q + F_H] / 2, d = Dist(w, e, w[q + F_SIN]);
                if (d >= FAR) { if (k == 0 || f == seed) Lose(w, f); continue; }
                if (k > 0 && f != seed) { At(w, e, w[q + F_SIN]); if (d > 7000 || Off(w, w[TX], w[TY]) > 4800) continue; }
                d += Across(t, w, f);
                if (d > far) far = d;
                w[q + F_CL] = 1;
            }
            for (int s = 0; s < w[NS]; s++)
            {
                int q = ST + s * SSZ;
                if (w[q + S_LV] != k || w[q + S_DONE] != 0) continue;
                int d = Dist(w, w[q + S_E], w[q + S_S]);
                if (d >= FAR) { if (k == 0 || -1 - s == seed) LoseStack(w, s); continue; }
                if (k > 0 && -1 - s != seed && d > 7000) continue;
                if (d > far) far = d;
                w[q + S_DONE] = 2; joined++;
            }
            // under the lowest floor there is all the depth one needs; between storeys only the joists
            int top = k == 0 ? -System.Math.Max(200, w[LV + L_DEPTH] + 60) : DRAIN_TOP, room = k == 0 ? 1500 : System.Math.Max(60, w[LV + k * LS + L_DEPTH] + DRAIN_TOP - 40);
            w[FALL] = System.Math.Max(10, System.Math.Min(SLOPE, room * 1000 / far));
            w[ZR] = top - HBGrid.Round(far * (double)w[FALL] / 1000);
            Uncover(w, w[RS]);
            for (int f = 0; f < w[NU]; f++)
            {
                int q = FU + f * FS;
                if (w[q + F_LV] != k || w[q + F_CL] != 1) continue;
                cost += 60;
                w[q + F_CL] = 2;
                int type = w[q + F_TYPE], e = w[q + F_H] / 2, s = w[q + F_SIN], size = DrainSize(type), z = Height(w, Dist(w, e, s)), across = Across(t, w, f), x = w[q + F_X], y = w[q + F_Y], dr = HBSchema.PL_DRAIN;
                w[q + F_S0] = z; w[q + F_S1] = w[NS]; // for its vent, and the stack it goes to
                if (across > 0)
                {
                    int zf = z + System.Math.Max(1, HBGrid.Round(across * (double)w[FALL] / 1000));
                    Water(w, k, dr, size, x, y, FromFloor(type) ? 40 : 450, x, y, zf);
                    At(w, e, s);
                    Water(w, k, dr, size, x, y, zf, w[PX], w[PY], z);
                }
                else
                {
                    Reach(t, w, f, s);
                    int sx = w[PX], sy = w[PY];
                    At(w, e, s);
                    Water(w, k, dr, size, sx, sy, 455, w[PX], w[PY], 450);
                    Water(w, k, dr, size, w[PX], w[PY], 450, w[PX], w[PY], z);
                }
                Tap(w, e, s, size);
                if (k > 0 && joined == 0 && Dist(w, e, s) < (type == HBSchema.FU_TOILET ? 3600 : 2400)) w[q + F_VENT] = 1; // the stack vents it
            }
            for (int s = 0; s < w[NS]; s++)
            {
                int q = ST + s * SSZ;
                if (w[q + S_LV] != k || w[q + S_DONE] != 2) continue;
                w[q + S_DONE] = 1; w[q + S_TO] = w[NS];
                At(w, w[q + S_E], w[q + S_S]);
                Water(w, k, HBSchema.PL_DRAIN, 80, w[PX], w[PY], w[q + S_Z], w[PX], w[PY], Height(w, Dist(w, w[q + S_E], w[q + S_S])));
                Tap(w, w[q + S_E], w[q + S_S], 80);
            }
            Draw(w, HBSchema.K_PLUMBING, HBSchema.PL_DRAIN, k == 0 ? 0 : 80);
            At(w, w[RE], w[RS]);
            int rx = w[PX], ry = w[PY];
            if (k == 0)
            {
                Water(w, 0, HBSchema.PL_DRAIN, 100, rx, ry, w[ZR], HBGrid.Round(rx + FaceX(w, w[XH]) * 1200), HBGrid.Round(ry + FaceY(w, w[XH]) * 1200), w[ZR] - 24);
                Go(w, P_VENT);
                return cost;
            }
            // down through the wall below; that storey draws the pipe when it knows where it arrives
            if (w[NS] >= MAXS) return Stop(w, TOO_BIG);
            At(w, w[QE], w[QS]);
            int link = w[ZR] - HBGrid.Round(Off(w, rx, ry) * SLOPE / 1000 + 0.49), n = ST + w[NS] * SSZ;
            Water(w, k, HBSchema.PL_DRAIN, 80, rx, ry, w[ZR], w[PX], w[PY], link);
            w[n + S_LV] = k - 1; w[n + S_E] = w[QE]; w[n + S_S] = w[QS]; w[n + S_Z] = link + w[LV + k * LS + L_Z] - w[LV + (k - 1) * LS + L_Z]; w[n + S_DONE] = 0; w[n + S_TO] = -1;
            w[NS] = w[NS] + 1;
            if (joined == 0)
            {
                if (Clear(t, w, k, w[UE], w[US], 0)) { ToRoof(w, k, rx, ry, w[ZR]); }
                else for (int f = 0; f < w[NU]; f++) if (w[FU + f * FS + F_LV] == k) w[FU + f * FS + F_VENT] = 0;
            }
            w[PH] = P_CLUSTER; w[I] = k; w[J] = 0;
            return cost + 50;
        }

        static void ToRoof(int[] w, int k, int x, int y, int z)
        {
            int l = LV + (w[NL] - 1) * LS;
            Water(w, k, HBSchema.PL_VENT, 50, x, y, z, x, y, System.Math.Min(7900, w[l + L_Z] + w[l + L_H] + 700 - w[LV + k * LS + L_Z]));
            w[ROOFS] = w[ROOFS] + 1;
        }

        /// A vent for a fixture no vent is near to: up in the wall and out of the roof, or, where the way is
        /// blocked, a short one that ends in an air admittance valve. It serves its neighbours too.
        static int Vent(int[] t, int[] w, int f)
        {
            int q = FU + f * FS;
            if (w[q + F_CL] != 2 || w[q + F_VENT] != 0) return 1;
            int k = w[q + F_LV], e = w[q + F_H] / 2, s = w[q + F_SIN], g = ED + e * ES, from = FromFloor(w[q + F_TYPE]) || Across(t, w, f) > 0 ? w[q + F_S0] : 450, cost = 50;
            w[SEG0] = w[NOUT];
            At(w, e, s);
            int x = w[PX], y = w[PY], at = -1, high = 0;
            for (int pass = 0; pass < 3 && at < 0; pass++)
            {
                high = pass == 0 ? 1010 : pass == 1 ? 700 : 520;
                if (!Free(w, e, s - 30, s + 30, 0, high + 30)) continue;
                bool left = true, right = true;
                for (int d = 0; d <= 1800 && at < 0 && (left || right); d += 60)
                {
                    cost += 30;
                    if (right && (s + d > w[g + E_S1] - 90 || !Free(w, e, s, s + d + 30, high - 30, high + 30))) right = false;
                    if (right && Clear(t, w, k, e, s + d, high)) at = s + d;
                    if (left && (s - d < w[g + E_S0] + 90 || !Free(w, e, s - d - 30, s, high - 30, high + 30))) left = false;
                    if (at < 0 && left && Clear(t, w, k, e, s - d, high)) at = s - d;
                }
            }
            int v = HBSchema.PL_VENT;
            if (at >= 0)
            {
                Water(w, k, v, 50, x, y, from, x, y, high);
                At(w, e, at);
                Water(w, k, v, 50, x, y, high, w[PX], w[PY], high);
                ToRoof(w, k, w[PX], w[PY], high);
            }
            else
            {
                // along under the floor to a free piece of wall
                for (int d = 60; d <= 2400 && at < 0; d += 60)
                {
                    cost += 30;
                    if (s + d <= w[g + E_S1] - 90 && Clear(t, w, k, e, s + d, 0)) at = s + d;
                    else if (s - d >= w[g + E_S0] + 90 && Clear(t, w, k, e, s - d, 0)) at = s - d;
                }
                int deck = w[q + F_S0];
                if (at >= 0) { At(w, e, at); Water(w, k, v, 50, x, y, deck, w[PX], w[PY], deck + 10); ToRoof(w, k, w[PX], w[PY], deck + 10); }
                else if (Free(w, e, s - 30, s + 30, 0, 510)) Water(w, k, v, 50, x, y, from, x, y, Free(w, e, s - 30, s + 30, 0, 930) ? 900 : 480);
                else Water(w, k, v, 50, w[q + F_X], w[q + F_Y], FromFloor(w[q + F_TYPE]) ? 40 : 450, w[q + F_X], w[q + F_Y], FromFloor(w[q + F_TYPE]) ? 300 : 700);
            }
            for (int o = 0; o < w[NU]; o++)
            {
                int p = FU + o * FS;
                if (w[p + F_LV] != k || w[p + F_CL] != 2 || w[p + F_VENT] != 0) continue;
                At(w, w[p + F_H] / 2, w[p + F_SIN]);
                if (Off(w, x, y) <= (w[p + F_TYPE] == HBSchema.FU_TOILET ? 3000 : 2000)) w[p + F_VENT] = 1;
            }
            w[q + F_VENT] = 1;
            return cost + w[NU] * 4;
        }

        /// Best place on an outside wall of the lowest storey for a pipe to pass, near TX, TY.
        static int Outside(int[] w, int h)
        {
            if (w[HA + h * HSZ + H_ROOM] >= 0 || (w[ED + h / 2 * ES + E_OK] & DECK) == 0) return 1;
            int e = h / 2, s = Keep(w, e, Along(w, e, w[TX], w[TY]), 200);
            for (int k = 0; k < 2; k++)
            {
                At(w, e, s);
                if (Off(w, w[AX], w[AY]) >= 450) break;
                s = Keep(w, e, s + (s > (w[ED + e * ES + E_S0] + w[ED + e * ES + E_S1]) / 2 ? -500 : 500), 200); // step aside from the other pipe
            }
            At(w, e, s);
            double d = Off(w, w[TX], w[TY]);
            if (d >= w[BEST] || (w[PASS] == 0 && Off(w, w[AX], w[AY]) < 450)) return 10;
            if (RoomAt(w, 0, w[PX] + FaceX(w, h) * 1200, w[PY] + FaceY(w, h) * 1200) >= 0) return 40; // into another wing of the house
            w[BEST] = HBGrid.Round(d); w[QE] = e; w[QS] = s; w[XH] = h;
            return 40;
        }

        static int LaneOf(int type) { return type == COLD ? LANE_COLD : LANE_HOT; }
        /// Along the wall: hot on the left and cold on the right for someone facing the fixture.
        static int Aside(int[] w, int h, int s, int type)
        {
            int left = h % 2 == 0 ? 75 : -75;
            return Keep(w, h / 2, s + (type == HOT ? left : -left), 20);
        }

        /// Cold or hot water of one level: every fixture tapped onto the tree, then on to the next level.
        static int Net(int[] t, int[] w, int k)
        {
            int type = w[NET], lane = LaneOf(type), cost = 40, up = CO + k * 4, down = CO + (k - 1) * 4, off = type == COLD ? -45 : 45;
            w[ZR] = lane; w[FALL] = 0;
            Uncover(w, w[RS]);
            if (type == HOT && k == w[KP]) Supply(t, w, w[HEAT], HOT, lane, false);
            bool above = false, below = false;
            for (int f = 0; f < w[NU]; f++)
            {
                if (!Needs(w, f, type)) continue;
                int q = FU + f * FS;
                if (w[q + F_LV] > k) above = true;
                if (w[q + F_LV] < k) below = true;
                if (w[q + F_LV] != k) continue;
                cost += 80;
                if (Dist(w, w[q + F_H] / 2, Aside(w, w[q + F_H], w[q + F_SIN], type)) >= FAR) { Lose(w, f); continue; }
                Supply(t, w, f, type, lane, true);
            }
            bool goUp = above && w[WAY] > 0 && w[up] >= 0 && Dist(w, w[up], w[up + 1] + off) < FAR;
            if (goUp) Tap(w, w[up], w[up + 1] + off, MAIN);
            bool goDown = false;
            int ds = 0, qx = 0, qy = 0, dz = 0;
            if (below && k > 0 && (w[WAY] < 0 || k == w[KP]) && w[down] >= 0)
            {
                At(w, w[down], w[down + 1] + off);
                qx = w[PX]; qy = w[PY];
                ds = Along(w, w[down + 2], qx, qy);
                goDown = Dist(w, w[down + 2], ds) < FAR;
                if (goDown) Tap(w, w[down + 2], ds, MAIN);
            }
            Draw(w, HBSchema.K_PLUMBING, type, MAIN);
            if (goDown)
            {
                // the way down is drawn now, and followed once the storeys above are done
                dz = w[LV + k * LS + L_Z] - w[LV + (k - 1) * LS + L_Z];
                At(w, w[down + 2], ds);
                Water(w, k, type, MAIN, w[PX], w[PY], lane, qx, qy, lane);
                Water(w, k - 1, type, MAIN, qx, qy, lane + dz, qx, qy, lane);
            }
            if (goUp)
            {
                dz = w[LV + (k + 1) * LS + L_Z] - w[LV + k * LS + L_Z];
                At(w, w[up], w[up + 1] + off);
                qx = w[PX]; qy = w[PY];
                Water(w, k, type, MAIN, qx, qy, lane, qx, qy, lane + dz);
                int s = Along(w, w[up + 2], qx, qy);
                At(w, w[up + 2], s);
                Water(w, k + 1, type, MAIN, qx, qy, lane, w[PX], w[PY], lane);
                w[XE] = w[up + 2]; w[XS] = s;
                w[I] = k + 1; w[PH] = P_NET;
                return cost;
            }
            if (w[WAY] > 0)
            {
                if (above) MissAbove(w, k, type);
                w[WAY] = -1; k = w[KP];
            }
            for (int f = 0; f < w[NU]; f++) if (Needs(w, f, type) && w[FU + f * FS + F_LV] < k) goDown = true;
            if (k > 0 && goDown && w[CO + (k - 1) * 4] >= 0)
            {
                w[XE] = w[CO + (k - 1) * 4]; w[XS] = w[CO + (k - 1) * 4 + 1] + off;
                w[I] = k - 1; w[PH] = P_NET;
                return cost;
            }
            if (type == HOT) { Go(w, P_MATCH); return cost; }
            // now the hot side, starting at the heater
            int hq = FU + w[HEAT] * FS;
            if (w[HEAT] < 0 || w[hq + F_CL] == LOST) { Go(w, P_MATCH); return cost; }
            w[NET] = HOT; w[KP] = w[hq + F_LV]; w[WAY] = 1; w[XE] = w[hq + F_H] / 2; w[XS] = Aside(w, w[hq + F_H], w[hq + F_SIN], HOT);
            w[I] = w[KP]; w[PH] = P_NET;
            return cost;
        }

        static void MissAbove(int[] w, int k, int type)
        {
            for (int f = 0; f < w[NU]; f++) if (w[FU + f * FS + F_LV] > k && Needs(w, f, type)) Lose(w, f);
        }

        /// From the main under the floor up in the wall and into the fixture.
        static void Supply(int[] t, int[] w, int f, int type, int lane, bool tap)
        {
            int q = FU + f * FS, h = w[q + F_H], e = h / 2, k = w[q + F_LV], s = Aside(w, h, w[q + F_SIN], type), z = StubZ(w[q + F_TYPE]), size = w[q + F_TYPE] == HBSchema.FU_WATER_HEATER ? MAIN : BRANCH;
            bool wall = Reach(t, w, f, s);
            int x = w[PX], y = w[PY];
            At(w, e, s);
            if (wall)
            {
                Water(w, k, type, size, w[PX], w[PY], lane, w[PX], w[PY], z);
                Water(w, k, type, size, w[PX], w[PY], z, x, y, z);
            }
            else
            {
                double side = type == HOT ? 60 : -60;
                x = HBGrid.Round(w[q + F_X] + FaceY(w, h) * side); y = HBGrid.Round(w[q + F_Y] - FaceX(w, h) * side);
                Water(w, k, type, size, w[PX], w[PY], lane, x, y, lane);
                Water(w, k, type, size, x, y, lane, x, y, z);
            }
            if (tap) Tap(w, e, s, MAIN);
        }
    }
}
