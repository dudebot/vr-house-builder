namespace HouseBuilder
{
    /// The shape of what makes a house work and what stands in its garage: water heaters, laundry, heating and cooling,
    /// fireplaces, fans, pianos, cars, fitness and games, as solids in the piece's own frame; see HBProps for the frame.
    /// Looks are numbered as in HBCatalog.StyleName.
    public static class HBMachines
    {
        const int BAR = HBGeom.BAR, OVAL = HBProps.OVAL, SOFT = HBProps.SOFT, BALL = HBProps.BALL, TAPER = HBProps.TAPER;
        const int WOOD = HBProps.P_WOOD, WALNUT = HBProps.P_WALNUT, WHITE = HBProps.P_WHITE, STEEL = HBProps.P_STEEL, BLACK = HBProps.P_BLACK, CHROME = HBProps.P_CHROME, WATER = HBProps.P_WATER,
            STONE = HBProps.P_STONE, SCREEN = HBProps.P_SCREEN, GLOW = HBProps.P_GLOW, LEAF2 = HBProps.P_LEAF2, HOT = HBProps.P_HOT, COLD = HBProps.P_COLD, BRASS = HBProps.P_BRASS, TANK = HBProps.P_TANK,
            SHADOW = HBProps.P_SHADOW, YELLOW = HBProps.P_SWING, PANEL = HBProps.P_PANEL, GLASS = HBGeom.M_GLASS, COPPER = HBProps.P_COPPER, BRICK = HBProps.P_BRICK, GREY = HBProps.P_GREY, RED = HBGeom.M_ENTRY, LEATHER = HBProps.P_LEATHER;

        static int Box(int[] b, int n, int shape, int mat, int x0, int y0, int z0, int x1, int y1, int z1) { return HBProps.Box(b, n, shape, mat, x0, y0, z0, x1, y1, z1); }
        static int Twin(int[] b, int n, int shape, int mat, int x0, int y0, int z0, int x1, int y1, int z1) { return HBProps.Twin(b, n, shape, mat, x0, y0, z0, x1, y1, z1); }
        static int Rod(int[] b, int n, int mat, int x0, int y0, int z0, int x1, int y1, int z1, int thick) { return HBProps.Rod(b, n, mat, x0, y0, z0, x1, y1, z1, thick); }

        public static int Parts(int type, int look, int w, int d, int h, int[] b)
        {
            switch (type)
            {
                case HBSchema.FU_WATER_HEATER: return look == 2 ? Tankless(b, w, d, h) : WaterHeater(b, look, w, d, h);
                case HBSchema.FU_WASHER: return look == 0 ? FrontLoader(b, 0, 0, w, d, h, false, false) : look == 1 ? TopLoader(b, w, d, h, false) : Stacked(b, w, d, h);
                case HBSchema.FU_DRYER: return look == 1 ? TopLoader(b, w, d, h, true) : FrontLoader(b, 0, 0, w, d, h, true, look == 0);
                case HBSchema.FU_FURNACE: return look == 2 ? Boiler(b, w, d, h) : Furnace(b, look, w, d, h);
                case HBSchema.FU_HEAT_PUMP: return look == 0 ? Outdoor(b, w, d, h) : look == 1 ? Condenser(b, w, d, h) : IndoorHead(b, w, d, h);
                case HBSchema.FU_RADIATOR: return Radiator(b, look, w, d, h);
                case HBSchema.FU_FIREPLACE: return Fireplace(b, look, w, d, h);
                case HBSchema.FU_CEILING_FAN: return CeilingFan(b, look, w, d, h);
                case HBSchema.FU_PIANO: return look == 1 ? Grand(b, w, d, h) : Upright(b, look, w, d, h);
                case HBSchema.FU_CAR: return Car(b, look, w, d, h);
                case HBSchema.FU_WORKBENCH: return look == 0 ? Workbench(b, w, d, h) : ToolChest(b, w, d, h);
                case HBSchema.FU_TREADMILL: return look == 0 ? Treadmill(b, w, d, h) : look == 1 ? Bike(b, w, d, h) : look == 2 ? Rower(b, w, d, h) : Weights(b, w, d, h);
                case HBSchema.FU_POOL_TABLE: return look == 0 ? Pool(b, w, d, h) : PingPong(b, w, d, h);
                default: return Box(b, 0, BAR, HBGeom.M_FURNITURE, -d / 2, -w / 2, 0, d / 2, w / 2, h);
            }
        }

        // ================================================================ water heaters

        // A tall tank with a domed top: cold in and hot out on top, a relief valve with a pipe down the side, a drain at
        // the foot. Gas has a burner door, a gas valve and a flue; electric two covers over its elements; a heat pump
        // tank carries the machine on its head.
        static int WaterHeater(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, top = look == 3 ? h * 66 / 100 : h * 90 / 100, skin = look == 3 ? GREY : TANK;
            n = HBFurniture.Legs(b, n, SHADOW, -D * 6 / 10, -W * 6 / 10, D * 6 / 10, W * 6 / 10, 60, 50);
            n = Box(b, n, OVAL, SHADOW, -D + 12, -W + 12, 45, D - 12, W - 12, 90);
            n = Box(b, n, OVAL, skin, -D, -W, 85, D, W, top);
            n = Box(b, n, OVAL, STEEL, -D - 3, -W - 3, top - 45, D + 3, W + 3, top - 25);
            n = Box(b, n, OVAL, STEEL, -D - 3, -W - 3, 130, D + 3, W + 3, 150);
            if (look == 3)
            {
                n = Box(b, n, OVAL, SHADOW, -D + 8, -W + 8, top, D - 8, W - 8, h - 45);
                n = Box(b, n, OVAL, BLACK, -D, -W, h - 55, D, W, h);
                for (int i = 0; i < 6; i++) n = Box(b, n, OVAL, STEEL, -D - 1, -W - 1, top + 40 + (h - top - 120) * i / 6, D + 1, W + 1, top + 52 + (h - top - 120) * i / 6);
                n = Box(b, n, OVAL, STEEL, -W * 55 / 100, -W * 55 / 100, h - 5, W * 55 / 100, W * 55 / 100, h + 6); // fan in the lid
                n = Box(b, n, OVAL, BLACK, -W * 48 / 100, -W * 48 / 100, h - 5, W * 48 / 100, W * 48 / 100, h + 9);
                n = Box(b, n, BAR, SCREEN, D - 40, -95, top + 60, D + 8, 95, top + 210);
                n = Box(b, n, BAR, WATER, D, -60, top + 120, D + 12, 60, top + 180);
                n = Rod(b, n, HOT, 0, W - 20, top - 160, 0, W + 90, top - 160, 46);
                n = Rod(b, n, COLD, 0, -W + 20, 230, 0, -W - 90, 230, 46);
            }
            else
            {
                n = Box(b, n, BALL, skin, -D, -W, top - 80, D, W, h);
                // hot out and cold in, with nuts
                n = Rod(b, n, COPPER, 0, -W / 2, top, 0, -W / 2, h + 170, 40);
                n = Rod(b, n, COPPER, 0, W / 2, top, 0, W / 2, h + 170, 40);
                n = Box(b, n, OVAL, HOT, -34, -W / 2 - 34, h - 5, 34, -W / 2 + 34, h + 45);
                n = Box(b, n, OVAL, COLD, -34, W / 2 - 34, h - 5, 34, W / 2 + 34, h + 45);
            }
            if (look == 0)
            {
                // flue with its hood
                n = Box(b, n, TAPER, STEEL, -105, -105, h - 5, 105, 105, h + 90);
                n = Rod(b, n, STEEL, 0, 0, h + 60, 0, 0, h + 420, 102);
                n = Box(b, n, OVAL, CHROME, -57, -57, h + 235, 57, 57, h + 255);
                // burner door, flame window, gas valve with its knob, yellow gas pipe
                n = Box(b, n, BAR, SHADOW, D - 60, -120, 110, D + 6, 120, 300);
                n = Box(b, n, BAR, GLOW, D - 20, -45, 175, D + 9, 45, 225);
                n = Box(b, n, BAR, BLACK, D - 50, -75, 350, D + 60, 75, 480);
                n = Rod(b, n, HOT, D + 55, 0, 415, D + 85, 0, 415, 80);
                n = Rod(b, n, YELLOW, D + 10, -70, 430, D + 10, -W + 10, 430, 30);
                n = Rod(b, n, YELLOW, D + 10, -W + 10, 430, D + 10, -W + 10, 0, 30);
            }
            if (look == 1)
            {
                for (int i = 0; i < 2; i++)
                {
                    int z = i == 0 ? h * 22 / 100 : h * 62 / 100;
                    n = Box(b, n, BAR, SHADOW, D - 60, -72, z - 6, D + 5, 72, z + 196);
                    n = Box(b, n, BAR, STEEL, D - 60, -66, z, D + 9, 66, z + 190);
                    n = Box(b, n, BALL, BLACK, D + 3, -10, z + 15, D + 17, 10, z + 35);
                }
                n = Rod(b, n, GREY, -60, 0, h - 30, -60, 0, h + 150, 26); // cable
                n = Box(b, n, BAR, STEEL, -100, -45, h - 50, -20, 45, h + 8);
            }
            // yellow energy label, relief valve and its pipe, drain valve
            int low = look == 1 ? h * 42 / 100 : h * 40 / 100;
            n = Box(b, n, BAR, YELLOW, D - 60, -85, low, D + 5, 85, low + 190);
            n = Box(b, n, BAR, BLACK, D - 55, -65, low + 140, D + 7, 65, low + 168);
            n = Box(b, n, BAR, WHITE, D - 55, -65, low + 25, D + 7, 65, low + 115);
            int valve = look == 3 ? top - 80 : top - 100;
            n = Rod(b, n, BRASS, 0, W - 15, valve, 0, W + 45, valve, 36);
            n = Box(b, n, BAR, HOT, -8, W + 20, valve + 15, 40, W + 60, valve + 32);
            n = Rod(b, n, COPPER, 0, W + 45, valve, 0, W + 45, 130, 28);
            return Rod(b, n, BRASS, D * 7 / 10 - 10, W * 7 / 10 - 10, 190, D * 7 / 10 + 45, W * 7 / 10 + 45, 190, 34);
        }

        // A box on the wall with its pipes underneath.
        static int Tankless(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            n = Box(b, n, BAR, STEEL, -D, -W + 20, 0, -D + 20, W - 20, h);
            n = Box(b, n, SOFT, WHITE, -D + 10, -W, 0, D, W, h);
            n = Box(b, n, BAR, SCREEN, D - 10, -65, h * 34 / 100, D + 4, 65, h * 46 / 100);
            n = Box(b, n, BAR, WATER, D - 5, -45, h * 38 / 100, D + 7, 20, h * 44 / 100);
            n = Box(b, n, BAR, HOT, D - 5, 35, h * 39 / 100, D + 7, 50, h * 41 / 100);
            for (int i = 0; i < 3; i++) n = Box(b, n, BAR, SHADOW, D - 12, -W * 55 / 100, h * 12 / 100 + i * 22, D + 1, W * 55 / 100, h * 12 / 100 + i * 22 + 9);
            for (int i = 0; i < 4; i++)
            {
                int y = -W * 66 / 100 + W * 132 / 100 * i / 3, mat = i == 0 ? COPPER : i == 1 ? YELLOW : i == 2 ? GREY : COPPER;
                n = Rod(b, n, mat, 0, y, 10, 0, y, -260, 30);
                if (i == 0 || i == 3) n = Box(b, n, OVAL, i == 0 ? HOT : COLD, -26, y - 26, -110, 26, y + 26, -55);
            }
            n = Rod(b, n, STEEL, 0, 0, h - 10, 0, 0, h + 210, 110);
            n = Rod(b, n, STEEL, 0, 0, h + 165, -D, 0, h + 165, 110);
            return Box(b, n, OVAL, CHROME, -62, -62, h - 5, 62, 62, h + 18);
        }

        // ================================================================ laundry

        // Washing machine: dark round window with water. Dryer: closed white door, heat marks, silver duct up the back.
        // z0: the floor it stands on.
        static int FrontLoader(int[] b, int n, int z0, int w, int d, int h, bool dryer, bool duct)
        {
            int W = w / 2, D = d / 2, z = z0 + h * 45 / 100, across = w * 66 / 100, top = z0 + h;
            n = Box(b, n, BAR, SHADOW, -D + 20, -W + 20, z0, D - 40, W - 20, z0 + 60);
            n = Box(b, n, BAR, WHITE, -D, -W, z0 + 40, D - 20, W, top);
            n = Box(b, n, BAR, SHADOW, D - 25, -W + 8, top - 170, D - 12, W - 8, top - 15);
            n = Rod(b, n, CHROME, D - 20, 0, top - 92, D + 20, 0, top - 92, 95);
            n = Box(b, n, BAR, WATER, D - 20, W / 3, top - 125, D - 8, W - 60, top - 60);
            n = Rod(b, n, dryer ? STEEL : CHROME, D - 30, 0, z, D + 8, 0, z, across);
            n = Rod(b, n, dryer ? WHITE : SCREEN, D - 20, 0, z, D + 20, 0, z, across * 7 / 10);
            n = Rod(b, n, BLACK, D + 15, across * 43 / 100, z - 60, D + 15, across * 43 / 100, z + 60, 24);
            if (!dryer)
            {
                n = Box(b, n, BAR, WHITE, D - 20, -W + 30, top - 150, D - 5, -W / 3, top - 35); // soap drawer
                return Rod(b, n, WATER, D, 0, z - across / 9, D + 24, 0, z - across / 9, across * 42 / 100);
            }
            for (int i = 0; i < 3; i++) n = Box(b, n, BAR, HOT, D - 20, -W + 60 + i * 45, top - 130, D - 6, -W + 80 + i * 45, top - 55);
            if (!duct)
            {
                // ventless: a water tank to empty and a leaf
                n = Box(b, n, BAR, SHADOW, D - 21, -W + 40, z0 + 75, D - 14, W - 40, z0 + 190);
                n = Box(b, n, BAR, WHITE, D - 19, -W + 46, z0 + 81, D - 12, W - 46, z0 + 184);
                return Box(b, n, BALL, LEAF2, D - 20, W - 120, z0 + 110, D - 6, W - 70, z0 + 155);
            }
            for (int i = 0; i < 3; i++) n = Box(b, n, BAR, SHADOW, D - 22, -W + 90, z0 + 75 + i * 22, D - 15, W - 90, z0 + 84 + i * 22);
            n = Rod(b, n, STEEL, -D + 80, 0, top - 30, -D + 80, 0, top + 420, 120);
            for (int i = 0; i < 4; i++) n = Box(b, n, OVAL, CHROME, -D + 14, -66, top + 40 + i * 100, -D + 146, 66, top + 70 + i * 100);
            return n;
        }

        static int Stacked(int[] b, int w, int d, int h)
        {
            int n = FrontLoader(b, 0, 0, w, d, h / 2 - 5, false, false);
            return FrontLoader(b, n, h / 2, w, d, h / 2, true, false);
        }

        // A lid on top and the dials on a console at the back; the dryer of the pair has a square door.
        static int TopLoader(int[] b, int w, int d, int h, bool dryer)
        {
            int W = w / 2, D = d / 2, n = 0;
            n = Box(b, n, BAR, SHADOW, -D + 20, -W + 20, 0, D - 30, W - 20, 40);
            n = Box(b, n, BAR, WHITE, -D, -W, 30, D, W, h);
            n = Box(b, n, BAR, WHITE, -D, -W, h, -D + 110, W, h + 170);
            n = Box(b, n, BAR, GREY, -D + 105, -W + 15, h + 25, -D + 116, W - 15, h + 155);
            n = Rod(b, n, CHROME, -D + 110, W * 55 / 100, h + 90, -D + 145, W * 55 / 100, h + 90, 85);
            for (int i = 0; i < 3; i++) n = Rod(b, n, WHITE, -D + 110, -W * 70 / 100 + i * W * 40 / 100, h + 90, -D + 130, -W * 70 / 100 + i * W * 40 / 100, h + 90, 46);
            if (dryer)
            {
                n = Box(b, n, BAR, SHADOW, D - 5, -W + 82, h * 28 / 100 - 8, D + 2, W - 82, h * 84 / 100 + 8);
                n = Box(b, n, BAR, WHITE, D - 5, -W + 90, h * 28 / 100, D + 9, W - 90, h * 84 / 100);
                n = Box(b, n, BAR, SHADOW, D + 5, -90, h * 78 / 100, D + 12, 90, h * 81 / 100);
                n = Rod(b, n, STEEL, -D - 15, 0, 160, -D - 15, 0, h + 420, 110);
                return Box(b, n, OVAL, CHROME, -D - 76, -61, h + 220, -D + 46, 61, h + 250);
            }
            n = Box(b, n, BAR, SHADOW, -D + 145, -W + 52, h - 4, D - 42, W - 52, h + 3);
            n = Box(b, n, BAR, GLASS, -D + 155, -W + 62, h, D - 52, W - 62, h + 16);
            n = Box(b, n, OVAL, STEEL, -D + 200, -W + 110, h - 4, D - 100, W - 110, h + 6);
            n = Box(b, n, OVAL, WATER, -D + 230, -W + 140, h - 4, D - 130, W - 140, h + 9);
            n = Box(b, n, TAPER, WHITE, 0, -45, h, 90, 45, h + 14);
            n = Box(b, n, BAR, GREY, D - 62, -70, h, D - 44, 70, h + 22); // grip of the lid
            n = Rod(b, n, HOT, -D - 10, -60, h - 60, -D - 10, -60, h + 250, 26);
            return Rod(b, n, COLD, -D - 10, 60, h - 60, -D - 10, 60, h + 250, 26);
        }

        // ================================================================ heating and cooling

        // A tall cabinet with ducts: the furnace has a flame window, a flue and a gas pipe, the air handler two thin
        // copper lines to the unit outdoors.
        static int Furnace(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, skin = look == 0 ? GREY : PANEL, mid = h * 48 / 100;
            n = Box(b, n, BAR, SHADOW, -D + 15, -W + 15, 0, D - 15, W - 15, 60);
            n = Box(b, n, BAR, skin, -D, -W, 50, D - 14, W, h);
            n = Box(b, n, BAR, look == 0 ? STEEL : WHITE, D - 16, -W + 12, 65, D, W - 12, mid - 6);
            n = Box(b, n, BAR, look == 0 ? STEEL : WHITE, D - 16, -W + 12, mid + 6, D, W - 12, h - 15);
            for (int i = 0; i < 5; i++) n = Box(b, n, BAR, SHADOW, D - 5, -W + 70, mid + 60 + i * 32, D + 3, W - 70, mid + 74 + i * 32);
            // supply duct going up, flaring, and the return low at the side with the filter
            n = Box(b, n, BAR, CHROME, -D + 25, -W + 25, h - 2, D - 60, W - 25, h + 230);
            n = Box(b, n, BAR, STEEL, -D + 15, -W + 15, h + 95, D - 50, W - 15, h + 115);
            n = Box(b, n, BAR, CHROME, -D + 60, -W - 160, 90, D - 90, -W + 2, 480);
            n = Box(b, n, BAR, WHITE, -D + 80, -W - 30, 484, D - 110, -W - 5, 510);
            if (look == 0)
            {
                n = Box(b, n, BAR, GLOW, D - 4, -70, mid + 245, D + 5, 70, mid + 300);
                n = Box(b, n, BAR, COLD, D - 4, -45, mid + 247, D + 7, 45, mid + 268); // blue flame
                n = Rod(b, n, WHITE, -D + 120, W * 50 / 100, h + 220, -D + 120, W * 50 / 100, h + 520, 64);
                n = Rod(b, n, YELLOW, D - 90, W - 5, mid + 180, D - 90, W + 60, mid + 180, 28);
                n = Rod(b, n, YELLOW, D - 90, W + 60, mid + 180, D - 90, W + 60, 0, 28);
                n = Box(b, n, BALL, HOT, D - 118, W + 35, mid - 60, D - 62, W + 85, mid - 10);
                return Box(b, n, BAR, YELLOW, D - 4, W - 150, 180, D + 3, W - 50, 280);
            }
            n = Rod(b, n, COPPER, 0, W - 5, mid + 120, 0, W + 70, mid + 120, 22);
            n = Rod(b, n, COPPER, 0, W + 70, mid + 120, 0, W + 70, 0, 22);
            n = Rod(b, n, SHADOW, 70, W - 5, mid + 180, 70, W + 80, mid + 180, 44);
            n = Rod(b, n, SHADOW, 70, W + 80, mid + 180, 70, W + 80, 0, 44);
            n = Rod(b, n, WHITE, -90, W - 5, mid + 20, -90, W + 55, mid + 10, 30);
            n = Rod(b, n, WHITE, -90, W + 55, mid + 10, -90, W + 55, 0, 30);
            n = Rod(b, n, WHITE, D - 2, 0, mid - 170, D + 6, 0, mid - 170, 190); // snowflake and sun on a badge
            n = Rod(b, n, COLD, D, -60, mid - 170, D + 12, 60, mid - 170, 12);
            n = Rod(b, n, COLD, D + 6, -30, mid - 222, D + 6, 30, mid - 118, 12);
            return Rod(b, n, COLD, D + 6, 30, mid - 222, D + 6, -30, mid - 118, 12);
        }

        static int Boiler(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            n = Box(b, n, BAR, SHADOW, -D + 20, -W + 20, 0, D - 40, W - 20, 70);
            n = Box(b, n, BAR, RED, -D, -W, 60, D - 20, W, h);
            n = Box(b, n, BAR, BLACK, D - 24, -W + 40, 110, D - 8, W - 40, h * 42 / 100);
            n = Box(b, n, BAR, GLOW, D - 12, -60, h * 22 / 100, D - 2, 60, h * 32 / 100);
            // pressure and temperature on round dials
            n = Rod(b, n, CHROME, D - 25, 0, h * 76 / 100, D + 5, 0, h * 76 / 100, 150);
            n = Rod(b, n, WHITE, D, 0, h * 76 / 100, D + 9, 0, h * 76 / 100, 128);
            n = Rod(b, n, HOT, D + 11, 0, h * 76 / 100, D + 11, 35, h * 76 / 100 + 35, 10);
            n = Rod(b, n, STEEL, -D + 170, 0, h - 5, -D + 170, 0, h + 420, 140);
            // supply and return with a pump, red expansion tank hanging from the pipe
            n = Rod(b, n, COPPER, 40, W * 60 / 100, h - 5, 40, W * 60 / 100, h + 420, 40);
            n = Rod(b, n, COPPER, 40, -W + 10, 220, 40, -W - 90, 220, 40);
            n = Rod(b, n, COPPER, 40, -W - 90, 200, 40, -W - 90, h + 420, 40);
            n = Box(b, n, OVAL, HBProps.P_FELT, -20, -W - 150, h * 55 / 100, 100, -W - 30, h * 55 / 100 + 130);
            n = Rod(b, n, COPPER, 40, W * 60 / 100, h + 330, 40, W + 110, h + 330, 30);
            n = Box(b, n, BALL, RED, -60, W + 20, h - 10, 140, W + 200, h + 300);
            return Rod(b, n, YELLOW, D - 60, W - 5, 170, D - 60, W + 60, 170, 28);
        }

        // Rings and spokes of a grille on a front at x (axis along x), or lying on a top at z.
        static int Grille(int[] b, int n, int x, int y, int z, int r, bool flat)
        {
            for (int i = 0; i < 4; i++)
            {
                int a = r * 2 * (4 - i) / 4, mat = i % 2 == 0 ? SHADOW : i == 1 ? STEEL : GREY;
                if (flat) n = Box(b, n, OVAL, mat, x - a / 2, y - a / 2, z - 4, x + a / 2, y + a / 2, z + 3 + i * 3); else n = Rod(b, n, mat, x - 8, y, z, x + 3 + i * 3, y, z, a);
            }
            for (int i = 0; i < 4; i++)
            {
                int p = HBGrid.Round(HBStore.Cos(i * 45) * (r - 4)), q = HBGrid.Round(HBStore.Sin(i * 45) * (r - 4));
                if (flat) n = Rod(b, n, WHITE, x - p, y - q, z + 14, x + p, y + q, z + 14, 9); else n = Rod(b, n, WHITE, x + 14, y - p, z - q, x + 14, y + p, z + q, 9);
            }
            return n;
        }

        static int Outdoor(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, fans = h > 1150 ? 2 : 1, middle = -w * 10 / 100;
            n = Twin(b, n, BAR, SHADOW, -D + 10, W * 60 / 100 - 40, 0, D - 10, W * 60 / 100 + 40, 70);
            n = Box(b, n, BAR, PANEL, -D, -W, 65, D - 15, W, h);
            n = Box(b, n, BAR, WHITE, -D, -W - 3, h - 30, D - 10, W + 3, h);
            int r = h / fans * 42 / 100;
            if (r > w * 36 / 100) r = w * 36 / 100;
            for (int i = 0; i < fans; i++) n = Grille(b, n, D - 14, middle, 65 + (h - 95) * (i * 2 + 1) / (fans * 2), r, false);
            n = Box(b, n, BAR, SHADOW, D - 17, W - w * 17 / 100 - 4, 90, D - 12, W - w * 17 / 100, h - 40); // seam of the service panel
            n = Box(b, n, BAR, GREY, D - 17, W - 110, h - 110, D - 11, W - 30, h - 75);
            for (int i = 0; i < 6; i++) n = Box(b, n, BAR, SHADOW, -D - 2, -W + 60, 120 + (h - 220) * i / 6, -D + 4, W - 60, 140 + (h - 220) * i / 6);
            n = Rod(b, n, COPPER, 0, W - 5, 190, 0, W + 50, 190, 24);
            n = Rod(b, n, SHADOW, 60, W - 5, 250, 60, W + 50, 250, 44);
            n = Rod(b, n, SHADOW, 60, W + 50, 260, 60, W + 50, 0, 44);
            return Rod(b, n, COPPER, 0, W + 50, 195, 0, W + 50, 0, 24);
        }

        static int Condenser(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, r = (w < d ? W : D) * 80 / 100;
            n = Box(b, n, BAR, STONE, -D, -W, 0, D, W, 45); // the pad
            n = Box(b, n, BAR, SHADOW, -D + 50, -W + 50, 45, D - 50, W - 50, h - 40);
            for (int i = 0; i < 9; i++) n = Box(b, n, BAR, GREY, -D + 35, -W + 35, 80 + (h - 150) * i / 9, D - 35, W - 35, 80 + (h - 150) * i / 9 + (h - 150) * 6 / 90);
            for (int k = -1; k <= 1; k += 2) n = Twin(b, n, BAR, PANEL, k * (D - 50) - 25, W - 75, 45, k * (D - 50) + 25, W - 25, h - 30);
            n = Box(b, n, BAR, PANEL, -D + 25, -W + 25, h - 60, D - 25, W - 25, h - 10);
            n = Grille(b, n, 0, 0, h - 10, r, true);
            n = Box(b, n, OVAL, PANEL, -70, -70, h - 10, 70, 70, h + 20);
            n = Box(b, n, BAR, PANEL, D - 40, -W + 80, 90, D - 28, -W + 330, 360);
            n = Rod(b, n, COPPER, D - 40, -W + 130, 130, D + 40, -W + 130, 130, 24);
            return Rod(b, n, SHADOW, D - 40, -W + 200, 130, D + 40, -W + 200, 130, 44);
        }

        static int IndoorHead(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            n = Box(b, n, SOFT, WHITE, -D, -W, h * 12 / 100, D, W, h);
            n = Box(b, n, BAR, WHITE, -D, -W + 10, h * 5 / 100, D - 45, W - 10, h * 50 / 100);
            n = Box(b, n, BAR, SHADOW, D - 90, -W + 40, h * 6 / 100, D - 12, W - 40, h * 20 / 100);
            n = Box(b, n, BAR, PANEL, D - 45, -W + 40, h * 2 / 100, D + 8, W - 40, h * 7 / 100); // flap
            n = Box(b, n, BAR, GREY, D - 8, -W + 25, h * 30 / 100, D + 2, W - 25, h * 32 / 100);
            n = Box(b, n, BAR, LEAF2, D - 6, W - 150, h * 42 / 100, D + 4, W - 135, h * 47 / 100);
            n = Box(b, n, BAR, WATER, D - 6, W - 125, h * 40 / 100, D + 4, W - 60, h * 50 / 100);
            for (int i = 0; i < 5; i++) n = Box(b, n, BAR, GREY, -D + 40, -W + 50 + (w - 100) * i / 5, h - 8, D - 50, -W + 50 + (w - 100) * (i + 1) / 5 - 15, h + 3);
            return n;
        }

        static int Radiator(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            if (look == 1)
            {
                n = Box(b, n, BAR, WHITE, D - 30, -W, 40, D, W, h);
                n = Box(b, n, BAR, WHITE, -D, -W + 10, 60, -D + 25, W - 10, h - 15);
                int ribs = w / 90;
                if (ribs > 24) ribs = 24;
                for (int i = 0; i < ribs; i++) n = Box(b, n, BAR, PANEL, D - 5, -W + 25 + (w - 50) * i / ribs + 6, 80, D + 5, -W + 25 + (w - 50) * (i + 1) / ribs - 6, h - 40);
                for (int i = 0; i < 8; i++) n = Box(b, n, BAR, SHADOW, -D + 25, -W + 20 + (w - 40) * i / 8, h - 12, D - 30, -W + 20 + (w - 40) * (i + 1) / 8 - 14, h - 4);
                n = Rod(b, n, CHROME, 0, -W + 5, 90, 0, -W - 45, 90, 26);
                n = Rod(b, n, CHROME, 0, -W - 45, 90, 0, -W - 45, -90, 22);
                return Rod(b, n, WHITE, 0, -W - 45, 90, D + 60, -W - 45, 90, 48); // thermostat
            }
            if (look == 2)
            {
                n = Box(b, n, BAR, WHITE, -D, -W, 20, -D + 12, W, h);
                n = Box(b, n, BAR, WHITE, -D, -W, h - 14, D - 12, W, h);
                n = Box(b, n, BAR, WHITE, D - 14, -W, 50, D, W, h * 80 / 100);
                n = Twin(b, n, BAR, PANEL, -D, W - 55, 10, D + 3, W, h + 2);
                n = Rod(b, n, COPPER, 0, -W + 50, h * 40 / 100, 0, W - 50, h * 40 / 100, 26);
                int fins = w / 45;
                if (fins > 45) fins = 45;
                for (int i = 0; i < fins; i++) n = Box(b, n, BAR, STEEL, -D + 14, -W + 65 + (w - 130) * i / fins, h * 22 / 100, D - 16, -W + 65 + (w - 130) * i / fins + 5, h * 62 / 100);
                return n;
            }
            if (look == 3)
            {
                n = Rod(b, n, CHROME, 0, -W + 15, 0, 0, -W + 15, h, 32);
                n = Rod(b, n, CHROME, 0, W - 15, 0, 0, W - 15, h, 32);
                for (int i = 0; i < 12; i++) { int z = h * (4 + i * 7 + i / 4 * 5) / 100; if (z < h - 10) n = Rod(b, n, CHROME, 0, -W + 15, z, 0, W - 15, z, 22); }
                n = Box(b, n, SOFT, HBProps.P_LINEN, -D + 5, -W + 45, h * 52 / 100, D + 12, W - 60, h * 86 / 100); // a towel
                n = Box(b, n, BAR, HBProps.P_BLANKET, -D + 3, -W + 44, h * 57 / 100, D + 14, W - 59, h * 61 / 100);
                return Twin(b, n, BAR, CHROME, -D - 10, W - 26, h * 50 / 100, 0, W - 6, h * 52 / 100);
            }
            // cast iron: columns side by side
            int cols = HBGrid.Round(w / 75.0);
            if (cols < 3) cols = 3;
            if (cols > 24) cols = 24;
            for (int i = 0; i < cols; i++)
            {
                int y = -W + w * (i * 2 + 1) / (cols * 2), half = w / cols * 42 / 100;
                n = Box(b, n, SOFT, PANEL, -D, y - half, i == 0 || i == cols - 1 ? 0 : 60, -D + d * 42 / 100, y + half, h - 15);
                n = Box(b, n, SOFT, PANEL, D - d * 42 / 100, y - half, i == 0 || i == cols - 1 ? 0 : 60, D, y + half, h - 15);
            }
            n = Rod(b, n, PANEL, 0, -W + 10, h - 50, 0, W - 10, h - 50, 60);
            n = Rod(b, n, PANEL, 0, -W + 10, 120, 0, W - 10, 120, 60);
            n = Rod(b, n, BRASS, 0, -W + 5, 120, 0, -W - 60, 120, 34);
            n = Rod(b, n, BRASS, 0, -W - 60, 120, 0, -W - 60, -90, 26);
            return Box(b, n, BALL, BLACK, -32, -W - 92, 145, 32, -W - 28, 205);
        }

        static int Flames(int[] b, int n, int x, int y, int z, int tall)
        {
            n = Box(b, n, TAPER, HOT, x - 50, y - 130, z, x + 50, y - 20, z + tall * 80 / 100);
            n = Box(b, n, TAPER, YELLOW, x - 45, y - 60, z, x + 55, y + 60, z + tall);
            n = Box(b, n, TAPER, HOT, x - 50, y + 30, z, x + 50, y + 130, z + tall * 70 / 100);
            return Box(b, n, TAPER, GLOW, x + 10, y - 30, z, x + 62, y + 30, z + tall * 60 / 100);
        }

        static int Fireplace(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            if (look == 1)
            {
                n = Box(b, n, BAR, STONE, -D, -W, 0, D - 60, W, h);
                n = Box(b, n, BAR, WHITE, D - 70, -W, 0, D - 20, W, h * 34 / 100);
                n = Box(b, n, BAR, WHITE, D - 70, -W, h * 68 / 100, D - 20, W, h);
                n = Twin(b, n, BAR, WHITE, D - 70, W - 130, h * 33 / 100, D - 20, W, h * 69 / 100);
                n = Box(b, n, BAR, BLACK, D - 62, -W + 128, h * 34 / 100, D - 56, W - 128, h * 68 / 100);
                n = Box(b, n, BAR, SHADOW, D - 60, -W + 130, h * 34 / 100, D - 10, W - 130, h * 38 / 100);
                int tongues = (w - 300) / 90;
                for (int i = 0; i < tongues; i++) { int y = -W + 160 + (w - 320) * (i * 2 + 1) / (tongues * 2); n = Box(b, n, TAPER, i % 2 == 0 ? YELLOW : HOT, D - 56, y - 40, h * 38 / 100, D - 24, y + 40, h * (50 + i * 37 % 11) / 100); }
                return n;
            }
            if (look == 2)
            {
                // iron stove on legs on a hearth, pipe to the ceiling
                n = Box(b, n, BAR, STONE, -D, -W, 0, D, W, 40);
                n = HBFurniture.Legs(b, n, BLACK, -D * 55 / 100, -W * 62 / 100, D * 55 / 100, W * 62 / 100, 190, 50);
                n = Box(b, n, BAR, BLACK, -D * 65 / 100, -W * 72 / 100, 180, D * 70 / 100, W * 72 / 100, h - 40);
                n = Box(b, n, BAR, BLACK, -D * 72 / 100, -W * 80 / 100, h - 45, D * 78 / 100, W * 80 / 100, h);
                int face = D * 70 / 100;
                n = Box(b, n, BAR, SHADOW, face - 5, -W * 58 / 100, 250, face + 15, W * 58 / 100, h - 110);
                n = Box(b, n, BAR, GLOW, face + 5, -W * 46 / 100, 300, face + 19, W * 46 / 100, h - 160);
                for (int i = 0; i < 3; i++) n = Box(b, n, TAPER, i == 1 ? YELLOW : HOT, face + 8, -110 + i * 75, 300, face + 24, -40 + i * 75, 300 + (h - 460) * (i == 1 ? 90 : 65) / 100);
                n = Rod(b, n, BRASS, face + 30, W * 50 / 100, h * 48 / 100, face + 30, W * 50 / 100, h * 62 / 100, 24);
                n = Rod(b, n, BLACK, -D * 25 / 100, 0, h - 10, -D * 25 / 100, 0, 2430 > h + 200 ? 2430 : h + 200, 150);
                n = Box(b, n, OVAL, SHADOW, -D * 25 / 100 - 85, -85, h - 5, -D * 25 / 100 + 85, 85, h + 30);
                for (int i = 0; i < 3; i++) n = Rod(b, n, WOOD, -D * 30 / 100, -W + 65 + (i == 2 ? 45 : i * 90), 85 + (i == 2 ? 75 : 0), D * 60 / 100, -W + 65 + (i == 2 ? 45 : i * 90), 85 + (i == 2 ? 75 : 0), 85); // logs beside it
                return n;
            }
            // brick front with an opening, hearth, mantel, chimney breast above
            int wide = W * 52 / 100, high = h * 58 / 100;
            n = Box(b, n, BAR, STONE, -D, -W, 0, D, W, 50);
            n = Box(b, n, BAR, BLACK, -D, -wide - 5, 45, -D + 40, wide + 5, high + 5);
            n = Twin(b, n, BAR, BRICK, -D, wide, 45, D - 120, W - 40, h - 70);
            n = Box(b, n, BAR, BRICK, -D, -wide, high, D - 120, wide, h - 70);
            int rows = 9;
            for (int i = 1; i < rows; i++)
            {
                int z = 45 + (h - 115) * i / rows;
                if (z < high) n = Twin(b, n, BAR, PANEL, D - 124, wide + 2, z - 4, D - 117, W - 42, z + 4);
                else n = Box(b, n, BAR, PANEL, D - 124, -W + 42, z - 4, D - 117, W - 42, z + 4);
                int y = i % 2 == 0 ? wide + (W - 40 - wide) / 3 : wide + (W - 40 - wide) * 2 / 3;
                n = Twin(b, n, BAR, PANEL, D - 124, y - 4, z - (h - 115) / rows, D - 117, y + 4, z);
            }
            n = Box(b, n, BAR, WALNUT, -D, -W, h - 75, D - 30, W, h);
            for (int i = 0; i < 3; i++) n = Rod(b, n, WALNUT, -20, i == 2 ? -180 : -200, i == 2 ? 200 : 110 , i == 1 ? 60 : -10, i == 2 ? 180 : 200, i == 2 ? 190 : 110, 85);
            n = Flames(b, n, 0, 0, 170, high * 55 / 100);
            n = Box(b, n, TAPER, HBProps.P_FABRIC, -100, -W + 130, h, 0, -W + 230, h + 190);
            return Box(b, n, OVAL, BRASS, -90, W - 260, h, 0, W - 170, h + 60);
        }

        static int CeilingFan(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, z = h * 42 / 100, blades = look == 0 ? 5 : 3, body = look == 0 ? BRASS : WHITE;
            n = Box(b, n, OVAL, body, -75, -75, h - 50, 75, 75, h);
            n = Rod(b, n, body, 0, 0, z + 20, 0, 0, h - 30, 32);
            n = Box(b, n, OVAL, body, -130, -130, z - 35, 130, 130, z + 55);
            n = Box(b, n, BALL, body, -130, -130, z + 5, 130, 130, z + 105);
            for (int i = 0; i < blades; i++)
            {
                int a = look == 0 ? i * 72 : i * 120;
                double c = HBStore.Cos(a), s = HBStore.Sin(a);
                n = HBProps.Slab(b, n, look == 0 ? BRASS : WHITE, c * 90, s * 90, z + 2, c * D * 40 / 100, s * W * 40 / 100, z + 18, 50);
                n = HBProps.Slab(b, n, look == 0 ? WALNUT : WOOD, c * D * 34 / 100, s * W * 34 / 100, z + 8, c * (D - 12), s * (W - 12), z + 20, look == 0 ? 140 : 110);
            }
            if (look != 0) return Box(b, n, OVAL, GLOW, -95, -95, z - 60, 95, 95, z - 30);
            n = Box(b, n, OVAL, BRASS, -80, -80, z - 60, 80, 80, z - 30);
            for (int i = 0; i < 3; i++) { int x = HBGrid.Round(HBStore.Cos(i * 120 + 30) * 95), y = HBGrid.Round(HBStore.Sin(i * 120 + 30) * 95); n = Box(b, n, BALL, GLOW, x - 58, y - 58, 0, x + 58, y + 58, 116); }
            return n;
        }

        // ================================================================ pianos

        // White keys as one board, black ones on it in their groups of two and three. x0 is the edge at the player.
        static int Keys(int[] b, int n, int x0, int W, int z)
        {
            n = Box(b, n, BAR, WHITE, x0 - 145, -W, z, x0, W, z + 20);
            for (int i = 0; i < 52; i++)
            {
                int k = i % 7;
                if (k == 2 || k == 6) continue;
                n = Box(b, n, BAR, BLACK, x0 - 145, -W + W * 2 * (i + 1) / 52 - 7, z + 18, x0 - 52, -W + W * 2 * (i + 1) / 52 + 7, z + 32);
            }
            return n;
        }

        // The player sits at +x.
        static int Upright(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            if (look == 2)
            {
                // digital: a slab on a light stand
                n = Box(b, n, BAR, BLACK, -D, -W, h - 90, D - 150, W, h);
                n = Box(b, n, BAR, BLACK, -D, -W, h - 110, D, W, h - 45);
                n = Twin(b, n, BAR, BLACK, D - 155, W - 40, h - 50, D, W, h - 15);
                n = Keys(b, n, D - 5, W - 42, h - 45);
                n = Twin(b, n, BAR, WOOD, -D + 20, W - 80, 0, D - 60, W - 40, h - 108);
                n = Box(b, n, BAR, WOOD, -D + 20, -W + 80, 200, -D + 45, W - 80, 420);
                n = Box(b, n, BAR, WATER, -D + 100, -80, h - 1, -D + 170, 80, h + 5);
                n = Box(b, n, BAR, BLACK, -D + 5, -250, h, -D + 25, 250, h + 210); // music
                return Box(b, n, BAR, WHITE, -D + 22, -200, h + 15, -D + 32, 200, h + 230);
            }
            int key = h * 57 / 100;
            n = Box(b, n, BAR, BLACK, -D, -W, 60, D - 330, W, h - 30);
            n = Box(b, n, BAR, BLACK, -D, -W, h - 40, D - 300, W, h);
            n = Box(b, n, BAR, BLACK, D - 335, -W, key - 75, D, W, key);
            n = Twin(b, n, BAR, BLACK, D - 335, W - 75, key, D - 10, W, key + 75);
            n = Keys(b, n, D - 30, W - 78, key);
            n = Box(b, n, BAR, SHADOW, D - 335, -W + 78, key + 60, D - 250, W - 78, key + 80); // open lid
            n = Twin(b, n, SOFT, BLACK, D - 90, W - 90, 0, D - 20, W - 20, key - 70);
            n = Twin(b, n, BAR, BLACK, -D, W - 80, 0, D, W, 70);
            n = Box(b, n, BAR, SHADOW, D - 333, -W + 60, key + 130, D - 324, W - 60, h - 70);
            n = Box(b, n, BAR, WHITE, D - 325, -210, key + 130, D - 300, -5, key + 400);
            n = Box(b, n, BAR, WHITE, D - 325, 5, key + 130, D - 300, 210, key + 400);
            for (int i = 0; i < 3; i++) n = Box(b, n, BAR, BRASS, D - 330, -95 + i * 75, 60, D - 230, -65 + i * 75, 75);
            return n;
        }

        // The keyboard at +x, the curved case behind it with the lid up.
        static int Grand(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, z0 = h * 60 / 100, z1 = h * 90 / 100, key = z0 + 90;
            n = Box(b, n, BAR, BLACK, D - 330, -W, z0, D, W, key);
            n = Twin(b, n, BAR, BLACK, D - 330, W - 90, key, D, W, z1);
            n = Keys(b, n, D - 40, W - 92, key);
            n = Box(b, n, BAR, BLACK, D - 330, -W + 90, key + 70, D - 220, W - 90, z1);
            // straight side at -y, the bent side comes in towards the tail
            int deep = d - 330;
            for (int i = 0; i < 9; i++)
            {
                double u = (i + 0.5) / 9; // 0 at the keyboard, 1 at the tail
                int y1 = u < 0.35 ? HBGrid.Round(W - 40 * u) : u < 0.85 ? HBGrid.Round(W - 14 - (u - 0.35) * W * 1.7) : HBGrid.Round(-W * 0.02 - (u - 0.85) * W * 3);
                int x1 = D - 330 - deep * i / 9, x0 = D - 330 - deep * (i + 1) / 9;
                n = Box(b, n, BAR, BLACK, x0, -W + (i == 8 ? 90 : i == 7 ? 20 : 0), z0, x1, y1, z1);
                n = Box(b, n, BAR, BRASS, x0, -W + (i == 8 ? 130 : 45), z1 - 5, x1, y1 - 45, z1 + 6); // iron frame
            }
            // the lid, hinged at the straight side, in thin steps
            for (int i = 0; i < 18; i++) n = Box(b, n, BAR, BLACK, -D + deep * (i < 4 ? 6 : i < 8 ? 12 : i < 13 ? 24 : 40) / 100, -W + 10 + W * 95 / 100 * i / 18, z1 + 15 + i * 30, D - 330, -W + 14 + W * 95 / 100 * (i + 1) / 18, z1 + 55 + i * 30);
            n = Rod(b, n, WALNUT, 0, W * 55 / 100, z1, 0, -W * 10 / 100, z1 + 500, 20);
            n = Box(b, n, BAR, WHITE, D - 325, -200, z1, D - 305, 200, z1 + 230);
            n = Twin(b, n, TAPER, BLACK, D - 330, W - 190, 0, D - 200, W - 60, z0 + 5);
            n = Box(b, n, TAPER, BLACK, -D + 180, -W * 65 / 100, 0, -D + 310, -W * 65 / 100 + 130, z0 + 5);
            n = Rod(b, n, BLACK, D - 420, 0, 60, D - 420, 0, z0, 70);
            for (int i = 0; i < 3; i++) n = Box(b, n, BAR, BRASS, D - 410, -85 + i * 65, 40, D - 300, -60 + i * 65, 55);
            return n;
        }

        // ================================================================ garage, fitness, games

        // The front is at +x. Cabin and hood in steps, glass all round.
        static int Car(int[] b, int look, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, mat = look == 0 ? HBProps.P_PAINT : look == 1 ? HBProps.P_FELT : look == 2 ? RED : HBProps.P_CUSHION;
            int wheel = look == 1 || look == 2 ? h * 42 / 100 : h * 43 / 100, belt = look == 2 ? h * 58 / 100 : look == 1 ? h * 60 / 100 : h * 62 / 100, low = wheel * 38 / 100, xw = d * 30 / 100;
            for (int k = -1; k <= 1; k += 2)
            {
                int x = k * xw;
                n = Rod(b, n, BLACK, x, -W + 25, wheel / 2, x, -W + 245, wheel / 2, wheel); n = Rod(b, n, BLACK, x, W - 245, wheel / 2, x, W - 25, wheel / 2, wheel);
                n = Rod(b, n, CHROME, x, -W + 15, wheel / 2, x, -W + 60, wheel / 2, wheel * 62 / 100); n = Rod(b, n, CHROME, x, W - 60, wheel / 2, x, W - 15, wheel / 2, wheel * 62 / 100);
                n = Rod(b, n, SHADOW, x, -W + 32, wheel * 62 / 100, x, W - 32, wheel * 62 / 100, wheel * 118 / 100); // arch
            }
            int hood = look == 2 ? belt - 20 : belt - 60, bonnet = d * (look == 0 ? 25 : look == 3 ? 23 : look == 1 ? 24 : 25) / 100;
            n = Box(b, n, BAR, SHADOW, -D + 80, -W + 60, low - 40, D - 80, W - 60, low + 40);
            n = Box(b, n, BAR, mat, -xw + wheel * 58 / 100, -W + 18, low, xw - wheel * 58 / 100, W - 18, belt); // between the wheels
            n = Box(b, n, SOFT, mat, -D + 20, -W + 25, wheel * 92 / 100, D - 30, W - 25, hood); // over them
            n = Box(b, n, SOFT, mat, xw + wheel * 55 / 100, -W + 30, low, D, W - 30, hood - 30);
            n = Box(b, n, SOFT, mat, -D, -W + 30, low, -xw - wheel * 55 / 100, W - 30, hood - (look == 2 ? 0 : 20));
            n = Box(b, n, BAR, mat, -D + (look == 2 ? 30 : d * 12 / 100), -W + 30, wheel, D - bonnet, W - 30, belt);
            // cabin: from the back window (c0) to the windscreen (c1)
            int c1 = D - bonnet - 40, c0 = look == 0 ? -D + d * 17 / 100 : look == 2 ? -d * 7 / 100 : -D + d * 3 / 100, steps = 9;
            for (int i = 0; i < steps; i++)
            {
                int z0 = belt + (h - 45 - belt) * i / steps, z1 = belt + (h - 45 - belt) * (i + 1) / steps, front = (h - belt) * (look == 1 || look == 2 ? 85 : 130) / 100 * i / steps;
                int back = look == 0 ? (h - belt) * 110 / 100 * i / steps : look == 2 ? 30 * i / steps : (h - belt) * 45 / 100 * i / steps, y = W - 60 - (look == 2 ? 70 : 110) * i / steps;
                n = Box(b, n, BAR, SCREEN, c0 + back, -y, z0, c1 - front, y, z1 + 1);
            }
            int fr = (h - belt) * (look == 1 || look == 2 ? 85 : 130) / 100, bk = look == 0 ? (h - belt) * 110 / 100 : look == 2 ? 30 : (h - belt) * 45 / 100, half = W - 60 - (look == 2 ? 70 : 110);
            n = Box(b, n, SOFT, mat, c0 + bk - 40, -half - 12, h - 65, c1 - fr + 50, half + 12, h);
            // pillars
            int mid = (c0 + c1) / 2 - (look == 2 ? 0 : 60);
            n = Rod(b, n, mat, c1, -W + 62, belt - 10, c1 - fr, -half, h - 40, 60); n = Rod(b, n, mat, c1, W - 62, belt - 10, c1 - fr, half, h - 40, 60);
            n = Rod(b, n, mat, c0, -W + 62, belt - 10, c0 + bk, -half, h - 40, 70); n = Rod(b, n, mat, c0, W - 62, belt - 10, c0 + bk, half, h - 40, 70);
            n = Rod(b, n, mat, mid, -W + 55, belt - 10, mid, -half, h - 40, 60); n = Rod(b, n, mat, mid, W - 55, belt - 10, mid, half, h - 40, 60);
            if (look == 1) { n = Rod(b, n, CHROME, c0 + bk + 100, -half + 40, h + 5, c1 - fr - 100, -half + 40, h + 5, 34); n = Rod(b, n, CHROME, c0 + bk + 100, half - 40, h + 5, c1 - fr - 100, half - 40, h + 5, 34); }
            if (look == 2)
            {
                // the open bed
                n = Box(b, n, BAR, SHADOW, -D + 90, -W + 130, belt - 5, c0 - 60, W - 130, belt + 4);
                n = Twin(b, n, BAR, mat, -D + 20, W - 130, belt - 30, c0, W - 40, belt + 60);
                n = Box(b, n, BAR, mat, -D + 20, -W + 40, belt - 200, -D + 100, W - 40, belt + 60);
                n = Box(b, n, BAR, WOOD, -D + 300, -W + 250, belt, c0 - 500, 0, belt + 30);
            }
            // lights, grille, plates, mirrors, door handles
            n = Twin(b, n, SOFT, GLOW, D - 90, W * 52 / 100, hood - 190, D + 4, W - 45, hood - 95);
            n = Twin(b, n, BAR, HOT, -D - 3, W * 60 / 100, hood - 200, -D + 60, W - 50, hood - 110);
            n = Box(b, n, BAR, BLACK, D - 60, -W * 45 / 100, low + 90, D + 6, W * 45 / 100, hood - 150);
            n = Box(b, n, BAR, WHITE, D - 5, -150, low + 5, D + 10, 150, low + 80);
            n = Twin(b, n, SOFT, mat, c1 - 130, W - 70, belt - 10, c1 - 30, W + 60, belt + 110);
            return Twin(b, n, BAR, CHROME, mid + 80, W - 20, belt - 90, mid + 220, W - 10, belt - 65);
        }

        static int Workbench(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, top = h + 900;
            n = Box(b, n, BAR, WOOD, -D, -W, h - 60, D, W, h);
            n = Twin(b, n, BAR, WALNUT, -D + 30, W - 130, 0, -D + 120, W - 40, h - 58);
            n = Twin(b, n, BAR, WALNUT, D - 130, W - 130, 0, D - 40, W - 40, h - 58);
            n = Box(b, n, BAR, WOOD, -D + 40, -W + 50, 200, D - 60, W - 50, 235);
            n = Box(b, n, BAR, HOT, -D + 90, -W + 170, 235, D - 100, -W + 620, 470); // tool box
            n = Rod(b, n, BLACK, 0, -W + 260, 500, 0, -W + 530, 500, 28);
            n = Box(b, n, BAR, PANEL, -D + 100, W - 700, 235, D - 100, W - 250, 520);
            // peg board with hammer, saw, spanners
            n = Box(b, n, BAR, PANEL, -D, -W + 20, h + 80, -D + 20, W - 20, top);
            int z = h + 640, x = -D + 40;
            n = Rod(b, n, WOOD, x, -W + 200, z - 260, x, -W + 200, z, 30); n = Box(b, n, BAR, SHADOW, x - 18, -W + 130, z, x + 22, -W + 265, z + 50);
            n = Box(b, n, BAR, STEEL, x - 6, -W + 360, z - 90, x + 2, -W + 720, z + 10); n = Box(b, n, SOFT, WOOD, x - 15, -W + 710, z - 110, x + 15, -W + 830, z + 40);
            for (int i = 0; i < 5; i++) { int y = 40 + i * 85; n = Rod(b, n, CHROME, x, y, z - 180 + i * 25, x, y, z, 18); n = Box(b, n, OVAL, CHROME, x - 8, y - 24, z - 12, x + 10, y + 24, z + 32); }
            for (int i = 0; i < 3; i++) n = Rod(b, n, i == 0 ? HOT : i == 1 ? YELLOW : COLD, x, W - 260 + i * 70, z - 60, x, W - 260 + i * 70, z + 40, 34);
            // vice at the front edge
            n = Box(b, n, BAR, COLD, D - 170, W - 420, h, D - 40, W - 260, h + 130);
            n = Box(b, n, BAR, COLD, D - 20, W - 420, h + 30, D + 30, W - 260, h + 130);
            n = Rod(b, n, CHROME, D - 60, W - 340, h + 70, D + 110, W - 340, h + 70, 36);
            return Rod(b, n, CHROME, D + 100, W - 420, h + 70, D + 100, W - 260, h + 70, 20);
        }

        static int ToolChest(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            for (int k = -1; k <= 1; k += 2) { n = Rod(b, n, BLACK, k * (D - 70), -W + 40, 50, k * (D - 70), -W + 85, 50, 100); n = Rod(b, n, BLACK, k * (D - 70), W - 85, 50, k * (D - 70), W - 40, 50, 100); }
            n = Box(b, n, BAR, RED, -D, -W, 105, D - 20, W, h - 20);
            n = Box(b, n, BAR, BLACK, -D, -W, h - 22, D, W, h);
            int rows = 6, z = 125;
            for (int i = 0; i < rows; i++)
            {
                int tall = (h - 165) * (i < 2 ? 25 : 12) / 100;
                n = Box(b, n, BAR, RED, D - 22, -W + 18, z, D - 4, W - 18, z + tall - 8);
                n = Box(b, n, BAR, CHROME, D - 6, -W + 30, z + tall - 32, D + 10, W - 30, z + tall - 14);
                z += tall;
            }
            n = Rod(b, n, CHROME, -D + 80, W + 45, h - 90, D - 80, W + 45, h - 90, 30);
            n = Rod(b, n, CHROME, -D + 80, W - 5, h - 90, -D + 80, W + 45, h - 90, 24); n = Rod(b, n, CHROME, D - 80, W - 5, h - 90, D - 80, W + 45, h - 90, 24);
            n = Rod(b, n, CHROME, -60, -W + 120, h + 12, 40, -W + 340, h + 12, 22);
            return Box(b, n, BAR, YELLOW, -80, W - 260, h, 60, W - 140, h + 90);
        }

        // The runner looks along +x, at the console.
        static int Treadmill(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            n = Box(b, n, BAR, SHADOW, -D, -W + 60, 40, D - 250, W - 60, 150);
            n = Twin(b, n, BAR, GREY, -D + 20, W - 130, 130, D - 250, W - 40, 175);
            n = Box(b, n, BAR, BLACK, -D + 15, -W + 130, 140, D - 280, W - 130, 165);
            for (int i = 0; i < 3; i++) n = Box(b, n, BAR, WHITE, -D + 200 + i * 400, -8, 164, -D + 380 + i * 400, 8, 167);
            n = Box(b, n, SOFT, GREY, D - 420, -W + 40, 30, D, W - 40, 240);
            n = Rod(b, n, GREY, D - 180, -W + 60, 150, D - 330, -W + 60, h - 120, 70); n = Rod(b, n, GREY, D - 180, W - 60, 150, D - 330, W - 60, h - 120, 70);
            n = Rod(b, n, BLACK, D - 330, -W + 60, h - 280, D - 780, -W + 60, h - 330, 45); n = Rod(b, n, BLACK, D - 330, W - 60, h - 280, D - 780, W - 60, h - 330, 45);
            n = Box(b, n, SOFT, BLACK, D - 400, -W + 30, h - 180, D - 280, W - 30, h);
            n = Box(b, n, BAR, WATER, D - 408, -160, h - 140, D - 396, 160, h - 30);
            return Twin(b, n, BAR, HOT, D - 408, 200, h - 100, D - 396, 235, h - 65);
        }

        static int Bike(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, fly = 460;
            n = Rod(b, n, BLACK, -D + 60, -W + 20, 40, -D + 60, W - 20, 40, 70); n = Rod(b, n, BLACK, D - 60, -W + 20, 40, D - 60, W - 20, 40, 70);
            n = Rod(b, n, GREY, -D + 60, 0, 60, D - 60, 0, 60, 70);
            n = Rod(b, n, STEEL, D - 330, -30, 330, D - 330, 30, 330, fly); n = Rod(b, n, SHADOW, D - 330, -34, 330, D - 330, 34, 330, fly * 70 / 100);
            n = Rod(b, n, GREY, D - 330, 0, 330, D - 420, 0, h - 230, 70);
            n = Rod(b, n, GREY, -30, 0, 330, -D + 330, 0, h - 330, 70);
            n = Rod(b, n, GREY, D - 370, 0, 500, -40, 0, 330, 70);
            n = Rod(b, n, GREY, -30, 0, 320, -D + 100, 0, 70, 60);
            n = Box(b, n, SOFT, BLACK, -D + 190, -95, h - 340, -D + 460, 95, h - 270);
            n = Rod(b, n, BLACK, D - 440, -210, h - 200, D - 440, 210, h - 200, 38);
            n = Rod(b, n, BLACK, D - 440, -205, h - 200, D - 270, -190, h - 130, 36); n = Rod(b, n, BLACK, D - 440, 205, h - 200, D - 270, 190, h - 130, 36);
            n = Box(b, n, BAR, SCREEN, D - 330, -150, h - 180, D - 300, 150, h);
            n = Box(b, n, BAR, WATER, D - 336, -135, h - 165, D - 328, 135, h - 15);
            n = Rod(b, n, SHADOW, -30, -50, 330, -30, 50, 330, 220);
            n = Rod(b, n, STEEL, -30, 60, 330, 60, 60, 200, 30); n = Rod(b, n, STEEL, -30, -60, 330, -120, -60, 460, 30);
            n = Box(b, n, BAR, BLACK, 10, 60, 185, 110, 170, 210);
            return Box(b, n, BAR, BLACK, -170, -170, 450, -70, -60, 475);
        }

        static int Rower(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            n = Rod(b, n, STEEL, -D + 40, 0, 330, D - 520, 0, 250, 70);
            n = Rod(b, n, BLACK, -D + 60, -W + 60, 30, -D + 60, W - 60, 30, 55); n = Rod(b, n, BLACK, -D + 60, 0, 30, -D + 60, 0, 330, 55);
            n = Rod(b, n, BLACK, D - 120, -W + 30, 30, D - 120, W - 30, 30, 55); n = Rod(b, n, BLACK, D - 560, 0, 250, D - 120, 0, 60, 70);
            n = Rod(b, n, SHADOW, D - 330, -90, 330, D - 330, 90, 330, 560); n = Rod(b, n, STEEL, D - 330, -95, 330, D - 330, 95, 330, 260);
            n = Box(b, n, SOFT, BLACK, -D * 45 / 100 - 160, -170, 330, -D * 45 / 100 + 160, 170, 410);
            n = Twin(b, n, BAR, BLACK, D - 760, 90, 180, D - 560, 210, 330);
            n = Rod(b, n, WOOD, D - 640, -230, 460, D - 640, 230, 460, 38);
            n = Rod(b, n, BLACK, D - 640, 0, 460, D - 420, 0, 420, 14);
            n = Rod(b, n, BLACK, D - 330, 0, 560, D - 450, 0, h - 90, 40);
            n = Box(b, n, BAR, SCREEN, D - 480, -110, h - 150, D - 450, 110, h);
            return Box(b, n, BAR, WATER, D - 486, -95, h - 135, D - 478, 95, h - 15);
        }

        static int Weights(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0, bar = h - 200;
            n = Box(b, n, SOFT, HOT, -D + 40, -150, 400, D - 40, 150, 480);
            n = Box(b, n, BAR, SHADOW, -D + 60, -40, 340, D - 60, 40, 405);
            n = Rod(b, n, BLACK, -D + 120, -200, 25, -D + 120, 200, 25, 50); n = Rod(b, n, BLACK, -D + 120, 0, 25, -D + 120, 0, 360, 60);
            int x = D - 260;
            n = Rod(b, n, BLACK, x, -W * 52 / 100, 0, x, -W * 52 / 100, bar - 10, 65); n = Rod(b, n, BLACK, x, W * 52 / 100, 0, x, W * 52 / 100, bar - 10, 65);
            n = Rod(b, n, BLACK, x, -W * 52 / 100, 200, x, W * 52 / 100, 200, 55);
            n = Rod(b, n, CHROME, x + 20, -W, bar, x + 20, W, bar, 30);
            for (int k = -1; k <= 1; k += 2)
            {
                n = Rod(b, n, BLACK, x + 20, k * W * 76 / 100, bar, x + 20, k * (W * 76 / 100 + 45), bar, 400);
                n = Rod(b, n, COLD, x + 20, k * (W * 76 / 100 + 45), bar, x + 20, k * (W * 76 / 100 + 85), bar, 300);
                n = Rod(b, n, CHROME, x + 20, k * (W * 76 / 100 + 85), bar, x + 20, k * (W * 76 / 100 + 105), bar, 70);
            }
            n = Rod(b, n, CHROME, -80, -W + 110, 70, 80, -W + 110, 70, 32);
            for (int k = -1; k <= 1; k += 2) n = Rod(b, n, BLACK, k * 130, -W + 110, 70, k * 60, -W + 110, 70, 140); // dumbbell
            return n;
        }

        // Long from back to front.
        static int Pool(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            for (int k = -1; k <= 1; k += 2) n = Twin(b, n, TAPER, WALNUT, k * (D - 230) - 90, W - 290, 0, k * (D - 230) + 90, W - 110, h - 150);
            n = Box(b, n, BAR, WALNUT, -D + 70, -W + 70, h - 260, D - 70, W - 70, h - 60);
            n = Twin(b, n, BAR, WALNUT, -D, W - 120, h - 80, D, W, h);
            n = Box(b, n, BAR, WALNUT, -D, -W + 120, h - 80, -D + 120, W - 120, h);
            n = Box(b, n, BAR, WALNUT, D - 120, -W + 120, h - 80, D, W - 120, h);
            n = Box(b, n, BAR, HBProps.P_FELT, -D + 115, -W + 115, h - 70, D - 115, W - 115, h - 35);
            for (int k = -1; k <= 1; k++) n = Twin(b, n, OVAL, BLACK, k * (D - 118) - 62, W - (k == 0 ? 145 : 180), h - 60, k * (D - 118) + 62, W - (k == 0 ? 21 : 56), h + 4);
            // the rack of balls, the white one, a cue
            int x = -D * 42 / 100, z = h - 35;
            for (int i = 0; i < 4; i++) for (int j = 0; j <= i; j++) { int mat = (i * 3 + j) % 5 == 0 ? YELLOW : (i * 3 + j) % 5 == 1 ? COLD : (i * 3 + j) % 5 == 2 ? HOT : (i * 3 + j) % 5 == 3 ? BLACK : LEAF2, y = j * 64 - i * 32; n = Box(b, n, BALL, mat, x - i * 56 - 30, y - 30, z, x - i * 56 + 30, y + 30, z + 60); }
            n = Box(b, n, BALL, WHITE, D * 45 / 100 - 30, 10, z, D * 45 / 100 + 30, 70, z + 60);
            return Rod(b, n, WOOD, D * 50 / 100, 45, z + 35, D + 20, W * 60 / 100, h + 60, 24);
        }

        static int PingPong(int[] b, int w, int d, int h)
        {
            int W = w / 2, D = d / 2, n = 0;
            n = Box(b, n, BAR, HBProps.P_PAINT, -D, -W, h - 28, -6, W, h);
            n = Box(b, n, BAR, HBProps.P_PAINT, 6, -W, h - 28, D, W, h);
            n = Twin(b, n, BAR, WHITE, -D, W - 20, h - 26, D, W + 1, h + 2);
            n = Box(b, n, BAR, WHITE, -D - 1, -W, h - 26, -D + 20, W, h + 2);
            n = Box(b, n, BAR, WHITE, D - 20, -W, h - 26, D + 1, W, h + 2);
            n = Box(b, n, BAR, WHITE, -D, -4, h - 26, D, 4, h + 2);
            n = Box(b, n, BAR, SHADOW, -5, -W - 100, h, 5, W + 100, h + 145);
            n = Box(b, n, BAR, WHITE, -8, -W - 100, h + 138, 8, W + 100, h + 155);
            for (int k = -1; k <= 1; k += 2)
            {
                n = Twin(b, n, BAR, BLACK, k * D * 55 / 100 - 25, W - 190, 0, k * D * 55 / 100 + 25, W - 140, h - 28);
                n = Box(b, n, BAR, BLACK, k * D * 55 / 100 - 20, -W + 150, h - 110, k * D * 55 / 100 + 20, W - 150, h - 70);
                n = Box(b, n, OVAL, k < 0 ? HOT : BLACK, k * D * 70 / 100 - 85, k * 250 - 78, h, k * D * 70 / 100 + 85, k * 250 + 78, h + 14);
                n = Box(b, n, BAR, WOOD, k * D * 70 / 100 + (k < 0 ? -190 : 75), k * 250 - 16, h, k * D * 70 / 100 + (k < 0 ? -75 : 190), k * 250 + 16, h + 22);
            }
            return Box(b, n, BALL, WHITE, 340, -60, h + 200, 380, -20, h + 240);
        }
    }
}
