namespace HouseBuilder
{
    /// The shape of everything with water, gas or a plug, and the cabinets beside them, as solids in the
    /// piece's own frame; see HBProps for the frame. Fronts carry the doors, handles and dials at +x.
    public static class HBFixtures
    {
        const int BAR = HBGeom.BAR, OVAL = HBProps.OVAL, SOFT = HBProps.SOFT, BALL = HBProps.BALL;
        const int WOOD = HBProps.P_WOOD, WALNUT = HBProps.P_WALNUT, WHITE = HBProps.P_WHITE, STEEL = HBProps.P_STEEL, BLACK = HBProps.P_BLACK, CHROME = HBProps.P_CHROME,
            CERAMIC = HBProps.P_CERAMIC, WATER = HBProps.P_WATER, STONE = HBProps.P_STONE, PAINT = HBProps.P_CABINET, SCREEN = HBProps.P_SCREEN, GLOW = HBProps.P_GLOW,
            LEAF2 = HBProps.P_LEAF2, HOT = HBProps.P_HOT, COLD = HBProps.P_COLD, BRASS = HBProps.P_BRASS, TANK = HBProps.P_TANK, SHADOW = HBProps.P_SHADOW,
            YELLOW = HBProps.P_SWING, PANEL = HBProps.P_PANEL, GLASS = HBGeom.M_GLASS;

        static int Box(int[] b, int n, int shape, int mat, int x0, int y0, int z0, int x1, int y1, int z1) { return HBProps.Box(b, n, shape, mat, x0, y0, z0, x1, y1, z1); }
        static int Rod(int[] b, int n, int mat, int x0, int y0, int z0, int x1, int y1, int z1, int thick) { return HBProps.Rod(b, n, mat, x0, y0, z0, x1, y1, z1, thick); }

        public static int Parts(int type, int w, int d, int h, int[] b)
        {
            switch (type)
            {
                case HBSchema.FU_STOVE: return Stove(b, w, d, h);
                case HBSchema.FU_CABINET: return Cabinet(b, w, d, h);
                case HBSchema.FU_FRIDGE: return Fridge(b, w, d, h);
                case HBSchema.FU_SINK: return Sink(b, w, d, h);
                case HBSchema.FU_TOILET: return Toilet(b, w, d, h);
                case HBSchema.FU_SHOWER: return Shower(b, w, d, h);
                case HBSchema.FU_BATH: return Bath(b, w, d, h);
                case HBSchema.FU_WATER_HEATER: return WaterHeater(b, w, d, h);
                case HBSchema.FU_WASHER: return Washer(b, w, d, h, false);
                case HBSchema.FU_DRYER: return Washer(b, w, d, h, true);
                case HBSchema.FU_DISHWASHER: return Dishwasher(b, w, d, h);
                default: return Box(b, 0, BAR, HBGeom.M_FURNITURE, -d / 2, -w / 2, 0, d / 2, w / 2, h);
            }
        }

        // A tap standing at x with its spout towards +x, and a red and a blue handle.
        static int Tap(int[] b, int n, int x, int z, int tall, int reach)
        {
            n = Rod(b, n, CHROME, x, 0, z, x, 0, z + tall, 34);
            n = Rod(b, n, CHROME, x - 14, 0, z + tall, x + reach, 0, z + tall, 30);
            n = Rod(b, n, CHROME, x + reach - 12, 0, z + tall, x + reach - 12, 0, z + tall - 60, 28);
            n = Box(b, n, OVAL, HOT, x - 22, -122, z, x + 22, -78, z + 50);
            return Box(b, n, OVAL, COLD, x - 22, 78, z, x + 22, 122, z + 50);
        }

        static int Stove(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            n = Box(b, n, BAR, BLACK, -D + 20, -W + 10, 0, D - 60, W - 10, 90);
            n = Box(b, n, BAR, STEEL, -D, -W, 80, D - 30, W, h - 20);
            n = Box(b, n, BAR, BLACK, -D, -W, h - 20, D - 10, W, h);
            n = Box(b, n, BAR, STEEL, -D, -W, h, -D + 50, W, h + 170);
            n = Box(b, n, BAR, SCREEN, -D + 45, -110, h + 50, -D + 56, 110, h + 130);
            // four burners, each a ring round a red plate
            for (int i = 0; i < 4; i++)
            {
                int x = i < 2 ? -D / 2 + 50 : D / 2 - 20, y = i % 2 == 0 ? -W / 2 : W / 2, r = i == 0 || i == 3 ? 95 : 120;
                n = Box(b, n, OVAL, STEEL, x - r, y - r, h, x + r, y + r, h + 8);
                n = Box(b, n, OVAL, BLACK, x - r + 14, y - r + 14, h, x + r - 14, y + r - 14, h + 12);
                n = Box(b, n, OVAL, HOT, x - r / 2, y - r / 2, h, x + r / 2, y + r / 2, h + 15);
            }
            // knobs, oven door with window and bar handle, drawer
            for (int i = 0; i < 5; i++)
            {
                int y = -W + w * (i * 2 + 1) / 10;
                n = Rod(b, n, BLACK, D - 30, y, h - 75, D + 8, y, h - 75, 52);
            }
            n = Box(b, n, BAR, CHROME, D - 32, -W + 12, 270, D - 8, W - 12, h - 140);
            n = Box(b, n, BAR, SCREEN, D - 12, -W + 90, 350, D - 3, W - 90, h - 270);
            n = Rod(b, n, WHITE, D + 28, -W + 60, h - 190, D + 28, W - 60, h - 190, 32);
            return Box(b, n, BAR, CHROME, D - 32, -W + 12, 105, D - 8, W - 12, 255);
        }

