namespace HouseBuilder
{
    /// Architectural plan symbols: what a piece of furniture, a door, a window or a device looks like on a drawn plan.
    ///
    /// Draw fills q with primitives of STRIDE numbers and says how many. They are in the piece's own frame, the one of
    /// HBProps: mm, x towards the front, y along the width, the middle of the footprint at 0, 0; turn and move them with
    /// HBProps.Pose. For an opening x is the right hand side of the wall and y runs along the wall, extra is
    /// HBProps.Swing (a shape's S_EXTRA does as well). Draw them in order, later ones cover earlier ones.
    ///
    ///   OP     X0 Y0            X1 Y1            R                 A0 A1
    ///   LINE   from             to
    ///   RECT   corner           other corner     radius of the corners, 0 for sharp ones
    ///   ARC    centre                            radius            start and end in degrees, counter-clockwise, A0 < A1
    ///   OVAL   centre           half axes
    ///   POINT  a corner of a polygon             1: the last one, which closes it
    ///   TEXT   centre                            letter height     number for Label. Draw it upright, whatever way the piece is turned
    ///
    /// TONE is the pen plus 8 times the fill: pens PEN_*, fills FILL_*. A polygon has its tone on every corner. Swings of
    /// doors are PEN_THIN, things over one's head PEN_DASHED.
    public static class HBSymbol
    {
        public const int OP = 0, X0 = 1, Y0 = 2, X1 = 3, Y1 = 4, R = 5, A0 = 6, A1 = 7, TONE = 8, STRIDE = 9;
        public const int LINE = 1, RECT = 2, ARC = 3, OVAL = 4, POINT = 5, TEXT = 6;
        public const int PEN_NONE = 0, PEN_THIN = 1, PEN_NORMAL = 2, PEN_HEAVY = 3, PEN_DASHED = 4;
        // body: paper white; soft: a light tint for bedding and cushions; dark: solid; water and glass: light blue; wood: a light brown
        public const int FILL_NONE = 0, FILL_BODY = 1, FILL_SOFT = 2, FILL_DARK = 3, FILL_WATER = 4, FILL_GLASS = 5, FILL_WOOD = 6, FILL_GREEN = 7;
        public const int MAX = 160; // primitives one symbol may need

        const int THIN = PEN_THIN, NORM = PEN_NORMAL, HEAVY = PEN_HEAVY, DASH = PEN_DASHED;
        const int BODY = PEN_NORMAL + 8 * FILL_BODY, SOFT = PEN_THIN + 8 * FILL_SOFT, WHITE = PEN_THIN + 8 * FILL_BODY, DARK = 8 * FILL_DARK, WATER = PEN_THIN + 8 * FILL_WATER, WOOD = PEN_NORMAL + 8 * FILL_WOOD, GREEN = PEN_THIN + 8 * FILL_GREEN, PANE = PEN_THIN + 8 * FILL_GLASS;

        const int T_WH = 0, T_DW = 1, T_W = 2, T_D = 3, T_REF = 4, T_F = 5, T_HP = 6, T_AH = 7, T_B = 8, T_MW = 9, T_S = 10, T_TV = 11, T_WC = 12, T_WD = 13;
        public static string Label(int n)
        {
            switch (n)
            {
                case T_WH: return "WH";
                case T_DW: return "DW";
                case T_W: return "W";
                case T_D: return "D";
                case T_REF: return "REF";
                case T_F: return "F";
                case T_HP: return "HP";
                case T_AH: return "AH";
                case T_B: return "B";
                case T_MW: return "MW";
                case T_S: return "S";
                case T_TV: return "TV";
                case T_WC: return "WINE";
                case T_WD: return "W/D";
                default: return "";
            }
        }

        // ---------------------------------------------------------------- primitives

        static int Add(int[] q, int n, int op, int x0, int y0, int x1, int y1, int r, int a0, int a1, int tone)
        {
            int p = n * STRIDE;
            if (p + STRIDE > q.Length) return n;
            q[p] = op; q[p + 1] = x0; q[p + 2] = y0; q[p + 3] = x1; q[p + 4] = y1; q[p + 5] = r; q[p + 6] = a0; q[p + 7] = a1; q[p + 8] = tone;
            return n + 1;
        }
        static int Line(int[] q, int n, int x0, int y0, int x1, int y1, int tone) { return Add(q, n, LINE, x0, y0, x1, y1, 0, 0, 0, tone); }
        static int Rect(int[] q, int n, int x0, int y0, int x1, int y1, int r, int tone) { return x1 <= x0 || y1 <= y0 ? n : Add(q, n, RECT, x0, y0, x1, y1, r, 0, 0, tone); }
        static int Oval(int[] q, int n, int x, int y, int rx, int ry, int tone) { return rx <= 0 || ry <= 0 ? n : Add(q, n, OVAL, x, y, rx, ry, 0, 0, 0, tone); }
        static int Arc(int[] q, int n, int x, int y, int r, int a0, int a1, int tone) { return Add(q, n, ARC, x, y, 0, 0, r, a0, a1, tone); }
        static int Text(int[] q, int n, int x, int y, int high, int label) { return Add(q, n, TEXT, x, y, 0, 0, high, label, 0, THIN); }
        static int Point(int[] q, int n, int x, int y, bool last, int tone) { return Add(q, n, POINT, x, y, 0, 0, last ? 1 : 0, 0, 0, tone); }
        /// A rectangle and its mirror image on the other side of y = 0.
        static int Pair(int[] q, int n, int x0, int y0, int x1, int y1, int r, int tone) { n = Rect(q, n, x0, y0, x1, y1, r, tone); return Rect(q, n, x0, -y1, x1, -y0, r, tone); }
        // A thick line at an angle, as a polygon.
        static int Bar(int[] q, int n, double x0, double y0, double x1, double y1, double half, int tone)
        {
            double dx = x1 - x0, dy = y1 - y0, len = System.Math.Sqrt(dx * dx + dy * dy);
            if (len < 1) return n;
            double px = -dy / len * half, py = dx / len * half;
            n = Point(q, n, HBGrid.Round(x0 + px), HBGrid.Round(y0 + py), false, tone); n = Point(q, n, HBGrid.Round(x1 + px), HBGrid.Round(y1 + py), false, tone);
            n = Point(q, n, HBGrid.Round(x1 - px), HBGrid.Round(y1 - py), false, tone); return Point(q, n, HBGrid.Round(x0 - px), HBGrid.Round(y0 - py), true, tone);
        }

        /// Fills q with the symbol of a record's kind, type and look, w wide and d deep, and answers how many primitives.
        /// 0 for what has no symbol here: walls, floors, stairs, cables and pipes.
        public static int Draw(int kind, int type, int style, int w, int d, int extra, int[] q)
        {
            if (kind == HBSchema.K_OPENING)
            {
                style = HBCatalog.Clamped(style, HBCatalog.OpeningStyles(type));
                return type == HBSchema.OP_WINDOW ? Window(q, style, extra & 3, w / 2, d / 2) : type == HBSchema.OP_PASSAGE ? Passage(q, style, w / 2, d / 2) : Door(q, type, style, extra & 3, w / 2, d / 2);
            }
            if (kind == HBSchema.K_ELECTRICAL) return Device(q, type);
            if (kind != HBSchema.K_FURNITURE) return 0;
            style = HBCatalog.Clamped(style, HBCatalog.Styles(type));
            int W = w / 2, D = d / 2;
            switch (type)
            {
                case HBSchema.FU_BED: case HBSchema.FU_CRIB: case HBSchema.FU_BUNK_BED: return Bed(q, type, style, W, D);
                case HBSchema.FU_SOFA: case HBSchema.FU_ARMCHAIR: case HBSchema.FU_SECTIONAL: case HBSchema.FU_OFFICE_CHAIR: case HBSchema.FU_CHAIR: case HBSchema.FU_STOOL: case HBSchema.FU_BENCH: case HBSchema.FU_OTTOMAN: return Seat(q, type, style, W, D);
                case HBSchema.FU_TABLE: case HBSchema.FU_COFFEE_TABLE: case HBSchema.FU_DESK: return Table(q, type, style, W, D);
                case HBSchema.FU_SINK: case HBSchema.FU_TOILET: case HBSchema.FU_SHOWER: case HBSchema.FU_BATH: return Wet(q, type, style, W, D);
                case HBSchema.FU_STOVE: case HBSchema.FU_FRIDGE: case HBSchema.FU_CABINET: case HBSchema.FU_UPPER_CABINET: case HBSchema.FU_ISLAND: case HBSchema.FU_MICROWAVE: case HBSchema.FU_RANGE_HOOD: case HBSchema.FU_DISHWASHER: return Kitchen(q, type, style, W, D);
                case HBSchema.FU_WATER_HEATER: case HBSchema.FU_WASHER: case HBSchema.FU_DRYER: case HBSchema.FU_FURNACE: case HBSchema.FU_HEAT_PUMP: case HBSchema.FU_RADIATOR: case HBSchema.FU_FIREPLACE: case HBSchema.FU_CEILING_FAN: return Machine(q, type, style, W, D);
                case HBSchema.FU_CAR: case HBSchema.FU_WORKBENCH: case HBSchema.FU_TREADMILL: case HBSchema.FU_POOL_TABLE: case HBSchema.FU_PIANO: return Leisure(q, type, style, W, D);
                default: return Storage(q, type, style, W, D);
            }
        }

        // ---------------------------------------------------------------- doors and windows

        // The two ends of the wall at an opening, and the opening itself cleared.
        static int Jambs(int[] q, int W, int T)
        {
            int n = Rect(q, 0, -T, -W, T, W, 0, 8 * FILL_BODY);
            n = Line(q, n, -T, -W, T, -W, NORM);
            return Line(q, n, -T, W, T, W, NORM);
        }

        static int Passage(int[] q, int style, int W, int T)
        {
            int n = Jambs(q, W, T);
            n = Line(q, n, -T, -W, -T, W, DASH); // the wall goes on over one's head
            n = Line(q, n, T, -W, T, W, DASH);
            if (style == HBCatalog.P_ARCH) { n = Line(q, n, -T, -W, T, W, DASH); return Line(q, n, -T, W, T, -W, DASH); }
            return style == HBCatalog.P_CASED ? Pair(q, n, -T - 14, W, T + 14, W + 60, 0, WHITE) : n;
        }

        // A leaf at right angles to the wall and the quarter circle it draws. along: 1 hinged at -y, -1 at +y; y: the
        // hinge; len: the leaf.
        static int Swing(int[] q, int n, int along, int side, int y, int T, int len, bool glass)
        {
            int x = side * T, a = side > 0 ? x : x - len, e = side > 0 ? x + len : x;
            n = Rect(q, n, a, along > 0 ? y : y - 40, e, along > 0 ? y + 40 : y, 0, glass ? PEN_NORMAL + 8 * FILL_GLASS : BODY);
            int from = side > 0 ? (along > 0 ? 0 : 270) : along > 0 ? 90 : 180;
            return Arc(q, n, x, y, len, from, from + 90, THIN);
        }

