namespace HouseBuilder
{
    /// What belongs in a room, and where it usually stands. A list names the pieces of a kind of room, the
    /// needed ones first and then the usual extras; a set places the needed ones of a list in one go. Every
    /// piece is an ordinary piece of furniture afterwards.
    public static class HBSets
    {
        public const int BEDROOM = 0, BATHROOM = 1, KITCHEN = 2, LIVING = 3, DINING = 4, STUDY = 5, UTILITY = 6;
        public const int LISTS = 7;

        // info of NextPiece
        public const int I_NUMBER = 0, I_OF = 1, I_CLOSED = 2, I_EXTRA = 8, INFO = 9;

        // One letter a piece: A to Z are the furniture types 0 to 25, a to z those from 26 on. New ones go among the
        // extras: a set places only the needed ones, and those have a place of their own in Spot.
        static string Letters(int list)
        {
            switch (list)
            {
                case BEDROOM: return "ALQQLBbp";  // bed, wardrobe; nightstand twice, wardrobe, desk, dresser, mirror
                case BATHROOM: return "IHKX";     // toilet, sink, bath; plant
                case KITCHEN: return "CHPGFEFF";  // stove, sink, dishwasher, fridge, counter, table; counter, island
                case LIVING: return "DVUSRSRWXYn"; // sofa, tv, coffee table; armchair, bookshelf, both again, lamp, plant, rug, fireplace
                case DINING: return "EFX";        // table; counter, plant
                case STUDY: return "BRrD";        // desk, bookshelf; office chair, sofa
                case UTILITY: return "NOMFk";     // washer, dryer, water heater; counter, furnace
                default: return "";
            }
        }

        public static string ListName(int list)
        {
            switch (list)
            {
                case BEDROOM: return "Bedroom";
                case BATHROOM: return "Bathroom";
                case KITCHEN: return "Kitchen";
                case LIVING: return "Living room";
                case DINING: return "Dining room";
                case STUDY: return "Study";
                case UTILITY: return "Utility room";
                default: return "";
            }
        }

        /// How many pieces a list needs; the rest are extras.
        public static int Needed(int list) { return list == BEDROOM || list == STUDY ? 2 : list == KITCHEN ? 6 : list == DINING ? 1 : 3; }

        public static int ListLength(int list) { return Letters(list).Length; }

        /// The i-th piece of a list as a furniture type, or -1 past its end.
        public static int ListPiece(int list, int i)
        {
            string s = Letters(list);
            if (i < 0 || i >= s.Length) return -1;
            char c = s[i];
            int code = (int)c;
            return code >= 97 ? code - 71 : code - 65;
        }

        /// The first piece of a list that the closed room around (x, y) does not have yet, as a furniture type,
        /// or -1 when nothing is missing. A piece named twice is wanted twice. info says which one it is: its
        /// number among the needed pieces or among the extras, how many of those there are, whether there is a
        /// closed room at all, and whether it is an extra.
        public static int NextPiece(int[] t, int level, int list, double x, double y, int[] info)
        {
            int[] room = new int[8];
            info[I_CLOSED] = HBRoom.RoomAt(t, level, x, y, room) == 2 ? 1 : 0;
            int i = Missing(t, level, list, room, info[I_CLOSED] == 1, 0), needed = Needed(list);
            info[I_EXTRA] = i >= needed ? 1 : 0;
            info[I_NUMBER] = i < 0 ? 0 : i >= needed ? i - needed + 1 : i + 1;
            info[I_OF] = i >= needed ? ListLength(list) - needed : needed;
            if (i < 0) return -1;
            int type = ListPiece(list, i);
            if (type == HBSchema.FU_BATH && info[I_CLOSED] == 1)
            {
                int[] at = new int[5];
                if (!Spot(t, level, room, type, x, y, at)) return HBSchema.FU_SHOWER;
            }
            return type;
        }