        // Kitchen units at full depth; shallow ones are a wooden sideboard, tall ones a cupboard.
        static int Cabinet(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, count = HBGrid.Round(w / 480.0);
            if (count < 1) count = 1;
            bool kitchen = d >= 500 && h < 1200;
            int front = D - (kitchen ? 40 : 20), skin = kitchen ? PAINT : WOOD, side = kitchen ? PAINT : WALNUT;
            n = Box(b, n, BAR, SHADOW, -D, -W + 10, 0, front - 50, W - 10, 100);
            n = Box(b, n, BAR, SHADOW, -D, -W + 1, 95, front - 5, W - 1, h - 38);
            n = Box(b, n, BAR, side, -D, -W, 95, front - 8, -W + 16, h - 38);
            n = Box(b, n, BAR, side, -D, W - 16, 95, front - 8, W, h - 38);
            n = Box(b, n, BAR, kitchen ? STONE : WALNUT, -D, -W, h - 40, D, W, h);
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

        // Up to 700 wide a bathroom vanity with a mirror, wider a kitchen sink in a stone top.
        static int Sink(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            const int DEEP = 150, T = 40;
            bool kitchen = w > 700;
            int skin = kitchen ? PAINT : WOOD, top = kitchen ? STONE : CERAMIC, bowl = kitchen ? CHROME : CERAMIC;
            n = Box(b, n, BAR, SHADOW, -D, -W + 10, 0, D - 90, W - 10, 100);
            n = Box(b, n, BAR, SHADOW, -D, -W + 1, 95, D - 45, W - 1, h - DEEP - 20);
            n = Box(b, n, BAR, skin, -D, -W, 95, D - 48, -W + 16, h - 38);
            n = Box(b, n, BAR, skin, -D, W - 16, 95, D - 48, W, h - 38);
            n = Box(b, n, BAR, skin, D - 50, -W + 6, h - 165, D - 26, W - 6, h - 46);
            n = HBFurniture.Fronts(b, n, skin, D - 40, -W, W, 105, h - 175, w < 500 ? 1 : 2, false);
            // a worktop with a hole, the basin in it, a tap behind
            int half = w - 160 < 560 ? (w - 160) / 2 : 280, x0 = -D + 130, x1 = D - 70, low = h - DEEP, mid = (x0 + x1) / 2, tap = -D + 60;
            n = Box(b, n, BAR, top, -D, -W, h - T, x0, W, h);
            n = Box(b, n, BAR, top, x1, -W, h - T, D, W, h);
            n = Box(b, n, BAR, top, x0, -W, h - T, x1, -half, h);
            n = Box(b, n, BAR, top, x0, half, h - T, x1, W, h);
            n = Box(b, n, BAR, bowl, x0, -half, low - 15, x1, half, low);
            n = Box(b, n, BAR, bowl, x0 - 14, -half - 14, low, x0, half + 14, h + 10);
            n = Box(b, n, BAR, bowl, x1, -half - 14, low, x1 + 14, half + 14, h + 10);
            n = Box(b, n, BAR, bowl, x0, -half - 14, low, x1, -half, h + 10);
            n = Box(b, n, BAR, bowl, x0, half, low, x1, half + 14, h + 10);
            n = Box(b, n, OVAL, SHADOW, mid - 30, -30, low, mid + 30, 30, low + 5);
            n = Tap(b, n, tap, h, 230, mid - tap);
            if (kitchen) return Rod(b, n, LEAF2, -D + 60, half - 10, h, -D + 60, half - 10, h + 170, 55); // dish soap
            n = Box(b, n, BAR, WOOD, -D, -W + 20, h + 300, -D + 22, W - 20, h + 1000);
            n = Box(b, n, BAR, WATER, -D + 18, -W + 55, h + 335, -D + 26, W - 55, h + 965);
            return Rod(b, n, GLOW, -D + 60, -W + 80, h + 1050, -D + 60, W - 80, h + 1050, 50);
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

        // Long from back to front; the taps are at the back.
        static int Bath(int[] b, int w, int d, int h)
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
            return Tap(b, n, -D + 65, h - 5, 190, 180);
        }

        static int WaterHeater(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, top = h * 86 / 100;
            n = HBFurniture.Legs(b, n, SHADOW, -D * 6 / 10, -W * 6 / 10, D * 6 / 10, W * 6 / 10, 80, 50);
            n = Box(b, n, OVAL, SHADOW, -D + 15, -W + 15, 60, D - 15, W - 15, 110);
            n = Box(b, n, OVAL, TANK, -D, -W, 105, D, W, top - 40);
            n = Box(b, n, BALL, TANK, -D, -W, top - 130, D, W, top + 50);
            n = Box(b, n, OVAL, STEEL, -D - 6, -W - 6, h * 24 / 100, D + 6, W + 6, h * 24 / 100 + 30);
            n = Box(b, n, OVAL, STEEL, -D - 6, -W - 6, h * 68 / 100, D + 6, W + 6, h * 68 / 100 + 30);
            // hot out, cold in
            n = Rod(b, n, HOT, 0, -W / 2, top - 40, 0, -W / 2, h + 120, 50);
            n = Rod(b, n, COLD, 0, W / 2, top - 40, 0, W / 2, h + 120, 50);
            n = Box(b, n, OVAL, BRASS, -36, -W / 2 - 36, h - 60, 36, -W / 2 + 36, h - 20);
            n = Box(b, n, OVAL, BRASS, -36, W / 2 - 36, h - 60, 36, W / 2 + 36, h - 20);
            // thermostat with a dial and a red light, warning label, drain, relief pipe down the side
            n = Box(b, n, BAR, BLACK, D - 60, -90, h * 30 / 100, D + 45, 90, h * 43 / 100);
            n = Rod(b, n, WHITE, D + 40, 20, h * 37 / 100, D + 62, 20, h * 37 / 100, 95);
            n = Rod(b, n, HOT, D + 40, -60, h * 40 / 100, D + 55, -60, h * 40 / 100, 28);
            n = Box(b, n, BAR, YELLOW, D - 40, -80, h * 50 / 100, D + 6, 80, h * 62 / 100);
            n = Box(b, n, BAR, HOT, D - 40, -65, h * 58 / 100, D + 9, 65, h * 60 / 100);
            n = Rod(b, n, BRASS, D - 40, 0, 190, D + 70, 0, 190, 36);
            n = Rod(b, n, BRASS, 0, W - 20, h * 78 / 100, 0, W + 45, h * 78 / 100, 36);
            return Rod(b, n, BRASS, 0, W + 45, h * 78 / 100, 0, W + 45, 160, 32);
        }

        // Washing machine: dark round window with water. Dryer: closed white door, heat marks, silver duct up the back.
        static int Washer(int[] b, int w, int d, int h, bool dryer)
        {
            int W = w / 2, D = d / 2, n = 0, z = h * 45 / 100, across = w * 66 / 100;
            n = Box(b, n, BAR, SHADOW, -D + 20, -W + 20, 0, D - 40, W - 20, 60);
            n = Box(b, n, BAR, WHITE, -D, -W, 40, D - 20, W, h);
            n = Box(b, n, BAR, SHADOW, D - 25, -W + 8, h - 170, D - 12, W - 8, h - 15);
            n = Rod(b, n, CHROME, D - 20, 0, h - 92, D + 20, 0, h - 92, 95);
            n = Box(b, n, BAR, WATER, D - 20, W / 3, h - 125, D - 8, W - 60, h - 60);
            n = Rod(b, n, dryer ? STEEL : CHROME, D - 30, 0, z, D + 8, 0, z, across);
            n = Rod(b, n, dryer ? WHITE : SCREEN, D - 20, 0, z, D + 20, 0, z, across * 7 / 10);
            n = Rod(b, n, BLACK, D + 15, across * 43 / 100, z - 60, D + 15, across * 43 / 100, z + 60, 24);
            if (!dryer)
            {
                n = Box(b, n, BAR, WHITE, D - 20, -W + 30, h - 150, D - 5, -W / 3, h - 35); // soap drawer
                return Rod(b, n, WATER, D, 0, z - across / 9, D + 24, 0, z - across / 9, across * 42 / 100);
            }
            for (int i = 0; i < 3; i++) n = Box(b, n, BAR, SHADOW, D - 22, -W + 90, 75 + i * 22, D - 15, W - 90, 84 + i * 22);
            for (int i = 0; i < 3; i++) n = Box(b, n, BAR, HOT, D - 20, -W + 60 + i * 45, h - 130, D - 6, -W + 80 + i * 45, h - 55);
            n = Rod(b, n, STEEL, -D + 80, 0, h - 30, -D + 80, 0, h + 420, 120);
            for (int i = 0; i < 4; i++) n = Box(b, n, OVAL, CHROME, -D + 14, -66, h + 40 + i * 100, -D + 146, 66, h + 70 + i * 100);
            return n;
        }
    }
}