        static int Door(int[] q, int type, int style, int swing, int W, int T)
        {
            int along = (swing & 1) == 0 ? 1 : -1, side = (swing & 2) == 0 ? -1 : 1, n = Jambs(q, W, T);
            bool inner = type == HBSchema.OP_DOOR, twin = inner ? style == HBCatalog.D_DOUBLE : type == HBSchema.OP_ENTRY ? style == HBCatalog.E_DOUBLE : style == HBCatalog.B_DOUBLE;
            if (!inner) { n = Line(q, n, -T, -W, -T, W, THIN); n = Line(q, n, T, -W, T, W, THIN); } // threshold
            if (twin)
            {
                n = Swing(q, n, 1, side, -W, T, W, true);
                return Swing(q, n, -1, side, W, T, W, true);
            }
            if (inner && style == HBCatalog.D_SLIDING)
            {
                n = Rect(q, n, -32, -W, -4, 40, 0, BODY);
                n = Rect(q, n, 4, -W * 20 / 100, 32, W * 80 / 100, 0, BODY);
                return Arrow(q, n, T + 90, W * 70 / 100, -W * 10 / 100);
            }
            if (inner && style == HBCatalog.D_POCKET)
            {
                // half out of the wall, the pocket it runs in dashed
                int near = along * W * 10 / 100, end = -along * W, deep = -along * W * 290 / 100;
                n = Rect(q, n, -20, along > 0 ? end : near, 20, along > 0 ? near : end, 0, BODY);
                n = Line(q, n, -32, end, -32, deep, DASH); n = Line(q, n, 32, end, 32, deep, DASH);
                return Line(q, n, -32, deep, 32, deep, DASH);
            }
            if (inner && style == HBCatalog.D_BIFOLD)
            {
                bool two = W >= 450;
                double leaf = (two ? W : W * 2 - 20) * 0.5, x = side * leaf * 0.82, y = leaf * 0.57;
                for (int k = -1; k <= 1; k += 2)
                {
                    if (!two && k > 0) break;
                    n = Bar(q, n, 0, k * W, x, k * (W - y), 18, BODY);
                    n = Bar(q, n, x, k * (W - y), 0, k * (W - 2 * y), 18, BODY);
                }
                return n;
            }
            if (inner && style == HBCatalog.D_BARN)
            {
                int x = side * (T + 62), half = W + 40, mid = -along * W;
                n = Line(q, n, side * (T + 30), mid - half, side * (T + 30), along > 0 ? W + 40 : W * 3 + 40, THIN); // rail
                if (along > 0) n = Line(q, n, side * (T + 30), -W * 3 - 40, side * (T + 30), mid - half, THIN); else n = Line(q, n, side * (T + 30), -W - 40, side * (T + 30), mid - half, THIN);
                n = Rect(q, n, x - 20, mid - half, x + 20, mid + half, 0, WOOD);
                return Arrow(q, n, side * (T + 160), mid, mid + along * W);
            }
            if (type == HBSchema.OP_BACKDOOR && style == HBCatalog.B_PATIO)
            {
                int go = -along * W * 30 / 100;
                n = Rect(q, n, -44, along > 0 ? -W : -30, -6, along > 0 ? 30 : W, 0, PEN_NORMAL + 8 * FILL_GLASS);
                n = Rect(q, n, 6, (along > 0 ? -30 : -W) + go, 44, (along > 0 ? W : 30) + go, 0, PEN_NORMAL + 8 * FILL_GLASS);
                return Arrow(q, n, T + 100, along * W * 60 / 100, -along * W * 10 / 100);
            }
            if (type == HBSchema.OP_BACKDOOR && style == HBCatalog.B_GARAGE)
            {
                n = Rect(q, n, -25, -W, 25, W, 0, BODY);
                // where it hangs when it is open: under the ceiling inside
                int a = side * T, e = side * (T + 2150);
                n = Line(q, n, a, -W + 40, e, -W + 40, DASH); n = Line(q, n, a, W - 40, e, W - 40, DASH);
                n = Line(q, n, e, -W + 40, e, W - 40, DASH);
                for (int i = 1; i < 4; i++) n = Line(q, n, -25, -W + W * 2 * i / 4, 25, -W + W * 2 * i / 4, THIN);
                return n;
            }
            if (type == HBSchema.OP_ENTRY && style == HBCatalog.E_SIDELIGHTS)
            {
                int half = HBOpenings.Between(W);
                n = Rect(q, n, -15, -W, 15, -half, 0, PANE); n = Rect(q, n, -15, half, 15, W, 0, PANE);
                n = Rect(q, n, -45, -half - 45, 45, -half, 0, BODY); n = Rect(q, n, -45, half, 45, half + 45, 0, BODY);
                return Swing(q, n, along, side, -along * half, T, half * 2, false);
            }
            return Swing(q, n, along, side, -along * W, T, W * 2, (inner && style == HBCatalog.D_GLASS) || (type == HBSchema.OP_BACKDOOR && style <= HBCatalog.B_GLASS));
        }

        // Which way a leaf slides, beside it at x.
        static int Arrow(int[] q, int n, int x, int y0, int y1)
        {
            int s = y1 > y0 ? -1 : 1;
            n = Line(q, n, x, y0, x, y1, THIN);
            n = Line(q, n, x, y1, x - 35, y1 + s * 70, THIN);
            return Line(q, n, x, y1, x + 35, y1 + s * 70, THIN);
        }

        static int Window(int[] q, int style, int swing, int W, int T)
        {
            int n = Jambs(q, W, T), side = (swing & 2) == 0 ? 1 : -1, units;
            if (style == HBCatalog.W_BAY)
            {
                int far = side * (T + HBOpenings.BayDepth(W)), face = side * T, flank = W * 45 / 100;
                n = Point(q, n, face, -W, false, 8 * FILL_BODY); n = Point(q, n, far, -flank, false, 8 * FILL_BODY); n = Point(q, n, far, flank, false, 8 * FILL_BODY); n = Point(q, n, face, W, true, 8 * FILL_BODY);
                n = Bar(q, n, face, -W, far, -flank, 32, PEN_NORMAL + 8 * FILL_GLASS); n = Bar(q, n, face, W, far, flank, 32, PEN_NORMAL + 8 * FILL_GLASS);
                n = Bar(q, n, far, -flank, far, flank, 32, PEN_NORMAL + 8 * FILL_GLASS);
                return Line(q, n, -side * T, -W, -side * T, W, THIN);
            }
            n = Rect(q, n, -T, -W, T, W, 0, BODY);
            if (style == HBCatalog.W_SLIDING)
            {
                n = Rect(q, n, 4, -W, 34, 25, 0, PANE);
                n = Rect(q, n, -34, -25 - W * 22 / 100, -4, W - W * 22 / 100, 0, PANE);
                return Arrow(q, n, -T - 90, W * 60 / 100, -W * 5 / 100);
            }
            if (style == HBCatalog.W_PICTURE) return Rect(q, n, -14, -W, 14, W, 0, PANE);
            if (style == HBCatalog.W_CASEMENT)
            {
                units = (W * 2 + 450) / 750;
                if (units < 1) units = 1;
                for (int i = 0; i < units; i++)
                {
                    int a = -W + W * 2 * i / units, e = -W + W * 2 * (i + 1) / units, len = e - a;
                    bool left = i * 2 < units;
                    double hy = left ? a : e;
                    n = Bar(q, n, side * 25, hy, side * 25 + side * 0.642787609686539 * len, hy + (left ? 1 : -1) * 0.766044443118978 * len, 14, PANE);
                    if (i > 0) n = Line(q, n, -T, a, T, a, NORM);
                }
                return Line(q, n, 0, -W, 0, W, THIN);
            }
            if (style == HBCatalog.W_AWNING)
            {
                // leans out: seen from above as a strip outside the wall
                n = Rect(q, n, side > 0 ? 10 : -T - 130, -W + 25, side > 0 ? T + 130 : -10, W - 25, 0, PANE);
                return Line(q, n, 0, -W, 0, W, THIN);
            }
            // two sashes one behind the other
            n = Rect(q, n, 2, -W, 26, W, 0, PANE); n = Rect(q, n, -26, -W, -2, W, 0, PANE);
            units = style == HBCatalog.W_GRID ? HBGrid.Round(W * 2 / 330.0) : (W * 2 + 450) / 1000;
            for (int i = 1; i < units; i++) n = Line(q, n, style == HBCatalog.W_GRID ? -26 : -T, -W + W * 2 * i / units, style == HBCatalog.W_GRID ? 26 : T, -W + W * 2 * i / units, style == HBCatalog.W_GRID ? THIN : NORM);
            return n;
        }

        // Usual electrical symbols: an outlet is a circle with two bars, a switch an S, a light a circle with a cross.
        static int Device(int[] q, int type)
        {
            int n = 0;
            if (type == HBSchema.EL_OUTLET) { n = Oval(q, n, 60, 0, 60, 60, BODY); n = Line(q, n, 0, -22, 150, -22, NORM); return Line(q, n, 0, 22, 150, 22, NORM); }
            if (type == HBSchema.EL_SWITCH) return Text(q, n, 90, 0, 170, T_S);
            if (type == HBSchema.EL_LIGHT) { n = Oval(q, n, 0, 0, 110, 110, BODY); n = Line(q, n, -150, 0, 150, 0, NORM); return Line(q, n, 0, -150, 0, 150, NORM); }
            if (type == HBSchema.EL_PANEL) { n = Rect(q, n, -45, -200, 45, 200, 0, BODY); n = Point(q, n, -45, -200, false, DARK); n = Point(q, n, 45, 200, false, DARK); return Point(q, n, -45, 200, true, DARK); }
            return 0;
        }

        // ---------------------------------------------------------------- beds

        // Mattress with pillows and the sheet turned down, head at x0.
        static int Bedding(int[] q, int n, int x0, int x1, int W)
        {
            int d = x1 - x0, pillows = W < 620 ? 1 : 2, fold = x0 + d * 36 / 100;
            n = Rect(q, n, x0, -W, x1, W, 50, WHITE);
            for (int i = 0; i < pillows; i++) n = Rect(q, n, x0 + 50, -W + W * 2 * i / pillows + 60, x0 + 50 + d * 17 / 100, -W + W * 2 * (i + 1) / pillows - 60, 70, WHITE);
            n = Rect(q, n, fold, -W, x1, W, 40, SOFT);
            // the corner folded back
            n = Rect(q, n, fold, -W, fold + d * 7 / 100, W, 0, WHITE);
            n = Point(q, n, fold, W, false, WHITE); n = Point(q, n, fold, W - (W < 400 ? W : 400), false, WHITE); return Point(q, n, fold + 330, W, true, WHITE);
        }

