namespace HouseBuilder
{
    /// The layout is one int[]: a header, then fixed-size records. Lengths are whole millimetres.
    /// Everything in Core/ is static C# in the subset UdonSharp accepts, because the same files run
    /// in the world, in the .NET command line and (translated by tools/kernel2js) in the browser.
    public static class HBSchema
    {
        // header
        public const int COUNT = 0, NEXT_ID = 1, REVISION = 2, GRID_KIND = 3, GRID_SIZE = 4, BASELINE = 5,
            NORTH = 6,  // degrees counter-clockwise from +y to true north, 0..359: sun and wind need it
            WANTS = 7;  // bit 0 pipes, bit 1 wiring: drawn by HBServices, so a house code may leave the lines out and have them drawn again
        public const int HEADER = 8;
        // record: id, kind, level id, then up to 9 fields
        public const int STRIDE = 12, ID = 0, KIND = 1, LEVEL = 2, F = 3, FIELDS = 9;

        public const int K_LEVEL = 1, K_WALL = 2, K_OPENING = 3, K_FLOOR = 4, K_STAIR = 5, K_FURNITURE = 6, K_ELECTRICAL = 7, K_PLUMBING = 8,
            K_ROOM = 9; // what a room is for: a tag at a point inside it. Walls make the room, the tag only names it
        public const int KINDS = 10;

        // field offsets from the start of a record
        public const int LV_ELEV = 3, LV_HEIGHT = 4, LV_DEPTH = 5;
        public const int X0 = 3, Y0 = 4, X1 = 5, Y1 = 6;
        public const int W_HEIGHT = 7, W_THICK = 8, W_ROLE = 9;
        public const int O_WALL = 3, O_OFFSET = 4, O_WIDTH = 5, O_HEIGHT = 6, O_SILL = 7, O_TYPE = 8, O_HINGE = 9, O_STYLE = 10; // style: a look out of HBCatalog, 0 the usual one
        public const int FL_TYPE = 7, FL_SKEW0 = 8, FL_SKEW1 = 9; // skew: how far the left and right edges have moved in x by the time they reach y1
        public const int S_DIR = 5, S_WIDTH = 6, S_RUN = 7, S_STEPS = 8;
        public const int U_ROT = 5, U_TYPE = 6, U_W = 7, U_D = 8, U_H = 9, U_STYLE = 10;
        public const int T_USE = 5;
        public const int MAX_STYLES = 32;
        public const int USE_ANY = 0, USE_BEDROOM = 1, USE_BATHROOM = 2, USE_KITCHEN = 3, USE_LIVING = 4, USE_DINING = 5, USE_STUDY = 6, USE_UTILITY = 7, USE_HALL = 8, USE_CLOSET = 9, USE_GARAGE = 10, USE_NURSERY = 11, USES = 12;
        public const int R_Z0 = 5, R_X1 = 6, R_Y1 = 7, R_Z1 = 8, R_TYPE = 9, R_SIZE = 10;
        public const int U_AUTO = 11, R_AUTO = 11; // 1 = drawn by HBServices, 0 = by a player. Not counted in FieldCount: HBPack keeps it in the kind byte

        public const int ROLE_INTERIOR = 0, ROLE_EXTERIOR = 1;
        public const int OP_DOOR = 0, OP_ENTRY = 1, OP_BACKDOOR = 2, OP_WINDOW = 3, OP_PASSAGE = 4;
        public const int MAX_OPENINGS = 32; // in one wall
        public const int FLOOR_SOLID = 0, FLOOR_VOID = 1;
        public const int FU_BED = 0, FU_DESK = 1, FU_STOVE = 2, FU_SOFA = 3, FU_TABLE = 4, FU_CABINET = 5, FU_FRIDGE = 6, FU_SINK = 7, FU_TOILET = 8, FU_SHOWER = 9, FU_BATH = 10, FU_WARDROBE = 11,
            FU_WATER_HEATER = 12, FU_WASHER = 13, FU_DRYER = 14, FU_DISHWASHER = 15, FU_NIGHTSTAND = 16, FU_BOOKSHELF = 17, FU_ARMCHAIR = 18, FU_CHAIR = 19,
            FU_COFFEE_TABLE = 20, FU_TV = 21, FU_LAMP = 22, FU_PLANT = 23, FU_RUG = 24,
            FU_BUNK_BED = 25, FU_CRIB = 26, FU_DRESSER = 27, FU_OTTOMAN = 28, FU_SECTIONAL = 29, FU_STOOL = 30, FU_BENCH = 31, FU_ISLAND = 32, FU_UPPER_CABINET = 33, FU_MICROWAVE = 34, FU_RANGE_HOOD = 35, FU_FURNACE = 36, FU_HEAT_PUMP = 37, FU_RADIATOR = 38, FU_FIREPLACE = 39, FU_CEILING_FAN = 40, FU_MIRROR = 41, FU_PIANO = 42, FU_OFFICE_CHAIR = 43, FU_CONSOLE = 44, FU_COAT_RACK = 45, FU_CAR = 46, FU_WORKBENCH = 47, FU_TREADMILL = 48, FU_POOL_TABLE = 49;
        public const int FURNITURE_TYPES = 50; // new ones go at the end: the numbers are in saved houses
        public const int EL_CABLE = 0, EL_OUTLET = 1, EL_SWITCH = 2, EL_LIGHT = 3, EL_PANEL = 4;
        public const int PL_COLD = 0, PL_HOT = 1, PL_DRAIN = 2, PL_VENT = 3;