        // Place in the list, from start on, of the first piece the room lacks, or -1.
        static int Missing(int[] t, int level, int list, int[] room, bool closed, int start)
        {
            int[] have = new int[64];
            if (closed)
            {
                int end = HBStore.At(t[HBSchema.COUNT]);
                for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
                    if (t[o + HBSchema.KIND] == HBSchema.K_FURNITURE && t[o + HBSchema.LEVEL] == level && Within(room, t[o + HBSchema.X0], t[o + HBSchema.Y0]))
                    {
                        int type = t[o + HBSchema.U_TYPE];
                        if (type == HBSchema.FU_SHOWER) type = HBSchema.FU_BATH; // either will do
                        have[type] = have[type] + 1;
                    }
            }
            int n = ListLength(list);
            for (int i = 0; i < n; i++)
            {
                int type = ListPiece(list, i);
                if (have[type] > 0) have[type] = have[type] - 1;
                else if (i >= start) return i;
            }
            return -1;
        }

        static bool Within(int[] room, int x, int y) { return x > room[0] && x < room[2] && y > room[1] && y < room[3]; }

        /// Places the needed pieces of a list that the closed room around (x, y) lacks, the main one at the wall
        /// nearest to that point. Pieces that find no place are left out. Clears ops and fills it.
        public static int Furnish(int[] t, int[] ops, int level, int list, double x, double y)
        {
            ops[0] = 0;
            int[] room = new int[8];
            if (HBRoom.RoomAt(t, level, x, y, room) != 2) return HBRules.LOOSE;
            int[] w = HBRoom.Copy(t), at = new int[5], rec = new int[HBSchema.STRIDE];
            int i = Missing(w, level, list, room, true, 0), needed = Needed(list);
            if (i < 0 || i >= needed) return HBRules.NOTHING;
            while (i >= 0 && i < needed)
            {
                int type = ListPiece(list, i);
                bool found = Spot(w, level, room, type, x, y, at);
                if (!found && type == HBSchema.FU_BATH) { type = HBSchema.FU_SHOWER; found = Spot(w, level, room, type, x, y, at); }
                if (!found && i == 0) { ops[0] = 0; return HBRules.ROOM_SMALL; }
                if (found)
                {
                    int r = HBEdit.Add(ops, HBEdit.OP_PUT, 0, HBSchema.K_FURNITURE, level);
                    if (r < 0) return HBRules.TOO_MUCH;
                    ops[r + HBSchema.X0] = at[0]; ops[r + HBSchema.Y0] = at[1]; ops[r + HBSchema.U_ROT] = at[2]; ops[r + HBSchema.U_TYPE] = type;
                    ops[r + HBSchema.U_W] = at[3]; ops[r + HBSchema.U_D] = at[4]; ops[r + HBSchema.U_H] = HBSchema.FurnitureSize(type, 2);
                    // the next piece has to see it
                    System.Array.Copy(ops, r, rec, 0, HBSchema.STRIDE);
                    rec[HBSchema.ID] = w[HBSchema.NEXT_ID];
                    if (!HBStore.Put(w, rec, 0)) return HBRules.TABLE_FULL;
                    w[HBSchema.NEXT_ID] = w[HBSchema.NEXT_ID] + 1;
                }
                i = Missing(w, level, list, room, true, i + 1);
            }
            return ops[0] == 0 ? HBRules.ROOM_SMALL : HBRules.OK;
        }

        // ---------------------------------------------------------------- where a piece goes

        // things in the way, five numbers each: a rectangle and what it means
        const int OSTRIDE = 5, MAX_OBSTACLES = 60;
        const int SOLID = 1, VIEW = 2, FRONT = 3, DOORWAY = 4; // in the way of all; of tall pieces only; room to use the piece behind it; in the way, but may be used by both

        static int NoteIn(int[] room, int[] list, int n, double x0, double y0, double x1, double y1, int what)
        {
            if (n >= MAX_OBSTACLES || x1 <= room[0] || x0 >= room[2] || y1 <= room[1] || y0 >= room[3]) return n;
            int p = n * OSTRIDE;
            list[p] = HBGrid.Round(x0); list[p + 1] = HBGrid.Round(y0); list[p + 2] = HBGrid.Round(x1); list[p + 3] = HBGrid.Round(y1);
            list[p + 4] = what;
            return n + 1;
        }

