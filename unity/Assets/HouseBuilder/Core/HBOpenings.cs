namespace HouseBuilder
{
    /// The shape of doors, doorways and windows, as solids in the opening's own frame: x is the right hand side of the
    /// wall, y runs along the wall, z up from the sill. The looks are HBCatalog.D_*, E_*, B_*, W_* and P_*.
    public static class HBOpenings
    {
        const int BAR = HBGeom.BAR, GLASS = HBGeom.M_GLASS, PAINT = HBGeom.M_DOOR, RED = HBGeom.M_ENTRY, PLASTER = HBGeom.M_INTERIOR;
        const int TRIM = HBProps.P_TRIM, PANEL = HBProps.P_PANEL, SHADOW = HBProps.P_SHADOW, BRASS = HBProps.P_BRASS, WOOD = HBProps.P_WOOD, WALNUT = HBProps.P_WALNUT, BLACK = HBProps.P_BLACK,
            WHITE = HBProps.P_WHITE, CHROME = HBProps.P_CHROME, BOOK = HBProps.P_BOOK, WATER = HBProps.P_WATER, SWING = HBProps.P_SWING;
        const int CASE = 60, LAP = 14, LEAF = 42; // casing, how far it stands out of the wall, thickness of a door
        // what a leaf is made like
        const int L_PANEL = 0, L_FLUSH = 1, L_GLASS = 2, L_HALF = 3, L_ENTRY = 4, L_CRAFT = 5;

        static int Box(int[] b, int n, int shape, int mat, int x0, int y0, int z0, int x1, int y1, int z1) { return HBProps.Box(b, n, shape, mat, x0, y0, z0, x1, y1, z1); }
        static int Twin(int[] b, int n, int mat, int x0, int y0, int z0, int x1, int y1, int z1) { return HBProps.Twin(b, n, BAR, mat, x0, y0, z0, x1, y1, z1); }
        static int Slab(int[] b, int n, int mat, double x0, double y0, int z0, double x1, double y1, int z1, int width) { return HBProps.Slab(b, n, mat, x0, y0, z0, x1, y1, z1, width); }
        static int Rod(int[] b, int n, int mat, double x0, double y0, int z0, double x1, double y1, int z1, int thick)
        {
            return HBProps.Rod(b, n, mat, HBGrid.Round(x0), HBGrid.Round(y0), z0, HBGrid.Round(x1), HBGrid.Round(y1), z1, thick);
        }

        public static int Parts(int[] s, int[] b)
        {
            int type = s[HBProps.S_TYPE], style = s[HBProps.S_EXTRA] / 4, swing = s[HBProps.S_EXTRA] & 3, W = s[HBProps.S_W] / 2, T = s[HBProps.S_D] / 2, h = s[HBProps.S_H];
            style = HBCatalog.Clamped(style, HBCatalog.OpeningStyles(type));
            if (type == HBSchema.OP_WINDOW) return Window(b, style, swing, W, T, h);
            if (type == HBSchema.OP_PASSAGE) return Passage(b, style, W, T, h);
            return Door(b, type, style, swing, W, T, h);
        }

        // Casing on both sides and over the top.
        static int Frame(int[] b, int n, int W, int T, int h)
        {
            n = Twin(b, n, TRIM, -T - LAP, W - 22, 0, T + LAP, W + CASE, h + CASE);
            return Box(b, n, BAR, TRIM, -T - LAP + 1, -W, h - 22, T + LAP - 1, W, h + CASE);
        }

        static int Passage(int[] b, int style, int W, int T, int h)
        {
            if (style == HBCatalog.P_CASED) return Frame(b, 0, W, T, h);
            // plastered round: a skin over the framing, a little proud of the wall
            int n = Twin(b, 0, PLASTER, -T - 2, W - 12, 0, T + 2, W + 2, h);
            n = Box(b, n, BAR, PLASTER, -T - 2, -W, h - 12, T + 2, W, h + 2);
            if (style != HBCatalog.P_ARCH) return Twin(b, n, TRIM, -T - 14, W - 14, 0, T + 14, W + 1, 90); // skirting turning the corner
            // the arch, in steps
            int rise = W < h / 3 ? W : h / 3;
            for (int i = 0; i < 16; i++)
            {
                double u = 1 - (i + 0.5) / 16; // how far out this strip is, 1 at the side
                int drop = HBGrid.Round(rise * (1 - System.Math.Sqrt(1 - u * u)));
                n = Twin(b, n, PLASTER, -T - 1, W * (15 - i) / 16, h - drop, T + 1, W * (16 - i) / 16, h);
            }
            return n;
        }

        // ================================================================ doors

        static int Door(int[] b, int type, int style, int swing, int W, int T, int h)
        {
            int along = (swing & 1) == 0 ? 1 : -1, side = (swing & 2) == 0 ? -1 : 1; // -x is the left of the wall
            bool inner = type == HBSchema.OP_DOOR, entry = type == HBSchema.OP_ENTRY;
            int n = Frame(b, 0, W, T, h);
            if (!inner) n = Box(b, n, BAR, SHADOW, -T - LAP, -W + 22, 0, T + LAP, W - 22, 12); // threshold
            int mat = inner ? PAINT : RED;
            if (inner)
            {
                if (style == HBCatalog.D_SLIDING) return Closet(b, n, W, h);
                if (style == HBCatalog.D_POCKET) return Pocket(b, n, along, W, T, h);
                if (style == HBCatalog.D_BIFOLD) return Bifold(b, n, side, W, h);
                if (style == HBCatalog.D_BARN) return Barn(b, n, along, side, W, T, h);
                if (style == HBCatalog.D_DOUBLE) { n = Leaf(b, n, L_GLASS, mat, 1, side, W, T, h, W); return Leaf(b, n, L_GLASS, mat, -1, side, W, T, h, W); }
                return Leaf(b, n, style == HBCatalog.D_GLASS ? L_GLASS : style == HBCatalog.D_FLUSH ? L_FLUSH : L_PANEL, style == HBCatalog.D_FLUSH ? WOOD : mat, along, side, W, T, h, W * 2);
            }
            if (entry)
            {
                if (style == HBCatalog.E_DOUBLE) { n = Leaf(b, n, L_ENTRY, mat, 1, side, W, T, h, W); return Leaf(b, n, L_ENTRY, mat, -1, side, W, T, h, W); }
                if (style == HBCatalog.E_CRAFTSMAN) return Leaf(b, n, L_CRAFT, WALNUT, along, side, W, T, h, W * 2);
                if (style != HBCatalog.E_SIDELIGHTS) return Leaf(b, n, L_ENTRY, mat, along, side, W, T, h, W * 2);
                // a door of the usual width between two narrow panes
                int half = Between(W);
                for (int k = -1; k <= 1; k += 2)
                {
                    int a = k < 0 ? -W + 20 : half, e = k < 0 ? -half : W - 20;
                    n = Box(b, n, BAR, TRIM, -45, k < 0 ? e - 45 : a, 0, 45, k < 0 ? e : a + 45, h);
                    n = Box(b, n, BAR, TRIM, -40, a, 12, 40, e, h * 20 / 100);
                    n = Box(b, n, BAR, GLASS, -8, a, h * 19 / 100, 8, e, h - 20);
                    for (int i = 1; i < 3; i++) n = Box(b, n, BAR, TRIM, -16, a, h * (20 + i * 26) / 100, 16, e, h * (20 + i * 26) / 100 + 24);
                }
                return Leaf(b, n, L_ENTRY, mat, along, side, half, T, h, half * 2);
            }
            if (style == HBCatalog.B_PATIO) return Patio(b, n, along, W, h);
            if (style == HBCatalog.B_GARAGE) return Garage(b, n, side, W, T, h);
            if (style == HBCatalog.B_DOUBLE) { n = Leaf(b, n, L_GLASS, WHITE, 1, side, W, T, h, W); return Leaf(b, n, L_GLASS, WHITE, -1, side, W, T, h, W); }
            return Leaf(b, n, style == HBCatalog.B_GLASS ? L_GLASS : style == HBCatalog.B_SOLID ? L_PANEL : L_HALF, mat, along, side, W, T, h, W * 2);
        }

        /// Half the width of the door between two sidelights, of which W is half the whole.
        public static int Between(int W) { return W - 200 > 480 ? 480 : W * 62 / 100; }

        // One leaf standing open at 80 degrees, handles, and the line it draws on the floor. along: 1 hinged at -y, -1
        // at +y; W: half the opening the hinge is at the side of; wide: how much of it this leaf closes.
        static int Leaf(int[] b, int n, int make, int mat, int along, int side, int W, int T, int h, int wide)
        {
            double hx = side * (T + LAP - 20), hy = -along * (W - 28), len = wide - (wide > W ? 60 : 34);
            double dx = side * 0.984807753012208, dy = along * 0.17364817766693;
            int relief = mat == RED ? BOOK : mat == WALNUT ? WOOD : PANEL, top = h - 28;
            double in0 = len < 500 ? 70 : 120, x0 = hx + dx * in0, y0 = hy + dy * in0, x1 = hx + dx * (len - in0), y1 = hy + dy * (len - in0), ex = hx + dx * len, ey = hy + dy * len;
            if (make == L_GLASS || make == L_HALF)
            {
                // a frame round the glass; the lower part is a panel in a half glass door
                int low = make == L_HALF ? h * 42 / 100 : 230;
                n = Slab(b, n, mat, hx, hy, 14, ex, ey, low, LEAF);
                n = Slab(b, n, mat, hx, hy, top - 120, ex, ey, top, LEAF);
                n = Slab(b, n, mat, hx, hy, low, x0, y0, top - 120, LEAF);
                n = Slab(b, n, mat, x1, y1, low, ex, ey, top - 120, LEAF);
                n = Slab(b, n, GLASS, x0, y0, low - 5, x1, y1, top - 115, 12);
                if (make == L_HALF) n = Slab(b, n, relief, x0, y0, 150, x1, y1, h * 36 / 100, LEAF + 14);
                else for (int i = 1; i < 4; i++) { int z = low + (top - 120 - low) * i / 4; n = Slab(b, n, mat, x0, y0, z - 11, x1, y1, z + 11, 26); }
            }
            else
            {
                n = Slab(b, n, mat, hx, hy, 14, ex, ey, top, LEAF);
                if (make == L_CRAFT)
                {
                    // three small panes high up over a ledge, tall boards below
                    for (int i = 0; i < 3; i++)
                    {
                        double a = in0 + (len - in0 * 2) * i / 3 + 12, e = in0 + (len - in0 * 2) * (i + 1) / 3 - 12;
                        n = Slab(b, n, WATER, hx + dx * a, hy + dy * a, h * 74 / 100, hx + dx * e, hy + dy * e, top - 120, LEAF + 10);
                        if (i < 2) n = Slab(b, n, relief, hx + dx * (in0 + (len - in0 * 2) * i / 2 + 20), hy + dy * (in0 + (len - in0 * 2) * i / 2 + 20), 160, hx + dx * (in0 + (len - in0 * 2) * (i + 1) / 2 - 20), hy + dy * (in0 + (len - in0 * 2) * (i + 1) / 2 - 20), h * 64 / 100, LEAF + 12);
                    }
                    n = Slab(b, n, relief, hx + dx * 60, hy + dy * 60, h * 69 / 100, hx + dx * (len - 60), hy + dy * (len - 60), h * 71 / 100, LEAF + 50);
                }
                else if (make != L_FLUSH)
                {
                    n = Slab(b, n, relief, x0, y0, 150, x1, y1, h * 41 / 100, LEAF + 14);
                    n = Slab(b, n, relief, x0, y0, h * 54 / 100, x1, y1, make == L_ENTRY ? h * 72 / 100 : top - 150, LEAF + 14);
                    if (make == L_ENTRY) n = Slab(b, n, WATER, x0, y0, h * 76 / 100, x1, y1, top - 130, LEAF + 10);
                }
            }
            // a spindle through the leaf and a lever on each side pointing at the hinge
            double kx = hx + dx * (len - 60), ky = hy + dy * (len - 60), qx = -dy * 60, qy = dx * 60;
            int hz = 1000 < h - 200 ? 1000 : h / 2, knob = make == L_FLUSH ? BLACK : BRASS;
            n = Rod(b, n, knob, kx - qx, ky - qy, hz, kx + qx, ky + qy, hz, 34);
            n = Rod(b, n, knob, kx - qx, ky - qy, hz, kx - qx - dx * 120, ky - qy - dy * 120, hz, 26);
            n = Rod(b, n, knob, kx + qx, ky + qy, hz, kx + qx - dx * 120, ky + qy - dy * 120, hz, 26);
            // the swing, from shut to open, in short straight pieces
            double ax = hx, ay = hy + along * len;
            for (int i = 1; i <= 5; i++)
            {
                double cx = hx + side * HBStore.Sin(i * 15) * len, cy = hy + along * HBStore.Cos(i * 15) * len;
                n = Slab(b, n, SWING, ax, ay, 0, cx, cy, 6, 22);
                ax = cx; ay = cy;
            }
            return n;
        }

        // Two doors on a track, one behind the other, one of them a little open.
        static int Closet(int[] b, int n, int W, int h)
        {
            n = Box(b, n, BAR, CHROME, -50, -W + 22, h - 70, 50, W - 22, h - 22);
            n = Box(b, n, BAR, SHADOW, -50, -W + 22, 0, 50, W - 22, 10);
            for (int k = -1; k <= 1; k += 2)
            {
                int a = k < 0 ? -W + 22 : -W * 20 / 100, e = k < 0 ? 30 : W * 80 / 100, x = k * 24;
                n = Box(b, n, BAR, PAINT, x - 17, a, 14, x + 17, e, h - 40);
                n = Box(b, n, BAR, PANEL, x - 22, a + 90, 130, x + 22, e - 90, h * 45 / 100);
                n = Box(b, n, BAR, PANEL, x - 22, a + 90, h * 50 / 100, x + 22, e - 90, h - 160);
                n = Rod(b, n, BRASS, x - 26, k < 0 ? a + 50 : e - 50, 1000, x + 26, k < 0 ? a + 50 : e - 50, 1000, 60);
            }
            return n;
        }

        // Half way out of the wall; the slot it runs in shows on the other side of the opening.
        static int Pocket(int[] b, int n, int along, int W, int T, int h)
        {
            int far = -along * (W - 22), near = along * W * 10 / 100, a = far < near ? far : near, e = far < near ? near : far, pull = near - along * 60;
            n = Box(b, n, BAR, SHADOW, -26, -W + 22, h - 40, 26, W - 22, h - 20);
            n = Box(b, n, BAR, SHADOW, -26, -W + 20, 0, 26, -W + 26, h - 20);
            n = Box(b, n, BAR, PAINT, -19, a, 12, 19, e, h - 30);
            n = Box(b, n, BAR, PANEL, -24, a + 60, 150, 24, e - 110, h * 45 / 100);
            n = Box(b, n, BAR, PANEL, -24, a + 60, h * 52 / 100, 24, e - 110, h - 170);
            return Box(b, n, BAR, BRASS, -27, pull - 25, 920, 27, pull + 25, 1080);
        }

        // Pairs of narrow leaves folded half open towards the side.
        static int Bifold(int[] b, int n, int side, int W, int h)
        {
            n = Box(b, n, BAR, CHROME, -22, -W + 22, h - 50, 22, W - 22, h - 22);
            bool two = W >= 450;
            double leaf = (two ? W - 30 : W * 2 - 50) * 0.5, x = side * leaf * 0.82, y = leaf * 0.57;
            for (int k = -1; k <= 1; k += 2)
            {
                if (!two && k > 0) break;
                double y0 = k * (W - 30), y1 = y0 - k * y, y2 = y1 - k * y;
                n = Slab(b, n, PAINT, 0, y0, 14, x, y1, h - 52, 34);
                n = Slab(b, n, PAINT, x, y1, 14, 0, y2, h - 52, 34);
                for (int i = 0; i < 2; i++)
                {
                    int z0 = i == 0 ? 140 : h * 52 / 100, z1 = i == 0 ? h * 45 / 100 : h - 180;
                    n = Slab(b, n, PANEL, x * 0.22, y0 + (y1 - y0) * 0.22, z0, x * 0.78, y0 + (y1 - y0) * 0.78, z1, 44);
                    n = Slab(b, n, PANEL, x * 0.78, y1 + (y2 - y1) * 0.22, z0, x * 0.22, y1 + (y2 - y1) * 0.78, z1, 44);
                }
                n = Box(b, n, HBProps.BALL, BRASS, HBGrid.Round(x * 0.5 + side * 30) - 22, HBGrid.Round((y1 + y2) * 0.5) - 22, 960, HBGrid.Round(x * 0.5 + side * 30) + 22, HBGrid.Round((y1 + y2) * 0.5) + 22, 1004);
            }
            return n;
        }

        // Boards with a Z brace hanging from a rail in front of the wall, slid half aside.
        static int Barn(int[] b, int n, int along, int side, int W, int T, int h)
        {
            int x = side * (T + 62), x0 = x - 20, x1 = x + 20, half = W + 40, mid = -along * W, a = mid - half, face = side > 0 ? x1 : x0, low = side > 0 ? x1 : x0 - 14;
            int rail = h + 110, f = side * (T + 40);
            n = Box(b, n, BAR, BLACK, f - 5, -W * 3 - 60 < -W * 2 - half ? (along > 0 ? -W * 3 - 40 : -W) : -W, rail, f + 5, along > 0 ? W : W * 3 + 40, rail + 45);
            for (int i = 0; i < 5; i++) n = Box(b, n, BAR, i % 2 == 0 ? WOOD : WALNUT, x0, a + half * 2 * i / 5 + 2, 14, x1, a + half * 2 * (i + 1) / 5 - 2, h + 40);
            for (int i = 0; i < 3; i++) { int z = i == 0 ? 60 : i == 1 ? h / 2 - 60 : h - 110; n = Box(b, n, BAR, WALNUT, low, a, z, low + 14, a + half * 2, z + 120); }
            for (int k = -1; k <= 1; k += 2)
            {
                n = Box(b, n, BAR, BLACK, low - 3, mid + k * half * 60 / 100 - 22, h - 160, low + 17, mid + k * half * 60 / 100 + 22, rail + 60);
                n = Rod(b, n, BLACK, f - 14, mid + k * half * 60 / 100, rail + 75, f + 14, mid + k * half * 60 / 100, rail + 75, 110);
            }
            int at = mid + along * (half - 90);
            return Rod(b, n, BLACK, face + side * 40, at, 850, face + side * 40, at, 1150, 28);
        }

        // Two big panes on a track; the one at the hinge end stands a third open.
        static int Patio(int[] b, int n, int along, int W, int h)
        {
            n = Box(b, n, BAR, CHROME, -55, -W + 22, 0, 55, W - 22, 24);
            for (int k = 0; k < 2; k++)
            {
                int a = k == 0 ? -W + 22 : -30, e = k == 0 ? 30 : W - 22, x = k == 0 ? -24 : 24;
                if (along < 0) { int c = a; a = -e; e = -c; }
                if (k == 1) { int go = -along * W * 30 / 100; a += go; e += go; }
                n = Box(b, n, BAR, WHITE, x - 19, a, 24, x + 19, a + 75, h - 24);
                n = Box(b, n, BAR, WHITE, x - 19, e - 75, 24, x + 19, e, h - 24);
                n = Box(b, n, BAR, WHITE, x - 18, a + 70, 24, x + 18, e - 70, 130);
                n = Box(b, n, BAR, WHITE, x - 18, a + 70, h - 104, x + 18, e - 70, h - 24);
                n = Box(b, n, BAR, GLASS, x - 6, a + 70, 125, x + 6, e - 70, h - 100);
                if (k == 0) continue;
                int at = along > 0 ? e - 38 : a + 38;
                n = Rod(b, n, BLACK, x + 40, at, 900, x + 40, at, 1200, 26);
            }
            return n;
        }

        // Four rows of panels, panes in the top one, the tracks bending in under the ceiling. side: indoors.
        static int Garage(int[] b, int n, int side, int W, int T, int h)
        {
            int cols = W * 2 / 700;
            for (int r = 0; r < 4; r++)
            {
                int z0 = 12 + (h - 34) * r / 4, z1 = 12 + (h - 34) * (r + 1) / 4 - 8;
                n = Box(b, n, BAR, WHITE, -25, -W + 22, z0, 25, W - 22, z1);
                for (int c = 0; c < cols; c++)
                {
                    int a = -W + 50 + (W * 2 - 100) * c / cols + 40, e = -W + 50 + (W * 2 - 100) * (c + 1) / cols - 40;
                    n = Box(b, n, BAR, r == 3 ? HBProps.P_SCREEN : PANEL, -32, a, z0 + 90, 32, e, z1 - 90);
                }
            }
            for (int k = -1; k <= 1; k += 2)
            {
                n = Rod(b, n, CHROME, side * (T + 40), k * (W - 10), 20, side * (T + 40), k * (W - 10), h - 60, 40);
                n = Rod(b, n, CHROME, side * (T + 40), k * (W - 10), h - 60, side * (T + 140), k * (W - 10), h + 30, 40);
            }
            return Box(b, n, BAR, BLACK, -44, -90, 260, 44, 90, 300);
        }

        // ================================================================ windows

        // Four bars and the pane between them; x is the middle of its thickness.
        static int Sash(int[] b, int n, int x, int y0, int y1, int z0, int z1, int wide)
        {
            n = Box(b, n, BAR, PANEL, x - 20, y0, z0, x + 20, y0 + wide, z1);
            n = Box(b, n, BAR, PANEL, x - 20, y1 - wide, z0, x + 20, y1, z1);
            n = Box(b, n, BAR, PANEL, x - 19, y0 + wide, z0, x + 19, y1 - wide, z0 + wide);
            n = Box(b, n, BAR, PANEL, x - 19, y0 + wide, z1 - wide, x + 19, y1 - wide, z1);
            return Box(b, n, BAR, GLASS, x - 6, y0 + wide, z0 + wide, x + 6, y1 - wide, z1 - wide);
        }

        static int Window(int[] b, int style, int swing, int W, int T, int h)
        {
            int n = 0, out1 = (swing & 2) == 0 ? 1 : -1, z0 = 12, z1 = h - 18, y0 = -W + 18, y1 = W - 18;
            if (style == HBCatalog.W_BAY) return Bay(b, out1, W, T, h);
            n = Twin(b, n, TRIM, -T - LAP, W - 18, 0, T + LAP, W + CASE, h + CASE);
            n = Box(b, n, BAR, TRIM, -T - LAP + 1, -W, h - 18, T + LAP - 1, W, h + CASE);
            n = Box(b, n, BAR, TRIM, -T - LAP - 45, -W - CASE - 30, -40, T + LAP + 45, W + CASE + 30, 12); // sill board
            if (style == HBCatalog.W_PICTURE) return Sash(b, n, 0, y0, y1, z0, z1, 45);
            if (style == HBCatalog.W_GRID)
            {
                n = Sash(b, n, 0, y0, y1, z0, z1, 50);
                int cols = HBGrid.Round(W * 2 / 330.0), rows = HBGrid.Round(h / 380.0);
                for (int i = 1; i < cols; i++) { int y = y0 + (y1 - y0) * i / cols; n = Box(b, n, BAR, PANEL, -14, y - 11, z0 + 45, 14, y + 11, z1 - 45); }
                for (int i = 1; i < rows; i++) { int z = z0 + (z1 - z0) * i / rows; n = Box(b, n, BAR, PANEL, -13, y0 + 45, z - 11, 13, y1 - 45, z + 11); }
                return n;
            }
            if (style == HBCatalog.W_SLIDING)
            {
                // the inner sash stands a little open
                n = Box(b, n, BAR, CHROME, -48, y0, z0, 48, y1, z0 + 14);
                int go = W * 22 / 100;
                n = Sash(b, n, 24, y0, 25, z0 + 10, z1, 45);
                n = Sash(b, n, -24, -25 - go, y1 - go, z0 + 10, z1, 45);
                return Rod(b, n, SHADOW, -52, y1 - go - 22, h / 2 - 60, -52, y1 - go - 22, h / 2 + 60, 18);
            }
            // units side by side, no wider than one can be made
            int units = (W * 2 + 450) / (style == HBCatalog.W_HUNG ? 1000 : 750);
            if (units < 1) units = 1;
            for (int i = 0; i < units; i++)
            {
                int a = y0 + (y1 - y0) * i / units, e = y0 + (y1 - y0) * (i + 1) / units, mid = (z0 + z1) / 2;
                if (i > 0) n = Box(b, n, BAR, TRIM, -50, a - 25, z0, 50, a + 25, z1);
                if (style == HBCatalog.W_HUNG)
                {
                    // the lower sash is on the inside and overlaps the upper one
                    n = Sash(b, n, 22, a + 5, e - 5, mid - 20, z1, 42);
                    n = Sash(b, n, -22, a + 5, e - 5, z0, mid + 24, 42);
                    n = Box(b, n, BAR, BRASS, -40, (a + e) / 2 - 30, mid + 20, 12, (a + e) / 2 + 30, mid + 36);
                }
                else if (style == HBCatalog.W_CASEMENT)
                {
                    // hinged at the side, open 40 degrees to the outside; pairs open away from each other
                    bool left = i * 2 < units;
                    double hy = left ? a + 12 : e - 12, w = e - a - 24, ux = out1 * 0.642787609686539, uy = (left ? 1 : -1) * 0.766044443118978, x = out1 * 25;
                    n = Slab(b, n, PANEL, x, hy, z0, x + ux * 48, hy + uy * 48, z1, 38);
                    n = Slab(b, n, PANEL, x + ux * (w - 48), hy + uy * (w - 48), z0, x + ux * w, hy + uy * w, z1, 38);
                    n = Slab(b, n, PANEL, x + ux * 48, hy + uy * 48, z0, x + ux * (w - 48), hy + uy * (w - 48), z0 + 48, 36);
                    n = Slab(b, n, PANEL, x + ux * 48, hy + uy * 48, z1 - 48, x + ux * (w - 48), hy + uy * (w - 48), z1, 36);
                    n = Slab(b, n, GLASS, x + ux * 48, hy + uy * 48, z0 + 48, x + ux * (w - 48), hy + uy * (w - 48), z1 - 48, 12);
                    n = Rod(b, n, SHADOW, -out1 * 30, (a + e) / 2, z0 + 20, -out1 * 90, (a + e) / 2, z0 + 60, 18); // crank
                }
                else
                {
                    // awning: hinged at the top; the pane leans out in steps, as nothing here can lean
                    n = Box(b, n, BAR, PANEL, -20, a + 5, z1 - 40, 20, e - 5, z1);
                    n = Box(b, n, BAR, PANEL, -20, a + 5, z0, 20, e - 5, z0 + 22);
                    int reach = out1 * (h * 45 / 100);
                    n = Rod(b, n, PANEL, 0, a + 25, z1 - 20, reach, a + 25, z0 + h * 12 / 100, 40);
                    n = Rod(b, n, PANEL, 0, e - 25, z1 - 20, reach, e - 25, z0 + h * 12 / 100, 40);
                    n = Rod(b, n, PANEL, reach, a + 10, z0 + h * 12 / 100, reach, e - 10, z0 + h * 12 / 100, 44);
                    for (int k = 0; k < 6; k++)
                    {
                        int xa = reach * k / 6, xb = reach * (k + 1) / 6, zb = z1 - 20 - (z1 - 20 - z0 - h * 12 / 100) * k / 6, za = z1 - 20 - (z1 - 20 - z0 - h * 12 / 100) * (k + 1) / 6;
                        n = Box(b, n, BAR, GLASS, xa < xb ? xa : xb, a + 40, za, xa < xb ? xb : xa, e - 40, zb);
                    }
                    n = Rod(b, n, SHADOW, 0, (a + e) / 2, z0 + 20, reach, (a + e) / 2, z0 + h * 12 / 100, 14); // the arm that holds it
                }
            }
            return n;
        }

        /// How far a bay window stands out of the wall.
        public static int BayDepth(int W) { return W * 2 / 5 < 500 ? W * 2 / 5 : 500; }

        // Three windows round a seat that stands out of the house, with a little roof.
        static int Bay(int[] b, int side, int W, int T, int h)
        {
            int deep = BayDepth(W), n = 0, far = side * (T + deep), face = side * T, flank = W * 45 / 100; // half the front
            n = Twin(b, n, TRIM, -T - LAP, W - 18, 0, T + LAP, W + CASE, h + CASE);
            n = Box(b, n, BAR, TRIM, -T - LAP + 1, -W, h - 18, T + LAP - 1, W, h + CASE);
            for (int cap = 0; cap < 2; cap++)
            {
                // seat and roof: a wide board against the wall, narrower ones farther out
                int z0 = cap == 0 ? -120 : h - 20, z1 = cap == 0 ? 20 : h + 90, mat = cap == 0 ? WOOD : SHADOW;
                n = Box(b, n, BAR, cap == 0 ? WOOD : TRIM, side > 0 ? -T - 40 : face, -W, z0 + (cap == 0 ? 90 : 0), side > 0 ? face : T + 40, W, cap == 0 ? z1 : h - 2);
                for (int i = 0; i < 8; i++)
                {
                    int xa = face + (far - face) * i / 8, xb = face + (far - face) * (i + 1) / 8, y = W + (flank - W) * (i * 2 + 1) / 16 + 30;
                    n = Box(b, n, BAR, mat, xa < xb ? xa : xb, -y, z0, xa < xb ? xb : xa, y, z1);
                }
            }
            for (int i = 0; i < 3; i++)
            {
                double xa = i == 0 ? face : far, ya = i == 0 ? -W + 10 : i == 1 ? -flank : flank, xb = i == 2 ? face : far, yb = i == 0 ? -flank : i == 1 ? flank : W - 10;
                double len = System.Math.Sqrt((xb - xa) * (xb - xa) + (yb - ya) * (yb - ya)), ux = (xb - xa) / len, uy = (yb - ya) / len;
                n = Slab(b, n, PANEL, xa, ya, 20, xa + ux * 55, ya + uy * 55, h - 20, 50);
                n = Slab(b, n, PANEL, xb - ux * 55, yb - uy * 55, 20, xb, yb, h - 20, 50);
                n = Slab(b, n, PANEL, xa, ya, 20, xb, yb, 80, 48);
                n = Slab(b, n, PANEL, xa, ya, h - 80, xb, yb, h - 20, 48);
                n = Slab(b, n, PANEL, xa, ya, h / 2 - 18, xb, yb, h / 2 + 18, 36);
                n = Slab(b, n, GLASS, xa + ux * 50, ya + uy * 50, 75, xb - ux * 50, yb - uy * 50, h - 75, 12);
            }
            n = Box(b, n, HBProps.SOFT, HBProps.P_CUSHION, side > 0 ? T + 60 : -T - 200, W * 20 / 100, 20, side > 0 ? T + 200 : -T - 60, W * 20 / 100 + 380, 330);
            return n;
        }
    }
}