        static int Bed(int[] q, int type, int style, int W, int D)
        {
            int n = 0;
            if (type == HBSchema.FU_CRIB)
            {
                n = Rect(q, n, -D, -W, D, W, 30, BODY);
                n = Rect(q, n, -D + 45, -W + 45, D - 45, W - 45, 40, SOFT);
                n = Rect(q, n, -D + 80, -W + 120, -D + 290, W - 120, 60, WHITE);
                int bars = style == 0 ? D * 2 / 120 : 0;
                for (int i = 1; i < bars; i++) { int x = -D + D * 2 * i / bars; n = Line(q, n, x, -W, x, -W + 45, THIN); n = Line(q, n, x, W - 45, x, W, THIN); }
                if (style == 1) n = Pair(q, n, -D, W - 45, 0, W, 0, WOOD);
                return n;
            }
            if (type == HBSchema.FU_BUNK_BED)
            {
                n = Rect(q, n, -D, -W, D, W, 0, WOOD);
                n = Bedding(q, n, -D + 70, D - 70, W - 50);
                for (int k = -1; k <= 1; k += 2) n = Pair(q, n, k * (D - 35) - 35, W - 70, k * (D - 35) + 35, W, 0, 8 * FILL_DARK);
                n = Rect(q, n, D - 25, 40, D + 25, W - 90, 0, WOOD); // ladder
                for (int i = 1; i < 4; i++) n = Line(q, n, D - 25, 40 + (W - 130) * i / 4, D + 25, 40 + (W - 130) * i / 4, THIN);
                if (style == 1) { n = Rect(q, n, -D + 60, -W + 40, D * 35 / 100, W * 20 / 100, 0, DASH); return n; } // desk below
                n = Line(q, n, -D + 70, -W + 50, D - 70, W - 50, DASH); // one over the other
                return n;
            }
            if (style == 4)
            {
                n = Rect(q, n, -D, -W, D, W, 30, WOOD);
                n = Rect(q, n, -D + 50, -W + 55, D, W - 55, 40, SOFT);
                int cushions = W * 2 / 560;
                for (int i = 0; i < cushions; i++) n = Rect(q, n, -D + 50, -W + 65 + (W * 2 - 130) * i / cushions + 8, -D + 230, -W + 65 + (W * 2 - 130) * (i + 1) / cushions - 8, 50, WHITE);
                return n;
            }
            int head = style == 1 ? 120 : style == 2 ? 60 : style == 3 ? 240 : style == 5 ? 40 : 70, side = style == 1 ? 45 : style == 2 ? 70 : 12;
            n = Rect(q, n, -D, -W, D, W, style == 1 ? 60 : 15, style == 1 ? PEN_NORMAL + 8 * FILL_SOFT : WOOD);
            n = Bedding(q, n, -D + head, D - (style == 1 || style == 5 ? 40 : 15), W - side);
            n = Line(q, n, -D + head, -W, -D + head, W, NORM);
            if (style == 1) { int rolls = W * 2 / 230; for (int i = 1; i < rolls; i++) n = Line(q, n, -D, -W + W * 2 * i / rolls, -D + head, -W + W * 2 * i / rolls, THIN); }
            if (style == 2) { for (int k = -1; k <= 1; k += 2) n = Pair(q, n, k * (D - 40) - 40, W - 80, k * (D - 40) + 40, W, 0, DARK); n = Rect(q, n, -D + 40, -W + 40, D - 40, W - 40, 0, DASH); }
            if (style == 3) { n = Line(q, n, 0, -W, 0, -W - 60, THIN); n = Line(q, n, 0, W, 0, W + 60, THIN); n = Line(q, n, -D + 260, -W - 60, D - 20, -W - 60, DASH); n = Line(q, n, -D + 260, W + 60, D - 20, W + 60, DASH); }
            if (style == 5) for (int k = -1; k <= 1; k += 2) { n = Oval(q, n, k * (D - 22), W - 22, 30, 30, DARK); n = Oval(q, n, k * (D - 22), -W + 22, 30, 30, DARK); }
            return n;
        }

        // ---------------------------------------------------------------- seats and tables

        // A dining chair at (x, y) that looks along dx, dy (one of them 0).
        static int Chair(int[] q, int n, int x, int y, int dx, int dy)
        {
            n = Rect(q, n, x - 210, y - 210, x + 210, y + 210, 70, SOFT);
            return dy == 0 ? Rect(q, n, x - dx * 200 - 25, y - 210, x - dx * 200 + 25, y + 210, 20, BODY) : Rect(q, n, x - 210, y - dy * 200 - 25, x + 210, y - dy * 200 + 25, 20, BODY);
        }

        // Back and arms round, a line between the seats, back cushions.
        static int SofaPart(int[] q, int n, int x0, int x1, int y0, int y1, int back, int seats)
        {
            for (int i = 0; i < seats; i++)
            {
                int a = y0 + (y1 - y0) * i / seats, e = y0 + (y1 - y0) * (i + 1) / seats;
                n = Rect(q, n, x0 + back, a + 6, x1 - 8, e - 6, 50, SOFT);
                n = Rect(q, n, x0 + back - 30, a + 15, x0 + back + 140, e - 15, 45, WHITE);
            }
            return n;
        }

        static int Seat(int[] q, int type, int style, int W, int D)
        {
            int n = 0, seats, arm = 170;
            switch (type)
            {
                case HBSchema.FU_SOFA:
                    seats = style == 1 ? 2 : style == 3 ? 1 : W * 2 < 1500 ? 2 : HBGrid.Round((W * 2 - 340) / 640.0);
                    if (style == 3)
                    {
                        // slatted wooden arms, one mattress
                        n = Rect(q, n, -D, -W, D, W, 0, WOOD);
                        n = Rect(q, n, -D + 40, -W + 80, D, W - 80, 40, SOFT);
                        n = Line(q, n, -D + 230, -W + 80, -D + 230, W - 80, THIN);
                        n = Rect(q, n, -D + 250, -W + 110, -D + 400, -W + 560, 50, WHITE);
                        return Rect(q, n, -D + 250, W - 520, D - 60, W - 110, 30, WHITE);
                    }
                    n = Rect(q, n, -D, -W, D, W, style == 1 ? 40 : 110, BODY);
                    if (style == 2)
                    {
                        // rolled arms and back, buttons
                        n = Rect(q, n, -D + 20, -W + 5, D, -W + 185, 85, BODY); n = Rect(q, n, -D + 20, W - 185, D, W - 5, 85, BODY); n = Rect(q, n, -D, -W + 30, -D + 200, W - 30, 85, BODY);
                        for (int i = 0; i < seats; i++) n = Rect(q, n, -D + 210, -W + 190 + (W * 2 - 380) * i / seats + 5, D - 20, -W + 190 + (W * 2 - 380) * (i + 1) / seats - 5, 30, SOFT);
                        int dots = W * 2 / 230;
                        for (int i = 0; i < dots; i++) n = Oval(q, n, -D + 160, -W + 200 + (W * 2 - 400) * (i * 2 + 1) / (dots * 2), 16, 16, DARK);
                        return n;
                    }
                    arm = style == 1 ? 200 : 170;
                    n = SofaPart(q, n, -D, D, -W + arm, W - arm, 200, seats);
                    n = Line(q, n, -D + 60, -W + arm, D, -W + arm, NORM); n = Line(q, n, -D + 60, W - arm, D, W - arm, NORM);
                    return style == 1 ? Rect(q, n, D - 330, -W + arm + 30, D - 60, -W + arm + 420, 30, WHITE) : n; // a throw
                case HBSchema.FU_SECTIONAL: return Corner(q, style, W, D);
                case HBSchema.FU_ARMCHAIR:
                    if (style == 4) { n = Oval(q, n, 0, 0, D, W, BODY); return Oval(q, n, 60, 0, D - 90, W - 140, SOFT); }
                    if (style == 3)
                    {
                        n = Rect(q, n, -D + 40, -W, D, -W + 70, 25, WOOD); n = Rect(q, n, -D + 40, W - 70, D, W, 25, WOOD);
                        n = Rect(q, n, -D + 60, -W + 50, D - 10, W - 50, 40, SOFT);
                        return Rect(q, n, -D, -W + 45, -D + 170, W - 45, 40, BODY);
                    }
                    if (style == 2)
                    {
                        n = Rect(q, n, -D + 100, -W, D - 260, W, 90, BODY);
                        n = Rect(q, n, -D, -W + 170, D - 260, W - 170, 80, SOFT);
                        n = Line(q, n, -D + 330, -W + 180, -D + 330, W - 180, THIN);
                        return Rect(q, n, D - 250, -W + 195, D, W - 195, 60, SOFT); // the foot rest
                    }
                    if (style == 1) { n = Rect(q, n, -D, -W + 30, D, W - 30, 90, BODY); n = Pair(q, n, -D + 50, W - 130, -D + 390, W, 60, BODY); n = Rect(q, n, -D + 170, -W + 140, D - 5, W - 140, 60, SOFT); return Rect(q, n, -D + 160, -170, -D + 290, 170, 50, WHITE); }
                    n = Rect(q, n, -D, -W, D, W, 110, BODY);
                    n = SofaPart(q, n, -D, D, -W + 170, W - 170, 200, 1);
                    return n;
                case HBSchema.FU_CHAIR:
                    n = Rect(q, n, -D, -W, D, W, style == 2 ? 200 : 60, SOFT);
                    n = Rect(q, n, -D, -W, -D + 60, W, 25, BODY);
                    return style == 1 ? Line(q, n, -D + 30, -W, -D + 30, W, THIN) : n;
                case HBSchema.FU_OFFICE_CHAIR:
                    for (int i = 0; i < 5; i++) n = Line(q, n, 0, 0, HBGrid.Round(HBStore.Cos(i * 75) * (D - 20)), HBGrid.Round(HBStore.Sin(i * 75) * (W - 20)), NORM);
                    n = Rect(q, n, -D + 90, -W + 80, D - 50, W - 80, 110, SOFT);
                    n = Pair(q, n, -130, W - 85, 150, W - 20, 30, BODY);
                    return Rect(q, n, -D + (style == 1 ? 20 : 45), -W + 85, -D + (style == 1 ? 170 : 110), W - 85, 40, BODY);
                case HBSchema.FU_STOOL:
                    if (style == 0) { n = Oval(q, n, 0, 0, D, W, BODY); return Oval(q, n, 0, 0, D - 30, W - 30, SOFT); }
                    if (style == 2) { n = Rect(q, n, -D * 72 / 100, -W, D * 72 / 100, W, 60, WOOD); n = Line(q, n, -D * 72 / 100, -W * 45 / 100, D * 72 / 100, -W * 45 / 100, THIN); return Line(q, n, -D * 72 / 100, W * 45 / 100, D * 72 / 100, W * 45 / 100, THIN); }
                    n = Rect(q, n, -D * 88 / 100, -W * 90 / 100, D * 88 / 100, W * 90 / 100, 60, SOFT);
                    return Rect(q, n, -D, -W * 90 / 100, -D * 72 / 100, W * 90 / 100, 25, BODY);
                case HBSchema.FU_BENCH:
                    n = Rect(q, n, -D, -W, D, W, style == 0 ? 0 : 40, style == 0 ? WOOD : PEN_NORMAL + 8 * FILL_SOFT);
                    if (style == 0) return Line(q, n, 0, -W, 0, W, THIN);
                    seats = style == 1 ? W * 2 / 200 : HBGrid.Round(W * 2 / 380.0);
                    if (style == 2) { for (int i = 1; i < seats; i++) n = Line(q, n, -D, -W + W * 2 * i / seats, D, -W + W * 2 * i / seats, DASH); return n; }
                    for (int i = 0; i < seats; i++) { int y = -W + W * 2 * (i * 2 + 1) / (seats * 2); n = Oval(q, n, -D * 40 / 100, y, 14, 14, DARK); n = Oval(q, n, D * 40 / 100, y, 14, 14, DARK); }
                    return n;
                default: // ottoman
                    if (style == 1)
                    {
                        n = Oval(q, n, 0, 0, D, W, PEN_NORMAL + 8 * FILL_SOFT);
                        for (int i = 0; i < 4; i++) { int x = HBGrid.Round(HBStore.Cos(i * 45) * D), y = HBGrid.Round(HBStore.Sin(i * 45) * W); n = Line(q, n, -x, -y, x, y, THIN); }
                        return Oval(q, n, 0, 0, 40, 40, WHITE);
                    }
                    n = Rect(q, n, -D, -W, D, W, 60, PEN_NORMAL + 8 * FILL_SOFT);
                    if (style == 2) return Rect(q, n, -D + 40, -W + 40, D - 40, W - 40, 40, THIN);
                    seats = W * 2 / 180;
                    for (int i = 0; i < seats; i++) { int y = -W + W * 2 * (i * 2 + 1) / (seats * 2); n = Oval(q, n, -D * 42 / 100, y, 14, 14, DARK); n = Oval(q, n, D * 42 / 100, y, 14, 14, DARK); }
                    return n;
            }
        }