        public static int FieldCount(int kind)
        {
            switch (kind)
            {
                case K_LEVEL: return 3;
                case K_WALL: return 7;
                case K_OPENING: return 8;
                case K_FLOOR: return 7;
                case K_STAIR: return 6;
                case K_FURNITURE: return 8;
                case K_ELECTRICAL: return 8;
                case K_PLUMBING: return 8;
                case K_ROOM: return 3;
                default: return 0;
            }
        }

        /// The same for houses packed before version 3, which knew no styles.
        public static int FieldCountIn(int version, int kind)
        {
            return version < 3 && (kind == K_OPENING || kind == K_FURNITURE) ? 7 : FieldCount(kind);
        }

        /// A field that JSON may leave out when it is 0, so older files stay readable.
        public static bool Optional(int kind, int field) { return (kind == K_OPENING && field == O_STYLE) || (kind == K_FURNITURE && field == U_STYLE); }

        /// Name of the JSON array that holds this kind.
        public static string KindName(int kind)
        {
            switch (kind)
            {
                case K_LEVEL: return "levels";
                case K_WALL: return "walls";
                case K_OPENING: return "openings";
                case K_FLOOR: return "floors";
                case K_STAIR: return "stairs";
                case K_FURNITURE: return "furniture";
                case K_ELECTRICAL: return "electrical";
                case K_PLUMBING: return "plumbing";
                case K_ROOM: return "rooms";
                default: return "";
            }
        }

        /// Comma separated JSON names, in record order.
        public static string FieldNames(int kind)
        {
            switch (kind)
            {
                case K_LEVEL: return "elevation,height,floorDepth";
                case K_WALL: return "x0,y0,x1,y1,height,thickness,role";
                case K_OPENING: return "wall,offset,width,height,sill,type,hinge,style";
                case K_FLOOR: return "x0,y0,x1,y1,type,skewLeft,skewRight";
                case K_STAIR: return "x,y,direction,width,run,steps";
                case K_FURNITURE: return "x,y,facing,type,width,depth,height,style";
                case K_ELECTRICAL: return "x0,y0,z0,x1,y1,z1,type,circuit";
                case K_PLUMBING: return "x0,y0,z0,x1,y1,z1,type,diameter";
                case K_ROOM: return "x,y,use";
                default: return "";
            }
        }

        /// Comma separated names for a field written as a word in JSON, or "" for a plain number.
        public static string EnumNames(int kind, int field)
        {
            if (kind == K_WALL && field == W_ROLE) return "interior,exterior";
            if (kind == K_OPENING && field == O_TYPE) return "door,entry,backdoor,window,passage";
            if (kind == K_OPENING && field == O_HINGE) return "start,end,startfar,endfar"; // bit 0: which end; bit 1: swings to the right of x0,y0 -> x1,y1 instead of the left
            if (kind == K_FLOOR && field == FL_TYPE) return "solid,void";
            if (kind == K_FURNITURE && field == U_TYPE) return "bed,desk,stove,sofa,table,cabinet,fridge,sink,toilet,shower,bath,wardrobe,waterheater,washer,dryer,dishwasher,nightstand,bookshelf,armchair,chair,coffeetable,tv,lamp,plant,rug,bunkbed,crib,dresser,ottoman,sectional,stool,bench,island,uppercabinet,microwave,rangehood,furnace,heatpump,radiator,fireplace,ceilingfan,mirror,piano,officechair,console,coatrack,car,workbench,treadmill,pooltable";
            if (kind == K_ELECTRICAL && field == R_TYPE) return "cable,outlet,switch,light,panel";
            if (kind == K_PLUMBING && field == R_TYPE) return "cold,hot,drain,vent";
            if (kind == K_ROOM && field == T_USE) return "any,bedroom,bathroom,kitchen,living,dining,study,utility,hall,closet,garage,nursery";
            return "";
        }

        public static int EnumCount(int kind, int field)
        {
            if (kind == K_WALL && field == W_ROLE) return 2;
            if (kind == K_OPENING && field == O_TYPE) return 5;
            if (kind == K_OPENING && field == O_HINGE) return 4;
            if (kind == K_FLOOR && field == FL_TYPE) return 2;
            if (kind == K_FURNITURE && field == U_TYPE) return FURNITURE_TYPES;
            if (kind == K_ELECTRICAL && field == R_TYPE) return 5;
            if (kind == K_PLUMBING && field == R_TYPE) return 4;
            if (kind == K_ROOM && field == T_USE) return USES;
            return 0;
        }

