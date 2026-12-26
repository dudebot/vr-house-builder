namespace HouseBuilder
{
    /// How the rooms of the whole house hang together, and what qi does in that net: where it comes in, how much
    /// reaches each room, what settles there and where it leaves again. HBFlow draws one floor; this joins the floors.
    /// The tradition gives the picture (docs/FLOW.md says who); every number here is ours. Not air, not heat.
    ///
    /// Nodes are the outside (0) and every closed room on every level. Edges are the openings, the stairs, and the
    /// drains and fireplaces, each with a conductance. Qi stands outside the front door at strength 1. Through every
    /// edge it passes both ways, as much as the side it comes from is strong; the difference is the stream. So a
    /// bedroom with one door breathes through that door and gets its share, less the further it lies from the front
    /// door. Some settles in every room, by its floor area; some leaves by the exits. In every room
    /// what streams in = what streams out + what settles, to rounding.
    ///
    /// Use: Begin. Then for every level: HBFlow at least up to CLEAR, HBAdvice until Ready, Gather until true.
    /// Then Step until true. Results are shares of all the qi that comes in, 0..1.
    public static class HBTopo
    {
        public const int MAX_LEVELS = 8, MAX_NODES = 80, MAX_EDGES = 240;

        // g[]: progress, the levels from the bottom up, which node a room is, nodes, edges, the order of solving
        public const int G_PHASE = 0, G_LEVELS = 1, G_NODES = 2, G_EDGES = 3, G_MAIN = 4, G_FULL = 5, G_MOUTHS = 6, G_PAINT = 7; // MAIN: edge of the main entrance, -1 without one
        const int G_CURSOR = 8, G_SUB = 9, G_TIME = 10, G_AT = 11, G_FIRST = 12, G_GATHER = 13, G_DONE = 14;
        public const int LEVEL_AT = 32;
        const int MAP_AT = 40, MAP_ROW = 61;
        public const int NODE_AT = 528, NS = 12, N_LEVEL = 0, N_ROOM = 1, N_ROLE = 2, N_FLAGS = 3, N_WAYS = 4, N_USES = 5, N_VIA = 6; // VIA: the edge most qi comes in by, -1 for none; USES: 1 bathroom, 2 bedroom, 4 kitchen
        const int N_SEEN = 7, N_LOW = 8, N_PARENT = 9, N_CURSOR = 10;
        public const int EDGE_AT = 1500, ES = 20, E_KIND = 0, E_ID = 1, E_A = 2, E_B = 3, E_TYPE = 4, E_X = 5, E_Y = 6, E_NX = 7, E_NY = 8, E_WIDTH = 9, E_FLAGS = 10, E_LEVEL = 11, E_X1 = 12, E_Y1 = 13, E_HALF = 14; // N: unit vector from A to B, times 1000; X1, Y1: a stair's top
        const int E_JOB = 15, E_SEEN = 16, E_LINE = 17, E_RUN = 18, E_SILL = 19;
        const int ORDER_AT = 6300;
        public const int GRAPH = 6384;

        // q[]: sums, nodes, edges, then the equations
        public const int Q_TOTAL = 0, Q_KEPT = 1, Q_RUN = 2, Q_DOORS = 3, Q_WINDOWS = 4, Q_DRAINS = 5, Q_MEAN = 6, Q_TOP = 7, Q_AREA = 8, Q_CUT = 9, Q_STALE = 10; // areas in m2; RUN: out by exits in line with a front door
        public const int LEVELMEAN_AT = 16, LEVELAREA_AT = 24;
        public const int QNODE_AT = 32, QN = 12, N_AREA = 0, N_X = 1, N_Y = 2, N_P = 3, N_IN = 4, N_STAY = 5, N_LEAK = 6, N_LINGER = 7, N_BEHIND = 8; // P: strength, 1 outside the front door; LINGER: 1 is as long as the house on average; BEHIND: m2 that can only be reached through here
        const int N_SUM = 9, N_RIGHT = 10, N_REACHED = 11;
        public const int QEDGE_AT = 1004, QE = 4, E_FLOW = 0, E_G = 1; // FLOW: from A to B; G: G * strength of a side is what goes through from that side
        const int E_OPEN = 2, E_FAR = 3;
        const int MATRIX_AT = 1964, ROW = 81;
        public const int VALUES = 8525;

        public const int MOUTH = 1, INNER = 2, STAIR = 3, EXIT = 4, WINDOW = 5, DRAIN = 6, CHIMNEY = 7; // EXIT: any way out for people, also a second front door in line with the main one
        public const int CUT_OFF = 0, GATHERING = 1, STAGNANT = 2, PASS_THROUGH = 3, LOOP = 4, LEAKING = 5;
        public const int EF_RUN = 1, EF_LOOP = 2, EF_BLOCKED = 4;     // in the straight run from a front door; part of a ring; furniture in it
        public const int NF_ENTRANCE = 1, NF_LOOP = 2, NF_RUN = 4;

        // Our numbers. A door of one metre lets 1 through; all rooms together take in 1.
        const double MAIN = 3, SIDE = 1, DOORWAY = 1.2, STAIRS = 0.8, RUNNING = 3; // front door, other front doors, opening without a door, stair, how much more goes through a door in the straight run
        const double OUT_AHEAD = 2, OUT = 0.15, OUT_OPEN = 0.5, GLASS_AHEAD = 0.35, GLASS_LOW = 0.6, GLASS = 0.0025; // exits in line and not; a hole in the outside wall; windows
        const double TOILET = 0.03, BATH = 0.02, SINK = 0.01, FIRE = 0.02;
        const double PER_METRE = 0.05;  // resistance of a metre between an opening and the middle of a room, or of a stair
        const double STALE = 0.35;      // a room with one way in and less than this share of the best room's strength
        const double LEAKY = 0.15;      // a room that loses this share of the house's qi to the outside

        public static int[] NewGraph() { return new int[GRAPH]; }
        public static double[] NewValues() { return new double[VALUES]; }

        public static int Levels(int[] g) { return g[G_LEVELS]; }
        public static int LevelId(int[] g, int i) { return g[LEVEL_AT + i]; }
        public static int LevelIndex(int[] g, int level) { for (int i = 0; i < g[G_LEVELS]; i++) if (g[LEVEL_AT + i] == level) return i; return -1; }
        /// The node of a room of HBFlow, 0 when it is not a closed room.
        public static int NodeOf(int[] g, int level, int room) { int i = LevelIndex(g, level); return i < 0 || room < 1 || room >= MAP_ROW ? 0 : g[MAP_AT + i * MAP_ROW + room]; }
        public static int Node(int[] g, int n, int what) { return g[NODE_AT + n * NS + what]; }
        public static double Value(double[] q, int n, int what) { return q[QNODE_AT + n * QN + what]; }
        public static int Edge(int[] g, int e, int what) { return g[EDGE_AT + e * ES + what]; }
        public static double Flow(double[] q, int e) { return q[QEDGE_AT + e * QE + E_FLOW]; }
        /// What goes through an edge from one side alone, before the other direction is taken off. from: a node at it.
        public static double OneWay(int[] g, double[] q, int e, int from) { return q[QEDGE_AT + e * QE + E_G] * Strength(g, q, e, from); }
        static double Strength(int[] g, double[] q, int e, int node) { return node > 0 ? q[QNODE_AT + node * QN + N_P] : g[EDGE_AT + e * ES + E_KIND] == MOUTH ? 1 : 0; }

        public static void Begin(int[] t, int[] g)
        {
            for (int i = 0; i < NODE_AT; i++) g[i] = 0;
            g[G_MAIN] = -1;
            int level = HBGeom.LowestLevel(t);
            while (level > 0)
            {
                if (g[G_LEVELS] == MAX_LEVELS) { g[G_FULL] = 1; break; }
                g[LEVEL_AT + g[G_LEVELS]] = level; g[G_LEVELS] = g[G_LEVELS] + 1;
                int up = HBGeom.LevelAbove(t, level);
                level = up < 0 ? 0 : t[up];
            }
        }

        // ---------- the net ----------

        /// Adds a bit of the level HBFlow and HBAdvice have just been through. True when the level is in.
        public static bool Gather(int[] t, int[] m, double[] f, double[] pull, double[] fix, int[] job, double[] tmp, int[] g, double[] q)
        {
            int ph = g[G_GATHER], li = LevelIndex(g, m[HBFlow.LEVEL]);
            if (li < 0 || m[HBFlow.NX] == 0) return true;
            if (ph == 0) Rooms(m, f, job, g, q, li);
            else if (ph == 1) Openings(m, fix, job, g, q, li);
            else if (ph == 2) Lines(job, tmp, g);
            else if (ph == 3) Stairs(t, m, f, pull, g, q, li);
            else if (ph == 4) Drains(m, f, pull, job, g, li);
            if (g[G_GATHER] < 5) return false;
            g[G_GATHER] = 0; g[G_CURSOR] = 0;
            return true;
        }

        static void NextPart(int[] g, int at) { g[G_GATHER] = g[G_GATHER] + 1; g[G_CURSOR] = at; }

        static void Rooms(int[] m, double[] f, int[] job, int[] g, double[] q, int li)
        {
            double cell = m[HBFlow.SIZE] * 0.001;
            for (int r = 1; r <= m[HBFlow.ROOMS]; r++)
            {
                int p = r * HBFlow.FR_ROW;
                if (f[p + HBFlow.FR_OPEN] > 0 || f[p] < 4) continue; // a porch, or a sliver between walls
                if (g[G_NODES] == MAX_NODES) { g[G_FULL] = 1; break; }
                int n = g[G_NODES] + 1, a = NODE_AT + n * NS, b = QNODE_AT + n * QN;
                g[G_NODES] = n; g[MAP_AT + li * MAP_ROW + r] = n;
                for (int i = 0; i < NS; i++) g[a + i] = 0;
                for (int i = 0; i < QN; i++) q[b + i] = 0;
                g[a + N_LEVEL] = m[HBFlow.LEVEL]; g[a + N_ROOM] = r; g[a + N_USES] = HBAdvice.Uses(job, r); g[a + N_VIA] = -1;
                q[b + N_AREA] = f[p] * cell * cell;
                q[b + N_X] = m[HBFlow.OX] + (f[p + HBFlow.FR_X] / f[p] + 0.5) * m[HBFlow.SIZE]; q[b + N_Y] = m[HBFlow.OY] + (f[p + HBFlow.FR_Y] / f[p] + 0.5) * m[HBFlow.SIZE];
            }
            g[G_FIRST] = g[G_EDGES];
            NextPart(g, 0);
        }

        // A new edge, or -1 when there are too many.
        static int Add(int[] g, int kind, int id, int a, int b, int type, int level, double x, double y, int width)
        {
            int e = g[G_EDGES], p = EDGE_AT + e * ES;
            if (e == MAX_EDGES) { g[G_FULL] = 1; return -1; }
            g[G_EDGES] = e + 1;
            for (int i = 0; i < ES; i++) g[p + i] = 0;
            g[p + E_KIND] = kind; g[p + E_ID] = id; g[p + E_A] = a; g[p + E_B] = b; g[p + E_TYPE] = type; g[p + E_LEVEL] = level;
            g[p + E_X] = HBGrid.Round(x); g[p + E_Y] = HBGrid.Round(y); g[p + E_WIDTH] = width;
            return e;
        }

        // One opening a call.
        static void Openings(int[] m, double[] fix, int[] job, int[] g, double[] q, int li)
        {
            int i = g[G_CURSOR];
            if (i >= HBAdvice.Openings(job)) { NextPart(g, 0); return; }
            g[G_CURSOR] = i + 1;
            int o = HBAdvice.OPEN_AT + i * HBAdvice.OS, w = job[o + HBAdvice.O_WALL], type = job[o + HBAdvice.O_TYPE];
            int l = g[MAP_AT + li * MAP_ROW + job[o + HBAdvice.O_LEFT]], r = g[MAP_AT + li * MAP_ROW + job[o + HBAdvice.O_RIGHT]];
            if (l == r || type == HBSchema.OP_WINDOW && l > 0 && r > 0) return; // between two rooms a window is only glass
            int kind = l > 0 && r > 0 ? INNER : type == HBSchema.OP_ENTRY ? MOUTH : type == HBSchema.OP_WINDOW ? WINDOW : EXIT;
            // a front door is an edge from outside to in, a way out one from in to outside
            bool fromLeft = kind == INNER || (kind == MOUTH ? l == 0 : l > 0);
            int e = Add(g, kind, job[o + HBAdvice.O_ID], fromLeft ? l : r, fromLeft ? r : l, type, m[HBFlow.LEVEL], job[o], job[o + HBAdvice.O_Y], job[o + HBAdvice.O_TO] - job[o + HBAdvice.O_FROM]);
            if (e < 0) return;
            int p = EDGE_AT + e * ES;
            double len = job[w + HBAdvice.W_LEN], ux = job[w + HBAdvice.W_DX] / len, uy = job[w + HBAdvice.W_DY] / len, s = fromLeft ? 1 : -1;
            g[p + E_NX] = HBGrid.Round(uy * s * 1000); g[p + E_NY] = HBGrid.Round(-ux * s * 1000); g[p + E_HALF] = job[w + HBAdvice.W_HALF]; g[p + E_JOB] = o; g[p + E_SILL] = job[o + HBAdvice.O_SILL];
            // furniture right in front of it, on the worse side, tried at three places across
            double open = 1;
            if (type != HBSchema.OP_WINDOW)
                for (int side = -1; side <= 1; side += 2)
                {
                    int hits = 0;
                    for (int k = -1; k <= 1; k++)
                    {
                        double off = (g[p + E_HALF] + m[HBFlow.SIZE] * 0.6) * side, at = g[p + E_WIDTH] * 0.3 * k;
                        int c = HBFlow.CellAt(m, job[o] - uy * off + ux * at, job[o + HBAdvice.O_Y] + ux * off + uy * at);
                        if (c >= 0 && fix[c] < 0) hits++;
                    }
                    open = System.Math.Min(open, 1 - 0.3 * hits);
                }
            q[QEDGE_AT + e * QE + E_OPEN] = open;
            if (open < 0.5) g[p + E_FLAGS] = EF_BLOCKED;
        }

        // One front door a call: which ways out and windows lie straight ahead of it, and which doors the line goes through.
        static void Lines(int[] job, double[] tmp, int[] g)
        {
            int e = System.Math.Max(g[G_CURSOR], g[G_FIRST]), n = g[G_EDGES];
            while (e < n && g[EDGE_AT + e * ES + E_KIND] != MOUTH) e++;
            if (e >= n) { NextPart(g, HBSchema.HEADER); return; }
            g[G_CURSOR] = e + 1;
            int pe = EDGE_AT + e * ES;
            for (int o = g[G_FIRST]; o < n; o++)
            {
                int po = EDGE_AT + o * ES, kind = g[po + E_KIND];
                if (o == e || kind == INNER || !HBAdvice.InLine(job, g[pe + E_JOB], g[po + E_JOB], tmp)) continue;
                int had = g[po + E_SEEN] - 1;
                if (had >= 0 && !Before(g, e, had)) continue; // the main one of two front doors counts
                g[po + E_SEEN] = e + 1; g[po + E_LINE] = HBGrid.Round(tmp[4]);
                double dx = (tmp[2] - tmp[0]) / tmp[4], dy = (tmp[3] - tmp[1]) / tmp[4];
                for (int k = g[G_FIRST]; k < n; k++)
                {
                    int pk = EDGE_AT + k * ES;
                    if (g[pk + E_KIND] != INNER) continue;
                    double vx = g[pk + E_X] - tmp[0], vy = g[pk + E_Y] - tmp[1], along = vx * dx + vy * dy;
                    if (along > 0 && along < tmp[4] && System.Math.Abs(vx * dy - vy * dx) < g[pk + E_WIDTH] * 0.5 && System.Math.Abs(g[pk + E_NX] * dx + g[pk + E_NY] * dy) > 500) g[pk + E_RUN] = 1;
                }
            }
        }

        // Is front door a more of a main entrance than b: wider, then lower in the house, then the older one.
        static bool Before(int[] g, int a, int b)
        {
            int pa = EDGE_AT + a * ES, pb = EDGE_AT + b * ES;
            if (g[pa + E_WIDTH] != g[pb + E_WIDTH]) return g[pa + E_WIDTH] > g[pb + E_WIDTH];
            int la = LevelIndex(g, g[pa + E_LEVEL]), lb = LevelIndex(g, g[pb + E_LEVEL]);
            return la != lb ? la < lb : g[pa + E_ID] < g[pb + E_ID];
        }

        // Stairs that begin here, and those that arrive here from the level below. The second level to come fills in the other end.
        static void Stairs(int[] t, int[] m, double[] f, double[] pull, int[] g, double[] q, int li)
        {
            int end = HBStore.At(t[HBSchema.COUNT]), o = g[G_CURSOR], level = m[HBFlow.LEVEL], below = li > 0 ? g[LEVEL_AT + li - 1] : 0;
            for (int k = 0; k < 40 && o < end; k++)
            {
                int r = o;
                o += HBSchema.STRIDE;
                if (t[r + HBSchema.KIND] != HBSchema.K_STAIR || t[r + HBSchema.LEVEL] != level && t[r + HBSchema.LEVEL] != below) continue;
                k += 10;
                bool foot = t[r + HBSchema.LEVEL] == level;
                double c = HBStore.Cos(t[r + HBSchema.S_DIR]), s = HBStore.Sin(t[r + HBSchema.S_DIR]), x = t[r + HBSchema.X0], y = t[r + HBSchema.Y0], run = t[r + HBSchema.S_RUN], size = m[HBFlow.SIZE];
                int room = 0;
                // the first floor before the lowest step or past the highest, as HBFlow does
                for (int j = 1; j <= 4 && room == 0; j++)
                {
                    double at = foot ? -size * j : run + size * j;
                    room = HBFlow.RoomAt(m, f, pull, x + c * at, y + s * at);
                }
                int node = room < MAP_ROW ? g[MAP_AT + li * MAP_ROW + room] : 0, e = 0;
                while (e < g[G_EDGES] && !(g[EDGE_AT + e * ES + E_KIND] == STAIR && g[EDGE_AT + e * ES + E_ID] == t[r])) e++;
                if (e == g[G_EDGES] && Add(g, STAIR, t[r], 0, 0, 0, t[r + HBSchema.LEVEL], x, y, t[r + HBSchema.S_WIDTH]) < 0) continue;
                int p = EDGE_AT + e * ES;
                g[p + (foot ? E_A : E_B)] = node;
                g[p + E_X1] = HBGrid.Round(x + c * run); g[p + E_Y1] = HBGrid.Round(y + s * run); g[p + E_NX] = HBGrid.Round(c * 1000); g[p + E_NY] = HBGrid.Round(s * 1000);
                q[QEDGE_AT + e * QE + E_OPEN] = 1;
            }
            g[G_CURSOR] = o;
            if (o >= end) NextPart(g, 0);
        }

        // Where water runs off, and the fireplace.
        static void Drains(int[] m, double[] f, double[] pull, int[] job, int[] g, int li)
        {
            int n = HBAdvice.Things(job), i = g[G_CURSOR];
            for (int k = 0; k < 40 && i < n; k++)
            {
                int p = HBAdvice.THING_AT + i * HBAdvice.TS, type = job[p + HBAdvice.T_TYPE];
                i++;
                if (Runs(type) == 0) continue;
                k += 5;
                int room = HBFlow.RoomAt(m, f, pull, job[p + HBAdvice.T_X], job[p + HBAdvice.T_Y]), node = g[MAP_AT + li * MAP_ROW + room];
                if (node > 0) Add(g, type == HBSchema.FU_FIREPLACE ? CHIMNEY : DRAIN, job[p], node, 0, type, m[HBFlow.LEVEL], job[p + HBAdvice.T_X], job[p + HBAdvice.T_Y], 0);
            }
            g[G_CURSOR] = i;
            if (i >= n) NextPart(g, 0);
        }

        static double Runs(int type)
        {
            return type == HBSchema.FU_TOILET ? TOILET : type == HBSchema.FU_BATH || type == HBSchema.FU_SHOWER ? BATH : type == HBSchema.FU_SINK ? SINK : type == HBSchema.FU_FIREPLACE ? FIRE : 0;
        }

        // ---------- the stream ----------

        const int P_MAIN = 0, P_REACH = 1, P_EDGES = 2, P_ROOMS = 3, P_PIVOT = 4, P_BACK = 5, P_FLOWS = 6, P_ROLES = 7, P_DONE = 8;

        /// After the last level: works out the stream, about budget small steps at a time. True when done.
        public static bool Step(int[] g, double[] q, int budget)
        {
            while (budget > 0 && g[G_PHASE] < P_DONE)
            {
                int ph = g[G_PHASE];
                if (ph == P_MAIN) budget -= FindMain(g, q);
                else if (ph == P_REACH) budget -= Walk(g, q);
                else if (ph == P_EDGES) budget -= Conduct(g, q);
                else if (ph == P_ROOMS) budget -= TakeIn(g, q);
                else if (ph == P_PIVOT) budget -= Pivot(g, q);
                else if (ph == P_BACK) budget -= Back(g, q);
                else if (ph == P_FLOWS) budget -= Streams(g, q);
                else budget -= Roles(g, q);
            }
            return g[G_PHASE] == P_DONE;
        }

        public static bool Ready(int[] g) { return g[G_PHASE] == P_DONE; }

        static void NextPhase(int[] g) { g[G_PHASE] = g[G_PHASE] + 1; g[G_CURSOR] = 0; g[G_SUB] = 0; }

        static int FindMain(int[] g, double[] q)
        {
            int main = -1, n = g[G_EDGES];
            for (int e = 0; e < n; e++) if (g[EDGE_AT + e * ES + E_KIND] == MOUTH && (main < 0 || Before(g, e, main))) main = e;
            g[G_MAIN] = main; g[G_MOUTHS] = 0; g[G_TIME] = 0; g[G_AT] = 0; g[G_DONE] = 0;
            for (int i = 0; i < QNODE_AT; i++) q[i] = 0;
            for (int e = 0; e < n; e++)
            {
                int p = EDGE_AT + e * ES;
                if (g[p + E_KIND] != MOUTH) continue;
                if (e == main || g[p + E_SEEN] != main + 1) { g[G_MOUTHS] = g[G_MOUTHS] + 1; g[NODE_AT + g[p + E_B] * NS + N_FLAGS] = NF_ENTRANCE; continue; }
                // what the main door looks straight at is a way out, like a back door
                g[p + E_KIND] = EXIT; g[p + E_A] = g[p + E_B]; g[p + E_B] = 0; g[p + E_NX] = -g[p + E_NX]; g[p + E_NY] = -g[p + E_NY];
            }
            NextPhase(g);
            return n + 10;
        }

        // A walk through all rooms from the front doors, one move a call: which can be reached, which lie on a ring
        // (Tarjan's low numbers), and how much floor lies behind each.
        static int Walk(int[] g, double[] q)
        {
            int at = g[G_AT], n = g[G_EDGES];
            if (at == 0)
            {
                int e = g[G_CURSOR];
                while (e < n && !(g[EDGE_AT + e * ES + E_KIND] == MOUTH && g[NODE_AT + g[EDGE_AT + e * ES + E_B] * NS + N_SEEN] == 0)) e++;
                g[G_CURSOR] = e;
                if (e >= n) NextPhase(g); else Enter(g, q, g[EDGE_AT + e * ES + E_B], -1);
                return 5;
            }
            int v = NODE_AT + at * NS, k = g[v + N_CURSOR], used = 5;
            for (; k < n; k++)
            {
                used++;
                int p = EDGE_AT + k * ES, a = g[p + E_A], b = g[p + E_B];
                if (a != at && b != at || a == 0 || b == 0 || g[p + E_KIND] != INNER && g[p + E_KIND] != STAIR || g[v + N_PARENT] == k + 1) continue;
                int other = a == at ? b : a, o = NODE_AT + other * NS;
                if (g[o + N_SEEN] > 0) { g[v + N_LOW] = System.Math.Min(g[v + N_LOW], g[o + N_SEEN]); g[p + E_FLAGS] = g[p + E_FLAGS] | EF_LOOP; continue; }
                g[v + N_CURSOR] = k + 1;
                Enter(g, q, other, k);
                return used;
            }
            // all seen: back to where it came from
            int via = g[v + N_PARENT] - 1;
            if (via < 0) { g[G_AT] = 0; return used; }
            int pe = EDGE_AT + via * ES, up = g[pe + E_A] == at ? g[pe + E_B] : g[pe + E_A], u = NODE_AT + up * NS;
            double sum = q[QNODE_AT + at * QN + N_SUM];
            q[QNODE_AT + up * QN + N_SUM] = q[QNODE_AT + up * QN + N_SUM] + sum;
            if (g[v + N_LOW] >= g[u + N_SEEN]) q[QNODE_AT + up * QN + N_BEHIND] = q[QNODE_AT + up * QN + N_BEHIND] + sum;
            if (g[v + N_LOW] <= g[u + N_SEEN]) g[pe + E_FLAGS] = g[pe + E_FLAGS] | EF_LOOP;
            g[u + N_LOW] = System.Math.Min(g[u + N_LOW], g[v + N_LOW]);
            g[G_AT] = up;
            return used;
        }

        static void Enter(int[] g, double[] q, int node, int via)
        {
            int p = NODE_AT + node * NS;
            g[G_TIME] = g[G_TIME] + 1; g[G_AT] = node;
            g[p + N_SEEN] = g[G_TIME]; g[p + N_LOW] = g[G_TIME]; g[p + N_PARENT] = via + 1; g[p + N_CURSOR] = 0;
            double area = q[QNODE_AT + node * QN + N_AREA];
            q[QNODE_AT + node * QN + N_SUM] = area; q[Q_AREA] = q[Q_AREA] + area;
        }

        // One edge a call: how easily qi passes.
        static int Conduct(int[] g, double[] q)
        {
            int e = g[G_CURSOR];
            if (e == 0) for (int i = 0; i <= g[G_NODES]; i++) g[ORDER_AT + i] = 0;
            if (e >= g[G_EDGES]) { NextPhase(g); return 5; }
            g[G_CURSOR] = e + 1;
            int p = EDGE_AT + e * ES, d = QEDGE_AT + e * QE, kind = g[p + E_KIND], seen = g[p + E_SEEN] - 1, a = g[p + E_A], b = g[p + E_B];
            q[d + E_FLOW] = 0; q[d + E_G] = 0;
            if (kind == STAIR && (a == 0 || b == 0)) return 5; // it ends nowhere yet
            if (seen >= 0 && kind != MOUTH) g[p + E_FLAGS] = g[p + E_FLAGS] | EF_RUN;
            if (g[p + E_RUN] == 1) g[p + E_FLAGS] = g[p + E_FLAGS] | EF_RUN;
            if (kind >= DRAIN) { q[d + E_G] = Runs(g[p + E_TYPE]); return 5; }
            double ahead = seen < 0 ? 0 : seen == g[G_MAIN] ? 1 : 0.5, k;
            if (kind == MOUTH) k = e == g[G_MAIN] ? MAIN : SIDE;
            else if (kind == INNER) k = (g[p + E_TYPE] == HBSchema.OP_PASSAGE ? DOORWAY : 1) * (g[p + E_RUN] == 1 ? RUNNING : 1);
            else if (kind == STAIR) k = STAIRS;
            else if (kind == EXIT) k = System.Math.Max(g[p + E_TYPE] == HBSchema.OP_PASSAGE ? OUT_OPEN : OUT, OUT_AHEAD * ahead * (g[p + E_LINE] <= 12000 ? 1 : 0.5));
            else k = System.Math.Max(GLASS, (g[p + E_SILL] < 300 ? GLASS_LOW : GLASS_AHEAD) * ahead);
            double far = Off(g, q, p, a, false) + Off(g, q, p, b, kind == STAIR);
            if (kind == STAIR) { double dx = g[p + E_X1] - g[p + E_X], dy = g[p + E_Y1] - g[p + E_Y]; far += System.Math.Sqrt(dx * dx + dy * dy) * 0.001; }
            q[d + E_FAR] = far;
            q[d + E_G] = 1 / (1 / (g[p + E_WIDTH] * 0.001 * k * q[d + E_OPEN]) + PER_METRE * far * ((g[p + E_FLAGS] & EF_RUN) != 0 ? 0.25 : 1)); // what runs does not go by the middle of the room
            return 10;
        }

        // Metres from an edge to the middle of a room beside it.
        static double Off(int[] g, double[] q, int p, int node, bool top)
        {
            if (node == 0) return 0;
            double dx = q[QNODE_AT + node * QN + N_X] - g[p + (top ? E_X1 : E_X)], dy = q[QNODE_AT + node * QN + N_Y] - g[p + (top ? E_Y1 : E_Y)];
            return System.Math.Sqrt(dx * dx + dy * dy) * 0.001;
        }

        // One room a call, its equation: sum of G * (own strength - the other's) + share of the floor * own strength = 0.
        static int TakeIn(int[] g, double[] q)
        {
            int n = g[G_CURSOR] + 1, nodes = g[G_NODES], at = MATRIX_AT + n * ROW;
            if (n > nodes) { NextPhase(g); return 5; }
            g[G_CURSOR] = n;
            for (int i = 1; i <= nodes; i++) q[at + i] = 0;
            bool reached = g[NODE_AT + n * NS + N_SEEN] > 0;
            double own = reached ? q[QNODE_AT + n * QN + N_AREA] / q[Q_AREA] : 1, right = 0;
            if (reached)
                for (int e = 0; e < g[G_EDGES]; e++)
                {
                    int p = EDGE_AT + e * ES, a = g[p + E_A], b = g[p + E_B];
                    if (a != n && b != n) continue;
                    double c = q[QEDGE_AT + e * QE + E_G];
                    int other = a == n ? b : a;
                    if (c == 0) continue;
                    own += c;
                    if (other > 0) q[at + other] = q[at + other] - c;
                    else if (g[p + E_KIND] == MOUTH) right += c;
                }
            q[at + n] = own; q[QNODE_AT + n * QN + N_RIGHT] = right;
            return nodes + g[G_EDGES] + 10;
        }

        // Takes one room out of the equations a call, the one with the fewest neighbours first, so that nothing much fills up.
        // The numbers stay well behaved: a room's own number is always larger than all its others together.
        static int Pivot(int[] g, double[] q)
        {
            int n = g[G_NODES], best = 0, few = 999, used = n * 2;
            for (int i = 1; i <= n; i++)
            {
                if (g[ORDER_AT + i] < 0) continue; // taken out
                int count = 0, at = MATRIX_AT + i * ROW;
                for (int j = 1; j <= n; j++) if (q[at + j] != 0 && g[ORDER_AT + j] >= 0) count++;
                used += n;
                if (count < few) { few = count; best = i; }
                if (few <= 2) break; // itself and one neighbour: it cannot get better
            }
            if (best == 0) { NextPhase(g); return used; }
            g[G_DONE] = g[G_DONE] + 1; g[ORDER_AT + best] = -g[G_DONE];
            int row = MATRIX_AT + best * ROW;
            for (int i = 1; i <= n; i++)
            {
                if (q[row + i] == 0 || g[ORDER_AT + i] < 0) continue;
                int at = MATRIX_AT + i * ROW;
                double k = q[at + best] / q[row + best];
                for (int j = 1; j <= n; j++) if (q[row + j] != 0 && g[ORDER_AT + j] >= 0) q[at + j] = q[at + j] - k * q[row + j];
                q[QNODE_AT + i * QN + N_RIGHT] = q[QNODE_AT + i * QN + N_RIGHT] - k * q[QNODE_AT + best * QN + N_RIGHT];
                used += n;
            }
            return used;
        }

        // The other way round: the last one out is known first.
        static int Back(int[] g, double[] q)
        {
            int n = g[G_NODES], k = g[G_DONE], i = 1;
            if (k == 0) { NextPhase(g); return 5; }
            g[G_DONE] = k - 1;
            while (g[ORDER_AT + i] != -k) i++;
            int row = MATRIX_AT + i * ROW;
            double v = q[QNODE_AT + i * QN + N_RIGHT];
            for (int j = 1; j <= n; j++) if (g[ORDER_AT + j] < -k && q[row + j] != 0) v -= q[row + j] * q[QNODE_AT + j * QN + N_P];
            q[QNODE_AT + i * QN + N_P] = v / q[row + i];
            return n * 2;
        }

        // Streams along the edges, then the same as shares of what comes in at the front doors. A few edges a call.
        static int Streams(int[] g, double[] q)
        {
            int n = g[G_EDGES], e = g[G_CURSOR];
            if (g[G_SUB] == 0)
            {
                for (int stop = System.Math.Min(n, e + 20); e < stop; e++)
                {
                    int p = EDGE_AT + e * ES, d = QEDGE_AT + e * QE;
                    q[d + E_FLOW] = q[d + E_G] * (Strength(g, q, e, g[p + E_A]) - Strength(g, q, e, g[p + E_B]));
                    if (g[p + E_KIND] == MOUTH) q[Q_TOTAL] = q[Q_TOTAL] + q[d + E_FLOW];
                }
                g[G_CURSOR] = e;
                if (e >= n) { g[G_CURSOR] = 0; g[G_SUB] = 1; }
                return 100;
            }
            double total = q[Q_TOTAL];
            for (int stop = System.Math.Min(n, e + 6); e < stop; e++)
            {
                int p = EDGE_AT + e * ES, d = QEDGE_AT + e * QE, kind = g[p + E_KIND], a = g[p + E_A], b = g[p + E_B];
                if (kind == STAIR && (a == 0 || b == 0)) continue;
                double v = total == 0 ? 0 : q[d + E_FLOW] / total;
                q[d + E_FLOW] = v; q[d + E_G] = total == 0 ? 0 : q[d + E_G] / total;
                int to = v > 0 ? b : v < 0 ? a : 0, flags = ((g[p + E_FLAGS] & EF_LOOP) != 0 ? NF_LOOP : 0) | ((g[p + E_FLAGS] & EF_RUN) != 0 ? NF_RUN : 0);
                if (to > 0) q[QNODE_AT + to * QN + N_IN] = q[QNODE_AT + to * QN + N_IN] + System.Math.Abs(v);
                if (to > 0 && kind <= STAIR)
                {
                    int had = g[NODE_AT + to * NS + N_VIA];
                    if (had < 0 || System.Math.Abs(v) > System.Math.Abs(Flow(q, had))) g[NODE_AT + to * NS + N_VIA] = e;
                }
                int way = kind <= EXIT ? 1 : 0; // people can go there
                if (a > 0) { g[NODE_AT + a * NS + N_FLAGS] = g[NODE_AT + a * NS + N_FLAGS] | flags; g[NODE_AT + a * NS + N_WAYS] = g[NODE_AT + a * NS + N_WAYS] + way; }
                if (b > 0) { g[NODE_AT + b * NS + N_FLAGS] = g[NODE_AT + b * NS + N_FLAGS] | flags; g[NODE_AT + b * NS + N_WAYS] = g[NODE_AT + b * NS + N_WAYS] + way; }
                if (kind < EXIT) continue;
                q[QNODE_AT + a * QN + N_LEAK] = q[QNODE_AT + a * QN + N_LEAK] + v;
                int sum = (g[p + E_FLAGS] & EF_RUN) != 0 ? Q_RUN : kind == EXIT ? Q_DOORS : kind == WINDOW ? Q_WINDOWS : Q_DRAINS;
                q[sum] = q[sum] + v;
            }
            g[G_CURSOR] = e;
            if (e < n) return 100;
            for (int i = 1; i <= g[G_NODES]; i++) q[Q_TOP] = System.Math.Max(q[Q_TOP], q[QNODE_AT + i * QN + N_P]);
            NextPhase(g);
            return 100;
        }

        // What part each room plays. One room a call.
        static int Roles(int[] g, double[] q)
        {
            int n = g[G_CURSOR] + 1;
            if (n > g[G_NODES])
            {
                double floor = System.Math.Max(0.000001, q[Q_AREA]);
                q[Q_MEAN] = q[Q_MEAN] / floor;
                for (int i = 0; i < g[G_LEVELS]; i++) if (q[LEVELAREA_AT + i] > 0) q[LEVELMEAN_AT + i] = q[LEVELMEAN_AT + i] / q[LEVELAREA_AT + i];
                NextPhase(g); return 5;
            }
            g[G_CURSOR] = n;
            int p = NODE_AT + n * NS, d = QNODE_AT + n * QN, li = LevelIndex(g, g[p + N_LEVEL]);
            double area = q[d + N_AREA], s = q[d + N_P];
            if (g[p + N_SEEN] == 0) { g[p + N_ROLE] = CUT_OFF; q[Q_CUT] = q[Q_CUT] + area; return 10; }
            double share = area / q[Q_AREA], stay = share * s / q[Q_TOTAL];
            q[d + N_STAY] = stay; q[Q_KEPT] = q[Q_KEPT] + stay;
            q[d + N_LINGER] = share / q[d + N_IN];
            q[Q_MEAN] = q[Q_MEAN] + area * s;
            q[LEVELMEAN_AT + li] = q[LEVELMEAN_AT + li] + area * s; q[LEVELAREA_AT + li] = q[LEVELAREA_AT + li] + area;
            int role = q[d + N_LEAK] >= LEAKY ? LEAKING : (g[p + N_FLAGS] & NF_LOOP) != 0 ? LOOP : g[p + N_WAYS] > 1 ? PASS_THROUGH : s < STALE * q[Q_TOP] ? STAGNANT : GATHERING;
            g[p + N_ROLE] = role;
            if (role == STAGNANT) q[Q_STALE] = q[Q_STALE] + area;
            return 20;
        }

        // ---------- the picture ----------

        /// Puts the stream into HBFlow's finished picture of a level, a bit at a time: rooms pale where little qi comes,
        /// grey where none does, and ways painted to where it leaves. Set g[G_PAINT] to 0 first. True when done.
        public static bool Paint(int[] g, double[] q, int[] m, int[] cls, double[] right, double[] up, double[] pull, double[] phi, double[] speed, int budget)
        {
            int at = g[G_PAINT], cells = m[HBFlow.NX] * m[HBFlow.NY], level = m[HBFlow.LEVEL], li = LevelIndex(g, level);
            if (li < 0) return true;
            while (budget > 0 && at < cells)
            {
                int c = at;
                at++; budget--;
                if (cls[c] < HBFlow.C_CALM) continue;
                int node = g[MAP_AT + li * MAP_ROW + HBFlow.RoomOf(pull, c)];
                if (node == 0) continue;
                double s = q[Q_TOP] == 0 ? 0 : q[QNODE_AT + node * QN + N_P] / q[Q_TOP];
                if (s == 0) { cls[c] = HBFlow.C_SEALED; speed[c] = 0; }
                else if (cls[c] == HBFlow.C_CALM) speed[c] = 0.2 + (speed[c] - 0.2) * s;
                budget--;
            }
            while (budget > 0 && at < cells + g[G_EDGES])
            {
                int e = at - cells;
                at++; budget -= 30;
                int c = LeavesFrom(g, q, m, e);
                if (c >= 0) HBFlow.PaintWay(m, cls, right, up, pull, phi, speed, c);
            }
            g[G_PAINT] = at;
            return at >= cells + g[G_EDGES];
        }

        // The cell from which a fair part of the stream leaves this level by an edge, or -1.
        static int LeavesFrom(int[] g, double[] q, int[] m, int e)
        {
            int p = EDGE_AT + e * ES, kind = g[p + E_KIND];
            double v = Flow(q, e), off = g[p + E_HALF] + m[HBFlow.SIZE] * 0.6;
            if (System.Math.Abs(v) < 0.02) return -1;
            if (kind == STAIR)
            {
                int from = v > 0 ? g[p + E_A] : g[p + E_B];
                if (g[NODE_AT + from * NS + N_LEVEL] != m[HBFlow.LEVEL]) return -1;
                off = m[HBFlow.SIZE];
                return v > 0 ? HBFlow.CellAt(m, g[p + E_X] - g[p + E_NX] * 0.001 * off, g[p + E_Y] - g[p + E_NY] * 0.001 * off) : HBFlow.CellAt(m, g[p + E_X1] + g[p + E_NX] * 0.001 * off, g[p + E_Y1] + g[p + E_NY] * 0.001 * off);
            }
            if (kind != EXIT && kind != WINDOW || g[p + E_LEVEL] != m[HBFlow.LEVEL]) return -1;
            return HBFlow.CellAt(m, g[p + E_X] - g[p + E_NX] * 0.001 * off, g[p + E_Y] - g[p + E_NY] * 0.001 * off);
        }

        /// The way qi takes on this level to an edge by which it leaves, and a metre on: out of the house or onto the stair.
        /// x, y pairs in mm; returns the number of points, 0 when next to nothing leaves there.
        public static int Way(int[] g, double[] q, int[] m, double[] pull, double[] phi, int e, int[] path)
        {
            int c = LeavesFrom(g, q, m, e), p = EDGE_AT + e * ES;
            if (c < 0) return 0;
            bool stair = g[p + E_KIND] == STAIR, down = stair && Flow(q, e) < 0;
            double x = g[p + (down ? E_X1 : E_X)], y = g[p + (down ? E_Y1 : E_Y)], k = down ? -1 : 1;
            return HBFlow.WayTo(m, pull, phi, c, x + g[p + E_NX] * k, y + g[p + E_NY] * k, path);
        }

        // ---------- the mark for the house: ours, not the tradition's ----------

        public const int PARTS = 4;

        /// Most points a part can give: how strongly qi reaches the rooms, how much of it stays, how much floor is neither cut off nor stagnant, the rules.
        public static int PartMost(int part) { return part == 0 ? 30 : part == 1 ? 25 : part == 2 ? 15 : 30; }
        public static string PartName(int part) { return part == 0 ? "Qi reaches the rooms" : part == 1 ? "Qi stays in the house" : part == 2 ? "No stale rooms" : "The rules"; }

        /// Points for a part. The last three: how many serious, worth fixing and minor findings the whole house has.
        public static int PartPoints(double[] q, int part, int serious, int fix, int minor)
        {
            if (part == 3) return System.Math.Max(0, 30 - 8 * serious - 3 * fix - minor);
            if (q[Q_TOTAL] == 0) return 0;
            double v = part == 0 ? q[Q_MEAN] / 0.6 : part == 1 ? (q[Q_KEPT] - 0.3) / 0.6 : 1 - 2 * (q[Q_CUT] + q[Q_STALE]) / (q[Q_CUT] + q[Q_AREA]);
            return HBGrid.Round(PartMost(part) * System.Math.Max(0, System.Math.Min(1, v)));
        }

        /// 0..100. A house without a front door gets 0: there is nothing to judge.
        public static int Score(double[] q, int serious, int fix, int minor)
        {
            if (q[Q_TOTAL] == 0) return 0;
            int sum = 0;
            for (int i = 0; i < PARTS; i++) sum += PartPoints(q, i, serious, fix, minor);
            return sum;
        }

        public static string RoleName(int role)
        {
            switch (role)
            {
                case CUT_OFF: return "cut off";
                case GATHERING: return "gathering";
                case STAGNANT: return "stagnant";
                case PASS_THROUGH: return "pass-through";
                case LOOP: return "on a loop";
                case LEAKING: return "leaking";
                default: return "";
            }
        }

        public static string RoleMeans(int role)
        {
            switch (role)
            {
                case CUT_OFF: return "No way in from the front door.";
                case GATHERING: return "One way in. Qi turns round here and settles.";
                case STAGNANT: return "One way in, and little qi gets this far.";
                case PASS_THROUGH: return "Qi goes in one way and out another.";
                case LOOP: return "On a ring of rooms: qi can go round.";
                case LEAKING: return "Much of the house's qi leaves from here.";
                default: return "";
            }
        }
    }
}