        // The outline in one stroke, then the cushions; measures as in HBSeats.Sectional.
        static int Corner(int[] q, int look, int W, int D)
        {
            int d = D * 2, w = W * 2, deep = d < 1500 ? d * 62 / 100 : 950, n = 0;
            if (look == 2) deep = 950 < d * 45 / 100 ? 950 : d * 45 / 100;
            int wide = look == 2 ? deep : look == 3 ? w * 27 / 100 : w * 38 / 100, front = -D + deep;
            if (look != 2 && wide > 1050) wide = 1050;
            bool left = look == 1 || look == 3, right = look != 1;
            n = Point(q, n, -D, -W, false, BODY);
            if (left) { n = Point(q, n, D, -W, false, BODY); n = Point(q, n, D, -W + wide, false, BODY); n = Point(q, n, front, -W + wide, false, BODY); } else n = Point(q, n, front, -W, false, BODY);
            if (right) { n = Point(q, n, front, W - wide, false, BODY); n = Point(q, n, D, W - wide, false, BODY); n = Point(q, n, D, W, false, BODY); } else n = Point(q, n, front, W, false, BODY);
            n = Point(q, n, -D, W, true, BODY);
            int y0 = left ? -W + wide : -W + 180, y2 = right ? W - wide : W - 180, seats = (y2 - y0) / 600;
            if (seats < 1) seats = 1;
            n = SofaPart(q, n, -D, front, y0, y2, 200, seats);
            if (look == 2)
            {
                int count = (d - deep) / 620 < 1 ? 1 : (d - deep) / 620;
                n = Rect(q, n, -D + 200, W - wide + 6, front, W - 200, 50, SOFT);
                for (int i = 0; i < count; i++)
                {
                    int a = front + (D - 185 - front) * i / count, e = front + (D - 185 - front) * (i + 1) / count;
                    n = Rect(q, n, a + 6, W - wide + 8, e - 6, W - 200, 50, SOFT); n = Rect(q, n, a + 15, W - 340, e - 15, W - 170, 45, WHITE);
                }
                return Line(q, n, D - 180, W - wide, D - 180, W, NORM);
            }
            if (left) { n = Rect(q, n, -D + 200, -W + 180, D - 8, -W + wide - 6, 60, SOFT); n = Rect(q, n, -D + 170, -W + 195, -D + 340, -W + wide - 15, 45, WHITE); n = Line(q, n, front - 15, -W, front - 15, -W + 175, NORM); }
            if (right) { n = Rect(q, n, -D + 200, W - wide + 6, D - 8, W - 180, 60, SOFT); n = Rect(q, n, -D + 170, W - wide + 15, -D + 340, W - 195, 45, WHITE); n = Line(q, n, front - 15, W - 175, front - 15, W, NORM); }
            return n;
        }

        static int Table(int[] q, int type, int style, int W, int D)
        {
            int n = 0, w = W * 2, d = D * 2;
            if (type == HBSchema.FU_COFFEE_TABLE)
            {
                if (style == 1) { n = Oval(q, n, 0, 0, D, W, WOOD); return Oval(q, n, 0, 0, D - 60, W - 60, THIN); }
                if (style == 2) { int r = W * 62 / 100 < D ? W * 62 / 100 : D, s = r * 72 / 100; n = Oval(q, n, D - s, W - s, s, s, WOOD); return Oval(q, n, 0, -W + r, r, r, BODY); }
                n = Rect(q, n, -D, -W, D, W, 20, style == 3 ? PEN_NORMAL + 8 * FILL_GLASS : WOOD);
                if (style == 3) { n = Line(q, n, -D / 3, -W / 3, D / 3, -W / 8, THIN); return Line(q, n, -D / 3, -W / 8, D / 3, W / 10, THIN); }
                return Rect(q, n, -D + 40, -W + 40, D - 40, W - 40, 0, THIN);
            }
            if (type == HBSchema.FU_DESK)
            {
                int chairX = style == 1 ? -D - 130 : -D - 240, chairY = 0;
                if (style == 2)
                {
                    int arm = w * 36 / 100 < 650 ? w * 36 / 100 : 650, x0 = D - (d * 45 / 100 < 700 ? d * 45 / 100 : 700);
                    chairX = x0 - 220; chairY = -W * 30 / 100;
                    n = Point(q, n, D, -W, false, WOOD); n = Point(q, n, D, W, false, WOOD); n = Point(q, n, -D, W, false, WOOD); n = Point(q, n, -D, W - arm, false, WOOD); n = Point(q, n, x0, W - arm, false, WOOD); n = Point(q, n, x0, -W, true, WOOD);
                    n = Rect(q, n, D - 190, chairY - 300, D - 155, chairY + 300, 0, DARK);
                }
                else
                {
                    n = Rect(q, n, -D, -W, D, W, 0, WOOD);
                    if (style == 1) n = Rect(q, n, -120, -170, 115, 170, 10, WHITE); // laptop
                    else n = Rect(q, n, D / 3 - 15, -300, D / 3 + 15, 300, 0, DARK);
                }
                if (style == 3) { n = Rect(q, n, D / 3 - 330, -210, D / 3 - 200, 210, 10, WHITE); return Rect(q, n, -D - 480, -330, -D - 30, 330, 60, DASH); } // mat, no chair
                n = Rect(q, n, chairX - 210, chairY - 220, chairX + 230, chairY + 220, 90, SOFT);
                return Rect(q, n, chairX - 230, chairY - 210, chairX - 170, chairY + 210, 30, BODY);
            }
            if (style == 1 || style == 2)
            {
                if (d < 900) { n = Chair(q, n, -D - 60, 0, 1, 0); n = Chair(q, n, D + 60, 0, -1, 0); }
                else
                {
                    int sides = style == 2 ? (w - 300) / 560 : w > 1350 ? 2 : 1;
                    for (int i = 0; i < sides; i++)
                    {
                        int y = -W * 62 / 100 + W * 124 / 100 * (i * 2 + 1) / (sides * 2);
                        double u = (double)y / W;
                        int x = HBGrid.Round(D * System.Math.Sqrt(1 - u * u)) + 60;
                        n = Chair(q, n, -x, y, 1, 0); n = Chair(q, n, x, y, -1, 0);
                    }
                    n = Chair(q, n, 0, -W - 60, 0, 1); n = Chair(q, n, 0, W + 60, 0, -1);
                }
                n = Oval(q, n, 0, 0, D, W, WOOD);
                return Oval(q, n, 0, 0, 70, 70, THIN);
            }
            if (style == 3)
            {
                n = Rect(q, n, -D - 220, -W + 120, -D + 80, W - 120, 0, WOOD); n = Rect(q, n, D - 80, -W + 120, D + 220, W - 120, 0, WOOD);
                n = Rect(q, n, -D, -W, D, W, 0, WOOD);
                for (int i = 1; i < 4; i++) n = Line(q, n, -D + d * i / 4, -W, -D + d * i / 4, W, THIN);
                return n;
            }
            if (d >= 700)
            {
                int chairs = (w - 100) / (style == 4 ? 600 : 560);
                if (chairs > 5) chairs = 5;
                for (int i = 0; i < chairs; i++) { int y = -W + w * (i * 2 + 1) / (chairs * 2); n = Chair(q, n, -D - 60, y, 1, 0); n = Chair(q, n, D + 60, y, -1, 0); }
            }
            n = Rect(q, n, -D, -W, D, W, 15, style == 4 ? PEN_NORMAL + 8 * FILL_GLASS : WOOD);
            if (style == 4) { n = Line(q, n, -D / 3, -W / 4, D / 3, -W / 12, THIN); return Line(q, n, -D / 3, -W / 12, D / 3, W / 12, THIN); }
            return Oval(q, n, 0, 0, 130, 130, THIN);
        }

        // ---------------------------------------------------------------- bathroom

        // A tap: a dot with its spout.
        static int Tap(int[] q, int n, int x, int y, int reach)
        {
            n = Line(q, n, x, y, x + reach, y, NORM);
            return Oval(q, n, x, y, 24, 24, DARK);
        }

        // A bowl with its drain and a tap at the back.
        static int Bowl(int[] q, int n, int x0, int x1, int y, int half, bool round, int tap)
        {
            n = round ? Oval(q, n, (x0 + x1) / 2, y, (x1 - x0) / 2, half, WATER) : Rect(q, n, x0, y - half, x1, y + half, 60, WATER);
            n = Oval(q, n, (x0 + x1) / 2, y, 20, 20, DARK);
            return Tap(q, n, tap, y, (x0 + x1) / 2 - tap - 50);
        }