        // The room a piece needs in front of it; for a desk that is behind it, where the chair is.
        static int Reach(int type)
        {
            if (type == HBSchema.FU_RUG || type == HBSchema.FU_PLANT || type == HBSchema.FU_LAMP || type == HBSchema.FU_COFFEE_TABLE || type == HBSchema.FU_NIGHTSTAND) return 0;
            return 600;
        }

        static int Obstacles(int[] t, int level, int[] room, int[] list)
        {
            int n = 0, end = HBStore.At(t[HBSchema.COUNT]);
            for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
            {
                if (t[o + HBSchema.LEVEL] != level) continue;
                int kind = t[o + HBSchema.KIND];
                if (kind == HBSchema.K_OPENING)
                {
                    int w = HBStore.Find(t, t[o + HBSchema.O_WALL]);
                    if (w < 0) continue;
                    double len = HBStore.WallLength(t, w), a = t[o + HBSchema.O_OFFSET], b = a + t[o + HBSchema.O_WIDTH];
                    double ux = (t[w + HBSchema.X1] - t[w + HBSchema.X0]) / len, uy = (t[w + HBSchema.Y1] - t[w + HBSchema.Y0]) / len;
                    bool window = t[o + HBSchema.O_TYPE] == HBSchema.OP_WINDOW;
                    double deep = t[w + HBSchema.W_THICK] * 0.5 + (window ? 100 : System.Math.Max(800, t[o + HBSchema.O_WIDTH]));
                    double ax = t[w + HBSchema.X0] + ux * a, ay = t[w + HBSchema.Y0] + uy * a, bx = t[w + HBSchema.X0] + ux * b, by = t[w + HBSchema.Y0] + uy * b;
                    double sx = System.Math.Abs(uy) * deep, sy = System.Math.Abs(ux) * deep;
                    n = NoteIn(room, list, n, System.Math.Min(ax, bx) - sx, System.Math.Min(ay, by) - sy, System.Math.Max(ax, bx) + sx, System.Math.Max(ay, by) + sy, window ? VIEW : DOORWAY);
                }
                else if (kind == HBSchema.K_FLOOR && t[o + HBSchema.FL_TYPE] == HBSchema.FLOOR_VOID)
                    n = NoteIn(room, list, n, t[o + HBSchema.X0], t[o + HBSchema.Y0], t[o + HBSchema.X1], t[o + HBSchema.Y1], SOLID);
                else if (kind == HBSchema.K_STAIR)
                {
                    double c = HBStore.Cos(t[o + HBSchema.S_DIR]), s = HBStore.Sin(t[o + HBSchema.S_DIR]), half = t[o + HBSchema.S_WIDTH] * 0.5, run = t[o + HBSchema.S_RUN];
                    double ax = t[o + HBSchema.X0] - 800 * c, ay = t[o + HBSchema.Y0] - 800 * s, bx = t[o + HBSchema.X0] + run * c, by = t[o + HBSchema.Y0] + run * s;
                    double sx = System.Math.Abs(s) * half, sy = System.Math.Abs(c) * half;
                    n = NoteIn(room, list, n, System.Math.Min(ax, bx) - sx, System.Math.Min(ay, by) - sy, System.Math.Max(ax, bx) + sx, System.Math.Max(ay, by) + sy, SOLID);
                }
                else if (kind == HBSchema.K_FURNITURE && t[o + HBSchema.U_TYPE] != HBSchema.FU_RUG)
                {
                    int type = t[o + HBSchema.U_TYPE];
                    double c = HBStore.Cos(t[o + HBSchema.U_ROT]), s = HBStore.Sin(t[o + HBSchema.U_ROT]), d = t[o + HBSchema.U_D] * 0.5, w = t[o + HBSchema.U_W] * 0.5;
                    double hx = System.Math.Abs(c) * d + System.Math.Abs(s) * w, hy = System.Math.Abs(s) * d + System.Math.Abs(c) * w, x = t[o + HBSchema.X0], y = t[o + HBSchema.Y0];
                    n = NoteIn(room, list, n, x - hx, y - hy, x + hx, y + hy, SOLID);
                    double k = type == HBSchema.FU_DESK ? -Reach(type) : Reach(type);
                    if (type == HBSchema.FU_TABLE) n = NoteIn(room, list, n, x - hx - 500, y - hy - 500, x + hx + 500, y + hy + 500, FRONT); // chairs all round
                    else if (k != 0) n = NoteIn(room, list, n, x - hx + c * k, y - hy + s * k, x + hx + c * k, y + hy + s * k, FRONT);
                }
            }
            return n;
        }

