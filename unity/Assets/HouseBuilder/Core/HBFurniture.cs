namespace HouseBuilder
{
    /// The shape of the movable furniture, as solids in the piece's own frame; see HBProps for the frame.
    /// Sizes follow the record, so a longer table gets more chairs. Backs are plain and stand at -x, fronts
    /// carry the doors and handles at +x. Things with water, gas or a plug are in HBFixtures.
    public static class HBFurniture
    {
        const int BAR = HBGeom.BAR, OVAL = HBProps.OVAL, SOFT = HBProps.SOFT, BALL = HBProps.BALL, TAPER = HBProps.TAPER;
        const int WOOD = HBProps.P_WOOD, WALNUT = HBProps.P_WALNUT, WHITE = HBProps.P_WHITE, BLACK = HBProps.P_BLACK, CHROME = HBProps.P_CHROME,
            FABRIC = HBProps.P_FABRIC, CUSHION = HBProps.P_CUSHION, LINEN = HBProps.P_LINEN, BLANKET = HBProps.P_BLANKET, WATER = HBProps.P_WATER,
            GLOW = HBProps.P_GLOW, LEAF = HBProps.P_LEAF, LEAF2 = HBProps.P_LEAF2, POT = HBProps.P_POT, HOT = HBProps.P_HOT, RUG = HBProps.P_RUG, CREAM = HBProps.P_RUG2,
            BRASS = HBProps.P_BRASS, SHADOW = HBProps.P_SHADOW, BOOK = HBProps.P_BOOK;

        static int Box(int[] b, int n, int shape, int mat, int x0, int y0, int z0, int x1, int y1, int z1) { return HBProps.Box(b, n, shape, mat, x0, y0, z0, x1, y1, z1); }
        static int Rod(int[] b, int n, int mat, int x0, int y0, int z0, int x1, int y1, int z1, int thick) { return HBProps.Rod(b, n, mat, x0, y0, z0, x1, y1, z1, thick); }

        /// w, d, h: width, depth, height in mm. Returns how many solids.
        public static int Parts(int type, int w, int d, int h, int[] b)
        {
            switch (type)
            {
                case HBSchema.FU_BED: return Bed(b, w, d, h);
                case HBSchema.FU_DESK: return Desk(b, w, d, h);
                case HBSchema.FU_SOFA: return Sofa(b, w, d, h, w < 1500 ? 2 : HBGrid.Round((w - 340) / 640.0));
                case HBSchema.FU_TABLE: return Table(b, w, d, h);
                case HBSchema.FU_WARDROBE: return Wardrobe(b, w, d, h);
                case HBSchema.FU_NIGHTSTAND: return Nightstand(b, w, d, h);
                case HBSchema.FU_BOOKSHELF: return Bookshelf(b, w, d, h);
                case HBSchema.FU_ARMCHAIR: return Sofa(b, w, d, h, 1);
                case HBSchema.FU_CHAIR: return ChairAt(b, 0, 0, 0, 1, h);
                case HBSchema.FU_COFFEE_TABLE: return CoffeeTable(b, w, d, h);
                case HBSchema.FU_TV: return Television(b, w, d, h);
                case HBSchema.FU_LAMP: return FloorLamp(b, w, d, h);
                case HBSchema.FU_PLANT: return Plant(b, w, d, h);
                case HBSchema.FU_RUG: return Rug(b, w, d, h);
                default: return HBFixtures.Parts(type, w, d, h, b);
            }
        }

        public static int Legs(int[] b, int n, int mat, int x0, int y0, int x1, int y1, int z, int thick)
        {
            n = Rod(b, n, mat, x0, y0, 0, x0, y0, z, thick);
            n = Rod(b, n, mat, x0, y1, 0, x0, y1, z, thick);
            n = Rod(b, n, mat, x1, y0, 0, x1, y0, z, thick);
            return Rod(b, n, mat, x1, y1, 0, x1, y1, z, thick);
        }

        // A dining chair with its seat centred at (x, y), looking along +x (dir 1) or -x (dir -1).
        static int ChairAt(int[] b, int n, int x, int y, int dir, int height)
        {
            const int H = 210;
            int seat = height / 2, back = x - dir * H;
            n = Legs(b, n, WALNUT, x - H + 25, y - H + 25, x + H - 25, y + H - 25, seat - 40, 40);
            n = Box(b, n, SOFT, CUSHION, x - H, y - H, seat - 45, x + H, y + H, seat + 15);
            n = Rod(b, n, WALNUT, back + dir * 20, y - H + 30, seat, back, y - H + 30, height - 40, 36);
            n = Rod(b, n, WALNUT, back + dir * 20, y + H - 30, seat, back, y + H - 30, height - 40, 36);
            return Box(b, n, SOFT, WALNUT, back - 18, y - H, height - 260, back + 18, y + H, height);
        }

        /// Doors side by side on a front at x, with handles; pairs open from the middle.
        public static int Fronts(int[] b, int n, int mat, int x, int y0, int y1, int z0, int z1, int count, bool middle)
        {
            for (int i = 0; i < count; i++)
            {
                int a = y0 + (y1 - y0) * i / count + 6, e = y0 + (y1 - y0) * (i + 1) / count - 6;
                n = Box(b, n, BAR, mat, x - 5, a, z0, x + 14, e, z1);
                int at = i % 2 == 0 ? e - 45 : a + 45, mid = middle ? (z0 + z1) / 2 : z1 - 150;
                n = Rod(b, n, CHROME, x + 32, at, mid - 90, x + 32, at, mid + 90, 18);
            }
            return n;
        }

        static int TableLamp(int[] b, int n, int x, int y, int z, int top)
        {
            int h = top - z;
            n = Box(b, n, BALL, FABRIC, x - 65, y - 65, z, x + 65, y + 65, z + h * 45 / 100);
            n = Rod(b, n, BRASS, x, y, z + h * 40 / 100, x, y, z + h * 65 / 100, 24);
            return Box(b, n, TAPER, GLOW, x - 130, y - 130, z + h * 55 / 100, x + 130, y + 130, top);
        }

        // Head at the back. Headboard and pillows stand higher than the record says: its height is the bedding.
        static int Bed(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            n = Box(b, n, SOFT, WALNUT, -D, -W, 60, -D + 70, W, h * 17 / 10);
            n = Box(b, n, BAR, WALNUT, -D + 60, -W, 120, D, W, h * 5 / 10);
            n = Legs(b, n, WALNUT, -D + 60, -W + 50, D - 60, W - 50, 130, 60);
            n = Box(b, n, SOFT, LINEN, -D + 65, -W + 20, h * 45 / 100, D - 20, W - 20, h * 85 / 100);
            n = Box(b, n, SOFT, BLANKET, -D + d * 36 / 100, -W + 2, h * 42 / 100, D - 8, W - 2, h * 91 / 100);
            n = Box(b, n, SOFT, LINEN, -D + d * 31 / 100, -W + 1, h * 60 / 100, -D + d * 42 / 100, W - 1, h * 94 / 100);
            n = Box(b, n, SOFT, CUSHION, D - d * 26 / 100, -W, h * 44 / 100, D - d * 12 / 100, W, h * 93 / 100);
            int pillows = w < 1250 ? 1 : 2;
            for (int i = 0; i < pillows; i++)
            {
                int a = -W + w * i / pillows + 50, e = -W + w * (i + 1) / pillows - 50;
                n = Box(b, n, SOFT, WHITE, -D + 85, a, h * 80 / 100, -D + 85 + d * 19 / 100, e, h * 108 / 100);
            }
            return n;
        }

        // Two drawers with a lamp on top; the lamp takes the upper part of the height.
        static int Nightstand(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, top = h * 56 / 100;
            n = Box(b, n, BAR, WALNUT, -D, -W, 80, D - 14, W, top);
            n = Legs(b, n, WALNUT, -D + 40, -W + 40, D - 50, W - 40, 90, 36);
            for (int i = 0; i < 2; i++)
            {
                int z0 = 95 + (top - 110) * i / 2, z1 = 85 + (top - 110) * (i + 1) / 2, z = (z0 + z1) / 2;
                n = Box(b, n, BAR, WOOD, D - 16, -W + 15, z0, D, W - 15, z1);
                n = Box(b, n, BALL, BRASS, D - 4, -17, z - 17, D + 30, 17, z + 17);
            }
            return TableLamp(b, n, -20, 0, top, h);
        }

        static int Wardrobe(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, count = HBGrid.Round(w / 500.0);
            if (count < 2) count = 2;
            n = Box(b, n, BAR, SHADOW, -D, -W + 20, 0, D - 60, W - 20, 90);
            n = Box(b, n, BAR, WALNUT, -D, -W, 80, D - 24, W, h - 50);
            n = Box(b, n, BAR, WALNUT, -D, -W, h - 60, D + 15, W, h);
            n = Fronts(b, n, WOOD, D - 20, -W + 10, W - 10, 100, h - 75, count, true);
            for (int i = 0; i < count; i++) // sunk panels in each door
            {
                int a = -W + w * i / count + 85, e = -W + w * (i + 1) / count - 85;
                n = Box(b, n, BAR, WALNUT, D - 10, a, h * 56 / 100, D - 2, e, h - 170);
                n = Box(b, n, BAR, WALNUT, D - 10, a, 190, D - 2, e, h * 36 / 100);
            }
            return n;
        }

        // The person sits at the back of a desk and looks over it: chair behind, screen turned to the chair, closed front.
        static int Desk(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            n = Box(b, n, BAR, WOOD, -D, -W, h - 36, D, W, h);
            n = Box(b, n, BAR, WALNUT, D - 50, -W + 40, h * 25 / 100, D - 30, W - 40, h - 36);
            n = Box(b, n, BAR, WALNUT, -D + 40, W - 420, 60, D - 50, W - 30, h - 36); // drawers
            for (int i = 0; i < 3; i++)
            {
                int z = 80 + (h - 130) * i / 3, u = 80 + (h - 130) * (i + 1) / 3 - 12;
                n = Box(b, n, BAR, WOOD, -D + 26, W - 410, z, -D + 40, W - 40, u);
                n = Rod(b, n, CHROME, -D + 14, W - 290, (z + u) / 2, -D + 14, W - 160, (z + u) / 2, 16);
            }
            n = Rod(b, n, BLACK, -D + 50, -W + 50, 0, -D + 50, -W + 50, h - 36, 44);
            n = Rod(b, n, BLACK, D - 50, -W + 50, 0, D - 50, -W + 50, h - 36, 44);
            // screen, keyboard, lamp
            n = Box(b, n, OVAL, BLACK, D / 3 - 90, -120, h, D / 3 + 90, 120, h + 12);
            n = Box(b, n, BAR, BLACK, D / 3, -25, h, D / 3 + 24, 25, h + 200);
            n = Box(b, n, BAR, BLACK, D / 3 - 15, -300, h + 110, D / 3 + 12, 300, h + 460);
            n = Box(b, n, BAR, WATER, D / 3 - 19, -284, h + 126, D / 3 - 13, 284, h + 444);
            n = Box(b, n, BAR, SHADOW, -D / 2 - 70, -210, h, -D / 2 + 60, 210, h + 18);
            n = TableLamp(b, n, D / 4, W - 160, h, h + 380);
            // office chair, half under the top
            int c = -D - 190;
            n = Rod(b, n, BLACK, c - 230, 0, 45, c + 230, 0, 45, 44);
            n = Rod(b, n, BLACK, c, -230, 45, c, 230, 45, 44);
            n = Rod(b, n, CHROME, c, 0, 45, c, 0, 430, 50);
            n = Box(b, n, SOFT, FABRIC, c - 230, -235, 420, c + 230, 235, 500);
            n = Rod(b, n, BLACK, c - 240, 0, 440, c - 265, 0, 700, 44);
            return Box(b, n, SOFT, FABRIC, c - 290, -220, 580, c - 225, 220, 1050);
        }

        static int Bookshelf(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, shelves = HBGrid.Round(h / 370.0);
            if (shelves < 2) shelves = 2;
            n = Box(b, n, BAR, WALNUT, -D, -W, 0, -D + 18, W, h);
            n = Box(b, n, BAR, WOOD, -D, -W, 0, D, -W + 28, h);
            n = Box(b, n, BAR, WOOD, -D, W - 28, 0, D, W, h);
            for (int i = 0; i <= shelves; i++)
            {
                int z = i == shelves ? h - 28 : 60 + (h - 60) * i / shelves;
                n = Box(b, n, BAR, WOOD, -D, -W + 20, z, D - 4, W - 20, z + 28);
                if (i == shelves) break;
                // rows of books, a different run on every shelf, with a gap or a vase
                int y = -W + 40, tall = (h - 60) / shelves - 45, k = 0;
                while (y < W - 150 && k < 6)
                {
                    int run = 60 + (i * 53 + k * 37) % 90, c = (i * 2 + k) % 5;
                    int mat = c == 0 ? BOOK : c == 1 ? FABRIC : c == 2 ? CUSHION : c == 3 ? LINEN : BLANKET;
                    n = Box(b, n, BAR, mat, -D + 20, y, z + 28, D - 50 - (k * 23 + i * 11) % 40, y + run, z + 28 + tall * (72 + (i * 7 + k * 11) % 24) / 100);
                    y += run + 6; k++;
                }
                if (i % 2 == 1 && y < W - 160) n = Box(b, n, BALL, POT, -60, W - 170, z + 28, 70, W - 40, z + 160);
            }
            return n;
        }

        static int Sofa(int[] b, int w, int d, int h, int seats)
        {
            int W = w / 2, D = d / 2, arm = 170, seat = h * 54 / 100, n = 0;
            n = Legs(b, n, WALNUT, -D + 70, -W + 70, D - 70, W - 70, 110, 50);
            n = Box(b, n, BAR, FABRIC, -D + 20, -W + 20, 100, D - 40, W - 20, seat - 130);
            n = Box(b, n, SOFT, FABRIC, -D, -W + 40, 100, -D + 230, W - 40, h);
            n = Box(b, n, SOFT, FABRIC, -D + 10, -W, 90, D - 20, -W + arm, h * 76 / 100);
            n = Box(b, n, SOFT, FABRIC, -D + 10, W - arm, 90, D - 20, W, h * 76 / 100);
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

        // Chairs along both long sides when there is room for them, tucked in.
        static int Table(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            n = Box(b, n, BAR, WOOD, -D, -W, h - 40, D, W, h);
            n = Box(b, n, BAR, WALNUT, -D + 70, -W + 70, h - 120, D - 70, W - 70, h - 39);
            n = Legs(b, n, WALNUT, -D + 80, -W + 80, D - 80, W - 80, h - 45, 75);
            // a runner and a bowl of fruit
            n = Box(b, n, BAR, CREAM, -D + d / 3, -W, h, D - d / 3, W, h + 4);
            n = Box(b, n, OVAL, FABRIC, -130, -130, h, 130, 130, h + 60);
            n = Box(b, n, BALL, HOT, -70, -90, h + 30, 30, 10, h + 130);
            n = Box(b, n, BALL, CUSHION, -30, -10, h + 30, 70, 90, h + 130);
            n = Box(b, n, BALL, LEAF2, -90, 0, h + 30, 0, 90, h + 120);
            if (d < 700 || h < 600) return n;
            int chairs = (w - 100) / 560;
            if (chairs > 5) chairs = 5;
            for (int i = 0; i < chairs; i++)
            {
                int y = -W + w * (i * 2 + 1) / (chairs * 2);
                n = ChairAt(b, n, -D - 60, y, 1, 900);
                n = ChairAt(b, n, D + 60, y, -1, 900);
            }
            return n;
        }

        static int CoffeeTable(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            n = Box(b, n, BAR, WALNUT, -D, -W, h - 40, D, W, h);
            n = Box(b, n, BAR, WOOD, -D + 50, -W + 50, h / 3 - 12, D - 50, W - 50, h / 3 + 12);
            n = Legs(b, n, BLACK, -D + 45, -W + 50, D - 45, W - 50, h - 40, 36);
            n = Box(b, n, BAR, BOOK, -90, -W / 2 - 110, h, 80, -W / 2 + 110, h + 30);
            n = Box(b, n, BAR, CREAM, -80, -W / 2 - 100, h + 30, 70, -W / 2 + 90, h + 55);
            n = Box(b, n, TAPER, FABRIC, -55, W / 2 - 55, h, 55, W / 2 + 55, h + 130);
            return Box(b, n, BALL, LEAF, -100, W / 2 - 100, h + 100, 100, W / 2 + 100, h + 270);
        }

        static int Television(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, low = 480 < h / 2 ? 480 : h / 2;
            n = Legs(b, n, BLACK, -D + 50, -W + 60, D - 60, W - 60, 110, 36);
            n = Box(b, n, BAR, WALNUT, -D, -W, 100, D - 18, W, low);
            n = Fronts(b, n, WOOD, D - 18, -W + 10, W - 10, 115, low - 30, 3, true);
            int half = W * 88 / 100;
            n = Box(b, n, BAR, BLACK, -70, -half / 2, low, 70, half / 2, low + 16);
            n = Box(b, n, BAR, BLACK, -20, -50, low, 5, 50, low + 90);
            n = Box(b, n, BAR, BLACK, -25, -half, low + 60, 15, half, h);
            // a picture: sky, hill, sun
            int z0 = low + 80, z1 = h - 20, side = half - 20;
            n = Box(b, n, BAR, WATER, 10, -side, z0, 19, side, z1);
            n = Box(b, n, BAR, LEAF2, 10, -side, z0, 22, side, z0 + (z1 - z0) * 30 / 100);
            return Rod(b, n, GLOW, 10, side / 2, z0 + (z1 - z0) * 68 / 100, 22, side / 2, z0 + (z1 - z0) * 68 / 100, (z1 - z0) * 26 / 100);
        }

        static int FloorLamp(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            n = Box(b, n, OVAL, BLACK, -D * 7 / 10, -W * 7 / 10, 0, D * 7 / 10, W * 7 / 10, 28);
            n = Rod(b, n, BRASS, 0, 0, 20, 0, 0, h - 250, 30);
            return Box(b, n, TAPER, GLOW, -D, -W, h - 330, D, W, h);
        }

        static int Plant(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, pot = h * 26 / 100, r = W * 65 / 100;
            n = Box(b, n, OVAL, POT, -r * 8 / 10, -r * 8 / 10, 0, r * 8 / 10, r * 8 / 10, pot * 8 / 10);
            n = Box(b, n, OVAL, POT, -r, -r, pot * 75 / 100, r, r, pot);
            n = Box(b, n, OVAL, WALNUT, -r + 20, -r + 20, pot - 10, r - 20, r - 20, pot + 6);
            n = Rod(b, n, WALNUT, 0, 0, pot, 10, 15, h * 60 / 100, 34);
            n = Rod(b, n, WALNUT, 0, 0, h * 38 / 100, -D / 2, W / 2, h * 60 / 100, 22);
            n = Box(b, n, BALL, LEAF, -D * 7 / 10, -W * 8 / 10, h * 60 / 100, D * 9 / 10, W * 6 / 10, h);
            n = Box(b, n, BALL, LEAF2, -D, -W / 5, h * 50 / 100, D / 3, W, h * 80 / 100);
            n = Box(b, n, BALL, LEAF2, -D / 5, -W, h * 46 / 100, D, W / 8, h * 74 / 100);
            return Box(b, n, BALL, LEAF, -D * 8 / 10, -W * 8 / 10, h * 40 / 100, D / 6, 0, h * 64 / 100);
        }

        static int Rug(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            n = Box(b, n, BAR, RUG, -D, -W, 0, D, W, h);
            n = Box(b, n, BAR, CREAM, -D + 110, -W + 110, 0, D - 110, W - 110, h + 3);
            n = Box(b, n, BAR, RUG, -D + 160, -W + 160, 0, D - 160, W - 160, h + 6);
            return Box(b, n, OVAL, CREAM, -D / 2, -W / 2, 0, D / 2, W / 2, h + 9);
        }
    }
}