        static int Wet(int[] q, int type, int style, int W, int D)
        {
            int n = 0, w = W * 2;
            if (type == HBSchema.FU_SINK)
            {
                int x0 = -D + 130, x1 = D - 70, half = w - 160 < 560 ? (w - 160) / 2 : 280;
                if (style == 5) { n = Rect(q, n, -D, -W, -D + 200, W, 40, BODY); n = Oval(q, n, 30, 0, D - 30, W - 20, BODY); return Bowl(q, n, -D + 125, D - 45, 0, W - 80, true, -D + 65); }
                n = Rect(q, n, -D, -W, D, W, style == 6 ? 40 : 0, BODY);
                if (style == 6) return Bowl(q, n, -D + 80, D - 35, 0, W - 35, false, -D + 40);
                if (style == 3) return Bowl(q, n, -120, 180, 0, 200, true, -D + 70);
                if (style == 4) { n = Bowl(q, n, -120, 180, -W / 2, 200, true, -D + 70); return Bowl(q, n, -120, 180, W / 2, 200, true, -D + 70); }
                if (style == 1)
                {
                    half = (w - 170) / 2 < 370 ? (w - 170) / 2 : 370;
                    n = Rect(q, n, x0, -half, x1, -14, 50, WATER); n = Rect(q, n, x0, 14, x1, half, 50, WATER);
                    n = Oval(q, n, (x0 + x1) / 2, -half / 2, 20, 20, DARK); n = Oval(q, n, (x0 + x1) / 2, half / 2, 20, 20, DARK);
                    return Tap(q, n, -D + 60, 0, 230);
                }
                if (style == 2) { half = (w - 90) / 2; n = Rect(q, n, x0 - 20, -half - 14, D + 14, half + 14, 20, BODY); return Bowl(q, n, x0, D - 40, 0, half, false, -D + 60); }
                if (w <= 700) return Bowl(q, n, x0, x1, 0, half, true, -D + 60);
                return Bowl(q, n, x0, x1, 0, half, false, -D + 60);
            }
            if (type == HBSchema.FU_TOILET)
            {
                int bowl = W * 80 / 100, back = -D + 170;
                if (style == 3) { n = Rect(q, n, -D, -W + 10, -D + 260, W - 10, 50, BODY); n = Oval(q, n, 20, 0, D - 20, W, BODY); return Bowl(q, n, -D + 150, D - 45, 0, W - 45, true, -D + 70); }
                if (style == 2) { n = Rect(q, n, -D, -W, -D + 40, W, 0, BODY); back = -D + 25; bowl = W * 95 / 100; }
                else if (style == 1) { n = Rect(q, n, -D, -W, -D + 215, W, 70, BODY); n = Rect(q, n, -D + 120, -W * 85 / 100, 0, W * 85 / 100, 70, BODY); }
                else { n = Rect(q, n, -D + 60, -bowl * 50 / 100, -40, bowl * 50 / 100, 0, BODY); }
                n = Oval(q, n, (back + D) / 2, 0, (D - back) / 2, bowl, BODY);
                n = Oval(q, n, (back + D) / 2 - 5, 0, (D - back) / 2 - 75, bowl * 58 / 100, WATER);
                if (style != 0) return style == 1 ? Oval(q, n, -D + 108, 0, 28, 28, WHITE) : n;
                n = Rect(q, n, -D, -W, -D + 200, W, 30, BODY); // tank
                return Oval(q, n, -D + 95, 0, 28, 28, WHITE);
            }
            if (type == HBSchema.FU_SHOWER)
            {
                if (style == 2)
                {
                    int cut = w < D * 2 ? w / 2 : D;
                    n = Point(q, n, -D, -W, false, WATER + 1); n = Point(q, n, D, -W, false, WATER + 1); n = Point(q, n, D, W - cut, false, WATER + 1); n = Point(q, n, D - cut, W, false, WATER + 1); n = Point(q, n, -D, W, true, WATER + 1);
                    n = Bar(q, n, D - cut + 30, W - 30, D - 30, W - cut + 30, 12, PANE);
                    return Head(q, n, -45, -45, -D, -W / 3);
                }
                n = Rect(q, n, -D, -W, D, W, 0, PEN_NORMAL + 8 * FILL_WATER);
                if (style == 4) { n = Rect(q, n, -D, -W, D - 60, -W + 390 < 0 ? -W + 390 : 0, 0, BODY); n = Rect(q, n, D - 24, -W, D - 6, W, 0, PANE); n = Rect(q, n, -D, W - 20, D, W, 0, PANE); return Head(q, n, 0, W * 35 / 100, -D, W * 35 / 100); }
                if (style == 1) { n = Rect(q, n, -D + 60, -W + 60, -D + 120, W - 60, 0, WHITE); n = Rect(q, n, D - 25, -W, D, W * 20 / 100, 0, PEN_NORMAL + 8 * FILL_GLASS); return Head(q, n, 0, -W / 2, -D, -W / 2); }
                if (style == 3)
                {
                    int folds = 7;
                    for (int i = 0; i < folds; i++) n = Arc(q, n, D - 30, -W + w * (i * 2 + 1) * 5 / 100, w * 5 / 100, i % 2 == 0 ? 270 : 90, i % 2 == 0 ? 450 : 270, NORM); // curtain
                    n = Line(q, n, D - 30, -W, D - 30, W, DASH);
                    n = Rect(q, n, -D + 70, -W + 70, D - 100, W - 70, 60, THIN);
                    return Head(q, n, 0, 0, -D, 0);
                }
                // the usual cross to the corners, glass on three sides
                n = Line(q, n, -D, -W, D, W, THIN); n = Line(q, n, -D, W, D, -W, THIN);
                n = Rect(q, n, D - 24, -W, D, W, 0, PANE); n = Rect(q, n, -D, -W, D, -W + 24, 0, PANE); n = Rect(q, n, -D, W - 24, D, W, 0, PANE);
                return Head(q, n, 0, 0, -D, 0);
            }
            if (style == 3)
            {
                int r = W < D ? W : D;
                n = Point(q, n, -D, -W, false, BODY); n = Point(q, n, D, -W, false, BODY);
                for (int i = 0; i <= 6; i++) n = Point(q, n, D - r + HBGrid.Round(HBStore.Cos(i * 15) * r), W - r + HBGrid.Round(HBStore.Sin(i * 15) * r), false, BODY);
                n = Point(q, n, -D, W, true, BODY);
                n = Oval(q, n, 50, 50, D - 160, W - 160, WATER);
                for (int i = 0; i < 6; i++) n = Oval(q, n, HBGrid.Round(50 + HBStore.Cos(i * 60 + 15) * (D - 190)), HBGrid.Round(50 + HBStore.Sin(i * 60 + 15) * (W - 190)), 18, 18, DARK);
                n = Line(q, n, -D + 100, -W + 100, -D + 230, -W + 230, NORM);
                return Oval(q, n, -D + 100, -W + 100, 26, 26, DARK);
            }
            if (style == 1 || style == 2)
            {
                n = Oval(q, n, 0, 0, D, W, BODY);
                n = Oval(q, n, 0, 0, D - 65, W - 65, WATER);
                n = Oval(q, n, style == 2 ? -D * 45 / 100 : 0, 0, 20, 20, DARK);
                if (style == 2) { n = Pair(q, n, -D * 62 / 100 - 45, W * 80 / 100, -D * 62 / 100 + 45, W + 10, 30, DARK); n = Pair(q, n, D * 62 / 100 - 45, W * 80 / 100, D * 62 / 100 + 45, W + 10, 30, DARK); return Tap(q, n, -D + 30, 0, 200); }
                n = Line(q, n, 40, -W + 25, 40, -W + 235, NORM);
                return Oval(q, n, 40, -W + 25, 28, 28, DARK);
            }
            n = Rect(q, n, -D, -W, D, W, 0, BODY);
            n = Rect(q, n, -D + 120, -W + 70, D - 80, W - 70, 140, WATER);
            n = Oval(q, n, -D + 230, 0, 24, 24, DARK);
            if (style == 4) { n = Rect(q, n, -D + 20, W - 34, D * 5 / 100, W - 14, 0, PEN_NORMAL + 8 * FILL_GLASS); return Head(q, n, -D + 420, 0, -D, 0); }
            return Tap(q, n, -D + 60, 0, 120);
        }

        // Shower head at (x, y) on a pipe from the wall, drain under it.
        static int Head(int[] q, int n, int x, int y, int wx, int wy)
        {
            n = Line(q, n, wx, wy, x, y, NORM);
            n = Oval(q, n, x, y, 75, 75, WHITE);
            return Oval(q, n, x, y, 22, 22, DARK);
        }

        // ---------------------------------------------------------------- kitchen

        static int Hob(int[] q, int n, int style, int x, int y, int r)
        {
            n = Oval(q, n, x, y, r, r, WHITE);
            if (style == 1 || style == 4) { n = Line(q, n, x - r - 15, y, x + r + 15, y, THIN); n = Line(q, n, x, y - r - 15, x, y + r + 15, THIN); return Oval(q, n, x, y, r * 4 / 10, r * 4 / 10, DARK); }
            if (style == 2) return Oval(q, n, x, y, r * 85 / 100, r * 85 / 100, THIN);
            n = Oval(q, n, x, y, r * 7 / 10, r * 7 / 10, THIN);
            return Oval(q, n, x, y, r * 4 / 10, r * 4 / 10, THIN);
        }