        // solid: only look for things standing there
        static bool Hits(int[] list, int n, double x0, double y0, double x1, double y1, bool tall, bool front, bool solid)
        {
            for (int i = 0; i < n; i++)
            {
                int p = i * OSTRIDE, what = list[p + 4];
                if ((what == VIEW && !tall) || (what == FRONT && !front) || (what == DOORWAY && solid)) continue;
                if (x0 < list[p + 2] - 3 && x1 > list[p] + 3 && y0 < list[p + 3] - 3 && y1 > list[p + 1] + 3) return true;
            }
            return false;
        }

        // The piece of a type in the room nearest to a point, as a record offset, or -1.
        static int Find(int[] t, int level, int[] room, int type, double x, double y)
        {
            int best = -1, end = HBStore.At(t[HBSchema.COUNT]);
            double near = 1e12;
            for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
            {
                if (t[o + HBSchema.KIND] != HBSchema.K_FURNITURE || t[o + HBSchema.LEVEL] != level || t[o + HBSchema.U_TYPE] != type || !Within(room, t[o + HBSchema.X0], t[o + HBSchema.Y0])) continue;
                double dx = t[o + HBSchema.X0] - x, dy = t[o + HBSchema.Y0] - y, d = dx * dx + dy * dy;
                if (d < near) { near = d; best = o; }
            }
            return best;
        }

        // The type another one belongs next to, or -1.
        static int PartnerOf(int type)
        {
            if (type == HBSchema.FU_NIGHTSTAND || type == HBSchema.FU_WARDROBE) return HBSchema.FU_BED;
            if (type == HBSchema.FU_TV || type == HBSchema.FU_COFFEE_TABLE || type == HBSchema.FU_ARMCHAIR || type == HBSchema.FU_RUG || type == HBSchema.FU_LAMP) return HBSchema.FU_SOFA;
            if (type == HBSchema.FU_SINK || type == HBSchema.FU_CABINET || type == HBSchema.FU_FRIDGE) return HBSchema.FU_STOVE;
            if (type == HBSchema.FU_DISHWASHER || type == HBSchema.FU_BATH || type == HBSchema.FU_SHOWER) return HBSchema.FU_SINK;
            if (type == HBSchema.FU_DRYER) return HBSchema.FU_WASHER;
            if (type == HBSchema.FU_WATER_HEATER) return HBSchema.FU_DRYER;
            return -1;
        }

        /// A free place for one piece in a room (the rectangle of HBRoom.RoomAt). at: x, y, direction, width, depth.
        public static bool Spot(int[] t, int level, int[] room, int type, double x, double y, int[] at)
        {
            int[] list = new int[OSTRIDE * MAX_OBSTACLES];
            int n = Obstacles(t, level, room, list), mate = PartnerOf(type), partner = mate < 0 ? -1 : Find(t, level, room, mate, x, y);
            at[3] = HBSchema.FurnitureSize(type, 0); at[4] = HBSchema.FurnitureSize(type, 1);
            int wide = room[2] - room[0], deep = room[3] - room[1];
            if (type == HBSchema.FU_SINK && partner < 0) { at[3] = 600; at[4] = 480; } // no stove here: a bathroom
            if (type == HBSchema.FU_CABINET && partner >= 0) at[3] = Find(t, level, room, HBSchema.FU_CABINET, x, y) < 0 ? 600 : 900; // the first fills the gap beside the stove
            if (type == HBSchema.FU_TABLE && System.Math.Min(wide, deep) < 3600) { at[3] = 1200; at[4] = 800; }
            if (type == HBSchema.FU_COFFEE_TABLE && partner >= 0) return BeforeSofa(t, partner, list, n, room, at, 400);
            if (type == HBSchema.FU_RUG && partner >= 0) return BeforeSofa(t, partner, list, 0, room, at, 100);
            if (type == HBSchema.FU_TABLE || type == HBSchema.FU_RUG || type == HBSchema.FU_COFFEE_TABLE) return InTheMiddle(list, n, room, at);
            if (AtWall(t, level, list, n, room, type, partner, x, y, at)) return true;
            if (type != HBSchema.FU_WARDROBE && type != HBSchema.FU_CABINET) return false;
            at[3] = type == HBSchema.FU_WARDROBE ? 1000 : 600;
            return AtWall(t, level, list, n, room, type, partner, x, y, at);
        }