        /// Width, depth, height in mm for a furniture type. which: 0 width, 1 depth, 2 height.
        public static int FurnitureSize(int type, int which)
        {
            switch (type)
            {
                case FU_BED: return which == 0 ? 1600 : which == 1 ? 2050 : 600;
                case FU_DESK: return which == 0 ? 1400 : which == 1 ? 700 : 750;
                case FU_STOVE: return which == 0 ? 762 : which == 1 ? 650 : 914;
                case FU_SOFA: return which == 0 ? 2100 : which == 1 ? 900 : 800;
                case FU_TABLE: return which == 0 ? 1800 : which == 1 ? 900 : 750;
                case FU_CABINET: return which == 0 ? 1800 : which == 1 ? 610 : 914;
                case FU_FRIDGE: return which == 0 ? 910 : which == 1 ? 750 : 1780;
                case FU_SINK: return which == 0 ? 760 : which == 1 ? 560 : 860;
                case FU_TOILET: return which == 0 ? 500 : which == 1 ? 710 : 780;
                case FU_SHOWER: return which == 0 ? 910 : which == 1 ? 910 : 2000;
                case FU_BATH: return which == 0 ? 760 : which == 1 ? 1520 : 560;
                case FU_WARDROBE: return which == 0 ? 1500 : which == 1 ? 600 : 2100;
                case FU_WATER_HEATER: return which == 0 ? 560 : which == 1 ? 560 : 1520;
                case FU_WASHER: return which == 0 ? 690 : which == 1 ? 700 : 990;
                case FU_DRYER: return which == 0 ? 690 : which == 1 ? 700 : 990;
                case FU_DISHWASHER: return which == 0 ? 610 : which == 1 ? 610 : 914;
                case FU_NIGHTSTAND: return which == 0 ? 500 : which == 1 ? 420 : 1000;
                case FU_BOOKSHELF: return which == 0 ? 900 : which == 1 ? 320 : 1900;
                case FU_ARMCHAIR: return which == 0 ? 850 : which == 1 ? 850 : 850;
                case FU_CHAIR: return which == 0 ? 480 : which == 1 ? 520 : 900;
                case FU_COFFEE_TABLE: return which == 0 ? 1100 : which == 1 ? 600 : 420;
                case FU_TV: return which == 0 ? 1500 : which == 1 ? 420 : 1200;
                case FU_LAMP: return which == 0 ? 400 : which == 1 ? 400 : 1600;
                case FU_PLANT: return which == 0 ? 500 : which == 1 ? 500 : 1300;
                case FU_RUG: return which == 0 ? 2000 : which == 1 ? 1400 : 12;
                case FU_BUNK_BED: return which == 0 ? 1040 : which == 1 ? 2000 : 1700;
                case FU_CRIB: return which == 0 ? 760 : which == 1 ? 1360 : 1000;
                case FU_DRESSER: return which == 0 ? 1500 : which == 1 ? 500 : 850;
                case FU_OTTOMAN: return which == 0 ? 700 : which == 1 ? 500 : 430;
                case FU_SECTIONAL: return which == 0 ? 2600 : which == 1 ? 1700 : 820;
                case FU_STOOL: return which == 0 ? 420 : which == 1 ? 420 : 650;
                case FU_BENCH: return which == 0 ? 1200 : which == 1 ? 400 : 460;
                case FU_ISLAND: return which == 0 ? 1800 : which == 1 ? 950 : 914;
                case FU_UPPER_CABINET: return which == 0 ? 1800 : which == 1 ? 330 : 760;
                case FU_MICROWAVE: return which == 0 ? 600 : which == 1 ? 400 : 350;
                case FU_RANGE_HOOD: return which == 0 ? 762 : which == 1 ? 500 : 600;
                case FU_FURNACE: return which == 0 ? 560 : which == 1 ? 760 : 1400;
                case FU_HEAT_PUMP: return which == 0 ? 900 : which == 1 ? 400 : 900;
                case FU_RADIATOR: return which == 0 ? 1000 : which == 1 ? 120 : 600;
                case FU_FIREPLACE: return which == 0 ? 1400 : which == 1 ? 450 : 1200;
                case FU_CEILING_FAN: return which == 0 ? 1300 : which == 1 ? 1300 : 350;
                case FU_MIRROR: return which == 0 ? 700 : which == 1 ? 40 : 1700;
                case FU_PIANO: return which == 0 ? 1500 : which == 1 ? 620 : 1200;
                case FU_OFFICE_CHAIR: return which == 0 ? 650 : which == 1 ? 650 : 1050;
                case FU_CONSOLE: return which == 0 ? 1200 : which == 1 ? 350 : 800;
                case FU_COAT_RACK: return which == 0 ? 900 : which == 1 ? 300 : 1800;
                case FU_CAR: return which == 0 ? 1850 : which == 1 ? 4600 : 1500;
                case FU_WORKBENCH: return which == 0 ? 1800 : which == 1 ? 650 : 900;
                case FU_TREADMILL: return which == 0 ? 850 : which == 1 ? 1900 : 1400;
                case FU_POOL_TABLE: return which == 0 ? 1420 : which == 1 ? 2540 : 800;
                default: return 1000;
            }
        }
    }
}
