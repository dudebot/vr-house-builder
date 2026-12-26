namespace HouseBuilder
{
    /// The shape of beds, tables, storage and decoration, as solids in the piece's own frame; see HBProps for the frame.
    /// Sizes follow the record, so a longer table gets more chairs. Backs are plain and stand at -x, fronts
    /// carry the doors and handles at +x. Seats are in HBSeats, kitchen and bath in HBFixtures, the rest in HBMachines.
    /// The looks are numbered as in HBCatalog.StyleName.
    public static class HBFurniture
    {
        const int BAR = HBGeom.BAR, OVAL = HBProps.OVAL, SOFT = HBProps.SOFT, BALL = HBProps.BALL, TAPER = HBProps.TAPER;
        const int WOOD = HBProps.P_WOOD, WALNUT = HBProps.P_WALNUT, WHITE = HBProps.P_WHITE, BLACK = HBProps.P_BLACK, CHROME = HBProps.P_CHROME,
            FABRIC = HBProps.P_FABRIC, CUSHION = HBProps.P_CUSHION, LINEN = HBProps.P_LINEN, BLANKET = HBProps.P_BLANKET, WATER = HBProps.P_WATER,
            GLOW = HBProps.P_GLOW, LEAF = HBProps.P_LEAF, LEAF2 = HBProps.P_LEAF2, POT = HBProps.P_POT, HOT = HBProps.P_HOT, RUG = HBProps.P_RUG, CREAM = HBProps.P_RUG2,
            BRASS = HBProps.P_BRASS, SHADOW = HBProps.P_SHADOW, BOOK = HBProps.P_BOOK, GREY = HBProps.P_GREY, GLASS = HBGeom.M_GLASS, SCREEN = HBProps.P_SCREEN, PANEL = HBProps.P_PANEL, MIRROR = HBProps.P_MIRROR, STEEL = HBProps.P_STEEL;

        static int Box(int[] b, int n, int shape, int mat, int x0, int y0, int z0, int x1, int y1, int z1) { return HBProps.Box(b, n, shape, mat, x0, y0, z0, x1, y1, z1); }
        static int Rod(int[] b, int n, int mat, int x0, int y0, int z0, int x1, int y1, int z1, int thick) { return HBProps.Rod(b, n, mat, x0, y0, z0, x1, y1, z1, thick); }
        static int Twin(int[] b, int n, int shape, int mat, int x0, int y0, int z0, int x1, int y1, int z1) { return HBProps.Twin(b, n, shape, mat, x0, y0, z0, x1, y1, z1); }

        /// w, d, h: width, depth, height in mm. Returns how many solids.
        public static int Parts(int type, int look, int w, int d, int h, int[] b)
        {
            switch (type)
            {
                case HBSchema.FU_BED: return look == 4 ? Daybed(b, w, d, h) : Bed(b, look, w, d, h);
                case HBSchema.FU_BUNK_BED: return Bunk(b, look, w, d, h);
                case HBSchema.FU_CRIB: return Crib(b, look, w, d, h);
                case HBSchema.FU_DESK: return look == 0 ? Desk(b, w, d, h) : OtherDesk(b, look, w, d, h);
                case HBSchema.FU_TABLE: return look == 0 ? Table(b, w, d, h) : OtherTable(b, look, w, d, h);
                case HBSchema.FU_WARDROBE: return look == 0 ? Wardrobe(b, w, d, h) : OtherWardrobe(b, look, w, d, h);
                case HBSchema.FU_DRESSER: return Dresser(b, look, w, d, h);
                case HBSchema.FU_NIGHTSTAND: return look == 0 ? Nightstand(b, w, d, h) : OtherNightstand(b, look, w, d, h);
                case HBSchema.FU_BOOKSHELF: return look == 1 ? LadderShelf(b, w, d, h) : look == 2 ? Cubes(b, w, d, h) : Bookshelf(b, w, d, h, look == 3);
                case HBSchema.FU_COFFEE_TABLE: return look == 0 ? CoffeeTable(b, w, d, h) : OtherCoffeeTable(b, look, w, d, h);
                case HBSchema.FU_CONSOLE: return Console(b, look, w, d, h);
                case HBSchema.FU_COAT_RACK: return CoatRack(b, look, w, d, h);
                case HBSchema.FU_TV: return look == 0 ? Television(b, w, d, h) : Screen(b, 0, -d / 2, w, 0, h);
                case HBSchema.FU_LAMP: return look == 0 ? FloorLamp(b, w, d, h) : OtherLamp(b, look, w, d, h);
                case HBSchema.FU_PLANT: return look == 0 ? Plant(b, w, d, h) : OtherPlant(b, look, w, d, h);
                case HBSchema.FU_RUG: return look == 0 ? Rug(b, w, d, h) : OtherRug(b, look, w, d, h);
                case HBSchema.FU_MIRROR: return Mirror(b, look, w, d, h);
                case HBSchema.FU_SOFA: case HBSchema.FU_ARMCHAIR: case HBSchema.FU_SECTIONAL: case HBSchema.FU_CHAIR: case HBSchema.FU_OFFICE_CHAIR: case HBSchema.FU_STOOL: case HBSchema.FU_BENCH: case HBSchema.FU_OTTOMAN:
                    return HBSeats.Parts(type, look, w, d, h, b);
                default: return HBFixtures.Parts(type, look, w, d, h, b);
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
        public static int ChairAt(int[] b, int n, int x, int y, int dir, int height)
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

        // Mattress, blanket turned down over it, throw and pillows, head at x0. z0 to z1: the mattress.
        static int Bedding(int[] b, int n, int x0, int x1, int W, int z0, int z1, int blanket)
        {
            int d = x1 - x0, t = z1 - z0;
            n = Box(b, n, SOFT, LINEN, x0, -W + 18, z0, x1 - 12, W - 18, z1);
            n = Box(b, n, SOFT, blanket, x0 + d * 34 / 100, -W, z0 - t / 10, x1, W, z1 + t * 15 / 100);
            n = Box(b, n, SOFT, LINEN, x0 + d * 29 / 100, -W - 1, z0 + t * 35 / 100, x0 + d * 41 / 100, W + 1, z1 + t * 23 / 100);
            n = Box(b, n, SOFT, CUSHION, x1 - d * 25 / 100, -W - 2, z0 - t * 5 / 100, x1 - d * 11 / 100, W + 2, z1 + t * 20 / 100);
            int pillows = W < 620 ? 1 : 2;
            for (int i = 0; i < pillows; i++)
            {
                int a = -W + W * 2 * i / pillows + 50, e = -W + W * 2 * (i + 1) / pillows - 50;
                n = Box(b, n, SOFT, WHITE, x0 + 15, a, z1 - t * 12 / 100, x0 + 15 + d * 19 / 100, e, z1 + t * 57 / 100);
            }
            return n;
        }

        // Head at the back. Headboard and pillows stand higher than the record says: its height is the bedding.
        static int Bed(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, low = h * 45 / 100, high = h * 85 / 100;
            if (look == 1)
            {
                // padded all round, the headboard in upright rolls
                int rolls = w / 230;
                for (int i = 0; i < rolls; i++) n = Box(b, n, SOFT, GREY, -D, -W + w * i / rolls, 60, -D + 130, -W + w * (i + 1) / rolls, h * 2);
                n = Box(b, n, SOFT, GREY, -D + 60, -W, 70, D, W, h * 55 / 100);
                n = Legs(b, n, BLACK, -D + 60, -W + 60, D - 60, W - 60, 90, 50);
                return Bedding(b, n, -D + 120, D - 45, W - 45, low, high, FABRIC);
            }
            if (look == 2)
            {
                int top = 2050;
                for (int k = -1; k <= 1; k += 2)
                {
                    int x = k * (D - 40);
                    n = Twin(b, n, BAR, WALNUT, x - 40, W - 80, 0, x + 40, W, top);
                    n = Twin(b, n, BALL, WALNUT, x - 48, W - 88, top - 20, x + 48, W + 8, top + 90);
                    n = Box(b, n, BAR, WALNUT, x - 25, -W + 50, top - 90, x + 25, W - 50, top - 30);
                }
                n = Twin(b, n, BAR, WALNUT, -D + 50, W - 65, top - 90, D - 50, W - 15, top - 30);
                n = Box(b, n, BAR, WALNUT, -D + 10, -W + 60, low, -D + 60, W - 60, h * 18 / 10);
                n = Box(b, n, BAR, WOOD, -D + 58, -W + 180, h, -D + 68, W - 180, h * 165 / 100);
                n = Box(b, n, BAR, WALNUT, -D + 20, -W + 20, h * 25 / 100, D - 20, W - 20, h * 5 / 10);
                n = Twin(b, n, SOFT, LINEN, -D + 20, W - 100, 500, -D + 260, W - 10, top - 60); // curtains tied at the head
                return Bedding(b, n, -D + 65, D - 70, W - 85, low, high, BOOK);
            }
            if (look == 3)
            {
                n = Box(b, n, BAR, WOOD, -D, -W, 0, -D + 240, W, h * 17 / 10); // bookcase headboard
                n = Twin(b, n, BAR, SHADOW, -D + 120, 40, h * 115 / 100, -D + 246, W - 40, h * 160 / 100);
                n = Box(b, n, BAR, BOOK, -D + 130, -W + 100, h * 115 / 100, -D + 252, -W + 260, h * 145 / 100);
                n = Box(b, n, BAR, WHITE, -D + 240, -W, 40, D, W, h * 5 / 10);
                for (int i = 0; i < 2; i++)
                {
                    int a = -D + 260 + (d - 280) * i / 2 + 15, e = -D + 260 + (d - 280) * (i + 1) / 2 - 15, m = (a + e) / 2;
                    n = Twin(b, n, BAR, PANEL, a, W - 10, 70, e, W + 6, h * 45 / 100);
                    n = Twin(b, n, BAR, CHROME, m - 90, W, h * 25 / 100, m + 90, W + 24, h * 25 / 100 + 18);
                }
                n = Twin(b, n, BAR, PANEL, D - 10, 15, 70, D + 6, W - 15, h * 45 / 100);
                n = Twin(b, n, BAR, CHROME, D, W / 2 - 90, h * 25 / 100, D + 24, W / 2 + 90, h * 25 / 100 + 18);
                return Bedding(b, n, -D + 245, D - 5, W - 5, low, high, BLANKET);
            }
            if (look == 5)
            {
                for (int k = -1; k <= 1; k += 2)
                {
                    int x = k * (D - 22), top = k < 0 ? h * 2 : h * 12 / 10;
                    n = Rod(b, n, BLACK, x, -W + 22, 0, x, -W + 22, top, 40);
                    n = Rod(b, n, BLACK, x, W - 22, 0, x, W - 22, top, 40);
                    n = Rod(b, n, BLACK, x, -W + 22, top - 20, x, W - 22, top - 20, 40);
                    n = Rod(b, n, BLACK, x, -W + 22, h * 6 / 10, x, W - 22, h * 6 / 10, 30);
                    n = Twin(b, n, BALL, BRASS, x - 34, W - 56, top - 10, x + 34, W + 12, top + 58);
                    for (int i = 1; i < 6; i++) n = Rod(b, n, BLACK, x, -W + w * i / 6, h * 6 / 10, x, -W + w * i / 6, top - 20, 20);
                }
                n = Twin(b, n, BAR, BLACK, -D + 20, W - 45, h * 35 / 100, D - 20, W - 15, h * 45 / 100);
                return Bedding(b, n, -D + 55, D - 55, W - 25, low, high, HBProps.P_DENIM);
            }
            n = Box(b, n, SOFT, WALNUT, -D, -W, 60, -D + 70, W, h * 17 / 10);
            n = Box(b, n, BAR, WALNUT, -D + 60, -W, 120, D, W, h * 5 / 10);
            n = Legs(b, n, WALNUT, -D + 60, -W + 50, D - 60, W - 50, 130, 60);
            return Bedding(b, n, -D + 65, D - 8, W - 2, low, high, BLANKET);
        }

        // Stands with its long side to the wall: arms at both ends, cushions along the back.
        static int Daybed(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, top = h * 80 / 100, cushions = w / 560;
            n = Twin(b, n, BAR, WHITE, -D, W - 45, 0, D, W, h * 16 / 10);
            n = Box(b, n, BAR, WHITE, -D, -W, 0, -D + 40, W, h * 16 / 10);
            n = Twin(b, n, SOFT, WHITE, -D - 5, W - 55, h * 155 / 100, D + 5, W + 6, h * 168 / 100);
            n = Box(b, n, BAR, WHITE, -D, -W, 100, D - 10, W, h * 45 / 100);
            n = Twin(b, n, BAR, PANEL, D - 15, 20, 120, D + 2, W - 60, h * 40 / 100); // trundle drawers
            n = Twin(b, n, BALL, BRASS, D - 5, W / 2 - 18, h * 24 / 100, D + 28, W / 2 + 18, h * 24 / 100 + 36);
            n = Box(b, n, SOFT, LINEN, -D + 40, -W + 45, h * 42 / 100, D - 5, W - 45, top);
            n = Box(b, n, SOFT, GREY, -D + d * 45 / 100, -W + 44, h * 40 / 100, D + 2, W - 44, top + 15);
            for (int i = 0; i < cushions; i++)
            {
                int a = -W + 60 + (w - 120) * i / cushions + 10, e = -W + 60 + (w - 120) * (i + 1) / cushions - 10;
                n = Box(b, n, SOFT, i % 2 == 0 ? CUSHION : FABRIC, -D + 45, a, top, -D + 230, e, top + 420);
            }
            return n;
        }

        // Two beds on four posts with a ladder at the foot, or one up high over a desk.
        static int Bunk(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, up = look == 0 ? h * 72 / 100 : h * 76 / 100, thick = 150;
            for (int k = -1; k <= 1; k += 2) n = Twin(b, n, BAR, WOOD, k * (D - 35) - 35, W - 70, 0, k * (D - 35) + 35, W, h);
            for (int layer = look == 0 ? 0 : 1; layer < 2; layer++)
            {
                int z = layer == 0 ? h * 20 / 100 : up;
                n = Twin(b, n, BAR, WOOD, -D + 60, W - 50, z - 60, D - 60, W - 15, z + 70);
                n = Box(b, n, BAR, WOOD, -D + 20, -W + 30, z - 40, D - 20, W - 30, z);
                n = Box(b, n, SOFT, LINEN, -D + 75, -W + 45, z, D - 75, W - 45, z + thick);
                n = Box(b, n, SOFT, layer == 0 ? BLANKET : HOT, -D + d * 38 / 100, -W + 42, z, D - 72, W - 42, z + thick + 20);
                n = Box(b, n, SOFT, WHITE, -D + 85, -W + 120, z + thick - 20, -D + 85 + 330, W - 120, z + thick + 90);
            }
            // guard rails round the upper bed, open at the ladder
            n = Twin(b, n, BAR, WOOD, -D + 60, W - 45, h - 70, D - 60, W - 20, h - 10);
            n = Box(b, n, BAR, WOOD, -D + 10, -W + 60, h - 90, -D + 45, W - 60, h - 10);
            n = Box(b, n, BAR, WOOD, D - 45, -W + 60, h - 90, D - 10, 0, h - 10);
            // ladder on the foot end
            n = Rod(b, n, WALNUT, D + 5, 40, 0, D + 5, 40, h, 40);
            n = Rod(b, n, WALNUT, D + 5, W - 90, 0, D + 5, W - 90, h, 40);
            for (int i = 1; i < 6; i++) n = Rod(b, n, WALNUT, D + 5, 40, h * i / 7, D + 5, W - 90, h * i / 7, 34);
            if (look == 0) return n;
            n = Box(b, n, BAR, WHITE, -D + 60, -W + 40, 700, D * 35 / 100, W * 20 / 100, 735);
            n = Rod(b, n, BLACK, D * 30 / 100, W * 14 / 100, 0, D * 30 / 100, W * 14 / 100, 700, 40);
            n = Box(b, n, BAR, BLACK, -D * 45 / 100 - 200, -W + 70, 780, -D * 45 / 100 + 200, -W + 95, 1050);
            n = Box(b, n, BAR, WATER, -D * 45 / 100 - 185, -W + 94, 795, -D * 45 / 100 + 185, -W + 99, 1035);
            n = Box(b, n, OVAL, FABRIC, -D * 45 / 100 - 180, W * 35 / 100, 400, -D * 45 / 100 + 180, W * 35 / 100 + 330, 460);
            return Rod(b, n, CHROME, -D * 45 / 100, W * 35 / 100 + 165, 0, -D * 45 / 100, W * 35 / 100 + 165, 400, 50);
        }

        // A mattress in a cage of bars, or a small bed with half a rail.
        static int Crib(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            if (look == 1)
            {
                n = Box(b, n, SOFT, WHITE, -D, -W, 0, -D + 50, W, h);
                n = Box(b, n, SOFT, WHITE, D - 50, -W, 0, D, W, h * 65 / 100);
                n = Twin(b, n, BAR, WHITE, -D + 40, W - 35, 110, D - 40, W, h * 40 / 100);
                n = Twin(b, n, BAR, WHITE, -D + 40, W - 32, h * 58 / 100, 0, W - 4, h * 68 / 100);
                n = Twin(b, n, BAR, WHITE, -30, W - 32, h * 35 / 100, 0, W - 4, h * 60 / 100);
                n = Bedding(b, n, -D + 55, D - 55, W - 40, h * 28 / 100, h * 48 / 100, CUSHION);
                return Box(b, n, BALL, HBProps.P_LEATHER, -D + 330, -W + 90, h * 48 / 100, -D + 480, -W + 220, h * 48 / 100 + 130); // teddy
            }
            for (int k = -1; k <= 1; k += 2)
            {
                n = Twin(b, n, BAR, WHITE, k * (D - 22) - 22, W - 44, 0, k * (D - 22) + 22, W, h);
                n = Box(b, n, BAR, WHITE, k * (D - 22) - 15, -W + 44, 300, k * (D - 22) + 15, W - 44, 350);
                n = Box(b, n, SOFT, WHITE, k * (D - 22) - 18, -W + 30, h - 60, k * (D - 22) + 18, W - 30, h);
                n = Box(b, n, BAR, PANEL, k * (D - 22) - 8, -W + 44, 340, k * (D - 22) + 8, W - 44, h - 50);
            }
            n = Twin(b, n, BAR, WHITE, -D + 44, W - 36, h - 50, D - 44, W - 8, h - 8);
            n = Twin(b, n, BAR, WHITE, -D + 44, W - 36, 300, D - 44, W - 8, 345);
            int bars = d / 170;
            for (int i = 1; i < bars; i++) n = Twin(b, n, BAR, WHITE, -D + d * i / bars - 9, W - 31, 340, -D + d * i / bars + 9, W - 13, h - 45);
            n = Box(b, n, SOFT, LINEN, -D + 45, -W + 45, 350, D - 45, W - 45, 480);
            n = Box(b, n, SOFT, HBProps.P_BLANKET, 0, -W + 50, 400, D - 50, W - 50, 500);
            // a mobile over the head end
            n = Rod(b, n, WHITE, -D + 22, 0, h - 10, -D + 22, 0, h + 330, 22);
            n = Rod(b, n, WHITE, -D + 22, 0, h + 325, -D + 300, 0, h + 325, 18);
            n = Box(b, n, BALL, CUSHION, -D + 210, -110, h + 170, -D + 280, -40, h + 240);
            n = Box(b, n, BALL, HOT, -D + 330, -30, h + 140, -D + 400, 40, h + 210);
            return Box(b, n, BALL, LEAF2, -D + 210, 60, h + 190, -D + 280, 130, h + 260);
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

        static int OtherNightstand(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, top = h * 56 / 100;
            if (look == 2)
            {
                n = Box(b, n, OVAL, WHITE, -D, -W, top - 40, D, W, top);
                n = Box(b, n, OVAL, WOOD, -D + 40, -W + 40, top * 45 / 100, D - 40, W - 40, top - 38);
                n = Box(b, n, BALL, BRASS, D - 55, -16, top * 72 / 100 - 16, D - 20, 16, top * 72 / 100 + 16);
                n = Legs(b, n, WOOD, -D * 6 / 10, -W * 6 / 10, D * 6 / 10, W * 6 / 10, top * 46 / 100, 36);
                return TableLamp(b, n, -20, 0, top, h);
            }
            n = Box(b, n, BAR, WOOD, -D, -W, top - 35, D, W, top);
            n = Box(b, n, BAR, WOOD, -D + 20, -W + 10, top * 35 / 100, D - 20, W - 10, top * 35 / 100 + 25);
            n = Legs(b, n, BLACK, -D + 20, -W + 20, D - 20, W - 20, top - 30, 28);
            n = Box(b, n, BAR, BOOK, -D + 70, -W + 60, top * 35 / 100 + 25, D - 70, W - 120, top * 35 / 100 + 60);
            n = Box(b, n, BAR, BLANKET, -D + 80, -W + 80, top * 35 / 100 + 60, D - 90, W - 140, top * 35 / 100 + 90);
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

        static int OtherWardrobe(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            if (look == 1)
            {
                n = Box(b, n, BAR, WHITE, -D, -W, 0, D - 60, W, h);
                n = Box(b, n, BAR, CHROME, D - 60, -W, h - 50, D, W, h);
                n = Box(b, n, BAR, CHROME, D - 60, -W, 0, D, W, 45);
                int doors = w > 1900 ? 3 : 2;
                for (int i = 0; i < doors; i++)
                {
                    int a = -W + w * i / doors, e = -W + w * (i + 1) / doors, x = i % 2 == 0 ? D - 34 : D - 58;
                    n = Box(b, n, BAR, CHROME, x, a, 45, x + 22, e, h - 50);
                    n = Box(b, n, BAR, i == 1 && doors == 3 ? WOOD : MIRROR, x + 18, a + 30, 80, x + 28, e - 30, h - 85);
                }
                return n;
            }
            if (look == 2)
            {
                // a rail with clothes on it, shoes below
                n = Rod(b, n, BLACK, 0, -W + 30, 0, 0, -W + 30, h - 200, 36);
                n = Rod(b, n, BLACK, 0, W - 30, 0, 0, W - 30, h - 200, 36);
                n = Rod(b, n, BLACK, 0, -W, h - 215, 0, W, h - 215, 36);
                n = Twin(b, n, BAR, BLACK, -D, W - 45, 0, D, W - 15, 35);
                n = Box(b, n, BAR, WOOD, -D + 40, -W + 30, 150, D - 40, W - 30, 180);
                n = Box(b, n, BAR, WOOD, -D + 40, -W, h - 40, D - 40, W, h - 5);
                n = Twin(b, n, BAR, BLACK, -15, W - 45, h - 210, 15, W - 15, h - 35);
                int y = -W + 90, k = 0;
                while (y < W - 130)
                {
                    int thick = 46 + k * 31 % 34, c = k % 6, mat = c == 0 ? FABRIC : c == 1 ? WHITE : c == 2 ? BOOK : c == 3 ? HBProps.P_DENIM : c == 4 ? CREAM : SHADOW, low = c == 2 || c == 5 ? h * 30 / 100 : h * 48 / 100;
                    n = Box(b, n, SOFT, mat, -D + 70, y, low, D - 70, y + thick, h - 240);
                    y += thick + 14 + (k % 4 == 3 ? 60 : 0); k++;
                    if (k > 16) break;
                }
                for (int i = 0; i < 3; i++) n = Box(b, n, SOFT, i == 1 ? HOT : BLACK, -100, -W + w * (i + 1) / 4 - 90, 180, 150, -W + w * (i + 1) / 4 + 60, 260);
                return n;
            }
            // armoire: a crown, a deep drawer, two arched doors, round feet
            n = Legs(b, n, WALNUT, -D + 60, -W + 60, D - 70, W - 60, 110, 90);
            n = Box(b, n, BAR, WALNUT, -D, -W + 25, 100, D - 30, W - 25, h - 110);
            n = Box(b, n, BAR, WOOD, -D, -W + 5, h - 120, D - 5, W - 5, h - 70);
            n = Box(b, n, BAR, WALNUT, -D, -W, h - 75, D, W, h);
            n = Box(b, n, BAR, WOOD, D - 32, -W + 50, 130, D - 10, W - 50, h * 24 / 100);
            n = Twin(b, n, BALL, BRASS, D - 15, W / 2 - 20, h * 14 / 100, D + 25, W / 2 + 20, h * 14 / 100 + 40);
            n = Twin(b, n, BAR, WOOD, D - 32, 5, h * 26 / 100, D - 10, W - 50, h - 135);
            n = Twin(b, n, BAR, WALNUT, D - 12, 70, h * 31 / 100, D - 4, W - 115, h * 78 / 100);
            n = Rod(b, n, WALNUT, D - 12, -W / 2 + 22, h * 78 / 100, D - 4, -W / 2 + 22, h * 78 / 100, W - 185);
            n = Rod(b, n, WALNUT, D - 12, W / 2 - 22, h * 78 / 100, D - 4, W / 2 - 22, h * 78 / 100, W - 185);
            n = Rod(b, n, BRASS, D + 12, -32, h * 50 / 100, D + 12, -32, h * 60 / 100, 20);
            return Rod(b, n, BRASS, D + 12, 32, h * 50 / 100, D + 12, 32, h * 60 / 100, 20);
        }

        // Rows of drawers with knobs; a chest is narrow and tall, a changing table has a padded tray on top.
        static int Dresser(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, rows = HBGrid.Round((h - 130) / 230.0), cols = w > 1100 ? 2 : 1, body = look == 3 ? WHITE : WALNUT, face = look == 3 ? PANEL : WOOD;
            if (rows < 2) rows = 2;
            n = Legs(b, n, body, -D + 50, -W + 50, D - 60, W - 50, 120, 50);
            n = Box(b, n, BAR, body, -D, -W, 100, D - 20, W, h - 30);
            n = Box(b, n, BAR, body, -D, -W - (look == 3 ? 0 : 10), h - 35, D, W + (look == 3 ? 0 : 10), h);
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    int z0 = 115 + (h - 160) * r / rows, z1 = 115 + (h - 160) * (r + 1) / rows - 14, a = -W + 14 + (w - 28) * c / cols + 5, e = -W + 14 + (w - 28) * (c + 1) / cols - 5, m = (a + e) / 2, z = (z0 + z1) / 2;
                    n = Box(b, n, BAR, face, D - 22, a, z0, D - 2, e, z1);
                    if (look == 1) n = Rod(b, n, BLACK, D + 12, m - 90, z, D + 12, m + 90, z, 18);
                    else { int out1 = (e - a) / 4; n = Box(b, n, BALL, BRASS, D - 6, m - out1 - 16, z - 16, D + 26, m - out1 + 16, z + 16); n = Box(b, n, BALL, BRASS, D - 6, m + out1 - 16, z - 16, D + 26, m + out1 + 16, z + 16); }
                }
            if (look == 2)
            {
                // a wide mirror on two arms, stands above the record's height
                n = Twin(b, n, BAR, WALNUT, -D + 10, W * 55 / 100, h, -D + 45, W * 62 / 100, h + 900);
                n = Box(b, n, BAR, WALNUT, -D + 30, -W * 70 / 100, h + 100, -D + 60, W * 70 / 100, h + 950);
                return Box(b, n, BAR, MIRROR, -D + 55, -W * 70 / 100 + 50, h + 150, -D + 66, W * 70 / 100 - 50, h + 900);
            }
            if (look == 3)
            {
                n = Box(b, n, BAR, WHITE, -D, -W, h, -D + 25, W, h + 110);
                n = Twin(b, n, BAR, WHITE, -D, W - 25, h, D, W, h + 110);
                n = Box(b, n, SOFT, HBProps.P_WATER, -D + 30, -W + 30, h, D - 15, W * 45 / 100, h + 75);
                n = Box(b, n, SOFT, WHITE, -D + 60, W * 52 / 100, h, D - 90, W - 50, h + 130);
                return Box(b, n, BALL, CUSHION, -60, -W + 100, h + 60, 60, -W + 220, h + 180);
            }
            if (look == 1) return n;
            n = TableLamp(b, n, 0, -W + 200, h, h + 420);
            return Box(b, n, BAR, BOOK, -90, W / 2 - 130, h, 90, W / 2 + 130, h + 45);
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

        // An office chair behind a desk, looking at it.
        static int DeskChair(int[] b, int n, int c, int y)
        {
            n = Rod(b, n, BLACK, c - 230, y, 45, c + 230, y, 45, 44);
            n = Rod(b, n, BLACK, c, y - 230, 45, c, y + 230, 45, 44);
            n = Rod(b, n, CHROME, c, y, 45, c, y, 430, 50);
            n = Box(b, n, SOFT, FABRIC, c - 230, y - 235, 420, c + 230, y + 235, 500);
            n = Rod(b, n, BLACK, c - 240, y, 440, c - 265, y, 700, 44);
            return Box(b, n, SOFT, FABRIC, c - 290, y - 220, 580, c - 225, y + 220, 1050);
        }

        // A screen on a foot at x, turned to the chair, with a keyboard in front.
        static int Monitor(int[] b, int n, int x, int y, int h)
        {
            n = Box(b, n, OVAL, BLACK, x - 80, y - 110, h, x + 80, y + 110, h + 12);
            n = Box(b, n, BAR, BLACK, x, y - 25, h, x + 24, y + 25, h + 200);
            n = Box(b, n, BAR, BLACK, x - 15, y - 300, h + 110, x + 12, y + 300, h + 460);
            n = Box(b, n, BAR, WATER, x - 19, y - 284, h + 126, x - 13, y + 284, h + 444);
            return Box(b, n, BAR, SHADOW, x - 330, y - 210, h, x - 200, y + 210, h + 18);
        }

        static int OtherDesk(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            if (look == 1)
            {
                // four turned legs, one drawer, a laptop and a cup of pencils
                n = Box(b, n, BAR, WALNUT, -D, -W, h - 30, D, W, h);
                n = Box(b, n, BAR, WALNUT, -D + 50, -W + 50, h - 130, D - 50, W - 50, h - 28);
                n = Legs(b, n, WALNUT, -D + 60, -W + 60, D - 60, W - 60, h - 40, 50);
                n = Box(b, n, BAR, WOOD, -D + 38, -W / 2, h - 120, -D + 52, W / 2, h - 40);
                n = Box(b, n, BALL, BRASS, -D + 14, -16, h - 96, -D + 46, 16, h - 64);
                n = Box(b, n, BAR, STEEL, -120, -170, h, 110, 170, h + 16);
                n = Box(b, n, BAR, STEEL, 105, -170, h + 5, 118, 170, h + 235);
                n = Box(b, n, BAR, WATER, 100, -158, h + 20, 107, 158, h + 225);
                n = Box(b, n, OVAL, POT, D - 160, W - 230, h, D - 80, W - 150, h + 100);
                n = Rod(b, n, CUSHION, D - 120, W - 200, h + 20, D - 105, W - 185, h + 170, 14);
                return ChairAt(b, n, -D - 130, 0, 1, 900);
            }
            if (look == 2)
            {
                // the long part in front, the return along the +y side back to the chair
                int arm = W * 2 * 36 / 100 < 650 ? W * 2 * 36 / 100 : 650, x0 = D - (d * 45 / 100 < 700 ? d * 45 / 100 : 700);
                n = Box(b, n, BAR, WOOD, x0, -W, h - 36, D, W, h);
                n = Box(b, n, BAR, WOOD, -D, W - arm, h - 36, x0 + 1, W, h);
                n = Box(b, n, BAR, WALNUT, D - 45, -W + 30, h * 25 / 100, D - 25, W - 30, h - 36);
                n = Box(b, n, BAR, WALNUT, -D + 30, W - 45, h * 25 / 100, D - 30, W - 25, h - 36);
                n = Box(b, n, BAR, WALNUT, -D + 25, W - arm + 25, 60, -D + 480, W - 45, h - 36);
                for (int i = 0; i < 3; i++) n = Box(b, n, BAR, WOOD, -D + 40, W - arm + 10, 80 + (h - 130) * i / 3, -D + 465, W - arm + 26, 68 + (h - 130) * (i + 1) / 3);
                n = Rod(b, n, BLACK, x0 + 50, -W + 50, 0, x0 + 50, -W + 50, h - 36, 44);
                n = Rod(b, n, BLACK, D - 60, -W + 50, 0, D - 60, -W + 50, h - 36, 44);
                n = Monitor(b, n, D - 170, -W * 30 / 100, h);
                n = TableLamp(b, n, D - 180, W - 180, h, h + 400);
                n = Box(b, n, BAR, LINEN, -D + 200, W - arm + 120, h, -D + 480, W - 160, h + 40);
                return DeskChair(b, n, x0 - 260, -W * 30 / 100);
            }
            // standing: two columns that go up and down
            n = Box(b, n, BAR, WOOD, -D, -W, h - 32, D, W, h);
            n = Twin(b, n, BAR, BLACK, -D + 30, W - 210, 0, D - 30, W - 130, 35);
            n = Twin(b, n, BAR, BLACK, -45, W - 215, 30, 45, W - 125, h * 55 / 100);
            n = Twin(b, n, BAR, STEEL, -32, W - 202, h * 50 / 100, 32, W - 138, h - 60);
            n = Box(b, n, BAR, BLACK, -40, -W + 130, h - 75, 40, W - 130, h - 32);
            n = Box(b, n, BAR, BLACK, -D - 4, W - 330, h - 60, -D + 20, W - 210, h - 34);
            n = Monitor(b, n, D / 3, -W * 45 / 100 - 40 < -350 ? -330 : 0, h);
            if (w > 1250) n = Monitor(b, n, D / 3, 330, h);
            n = Box(b, n, OVAL, HOT, -60, W - 160, h, 20, W - 80, h + 95);
            return Box(b, n, SOFT, SHADOW, -D - 480, -330, 0, -D - 30, 330, 22); // mat to stand on
        }

        static int Bookshelf(int[] b, int w, int d, int h, bool glazed)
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
            if (!glazed) return n;
            // framed glass doors in front, a heavier foot and top
            int doors = w < 600 ? 1 : HBGrid.Round(w / 450.0);
            n = Box(b, n, BAR, WALNUT, -D, -W - 8, 0, D + 12, W + 8, 60);
            n = Box(b, n, BAR, WALNUT, -D, -W - 8, h - 40, D + 12, W + 8, h);
            for (int i = 0; i < doors; i++)
            {
                int a = -W + w * i / doors + 3, e = -W + w * (i + 1) / doors - 3;
                n = Box(b, n, BAR, WALNUT, D - 4, a, 65, D + 12, a + 45, h - 45);
                n = Box(b, n, BAR, WALNUT, D - 4, e - 45, 65, D + 12, e, h - 45);
                n = Box(b, n, BAR, WALNUT, D - 4, a + 45, 65, D + 12, e - 45, 115);
                n = Box(b, n, BAR, WALNUT, D - 4, a + 45, h - 95, D + 12, e - 45, h - 45);
                n = Box(b, n, BAR, GLASS, D, a + 45, 115, D + 6, e - 45, h - 95);
                n = Box(b, n, BALL, BRASS, D + 6, i % 2 == 0 ? e - 34 : a + 10, h / 2, D + 34, i % 2 == 0 ? e - 10 : a + 34, h / 2 + 24);
            }
            return n;
        }

        // Leans on the wall: shelves that get deeper towards the floor.
        static int LadderShelf(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            n = Rod(b, n, WALNUT, D - 25, -W + 20, 0, -D + 25, -W + 20, h, 40);
            n = Rod(b, n, WALNUT, D - 25, W - 20, 0, -D + 25, W - 20, h, 40);
            for (int i = 0; i < 5; i++)
            {
                int z = h * (10 + i * 19) / 100, x = D - 25 - (d - 50) * (10 + i * 19) / 100 + 40;
                n = Box(b, n, BAR, WOOD, -D, -W + 30, z, x, W - 30, z + 26);
                if (i == 1 || i == 3)
                {
                    int run = 0;
                    for (int k = 0; k < 4; k++) { int thick = 34 + (k * 17 + i * 9) % 24; n = Box(b, n, BAR, k % 3 == 0 ? BOOK : k % 3 == 1 ? BLANKET : CUSHION, -D + 10, -W + 60 + run, z + 26, x - 30, -W + 60 + run + thick, z + 26 + 190 + k * 23 % 50); run += thick + 4; }
                }
                else if (i == 0) n = Twin(b, n, SOFT, CREAM, -D + 20, 20, z + 26, x - 20, W - 60, z + 200); // baskets
                else if (i == 2) { n = Box(b, n, TAPER, POT, -D + 40, W - 200, z + 26, -D + 160, W - 80, z + 130); n = Box(b, n, BALL, LEAF, -D + 10, W - 240, z + 110, -D + 190, W - 40, z + 270); }
                else n = Box(b, n, BALL, FABRIC, -D + 15, -60, z + 26, -D + 110, 60, z + 130);
            }
            return n;
        }

        // A grid of square holes, some with boxes.
        static int Cubes(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, cols = HBGrid.Round(w / 370.0), rows = HBGrid.Round(h / 370.0);
            if (cols < 1) cols = 1;
            if (rows < 1) rows = 1;
            n = Box(b, n, BAR, PANEL, -D, -W + 5, 5, -D + 12, W - 5, h - 5);
            for (int i = 0; i <= cols; i++) { int y = -W + (w - 30) * i / cols; n = Box(b, n, BAR, WHITE, -D, y, 0, D, y + 30, h); }
            for (int i = 0; i <= rows; i++) { int z = (h - 30) * i / rows; n = Box(b, n, BAR, WHITE, -D, -W, z, D - 1, W, z + 30); }
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    int y = -W + (w - 30) * c / cols + 30, z = (h - 30) * r / rows + 30, wide = (w - 30) / cols - 30, tall = (h - 30) / rows - 30, k = (r * 5 + c * 3) % 7;
                    if (n > 60) return n;
                    if (k == 0 || k == 3 || k == 6) n = Box(b, n, BAR, k == 0 ? FABRIC : k == 3 ? CUSHION : GREY, -D + 30, y + 8, z, D - 12, y + wide - 8, z + tall * 85 / 100);
                    else if (k == 1 || k == 5) for (int q = 0; q < 3; q++) n = Box(b, n, BAR, q == 0 ? BOOK : q == 1 ? LINEN : BLANKET, -D + 30, y + 10 + q * 52, z, D - 70 - q * 20, y + 56 + q * 52, z + tall * (88 - q * 9) / 100);
                    else if (k == 2) { n = Box(b, n, OVAL, POT, -60, y + wide / 2 - 60, z, 60, y + wide / 2 + 60, z + 90); n = Box(b, n, BALL, LEAF, -95, y + wide / 2 - 95, z + 70, 95, y + wide / 2 + 95, z + tall * 90 / 100); }
                }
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

        static int Fruit(int[] b, int n, int h)
        {
            n = Box(b, n, OVAL, FABRIC, -130, -130, h, 130, 130, h + 60);
            n = Box(b, n, BALL, HOT, -70, -90, h + 30, 30, 10, h + 130);
            n = Box(b, n, BALL, CUSHION, -30, -10, h + 30, 70, 90, h + 130);
            return Box(b, n, BALL, LEAF2, -90, 0, h + 30, 0, 90, h + 120);
        }

        static int OtherTable(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            if (look == 1 || look == 2)
            {
                // round or oval on one foot, chairs all round
                n = Box(b, n, OVAL, look == 1 ? WHITE : WALNUT, -D, -W, h - 36, D, W, h);
                n = Box(b, n, OVAL, WALNUT, -D + 60, -W + 60, h - 60, D - 60, W - 60, h - 34);
                if (look == 1) { n = Box(b, n, TAPER, WALNUT, -D * 45 / 100, -D * 45 / 100, 0, D * 45 / 100, D * 45 / 100, 90); n = Rod(b, n, WALNUT, 0, 0, 40, 0, 0, h - 50, 110); }
                else { n = Twin(b, n, BAR, WALNUT, -D * 60 / 100, W * 45 / 100 - 45, 0, D * 60 / 100, W * 45 / 100 + 45, 60); n = Twin(b, n, BAR, WALNUT, -60, W * 45 / 100 - 40, 50, 60, W * 45 / 100 + 40, h - 50); n = Box(b, n, BAR, WALNUT, -20, -W * 45 / 100, h * 30 / 100, 20, W * 45 / 100, h * 30 / 100 + 90); }
                n = Box(b, n, TAPER, FABRIC, -55, -55, h, 55, 55, h + 170);
                n = Box(b, n, BALL, HOT, -90, -80, h + 140, 60, 70, h + 280);
                if (d < 900) { n = ChairAt(b, n, -D - 60, 0, 1, 900); return ChairAt(b, n, D + 60, 0, -1, 900); }
                int sides = look == 2 ? (w - 300) / 560 : w > 1350 ? 2 : 1;
                for (int i = 0; i < sides; i++)
                {
                    int y = -W * 62 / 100 + W * 124 / 100 * (i * 2 + 1) / (sides * 2);
                    double u = (double)y / W;
                    int x = HBGrid.Round(D * System.Math.Sqrt(1 - u * u)) + 60;
                    n = ChairAt(b, n, -x, y, 1, 900);
                    n = ChairAt(b, n, x, y, -1, 900);
                }
                n = ChairSide(b, n, 0, -W - 60, 1, 900);
                return ChairSide(b, n, 0, W + 60, -1, 900);
            }
            if (look == 3)
            {
                // thick boards on two X trestles, a bench on each side
                for (int i = 0; i < 4; i++) n = Box(b, n, BAR, i % 2 == 0 ? WOOD : WALNUT, -D + d * i / 4 + 2, -W, h - 55, -D + d * (i + 1) / 4 - 2, W, h);
                for (int k = -1; k <= 1; k += 2)
                {
                    int y = k * (W - 330);
                    n = Rod(b, n, WALNUT, -D + 110, y, 30, D - 110, y, h - 70, 90);
                    n = Rod(b, n, WALNUT, D - 110, y, 30, -D + 110, y, h - 70, 90);
                    n = Box(b, n, BAR, WALNUT, k * (D + 70) - 150, -W + 120, 410, k * (D + 70) + 150, W - 120, 455);
                    n = Twin(b, n, BAR, WALNUT, k * (D + 70) - 120, W - 300, 0, k * (D + 70) + 120, W - 240, 412);
                }
                n = Rod(b, n, WALNUT, 0, -W + 330, h / 2 - 20, 0, W - 330, h / 2 - 20, 70);
                return Fruit(b, n, h);
            }
            n = Box(b, n, BAR, GLASS, -D, -W, h - 14, D, W, h);
            n = Twin(b, n, BAR, CHROME, -D + 120, W - 260, 0, D - 120, W - 200, 30);
            n = Twin(b, n, BAR, CHROME, -D + 120, W - 260, h - 44, D - 120, W - 200, h - 15);
            n = Twin(b, n, BAR, CHROME, -D + 120, W - 260, 25, -D + 160, W - 200, h - 30);
            n = Twin(b, n, BAR, CHROME, D - 160, W - 260, 25, D - 120, W - 200, h - 30);
            n = Fruit(b, n, h);
            int chairs = (w - 100) / 600;
            if (d < 700 || h < 600) return n;
            if (chairs > 5) chairs = 5;
            for (int i = 0; i < chairs; i++)
            {
                int y = -W + w * (i * 2 + 1) / (chairs * 2);
                n = HBSeats.Shell(b, n, -D - 60, y, 1, 820);
                n = HBSeats.Shell(b, n, D + 60, y, -1, 820);
            }
            return n;
        }

        // A dining chair that looks along y.
        static int ChairSide(int[] b, int n, int x, int y, int dir, int height)
        {
            const int H = 210;
            int seat = height / 2, back = y - dir * H;
            n = Legs(b, n, WALNUT, x - H + 25, y - H + 25, x + H - 25, y + H - 25, seat - 40, 40);
            n = Box(b, n, SOFT, CUSHION, x - H, y - H, seat - 45, x + H, y + H, seat + 15);
            n = Rod(b, n, WALNUT, x - H + 30, back + dir * 20, seat, x - H + 30, back, height - 40, 36);
            n = Rod(b, n, WALNUT, x + H - 30, back + dir * 20, seat, x + H - 30, back, height - 40, 36);
            return Box(b, n, SOFT, WALNUT, x - H, back - 18, height - 260, x + H, back + 18, height);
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

        static int OtherCoffeeTable(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            if (look == 1)
            {
                n = Box(b, n, OVAL, WOOD, -D, -W, h - 45, D, W, h);
                n = Legs(b, n, WALNUT, -D * 55 / 100, -W * 55 / 100, D * 55 / 100, W * 55 / 100, h - 40, 46);
                n = Box(b, n, OVAL, WALNUT, -D * 62 / 100, -W * 62 / 100, h * 30 / 100, D * 62 / 100, W * 62 / 100, h * 30 / 100 + 22);
            }
            else if (look == 2)
            {
                // a big one and a lower small one half under it
                int r = W * 62 / 100 < D ? W * 62 / 100 : D, s = r * 72 / 100;
                n = Box(b, n, OVAL, WHITE, -r, -W, h - 30, r, -W + 2 * r, h);
                n = Legs(b, n, BRASS, -r * 6 / 10, -W + r * 4 / 10, r * 6 / 10, -W + r * 16 / 10, h - 28, 24);
                n = Box(b, n, OVAL, WALNUT, D - 2 * s, W - 2 * s, h * 72 / 100 - 30, D, W, h * 72 / 100);
                n = Legs(b, n, BRASS, D - s * 16 / 10, W - s * 16 / 10, D - s * 4 / 10, W - s * 4 / 10, h * 72 / 100 - 28, 24);
                return Box(b, n, OVAL, FABRIC, -50, -W + r - 50, h, 50, -W + r + 50, h + 60);
            }
            else
            {
                n = Box(b, n, BAR, GLASS, -D, -W, h - 14, D, W, h);
                n = Legs(b, n, BRASS, -D + 25, -W + 25, D - 25, W - 25, h - 14, 34);
                n = Twin(b, n, BAR, BRASS, -D + 15, W - 40, h - 40, D - 15, W - 10, h - 15);
                n = Box(b, n, BAR, BRASS, -D + 10, -W + 15, h - 40, -D + 40, W - 15, h - 15);
                n = Box(b, n, BAR, BRASS, D - 40, -W + 15, h - 40, D - 10, W - 15, h - 15);
                n = Box(b, n, BAR, GLASS, -D + 30, -W + 30, h * 30 / 100, D - 30, W - 30, h * 30 / 100 + 10);
            }
            n = Box(b, n, BAR, BOOK, -90, -140, h, 80, 80, h + 32);
            return Box(b, n, BALL, LEAF2, -40, 100, h, 70, 210, h + 110);
        }

        static int Console(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            if (look == 1)
            {
                n = Box(b, n, BAR, GLASS, -D, -W, h - 14, D, W, h);
                n = Legs(b, n, BLACK, -D + 15, -W + 15, D - 15, W - 15, h - 14, 30);
                n = Twin(b, n, BAR, BLACK, -D + 5, W - 28, h - 40, D - 5, W - 4, h - 14);
                n = Box(b, n, BAR, BLACK, -D + 5, -W + 5, h - 40, -D + 28, W - 5, h - 14);
                n = Box(b, n, BAR, BLACK, D - 28, -W + 5, h - 40, D - 5, W - 5, h - 14);
                n = Box(b, n, BAR, WOOD, -D + 5, -W + 5, h * 20 / 100, D - 5, W - 5, h * 20 / 100 + 25);
                n = Twin(b, n, SOFT, CREAM, -D + 40, W * 15 / 100, h * 20 / 100 + 25, D - 40, W * 80 / 100, h * 20 / 100 + 250);
            }
            else
            {
                n = Box(b, n, BAR, WALNUT, -D, -W, h - 30, D, W, h);
                n = Box(b, n, BAR, WALNUT, -D + 20, -W + 40, h - 190, D - 25, W - 40, h - 28);
                n = Legs(b, n, WALNUT, -D + 35, -W + 55, D - 45, W - 55, h - 180, 44);
                int count = w / 550 < 2 ? 2 : w / 550;
                for (int i = 0; i < count; i++)
                {
                    int a = -W + 45 + (w - 90) * i / count + 6, e = -W + 45 + (w - 90) * (i + 1) / count - 6;
                    n = Box(b, n, BAR, WOOD, D - 28, a, h - 178, D - 12, e, h - 42);
                    n = Box(b, n, BALL, BRASS, D - 14, (a + e) / 2 - 15, h - 125, D + 16, (a + e) / 2 + 15, h - 95);
                }
                n = Box(b, n, BAR, WOOD, -D + 30, -W + 50, h * 18 / 100, D - 40, W - 50, h * 18 / 100 + 25);
            }
            // a bowl for keys, a vase with twigs
            n = Box(b, n, OVAL, FABRIC, -90, -W / 2 - 90, h, 90, -W / 2 + 90, h + 45);
            n = Box(b, n, TAPER, POT, -60, W / 2 - 60, h, 60, W / 2 + 60, h + 230);
            for (int i = 0; i < 4; i++) n = Rod(b, n, LEAF, 0, W / 2, h + 200, -70 + i * 45, W / 2 - 110 + i * 75, h + 470 + i * 40 % 70, 16);
            return n;
        }

        static int CoatRack(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            if (look == 1)
            {
                // a pole with arms, a coat and a hat
                n = Rod(b, n, WALNUT, 0, 0, 30, 0, 0, h, 46);
                n = Box(b, n, BALL, WALNUT, -36, -36, h - 40, 36, 36, h + 32);
                for (int i = 0; i < 4; i++)
                {
                    double c = HBStore.Cos(i * 90 + 45), s = HBStore.Sin(i * 90 + 45);
                    int x = HBGrid.Round(c * D * 85 / 100), y = HBGrid.Round(s * W * 85 / 100);
                    n = Rod(b, n, WALNUT, 0, 0, 220, x, y, 15, 34);
                    n = Rod(b, n, WALNUT, 0, 0, h - 330, x * 75 / 100, y * 75 / 100, h - 150, 26);
                    n = Box(b, n, BALL, BRASS, x * 75 / 100 - 20, y * 75 / 100 - 20, h - 170, x * 75 / 100 + 20, y * 75 / 100 + 20, h - 130);
                }
                n = Box(b, n, SOFT, HBProps.P_DENIM, D * 30 / 100, -W * 25 / 100, h * 38 / 100, D * 80 / 100, W * 85 / 100, h - 170);
                n = Box(b, n, OVAL, HBProps.P_LEATHER, -D * 85 / 100, -W * 90 / 100, h - 165, -D * 15 / 100, -W * 20 / 100, h - 150);
                return Box(b, n, BALL, HBProps.P_LEATHER, -D * 70 / 100, -W * 75 / 100, h - 210, -D * 30 / 100, -W * 35 / 100, h - 50);
            }
            int hooks = w / 150, z = look == 2 ? h * 45 / 100 : h * 80 / 100, face = look == 2 ? -D + 22 : -D + 40;
            if (hooks < 2) hooks = 2;
            if (look == 2) n = Box(b, n, BAR, WALNUT, -D, -W, h * 30 / 100, face, W, h * 85 / 100);
            else
            {
                // bench, high back, shelf
                n = Box(b, n, BAR, WALNUT, -D, -W, 0, -D + 25, W, h);
                n = Twin(b, n, BAR, WALNUT, -D, W - 35, 0, D, W, 450);
                n = Box(b, n, BAR, WOOD, -D, -W, 440, D, W, 475);
                n = Box(b, n, BAR, WOOD, -D, -W + 30, 180, D - 15, W - 30, 205);
                n = Box(b, n, SOFT, FABRIC, -D + 30, -W + 20, 470, D - 5, W - 20, 530);
                n = Box(b, n, BAR, WOOD, -D, -W, h - 35, D - 50, W, h);
                n = Box(b, n, BAR, WOOD, -D + 20, -W + 20, z - 50, face, W - 20, z + 60);
                n = Twin(b, n, SOFT, BLACK, -60, 60, 205, 120, 250, 290);
            }
            for (int i = 0; i < hooks; i++)
            {
                int y = -W + w * (i * 2 + 1) / (hooks * 2);
                n = Rod(b, n, BRASS, face - 5, y, z, face + 55, y, z, 18);
                n = Box(b, n, BALL, BRASS, face + 42, y - 15, z - 5, face + 72, y + 15, z + 25);
            }
            int at = -W + w / (hooks * 2);
            n = Box(b, n, SOFT, HBProps.P_DENIM, face + 5, at - 90, look == 2 ? z - 750 : z - 620, face + 95, at + 150, z + 15);
            return Box(b, n, SOFT, HOT, face + 5, W - w / (hooks * 2) - 60, look == 2 ? z - 480 : z - 500, face + 60, W - w / (hooks * 2) + 45, z + 15); // scarf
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
            return Screen(b, n, -25, half * 2, low + 60, h);
        }

        // The set itself with its back at x, and a picture on it: sky, hill, sun.
        static int Screen(int[] b, int n, int x, int w, int z0, int z1)
        {
            int half = w / 2, a = z0 + 20, e = z1 - 20, side = half - 20;
            n = Box(b, n, BAR, BLACK, x, -half, z0, x + 40, half, z1);
            n = Box(b, n, BAR, WATER, x + 35, -side, a, x + 44, side, e);
            n = Box(b, n, BAR, LEAF2, x + 35, -side, a, x + 47, side, a + (e - a) * 30 / 100);
            return Rod(b, n, GLOW, x + 35, side / 2, a + (e - a) * 68 / 100, x + 47, side / 2, a + (e - a) * 68 / 100, (e - a) * 26 / 100);
        }

        static int FloorLamp(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            n = Box(b, n, OVAL, BLACK, -D * 7 / 10, -W * 7 / 10, 0, D * 7 / 10, W * 7 / 10, 28);
            n = Rod(b, n, BRASS, 0, 0, 20, 0, 0, h - 250, 30);
            return Box(b, n, TAPER, GLOW, -D, -W, h - 330, D, W, h);
        }

        static int OtherLamp(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            if (look == 1)
            {
                // a heavy foot at the back, a bow over to the front in short pieces
                n = Box(b, n, OVAL, STEEL, -D, -W * 70 / 100, 0, -D + W * 140 / 100, W * 70 / 100, 45);
                int x = -D + W * 70 / 100, z = 40, reach = D - 170 - x, rise = h - 60;
                for (int i = 1; i <= 6; i++)
                {
                    int nx = -D + W * 70 / 100 + HBGrid.Round(reach * (1 - HBStore.Cos(i * 15))), nz = 40 + HBGrid.Round(rise * HBStore.Sin(i * 15));
                    n = Rod(b, n, CHROME, x, 0, z, nx, 0, nz, 30);
                    x = nx; z = nz;
                }
                n = Rod(b, n, CHROME, x, 0, z, x, 0, z - 120, 16);
                n = Box(b, n, BALL, WHITE, x - 170, -170, z - 330, x + 170, 170, z - 90);
                return Box(b, n, BALL, GLOW, x - 130, -130, z - 345, x + 130, 130, z - 200);
            }
            if (look == 2)
            {
                for (int i = 0; i < 3; i++) n = Rod(b, n, WOOD, HBGrid.Round(HBStore.Cos(i * 120) * D * 85 / 100), HBGrid.Round(HBStore.Sin(i * 120) * W * 85 / 100), 0, 0, 0, h - 330, 36);
                n = Box(b, n, OVAL, BRASS, -50, -50, h - 370, 50, 50, h - 310);
                return Box(b, n, OVAL, GLOW, -D * 80 / 100, -W * 80 / 100, h - 320, D * 80 / 100, W * 80 / 100, h);
            }
            // uplighter: a bowl of light on a thin pole, with a small reading arm
            n = Box(b, n, OVAL, BLACK, -D * 7 / 10, -W * 7 / 10, 0, D * 7 / 10, W * 7 / 10, 28);
            n = Rod(b, n, BLACK, 0, 0, 20, 0, 0, h - 90, 28);
            n = Box(b, n, BALL, BLACK, -D * 85 / 100, -W * 85 / 100, h - 160, D * 85 / 100, W * 85 / 100, h - 20);
            n = Box(b, n, OVAL, GLOW, -D * 85 / 100, -W * 85 / 100, h - 85, D * 85 / 100, W * 85 / 100, h);
            n = Rod(b, n, BLACK, 0, 0, h * 65 / 100, D * 70 / 100, 0, h * 72 / 100, 20);
            return Box(b, n, BALL, GLOW, D * 70 / 100 - 50, -50, h * 72 / 100 - 70, D * 70 / 100 + 50, 50, h * 72 / 100 + 20);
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

        static int OtherPlant(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, pot = h * 28 / 100, r = W * 62 / 100;
            if (look == 1)
            {
                // tall stiff leaves
                n = Box(b, n, BAR, WHITE, -r, -r, 40, r, r, pot);
                n = Box(b, n, BAR, WALNUT, -r + 15, -r + 15, pot - 5, r - 15, r - 15, pot + 5);
                n = Legs(b, n, WOOD, -r + 15, -r + 15, r - 15, r - 15, 60, 30);
                for (int i = 0; i < 11; i++)
                {
                    int a = i * 98 % 360, k = 20 + i * 37 % 45;
                    int x = HBGrid.Round(HBStore.Cos(a / 15 * 15) * r * k / 100), y = HBGrid.Round(HBStore.Sin(a / 15 * 15) * r * k / 100), z = h * (68 + i * 29 % 33) / 100;
                    n = Rod(b, n, i % 3 == 0 ? LEAF2 : LEAF, x, y, pot - 10, x * 2, y * 2, z, 52);
                }
                return n;
            }
            if (look == 2)
            {
                // a trunk with drooping fronds
                n = Box(b, n, OVAL, CREAM, -r, -r, 0, r, r, pot);
                n = Box(b, n, OVAL, WALNUT, -r + 20, -r + 20, pot - 10, r - 20, r - 20, pot + 6);
                n = Rod(b, n, HBProps.P_LEATHER, 0, 0, pot, 15, 10, h * 72 / 100, 60);
                for (int i = 0; i < 12; i++)
                {
                    double c = HBStore.Cos(i * 30), q = HBStore.Sin(i * 30);
                    int near = i % 2 == 0 ? 45 : 60, up = i % 2 == 0 ? h - 15 : h * 90 / 100, mx = HBGrid.Round(c * D * near / 100), my = HBGrid.Round(q * W * near / 100), leaf = i % 2 == 0 ? LEAF : LEAF2;
                    n = Rod(b, n, leaf, 15, 10, h * 71 / 100, mx, my, up, 30);
                    n = Rod(b, n, leaf, mx, my, up, HBGrid.Round(c * (D - 15)), HBGrid.Round(q * (W - 15)), up - h * 13 / 100, 24);
                }
                return n;
            }
            n = Box(b, n, OVAL, POT, -r, -r, 0, r, r, pot * 85 / 100);
            n = Box(b, n, OVAL, POT, -r - 15, -r - 15, pot * 80 / 100, r + 15, r + 15, pot);
            n = Box(b, n, OVAL, CREAM, -r + 10, -r + 10, pot - 5, r - 10, r - 10, pot + 6);
            int t = W * 60 / 100;
            n = Rod(b, n, LEAF, 0, 0, pot, 0, 0, h - t / 2, t);
            n = Box(b, n, BALL, LEAF, -t / 2, -t / 2, h - t, t / 2, t / 2, h);
            for (int k = -1; k <= 1; k += 2)
            {
                int z = k < 0 ? h * 48 / 100 : h * 60 / 100, y = k * (W - t * 35 / 100), q = t * 60 / 100;
                n = Rod(b, n, LEAF, 0, 0, z, 0, y, z, q);
                n = Rod(b, n, LEAF, 0, y, z, 0, y, z + h * 20 / 100, q);
                n = Box(b, n, BALL, LEAF, -q / 2, y - q / 2, z - q / 2, q / 2, y + q / 2, z + q / 2);
                n = Box(b, n, BALL, LEAF, -q / 2, y - q / 2, z + h * 20 / 100 - q / 2, q / 2, y + q / 2, z + h * 20 / 100 + q / 2);
            }
            return Box(b, n, BALL, HOT, -30, -30, h - 20, 30, 30, h + 35); // in flower
        }

        static int Rug(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            n = Box(b, n, BAR, RUG, -D, -W, 0, D, W, h);
            n = Box(b, n, BAR, CREAM, -D + 110, -W + 110, 0, D - 110, W - 110, h + 3);
            n = Box(b, n, BAR, RUG, -D + 160, -W + 160, 0, D - 160, W - 160, h + 6);
            return Box(b, n, OVAL, CREAM, -D / 2, -W / 2, 0, D / 2, W / 2, h + 9);
        }

        static int OtherRug(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            if (look == 1)
            {
                for (int i = 0; i < 5; i++) n = Box(b, n, OVAL, i % 2 == 0 ? BLANKET : CREAM, -D + D * i / 6, -W + W * i / 6, 0, D - D * i / 6, W - W * i / 6, h + i * 2);
                return n;
            }
            int stripes = w / 160;
            if (stripes > 40) stripes = 40;
            for (int i = 0; i < stripes; i++) n = Box(b, n, BAR, i % 4 == 0 ? HBProps.P_DENIM : i % 4 == 2 ? CUSHION : CREAM, -D, -W + 40 + (w - 80) * i / stripes, 0, D, -W + 40 + (w - 80) * (i + 1) / stripes, h + (i % 2) * 2);
            return Twin(b, n, BAR, LINEN, -D + 10, W - 45, 0, D - 10, W, h / 2 + 1); // fringe
        }

        // Glass that shines a little, in a frame.
        static int Mirror(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            if (look == 1)
            {
                n = Rod(b, n, BRASS, -D, 0, h / 2, D - 8, 0, h / 2, w < h ? w : h);
                return Rod(b, n, MIRROR, D - 12, 0, h / 2, D, 0, h / 2, (w < h ? w : h) - 60);
            }
            if (look == 2)
            {
                n = Box(b, n, BAR, CHROME, -D, -W, 0, D - 25, W, h * 83 / 100);
                n = Box(b, n, BAR, MIRROR, D - 28, -W + 18, 18, D - 18, W - 18, h * 83 / 100 - 18);
                n = Box(b, n, BAR, CHROME, -D, -W * 80 / 100, h * 88 / 100, D - 30, W * 80 / 100, h * 96 / 100);
                int bulbs = w / 260;
                for (int i = 0; i < bulbs; i++) { int y = -W * 80 / 100 + W * 160 / 100 * (i * 2 + 1) / (bulbs * 2); n = Box(b, n, BALL, GLOW, D - 45, y - 50, h * 92 / 100 - 50, D + 55, y + 50, h * 92 / 100 + 50); }
                return n;
            }
            if (look == 3)
            {
                // leans against the wall: two slanted posts, the glass between them in thin steps, round at the top
                int body = h - W, lean = d - 60, x0 = D - 30, top = x0 - lean * body / h;
                n = Rod(b, n, BLACK, x0, -W + 15, 0, top, -W + 15, body, 30);
                n = Rod(b, n, BLACK, x0, W - 15, 0, top, W - 15, body, 30);
                n = Rod(b, n, BLACK, x0, -W + 15, 15, x0, W - 15, 15, 30);
                for (int i = 0; i < 12; i++) { int x = x0 - lean * body / h * (i * 2 + 1) / 24; n = Box(b, n, BAR, MIRROR, x - 10, -W + 25, 20 + (body - 20) * i / 12, x + 4, W - 25, 20 + (body - 20) * (i + 1) / 12); }
                n = Rod(b, n, BLACK, top - 14, 0, body, top + 6, 0, body, w);
                return Rod(b, n, MIRROR, top, 0, body, top + 10, 0, body, w - 60);
            }
            n = Box(b, n, BAR, WALNUT, -D, -W, 0, D - 6, W, h);
            n = Box(b, n, BAR, MIRROR, D - 10, -W + 45, 45, D, W - 45, h - 45);
            return Box(b, n, BAR, WHITE, D - 4, -W + 45, h * 60 / 100, D + 2, -W + 60, h - 90); // a glint
        }
    }
}