        // ---------------------------------------------------------------- what feng shui would say

        // The shape rules of HBAdvice for one bed, desk, stove or sofa that is not there yet, worked out for a
        // rectangular room only, because the real ones need a finished flow. Keep the two in step.
        const int DSTRIDE = 5, MAX_DOORS = 8, BATH_DOOR = 4; // a door: middle x, y, half its width, side of the room, bathroom behind it or not

        static bool Judged(int type) { return type == HBSchema.FU_BED || type == HBSchema.FU_DESK || type == HBSchema.FU_STOVE || type == HBSchema.FU_SOFA; }

        static bool Wet(int type) { return type == HBSchema.FU_TOILET || type == HBSchema.FU_BATH || type == HBSchema.FU_SHOWER; }

        static bool HasBath(int[] t, int level, int[] room)
        {
            int end = HBStore.At(t[HBSchema.COUNT]);
            for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
                if (t[o + HBSchema.KIND] == HBSchema.K_FURNITURE && t[o + HBSchema.LEVEL] == level && Wet(t[o + HBSchema.U_TYPE]) && Within(room, t[o + HBSchema.X0], t[o + HBSchema.Y0])) return true;
            return false;
        }

        static int Doors(int[] t, int level, int[] room, int[] doors)
        {
            int n = 0, end = HBStore.At(t[HBSchema.COUNT]);
            int[] beyond = new int[8];
            bool own = HasBath(t, level, room);
            for (int o = HBSchema.HEADER; o < end && n < MAX_DOORS; o += HBSchema.STRIDE)
            {
                if (t[o + HBSchema.KIND] != HBSchema.K_OPENING || t[o + HBSchema.LEVEL] != level || t[o + HBSchema.O_TYPE] == HBSchema.OP_WINDOW) continue;
                int w = HBStore.Find(t, t[o + HBSchema.O_WALL]);
                if (w < 0) continue;
                double len = HBStore.WallLength(t, w), k = (t[o + HBSchema.O_OFFSET] + t[o + HBSchema.O_WIDTH] * 0.5) / len, reach = t[w + HBSchema.W_THICK] + 30;
                double x = t[w + HBSchema.X0] + (t[w + HBSchema.X1] - t[w + HBSchema.X0]) * k, y = t[w + HBSchema.Y0] + (t[w + HBSchema.Y1] - t[w + HBSchema.Y0]) * k;
                bool along = System.Math.Abs(t[w + HBSchema.X0] - t[w + HBSchema.X1]) < System.Math.Abs(t[w + HBSchema.Y0] - t[w + HBSchema.Y1]); // the wall runs along y
                int side = -1;
                if (along && y > room[1] && y < room[3]) side = System.Math.Abs(x - room[0]) < reach ? 0 : System.Math.Abs(x - room[2]) < reach ? 2 : -1;
                if (!along && x > room[0] && x < room[2]) side = System.Math.Abs(y - room[1]) < reach ? 1 : System.Math.Abs(y - room[3]) < reach ? 3 : -1;
                if (side < 0) continue;
                double out0 = side < 2 ? -400 : 400;
                bool bath = !own && HBRoom.RoomAt(t, level, side % 2 == 0 ? x + out0 : x, side % 2 == 0 ? y : y + out0, beyond) == 2 && HasBath(t, level, beyond);
                int p = n * DSTRIDE;
                doors[p] = HBGrid.Round(x); doors[p + 1] = HBGrid.Round(y); doors[p + 2] = t[o + HBSchema.O_WIDTH] / 2;
                doors[p + 3] = side + (t[o + HBSchema.O_TYPE] == HBSchema.OP_PASSAGE && t[o + HBSchema.O_WIDTH] > 1200 ? 8 : 0); // 8: too wide to be a door
                doors[p + BATH_DOOR] = bath ? 1 : 0;
                n++;
            }
            return n;
        }