        static int Kitchen(int[] q, int type, int style, int W, int D)
        {
            int n = 0, w = W * 2, count;
            switch (type)
            {
                case HBSchema.FU_STOVE:
                    n = Rect(q, n, -D, -W, D, W, 0, BODY);
                    if (style == 4)
                    {
                        count = w > 1100 ? 4 : 3;
                        for (int i = 0; i < count * 2; i++) n = Hob(q, n, 1, i % 2 == 0 ? -D / 2 + 30 : D / 2 - 30, -W + w * (i / 2 * 2 + 1) / (count * 2), 95);
                        return Line(q, n, D - 40, -W, D - 40, W, NORM);
                    }
                    if (style == 2) n = Rect(q, n, -D + 15, -W + 15, D - 60, W - 15, 25, THIN); else n = Line(q, n, -D + 50, -W, -D + 50, W, NORM);
                    for (int i = 0; i < 4; i++) n = Hob(q, n, style, i < 2 ? -D / 2 + 50 : D / 2 - 40, i % 2 == 0 ? -W / 2 : W / 2, i == 0 || i == 3 ? 95 : 120);
                    n = Line(q, n, D - 30, -W, D - 30, W, THIN);
                    return style == 3 ? Line(q, n, D - 55, -W, D - 55, W, THIN) : n;
                case HBSchema.FU_FRIDGE:
                    n = Rect(q, n, -D, -W, D, W, 0, BODY);
                    n = Line(q, n, D - 64, -W, D - 64, W, NORM);
                    if (style == 0) n = Line(q, n, D - 64, 0, D, 0, NORM);
                    if (style == 1) n = Line(q, n, D - 64, -w * 8 / 100, D, -w * 8 / 100, NORM);
                    if (style == 0) n = Rect(q, n, D, -40, D + 40, 40, 0, WHITE); else n = Rect(q, n, D, style == 1 ? -w * 8 / 100 - 40 : -W + 40, D + 40, style == 1 ? -w * 8 / 100 + 40 : -W + 100, 0, WHITE);
                    if (style == 4) return Text(q, n, -30, 0, 130, T_WC);
                    if (style == 2) n = Line(q, n, D - 90, -W, D - 90, W, THIN);
                    if (style == 3) n = Rect(q, n, -D + 50, -W + 50, D - 110, W - 50, 0, DASH);
                    return Text(q, n, -30, 0, 170, T_REF);
                case HBSchema.FU_DISHWASHER:
                    n = Rect(q, n, -D, -W, D, W, 0, BODY);
                    n = Line(q, n, D - 30, -W, D - 30, W, style == 1 ? DASH : NORM);
                    if (style == 2) n = Rect(q, n, D, -W + 60, D + 20, W - 60, 0, WHITE);
                    return Text(q, n, -10, 0, 170, T_DW);
                case HBSchema.FU_MICROWAVE:
                    n = Rect(q, n, -D, -W, D, W, 0, style == 1 ? DASH : BODY);
                    n = Line(q, n, D - 25, -W, D - 25, W, THIN);
                    n = Line(q, n, D - 25, W * 45 / 100, D, W * 45 / 100, THIN);
                    return Text(q, n, -10, 0, 120, T_MW);
                case HBSchema.FU_RANGE_HOOD:
                    n = Rect(q, n, -D, -W, D, W, 0, DASH);
                    if (style == 1) { n = Rect(q, n, -D + 60, -W + 60, D - 80, -20, 0, DASH); return Rect(q, n, -D + 60, 20, D - 80, W - 60, 0, DASH); }
                    if (style == 2) { n = Line(q, n, -D, -W * 55 / 100, D - D * 60 / 100, -W * 55 / 100, DASH); n = Line(q, n, -D, W * 55 / 100, D - D * 60 / 100, W * 55 / 100, DASH); return Line(q, n, D - D * 60 / 100, -W * 55 / 100, D - D * 60 / 100, W * 55 / 100, DASH); }
                    n = Rect(q, n, -D, -160, -D + 300, 160, 0, DASH);
                    n = Line(q, n, D, -W, -D + 300, -160, DASH); return Line(q, n, D, W, -D + 300, 160, DASH);
                case HBSchema.FU_UPPER_CABINET:
                    n = Rect(q, n, -D, -W, D, W, 0, DASH);
                    if (style == 2) { n = Line(q, n, -D, -W + 140, D, -W + 140, DASH); return Line(q, n, -D, W - 140, D, W - 140, DASH); }
                    count = HBGrid.Round(w / 480.0);
                    for (int i = 1; i < count; i++) n = Line(q, n, -D, -W + w * i / count, D, -W + w * i / count, DASH);
                    return style == 1 ? Line(q, n, D - 25, -W, D - 25, W, DASH) : n;
                case HBSchema.FU_ISLAND:
                    n = Rect(q, n, -D, -W, D, W, 0, BODY);
                    n = Line(q, n, -D + (D > 425 ? 280 : 60), -W + 30, -D + (D > 425 ? 280 : 60), W - 30, DASH); // the overhang
                    if (style == 1) return Bowl(q, n, D - 480, D - 110, 0, 330, false, D - 550);
                    if (style == 2)
                    {
                        n = Rect(q, n, D - 590, -380, D - 80, 380, 25, WHITE);
                        for (int i = 0; i < 4; i++) n = Hob(q, n, 2, i < 2 ? D - 450 : D - 210, i % 2 == 0 ? -200 : 200, i == 0 || i == 3 ? 85 : 110);
                        return n;
                    }
                    return Line(q, n, D - 45, -W + 30, D - 45, W - 30, DASH);
                default: // counter: doors as marks on the front, so a run reads as cupboards
                    n = Rect(q, n, -D, -W, D, W, 0, BODY);
                    n = Line(q, n, D - 40, -W, D - 40, W, style == 3 ? DASH : THIN);
                    count = HBGrid.Round(w / (style == 3 ? 900.0 : 480.0));
                    for (int i = 1; i < count; i++) n = Line(q, n, D - 40, -W + w * i / count, D, -W + w * i / count, THIN);
                    if (count < 1) count = 1;
                    if (style == 1) for (int i = 0; i < count; i++) n = Line(q, n, D + 12, -W + w * (i * 2 + 1) / (count * 2) - 100, D + 12, -W + w * (i * 2 + 1) / (count * 2) + 100, NORM);
                    if (style == 0) for (int i = 0; i < count; i++) n = Oval(q, n, D + 12, -W + w * (i * 2 + 1) / (count * 2), 12, 12, DARK);
                    return n;
            }
        }

        // ---------------------------------------------------------------- machines

        static int Machine(int[] q, int type, int style, int W, int D)
        {
            int n = 0;
            switch (type)
            {
                case HBSchema.FU_WATER_HEATER:
                    if (style == 2) { n = Rect(q, n, -D, -W, D, W, 30, BODY); return Text(q, n, 0, 0, 130, T_WH); }
                    n = Oval(q, n, 0, 0, D, W, BODY);
                    if (style == 3) n = Oval(q, n, 0, 0, D - 45, W - 45, THIN);
                    n = Oval(q, n, 0, -W * 72 / 100, 28, 28, THIN); n = Oval(q, n, 0, W * 72 / 100, 28, 28, THIN); // hot and cold
                    if (style == 0) n = Oval(q, n, -D * 60 / 100, 0, 51, 51, WHITE); // flue
                    if (style == 1) { n = Line(q, n, D * 94 / 100, -72, D, -72, THIN); n = Rect(q, n, D - 25, -70, D + 8, 70, 0, WHITE); }
                    return Text(q, n, 40, 0, W * 60 / 100, T_WH);
                case HBSchema.FU_WASHER: case HBSchema.FU_DRYER:
                    n = Rect(q, n, -D, -W, D, W, 30, BODY);
                    n = Oval(q, n, 20, 0, D * 68 / 100, W * 68 / 100, WHITE);
                    n = Line(q, n, style == 1 ? -D + 110 : D - 40, -W, style == 1 ? -D + 110 : D - 40, W, THIN);
                    if (type == HBSchema.FU_DRYER && style != 2) n = Oval(q, n, -D + 75, W * 72 / 100, 50, 50, DASH); // duct
                    return Text(q, n, 20, 0, 210, type == HBSchema.FU_DRYER ? T_D : style == 2 ? T_WD : T_W);
                case HBSchema.FU_FURNACE:
                    n = Rect(q, n, -D, -W, D, W, 0, BODY);
                    n = Rect(q, n, -D + 25, -W + 25, D - 60, W - 25, 0, THIN); // duct
                    n = Line(q, n, D - 16, -W, D - 16, W, THIN);
                    if (style != 1) n = Oval(q, n, -D + 120, W * 50 / 100, 45, 45, WHITE);
                    return Text(q, n, 0, 0, 190, style == 0 ? T_F : style == 1 ? T_AH : T_B);
                case HBSchema.FU_HEAT_PUMP:
                    n = Rect(q, n, -D, -W, D, W, style == 2 ? 40 : 10, style == 2 ? DASH + 8 * FILL_BODY : BODY);
                    if (style == 1)
                    {
                        int r = (W < D ? W : D) * 80 / 100;
                        n = Oval(q, n, 0, 0, r, r, WHITE); n = Oval(q, n, 0, 0, r * 65 / 100, r * 65 / 100, THIN);
                        for (int i = 0; i < 4; i++) { int x = HBGrid.Round(HBStore.Cos(i * 45) * r), y = HBGrid.Round(HBStore.Sin(i * 45) * r); n = Line(q, n, -x, -y, x, y, THIN); }
                        n = Oval(q, n, 0, 0, 130, 130, WHITE);
                        return Text(q, n, 0, 0, 140, T_HP);
                    }
                    if (style == 0) { n = Line(q, n, D - 25, -W, D - 25, W, THIN); n = Arc(q, n, D - 25, -W * 20 / 100, D * 2 - 80 < W * 70 / 100 ? D * 2 - 80 : W * 70 / 100, 90, 270, THIN); }
                    else n = Line(q, n, D - 45, -W + 40, D - 45, W - 40, THIN);
                    return Text(q, n, -20, style == 0 ? W * 74 / 100 : 0, 130, T_HP);
                case HBSchema.FU_RADIATOR:
                    n = Rect(q, n, -D, -W, D, W, 0, BODY);
                    if (style == 2) return Line(q, n, 0, -W, 0, W, THIN);
                    if (style == 3) { n = Oval(q, n, 0, -W + 15, 16, 16, DARK); n = Oval(q, n, 0, W - 15, 16, 16, DARK); return Line(q, n, 0, -W, 0, W, NORM); }
                    int ribs = HBGrid.Round(W * 2 / (style == 1 ? 150.0 : 75.0));
                    if (ribs > 40) ribs = 40;
                    for (int i = 1; i < ribs; i++) n = Line(q, n, style == 1 ? D - 30 : -D, -W + W * 2 * i / ribs, D, -W + W * 2 * i / ribs, THIN);
                    return style == 1 ? Line(q, n, D - 30, -W, D - 30, W, NORM) : n;
                case HBSchema.FU_FIREPLACE:
                    if (style == 2)
                    {
                        n = Rect(q, n, -D, -W, D, W, 0, WHITE);
                        n = Rect(q, n, -D * 72 / 100, -W * 80 / 100, D * 78 / 100, W * 80 / 100, 20, BODY);
                        n = Oval(q, n, -D * 25 / 100, 0, 75, 75, DARK);
                        return Line(q, n, D * 60 / 100, -W * 60 / 100, D * 60 / 100, W * 60 / 100, NORM);
                    }
                    if (style == 1) { n = Rect(q, n, -D, -W, D - 20, W, 0, BODY); n = Rect(q, n, D - 100, -W + 130, D - 20, W - 130, 0, PANE); for (int i = 0; i < 5; i++) { int y = -W + 160 + (W * 2 - 320) * (i * 2 + 1) / 10; n = Line(q, n, D - 85, y - 40, D - 40, y, THIN); n = Line(q, n, D - 40, y, D - 85, y + 40, THIN); } return n; }
                    n = Rect(q, n, -D, -W, D, W, 0, WHITE); // hearth
                    n = Rect(q, n, -D, -W + 40, D - 120, W - 40, 0, BODY);
                    // the fire opening narrows to the back
                    int wide = W * 52 / 100;
                    n = Point(q, n, D - 120, -wide, false, THIN + 8 * FILL_DARK); n = Point(q, n, D - 120, wide, false, THIN + 8 * FILL_DARK); n = Point(q, n, -D + 60, wide * 65 / 100, false, THIN + 8 * FILL_DARK); return Point(q, n, -D + 60, -wide * 65 / 100, true, THIN + 8 * FILL_DARK);
                default: // ceiling fan
                    int blades = style == 0 ? 5 : 3;
                    for (int i = 0; i < blades; i++) { int a = style == 0 ? i * 72 : i * 120; n = Bar(q, n, 90 * HBStore.Cos(a), 90 * HBStore.Sin(a), (D - 12) * HBStore.Cos(a), (W - 12) * HBStore.Sin(a), style == 0 ? 65 : 50, DASH); }
                    return Oval(q, n, 0, 0, 130, 130, DASH);
            }
        }

