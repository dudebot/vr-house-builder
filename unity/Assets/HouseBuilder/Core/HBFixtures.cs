namespace HouseBuilder
{
    /// The shape of kitchens and bathrooms, as solids in the piece's own frame; see HBProps for the frame. Fronts carry
    /// the doors, handles and dials at +x. Looks are numbered as in HBCatalog.StyleName.
    public static class HBFixtures
    {
        const int BAR = HBGeom.BAR, OVAL = HBProps.OVAL, SOFT = HBProps.SOFT, BALL = HBProps.BALL;
        const int WOOD = HBProps.P_WOOD, WALNUT = HBProps.P_WALNUT, WHITE = HBProps.P_WHITE, STEEL = HBProps.P_STEEL, BLACK = HBProps.P_BLACK, CHROME = HBProps.P_CHROME,
            CERAMIC = HBProps.P_CERAMIC, WATER = HBProps.P_WATER, STONE = HBProps.P_STONE, PAINT = HBProps.P_CABINET, SCREEN = HBProps.P_SCREEN, GLOW = HBProps.P_GLOW,
            LEAF2 = HBProps.P_LEAF2, HOT = HBProps.P_HOT, COLD = HBProps.P_COLD, BRASS = HBProps.P_BRASS, SHADOW = HBProps.P_SHADOW,
            YELLOW = HBProps.P_SWING, PANEL = HBProps.P_PANEL, GLASS = HBGeom.M_GLASS, LINEN = HBProps.P_LINEN, BOOK = HBProps.P_BOOK, POT = HBProps.P_POT, FABRIC = HBProps.P_FABRIC, CREAM = HBProps.P_RUG2, TAPER = HBProps.TAPER;

        static int Box(int[] b, int n, int shape, int mat, int x0, int y0, int z0, int x1, int y1, int z1) { return HBProps.Box(b, n, shape, mat, x0, y0, z0, x1, y1, z1); }
        static int Rod(int[] b, int n, int mat, int x0, int y0, int z0, int x1, int y1, int z1, int thick) { return HBProps.Rod(b, n, mat, x0, y0, z0, x1, y1, z1, thick); }
        static int Twin(int[] b, int n, int shape, int mat, int x0, int y0, int z0, int x1, int y1, int z1) { return HBProps.Twin(b, n, shape, mat, x0, y0, z0, x1, y1, z1); }

        public static int Parts(int type, int look, int w, int d, int h, int[] b)
        {
            switch (type)
            {
                case HBSchema.FU_STOVE: return Stove(b, look, w, d, h);
                case HBSchema.FU_CABINET: return Cabinet(b, look, w, d, h);
                case HBSchema.FU_UPPER_CABINET: return UpperCabinet(b, look, w, d, h);
                case HBSchema.FU_ISLAND: return Island(b, look, w, d, h);
                case HBSchema.FU_FRIDGE: return look == 0 ? Fridge(b, w, d, h) : OtherFridge(b, look, w, d, h);
                case HBSchema.FU_MICROWAVE: return Microwave(b, look, w, d, h);
                case HBSchema.FU_RANGE_HOOD: return RangeHood(b, look, w, d, h);
                case HBSchema.FU_DISHWASHER: return look == 0 ? Dishwasher(b, w, d, h) : OtherDishwasher(b, look, w, d, h);
                case HBSchema.FU_SINK: return look == 5 ? Pedestal(b, w, d, h) : look == 6 ? Tub(b, w, d, h) : Sink(b, look, w, d, h);
                case HBSchema.FU_TOILET: return look == 0 ? Toilet(b, w, d, h) : OtherToilet(b, look, w, d, h);
                case HBSchema.FU_SHOWER: return look == 0 ? Shower(b, w, d, h) : OtherShower(b, look, w, d, h);
                case HBSchema.FU_BATH: return look == 0 || look == 4 ? Bath(b, look, w, d, h) : OtherBath(b, look, w, d, h);
                default: return HBMachines.Parts(type, look, w, d, h, b);
            }
        }

        // A tap standing at (x, y) with its spout towards +x, and a red and a blue handle.
        static int Tap(int[] b, int n, int x, int y, int z, int tall, int reach)
        {
            n = Rod(b, n, CHROME, x, y, z, x, y, z + tall, 34);
            n = Rod(b, n, CHROME, x - 14, y, z + tall, x + reach, y, z + tall, 30);
            n = Rod(b, n, CHROME, x + reach - 12, y, z + tall, x + reach - 12, y, z + tall - 60, 28);
            n = Box(b, n, OVAL, HOT, x - 22, y - 122, z, x + 22, y - 78, z + 50);
            return Box(b, n, OVAL, COLD, x - 22, y + 78, z, x + 22, y + 122, z + 50);
        }

        // One hole of a hob, by the kind of heat: 0 electric coil, 1 gas with a grate, 2 a ring on glass.
        static int Burner(int[] b, int n, int kind, int x, int y, int z, int r)
        {
            if (kind == 1)
            {
                n = Box(b, n, OVAL, BLACK, x - r * 5 / 10, y - r * 5 / 10, z, x + r * 5 / 10, y + r * 5 / 10, z + 18);
                n = Box(b, n, OVAL, COLD, x - r * 6 / 10, y - r * 6 / 10, z, x + r * 6 / 10, y + r * 6 / 10, z + 12); // flame
                n = Box(b, n, BAR, BLACK, x - r - 25, y - 8, z + 22, x + r + 25, y + 8, z + 36);
                return Box(b, n, BAR, BLACK, x - 8, y - r - 25, z + 22, x + 8, y + r + 25, z + 36);
            }
            if (kind == 2)
            {
                n = Box(b, n, OVAL, STEEL, x - r, y - r, z, x + r, y + r, z + 2);
                return Box(b, n, OVAL, BLACK, x - r + 7, y - r + 7, z, x + r - 7, y + r - 7, z + 4);
            }
            n = Box(b, n, OVAL, STEEL, x - r, y - r, z, x + r, y + r, z + 8);
            n = Box(b, n, OVAL, BLACK, x - r + 14, y - r + 14, z, x + r - 14, y + r - 14, z + 12);
            return Box(b, n, OVAL, HOT, x - r / 2, y - r / 2, z, x + r / 2, y + r / 2, z + 15);
        }

        // Oven door with a window and a bar handle.
        static int Oven(int[] b, int n, int D, int y0, int y1, int z0, int z1)
        {
            n = Box(b, n, BAR, CHROME, D - 32, y0, z0, D - 8, y1, z1);
            n = Box(b, n, BAR, SCREEN, D - 12, y0 + 78, z0 + (z1 - z0) * 18 / 100, D - 3, y1 - 78, z1 - (z1 - z0) * 32 / 100);
            return Rod(b, n, WHITE, D + 28, y0 + 48, z1 - 50, D + 28, y1 - 48, z1 - 50, 32);
        }

        static int Stove(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, heat = look == 1 || look == 4 ? 1 : look == 2 ? 2 : 0;
            n = Box(b, n, BAR, BLACK, -D + 20, -W + 10, 0, D - 60, W - 10, 90);
            n = Box(b, n, BAR, STEEL, -D, -W, 80, D - 30, W, h - 20);
            n = Box(b, n, BAR, BLACK, -D, -W, h - 20, D - 10, W, h);
            if (look == 4)
            {
                // six or eight burners, a heavy front, red knobs, legs
                n = Box(b, n, BAR, CHROME, -D, -W, h, -D + 35, W, h + 70);
                int cols = w > 1100 ? 4 : 3;
                for (int i = 0; i < cols * 2; i++) n = Burner(b, n, 1, i % 2 == 0 ? -D / 2 + 30 : D / 2 - 30, -W + w * (i / 2 * 2 + 1) / (cols * 2), h, 95);
                n = Box(b, n, BAR, CHROME, D - 40, -W, h - 135, D + 10, W, h - 18);
                for (int i = 0; i <= cols * 2; i++) { int y = -W + w * (i * 2 + 1) / (cols * 4 + 2); n = Rod(b, n, HOT, D, y, h - 78, D + 45, y, h - 78, 54); }
                if (w <= 1100) return Oven(b, n, D, -W + 12, W - 12, 150, h - 150);
                n = Oven(b, n, D, -W + 12, W * 25 / 100 - 5, 150, h - 150);
                return Oven(b, n, D, W * 25 / 100 + 5, W - 12, 150, h - 150);
            }
            if (look != 2)
            {
                n = Box(b, n, BAR, STEEL, -D, -W, h, -D + 50, W, h + 170);
                n = Box(b, n, BAR, SCREEN, -D + 45, -110, h + 50, -D + 56, 110, h + 130);
            }
            else n = Box(b, n, BAR, SCREEN, -D + 15, -W + 15, h - 5, D - 25, W - 15, h + 1); // one sheet of glass
            for (int i = 0; i < 4; i++)
                n = Burner(b, n, heat, i < 2 ? -D / 2 + 50 : D / 2 - 20, i % 2 == 0 ? -W / 2 : W / 2, h, i == 0 || i == 3 ? 95 : 120);
            if (look == 2)
            {
                // touch panel in front instead of knobs
                n = Box(b, n, BAR, SCREEN, D - 32, -W + 12, h - 105, D - 8, W - 12, h - 25);
                n = Box(b, n, BAR, WATER, D - 12, -70, h - 82, D - 4, 70, h - 48);
            }
            else for (int i = 0; i < 5; i++) { int y = -W + w * (i * 2 + 1) / 10; n = Rod(b, n, look == 1 ? CHROME : BLACK, D - 30, y, h - 75, D + 8, y, h - 75, 52); }
            if (look == 3)
            {
                n = Oven(b, n, D, -W + 12, W - 12, h * 60 / 100, h - 125);
                return Oven(b, n, D, -W + 12, W - 12, 105, h * 60 / 100 - 15);
            }
            n = Oven(b, n, D, -W + 12, W - 12, 270, h - 140);
            return Box(b, n, BAR, CHROME, D - 32, -W + 12, 105, D - 8, W - 12, 255);
        }

        // Kitchen units at full depth; shallow ones are a wooden sideboard, tall ones a cupboard.
        static int Cabinet(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, count = HBGrid.Round(w / 480.0);
            if (look == 3) return OpenCabinet(b, w, d, h);
            if (count < 1) count = 1;
            bool kitchen = d >= 500 && h < 1200;
            int front = D - (kitchen ? 40 : 20), skin = look == 2 ? WHITE : kitchen ? PAINT : WOOD, side = look == 2 ? WHITE : kitchen ? PAINT : WALNUT;
            n = Box(b, n, BAR, SHADOW, -D, -W + 10, 0, front - 50, W - 10, 100);
            n = Box(b, n, BAR, SHADOW, -D, -W + 1, 95, front - 5, W - 1, h - 38);
            n = Box(b, n, BAR, side, -D, -W, 95, front - 8, -W + 16, h - 38);
            n = Box(b, n, BAR, side, -D, W - 16, 95, front - 8, W, h - 38);
            n = Box(b, n, BAR, look == 2 ? WOOD : kitchen ? STONE : WALNUT, -D, -W, h - 40, D, W, h);
            if (look == 2)
            {
                // smooth fronts to the floor with a dark gap to pull at
                int rows = h > 1200 ? 3 : 2;
                for (int i = 0; i < count; i++)
                    for (int k = 0; k < rows; k++)
                        n = Box(b, n, BAR, skin, front - 5, -W + w * i / count + 3, 100 + (h - 170) * k / rows + (k == 0 ? 0 : 22), front + 14, -W + w * (i + 1) / count - 3, 100 + (h - 170) * (k + 1) / rows);
                return n;
            }
            if (look == 1)
            {
                // drawers only, deeper ones below
                int rows = h > 1200 ? 6 : 4, z = 105;
                for (int k = 0; k < rows; k++)
                {
                    int tall = (h - 155) * (k < rows / 2 ? 30 : 20) * 2 / (rows * 50);
                    for (int i = 0; i < count; i++)
                    {
                        int a = -W + w * i / count + 6, e = -W + w * (i + 1) / count - 6;
                        n = Box(b, n, BAR, skin, front - 5, a, z, front + 14, e, z + tall - 10);
                        n = Rod(b, n, CHROME, front + 32, (a + e) / 2 - 100, z + tall - 60, front + 32, (a + e) / 2 + 100, z + tall - 60, 18);
                    }
                    z += tall;
                }
                return n;
            }
            if (h > 1200) return HBFurniture.Fronts(b, n, skin, front, -W, W, 105, h - 50, count, true);
            int split = h - 220;
            n = HBFurniture.Fronts(b, n, skin, front, -W, W, 105, split - 8, count, false);
            for (int i = 0; i < count; i++)
            {
                int a = -W + w * i / count + 6, e = -W + w * (i + 1) / count - 6, z = (split + h - 46) / 2;
                n = Box(b, n, BAR, skin, front - 5, a, split + 4, front + 14, e, h - 50);
                n = Rod(b, n, CHROME, front + 32, (a + e) / 2 - 80, z, front + 32, (a + e) / 2 + 80, z, 18);
            }
            return n;
        }

        // Shelves without doors: pots, bowls, jars.
        static int OpenCabinet(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, shelves = h > 1200 ? 5 : 2, bays = w / 900 < 1 ? 1 : w / 900;
            n = Box(b, n, BAR, d >= 500 ? STONE : WALNUT, -D, -W, h - 40, D, W, h);
            n = Box(b, n, BAR, PANEL, -D, -W, 60, -D + 15, W, h - 38);
            for (int i = 0; i <= bays; i++) { int y = -W + (w - 30) * i / bays; n = Box(b, n, BAR, WOOD, -D, y, 0, D - 20, y + 30, h - 38); }
            for (int k = 0; k < shelves; k++)
            {
                int z = 80 + (h - 130) * k / shelves;
                n = Box(b, n, BAR, WOOD, -D, -W + 10, z, D - 25, W - 10, z + 25);
                int count = w / 330;
                for (int i = 0; i < count && n < 90; i++)
                {
                    int y = -W + 40 + (w - 80) * (i * 2 + 1) / (count * 2), r = 95 + (i * 31 + k * 17) % 40, tall = (h - 130) / shelves - 90, c = (i + k * 2) % 4;
                    if (c == 0) n = Box(b, n, OVAL, STEEL, -r, y - r, z + 25, r, y + r, z + 25 + tall * 70 / 100);
                    else if (c == 1) for (int q = 0; q < 3; q++) n = Box(b, n, OVAL, WHITE, -r, y - r, z + 25 + q * 30, r, y + r, z + 47 + q * 30);
                    else if (c == 2) n = Box(b, n, SOFT, CREAM, -D + 60, y - 130, z + 25, D - 50, y + 130, z + 25 + tall * 65 / 100);
                    else n = Box(b, n, OVAL, i % 2 == 0 ? POT : FABRIC, -r, y - r, z + 25, r, y + r, z + 25 + tall * 45 / 100);
                }
            }
            return n;
        }

        // Hangs on the wall over a counter.
        static int UpperCabinet(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, count = HBGrid.Round(w / 480.0);
            if (count < 1) count = 1;
            if (look == 2)
            {
                int shelves = h > 850 ? 3 : 2;
                for (int k = 0; k < shelves; k++)
                {
                    int z = (h - 260) * k / (shelves - 1) + 60;
                    n = Box(b, n, BAR, WOOD, -D, -W, z, D, W, z + 35);
                    n = Twin(b, n, BAR, BLACK, -D, W - 150, z - 60, -D + 12, W - 125, z);
                    n = Twin(b, n, BAR, BLACK, -D, W - 150, z - 12, D - 40, W - 125, z);
                    int items = w / 260;
                    for (int i = 0; i < items && n < 90; i++)
                    {
                        int y = -W + 60 + (w - 120) * (i * 2 + 1) / (items * 2), c = (i * 2 + k) % 5;
                        if (c == 0) for (int q = 0; q < 4; q++) n = Box(b, n, OVAL, q == 3 ? WATER : WHITE, -95, y - 95, z + 35 + q * 16, 95, y + 95, z + 46 + q * 16);
                        else if (c == 1) n = Box(b, n, TAPER, POT, -55, y - 55, z + 35, 55, y + 55, z + 170);
                        else if (c == 2) { n = Box(b, n, OVAL, HOT, -45, y - 95, z + 35, 45, y - 5, z + 130); n = Box(b, n, OVAL, YELLOW, -45, y + 5, z + 35, 45, y + 95, z + 130); }
                        else if (c == 3) { n = Box(b, n, OVAL, GLASS, -50, y - 50, z + 35, 50, y + 50, z + 190); n = Box(b, n, OVAL, WOOD, -52, y - 52, z + 188, 52, y + 52, z + 210); }
                        else n = Box(b, n, BALL, LEAF2, -90, y - 90, z + 35, 90, y + 90, z + 210);
                    }
                }
                return n;
            }
            n = Box(b, n, BAR, PAINT, -D, -W, 0, look == 1 ? -D + 15 : D - 20, W, h - 30);
            n = Box(b, n, BAR, PAINT, -D, -W, h - 45, D, W, h);
            if (look == 1)
            {
                n = Box(b, n, BAR, PAINT, -D, -W, 0, D - 20, W, 20);
                n = Twin(b, n, BAR, PAINT, -D, W - 18, 0, D - 20, W, h - 30);
                for (int k = 1; k < 3; k++) n = Box(b, n, BAR, PANEL, -D + 10, -W + 15, (h - 40) * k / 3, D - 40, W - 15, (h - 40) * k / 3 + 15);
            }
            for (int i = 0; i < count; i++)
            {
                int a = -W + w * i / count + 5, e = -W + w * (i + 1) / count - 5, z1 = h - 50, at = i % 2 == 0 && count > 1 ? e - 28 : a + 28;
                if (look == 1)
                {
                    n = Box(b, n, BAR, PAINT, D - 22, a, 5, D - 2, a + 55, z1);
                    n = Box(b, n, BAR, PAINT, D - 22, e - 55, 5, D - 2, e, z1);
                    n = Box(b, n, BAR, PAINT, D - 22, a + 55, 5, D - 2, e - 55, 60);
                    n = Box(b, n, BAR, PAINT, D - 22, a + 55, z1 - 55, D - 2, e - 55, z1);
                    n = Box(b, n, BAR, GLASS, D - 15, a + 55, 60, D - 9, e - 55, z1 - 55);
                    for (int k = 0; k < 3; k++) n = Box(b, n, OVAL, k == 1 ? FABRIC : WHITE, -60, (a + e) / 2 - 90 + k * 8, 20 + (h - 40) * k / 3, 60, (a + e) / 2 + 70, 110 + (h - 40) * k / 3);
                }
                else
                {
                    n = Box(b, n, BAR, PAINT, D - 22, a, 5, D - 2, e, z1);
                    n = Box(b, n, BAR, HBProps.P_SHADOW, D - 5, a + 52, 57, D - 1, e - 52, z1 - 52);
                    n = Box(b, n, BAR, PAINT, D - 6, a + 56, 61, D, e - 56, z1 - 56);
                }
                n = Rod(b, n, CHROME, D + 16, at, 40, D + 16, at, 170 < h / 2 ? 170 : h / 2, 16);
            }
            return n;
        }

        // Drawers and doors towards +x, an overhang to sit at on the other side.
        static int Island(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, over = d > 850 ? 280 : 60, count = HBGrid.Round(w / 600.0), skin = HBProps.P_DENIM, z = h - 40;
            if (count < 2) count = 2;
            n = Box(b, n, BAR, SHADOW, -D + over + 30, -W + 60, 0, D - 100, W - 60, 100);
            n = Box(b, n, BAR, skin, -D + over, -W + 30, 95, D - 45, W - 30, look == 1 ? z - 170 : z);
            if (look == 1) { n = Twin(b, n, BAR, skin, -D + over, W - 60, 95, D - 45, W - 30, z); n = Box(b, n, BAR, skin, -D + over, -W + 30, 95, -D + over + 25, W - 30, z); n = Box(b, n, BAR, skin, D - 70, -W + 30, 95, D - 45, W - 30, z); }
            for (int i = 0; i < count; i++)
            {
                int a = -W + 30 + (w - 60) * i / count + 6, e = -W + 30 + (w - 60) * (i + 1) / count - 6, m = (a + e) / 2;
                bool stack = i % 2 == 0;
                n = Box(b, n, BAR, skin, D - 50, a, h - 225, D - 28, e, h - 50);
                n = Rod(b, n, BRASS, D - 8, m - 90, h - 137, D - 8, m + 90, h - 137, 18);
                if (stack) { n = Box(b, n, BAR, skin, D - 50, a, 420, D - 28, e, h - 237); n = Rod(b, n, BRASS, D - 8, m - 90, h - 300, D - 8, m + 90, h - 300, 18); n = Box(b, n, BAR, skin, D - 50, a, 108, D - 28, e, 408); n = Rod(b, n, BRASS, D - 8, m - 90, 345, D - 8, m + 90, 345, 18); }
                else { n = Box(b, n, BAR, skin, D - 50, a, 108, D - 28, m - 4, h - 237); n = Box(b, n, BAR, skin, D - 50, m + 4, 108, D - 28, e, h - 237); n = Rod(b, n, BRASS, D - 8, m - 35, h - 420, D - 8, m - 35, h - 270, 18); n = Rod(b, n, BRASS, D - 8, m + 35, h - 420, D - 8, m + 35, h - 270, 18); }
            }
            if (over > 200) n = Twin(b, n, BAR, skin, -D + 40, W - 90, 0, -D + 100, W - 30, z); // posts under the overhang
            if (look == 1)
            {
                n = Basin(b, n, WHITE, CHROME, D, -D, W, 0, 330, D - 480, D - 110, h, true);
                return Tap(b, n, D - 550, 0, h, 260, 230);
            }
            n = Box(b, n, BAR, WHITE, -D, -W, z, D, W, h);
            if (look == 2)
            {
                n = Box(b, n, BAR, SCREEN, D - 590, -380, h, D - 80, 380, h + 6);
                for (int i = 0; i < 4; i++) n = Burner(b, n, 2, i < 2 ? D - 450 : D - 210, i % 2 == 0 ? -200 : 200, h + 6, i == 0 || i == 3 ? 85 : 110);
                return Box(b, n, BAR, WATER, D - 118, -70, h, D - 92, 70, h + 8);
            }
            n = Box(b, n, BAR, WOOD, -60, -W * 60 / 100, h, 220, -W * 60 / 100 + 420, h + 25); // board, knife, fruit
            n = Box(b, n, BALL, HOT, 40, -W * 60 / 100 + 90, h + 25, 120, -W * 60 / 100 + 170, h + 100);
            n = Box(b, n, OVAL, FABRIC, -110, W * 45 / 100 - 150, h, 190, W * 45 / 100 + 150, h + 70);
            n = Box(b, n, BALL, YELLOW, -50, W * 45 / 100 - 90, h + 35, 60, W * 45 / 100 + 20, h + 135);
            return Box(b, n, BALL, LEAF2, 20, W * 45 / 100 - 20, h + 35, 130, W * 45 / 100 + 90, h + 135);
        }

        static int Fridge(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, split = h * 36 / 100, n = 0;
            n = Box(b, n, BAR, SHADOW, -D, -W + 4, 0, D - 60, W - 4, h - 6);
            n = Box(b, n, BAR, STEEL, -D, -W, 40, D - 80, W, h);
            n = Box(b, n, BAR, CHROME, D - 64, -W + 4, split + 6, D, -5, h);
            n = Box(b, n, BAR, CHROME, D - 64, 5, split + 6, D, W - 4, h);
            n = Box(b, n, BAR, CHROME, D - 64, -W + 4, 70, D, W - 4, split - 6);
            n = Rod(b, n, STONE, D + 40, -50, split + 120, D + 40, -50, h - 200, 30);
            n = Rod(b, n, STONE, D + 40, 50, split + 120, D + 40, 50, h - 200, 30);
            n = Rod(b, n, STONE, D + 40, -W + 120, split - 90, D + 40, W - 120, split - 90, 30);
            // water and ice in one door, a note and a drawing on the other
            n = Box(b, n, BAR, SCREEN, D - 5, -W + 110, h * 58 / 100, D + 4, -W + 300, h * 76 / 100);
            n = Box(b, n, BAR, WATER, D, -W + 130, h * 71 / 100, D + 7, -W + 280, h * 74 / 100);
            n = Box(b, n, BAR, YELLOW, D - 5, W - 190, h * 74 / 100, D + 3, W - 110, h * 79 / 100);
            return Box(b, n, BAR, WHITE, D - 5, W - 270, h * 60 / 100, D + 3, W - 130, h * 71 / 100);
        }

        static int OtherFridge(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            n = Box(b, n, BAR, SHADOW, -D, -W + 4, 0, D - 60, W - 4, h - 6);
            if (look == 4)
            {
                // bottles lying behind a glass door
                n = Box(b, n, BAR, BLACK, -D, -W, 0, D - 60, W, h);
                n = Box(b, n, BAR, CHROME, D - 40, -W, 90, D, -W + 45, h);
                n = Box(b, n, BAR, CHROME, D - 40, W - 45, 90, D, W, h);
                n = Box(b, n, BAR, CHROME, D - 40, -W + 45, 90, D, W - 45, 135);
                n = Box(b, n, BAR, CHROME, D - 40, -W + 45, h - 45, D, W - 45, h);
                n = Box(b, n, BAR, GLASS, D - 25, -W + 45, 135, D - 15, W - 45, h - 45);
                int rows = HBGrid.Round((h - 200) / 130.0), cols = w / 110;
                if (rows > 8) rows = 8;
                for (int k = 0; k < rows; k++)
                {
                    int z = 145 + (h - 200) * k / rows;
                    n = Box(b, n, BAR, WOOD, D - 58, -W + 50, z, D - 45, W - 50, z + 22);
                    for (int i = 0; i < cols; i++) { int y = -W + 50 + (w - 100) * (i * 2 + 1) / (cols * 2); n = Rod(b, n, (i + k) % 3 == 0 ? YELLOW : (i + k) % 3 == 1 ? BOOK : LEAF2, D - 60, y, z + 60, D - 46, y, z + 60, 66); }
                }
                return Rod(b, n, CHROME, D + 32, -W + 22, h * 35 / 100, D + 32, -W + 22, h * 75 / 100, 24);
            }
            n = Box(b, n, BAR, STEEL, -D, -W, 40, D - 80, W, h);
            if (look == 1)
            {
                // freezer on one side with ice and water, two long handles in the middle
                int at = -w * 8 / 100;
                n = Box(b, n, BAR, CHROME, D - 64, -W + 4, 70, D, at - 5, h);
                n = Box(b, n, BAR, CHROME, D - 64, at + 5, 70, D, W - 4, h);
                n = Rod(b, n, STONE, D + 40, at - 45, h * 25 / 100, D + 40, at - 45, h * 85 / 100, 30);
                n = Rod(b, n, STONE, D + 40, at + 45, h * 25 / 100, D + 40, at + 45, h * 85 / 100, 30);
                n = Box(b, n, BAR, SCREEN, D - 5, -W + 70, h * 52 / 100, D + 4, at - 95, h * 73 / 100);
                n = Box(b, n, BAR, SHADOW, D - 4, -W + 90, h * 53 / 100, D + 7, at - 115, h * 65 / 100);
                return Box(b, n, BAR, WATER, D, -W + 90, h * 67 / 100, D + 8, at - 115, h * 71 / 100);
            }
            int split = look == 2 ? h * 68 / 100 : h * 32 / 100, skin = look == 2 ? WHITE : CHROME;
            n = Box(b, n, BAR, skin, D - 64, -W + 4, 70, D, W - 4, split - 6);
            n = Box(b, n, BAR, skin, D - 64, -W + 4, split + 6, D, W - 4, h);
            if (look == 2)
            {
                n = Rod(b, n, STEEL, D + 36, -W + 55, split - 480, D + 36, -W + 55, split - 60, 28);
                n = Rod(b, n, STEEL, D + 36, -W + 55, split + 60, D + 36, -W + 55, h - 120, 28);
                n = Box(b, n, BAR, YELLOW, D - 5, W - 250, h * 52 / 100, D + 3, W - 170, h * 57 / 100);
                return Box(b, n, BAR, HOT, D - 5, W - 150, h * 48 / 100, D + 3, W - 90, h * 52 / 100);
            }
            n = Rod(b, n, STONE, D + 40, -W + 60, split + 100, D + 40, -W + 60, h - 350, 30);
            n = Rod(b, n, STONE, D + 40, -W + 120, split - 80, D + 40, W - 120, split - 80, 30);
            return Box(b, n, BAR, SCREEN, D - 5, W / 2 - 60, h * 82 / 100, D + 4, W / 2 + 60, h * 87 / 100);
        }

        static int Microwave(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, split = W * 45 / 100;
            n = Box(b, n, BAR, look == 0 ? STEEL : CHROME, -D, -W, look == 0 ? 15 : 0, D - 20, W, h);
            if (look == 0) n = HBFurniture.Legs(b, n, BLACK, -D + 40, -W + 40, D - 60, W - 40, 20, 30);
            n = Box(b, n, BAR, BLACK, D - 24, -W + 8, 20, D - 4, split, h - 10);
            n = Box(b, n, BAR, SCREEN, D - 8, -W + 55, 65, D, split - 45, h - 55);
            n = Box(b, n, OVAL, GLOW, -20, -W + 100, 75, D - 25, split - 90, 85); // the plate, lit
            n = Box(b, n, BAR, STEEL, D - 24, split + 6, 20, D - 4, W - 8, h - 10);
            n = Box(b, n, BAR, WATER, D - 8, split + 30, h * 78 / 100, D, W - 30, h * 90 / 100);
            for (int i = 0; i < 9; i++) { int y = split + 32 + (W - split - 64) * (i % 3) / 3, z = h * 30 / 100 + (h * 40 / 100) * (i / 3) / 3; n = Box(b, n, BAR, WHITE, D - 8, y, z, D - 1, y + (W - split - 64) / 3 - 7, z + h * 10 / 100); }
            n = Rod(b, n, WHITE, D + 22, split - 12, 60, D + 22, split - 12, h - 50, 20);
            if (look == 0) return n;
            n = Box(b, n, BAR, SHADOW, -D + 60, -W + 60, -6, D - 80, W - 60, 2); // the hood under it
            n = Twin(b, n, BAR, GLOW, D - 90, 100, -8, D - 40, 200, 0);
            for (int i = 0; i < 6; i++) n = Box(b, n, BAR, SHADOW, D - 21, -W + 40 + (w - 80) * i / 6, h - 8, D - 3, -W + 40 + (w - 80) * (i + 1) / 6 - 25, h - 2);
            return n;
        }

        static int RangeHood(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            if (look == 1)
            {
                n = Box(b, n, BAR, CHROME, -D, -W, h * 45 / 100, D - 120, W, h);
                n = Box(b, n, BAR, CHROME, -D, -W, 0, D, W, h * 48 / 100);
                n = Box(b, n, BAR, SHADOW, -D + 50, -W + 50, -5, D - 60, W - 50, 3);
                n = Twin(b, n, BAR, GLOW, D - 60, W * 40 / 100, -7, D - 20, W * 70 / 100, 1);
                for (int i = 0; i < 4; i++) n = Box(b, n, BAR, BLACK, D - 8, -80 + i * 42, h * 18 / 100, D + 3, -56 + i * 42, h * 32 / 100);
                return n;
            }
            int mat = look == 2 ? WOOD : CHROME, low = h * 14 / 100;
            n = Box(b, n, BAR, look == 2 ? WALNUT : CHROME, -D, -W, 0, D, W, low);
            // narrower in steps up to the duct
            int steps = 10, top = look == 2 ? h * 85 / 100 : h * 45 / 100;
            for (int i = 0; i < steps; i++)
            {
                int z0 = low + (top - low) * i / steps, z1 = low + (top - low) * (i + 1) / steps, y = W - (W - 160) * (i + 1) * 10 / (steps * 10 + 4), x = D - (D * 2 - 300) * (i + 1) * 10 / (steps * 10 + 4);
                if (look == 2) { y = W - W * 45 / 100 * (i + 1) / steps; x = D - D * 60 / 100 * (i + 1) / steps; }
                n = Box(b, n, BAR, mat, -D, -y, z0, x, y, z1 + 1);
            }
            n = Box(b, n, BAR, mat, -D, look == 2 ? -W * 55 / 100 : -160, top - 5, look == 2 ? D - D * 60 / 100 : -D + 300, look == 2 ? W * 55 / 100 : 160, h);
            if (look == 2) n = Box(b, n, BAR, WALNUT, -D, -W * 60 / 100, h - 45, D - D * 50 / 100, W * 60 / 100, h);
            n = Box(b, n, BAR, SHADOW, -D + 50, -W + 50, -5, D - 60, W - 50, 3);
            n = Twin(b, n, BAR, GLOW, D - 60, W * 40 / 100, -7, D - 20, W * 70 / 100, 1);
            if (look == 0) for (int i = 0; i < 4; i++) n = Box(b, n, BAR, BLACK, D - 8, -80 + i * 42, low * 35 / 100, D + 3, -56 + i * 42, low * 70 / 100);
            return n;
        }

        static int OtherDishwasher(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            n = Box(b, n, BAR, SHADOW, -D, -W + 10, 0, D - 90, W - 10, 105);
            n = Box(b, n, BAR, SHADOW, -D, -W + 1, 95, D - 45, W - 1, h - 38);
            n = Box(b, n, BAR, STONE, -D, -W, h - 40, D, W, h);
            if (look == 1)
            {
                // looks like the cupboards; only the light on the floor gives it away
                n = Box(b, n, BAR, PAINT, D - 48, -W + 5, 105, D - 26, W - 5, h - 48);
                n = Box(b, n, BAR, SHADOW, D - 28, -W + 62, 162, D - 25, W - 62, h - 205);
                n = Box(b, n, BAR, PAINT, D - 30, -W + 66, 166, D - 23, W - 66, h - 209);
                n = Rod(b, n, CHROME, D + 2, -110, h - 120, D + 2, 110, h - 120, 18);
                return Box(b, n, BAR, HBGeom.M_COLD, D - 20, -20, 0, D + 30, 20, 3);
            }
            for (int i = 0; i < 2; i++)
            {
                int z0 = i == 0 ? 110 : (h + 60) / 2 + 6, z1 = i == 0 ? (h + 60) / 2 : h - 48;
                n = Box(b, n, BAR, CHROME, D - 48, -W + 6, z0, D - 26, W - 6, z1);
                n = Rod(b, n, STEEL, D + 10, -W + 60, z1 - 60, D + 10, W - 60, z1 - 60, 30);
                n = Box(b, n, BAR, LEAF2, D - 28, W - 90, z1 - 130, D - 22, W - 60, z1 - 110);
            }
            return n;
        }

        static int Dishwasher(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            n = Box(b, n, BAR, SHADOW, -D, -W + 10, 0, D - 90, W - 10, 105);
            n = Box(b, n, BAR, SHADOW, -D, -W + 1, 95, D - 45, W - 1, h - 38);
            n = Box(b, n, BAR, STONE, -D, -W, h - 40, D, W, h);
            n = Box(b, n, BAR, CHROME, D - 48, -W + 6, 110, D - 26, W - 6, h - 160);
            n = Box(b, n, BAR, SCREEN, D - 48, -W + 6, h - 152, D - 26, W - 6, h - 48);
            n = Rod(b, n, STEEL, D + 12, -W + 60, h - 200, D + 12, W - 60, h - 200, 34);
            for (int i = 0; i < 4; i++) n = Box(b, n, BAR, i == 0 ? LEAF2 : WHITE, D - 30, W - 190 + i * 38, h - 112, D - 22, W - 170 + i * 38, h - 92);
            // a plate and a glass as a sign on the door
            n = Rod(b, n, WHITE, D - 28, -60, h * 42 / 100, D - 20, -60, h * 42 / 100, 190);
            n = Rod(b, n, WATER, D - 28, -60, h * 42 / 100, D - 16, -60, h * 42 / 100, 120);
            return Box(b, n, BAR, WATER, D - 28, 80, h * 34 / 100, D - 18, 150, h * 50 / 100);
        }

        // A top from back (x0) to front (x1) with a hole in it, and the bowl in the hole. half: half the bowl's width,
        // a and e where it begins and ends. top false leaves out the two strips beside the hole. low: how deep it is.
        static int Basin(int[] b, int n, int top, int bowl, int x1, int x0, int W, int y, int half, int a, int e, int h, bool sides)
        {
            const int DEEP = 150, T = 40;
            int low = h - DEEP, mid = (a + e) / 2;
            if (sides)
            {
                n = Box(b, n, BAR, top, x0, -W, h - T, a, W, h);
                n = Box(b, n, BAR, top, e, -W, h - T, x1, W, h);
                n = Box(b, n, BAR, top, a, -W, h - T, e, y - half, h);
                n = Box(b, n, BAR, top, a, y + half, h - T, e, W, h);
            }
            n = Box(b, n, BAR, bowl, a, y - half, low - 15, e, y + half, low);
            n = Box(b, n, BAR, bowl, a - 14, y - half - 14, low, a, y + half + 14, h + 10);
            n = Box(b, n, BAR, bowl, e, y - half - 14, low, e + 14, y + half + 14, h + 10);
            n = Box(b, n, BAR, bowl, a, y - half - 14, low, e, y - half, h + 10);
            n = Box(b, n, BAR, bowl, a, y + half, low, e, y + half + 14, h + 10);
            return Box(b, n, OVAL, SHADOW, mid - 30, y - 30, low, mid + 30, y + 30, low + 5);
        }

        // A round basin standing on the top.
        static int Vessel(int[] b, int n, int x, int y, int h)
        {
            n = Box(b, n, OVAL, CERAMIC, x - 150, y - 200, h - 5, x + 150, y + 200, h + 110);
            n = Box(b, n, OVAL, PANEL, x - 130, y - 180, h, x + 130, y + 180, h + 113);
            n = Box(b, n, OVAL, WATER, x - 115, y - 160, h, x + 115, y + 160, h + 115);
            return Box(b, n, OVAL, CHROME, x - 20, y - 20, h, x + 20, y + 20, h + 119);
        }

        // In a cupboard. Up to 700 wide look 0 is a bathroom vanity with a mirror, wider a kitchen sink in a stone top.
        static int Sink(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            bool kitchen = look == 1 || look == 2 || (look == 0 && w > 700), vessel = look == 3 || look == 4;
            int skin = look == 2 ? WHITE : kitchen ? PAINT : vessel ? WALNUT : WOOD, top = look == 2 ? WOOD : kitchen ? STONE : CERAMIC, bowl = kitchen && look != 2 ? CHROME : CERAMIC;
            n = Box(b, n, BAR, SHADOW, -D, -W + 10, 0, D - 90, W - 10, 100);
            n = Box(b, n, BAR, SHADOW, -D, -W + 1, 95, D - 45, W - 1, h - 170);
            n = Twin(b, n, BAR, skin, -D, W - 16, 95, D - 48, W, h - 38);
            int doors = w < 500 ? 1 : w > 1300 ? 4 : 2;
            if (look != 2) n = Box(b, n, BAR, skin, D - 50, -W + 6, h - 165, D - 26, W - 6, h - 46);
            n = HBFurniture.Fronts(b, n, skin, D - 40, -W, W, 105, h - (look == 2 ? 275 : 175), doors, false);
            int x0 = -D + 130, x1 = D - 70, half = w - 160 < 560 ? (w - 160) / 2 : 280;
            if (vessel)
            {
                n = Box(b, n, BAR, WHITE, -D, -W, h - 40, D, W, h);
                n = Box(b, n, BAR, WHITE, -D, -W, h, -D + 15, W, h + 90); // splash back
                int count = look == 4 ? 2 : 1;
                for (int i = 0; i < count; i++)
                {
                    int y = count == 1 ? 0 : i == 0 ? -W / 2 : W / 2;
                    n = Vessel(b, n, 30, y, h);
                    n = Rod(b, n, CHROME, -D + 70, y, h, -D + 70, y, h + 230, 32);
                    n = Rod(b, n, CHROME, -D + 60, y, h + 225, -D + 200, y, h + 215, 28);
                    n = Rod(b, n, CHROME, -D + 70, y, h + 230, -D + 100, y, h + 290, 16);
                }
                return n;
            }
            if (look == 1)
            {
                // two bowls side by side share the top
                half = (w - 170) / 2 < 370 ? (w - 170) / 2 : 370;
                n = Basin(b, n, top, bowl, D, -D, W, 0, half, x0, x1, h, true);
                n = Box(b, n, BAR, bowl, x0, -12, h - 150, x1, 12, h - 10);
                n = Box(b, n, OVAL, SHADOW, (x0 + x1) / 2 - 30, half / 2 - 30, h - 150, (x0 + x1) / 2 + 30, half / 2 + 30, h - 144);
                n = Tap(b, n, -D + 60, 0, h, 330, (x0 + x1) / 2 + D - 60);
                return Rod(b, n, YELLOW, -D + 60, half - 40, h, -D + 60, half - 40, h + 160, 55);
            }
            if (look == 2)
            {
                // the white front of the bowl shows below the top
                half = (w - 90) / 2;
                x1 = D - 20;
                n = Box(b, n, BAR, top, -D, -W, h - 40, x0, W, h);
                n = Twin(b, n, BAR, top, x0, half + 10, h - 40, D, W, h);
                n = Basin(b, n, top, CERAMIC, D, -D, W, 0, half, x0, x1, h - 8, false);
                n = Box(b, n, BAR, CERAMIC, D - 40, -half - 14, h - 260, D + 14, half + 14, h + 2);
                n = Rod(b, n, BRASS, -D + 60, 0, h, -D + 60, 0, h + 330, 36);
                n = Rod(b, n, BRASS, -D + 50, 0, h + 325, -D + 260, 0, h + 325, 30);
                n = Rod(b, n, BRASS, -D + 250, 0, h + 325, -D + 250, 0, h + 240, 30);
                return Twin(b, n, OVAL, BRASS, -D + 38, 80, h, -D + 82, 124, h + 60);
            }
            n = Basin(b, n, top, bowl, D, -D, W, 0, half, x0, x1, h, true);
            n = Tap(b, n, -D + 60, 0, h, 230, (x0 + x1) / 2 + D - 60);
            if (kitchen) return Rod(b, n, LEAF2, -D + 60, half - 10, h, -D + 60, half - 10, h + 170, 55); // dish soap
            n = Box(b, n, BAR, WOOD, -D, -W + 20, h + 300, -D + 22, W - 20, h + 1000);
            n = Box(b, n, BAR, HBProps.P_MIRROR, -D + 18, -W + 55, h + 335, -D + 26, W - 55, h + 965);
            return Rod(b, n, GLOW, -D + 60, -W + 80, h + 1050, -D + 60, W - 80, h + 1050, 50);
        }

        static int Pedestal(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            n = Box(b, n, OVAL, CERAMIC, -D + 90, -110, 0, D - 140, 110, 50);
            n = Box(b, n, TAPER, CERAMIC, -D + 100, -100, 40, D - 150, 100, h - 330);
            n = Box(b, n, TAPER, CERAMIC, -D + 115, -85, 200, D - 165, 85, h - 140);
            n = Box(b, n, BALL, CERAMIC, -D + 40, -W + 50, h - 260, D - 40, W - 50, h + 20);
            n = Box(b, n, SOFT, CERAMIC, -D, -W, h - 130, D - 90, W, h);
            n = Box(b, n, OVAL, CERAMIC, -D + 60, -W + 20, h - 130, D, W - 20, h);
            n = Box(b, n, OVAL, PANEL, -D + 125, -W + 80, h - 40, D - 45, W - 80, h + 3);
            n = Box(b, n, OVAL, WATER, -D + 145, -W + 105, h - 40, D - 65, W - 105, h + 6);
            return Tap(b, n, -D + 65, 0, h, 150, 170);
        }

        // Plastic tub on four legs, for the laundry or garage.
        static int Tub(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            n = HBFurniture.Legs(b, n, STEEL, -D + 40, -W + 40, D - 40, W - 40, h - 330, 45);
            n = Box(b, n, BAR, WHITE, -D + 15, -W + 15, h - 360, D - 15, W - 15, h - 320);
            n = Twin(b, n, BAR, WHITE, -D, W - 35, h - 350, D, W, h);
            n = Box(b, n, BAR, WHITE, -D, -W + 35, h - 350, -D + 80, W - 35, h);
            n = Box(b, n, BAR, WHITE, D - 35, -W + 35, h - 350, D, W - 35, h);
            n = Box(b, n, BAR, WATER, -D + 80, -W + 35, h - 330, D - 35, W - 35, h - 150);
            n = Rod(b, n, SHADOW, 0, 0, h - 355, 0, 0, h - 480, 60);
            n = Rod(b, n, SHADOW, 0, 0, h - 475, -D + 10, 0, h - 475, 60);
            return Tap(b, n, -D + 40, 0, h, 180, 220);
        }

        static int Toilet(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, seat = h * 54 / 100, bowl = W * 80 / 100, n = 0;
            n = Box(b, n, SOFT, CERAMIC, -D, -W + 15, seat - 60, -D + 190, W - 15, h - 25);
            n = Box(b, n, SOFT, CERAMIC, -D, -W, h - 45, -D + 200, W, h);
            n = Box(b, n, OVAL, CHROME, -D + 65, -30, h - 5, -D + 125, 30, h + 12);
            n = Box(b, n, OVAL, CERAMIC, -D + 170, -bowl * 65 / 100, 0, D - 110, bowl * 65 / 100, seat - 120);
            n = Box(b, n, BAR, CERAMIC, -D + 60, -bowl * 50 / 100, 0, 0, bowl * 50 / 100, seat - 60);
            n = Box(b, n, OVAL, CERAMIC, -D + 170, -bowl, seat - 150, D, bowl, seat - 28);
            // a dark gap, the seat, then the hollow and the water in it
            n = Box(b, n, OVAL, STEEL, -D + 185, -bowl + 14, seat - 30, D - 14, bowl - 14, seat - 20);
            n = Box(b, n, OVAL, CERAMIC, -D + 180, -bowl + 4, seat - 20, D - 4, bowl - 4, seat);
            n = Box(b, n, OVAL, STEEL, -D + 240, -bowl * 62 / 100, seat - 5, D - 75, bowl * 62 / 100, seat + 3);
            n = Box(b, n, OVAL, WATER, -D + 262, -bowl * 52 / 100, seat - 5, D - 95, bowl * 52 / 100, seat + 5);
            // lid up against the tank
            return Rod(b, n, WHITE, -D + 200, 0, seat + bowl * 95 / 100, -D + 222, 0, seat + bowl * 95 / 100, bowl * 2 - 20);
        }

        // The bowl with seat and water from x0 (where it leaves the wall or tank) to the front, its rim at z.
        static int Bowl(int[] b, int n, int x0, int x1, int half, int z, bool foot)
        {
            if (foot) { n = Box(b, n, OVAL, CERAMIC, x0, -half * 70 / 100, 0, x1 - 90, half * 70 / 100, z - 100); n = Box(b, n, SOFT, CERAMIC, x0 - 60, -half * 68 / 100, 0, x0 + 160, half * 68 / 100, z - 30); }
            n = Box(b, n, OVAL, CERAMIC, x0, -half, z - 150, x1, half, z - 28);
            n = Box(b, n, OVAL, STEEL, x0 + 12, -half + 12, z - 30, x1 - 12, half - 12, z - 20);
            n = Box(b, n, OVAL, CERAMIC, x0 + 6, -half + 4, z - 20, x1 - 4, half - 4, z);
            n = Box(b, n, OVAL, STEEL, x0 + 65, -half * 62 / 100, z - 5, x1 - 75, half * 62 / 100, z + 3);
            return Box(b, n, OVAL, WATER, x0 + 85, -half * 52 / 100, z - 5, x1 - 95, half * 52 / 100, z + 5);
        }

        static int OtherToilet(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, z = 420;
            if (look == 1)
            {
                // tank and bowl in one smooth piece, hidden foot
                n = Box(b, n, SOFT, CERAMIC, -D, -W * 85 / 100, 0, D - 170, W * 85 / 100, z - 40);
                n = Box(b, n, SOFT, CERAMIC, -D, -W, z - 110, -D + 210, W, h * 92 / 100);
                n = Box(b, n, OVAL, CHROME, -D + 80, -28, h * 92 / 100 - 5, -D + 136, 28, h * 92 / 100 + 10);
                n = Bowl(b, n, -D + 170, D, W * 82 / 100, z, false);
                return Rod(b, n, WHITE, -D + 212, 0, z + W * 75 / 100, -D + 228, 0, z + W * 75 / 100, W * 150 / 100);
            }
            if (look == 2)
            {
                // nothing touches the floor; the plate with two buttons is on the wall
                n = Box(b, n, BAR, PANEL, -D, -W, 0, -D + 30, W, h + 350);
                n = Bowl(b, n, -D + 25, D, W * 95 / 100, z, false);
                n = Box(b, n, SOFT, CERAMIC, -D + 20, -W * 80 / 100, z - 230, D - 170, W * 80 / 100, z - 40);
                n = Box(b, n, BAR, CHROME, -D + 25, -120, h + 130, -D + 38, 120, h + 280);
                n = Box(b, n, BAR, WHITE, -D + 30, -100, h + 150, -D + 44, 5, h + 260);
                return Box(b, n, BAR, WHITE, -D + 30, 15, h + 150, -D + 44, 100, h + 260);
            }
            // bidet: a low bowl without seat or tank, tap at the back
            n = Box(b, n, OVAL, CERAMIC, -D + 60, -W * 70 / 100, 0, D - 70, W * 70 / 100, h - 60);
            n = Box(b, n, SOFT, CERAMIC, -D, -W * 95 / 100, 60, -D + 260, W * 95 / 100, h);
            n = Box(b, n, OVAL, CERAMIC, -D + 40, -W, h - 150, D, W, h);
            n = Box(b, n, OVAL, STEEL, -D + 150, -W + 45, h - 20, D - 45, W - 45, h + 3);
            n = Box(b, n, OVAL, WATER, -D + 165, -W + 60, h - 20, D - 60, W - 60, h + 5);
            return Tap(b, n, -D + 70, 0, h, 110, 130);
        }

        static int ShowerHead(int[] b, int n, int x, int y, int h)
        {
            int valve = h / 2;
            n = Rod(b, n, CHROME, x + 30, y, valve, x + 30, y, h - 90, 30);
            n = Rod(b, n, CHROME, x + 30, y, h - 90, x + 280, y, h - 90, 28);
            n = Box(b, n, OVAL, CHROME, x + 170, y - 115, h - 135, x + 400, y + 115, h - 100);
            n = Rod(b, n, CHROME, x, y, valve, x + 50, y, valve, 110);
            n = Box(b, n, BALL, HOT, x + 40, y - 80, valve - 25, x + 90, y - 30, valve + 25);
            return Box(b, n, BALL, COLD, x + 40, y + 30, valve - 25, x + 90, y + 80, valve + 25);
        }

        // Tiled wall at the back of a shower, joints showing.
        static int Tiles(int[] b, int n, int D, int W, int z0, int h, int mat)
        {
            n = Box(b, n, BAR, mat, -D, -W, z0, -D + 20, W, h);
            for (int i = 1; i < 6; i++) n = Box(b, n, BAR, WHITE, -D + 15, -W, z0 + (h - z0) * i / 6, -D + 23, W, z0 + (h - z0) * i / 6 + 7);
            for (int i = 1; i < 4; i++) n = Box(b, n, BAR, WHITE, -D + 15, -W + W * 2 * i / 4 - 4, z0, -D + 22, -W + W * 2 * i / 4 + 4, h);
            return n;
        }

        static int OtherShower(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            if (look == 1)
            {
                // level floor with a slot drain, one sheet of glass, open beside it
                n = Box(b, n, BAR, STONE, -D, -W, 0, D, W, 12);
                n = Box(b, n, BAR, CHROME, -D + 60, -W + 60, 10, -D + 120, W - 60, 16);
                n = Tiles(b, n, D, W, 10, h, HBProps.P_GREY);
                n = Box(b, n, BAR, GLASS, D - 16, -W, 12, D - 4, W * 20 / 100, h - 40);
                n = Box(b, n, BAR, BLACK, D - 20, W * 20 / 100, 12, D, W * 20 / 100 + 16, h - 40);
                n = Box(b, n, BAR, BLACK, D - 20, -W, h - 42, D, W * 20 / 100 + 16, h - 26);
                n = Rod(b, n, BLACK, D - 10, W * 20 / 100, h - 34, -D, W * 20 / 100, h - 34, 18);
                n = ShowerHead(b, n, -D + 20, -W / 2, h);
                return Box(b, n, BAR, SHADOW, -D + 18, W * 30 / 100, h * 55 / 100, -D + 26, W * 75 / 100, h * 70 / 100); // niche
            }
            if (look == 2)
            {
                // back corner at (-x, -y); the front is cut off at an angle where the door is
                int cut = w < d ? w / 2 : d / 2;
                n = Box(b, n, BAR, CERAMIC, -D, -W, 0, D - cut, W, 90);
                for (int i = 0; i < 5; i++) n = Box(b, n, BAR, CERAMIC, D - cut + cut * i / 5, -W, 0, D - cut + cut * (i + 1) / 5, W - cut * (i * 2 + 1) / 10, 90);
                n = Box(b, n, OVAL, SHADOW, -90, -90, 88, 0, 0, 96);
                n = Box(b, n, BAR, WATER, -D, -W, 90, -D + 20, W, h);
                n = Box(b, n, BAR, WATER, -D + 20, -W, 90, D, -W + 20, h);
                for (int i = 1; i < 5; i++) { int z = 90 + (h - 90) * i / 5; n = Box(b, n, BAR, WHITE, -D + 15, -W + 18, z, -D + 23, W, z + 7); n = Box(b, n, BAR, WHITE, -D + 20, -W + 15, z, D, -W + 23, z + 7); }
                n = Box(b, n, BAR, GLASS, -D + 20, W - 22, 95, D - cut, W - 10, h - 30);
                n = Box(b, n, BAR, GLASS, D - 22, -W + 20, 95, D - 10, W - cut, h - 30);
                n = HBProps.Slab(b, n, GLASS, D - cut, W - 16, 95, D - 16, W - cut, h - 30, 12);
                n = Rod(b, n, CHROME, D - cut, W - 16, 90, D - cut, W - 16, h, 34);
                n = Rod(b, n, CHROME, D - 16, W - cut, 90, D - 16, W - cut, h, 34);
                n = Rod(b, n, CHROME, -D, W - 16, h - 18, D - cut, W - 16, h - 18, 34);
                n = Rod(b, n, CHROME, D - 16, -W, h - 18, D - 16, W - cut, h - 18, 34);
                n = Rod(b, n, CHROME, D - cut, W - 16, h - 18, D - 16, W - cut, h - 18, 34);
                n = Rod(b, n, BLACK, D - 60, W - cut + 90, h * 42 / 100, D - 60, W - cut + 90, h * 58 / 100, 26);
                return ShowerHead(b, n, -D + 20, -W / 3, h);
            }
            if (look == 3)
            {
                n = Box(b, n, BAR, CERAMIC, -D, -W, 0, D, W, 130);
                n = Box(b, n, BAR, STEEL, -D + 70, -W + 70, 125, D - 70, W - 70, 134);
                n = Tiles(b, n, D, W, 130, h, WHITE);
                n = Twin(b, n, BAR, WHITE, -D + 20, W - 20, 130, D - 30, W, h);
                n = Rod(b, n, CHROME, D - 30, -W, h - 60, D - 30, W, h - 60, 28);
                // drawn half shut, in folds
                for (int i = 0; i < 7; i++) n = Box(b, n, OVAL, i % 2 == 0 ? FABRIC : LINEN, D - 62, -W + 15 + w * i * 8 / 100, 150, D, -W + 15 + w * (i + 1) * 8 / 100 + 25, h - 70);
                return ShowerHead(b, n, -D + 20, 0, h);
            }
            n = Box(b, n, BAR, STONE, -D, -W, 0, D, W, 100);
            n = Box(b, n, BAR, PANEL, -D + 20, -W + 20, 95, D - 60, W - 20, 104);
            n = Box(b, n, BAR, CHROME, -60, -60, 100, 60, 60, 108);
            n = Tiles(b, n, D, W, 100, h, CREAM);
            n = Box(b, n, BAR, CREAM, -D + 20, -W, 100, D - 30, -W + 20, h);
            n = Box(b, n, BAR, CREAM, -D + 20, -W + 20, 100, D - 70, -W + 380 < 0 ? -W + 380 : 0, 480); // bench
            n = Box(b, n, BAR, STONE, -D + 20, -W + 20, 480, D - 60, -W + 390 < 0 ? -W + 390 : 10, 510);
            n = Box(b, n, BAR, GLASS, D - 24, -W, 100, D - 12, 0, h - 40);
            n = Box(b, n, BAR, GLASS, D - 24, 6, 105, D - 12, W - 5, h - 40);
            n = Box(b, n, BAR, GLASS, -D + 20, W - 17, 100, D - 24, W - 5, h - 40);
            n = Rod(b, n, CHROME, D + 20, 60, h * 40 / 100, D + 20, 60, h * 62 / 100, 26);
            n = Twin(b, n, BAR, CHROME, D - 30, W - 30, h * 25 / 100, D - 6, W - 5, h * 29 / 100);
            n = ShowerHead(b, n, -D + 20, W * 35 / 100, h);
            return Box(b, n, BAR, SHADOW, -D + 18, -W + 80, h * 50 / 100, -D + 26, -W * 15 / 100, h * 63 / 100);
        }

        static int Shower(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, valve = h / 2;
            n = Box(b, n, BAR, CERAMIC, -D, -W, 0, D, W, 90);
            n = Box(b, n, BAR, STEEL, -D + 60, -W + 60, 85, D - 60, W - 60, 94);
            n = Box(b, n, OVAL, SHADOW, -50, -50, 90, 50, 50, 98);
            n = Box(b, n, BAR, WATER, -D, -W, 90, -D + 20, W, h); // tiled back
            for (int i = 1; i < 5; i++) n = Box(b, n, BAR, WHITE, -D + 15, -W, 90 + (h - 90) * i / 5, -D + 24, W, 98 + (h - 90) * i / 5);
            n = Box(b, n, BAR, WHITE, -D + 15, -W / 3 - 4, 90, -D + 24, -W / 3 + 4, h);
            n = Box(b, n, BAR, WHITE, -D + 15, W / 3 - 4, 90, -D + 24, W / 3 + 4, h);
            // frame, glass on three sides
            n = Rod(b, n, CHROME, D - 18, -W + 18, 90, D - 18, -W + 18, h, 36);
            n = Rod(b, n, CHROME, D - 18, W - 18, 90, D - 18, W - 18, h, 36);
            n = Rod(b, n, CHROME, D - 18, -W + 18, h - 18, D - 18, W - 18, h - 18, 36);
            n = Rod(b, n, CHROME, -D, -W + 18, h - 18, D - 18, -W + 18, h - 18, 36);
            n = Rod(b, n, CHROME, -D, W - 18, h - 18, D - 18, W - 18, h - 18, 36);
            n = Box(b, n, BAR, GLASS, D - 24, -W + 30, 95, D - 14, W - 30, h - 30);
            n = Box(b, n, BAR, GLASS, -D + 25, -W + 12, 95, D - 30, -W + 22, h - 30);
            n = Box(b, n, BAR, GLASS, -D + 25, W - 22, 95, D - 30, W - 12, h - 30);
            n = Rod(b, n, BLACK, D + 20, W / 2, h * 40 / 100, D + 20, W / 2, h * 60 / 100, 28);
            // riser, arm, head, valve
            n = Rod(b, n, CHROME, -D + 50, 0, valve, -D + 50, 0, h - 90, 30);
            n = Rod(b, n, CHROME, -D + 50, 0, h - 90, -D + 300, 0, h - 90, 28);
            n = Box(b, n, OVAL, CHROME, -D + 190, -115, h - 135, -D + 420, 115, h - 100);
            n = Rod(b, n, CHROME, -D + 20, 0, valve, -D + 70, 0, valve, 110);
            n = Box(b, n, BALL, HOT, -D + 60, -80, valve - 25, -D + 110, -30, valve + 25);
            return Box(b, n, BALL, COLD, -D + 60, 30, valve - 25, -D + 110, 80, valve + 25);
        }

        // Long from back to front; the taps are at the back. Look 4 has a shower over it and a glass screen.
        static int Bath(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, water = h - 130;
            const int RIM = 70;
            n = Box(b, n, BAR, PANEL, -D + 12, -W + 12, 0, D - 12, -W + RIM, h - 40);
            n = Box(b, n, BAR, PANEL, -D + 12, W - RIM, 0, D - 12, W - 12, h - 40);
            n = Box(b, n, BAR, PANEL, -D + 12, -W + RIM, 0, -D + RIM, W - RIM, h - 40);
            n = Box(b, n, BAR, PANEL, D - RIM, -W + RIM, 0, D - 12, W - RIM, h - 40);
            n = Box(b, n, BAR, CERAMIC, -D, -W, h - 50, D, -W + RIM + 8, h);
            n = Box(b, n, BAR, CERAMIC, -D, W - RIM - 8, h - 50, D, W, h);
            n = Box(b, n, BAR, CERAMIC, -D, -W + RIM, h - 50, -D + RIM + 60, W - RIM, h);
            n = Box(b, n, BAR, CERAMIC, D - RIM - 20, -W + RIM, h - 50, D, W - RIM, h);
            // the inside, down to the water
            n = Box(b, n, BAR, CERAMIC, -D + RIM, -W + RIM, water - 60, -D + RIM + 60, W - RIM, h - 40);
            n = Box(b, n, BAR, CERAMIC, D - RIM - 20, -W + RIM, water - 60, D - RIM, W - RIM, h - 40);
            n = Box(b, n, BAR, WATER, -D + RIM + 60, -W + RIM, water - 40, D - RIM - 20, W - RIM, water);
            n = Box(b, n, BALL, WHITE, D - 420, -170, water - 60, D - 130, 90, water + 60); // foam
            n = Box(b, n, BALL, WHITE, D - 330, -40, water - 60, D - 110, 200, water + 40);
            n = Box(b, n, BALL, YELLOW, 60, 40, water - 10, 150, 110, water + 70); // duck
            n = Box(b, n, BALL, YELLOW, 115, 52, water + 45, 170, 98, water + 105);
            if (look == 0) return Tap(b, n, -D + 65, 0, h - 5, 190, 180);
            const int HIGH = 2050;
            n = Box(b, n, BAR, WATER, -D, -W, h, -D + 20, W, HIGH);
            for (int i = 1; i < 6; i++) n = Box(b, n, BAR, WHITE, -D + 15, -W, h + (HIGH - h) * i / 6, -D + 24, W, h + (HIGH - h) * i / 6 + 7);
            n = Box(b, n, BAR, GLASS, -D + 20, W - 30, h, -D + 20 + d * 50 / 100, W - 20, HIGH - 60);
            n = Rod(b, n, CHROME, -D + 25 + d * 50 / 100, W - 25, h, -D + 25 + d * 50 / 100, W - 25, HIGH - 50, 26);
            n = Rod(b, n, CHROME, -D + 20, 0, h + 90, -D + 190, 0, h + 80, 44); // spout
            n = Rod(b, n, CHROME, -D + 20, 0, h + 350, -D + 60, 0, h + 350, 130);
            n = Rod(b, n, CHROME, -D + 20, 0, HIGH - 90, -D + 230, 0, HIGH - 100, 28);
            return Box(b, n, OVAL, CHROME, -D + 160, -90, HIGH - 150, -D + 340, 90, HIGH - 115);
        }

        static int OtherBath(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            if (look == 3)
            {
                // fills a corner at (-x, -y), a curved step at the front; jets
                int R = w < d ? W : D;
                n = Box(b, n, BAR, PANEL, -D + 5, -W + 5, 0, D - R, W - 5, h - 45);
                n = Box(b, n, BAR, PANEL, -D + 5, -W + 5, 0, D - 5, W - R, h - 45);
                n = Box(b, n, OVAL, PANEL, D - R * 2 + 5, W - R * 2 + 5, 0, D - 5, W - 5, h - 45);
                n = Box(b, n, BAR, CERAMIC, -D, -W, h - 50, D - R, W, h);
                n = Box(b, n, BAR, CERAMIC, -D, -W, h - 49, D, W - R, h - 1);
                n = Box(b, n, OVAL, CERAMIC, D - R * 2, W - R * 2, h - 50, D, W, h);
                n = Box(b, n, OVAL, STEEL, -D + 190, -W + 190, h - 10, D - 90, W - 90, h + 4);
                n = Box(b, n, OVAL, WATER, -D + 210, -W + 210, h - 10, D - 110, W - 110, h + 7);
                for (int i = 0; i < 6; i++) { int x = HBGrid.Round(50 + HBStore.Cos(i * 60 + 15) * (D - 300)), y = HBGrid.Round(50 + HBStore.Sin(i * 60 + 15) * (W - 300)); n = Box(b, n, BALL, WHITE, x - 70, y - 70, h - 20, x + 70, y + 70, h + 28); }
                n = Rod(b, n, CHROME, -D + 100, -W + 100, h, -D + 100, -W + 100, h + 190, 36);
                n = Rod(b, n, CHROME, -D + 92, -W + 92, h + 185, -D + 230, -W + 230, h + 170, 32);
                n = Box(b, n, OVAL, HOT, -D + 170, -W + 50, h, -D + 215, -W + 95, h + 50);
                return Box(b, n, OVAL, COLD, -D + 50, -W + 170, h, -D + 95, -W + 215, h + 50);
            }
            bool claw = look == 2;
            int foot = claw ? 170 : 0;
            if (claw)
            {
                for (int k = -1; k <= 1; k += 2)
                {
                    n = Twin(b, n, BALL, BRASS, k * D * 62 / 100 - 45, W * 62 / 100 - 45, 0, k * D * 62 / 100 + 45, W * 62 / 100 + 45, 75);
                    n = Twin(b, n, BALL, BRASS, k * D * 62 / 100 - 35, W * 58 / 100 - 35, 45, k * D * 62 / 100 + 35, W * 58 / 100 + 35, 235);
                }
                // the belly, wider the higher
                for (int i = 0; i < 4; i++) { int k = i == 0 ? 170 : i == 1 ? 105 : i == 2 ? 70 : 48; n = Box(b, n, OVAL, HBProps.P_DENIM, -D + k * 2, -W + k, foot - 30 + (h - foot) * i / 6, D - k * 2, W - k, foot - 30 + (h - foot) * (i + 1) / 6 + 5); }
            }
            else n = Box(b, n, OVAL, CERAMIC, -D + 60, -W + 60, 0, D - 60, W - 60, h - 60);
            // sides that widen to the rim
            n = Box(b, n, OVAL, claw ? HBProps.P_DENIM : CERAMIC, -D + 35, -W + 35, claw ? h * 58 / 100 : h * 30 / 100, D - 35, W - 35, h - 30);
            if (!claw) n = Box(b, n, OVAL, CERAMIC, -D + 15, -W + 15, h * 65 / 100, D - 15, W - 15, h - 15);
            n = Box(b, n, OVAL, CERAMIC, -D, -W, h - 45, D, W, h);
            n = Box(b, n, OVAL, STEEL, -D + 65, -W + 65, h - 10, D - 65, W - 65, claw ? h + 3 : h + 2);
            n = Box(b, n, OVAL, WATER, -D + 85, -W + 85, h - 10, D - 85, W - 85, claw ? h + 6 : h + 5);
            // the tap stands on the floor beside it
            int metal = claw ? BRASS : CHROME, y0 = claw ? 0 : -W + 25, x0 = claw ? -D + 30 : 40;
            if (claw) { n = Rod(b, n, metal, x0, 0, h, x0, 0, h + 230, 34); n = Rod(b, n, metal, x0, 0, h + 220, x0 + 220, 0, h + 190, 30); n = Rod(b, n, metal, x0, -110, h + 120, x0, 110, h + 120, 24); return Twin(b, n, BALL, WHITE, x0 - 25, 100, h + 95, x0 + 25, 150, h + 145); }
            n = Rod(b, n, metal, x0, y0, 0, x0, y0, h + 330, 36);
            n = Rod(b, n, metal, x0, y0, h + 325, x0, y0 + 210, h + 325, 32);
            n = Rod(b, n, metal, x0, y0 + 200, h + 325, x0, y0 + 200, h + 260, 30);
            n = Box(b, n, OVAL, metal, x0 - 90, y0 - 90 < -W ? -W : y0 - 90, 0, x0 + 90, y0 + 90, 10);
            return Box(b, n, SOFT, LINEN, D - 330, W - 110, h - 260, D - 130, W + 8, h + 14); // towel over the side
        }
    }
}