        // How bad a place is: a million for each grade of the findings worth fixing, a little for the minor ones.
        static double Findings(int[] t, int level, int[] room, int[] list, int n, int[] doors, int count, int type, double x, double y, double c, double s, double hx, double hy, double hd, double hw)
        {
            bool bed = type == HBSchema.FU_BED, desk = type == HBSchema.FU_DESK, stove = type == HBSchema.FU_STOVE;
            double at = bed ? -hd + 300 : desk ? -hd - 350 : stove ? hd + 350 : 0, look = stove ? -1 : 1, px = x + c * at, py = y + s * at, bad = 0;
            bool any = false, sees = false, back = false, line = false;
            for (int i = 0; i < count; i++)
            {
                int p = i * DSTRIDE;
                double vx = doors[p] - px, vy = doors[p + 1] - py, dist = System.Math.Sqrt(vx * vx + vy * vy) + 1, ahead = (vx * c + vy * s) * look / dist;
                bool bath = doors[p + BATH_DOOR] == 1;
                if (!bath)
                {
                    any = true;
                    if (ahead > -0.25) sees = true;
                    if (ahead < -0.7) back = true;
                }
                if (type == HBSchema.FU_SOFA || doors[p + 3] >= 8 || line) continue;
                double off = doors[p + 3] % 2 == 0 ? System.Math.Abs(y - doors[p + 1]) - hy : System.Math.Abs(x - doors[p]) - hx;
                if (off > doors[p + 2]) continue;
                line = true;
                double wx = doors[p] - x, wy = doors[p + 1] - y, feet = (wx * c + wy * s) / (System.Math.Sqrt(wx * wx + wy * wy) + 1);
                bad += desk ? 1500 : bed && !bath && feet > 0.8 ? 3e6 : 2e6;
            }
            // a window behind the back
            double bx = x - c * (hd + (desk ? 1000 : 60)), by = y - s * (hd + (desk ? 1000 : 60)), tx = System.Math.Abs(s) * hw * 0.7 + 20, ty = System.Math.Abs(c) * hw * 0.7 + 20;
            for (int i = 0; i < n; i++)
            {
                int p = i * OSTRIDE;
                if (list[p + 4] == VIEW && bx - tx < list[p + 2] && bx + tx > list[p] && by - ty < list[p + 3] && by + ty > list[p + 1]) { bad += bed ? 2e6 : 1500; break; }
            }
            if (bed && any && !sees) bad += 2e6;
            if (desk && any && (back || !sees)) bad += 2e6;
            if (!bed && !desk && back) bad += 1500;
            if (!bed) return bad;
            // a toilet or bath on the other side of the wall at the head
            int end = HBStore.At(t[HBSchema.COUNT]);
            for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
            {
                if (t[o + HBSchema.KIND] != HBSchema.K_FURNITURE || t[o + HBSchema.LEVEL] != level || !Wet(t[o + HBSchema.U_TYPE]) || Within(room, t[o + HBSchema.X0], t[o + HBSchema.Y0])) continue;
                double dx = t[o + HBSchema.X0] - (x - c * hd), dy = t[o + HBSchema.Y0] - (y - s * hd), past = -(dx * c + dy * s), lat = System.Math.Abs(dy * c - dx * s);
                if (past < 0 || past > 1300 || lat > hw + 500) continue;
                bad += t[o + HBSchema.U_TYPE] == HBSchema.FU_TOILET ? 2e6 : 1500;
            }
            return bad;
        }