        // ---------------------------------------------------------------- storage and decoration

        static int Storage(int[] q, int type, int style, int W, int D)
        {
            int n = 0, w = W * 2, count, r;
            switch (type)
            {
                case HBSchema.FU_WARDROBE:
                    n = Rect(q, n, -D, -W, D, W, 0, style == 2 ? DASH : BODY);
                    // clothes on a rail, so it cannot be taken for a cupboard
                    n = Line(q, n, 0, -W + 30, 0, W - 30, NORM);
                    count = w / 95;
                    for (int i = 1; i < count && i < 45; i++) { int y = -W + w * i / count, lean = (i * 37) % 30 - 15; n = Line(q, n, -D + 75, y - lean, D - 90, y + lean, THIN); }
                    if (style == 0 || style == 3) { count = style == 3 ? 2 : HBGrid.Round(w / 500.0) < 2 ? 2 : HBGrid.Round(w / 500.0); for (int i = 1; i < count; i++) n = Line(q, n, D - 25, -W + w * i / count, D, -W + w * i / count, NORM); n = Line(q, n, D - 25, -W, D - 25, W, THIN); if (style == 3) n = Rect(q, n, -D, -W, D, W, 0, HEAVY); }
                    if (style == 1) { n = Rect(q, n, D - 30, -W, D - 5, W * 5 / 100, 0, PANE); n = Rect(q, n, D - 55, -W * 5 / 100, D - 30, W, 0, PANE); }
                    return n;
                case HBSchema.FU_DRESSER:
                    n = Rect(q, n, -D, -W, D, W, 0, WOOD);
                    n = Line(q, n, D - 25, -W, D - 25, W, THIN);
                    count = w > 1100 ? 2 : 1;
                    if (count == 2) n = Line(q, n, D - 25, 0, D, 0, THIN);
                    for (int i = 0; i < count; i++) { int y = -W + w * (i * 2 + 1) / (count * 2); n = Oval(q, n, D + 10, y - w / count / 4, 12, 12, DARK); n = Oval(q, n, D + 10, y + w / count / 4, 12, 12, DARK); }
                    if (style == 1) return Rect(q, n, -D + 40, -W + 40, D - 65, W - 40, 0, THIN); // tall
                    if (style == 2) return Rect(q, n, -D + 10, -W * 70 / 100, -D + 50, W * 70 / 100, 0, PANE);
                    if (style == 3) { n = Rect(q, n, -D + 30, -W + 30, D - 40, W * 45 / 100, 60, SOFT); return Rect(q, n, -D + 60, W * 52 / 100, D - 90, W - 50, 20, WHITE); }
                    return Oval(q, n, 0, -W + 200, 110, 110, WHITE); // lamp
                case HBSchema.FU_NIGHTSTAND:
                    if (style == 2) n = Oval(q, n, 0, 0, D, W, WOOD); else { n = Rect(q, n, -D, -W, D, W, 0, WOOD); if (style == 0) n = Line(q, n, D - 25, -W, D - 25, W, THIN); }
                    n = Oval(q, n, -20, 0, 120, 120, WHITE);
                    return Oval(q, n, -20, 0, 30, 30, THIN);
                case HBSchema.FU_BOOKSHELF:
                    n = Rect(q, n, -D, -W, D, W, 0, WOOD);
                    if (style == 1) { n = Line(q, n, -D / 3, -W, -D / 3, W, THIN); n = Line(q, n, D / 3, -W, D / 3, W, THIN); n = Rect(q, n, -D, -W, D, -W + 40, 0, WOOD); return Rect(q, n, -D, W - 40, D, W, 0, WOOD); }
                    if (style == 2) { count = HBGrid.Round(w / 370.0); for (int i = 1; i < count; i++) n = Line(q, n, -D, -W + w * i / count, D, -W + w * i / count, NORM); return n; }
                    // spines of books along the back
                    count = w / 60;
                    for (int i = 1; i < count && i < 80; i++) n = Line(q, n, -D + 20, -W + w * i / count, D - 60 - (i * 29) % 45, -W + w * i / count, THIN);
                    n = Line(q, n, D - 40, -W, D - 40, W, THIN);
                    return style == 3 ? Rect(q, n, D - 14, -W, D, W, 0, PANE) : n;
                case HBSchema.FU_CONSOLE:
                    n = Rect(q, n, -D, -W, D, W, 0, style == 1 ? PEN_NORMAL + 8 * FILL_GLASS : WOOD);
                    n = Oval(q, n, 0, -W / 2, 80, 80, WHITE);
                    n = Oval(q, n, 0, W / 2, 55, 55, GREEN);
                    return style == 0 ? Line(q, n, D - 20, -W + 40, D - 20, W - 40, THIN) : n;
                case HBSchema.FU_COAT_RACK:
                    if (style == 1)
                    {
                        n = Oval(q, n, 0, 0, D, W, THIN);
                        for (int i = 0; i < 4; i++) n = Line(q, n, 0, 0, HBGrid.Round(HBStore.Cos(i * 90 + 45) * D * 90 / 100), HBGrid.Round(HBStore.Sin(i * 90 + 45) * W * 90 / 100), NORM);
                        return Oval(q, n, 0, 0, 40, 40, DARK);
                    }
                    n = Rect(q, n, -D, -W, style == 2 ? -D + 25 : D, W, 0, WOOD);
                    count = w / 150 < 2 ? 2 : w / 150;
                    r = style == 2 ? -D + 25 : -D + 40;
                    if (style == 0) n = Line(q, n, r, -W, r, W, THIN);
                    for (int i = 0; i < count; i++) { int y = -W + w * (i * 2 + 1) / (count * 2); n = Line(q, n, r, y, r + 60, y, NORM); n = Oval(q, n, r + 60, y, 14, 14, DARK); }
                    return n;
                case HBSchema.FU_TV:
                    if (style == 0) { n = Rect(q, n, -D, -W, D, W, 0, WOOD); r = W * 88 / 100; n = Rect(q, n, -30, -r, 20, r, 0, PEN_NORMAL + 8 * FILL_DARK); }
                    else n = Rect(q, n, -D, -W, D, W, 0, PEN_NORMAL + 8 * FILL_DARK);
                    // where one can watch from
                    n = Line(q, n, 45 > D ? D + 10 : 45, -W * 50 / 100, (45 > D ? D : 45) + 110, -W * 62 / 100, THIN); return Line(q, n, 45 > D ? D + 10 : 45, W * 50 / 100, (45 > D ? D : 45) + 110, W * 62 / 100, THIN);
                case HBSchema.FU_LAMP:
                    if (style == 1) { n = Oval(q, n, -D + W * 70 / 100, 0, W * 70 / 100, W * 70 / 100, BODY); n = Line(q, n, -D + W * 70 / 100, 0, D - 170, 0, NORM); n = Oval(q, n, D - 170, 0, 170, 170, WHITE); n = Line(q, n, D - 290, -120, D - 50, 120, THIN); return Line(q, n, D - 290, 120, D - 50, -120, THIN); }
                    if (style == 2) for (int i = 0; i < 3; i++) n = Line(q, n, 0, 0, HBGrid.Round(HBStore.Cos(i * 120) * D * 95 / 100), HBGrid.Round(HBStore.Sin(i * 120) * W * 95 / 100), NORM);
                    r = style == 2 ? D * 70 / 100 : D;
                    n = Oval(q, n, 0, 0, r, style == 2 ? W * 70 / 100 : W, BODY);
                    if (style == 3) n = Oval(q, n, 0, 0, D * 60 / 100, W * 60 / 100, PANE);
                    n = Line(q, n, -r * 70 / 100, -r * 70 / 100, r * 70 / 100, r * 70 / 100, THIN);
                    return Line(q, n, -r * 70 / 100, r * 70 / 100, r * 70 / 100, -r * 70 / 100, THIN);
                case HBSchema.FU_PLANT:
                    if (style == 1)
                    {
                        r = W * 62 / 100;
                        n = Rect(q, n, -r, -r, r, r, 0, BODY);
                        for (int i = 0; i < 8; i++) n = Bar(q, n, 0, 0, HBStore.Cos(i * 45 + 15) * D * 90 / 100, HBStore.Sin(i * 45 + 15) * W * 90 / 100, 16, GREEN);
                        return n;
                    }
                    if (style == 3) { n = Oval(q, n, 0, 0, D * 75 / 100, W * 75 / 100, BODY); n = Rect(q, n, -W * 18 / 100, -W, W * 18 / 100, W, W * 18 / 100, GREEN); return Oval(q, n, 0, 0, W * 32 / 100, W * 32 / 100, GREEN); }
                    count = style == 2 ? 8 : 6;
                    if (style == 2) { for (int i = 0; i < count; i++) { double c = HBStore.Cos(i * 45), s = HBStore.Sin(i * 45); n = Bar(q, n, 0, 0, c * (D - 15), s * (W - 15), 26, GREEN); } return Oval(q, n, 0, 0, 45, 45, WOOD); }
                    for (int i = 0; i < count; i++) n = Oval(q, n, HBGrid.Round(HBStore.Cos(i * 60) * D * 52 / 100), HBGrid.Round(HBStore.Sin(i * 60) * W * 52 / 100), D * 46 / 100, W * 46 / 100, GREEN);
                    n = Oval(q, n, 0, 0, D * 50 / 100, W * 50 / 100, GREEN);
                    return Oval(q, n, 0, 0, 25, 25, DARK);
                case HBSchema.FU_RUG:
                    if (style == 1) { n = Oval(q, n, 0, 0, D, W, SOFT); n = Oval(q, n, 0, 0, D * 80 / 100, W * 80 / 100, THIN); return Oval(q, n, 0, 0, D * 45 / 100, W * 45 / 100, THIN); }
                    n = Rect(q, n, -D, -W, D, W, 0, SOFT);
                    if (style == 2) { count = w / 200; for (int i = 1; i < count && i < 30; i++) n = Line(q, n, -D, -W + w * i / count, D, -W + w * i / count, THIN); }
                    else { n = Rect(q, n, -D + 110, -W + 110, D - 110, W - 110, 0, THIN); n = Oval(q, n, 0, 0, D / 2, W / 2, THIN); }
                    count = D * 2 / 90;
                    for (int i = 0; i <= count && i < 36; i++) { int x = -D + D * 2 * i / count; n = Line(q, n, x, -W, x, -W - 45, THIN); n = Line(q, n, x, W, x, W + 45, THIN); }
                    return n;
                case HBSchema.FU_MIRROR:
                    r = style == 3 ? -D + 60 : D;
                    n = Rect(q, n, -D, -W, r, W, 0, PEN_NORMAL + 8 * FILL_GLASS);
                    if (style == 3) return Line(q, n, D - 45, -W, D - 45, W, NORM);
                    if (style == 2) { count = w / 260; for (int i = 0; i < count; i++) n = Oval(q, n, D + 20, -W * 80 / 100 + W * 160 / 100 * (i * 2 + 1) / (count * 2), 35, 35, WHITE); return n; }
                    // strokes behind the glass, as mirrors are drawn
                    count = w / 90;
                    for (int i = 0; i < count && i < 20; i++) n = Line(q, n, D + 5, -W + w * (i * 2 + 1) / (count * 2) - 15, D + 40, -W + w * (i * 2 + 1) / (count * 2) + 15, THIN);
                    return n;
                default: return Rect(q, n, -D, -W, D, W, 0, BODY);
            }
        }

