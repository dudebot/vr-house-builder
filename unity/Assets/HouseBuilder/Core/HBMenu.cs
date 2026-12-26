namespace HouseBuilder
{
    /// What the bar offers: tools, the kinds inside each tool, and the numbers the bar, the keys and the hand
    /// use to talk about them. Order here is the order on the bar and of the wheel.
    public static class HBMenu
    {
        // Change comes first: a player begins with it, and it never makes anything by itself
        public const int T_CHANGE = 0, T_BUILD = 1, T_DOOR = 2, T_WINDOW = 3, T_FURNITURE = 4, T_STAIRS = 5, T_DELETE = 6, T_HOUSE = 7, TOOLS = 8;
        public const int B_ROOM = 0, B_SLANTED = 1, B_FLOOR = 2, B_HOLE = 3;
        // the first House item is a harmless one: the wheel wraps, so one notch too many from Change lands on it
        public const int H_FLOW = 0, H_SERVICES = 1, H_INSIDE = 2, H_STUDS = 3, H_COPYUP = 4, H_SAVE = 5, H_LOAD = 6, H_EXAMPLE = 7, H_WHO = 8, H_REMOVE = 9, H_EMPTY = 10, H_BEAM = 11;
        public const int LISTS = 7, PIECES = 50, SETS = 7, SLOTS = 3;

        // commands: Do(cmd, arg) on the hand
        public const int CMD_NONE = 0, CMD_TOOL = 1, CMD_KIND = 2, CMD_SLOT = 3, CMD_UNDO = 4, CMD_REDO = 5, CMD_FLOOR = 6, CMD_ABOVE = 7, CMD_AWAY = 8, CMD_ALLOW = 9, CMD_REFUSE = 10, CMD_KINDSTEP = 11, CMD_SAME = 12, CMD_TURN = 13,
            CMD_ROW = 14, // furniture row: 0 rooms, 1 pieces, 2 sets
            CMD_EMPTY = 15; // "Start empty", while nobody has built anything

        // tiles of the small menu that opens at a tapped thing or, with Change, at a tapped spot of the floor (HBTapMenu);
        // left to right in this order, never more than five at once
        public const int TAP_DOOR = 0, TAP_WINDOW = 1, TAP_FURNISH = 2, TAP_WALL = 3, TAP_ROOM = 4, TAP_MOVE = 5, TAP_DRAW = 6, TAP_TURN = 7, TAP_LOOK = 8, TAP_SAME = 9, TAP_DELETE = 10, TAPS = 11;

        public static string TapName(int tile)
        {
            switch (tile)
            {
                case TAP_DOOR: return "Door";
                case TAP_WINDOW: return "Window";
                case TAP_FURNISH: return "Furniture here";
                case TAP_WALL: return "Wall from here";
                case TAP_ROOM: return "Room here";
                case TAP_MOVE: return "Move";
                case TAP_DRAW: return "Draw from here"; // a room or a wall that begins at this wall
                case TAP_TURN: return "Turn";
                case TAP_LOOK: return "Look";
                case TAP_SAME: return "Same again";
                default: return "Delete";
            }
        }

        public static int Kinds(int tool)
        {
            switch (tool)
            {
                case T_BUILD: return 4;
                case T_DOOR: return 2;
                case T_WINDOW: return 2;
                case T_FURNITURE: return LISTS + PIECES + SETS;
                case T_HOUSE: return 11; // and H_BEAM, in VR only
                default: return 1;
            }
        }

        public static string ToolName(int tool)
        {
            switch (tool)
            {
                case T_CHANGE: return "Change";
                case T_BUILD: return "Build";
                case T_DOOR: return "Door";
                case T_WINDOW: return "Window";
                case T_FURNITURE: return "Furniture";
                case T_STAIRS: return "Stairs";
                case T_DELETE: return "Delete";
                default: return "House";
            }
        }

        /// Type of furniture (HBSchema.FU_*) of a Furniture kind, or -1 when it is a list or a set.
        /// By room, the rooms in the order of the lists.
        public static int PieceOf(int kind)
        {
            switch (kind)
            {
                case 7: return HBSchema.FU_BED;
                case 8: return HBSchema.FU_BUNK_BED;
                case 9: return HBSchema.FU_CRIB;
                case 10: return HBSchema.FU_NIGHTSTAND;
                case 11: return HBSchema.FU_WARDROBE;
                case 12: return HBSchema.FU_DRESSER;
                case 13: return HBSchema.FU_MIRROR;
                case 14: return HBSchema.FU_TOILET;
                case 15: return HBSchema.FU_SINK;
                case 16: return HBSchema.FU_SHOWER;
                case 17: return HBSchema.FU_BATH;
                case 18: return HBSchema.FU_STOVE;
                case 19: return HBSchema.FU_FRIDGE;
                case 20: return HBSchema.FU_DISHWASHER;
                case 21: return HBSchema.FU_CABINET;
                case 22: return HBSchema.FU_ISLAND;
                case 23: return HBSchema.FU_UPPER_CABINET;
                case 24: return HBSchema.FU_MICROWAVE;
                case 25: return HBSchema.FU_RANGE_HOOD;
                case 26: return HBSchema.FU_STOOL;
                case 27: return HBSchema.FU_SOFA;
                case 28: return HBSchema.FU_SECTIONAL;
                case 29: return HBSchema.FU_ARMCHAIR;
                case 30: return HBSchema.FU_OTTOMAN;
                case 31: return HBSchema.FU_COFFEE_TABLE;
                case 32: return HBSchema.FU_TV;
                case 33: return HBSchema.FU_FIREPLACE;
                case 34: return HBSchema.FU_LAMP;
                case 35: return HBSchema.FU_PLANT;
                case 36: return HBSchema.FU_RUG;
                case 37: return HBSchema.FU_CEILING_FAN;
                case 38: return HBSchema.FU_PIANO;
                case 39: return HBSchema.FU_TABLE;
                case 40: return HBSchema.FU_CHAIR;
                case 41: return HBSchema.FU_BENCH;
                case 42: return HBSchema.FU_CONSOLE;
                case 43: return HBSchema.FU_DESK;
                case 44: return HBSchema.FU_OFFICE_CHAIR;
                case 45: return HBSchema.FU_BOOKSHELF;
                case 46: return HBSchema.FU_WASHER;
                case 47: return HBSchema.FU_DRYER;
                case 48: return HBSchema.FU_WATER_HEATER;
                case 49: return HBSchema.FU_FURNACE;
                case 50: return HBSchema.FU_HEAT_PUMP;
                case 51: return HBSchema.FU_RADIATOR;
                case 52: return HBSchema.FU_COAT_RACK;
                case 53: return HBSchema.FU_WORKBENCH;
                case 54: return HBSchema.FU_CAR;
                case 55: return HBSchema.FU_TREADMILL;
                case 56: return HBSchema.FU_POOL_TABLE;
                default: return -1;
            }
        }

        /// The rooms, for lists and sets: 0 Bedroom, 1 Bathroom, 2 Kitchen, 3 Living, 4 Dining, 5 Study, 6 Utility.
        /// A list places the next piece its room still lacks, one a press. -1 when the kind is something else.
        public static int ListOf(int kind) { return kind >= 0 && kind < LISTS ? kind : -1; }

        /// A set places all the pieces of its room in one press. -1 when the kind is something else.
        public static int SetOf(int kind) { return kind >= LISTS + PIECES && kind < LISTS + PIECES + SETS ? kind - LISTS - PIECES : -1; }

        /// Furniture comes in three rows, one shown at a time: 0 rooms (lists), 1 pieces, 2 sets.
        public static int RowOf(int kind) { return kind < LISTS ? 0 : kind < LISTS + PIECES ? 1 : 2; }
        public static int RowFirst(int row) { return row == 0 ? 0 : row == 1 ? LISTS : LISTS + PIECES; }
        public static int RowLength(int row) { return row == 0 ? LISTS : row == 1 ? PIECES : SETS; }

        /// First piece of a room, as a kind; for room 7 the end of the pieces.
        public static int FirstPiece(int room)
        {
            switch (room)
            {
                case 0: return 7;
                case 1: return 14;
                case 2: return 18;
                case 3: return 27;
                case 4: return 39;
                case 5: return 43;
                case 6: return 46;
                default: return 57;
            }
        }

        /// First kind of a room in a row.
        public static int KindIn(int row, int room) { return row == 1 ? FirstPiece(room) : RowFirst(row) + room; }

        /// The room a Furniture kind belongs to, 0..6.
        public static int RoomOf(int kind)
        {
            if (kind < LISTS) return kind;
            if (kind >= LISTS + PIECES) return kind - LISTS - PIECES;
            int room = 0;
            while (kind >= FirstPiece(room + 1)) room++;
            return room;
        }

        public static string RoomName(int room)
        {
            switch (room)
            {
                case 0: return "Bedroom";
                case 1: return "Bathroom";
                case 2: return "Kitchen";
                case 3: return "Living";
                case 4: return "Dining";
                case 5: return "Study";
                default: return "Utility";
            }
        }

        public static string PieceName(int type)
        {
            switch (type)
            {
                case HBSchema.FU_BED: return "Bed";
                case HBSchema.FU_DESK: return "Desk";
                case HBSchema.FU_STOVE: return "Stove";
                case HBSchema.FU_SOFA: return "Sofa";
                case HBSchema.FU_TABLE: return "Table";
                case HBSchema.FU_CABINET: return "Counter";
                case HBSchema.FU_FRIDGE: return "Fridge";
                case HBSchema.FU_SINK: return "Sink";
                case HBSchema.FU_TOILET: return "Toilet";
                case HBSchema.FU_SHOWER: return "Shower";
                case HBSchema.FU_BATH: return "Bath";
                case HBSchema.FU_WARDROBE: return "Wardrobe";
                case HBSchema.FU_WATER_HEATER: return "Water heater";
                case HBSchema.FU_WASHER: return "Washer";
                case HBSchema.FU_DRYER: return "Dryer";
                case HBSchema.FU_DISHWASHER: return "Dishwasher";
                case HBSchema.FU_NIGHTSTAND: return "Nightstand";
                case HBSchema.FU_BOOKSHELF: return "Bookshelf";
                case HBSchema.FU_ARMCHAIR: return "Armchair";
                case HBSchema.FU_CHAIR: return "Chair";
                case HBSchema.FU_COFFEE_TABLE: return "Coffee table";
                case HBSchema.FU_TV: return "TV";
                case HBSchema.FU_LAMP: return "Lamp";
                case HBSchema.FU_PLANT: return "Plant";
                case HBSchema.FU_RUG: return "Rug";
                case HBSchema.FU_BUNK_BED: return "Bunk bed";
                case HBSchema.FU_CRIB: return "Crib";
                case HBSchema.FU_DRESSER: return "Dresser";
                case HBSchema.FU_OTTOMAN: return "Footstool";
                case HBSchema.FU_SECTIONAL: return "Corner sofa";
                case HBSchema.FU_STOOL: return "Stool";
                case HBSchema.FU_BENCH: return "Bench";
                case HBSchema.FU_ISLAND: return "Island";
                case HBSchema.FU_UPPER_CABINET: return "Wall cabinet";
                case HBSchema.FU_MICROWAVE: return "Microwave";
                case HBSchema.FU_RANGE_HOOD: return "Range hood";
                case HBSchema.FU_FURNACE: return "Furnace";
                case HBSchema.FU_HEAT_PUMP: return "Heat pump";
                case HBSchema.FU_RADIATOR: return "Radiator";
                case HBSchema.FU_FIREPLACE: return "Fireplace";
                case HBSchema.FU_CEILING_FAN: return "Ceiling fan";
                case HBSchema.FU_MIRROR: return "Mirror";
                case HBSchema.FU_PIANO: return "Piano";
                case HBSchema.FU_OFFICE_CHAIR: return "Office chair";
                case HBSchema.FU_CONSOLE: return "Console table";
                case HBSchema.FU_COAT_RACK: return "Coat rack";
                case HBSchema.FU_CAR: return "Car";
                case HBSchema.FU_WORKBENCH: return "Workbench";
                case HBSchema.FU_TREADMILL: return "Treadmill";
                case HBSchema.FU_POOL_TABLE: return "Pool table";
                default: return "Furniture";
            }
        }

        public static string KindName(int tool, int kind)
        {
            if (tool == T_BUILD) return kind == B_ROOM ? "Room or wall" : kind == B_SLANTED ? "Slanted wall" : kind == B_FLOOR ? "Floor only" : "Hole in floor";
            if (tool == T_DOOR) return kind == 0 ? "Door" : "Open doorway";
            if (tool == T_WINDOW) return kind == 0 ? "Window" : "High window";
            if (tool == T_FURNITURE) return ListOf(kind) >= 0 ? RoomName(kind) : SetOf(kind) >= 0 ? RoomName(SetOf(kind)) + " set" : PieceName(PieceOf(kind));
            if (tool == T_HOUSE)
            {
                switch (kind)
                {
                    case H_COPYUP: return "Copy floor up";
                    case H_SERVICES: return "Wiring and pipes";
                    case H_FLOW: return "Chi flow";
                    case H_INSIDE: return "See inside walls";
                    case H_STUDS: return "Studs";
                    case H_SAVE: return "Save";
                    case H_LOAD: return "Load";
                    case H_EXAMPLE: return "Example house";
                    case H_EMPTY: return "Empty plot";
                    case H_WHO: return "Who builds";
                    case H_REMOVE: return "Remove this floor";
                    default: return "Beam angle";
                }
            }
            return ToolName(tool);
        }

        // ---------------------------------------------------------------- looks: the tile Look steps through them

        /// How many looks the thing at record o has; 0 for things that have none.
        public static int Looks(int[] t, int o)
        {
            if (t[o + HBSchema.KIND] == HBSchema.K_FURNITURE) return HBCatalog.Styles(t[o + HBSchema.U_TYPE]);
            return t[o + HBSchema.KIND] == HBSchema.K_OPENING ? HBCatalog.OpeningStyles(t[o + HBSchema.O_TYPE]) : 0;
        }

        static int LookField(int[] t, int o) { return t[o + HBSchema.KIND] == HBSchema.K_FURNITURE ? HBSchema.U_STYLE : HBSchema.O_STYLE; }

        /// The look it has now, 0 and up. Only for things that have some.
        public static int LookOf(int[] t, int o) { return t[o + LookField(t, o)] % Looks(t, o); }

        public static string LookName(int[] t, int o)
        {
            if (t[o + HBSchema.KIND] == HBSchema.K_FURNITURE) return HBCatalog.StyleName(t[o + HBSchema.U_TYPE], LookOf(t, o));
            return HBCatalog.OpeningStyleName(t[o + HBSchema.O_TYPE], LookOf(t, o));
        }

        /// The batch that gives a thing its next look. Clears ops and fills it.
        public static int NextLook(int[] t, int[] ops, int id)
        {
            ops[0] = 0;
            int o = HBStore.Find(t, id);
            if (o < 0) return HBRules.NO_SUCH_ID;
            int n = Looks(t, o);
            if (n < 2) return HBRules.NOTHING;
            int r = HBEdit.AddCopy(ops, t, id), f = LookField(t, o);
            ops[r + f] = (t[o + f] + 1) % n;
            return HBRules.OK;
        }
    }
}