        static bool BeforeSofa(int[] t, int sofa, int[] list, int n, int[] room, int[] at, int gap)
        {
            int rot = t[sofa + HBSchema.U_ROT];
            double c = HBStore.Cos(rot), s = HBStore.Sin(rot), k = t[sofa + HBSchema.U_D] * 0.5 + gap + at[4] * 0.5;
            at[0] = HBGrid.Round(t[sofa + HBSchema.X0] + c * k); at[1] = HBGrid.Round(t[sofa + HBSchema.Y0] + s * k); at[2] = rot;
            double hx = (System.Math.Abs(c) * at[4] + System.Math.Abs(s) * at[3]) * 0.5, hy = (System.Math.Abs(s) * at[4] + System.Math.Abs(c) * at[3]) * 0.5;
            if (at[0] - hx < room[0] || at[0] + hx > room[2] || at[1] - hy < room[1] || at[1] + hy > room[3]) return false;
            return !Hits(list, n, at[0] - hx, at[1] - hy, at[0] + hx, at[1] + hy, false, false, false);
        }

        // Where there is space on every side, as near to the middle of the room as possible, long side along the room.
        static bool InTheMiddle(int[] list, int n, int[] room, int[] at)
        {
            const int CHAIRS = 550, STEP = 250;
            double best = 1e12, mx = (room[0] + room[2]) * 0.5, my = (room[1] + room[3]) * 0.5;
            bool wide = room[2] - room[0] >= room[3] - room[1];
            for (int turn = 0; turn < 2 && best > 1e11; turn++)
            {
                bool flat = turn == 0 ? wide : !wide; // its width along x
                double hx = (flat ? at[3] : at[4]) * 0.5 + (flat ? 150 : CHAIRS), hy = (flat ? at[4] : at[3]) * 0.5 + (flat ? CHAIRS : 150);
                for (double px = room[0] + hx; px <= room[2] - hx + 1; px += STEP)
                    for (double py = room[1] + hy; py <= room[3] - hy + 1; py += STEP)
                    {
                        double d = (px - mx) * (px - mx) + (py - my) * (py - my);
                        if (d >= best || Hits(list, n, px - hx, py - hy, px + hx, py + hy, false, true, false)) continue;
                        best = d; at[0] = HBGrid.Round(px); at[1] = HBGrid.Round(py); at[2] = flat ? 90 : 0;
                    }
            }
            return best < 1e11;
        }