        // ---------------------------------------------------------------- piano, car, bench, sport

        static int Leisure(int[] q, int type, int style, int W, int D)
        {
            int n = 0, w = W * 2, count;
            switch (type)
            {
                case HBSchema.FU_PIANO:
                    if (style == 1)
                    {
                        int deep = D * 2 - 330;
                        n = Point(q, n, D, -W, false, BODY); n = Point(q, n, D, W, false, BODY); n = Point(q, n, D - 330, W, false, BODY);
                        n = Point(q, n, D - 330 - deep * 35 / 100, W * 96 / 100, false, BODY); n = Point(q, n, D - 330 - deep * 55 / 100, W * 66 / 100, false, BODY); n = Point(q, n, D - 330 - deep * 70 / 100, W * 32 / 100, false, BODY);
                        n = Point(q, n, D - 330 - deep * 85 / 100, W * 8 / 100, false, BODY); n = Point(q, n, D - 330 - deep * 96 / 100, -W * 18 / 100, false, BODY); n = Point(q, n, -D, -W * 45 / 100, false, BODY); n = Point(q, n, -D, -W * 75 / 100, false, BODY);
                        n = Point(q, n, D - 330 - deep * 92 / 100, -W * 95 / 100, false, BODY); n = Point(q, n, D - 330 - deep * 80 / 100, -W, true, BODY);
                        n = Line(q, n, D - 330, -W, D - 330, W, THIN);
                    }
                    else { n = Rect(q, n, -D, -W, D, W, 0, BODY); n = Line(q, n, style == 2 ? D - 155 : D - 335, -W, style == 2 ? D - 155 : D - 335, W, NORM); }
                    int side = style == 1 ? 90 : style == 2 ? 40 : 75;
                    n = Rect(q, n, D - 175, -W + side, D - 30, W - side, 0, WHITE);
                    count = 21;
                    for (int i = 1; i < count; i++) { int y = -W + side + (w - side * 2) * i / count; n = i % 7 == 3 || i % 7 == 0 ? Line(q, n, D - 175, y, D - 30, y, THIN) : Rect(q, n, D - 175, y - 10, D - 90, y + 10, 0, DARK); }
                    return n;
                case HBSchema.FU_CAR:
                    n = Pair(q, n, D * 60 / 100 - 330, W - 90, D * 60 / 100 + 330, W - 5, 30, DARK); n = Pair(q, n, -D * 60 / 100 - 330, W - 90, -D * 60 / 100 + 330, W - 5, 30, DARK);
                    n = Rect(q, n, -D, -W + 30, D, W - 30, style == 2 ? 180 : 320, BODY);
                    int bonnet = D * 2 * (style == 3 ? 23 : 25) / 100, c1 = D - bonnet - 40, c0 = style == 0 ? -D + D * 34 / 100 : style == 2 ? -D * 14 / 100 : -D + D * 6 / 100, slope = style == 0 || style == 3 ? 560 : 420, bk = style == 0 ? 480 : style == 2 ? 60 : 230;
                    // windscreen, back window, roof between them
                    n = Point(q, n, c1, -W + 110, false, PANE); n = Point(q, n, c1, W - 110, false, PANE); n = Point(q, n, c1 - slope, W - 230, false, PANE); n = Point(q, n, c1 - slope, -W + 230, true, PANE);
                    n = Point(q, n, c0, -W + 110, false, PANE); n = Point(q, n, c0, W - 110, false, PANE); n = Point(q, n, c0 + bk, W - 230, false, PANE); n = Point(q, n, c0 + bk, -W + 230, true, PANE);
                    n = Rect(q, n, c0 + bk, -W + 230, c1 - slope, W - 230, 60, WHITE);
                    n = Line(q, n, D - 120, -W + 260, c1 + 40, -W + 200, THIN); n = Line(q, n, D - 120, W - 260, c1 + 40, W - 200, THIN);
                    n = Pair(q, n, D - 160, W - 330, D - 25, W - 90, 50, SOFT); // lamps
                    n = Pair(q, n, c1 - 160, W - 60, c1 - 40, W + 60, 30, BODY); // mirrors
                    if (style == 1) { n = Line(q, n, c0 + bk + 120, -W + 280, c1 - slope - 80, -W + 280, NORM); n = Line(q, n, c0 + bk + 120, W - 280, c1 - slope - 80, W - 280, NORM); }
                    if (style == 2) { n = Rect(q, n, -D + 100, -W + 130, c0 - 60, W - 130, 40, THIN); for (int i = 1; i < 6; i++) n = Line(q, n, -D + 100, -W + 130 + (w - 260) * i / 6, c0 - 60, -W + 130 + (w - 260) * i / 6, THIN); }
                    return n;
                case HBSchema.FU_WORKBENCH:
                    if (style == 1) { n = Rect(q, n, -D, -W, D, W, 20, BODY); n = Rect(q, n, -D + 40, -W + 40, D - 40, W - 40, 0, THIN); n = Rect(q, n, D, -W + 30, D + 12, W - 30, 0, DARK); return Line(q, n, -D + 80, W + 45, D - 80, W + 45, HEAVY); }
                    n = Rect(q, n, -D, -W, D, W, 0, WOOD);
                    n = Line(q, n, -D + 25, -W, -D + 25, W, NORM); // peg board
                    for (int i = 1; i < 4; i++) n = Line(q, n, -D + 25 + (D * 2 - 25) * i / 4, -W, -D + 25 + (D * 2 - 25) * i / 4, W, THIN);
                    n = Rect(q, n, D - 170, W - 420, D + 30, W - 260, 0, BODY); // vice
                    return Line(q, n, D + 30, W - 340, D + 100, W - 340, NORM);
                case HBSchema.FU_TREADMILL:
                    if (style == 0)
                    {
                        n = Rect(q, n, -D, -W + 40, D, W - 40, 60, BODY);
                        n = Rect(q, n, -D + 15, -W + 130, D - 300, W - 130, 0, SOFT);
                        for (int i = 1; i < 7; i++) n = Line(q, n, -D + 15 + (D * 2 - 315) * i / 7, -W + 130, -D + 15 + (D * 2 - 315) * i / 7, W - 130, THIN);
                        n = Rect(q, n, D - 400, -W + 30, D - 280, W - 30, 30, BODY);
                        return Pair(q, n, D - 780, W - 80, D - 330, W - 35, 20, BODY);
                    }
                    if (style == 1)
                    {
                        n = Rect(q, n, -D + 30, -W + 20, -D + 90, W - 20, 25, BODY); n = Rect(q, n, D - 90, -W + 20, D - 30, W - 20, 25, BODY);
                        n = Rect(q, n, -D + 60, -35, D - 60, 35, 0, BODY); n = Rect(q, n, D - 560, -30, D - 100, 30, 10, SOFT);
                        n = Rect(q, n, -D + 190, -95, -D + 460, 95, 80, SOFT);
                        n = Line(q, n, D - 440, -210, D - 440, 210, HEAVY); n = Line(q, n, D - 440, -205, D - 270, -190, HEAVY); return Line(q, n, D - 440, 205, D - 270, 190, HEAVY);
                    }
                    if (style == 2)
                    {
                        n = Rect(q, n, -D + 40, -35, D - 520, 35, 0, BODY);
                        n = Rect(q, n, -D + 32, -W + 60, -D + 88, W - 60, 20, BODY); n = Rect(q, n, D - 148, -W + 30, D - 92, W - 30, 20, BODY);
                        n = Rect(q, n, D - 610, -90, D - 50, 90, 40, BODY);
                        n = Rect(q, n, -D * 45 / 100 - 160, -170, -D * 45 / 100 + 160, 170, 60, SOFT);
                        n = Pair(q, n, D - 760, 90, D - 560, 210, 20, SOFT);
                        return Line(q, n, D - 640, -230, D - 640, 230, HEAVY);
                    }
                    n = Rect(q, n, -D + 40, -150, D - 40, 150, 40, SOFT);
                    n = Line(q, n, D - 240, -W, D - 240, W, HEAVY);
                    return Pair(q, n, D - 440, W * 76 / 100, D - 40, W * 76 / 100 + 85, 10, DARK);
                default:
                    if (style == 1)
                    {
                        n = Rect(q, n, -D, -W, D, W, 0, BODY); n = Rect(q, n, -D + 25, -W + 25, D - 25, W - 25, 0, THIN);
                        n = Line(q, n, -D, 0, D, 0, THIN); n = Line(q, n, 0, -W - 100, 0, W + 100, HEAVY);
                        n = Oval(q, n, -D * 70 / 100, -250, 80, 75, SOFT); return Oval(q, n, D * 70 / 100, 250, 80, 75, SOFT);
                    }
                    n = Rect(q, n, -D, -W, D, W, 60, WOOD);
                    n = Rect(q, n, -D + 120, -W + 120, D - 120, W - 120, 0, PEN_NORMAL + 8 * FILL_GREEN);
                    for (int k = -1; k <= 1; k++) { int y = W - (k == 0 ? 83 : 118); n = Oval(q, n, k * (D - 118), y, 62, 62, DARK); n = Oval(q, n, k * (D - 118), -y, 62, 62, DARK); }
                    for (int i = 0; i < 4; i++) for (int j = 0; j <= i; j++) n = Oval(q, n, -D * 42 / 100 - i * 56, j * 64 - i * 32, 28, 28, WHITE);
                    n = Oval(q, n, D * 45 / 100, 40, 28, 28, WHITE);
                    return Line(q, n, D * 50 / 100, 45, D - 60, W * 40 / 100, HEAVY);
            }
        }
    }
}
