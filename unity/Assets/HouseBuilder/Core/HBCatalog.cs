namespace HouseBuilder
{
    /// What there is to choose from: looks (styles) and usual sizes (presets) of furniture, doors and windows, where a
    /// piece hangs, how much floor it wants round it and what has to be led to it. The numbers are in saved houses: new
    /// ones go at the end. Lists are written as text, "One,Two" and "Name w d h;Name w d h"; `hb looks` checks them.
    public static class HBCatalog
    {
        public const int G_BEDROOM = 0, G_BATHROOM = 1, G_KITCHEN = 2, G_LIVING = 3, G_DINING = 4, G_STUDY = 5, G_UTILITY = 6, G_OTHER = 7;
        // what has to be led to a piece, as bits of Needs. Exhaust: a duct to the outside; vent: the open pipe of a drain
        public const int N_COLD = 1, N_HOT = 2, N_DRAIN = 4, N_VENT = 8, N_120 = 16, N_240 = 32, N_GAS = 64, N_EXHAUST = 128;

        // ================================================================ groups and names

        public static int Groups() { return 8; }

        public static string GroupName(int group)
        {
            return Item("Bedroom,Bathroom,Kitchen,Living,Dining,Study,Utility & HVAC,Other", group);
        }

        /// The group a piece is listed in. A sink is at home in two: see InGroup.
        public static int Group(int type)
        {
            switch (type)
            {
                case HBSchema.FU_BED: case HBSchema.FU_BUNK_BED: case HBSchema.FU_CRIB: case HBSchema.FU_NIGHTSTAND: case HBSchema.FU_WARDROBE: case HBSchema.FU_DRESSER: return G_BEDROOM;
                case HBSchema.FU_SINK: case HBSchema.FU_TOILET: case HBSchema.FU_SHOWER: case HBSchema.FU_BATH: case HBSchema.FU_MIRROR: return G_BATHROOM;
                case HBSchema.FU_STOVE: case HBSchema.FU_CABINET: case HBSchema.FU_FRIDGE: case HBSchema.FU_DISHWASHER: case HBSchema.FU_ISLAND: case HBSchema.FU_UPPER_CABINET: case HBSchema.FU_MICROWAVE: case HBSchema.FU_RANGE_HOOD: return G_KITCHEN;
                case HBSchema.FU_SOFA: case HBSchema.FU_SECTIONAL: case HBSchema.FU_ARMCHAIR: case HBSchema.FU_OTTOMAN: case HBSchema.FU_COFFEE_TABLE: case HBSchema.FU_TV: case HBSchema.FU_LAMP: case HBSchema.FU_PLANT: case HBSchema.FU_RUG: case HBSchema.FU_FIREPLACE: case HBSchema.FU_PIANO: return G_LIVING;
                case HBSchema.FU_TABLE: case HBSchema.FU_CHAIR: case HBSchema.FU_STOOL: return G_DINING;
                case HBSchema.FU_DESK: case HBSchema.FU_OFFICE_CHAIR: case HBSchema.FU_BOOKSHELF: return G_STUDY;
                case HBSchema.FU_WATER_HEATER: case HBSchema.FU_WASHER: case HBSchema.FU_DRYER: case HBSchema.FU_FURNACE: case HBSchema.FU_HEAT_PUMP: case HBSchema.FU_RADIATOR: case HBSchema.FU_CEILING_FAN: return G_UTILITY;
                default: return G_OTHER;
            }
        }

        /// True when a list for this group should show the piece.
        public static bool InGroup(int type, int group)
        {
            return Group(type) == group || (type == HBSchema.FU_SINK && group == G_KITCHEN) || (type == HBSchema.FU_BENCH && group == G_DINING) || (type == HBSchema.FU_MIRROR && group == G_BEDROOM);
        }

        public static string Name(int type)
        {
            return Item("Bed,Desk,Stove,Sofa,Table,Counter,Fridge,Sink,Toilet,Shower,Bath,Wardrobe,Water heater,Washer,Dryer,Dishwasher,Nightstand,Bookshelf,Armchair,Chair,Coffee table,TV,Lamp,Plant,Rug,"
                + "Bunk bed,Crib,Dresser,Ottoman,Sectional,Bar stool,Bench,Island,Upper cabinet,Microwave,Range hood,Furnace,Heat pump & AC,Radiator,Fireplace,Ceiling fan,Mirror,Piano,Office chair,Console table,Coat rack,Car,Workbench,Fitness,Games table", type);
        }

        // ================================================================ looks

        /// How many looks a piece of furniture has, at least 1. Look 0 is the usual one. Numbers, not a count of the
        /// names, because drawing asks for it.
        public static int Styles(int type)
        {
            switch (type)
            {
                case HBSchema.FU_SINK: return 7;
                case HBSchema.FU_BED: return 6;
                case HBSchema.FU_STOVE: case HBSchema.FU_TABLE: case HBSchema.FU_FRIDGE: case HBSchema.FU_SHOWER: case HBSchema.FU_BATH: case HBSchema.FU_ARMCHAIR: return 5;
                case HBSchema.FU_BUNK_BED: case HBSchema.FU_CRIB: case HBSchema.FU_TV: case HBSchema.FU_MICROWAVE: case HBSchema.FU_CEILING_FAN: case HBSchema.FU_OFFICE_CHAIR: case HBSchema.FU_CONSOLE: case HBSchema.FU_WORKBENCH: case HBSchema.FU_POOL_TABLE: return 2;
                case HBSchema.FU_DISHWASHER: case HBSchema.FU_WASHER: case HBSchema.FU_DRYER: case HBSchema.FU_NIGHTSTAND: case HBSchema.FU_CHAIR: case HBSchema.FU_RUG: case HBSchema.FU_OTTOMAN: case HBSchema.FU_STOOL: case HBSchema.FU_BENCH: case HBSchema.FU_ISLAND:
                case HBSchema.FU_UPPER_CABINET: case HBSchema.FU_RANGE_HOOD: case HBSchema.FU_FURNACE: case HBSchema.FU_HEAT_PUMP: case HBSchema.FU_FIREPLACE: case HBSchema.FU_PIANO: case HBSchema.FU_COAT_RACK: return 3;
                case HBSchema.FU_DESK: case HBSchema.FU_SOFA: case HBSchema.FU_CABINET: case HBSchema.FU_TOILET: case HBSchema.FU_WARDROBE: case HBSchema.FU_WATER_HEATER: case HBSchema.FU_BOOKSHELF: case HBSchema.FU_COFFEE_TABLE: case HBSchema.FU_LAMP: case HBSchema.FU_PLANT:
                case HBSchema.FU_DRESSER: case HBSchema.FU_SECTIONAL: case HBSchema.FU_RADIATOR: case HBSchema.FU_MIRROR: case HBSchema.FU_CAR: case HBSchema.FU_TREADMILL: return 4;
                default: return 1;
            }
        }

        static string StyleNames(int type)
        {
            switch (type)
            {
                case HBSchema.FU_BED: return "Wood headboard,Upholstered,Four-poster,Storage drawers,Daybed,Metal frame";
                case HBSchema.FU_DESK: return "Computer desk,Writing desk,L-shaped,Standing desk";
                case HBSchema.FU_STOVE: return "Electric coil,Gas,Induction,Double oven,Pro range";
                case HBSchema.FU_SOFA: return "Classic,Modern low,Chesterfield,Futon sleeper";
                case HBSchema.FU_TABLE: return "Rectangular,Round,Oval,Farmhouse with benches,Glass top";
                case HBSchema.FU_CABINET: return "Doors and drawers,Drawer stack,Handleless,Open shelves";
                case HBSchema.FU_FRIDGE: return "French door,Side by side,Top freezer,Bottom freezer,Wine cooler";
                case HBSchema.FU_SINK: return "Single bowl,Double bowl,Farmhouse,Vanity,Double vanity,Pedestal,Utility tub";
                case HBSchema.FU_TOILET: return "Two-piece,One-piece,Wall-hung,Bidet";
                case HBSchema.FU_SHOWER: return "Glass box,Walk-in,Neo-angle,Curtain,Tiled with bench";
                case HBSchema.FU_BATH: return "Alcove,Freestanding,Clawfoot,Corner,Tub and shower";
                case HBSchema.FU_WARDROBE: return "Hinged doors,Sliding mirror doors,Open rail,Armoire";
                case HBSchema.FU_WATER_HEATER: return "Gas tank,Electric tank,Tankless,Heat pump tank";
                case HBSchema.FU_WASHER: return "Front load,Top load,Stacked with dryer";
                case HBSchema.FU_DRYER: return "Front load,Classic,Ventless";
                case HBSchema.FU_DISHWASHER: return "Stainless,Panel front,Two drawers";
                case HBSchema.FU_NIGHTSTAND: return "Two drawers,Open shelf,Round";
                case HBSchema.FU_BOOKSHELF: return "Bookcase,Ladder,Cubes,Glass doors";
                case HBSchema.FU_ARMCHAIR: return "Classic,Wingback,Recliner,Wood frame,Tub chair";
                case HBSchema.FU_CHAIR: return "Upholstered,Ladder back,Shell";
                case HBSchema.FU_COFFEE_TABLE: return "Rectangular,Round,Nesting,Glass top";
                case HBSchema.FU_TV: return "On a console,Wall-mounted";
                case HBSchema.FU_LAMP: return "Floor lamp,Arc,Tripod,Uplighter";
                case HBSchema.FU_PLANT: return "Leafy tree,Snake plant,Palm,Cactus";
                case HBSchema.FU_RUG: return "Medallion,Round,Striped";
                case HBSchema.FU_BUNK_BED: return "Bunk bed,Loft with desk";
                case HBSchema.FU_CRIB: return "Crib,Toddler bed";
                case HBSchema.FU_DRESSER: return "Six drawers,Tall chest,With mirror,Changing table";
                case HBSchema.FU_OTTOMAN: return "Tufted,Round pouf,Footstool";
                case HBSchema.FU_SECTIONAL: return "Chaise on the right,Chaise on the left,Corner sofa,U-shape";
                case HBSchema.FU_STOOL: return "Round seat,With back,Saddle seat";
                case HBSchema.FU_BENCH: return "Wood,Upholstered,Shoe storage";
                case HBSchema.FU_ISLAND: return "Plain,With sink,With cooktop";
                case HBSchema.FU_UPPER_CABINET: return "Doors,Glass doors,Open shelves";
                case HBSchema.FU_MICROWAVE: return "Countertop,Over the range";
                case HBSchema.FU_RANGE_HOOD: return "Chimney,Under cabinet,Wood cover";
                case HBSchema.FU_FURNACE: return "Gas furnace,Air handler,Boiler";
                case HBSchema.FU_HEAT_PUMP: return "Outdoor unit,Round-fan condenser,Indoor wall unit";
                case HBSchema.FU_RADIATOR: return "Cast iron,Flat panel,Baseboard,Towel warmer";
                case HBSchema.FU_FIREPLACE: return "Brick with mantel,Modern linear,Wood stove";
                case HBSchema.FU_CEILING_FAN: return "Five blades with light,Three blades";
                case HBSchema.FU_MIRROR: return "Full length,Round,Vanity with lights,Leaning arch";
                case HBSchema.FU_PIANO: return "Upright,Grand,Digital";
                case HBSchema.FU_OFFICE_CHAIR: return "Task chair,Executive";
                case HBSchema.FU_CONSOLE: return "Wood with drawers,Metal and glass";
                case HBSchema.FU_COAT_RACK: return "Hall tree,Standing pole,Wall hooks";
                case HBSchema.FU_CAR: return "Sedan,SUV,Pickup,Hatchback";
                case HBSchema.FU_WORKBENCH: return "Bench with pegboard,Rolling tool chest";
                case HBSchema.FU_TREADMILL: return "Treadmill,Exercise bike,Rowing machine,Weight bench";
                case HBSchema.FU_POOL_TABLE: return "Pool table,Ping-pong table";
                default: return "Standard";
            }
        }

        public static string StyleName(int type, int style) { return Item(StyleNames(type), Clamped(style, Styles(type))); }

        /// The look that is drawn: one this version does not know, out of a newer code, becomes the usual one.
        public static int Clamped(int style, int count) { return style < 0 || style >= count ? 0 : style; }

        // ================================================================ sizes

        // Width, depth and height in mm. The first is HBSchema.FurnitureSize; "*n" before the name: a size of look n only.
        static string Sizes(int type)
        {
            switch (type)
            {
                case HBSchema.FU_BED: return "Queen with frame 1600 2050 600;Twin 965 1905 600;Twin XL 965 2030 600;Full 1372 1905 600;Queen 1524 2032 600;King 1930 2032 600;Cal king 1829 2134 600;*4Daybed 2030 1020 560";
                case HBSchema.FU_DESK: return "Standard 1400 700 750;Small 1000 550 750;Large 1800 800 750;*2L-shaped 1650 1500 750;*3Standing 1400 700 1050";
                case HBSchema.FU_STOVE: return "30 in 762 650 914;24 in 610 650 914;*436 in 914 700 914;*448 in 1219 700 914";
                case HBSchema.FU_SOFA: return "Three seats 2100 900 800;Loveseat 1500 900 800;Large 2400 950 800;*1Low 2300 980 700;*2Chesterfield 2200 950 760;*3Futon 2000 950 820";
                case HBSchema.FU_TABLE: return "Seats 6 1800 900 750;Seats 4 1200 800 750;Seats 8 2400 1000 750;Seats 10 3000 1100 750;*1Round 4 1200 1200 750;*1Round 6 1500 1500 750;*1Bistro 700 700 750;*2Oval 6 1900 1100 750;*3Farmhouse 2100 950 760";
                case HBSchema.FU_CABINET: return "6 ft run 1800 610 914;12 in 305 610 914;18 in 457 610 914;24 in 610 610 914;30 in 762 610 914;36 in 914 610 914;8 ft run 2440 610 914;Tall pantry 610 610 2130;Sideboard 1600 450 850";
                case HBSchema.FU_FRIDGE: return "36 in 910 750 1780;33 in 838 750 1730;30 in 762 750 1680;24 in 610 650 1700;Under counter 610 610 864;*4Wine cooler 610 610 864";
                case HBSchema.FU_SINK: return "30 in base 760 560 860;*133 in base 838 610 914;*236 in base 914 610 914;*3Vanity 24 in 610 480 860;*3Vanity 36 in 914 530 860;*4Vanity 60 in 1524 530 860;*5Pedestal 560 460 850;*6Tub 24 in 610 610 860;Powder room 457 400 860";
                case HBSchema.FU_TOILET: return "Standard 500 710 780;Compact 430 640 760;*2Wall-hung 380 560 800;*3Bidet 370 580 420";
                case HBSchema.FU_SHOWER: return "36 in 910 910 2000;32 in 813 813 2000;48 x 36 in 1220 910 2000;*160 x 36 in 1524 914 2000;*238 in corner 965 965 2000;*472 x 42 in 1830 1067 2100";
                case HBSchema.FU_BATH: return "60 x 30 in 760 1520 560;54 x 30 in 760 1372 530;72 x 36 in 914 1829 560;*1Freestanding 800 1700 580;*2Clawfoot 760 1680 620;*3Corner 60 in 1524 1524 560";
                case HBSchema.FU_WARDROBE: return "Double 1500 600 2100;Single 900 600 2100;Wide 2400 600 2300;*3Armoire 1200 600 1950";
                case HBSchema.FU_WATER_HEATER: return "50 gal 560 560 1520;40 gal 510 510 1470;75 gal 660 660 1520;Low 40 gal 610 610 1220;*2Tankless 470 260 680;*3Heat pump 50 gal 560 560 1650";
                case HBSchema.FU_WASHER: return "27 in 690 700 990;24 in compact 600 610 850;*1Top load 690 690 940;*2Stacked 690 760 1960";
                case HBSchema.FU_DRYER: return "27 in 690 700 990;24 in compact 600 610 850";
                case HBSchema.FU_DISHWASHER: return "24 in 610 610 914;18 in 457 610 914";
                case HBSchema.FU_NIGHTSTAND: return "Standard 500 420 1000;Wide 700 450 1000;*2Round 450 450 1000";
                case HBSchema.FU_BOOKSHELF: return "Medium 900 320 1900;Narrow 450 320 1900;Wide 1800 350 2100;Low 1200 320 900;*2Cubes 1470 390 1470;*1Ladder 700 420 1850";
                case HBSchema.FU_ARMCHAIR: return "Standard 850 850 850;Small 700 750 800;*1Wingback 780 850 1100;*2Recliner 950 1000 1050;*3Wood frame 720 800 800";
                case HBSchema.FU_CHAIR: return "Standard 480 520 900";
                case HBSchema.FU_COFFEE_TABLE: return "Standard 1100 600 420;Large 1300 700 420;Side table 500 500 550;*1Round 900 900 400";
                case HBSchema.FU_TV: return "65 in 1500 420 1200;55 in 1300 400 1100;75 in 1900 450 1350;*165 in, no console 1460 60 840;*155 in, no console 1240 60 710;*185 in, no console 1900 60 1090";
                case HBSchema.FU_LAMP: return "Standard 400 400 1600;*1Arc 450 1300 2000;*2Tripod 550 550 1550";
                case HBSchema.FU_PLANT: return "Large 500 500 1300;Small 300 300 600;Tall 800 800 2000";
                case HBSchema.FU_RUG: return "Medium 2000 1400 12;5 x 8 ft 2440 1524 12;6 x 9 ft 2743 1829 12;8 x 10 ft 3048 2438 12;9 x 12 ft 3658 2743 12;*1Round 6 ft 1829 1829 12;*2Runner 2440 700 12";
                case HBSchema.FU_BUNK_BED: return "Twin over twin 1040 2000 1700;Full over full 1450 2000 1750;*1Loft 1040 2000 1900";
                case HBSchema.FU_CRIB: return "Standard 760 1360 1000;*1Toddler bed 760 1400 650";
                case HBSchema.FU_DRESSER: return "Six drawers 1500 500 850;*1Tall chest 900 480 1300;Small 900 480 850;*3Changing table 1000 520 950";
                case HBSchema.FU_OTTOMAN: return "Standard 700 500 430;Bench size 1200 550 430;*1Pouf 550 550 420";
                case HBSchema.FU_SECTIONAL: return "Standard 2600 1700 820;Small 2200 1550 820;*2Corner 2600 2600 820;*3U-shape 3400 1800 820";
                case HBSchema.FU_STOOL: return "Counter height 420 420 650;Bar height 420 420 750;*1With back 450 480 1000";
                case HBSchema.FU_BENCH: return "Standard 1200 400 460;Short 900 380 460;Long 1600 400 460";
                case HBSchema.FU_ISLAND: return "6 ft 1800 950 914;4 ft 1200 700 914;8 ft 2440 1070 914;10 ft 3050 1220 914";
                case HBSchema.FU_UPPER_CABINET: return "6 ft run 1800 330 760;12 in 305 330 760;18 in 457 330 760;24 in 610 330 760;30 in 762 330 760;36 in 914 330 760;Tall 36 in 914 330 1067;Over the fridge 914 610 400";
                case HBSchema.FU_MICROWAVE: return "Standard 600 400 350;Small 480 350 280;*1Over the range 762 400 420";
                case HBSchema.FU_RANGE_HOOD: return "30 in 762 500 600;36 in 914 550 700;48 in 1219 600 700;*1Under cabinet 762 500 200";
                case HBSchema.FU_FURNACE: return "Standard 560 760 1400;*1Air handler 560 560 1500;*2Boiler 500 650 900";
                case HBSchema.FU_HEAT_PUMP: return "One fan 900 400 900;Two fans 950 400 1380;*1Condenser 36 in 890 890 900;*2Indoor head 900 230 300";
                case HBSchema.FU_RADIATOR: return "Medium 1000 120 600;Small 600 120 600;Large 1600 120 600;*2Baseboard 6 ft 1830 75 200;*3Towel warmer 550 110 1100";
                case HBSchema.FU_FIREPLACE: return "Standard 1400 450 1200;*1Linear 1600 350 1100;*2Stove 700 600 800";
                case HBSchema.FU_CEILING_FAN: return "52 in 1300 1300 350;44 in 1118 1118 350;60 in 1524 1524 350";
                case HBSchema.FU_MIRROR: return "Full length 700 40 1700;*1Round 28 in 711 40 711;*2Vanity 36 in 914 60 900;*2Vanity 60 in 1524 60 900;*3Leaning arch 800 300 1800";
                case HBSchema.FU_PIANO: return "Upright 1500 620 1200;*1Baby grand 1500 1600 1000;*1Grand 1550 2100 1000;*2Digital 1380 420 820";
                case HBSchema.FU_OFFICE_CHAIR: return "Standard 650 650 1050;*1Executive 700 720 1180";
                case HBSchema.FU_CONSOLE: return "Standard 1200 350 800;Long 1600 380 800;Small 800 300 780";
                case HBSchema.FU_COAT_RACK: return "Hall tree 900 300 1800;*1Pole 480 480 1800;*2Wall hooks 900 120 260";
                case HBSchema.FU_CAR: return "Sedan 1850 4600 1500;*1SUV 1980 4850 1780;*2Pickup 2030 5800 1920;*3Hatchback 1780 4100 1500";
                case HBSchema.FU_WORKBENCH: return "6 ft 1800 650 900;8 ft 2440 700 900;*1Tool chest 700 460 1000";
                case HBSchema.FU_TREADMILL: return "Treadmill 850 1900 1400;*1Bike 550 1200 1300;*2Rower 600 2400 900;*3Weight bench 1300 1500 1150";
                case HBSchema.FU_POOL_TABLE: return "8 ft 1420 2540 800;7 ft 1240 2240 800;9 ft 1550 2830 800;*1Ping-pong 1525 2740 760";
                default: return "Standard " + Digits(HBSchema.FurnitureSize(type, 0)) + " " + Digits(HBSchema.FurnitureSize(type, 1)) + " " + Digits(HBSchema.FurnitureSize(type, 2));
            }
        }

        /// Usual sizes, at least 1. Size 0 is HBSchema.FurnitureSize.
        public static int Presets(int type)
        {
            string s = Sizes(type);
            int n = 1;
            for (int i = 0; i < s.Length; i++) if ((int)s[i] == SEMI) n++;
            return n;
        }

        public static string PresetName(int type, int preset)
        {
            string s = Sizes(type), name = "";
            int i = StartOf(s, preset, SEMI), end = i;
            if (i < s.Length && (int)s[i] == STAR) i += 2;
            while (end < s.Length && (int)s[end] != SEMI) end++;
            for (int k = 0; k < 3; k++) { end--; while (end > i && (int)s[end] != SPACE) end--; }
            for (; i < end; i++) name = name + s[i];
            return name;
        }

        /// which: 0 width, 1 depth, 2 height, in mm.
        public static int PresetSize(int type, int preset, int which)
        {
            string s = Sizes(type);
            int i = StartOf(s, preset, SEMI), v = 0, k = 1;
            while (i < s.Length && (int)s[i] != SEMI) i++;
            // the numbers, read from the end
            for (int skip = 2 - which; ;)
            {
                i--;
                if (i < 0) return 0;
                if ((int)s[i] == SPACE) { if (skip == 0) return v; skip--; continue; }
                if (skip == 0) { v += ((int)s[i] - 48) * k; k = k * 10; }
            }
        }

        /// The look a size belongs to, or -1 when it is for all of them: a 6 ft round table is round.
        public static int PresetLook(int type, int preset)
        {
            string s = Sizes(type);
            int i = StartOf(s, preset, SEMI);
            return i + 1 < s.Length && (int)s[i] == STAR ? (int)s[i + 1] - 48 : -1;
        }

        /// The size a look comes in: most looks fit any size and answer 0, a tankless heater is far smaller than a tank.
        public static int PresetOf(int type, int style)
        {
            string s = Sizes(type);
            int n = 0;
            for (int i = 0; i < s.Length; i++)
            {
                if ((int)s[i] == SEMI) n++;
                else if ((int)s[i] == STAR && (int)s[i + 1] - 48 == style) return n;
            }
            return 0;
        }

        /// The usual width, depth (which 1) or height (2) of a piece in this look.
        public static int SizeOf(int type, int style, int which) { return style == 0 ? HBSchema.FurnitureSize(type, which) : PresetSize(type, PresetOf(type, style), which); }

        // ================================================================ where it hangs

        /// Whether a piece can hang at all; asked for every piece, so it is quick.
        public static bool Hangs(int type, int style)
        {
            return type >= HBSchema.FU_UPPER_CABINET ? type != HBSchema.FU_CAR : style != 0 && (type == HBSchema.FU_TV || type == HBSchema.FU_WATER_HEATER);
        }

        /// Height of the underside above the floor in mm: 0 for what stands, more for what hangs on a wall or ceiling.
        public static int Mount(int type, int high, int levelHeight) { return MountOf(type, 0, high, levelHeight); }

        /// The same for one look: a tank stands, a tankless heater hangs.
        public static int MountOf(int type, int style, int high, int levelHeight)
        {
            int z = 0;
            switch (type)
            {
                case HBSchema.FU_CEILING_FAN: z = levelHeight; break;                                        // under the ceiling
                case HBSchema.FU_UPPER_CABINET: z = high <= 450 ? 1800 : 1372; break;                        // 18 in over a counter; short ones over a fridge
                case HBSchema.FU_RANGE_HOOD: z = 1600; break;                                                // 27 in over the burners
                case HBSchema.FU_MICROWAVE: z = style == 1 ? 1372 : 914; break;                              // on the counter
                case HBSchema.FU_MIRROR: z = style == 3 ? 0 : high > 1300 ? 150 : 1550 - high / 2; break;    // middle at eye height
                case HBSchema.FU_WATER_HEATER: z = style == 2 ? 1700 - high / 2 : 0; if (z < 300 && style == 2) z = 300; break;
                case HBSchema.FU_HEAT_PUMP: z = style == 2 ? 2100 : 0; break;
                case HBSchema.FU_TV: z = style == 1 ? 1250 - high / 2 : 0; break;
                case HBSchema.FU_RADIATOR: z = style == 2 ? 0 : style == 3 ? 700 : 100; break;
                case HBSchema.FU_COAT_RACK: z = style == 2 ? 1550 : 0; break;
                default: return 0;
            }
            int most = levelHeight - high;
            if (z > most) z = most;
            return z < 0 ? 0 : z;
        }

        // ================================================================ floor to keep free

        /// Floor to keep free, in mm: side 0 in front, 1 on each side, 2 behind. Usual US advice for comfort (NKBA for
        /// kitchens and baths), rounded; not a check against any building code.
        public static int Clearance(int type, int side)
        {
            int front = 0, beside = 0, behind = 0;
            switch (type)
            {
                case HBSchema.FU_BED: front = 760; beside = 610; break;
                case HBSchema.FU_BUNK_BED: front = 610; beside = 760; break;
                case HBSchema.FU_CRIB: front = 610; beside = 610; break;
                case HBSchema.FU_DESK: behind = 1000; break; // the chair is behind it
                case HBSchema.FU_STOVE: case HBSchema.FU_CABINET: case HBSchema.FU_FRIDGE: case HBSchema.FU_ISLAND: front = 1070; break;
                case HBSchema.FU_DISHWASHER: front = 900; break;
                case HBSchema.FU_SINK: case HBSchema.FU_SHOWER: case HBSchema.FU_BATH: front = 760; break;
                case HBSchema.FU_TOILET: front = 760; beside = 130; break;
                case HBSchema.FU_SOFA: case HBSchema.FU_SECTIONAL: front = 450; break;
                case HBSchema.FU_ARMCHAIR: front = 450; break;
                case HBSchema.FU_TABLE: front = 900; beside = 900; behind = 900; break;
                case HBSchema.FU_WARDROBE: case HBSchema.FU_DRESSER: front = 900; break;
                case HBSchema.FU_BOOKSHELF: case HBSchema.FU_CONSOLE: case HBSchema.FU_COAT_RACK: front = 760; break;
                case HBSchema.FU_WATER_HEATER: case HBSchema.FU_FURNACE: front = 760; break;
                case HBSchema.FU_WASHER: case HBSchema.FU_DRYER: front = 900; break;
                case HBSchema.FU_HEAT_PUMP: front = 600; beside = 300; break;
                case HBSchema.FU_RADIATOR: front = 150; break;
                case HBSchema.FU_FIREPLACE: front = 900; beside = 150; break;
                case HBSchema.FU_TV: front = 1500; break;
                case HBSchema.FU_PIANO: front = 900; break;
                case HBSchema.FU_CAR: front = 600; beside = 800; behind = 600; break;
                case HBSchema.FU_WORKBENCH: front = 900; break;
                case HBSchema.FU_TREADMILL: beside = 500; behind = 1800; break;
                case HBSchema.FU_POOL_TABLE: front = 1500; beside = 1500; behind = 1500; break; // a cue
                case HBSchema.FU_CHAIR: case HBSchema.FU_OFFICE_CHAIR: case HBSchema.FU_STOOL: behind = 450; break;
                case HBSchema.FU_MIRROR: front = 760; break;
                default: break;
            }
            return side == 0 ? front : side == 1 ? beside : behind;
        }

        // ================================================================ what has to be led to it

        /// Bits N_*: water, drain, power, gas, exhaust. A plain lamp or TV says 120 V too: it wants an outlet near it.
        public static int Needs(int type, int style)
        {
            switch (type)
            {
                case HBSchema.FU_STOVE: return style == 1 || style == 4 ? N_GAS + N_120 : N_240;
                case HBSchema.FU_FRIDGE: return style == 0 || style == 1 ? N_120 + N_COLD : N_120; // water and ice in the door
                case HBSchema.FU_SINK: return N_COLD + N_HOT + N_DRAIN + N_VENT;
                case HBSchema.FU_TOILET: return style == 3 ? N_COLD + N_HOT + N_DRAIN + N_VENT : N_COLD + N_DRAIN + N_VENT;
                case HBSchema.FU_SHOWER: case HBSchema.FU_BATH: return N_COLD + N_HOT + N_DRAIN + N_VENT;
                case HBSchema.FU_WATER_HEATER: return style == 0 ? N_COLD + N_HOT + N_GAS + N_EXHAUST : style == 1 ? N_COLD + N_HOT + N_240 : style == 2 ? N_COLD + N_HOT + N_GAS + N_EXHAUST + N_120 : N_COLD + N_HOT + N_240 + N_DRAIN;
                case HBSchema.FU_WASHER: return style == 2 ? N_COLD + N_HOT + N_DRAIN + N_VENT + N_120 + N_240 + N_EXHAUST : N_COLD + N_HOT + N_DRAIN + N_VENT + N_120;
                case HBSchema.FU_DRYER: return style == 2 ? N_240 + N_DRAIN : N_240 + N_EXHAUST;
                case HBSchema.FU_DISHWASHER: return N_HOT + N_DRAIN + N_120;
                case HBSchema.FU_ISLAND: return style == 1 ? N_COLD + N_HOT + N_DRAIN + N_VENT + N_120 : style == 2 ? N_240 + N_120 : N_120;
                case HBSchema.FU_MICROWAVE: case HBSchema.FU_TV: case HBSchema.FU_LAMP: case HBSchema.FU_DESK: case HBSchema.FU_NIGHTSTAND: case HBSchema.FU_CEILING_FAN: case HBSchema.FU_WORKBENCH: return N_120;
                case HBSchema.FU_RANGE_HOOD: return N_120 + N_EXHAUST;
                case HBSchema.FU_FURNACE: return style == 0 ? N_GAS + N_120 + N_EXHAUST + N_DRAIN : style == 1 ? N_240 + N_DRAIN : N_GAS + N_120 + N_EXHAUST + N_COLD;
                case HBSchema.FU_HEAT_PUMP: return style == 2 ? N_DRAIN : N_240;
                case HBSchema.FU_RADIATOR: return style == 2 ? N_240 : style == 3 ? N_120 : 0; // the others are fed by the boiler
                case HBSchema.FU_FIREPLACE: return style == 1 ? N_GAS + N_120 + N_EXHAUST : N_EXHAUST;
                case HBSchema.FU_MIRROR: return style == 2 ? N_120 : 0;
                case HBSchema.FU_PIANO: return style == 2 ? N_120 : 0;
                case HBSchema.FU_TREADMILL: return style == 0 ? N_120 : 0;
                default: return 0;
            }
        }

        // ================================================================ doors and windows

        /// Looks of an opening (HBSchema.OP_*), at least 1.
        public static int OpeningStyles(int type)
        {
            return type == HBSchema.OP_DOOR ? 8 : type == HBSchema.OP_ENTRY ? 4 : type == HBSchema.OP_BACKDOOR ? 6 : type == HBSchema.OP_WINDOW ? 7 : 3;
        }

        // door looks by what they do, whatever the kind of door
        public const int D_PANEL = 0, D_GLASS = 1, D_DOUBLE = 2, D_SLIDING = 3, D_POCKET = 4, D_BIFOLD = 5, D_BARN = 6, D_FLUSH = 7;
        public const int E_PANEL = 0, E_CRAFTSMAN = 1, E_DOUBLE = 2, E_SIDELIGHTS = 3;
        public const int B_HALF_GLASS = 0, B_GLASS = 1, B_DOUBLE = 2, B_PATIO = 3, B_SOLID = 4, B_GARAGE = 5;
        public const int W_HUNG = 0, W_CASEMENT = 1, W_SLIDING = 2, W_PICTURE = 3, W_AWNING = 4, W_BAY = 5, W_GRID = 6;
        public const int P_CASED = 0, P_PLAIN = 1, P_ARCH = 2;

        public static string OpeningStyleName(int type, int style)
        {
            style = Clamped(style, OpeningStyles(type));
            if (type == HBSchema.OP_DOOR) return Item("Panel,Glazed,Double,Sliding closet,Pocket,Bifold,Barn,Flush", style);
            if (type == HBSchema.OP_ENTRY) return Item("Panel,Craftsman,Double,With sidelights", style);
            if (type == HBSchema.OP_BACKDOOR) return Item("Half glass,Full glass,French doors,Sliding patio,Solid,Garage door", style);
            if (type == HBSchema.OP_WINDOW) return Item("Double hung,Casement,Sliding,Picture,Awning,Bay,Colonial grid", style);
            return Item("Cased,Plain drywall,Arched", style);
        }

        /// Usual width (which 0), height (1) and sill (2) of a look. Look 0 is as HBTools.OpeningSize.
        public static int OpeningSizeOf(int type, int style, int which)
        {
            if (which == 0 && Wide(type, style))
            {
                if (type == HBSchema.OP_ENTRY) return style == E_SIDELIGHTS ? 1600 : 1830;
                if (type == HBSchema.OP_BACKDOOR) return style == B_GARAGE ? 2740 : 1830;
                return style == D_BIFOLD ? 1220 : 1524;
            }
            if (type == HBSchema.OP_BACKDOOR && style == B_GARAGE && which == 1) return 2130;
            if (type == HBSchema.OP_WINDOW)
            {
                if (style == W_CASEMENT) return which == 0 ? 1200 : which == 1 ? 1200 : 900;
                if (style == W_SLIDING) return which == 0 ? 1500 : which == 1 ? 1000 : 1050;
                if (style == W_PICTURE) return which == 0 ? 1800 : which == 1 ? 1500 : 600;
                if (style == W_AWNING) return which == 0 ? 900 : which == 1 ? 500 : 1550;
                if (style == W_BAY) return which == 0 ? 2400 : which == 1 ? 1500 : 500;
            }
            return HBTools.OpeningSize(type, which);
        }

        // looks with more than one leaf, wider than a door
        static bool Wide(int type, int style)
        {
            if (type == HBSchema.OP_DOOR) return style == D_DOUBLE || style == D_SLIDING || style == D_BIFOLD;
            if (type == HBSchema.OP_ENTRY) return style == E_DOUBLE || style == E_SIDELIGHTS;
            return type == HBSchema.OP_BACKDOOR && (style == B_DOUBLE || style == B_PATIO || style == B_GARAGE);
        }

        /// Smallest (max 0) and largest (max 1) width of an opening in this look.
        public static int OpeningLimit(int type, int style, int max)
        {
            if (type == HBSchema.OP_WINDOW) return max == 0 ? (style == W_BAY ? 1500 : 500) : style == W_BAY ? 3600 : 3000;
            if (type == HBSchema.OP_PASSAGE) return max == 0 ? 700 : 3000;
            if (type == HBSchema.OP_BACKDOOR && style == B_GARAGE) return max == 0 ? 2100 : 5500;
            if (Wide(type, style)) return max == 0 ? (type == HBSchema.OP_DOOR ? 900 : 1200) : type == HBSchema.OP_BACKDOOR && style == B_PATIO ? 3700 : 2500;
            return max == 0 ? 700 : 1000;
        }

        // ================================================================ reading the lists

        const int COMMA = 44, SEMI = 59, STAR = 42, SPACE = 32; // characters

        // Where entry n starts.
        static int StartOf(string s, int n, int split)
        {
            int i = 0;
            while (n > 0 && i < s.Length) { if ((int)s[i] == split) n--; i++; }
            return i;
        }

        static string Item(string s, int n)
        {
            string r = "";
            for (int i = StartOf(s, n, COMMA); i < s.Length && (int)s[i] != COMMA; i++) r = r + s[i];
            return r;
        }

        static string Digits(int v)
        {
            string s = "0123456789", r = "";
            for (int k = 1000; k > 0; k = k / 10) if (v >= k) r = r + s[v / k % 10];
            return r;
        }
    }
}