        // Back to one of the walls. Tried are the corners, the middle, flush against whatever stands there
        // already, and a coarse row between.
        static bool AtWall(int[] t, int level, int[] list, int n, int[] room, int type, int partner, double x, double y, int[] at)
        {
            int w = at[3], d = at[4], gap = type == HBSchema.FU_DESK ? 900 : 0;
            double use = type == HBSchema.FU_DESK ? -Reach(type) : Reach(type);
            bool tall = HBSchema.FurnitureSize(type, 2) > 1200, corner = type == HBSchema.FU_PLANT || type == HBSchema.FU_LAMP || type == HBSchema.FU_TOILET || type == HBSchema.FU_WASHER || type == HBSchema.FU_BATH || type == HBSchema.FU_SHOWER;
            double best = 1e12;
            int[] doors = new int[DSTRIDE * MAX_DOORS];
            int doorCount = Judged(type) ? Doors(t, level, room, doors) : 0;
            // water and cold keep 600 from the fire, and leave a worktop between
            int apart = partner >= 0 && t[partner + HBSchema.U_TYPE] == HBSchema.FU_STOVE && (type == HBSchema.FU_SINK || type == HBSchema.FU_FRIDGE) ? 600 : 0;
            for (int side = 0; side < 4; side++)
            {
                if (room[4 + side] == 0) continue; // no wall there
                bool upright = side % 2 == 0;      // the wall runs along y
                int from = upright ? room[1] : room[0], to = upright ? room[3] : room[2], rot = side * 90;
                if (to - from < w) continue;
                double c = HBStore.Cos(rot), s = HBStore.Sin(rot), off = gap + d * 0.5 + 5;
                double line = side < 2 ? room[side] + off : room[side] - off, away = side == 0 ? x - room[0] : side == 1 ? y - room[1] : side == 2 ? room[2] - x : room[3] - y;
                int coarse = (to - from - w) / 300;
                for (int k = -3 - n * 2; k <= coarse; k++)
                {
                    double p;
                    if (k >= 0) p = from + w * 0.5 + k * 300;
                    else if (k == -1) p = from + w * 0.5 + 5;
                    else if (k == -2) p = to - w * 0.5 - 5;
                    else if (k == -3) p = (from + to) * 0.5;
                    else
                    {
                        int j = -k - 4, q = j / 2 * OSTRIDE;
                        p = j % 2 == 0 ? list[q + (upright ? 1 : 0)] - w * 0.5 - apart : list[q + (upright ? 3 : 2)] + w * 0.5 + apart;
                    }
                    if (p - w * 0.5 < from || p + w * 0.5 > to) continue;
                    double px = upright ? line : p, py = upright ? p : line;
                    // how good it is: small is better
                    double score = partner < 0 ? away * 3 : 0;
                    if (corner) score += System.Math.Min(p - w * 0.5 - from, to - p - w * 0.5);
                    else if (partner < 0) score += System.Math.Abs(p - (from + to) * 0.5);
                    if (partner >= 0)
                    {
                        double dx = px - t[partner + HBSchema.X0], dy = py - t[partner + HBSchema.Y0];
                        double fc = HBStore.Cos(t[partner + HBSchema.U_ROT]), fs = HBStore.Sin(t[partner + HBSchema.U_ROT]);
                        if (type == HBSchema.FU_NIGHTSTAND && rot != t[partner + HBSchema.U_ROT]) continue; // beside the head of the bed or not at all
                        if (type == HBSchema.FU_TV) score += System.Math.Abs(dy * fc - dx * fs) + (dx * fc + dy * fs > 1500 ? 0 : 9000); // straight across from the sofa
                        else score += System.Math.Sqrt(dx * dx + dy * dy) + (rot == t[partner + HBSchema.U_ROT] ? 0 : 400);
                        if (apart > 0)
                        {
                            double ahead = System.Math.Abs(dx * fc + dy * fs), lat = System.Math.Abs(dy * fc - dx * fs) - (w + t[partner + HBSchema.U_W]) * 0.5;
                            if (rot == t[partner + HBSchema.U_ROT] ? ahead < 700 && lat < apart - 5 : lat < -100 && ahead < 1900) score += type == HBSchema.FU_SINK ? 2e6 : 1500;
                        }
                    }
                    if (score >= best) continue;
                    double hx = upright ? d * 0.5 : w * 0.5, hy = upright ? w * 0.5 : d * 0.5;
                    if (px - hx < room[0] || px + hx > room[2] || py - hy < room[1] || py + hy > room[3]) continue;
                    if (Hits(list, n, px - hx, py - hy, px + hx, py + hy, tall, type != HBSchema.FU_NIGHTSTAND, false)) continue;
                    if (use != 0)
                    {
                        // somebody has to stand in front of it, or sit behind it; a doorway may share that space
                        double reach = System.Math.Abs(use), side0 = use > 0 ? 1 : -1;
                        double ax = px + c * side0 * d * 0.5, ay = py + s * side0 * d * 0.5, bx = ax + c * side0 * reach, by = ay + s * side0 * reach;
                        double qx0 = upright ? System.Math.Min(ax, bx) : px - hx, qx1 = upright ? System.Math.Max(ax, bx) : px + hx;
                        double qy0 = upright ? py - hy : System.Math.Min(ay, by), qy1 = upright ? py + hy : System.Math.Max(ay, by);
                        if (qx0 < room[0] - 5 || qx1 > room[2] + 5 || qy0 < room[1] - 5 || qy1 > room[3] + 5) continue;
                        if (Hits(list, n, qx0, qy0, qx1, qy1, false, false, true)) continue;
                    }
                    if (Judged(type))
                    {
                        score += Findings(t, level, room, list, n, doors, doorCount, type, px, py, c, s, hx, hy, d * 0.5, w * 0.5);
                        if (score >= best) continue;
                    }
                    best = score;
                    at[0] = HBGrid.Round(px); at[1] = HBGrid.Round(py); at[2] = rot;
                }
            }
            return best < 1e11;
        }
    }
}
