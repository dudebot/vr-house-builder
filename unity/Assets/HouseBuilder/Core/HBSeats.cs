namespace HouseBuilder
{
    /// The shape of everything to sit on, as solids in the piece's own frame; see HBProps for the frame. The back is at
    /// -x and one looks along +x. Looks are numbered as in HBCatalog.StyleName.
    public static class HBSeats
    {
        const int BAR = HBGeom.BAR, OVAL = HBProps.OVAL, SOFT = HBProps.SOFT, BALL = HBProps.BALL, TAPER = HBProps.TAPER;
        const int WOOD = HBProps.P_WOOD, WALNUT = HBProps.P_WALNUT, WHITE = HBProps.P_WHITE, BLACK = HBProps.P_BLACK, CHROME = HBProps.P_CHROME, FABRIC = HBProps.P_FABRIC, CUSHION = HBProps.P_CUSHION,
            LINEN = HBProps.P_LINEN, BLANKET = HBProps.P_BLANKET, CREAM = HBProps.P_RUG2, BRASS = HBProps.P_BRASS, SHADOW = HBProps.P_SHADOW, LEATHER = HBProps.P_LEATHER, GREY = HBProps.P_GREY, DENIM = HBProps.P_DENIM, BOOK = HBProps.P_BOOK, PANEL = HBProps.P_PANEL;

        static int Box(int[] b, int n, int shape, int mat, int x0, int y0, int z0, int x1, int y1, int z1) { return HBProps.Box(b, n, shape, mat, x0, y0, z0, x1, y1, z1); }
        static int Twin(int[] b, int n, int shape, int mat, int x0, int y0, int z0, int x1, int y1, int z1) { return HBProps.Twin(b, n, shape, mat, x0, y0, z0, x1, y1, z1); }
        static int Rod(int[] b, int n, int mat, int x0, int y0, int z0, int x1, int y1, int z1, int thick) { return HBProps.Rod(b, n, mat, x0, y0, z0, x1, y1, z1, thick); }
        static int Legs(int[] b, int n, int mat, int x0, int y0, int x1, int y1, int z, int thick) { return HBFurniture.Legs(b, n, mat, x0, y0, x1, y1, z, thick); }

        public static int Parts(int type, int look, int w, int d, int h, int[] b)
        {
            switch (type)
            {
                case HBSchema.FU_SOFA: return Sofa(b, look, w, d, h, w < 1500 ? 2 : HBGrid.Round((w - 340) / 640.0));
                case HBSchema.FU_ARMCHAIR: return look == 0 ? Sofa(b, 0, w, d, h, 1) : Armchair(b, look, w, d, h);
                case HBSchema.FU_SECTIONAL: return Sectional(b, look, w, d, h);
                case HBSchema.FU_OFFICE_CHAIR: return OfficeChair(b, look, w, d, h);
                case HBSchema.FU_STOOL: return Stool(b, look, w, d, h);
                case HBSchema.FU_BENCH: return Bench(b, look, w, d, h);
                case HBSchema.FU_OTTOMAN: return Ottoman(b, look, w, d, h);
                default: return look == 0 ? HBFurniture.ChairAt(b, 0, 0, 0, 1, h) : look == 1 ? LadderBack(b, w, d, h) : Shell(b, 0, 0, 0, 1, h);
            }
        }

        static int Sofa(int[] b, int look, int w, int d, int h, int seats)
        {
            int W = w / 2, D = d / 2, arm = 170, seat = h * 54 / 100, n = 0;
            if (look == 1)
            {
                // long low slabs on a plinth, one arm-high all round, loose cushions
                arm = 200; seat = h * 58 / 100;
                n = Twin(b, n, BAR, BLACK, -D + 80, W * 55 / 100, 0, D - 80, W - 120, 90);
                n = Box(b, n, SOFT, GREY, -D, -W, 80, D, W, seat - 130);
                n = Box(b, n, SOFT, GREY, -D, -W, seat - 150, -D + 200, W, h * 88 / 100);
                n = Twin(b, n, SOFT, GREY, -D, W - arm, seat - 150, D - 10, W, seat + 120);
                for (int i = 0; i < 2; i++)
                {
                    int a = i == 0 ? -W + arm + 5 : 5, e = i == 0 ? -5 : W - arm - 5;
                    n = Box(b, n, SOFT, GREY, -D + 190, a, seat - 150, D - 5, e, seat);
                    n = Box(b, n, SOFT, LINEN, -D + 170, a + 20, seat - 10, -D + 380, e - 20, h);
                }
                return Box(b, n, SOFT, CUSHION, -D + 380, W - arm - 420, seat, -D + 520, W - arm - 30, seat + 320);
            }
            if (look == 2)
            {
                // leather, arms rolled and as high as the back, buttons, small round feet
                int roll = 190, top = h - roll;
                for (int k = 0; k < 4; k++) n = Box(b, n, BALL, WALNUT, (k < 2 ? -D + 40 : D - 130), (k % 2 == 0 ? -W + 50 : W - 140), 0, (k < 2 ? -D + 130 : D - 40), (k % 2 == 0 ? -W + 140 : W - 50), 100);
                n = Box(b, n, BAR, LEATHER, -D + 40, -W + 30, 80, D - 30, W - 30, seat - 140);
                n = Box(b, n, BAR, LEATHER, -D + 40, -W + 60, seat - 150, -D + 220, W - 60, h - roll / 2);
                n = Twin(b, n, BAR, LEATHER, -D + 60, W - 170, 80, D - 30, W - 50, h - roll / 2);
                n = Rod(b, n, LEATHER, -D + 115, -W + 90, h - roll / 2, -D + 115, W - 90, h - roll / 2, roll);
                n = Rod(b, n, LEATHER, -D + 60, -W + 95, h - roll / 2, D - 15, -W + 95, h - roll / 2, roll);
                n = Rod(b, n, LEATHER, -D + 60, W - 95, h - roll / 2, D - 15, W - 95, h - roll / 2, roll);
                for (int i = 0; i < seats; i++) n = Box(b, n, SOFT, LEATHER, -D + 215, -W + arm + (w - 2 * arm) * i / seats + 5, seat - 160, D - 10, -W + arm + (w - 2 * arm) * (i + 1) / seats - 5, seat - 20);
                int cols = w / 230;
                for (int i = 0; i < cols * 2; i++) { int y = -W + 200 + (w - 400) * (i * 2 + 1) / (cols * 4), z = i % 2 == 0 ? top - 40 : top - 150; n = Box(b, n, BALL, WALNUT, -D + 212, y - 14, z - 14, -D + 232, y + 14, z + 14); }
                return n;
            }
            if (look == 3)
            {
                // a slatted wooden frame with one folded mattress
                n = Twin(b, n, BAR, WOOD, -D, W - 60, 0, -D + 60, W, h);
                n = Twin(b, n, BAR, WOOD, D - 70, W - 60, 0, D - 10, W, h * 68 / 100);
                n = Twin(b, n, BAR, WOOD, -D, W - 90, h * 66 / 100, D, W + 10, h * 71 / 100);
                for (int i = 1; i < 4; i++) n = Twin(b, n, BAR, WOOD, -D + 60 + (d - 130) * i / 4 - 25, W - 45, 200, -D + 60 + (d - 130) * i / 4 + 25, W - 20, h * 67 / 100);
                n = Box(b, n, BAR, WOOD, D - 60, -W + 50, 170, D - 25, W - 50, 260);
                n = Twin(b, n, BAR, WOOD, -D + 50, W - 45, 180, D - 60, W - 18, 230);
                n = Box(b, n, SOFT, DENIM, -D + 150, -W + 65, 240, D + 5, W - 65, seat);
                n = Box(b, n, SOFT, DENIM, -D + 40, -W + 65, seat - 120, -D + 230, W - 65, h * 112 / 100);
                n = Box(b, n, BAR, SHADOW, -D + 222, -W + 80, seat - 2, -D + 236, W - 80, seat + 12);
                n = Box(b, n, SOFT, WHITE, -D + 230, -W + 90, seat, -D + 370, -W + 560, seat + 330);
                return Box(b, n, SOFT, BLANKET, -D + 250, W - 520, seat, D - 60, W - 90, seat + 70); // folded blanket
            }
            n = Legs(b, n, WALNUT, -D + 70, -W + 70, D - 70, W - 70, 110, 50);
            n = Box(b, n, BAR, FABRIC, -D + 20, -W + 20, 100, D - 40, W - 20, seat - 130);
            n = Box(b, n, SOFT, FABRIC, -D, -W + 40, 100, -D + 230, W - 40, h);
            n = Twin(b, n, SOFT, FABRIC, -D + 10, W - arm, 90, D - 20, W, h * 76 / 100);
            int span = w - 2 * arm;
            for (int i = 0; i < seats; i++)
            {
                int a = -W + arm + span * i / seats + 5, e = -W + arm + span * (i + 1) / seats - 5;
                n = Box(b, n, SOFT, FABRIC, -D + 200, a, seat - 150, D, e, seat);
                n = Box(b, n, SOFT, FABRIC, -D + 180, a, seat - 10, -D + 350, e, h * 108 / 100);
            }
            n = Box(b, n, SOFT, CUSHION, -D + 330, -W + arm + 20, seat, -D + 450, -W + arm + (seats == 1 ? span - 20 : 400), seat + 330);
            if (seats > 1) n = Box(b, n, SOFT, LINEN, -D + 330, W - arm - 400, seat, -D + 450, W - arm - 20, seat + 330);
            return n;
        }

        // One long side at the back, and a part or two coming forward. As seen from the front, right is +y.
        static int Sectional(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, seat = h * 54 / 100, deep = d < 1500 ? d * 62 / 100 : 950, n = 0;
            if (look == 2) deep = 950 < d * 45 / 100 ? 950 : d * 45 / 100;
            int front = -D + deep; // of the long side
            bool left = look == 1 || look == 3, right = look == 0 || look == 2 || look == 3;
            int wide = look == 2 ? deep : look == 3 ? w * 27 / 100 : w * 38 / 100; // of the part that comes forward
            if (look != 2 && wide > 1050) wide = 1050;
            n = Box(b, n, BAR, SHADOW, -D + 60, -W + 60, 0, front - 60, W - 60, 90);
            n = Box(b, n, SOFT, GREY, -D, -W, 80, front, W, seat - 130);
            n = Box(b, n, SOFT, GREY, -D, -W, 100, -D + 220, W, h);
            for (int k = -1; k <= 1; k += 2)
            {
                bool part = k < 0 ? left : right;
                int a = k < 0 ? -W : W - wide, e = k < 0 ? -W + wide : W;
                if (!part) { n = Box(b, n, SOFT, GREY, -D + 10, k < 0 ? -W : W - 180, 90, front - 15, k < 0 ? -W + 180 : W, h * 76 / 100); continue; }
                n = Box(b, n, BAR, SHADOW, front - 100, a + 60, 0, D - 60, e - 60, 90);
                n = Box(b, n, SOFT, GREY, front - 200, a, 80, D, e, seat - 130);
                if (look == 2)
                {
                    // seats along the side as well, with a back and an arm at the end
                    n = Box(b, n, SOFT, GREY, -D + 100, W - 220, 100, D, W, h);
                    n = Box(b, n, SOFT, GREY, D - 180, a + 15, 90, D, e, h * 76 / 100);
                    int count = (d - deep) / 620 < 1 ? 1 : (d - deep) / 620, y1 = W - 200;
                    for (int i = 0; i < count; i++)
                    {
                        int x0 = front + (D - 185 - front) * i / count + 5, x1 = front + (D - 185 - front) * (i + 1) / count - 5;
                        n = Box(b, n, SOFT, GREY, x0, a - 5, seat - 150, x1, y1, seat);
                        n = Box(b, n, SOFT, LINEN, x0, y1 - 160, seat - 10, x1, y1 + 20, h * 106 / 100);
                    }
                    n = Box(b, n, SOFT, GREY, -D + 200, a + 5, seat - 150, front, y1, seat);
                }
                else
                {
                    n = Box(b, n, SOFT, GREY, -D + 200, k < 0 ? a + 175 : a + 5, seat - 150, D - 5, k < 0 ? e - 5 : e - 175, seat);
                    n = Box(b, n, SOFT, LINEN, -D + 180, k < 0 ? a + 180 : a + 10, seat - 10, -D + 370, k < 0 ? e - 10 : e - 180, h * 108 / 100);
                    n = Box(b, n, SOFT, GREY, -D + 10, k < 0 ? a : e - 180, 90, front - 15, k < 0 ? a + 180 : e, h * 76 / 100);
                }
            }
            int y0 = left ? -W + wide : -W + 180, y2 = right ? W - wide : W - 180, seats = (y2 - y0) / 600;
            if (seats < 1) seats = 1;
            for (int i = 0; i < seats; i++)
            {
                int a = y0 + (y2 - y0) * i / seats + 5, e = y0 + (y2 - y0) * (i + 1) / seats - 5;
                n = Box(b, n, SOFT, GREY, -D + 200, a, seat - 150, front, e, seat);
                n = Box(b, n, SOFT, LINEN, -D + 180, a, seat - 10, -D + 370, e, h * 108 / 100);
            }
            n = Box(b, n, SOFT, CUSHION, -D + 360, y0 + 20, seat, -D + 490, y0 + 400, seat + 330);
            return Box(b, n, SOFT, FABRIC, -D + 360, y2 - 400, seat, -D + 490, y2 - 20, seat + 330);
        }

        static int Armchair(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, seat = h * 42 / 100;
            if (look == 1)
            {
                // high back with wings
                n = Legs(b, n, WALNUT, -D + 60, -W + 60, D - 60, W - 60, 160, 44);
                n = Box(b, n, SOFT, BOOK, -D + 30, -W + 30, 140, D - 20, W - 30, seat - 90);
                n = Box(b, n, SOFT, BOOK, -D, -W + 50, 150, -D + 170, W - 50, h);
                n = Twin(b, n, SOFT, BOOK, -D + 60, W - 110, h * 52 / 100, -D + 380, W - 20, h * 96 / 100);
                n = Twin(b, n, SOFT, BOOK, -D + 60, W - 140, 150, D - 40, W, h * 60 / 100);
                n = Box(b, n, SOFT, BOOK, -D + 160, -W + 140, seat - 110, D, W - 140, seat + 30);
                for (int i = 0; i < 5; i++) { int y = i < 3 ? (i - 1) * 130 : (i == 3 ? -65 : 65), z = i < 3 ? h * 82 / 100 : h * 70 / 100; n = Box(b, n, BALL, WALNUT, -D + 162, y - 13, z - 13, -D + 182, y + 13, z + 13); }
                return Box(b, n, SOFT, CREAM, -D + 180, -170, seat + 20, -D + 300, 170, seat + 260);
            }
            if (look == 2)
            {
                // tilted back in steps, foot rest up
                seat = h * 46 / 100;
                n = Box(b, n, BAR, SHADOW, -D + 200, -W + 120, 0, D - 330, W - 120, 90);
                n = Box(b, n, SOFT, LEATHER, -D + 170, -W + 60, 80, D - 280, W - 60, seat - 90);
                n = Twin(b, n, SOFT, LEATHER, -D + 130, W - 190, 90, D - 260, W, h * 62 / 100);
                n = Box(b, n, SOFT, LEATHER, -D + 260, -W + 190, seat - 130, D - 270, W - 190, seat + 20);
                n = Box(b, n, SOFT, LEATHER, -D + 160, -W + 165, seat - 60, -D + 380, W - 165, h * 74 / 100);
                n = Box(b, n, SOFT, LEATHER, -D + 70, -W + 165, h * 52 / 100, -D + 300, W - 166, h * 92 / 100);
                n = Box(b, n, SOFT, LEATHER, -D, -W + 175, h * 74 / 100, -D + 235, W - 175, h);
                n = Box(b, n, SOFT, LEATHER, D - 260, -W + 200, seat - 90, D, W - 200, seat + 30);
                n = Twin(b, n, BAR, CHROME, D - 300, W - 260, seat - 140, D - 60, W - 230, seat - 90);
                return Rod(b, n, WALNUT, 0, W + 5, h * 40 / 100, 90, W + 5, h * 46 / 100, 26);
            }
            if (look == 3)
            {
                // open wooden arms, two loose cushions
                n = Twin(b, n, BAR, WOOD, D - 80, W - 50, 0, D - 30, W - 5, h * 66 / 100);
                n = Twin(b, n, BAR, WOOD, -D + 40, W - 50, 0, -D + 90, W - 5, h * 92 / 100);
                n = Twin(b, n, SOFT, WOOD, -D + 40, W - 70, h * 64 / 100, D, W, h * 69 / 100);
                n = Twin(b, n, BAR, WOOD, -D + 60, W - 40, seat - 150, D - 50, W - 12, seat - 90);
                n = Box(b, n, BAR, WOOD, D - 75, -W + 45, seat - 150, D - 45, W - 45, seat - 90);
                for (int i = 1; i < 6; i++) n = Box(b, n, BAR, WOOD, -D + 45, -W + 45 + (w - 90) * i / 6 - 14, seat - 100, -D + 65, -W + 45 + (w - 90) * i / 6 + 14, h * 90 / 100);
                n = Box(b, n, BAR, WOOD, -D + 40, -W + 45, h * 86 / 100, -D + 75, W - 45, h * 93 / 100);
                n = Box(b, n, SOFT, LINEN, -D + 90, -W + 55, seat - 110, D - 10, W - 55, seat + 30);
                return Box(b, n, SOFT, LINEN, -D + 65, -W + 55, seat + 10, -D + 210, W - 55, h);
            }
            // a round tub on a turning foot
            n = Box(b, n, OVAL, BRASS, -D * 60 / 100, -W * 60 / 100, 0, D * 60 / 100, W * 60 / 100, 35);
            n = Box(b, n, OVAL, FABRIC, -D, -W, 60, D, W, seat - 70);
            for (int i = 0; i < 17; i++)
            {
                double c = HBStore.Cos(i * 15 + 60), s = HBStore.Sin(i * 15 + 60);
                int x = HBGrid.Round(c * (D - 85)), y = HBGrid.Round(s * (W - 85)), end = i < 8 ? i : 16 - i, top = end > 4 ? h * 92 / 100 : h * (68 + end * 6) / 100;
                n = Box(b, n, OVAL, FABRIC, x - 85, y - 85, 80, x + 85, y + 85, top);
            }
            n = Box(b, n, OVAL, CREAM, -D + 150, -W + 150, seat - 90, D - 10, W - 150, seat + 35);
            return Box(b, n, SOFT, CUSHION, -D + 150, -190, seat + 20, -D + 290, 190, seat + 330);
        }

        static int LadderBack(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, seat = h * 50 / 100;
            n = Twin(b, n, BAR, WOOD, -D + 15, W - 60, 0, -D + 60, W - 15, h);
            n = Twin(b, n, BAR, WOOD, D - 60, W - 60, 0, D - 15, W - 15, seat - 20);
            for (int i = 0; i < 4; i++) n = Box(b, n, BAR, WOOD, -D + 25, -W + 60, seat + 90 + (h - seat - 150) * i / 3, -D + 45, W - 60, seat + 145 + (h - seat - 150) * i / 3);
            n = Box(b, n, BAR, CREAM, -D + 20, -W + 10, seat - 30, D, W - 10, seat + 10);
            n = Twin(b, n, BAR, WOOD, -D + 50, W - 48, seat * 40 / 100, D - 50, W - 28, seat * 40 / 100 + 30);
            return Box(b, n, BAR, WOOD, D - 48, -W + 55, seat * 55 / 100, D - 28, W - 55, seat * 55 / 100 + 30);
        }

        /// A moulded chair on splayed wooden legs, its seat centred at (x, y), looking along +x (dir 1) or -x (-1).
        public static int Shell(int[] b, int n, int x, int y, int dir, int h)
        {
            int seat = h * 53 / 100, x0 = x - dir * 210;
            for (int i = 0; i < 4; i++) { int kx = i < 2 ? -1 : 1, ky = i % 2 == 0 ? -1 : 1; n = Rod(b, n, WOOD, x + kx * 200, y + ky * 190, 0, x + kx * 90, y + ky * 90, seat - 30, 32); }
            n = Box(b, n, SOFT, WHITE, x - 215, y - 225, seat - 45, x + 225, y + 225, seat + 20);
            n = Box(b, n, SOFT, WHITE, x0 - 30, y - 215, seat - 30, x0 + 40, y + 215, h);
            n = Box(b, n, BAR, WHITE, x - 170, y - 228, seat - 20, x + 40, y - 205, seat + 90);
            return Box(b, n, BAR, WHITE, x - 170, y + 205, seat - 20, x + 40, y + 228, seat + 90);
        }

        static int OfficeChair(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, seat = h * 45 / 100, mat = look == 0 ? BLACK : LEATHER;
            for (int i = 0; i < 5; i++)
            {
                int x = HBGrid.Round(HBStore.Cos(i * 75) * (D - 40)), y = HBGrid.Round(HBStore.Sin(i * 75) * (W - 40));
                n = Rod(b, n, look == 0 ? BLACK : CHROME, 0, 0, 100, x, y, 65, 40);
                n = Box(b, n, BALL, BLACK, x - 32, y - 32, 0, x + 32, y + 32, 64);
            }
            n = Rod(b, n, CHROME, 0, 0, 80, 0, 0, seat - 70, 55);
            if (look == 0)
            {
                n = Box(b, n, SOFT, GREY, -W + 80, -W + 65, seat - 75, W - 40, W - 65, seat + 15);
                n = Box(b, n, BAR, BLACK, -D + 45, -35, seat - 60, -D + 85, 35, h * 70 / 100);
                n = Box(b, n, SOFT, GREY, -D + 60, -W + 100, h * 55 / 100, -D + 105, W - 100, h);
                n = Box(b, n, SOFT, BLACK, -D + 50, -W + 85, h * 57 / 100, -D + 80, W - 85, h * 98 / 100);
                n = Twin(b, n, BAR, BLACK, -40, W - 60, seat - 50, 10, W - 25, seat + 200);
                return Twin(b, n, SOFT, BLACK, -130, W - 85, seat + 195, 150, W, seat + 235);
            }
            n = Box(b, n, SOFT, mat, -D + 110, -W + 75, seat - 90, D - 60, W - 75, seat + 45);
            for (int i = 0; i < 4; i++) n = Box(b, n, SOFT, mat, -D + 20 + (i == 3 ? 10 : 0), -W + 90, seat + 30 + (h - seat - 40) * i / 4, -D + 170, W - 90, seat + 40 + (h - seat - 40) * (i + 1) / 4);
            n = Twin(b, n, BAR, CHROME, -90, W - 60, seat - 40, 100, W - 30, seat + 190);
            return Twin(b, n, SOFT, mat, -140, W - 90, seat + 180, 170, W, seat + 245);
        }

        static int Stool(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, seat = look == 1 ? h * 65 / 100 : h, leg = look == 0 ? BLACK : WALNUT;
            for (int i = 0; i < 4; i++) { int kx = i < 2 ? -1 : 1, ky = i % 2 == 0 ? -1 : 1; n = Rod(b, n, leg, kx * (D - 20), ky * (W - 20), 0, kx * (D * 62 / 100), ky * (W * 62 / 100), seat - 40, 32); }
            int z = seat * 32 / 100, x = D * 84 / 100, y = W * 84 / 100;
            n = Rod(b, n, leg, x, -y, z, x, y, z, 24); n = Rod(b, n, leg, -x, -y, z, -x, y, z, 24);
            n = Rod(b, n, leg, -x, y, z, x, y, z, 24); n = Rod(b, n, leg, -x, -y, z, x, -y, z, 24);
            if (look == 0)
            {
                n = Box(b, n, OVAL, BLACK, -D * 88 / 100, -W * 88 / 100, seat - 55, D * 88 / 100, W * 88 / 100, seat - 30);
                return Box(b, n, OVAL, LEATHER, -D * 86 / 100, -W * 86 / 100, seat - 32, D * 86 / 100, W * 86 / 100, seat);
            }
            if (look == 2)
            {
                // dips in the middle
                n = Box(b, n, SOFT, WOOD, -D * 72 / 100, -W, seat - 70, D * 72 / 100, W, seat - 22);
                return Twin(b, n, SOFT, WOOD, -D * 72 / 100, W * 45 / 100, seat - 50, D * 72 / 100, W, seat);
            }
            n = Box(b, n, SOFT, FABRIC, -D * 88 / 100, -W * 90 / 100, seat - 50, D * 88 / 100, W * 90 / 100, seat + 25);
            n = Twin(b, n, BAR, WALNUT, -D * 90 / 100, W * 74 / 100, seat - 40, -D * 78 / 100, W * 88 / 100, h - 30);
            return Box(b, n, SOFT, FABRIC, -D * 96 / 100, -W * 90 / 100, seat + 120, -D * 72 / 100, W * 90 / 100, h);
        }

        static int Bench(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            if (look == 0)
            {
                n = Box(b, n, BAR, WOOD, -D, -W, h - 40, -8, W, h);
                n = Box(b, n, BAR, WOOD, 8, -W, h - 40, D, W, h);
                n = Twin(b, n, BAR, WALNUT, -D + 30, W - 190, 0, D - 30, W - 140, h - 38);
                return Box(b, n, BAR, WALNUT, -18, -W + 140, h * 45 / 100, 18, W - 140, h * 45 / 100 + 70);
            }
            if (look == 1)
            {
                n = Legs(b, n, WALNUT, -D + 45, -W + 55, D - 45, W - 55, h * 45 / 100, 40);
                n = Box(b, n, BAR, WALNUT, -D + 20, -W + 20, h * 40 / 100, D - 20, W - 20, h * 52 / 100);
                n = Box(b, n, SOFT, FABRIC, -D, -W, h * 50 / 100, D, W, h);
                int cols = w / 200;
                for (int i = 0; i < cols; i++) n = Twin2(b, n, D * 40 / 100, -W + w * (i * 2 + 1) / (cols * 2), h);
                return n;
            }
            // open compartments with shoes under a cushion
            int holes = HBGrid.Round(w / 380.0);
            if (holes < 2) holes = 2;
            n = Box(b, n, BAR, WHITE, -D, -W, 0, -D + 15, W, h - 60);
            n = Box(b, n, BAR, WHITE, -D, -W, h - 95, D - 5, W, h - 65);
            n = Box(b, n, BAR, WHITE, -D, -W, 0, D - 5, W, 50);
            n = Box(b, n, BAR, WHITE, -D, -W, h * 45 / 100, D - 12, W, h * 45 / 100 + 18);
            for (int i = 0; i <= holes; i++) { int y = -W + (w - 25) * i / holes; n = Box(b, n, BAR, WHITE, -D, y, 0, D - 5, y + 25, h - 70); }
            for (int i = 0; i < holes; i++)
            {
                int y = -W + w * (i * 2 + 1) / (holes * 2), mat = i % 3 == 0 ? HBProps.P_HOT : i % 3 == 1 ? BLACK : LEATHER;
                n = Box(b, n, SOFT, mat, -D + 60, y - 105, 50, D - 40, y - 15, 125); n = Box(b, n, SOFT, mat, -D + 60, y + 15, 50, D - 40, y + 105, 125);
            }
            return Box(b, n, SOFT, FABRIC, -D + 5, -W + 5, h - 70, D, W - 5, h);
        }

        // A button on each half of a padded top.
        static int Twin2(int[] b, int n, int x, int y, int z)
        {
            n = Box(b, n, BALL, SHADOW, x - 13, y - 13, z - 12, x + 13, y + 13, z + 4);
            return Box(b, n, BALL, SHADOW, -x - 13, y - 13, z - 12, -x + 13, y + 13, z + 4);
        }

        static int Ottoman(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            if (look == 1)
            {
                n = Box(b, n, BALL, CUSHION, -D, -W, 0, D, W, h);
                n = Box(b, n, OVAL, CUSHION, -D * 80 / 100, -W * 80 / 100, h * 12 / 100, D * 80 / 100, W * 80 / 100, h * 88 / 100);
                for (int i = 0; i < 4; i++) { int x = HBGrid.Round(HBStore.Cos(i * 45) * D), y = HBGrid.Round(HBStore.Sin(i * 45) * W); n = Rod(b, n, CREAM, -x, -y, h / 2, x, y, h / 2, 14); }
                return Box(b, n, OVAL, CREAM, -45, -45, h - 25, 45, 45, h + 6);
            }
            if (look == 2)
            {
                n = Legs(b, n, WOOD, -D + 40, -W + 40, D - 40, W - 40, h - 130, 44);
                n = Box(b, n, BAR, WOOD, -D + 25, -W + 25, h - 170, D - 25, W - 25, h - 120);
                return Box(b, n, SOFT, LINEN, -D, -W, h - 135, D, W, h);
            }
            n = Legs(b, n, WALNUT, -D + 50, -W + 50, D - 50, W - 50, 90, 50);
            n = Box(b, n, SOFT, FABRIC, -D, -W, 70, D, W, h * 72 / 100);
            n = Box(b, n, SOFT, FABRIC, -D, -W, h * 62 / 100, D, W, h);
            int cols = w / 180;
            for (int i = 0; i < cols; i++) n = Twin2(b, n, D * 42 / 100, -W + w * (i * 2 + 1) / (cols * 2), h);
            return n;
        }
    }
}
