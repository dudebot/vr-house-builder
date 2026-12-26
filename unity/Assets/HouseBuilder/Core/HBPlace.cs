namespace HouseBuilder
{
    /// Openings, furniture, stairs and devices by gesture: where they go when a hand only points roughly.
    /// Same rules as HBRoom: a planner never changes t, fills ops with one batch and answers with a rule code.
    public static class HBPlace
    {
        const int MARGIN = 115;          // framing between an opening and the end of its wall
        const int WALL_GAP = 15;         // between furniture and the wall behind it
        const int DOOR_ZONE = 700;       // stays free on both sides of a door
        const int DESK_CHAIR = 900;      // behind a desk
        const int FLUSH = 200;           // a side this near to the next piece goes tight against it, so a row leaves no gaps
        const double NO = 1e9;

        // ================================================================ openings

        static bool IsDoor(int type) { return type == HBSchema.OP_DOOR || type == HBSchema.OP_ENTRY || type == HBSchema.OP_BACKDOOR; }

        /// Smallest (max 0) and largest (max 1) width of an opening.
        public static int OpeningLimit(int type, int max)
        {
            return HBCatalog.OpeningLimit(type, 0, max);
        }

        /// The kind of door that belongs in wall w: a front door when the house has none, else a back door, and
        /// a room door in an inner wall. not: an opening that does not count.
        static int DoorFor(int[] t, int w, int not)
        {
            if (t[w + HBSchema.W_ROLE] == HBSchema.ROLE_INTERIOR) return HBSchema.OP_DOOR;
            int end = HBStore.At(t[HBSchema.COUNT]);
            for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
                if (t[o + HBSchema.KIND] == HBSchema.K_OPENING && t[o + HBSchema.O_TYPE] == HBSchema.OP_ENTRY && t[o] != not) return HBSchema.OP_BACKDOOR;
            return HBSchema.OP_ENTRY;
        }

        /// A way out on an upper floor leads into the air.
        static bool IntoAir(int[] t, int w, int type)
        {
            return type != HBSchema.OP_WINDOW && t[w + HBSchema.W_ROLE] == HBSchema.ROLE_EXTERIOR && HBGeom.LevelBelow(t, t[w + HBSchema.LEVEL]) >= 0;
        }

        /// Stretches of a wall that an opening must keep clear of, from start to end: other openings with their
        /// studs, and walls that join. Returns how many.
        static int Taken(int[] t, int w, int self, double[] from, double[] to)
        {
            int n = 0, end = HBStore.At(t[HBSchema.COUNT]);
            double len = HBStore.WallLength(t, w), x0 = t[w + HBSchema.X0], y0 = t[w + HBSchema.Y0];
            double ux = (t[w + HBSchema.X1] - x0) / len, uy = (t[w + HBSchema.Y1] - y0) / len;
            for (int o = HBSchema.HEADER; o < end && n < from.Length; o += HBSchema.STRIDE)
            {
                if (t[o + HBSchema.LEVEL] != t[w + HBSchema.LEVEL] || o == w) continue;
                if (t[o + HBSchema.KIND] == HBSchema.K_OPENING)
                {
                    if (t[o + HBSchema.O_WALL] != t[w] || t[o] == self) continue;
                    from[n] = t[o + HBSchema.O_OFFSET] - 2 * HBFrame.PLY; to[n] = t[o + HBSchema.O_OFFSET] + t[o + HBSchema.O_WIDTH] + 2 * HBFrame.PLY;
                    n++;
                }
                else if (t[o + HBSchema.KIND] == HBSchema.K_WALL)
                {
                    double ax = t[o + HBSchema.X0] - x0, ay = t[o + HBSchema.Y0] - y0, bx = t[o + HBSchema.X1] - x0, by = t[o + HBSchema.Y1] - y0;
                    double fa = ux * ay - uy * ax, fb = ux * by - uy * bx, near = t[w + HBSchema.W_THICK] * 0.5 + 5, s = -1;
                    if (System.Math.Abs(fa - fb) < 1) continue;
                    if (System.Math.Abs(fa) <= near) s = ax * ux + ay * uy;
                    else if (System.Math.Abs(fb) <= near) s = bx * ux + by * uy;
                    else if ((fa > 0) != (fb > 0)) { double k = fa / (fa - fb); s = (ax + (bx - ax) * k) * ux + (ay + (by - ay) * k) * uy; }
                    if (s < 60 || s > len - 60) continue;
                    from[n] = s - t[o + HBSchema.W_THICK] * 0.5 - 40; to[n] = s + t[o + HBSchema.W_THICK] * 0.5 + 40;
                    n++;
                }
            }
            return n;
        }

        /// Offset for an opening of this width, centred as near to a point along the wall as possible and at most
        /// reach away. -1 when there is no such place.
        public static int Fit(int[] t, int w, int self, double centre, int width, int reach)
        {
            double[] from = new double[96], to = new double[96];
            int n = Taken(t, w, self, from, to), lo = MARGIN, hi = (int)System.Math.Floor(HBStore.WallLength(t, w)) - MARGIN - width;
            if (hi < lo) return -1;
            double want = centre - width * 0.5, best = reach + 0.5;
            int at = -1;
            for (int i = -3; i < n * 2; i++)
            {
                // the wished place on a 50 mm step, the ends, and both sides of everything in the way
                int c = i == -3 ? HBGrid.Round(want / 50) * 50 : i == -2 ? lo : i == -1 ? hi : i % 2 == 0 ? (int)System.Math.Floor(from[i / 2]) - width : (int)System.Math.Ceiling(to[i / 2]);
                double d = System.Math.Abs(c - want);
                if (c < lo || c > hi || d >= best) continue;
                bool free = true;
                for (int j = 0; j < n && free; j++) free = c >= to[j] || c + width <= from[j];
                if (!free) continue;
                best = d; at = c;
                if (i == -3) return at;
            }
            return at;
        }

        /// The clear stretch of a wall around a point along it, in lim[0] and lim[1]. False when the point is taken.
        static bool Clear(int[] t, int w, int self, double at, double[] lim)
        {
            double[] from = new double[96], to = new double[96];
            int n = Taken(t, w, self, from, to);
            lim[0] = MARGIN; lim[1] = System.Math.Floor(HBStore.WallLength(t, w)) - MARGIN;
            for (int i = 0; i < n; i++)
            {
                if (to[i] <= at) lim[0] = System.Math.Max(lim[0], System.Math.Ceiling(to[i]));
                else if (from[i] >= at) lim[1] = System.Math.Min(lim[1], System.Math.Floor(from[i]));
                else return false;
            }
            return lim[1] > lim[0];
        }

        /// Free depth in front of a wall at a distance s along it, on the left (side 1) or right (-1).
        static double Depth(int[] t, int w, double s, int side)
        {
            double len = HBStore.WallLength(t, w), ux = (t[w + HBSchema.X1] - t[w + HBSchema.X0]) / len, uy = (t[w + HBSchema.Y1] - t[w + HBSchema.Y0]) / len;
            double x = t[w + HBSchema.X0] + ux * s, y = t[w + HBSchema.Y0] + uy * s, nx = -uy * side, ny = ux * side, best = 100000;
            int end = HBStore.At(t[HBSchema.COUNT]);
            for (int q = HBSchema.HEADER; q < end; q += HBSchema.STRIDE)
            {
                if (q == w || t[q + HBSchema.KIND] != HBSchema.K_WALL || t[q + HBSchema.LEVEL] != t[w + HBSchema.LEVEL]) continue;
                double ax = t[q + HBSchema.X0] - x, ay = t[q + HBSchema.Y0] - y, bx = t[q + HBSchema.X1] - x, by = t[q + HBSchema.Y1] - y;
                double a = nx * ay - ny * ax, b = nx * by - ny * bx;
                if ((a > 0) == (b > 0)) continue;
                double k = a / (a - b), d = (ax + (bx - ax) * k) * nx + (ay + (by - ay) * k) * ny;
                if (d > 100 && d < best) best = d;
            }
            return best;
        }

        /// How a door swings when nobody says: into the house; between two rooms into the one with fewer doors (a hall
        /// has the most), then away from stairs, then into the deeper one. Hinged at the end nearer a corner.
        public static int Swing(int[] t, int w, int self, int offset, int width)
        {
            double mid = offset + width * 0.5, left = Depth(t, w, mid, 1), right = Depth(t, w, mid, -1);
            bool turn = right > left;
            if (left > 99999 || right > 99999) turn = right < 99999; // no wall on one side: that is outside
            else
            {
                int a = Ways(t, w, self, mid, 1) - Ways(t, w, self, mid, -1);
                if (a == 0) a = (ByStairs(t, w, mid, 1) ? 1 : 0) - (ByStairs(t, w, mid, -1) ? 1 : 0);
                if (a != 0) turn = a > 0;
            }
            return (mid * 2 > HBStore.WallLength(t, w) ? 1 : 0) + (turn ? 2 : 0);
        }

        /// The point dist in front of a wall's face, on the left (side 1) or right (-1).
        static void Before(int[] t, int w, double s, int side, double dist, double[] p)
        {
            double len = HBStore.WallLength(t, w), ux = (t[w + HBSchema.X1] - t[w + HBSchema.X0]) / len, uy = (t[w + HBSchema.Y1] - t[w + HBSchema.Y0]) / len;
            double off = (t[w + HBSchema.W_THICK] * 0.5 + dist) * side;
            p[0] = t[w + HBSchema.X0] + ux * s - uy * off; p[1] = t[w + HBSchema.Y0] + uy * s + ux * off;
        }

        /// Doors and doorways of the room on one side of a wall, without opening self.
        static int Ways(int[] t, int w, int self, double s, int side)
        {
            double[] p = new double[2], b = new double[6];
            int[] rect = new int[8];
            Before(t, w, s, side, 300, p);
            if (HBRoom.RoomAt(t, t[w + HBSchema.LEVEL], p[0], p[1], rect) == 0) return 0;
            int n = 0, end = HBStore.At(t[HBSchema.COUNT]);
            for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
            {
                if (t[o + HBSchema.KIND] != HBSchema.K_OPENING || t[o + HBSchema.LEVEL] != t[w + HBSchema.LEVEL] || t[o] == self || t[o + HBSchema.O_TYPE] == HBSchema.OP_WINDOW) continue;
                Footprint(t, o, 0, 0, b);
                if (b[0] > rect[0] - 250 && b[0] < rect[2] + 250 && b[1] > rect[1] - 250 && b[1] < rect[3] + 250) n++;
            }
            return n;
        }

        /// Stairs, or the hole of stairs, within 900 mm of a door on one side.
        static bool ByStairs(int[] t, int w, double s, int side)
        {
            double[] p = new double[2], b = new double[6];
            Before(t, w, s, side, 450, p);
            int end = HBStore.At(t[HBSchema.COUNT]);
            for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
            {
                int kind = t[o + HBSchema.KIND];
                if (t[o + HBSchema.LEVEL] != t[w + HBSchema.LEVEL] || (kind != HBSchema.K_STAIR && kind != HBSchema.K_FLOOR) || !Footprint(t, o, 0, 0, b)) continue;
                double u = System.Math.Abs((p[0] - b[0]) * b[2] + (p[1] - b[1]) * b[3]) - b[4], v = System.Math.Abs((p[1] - b[1]) * b[2] - (p[0] - b[0]) * b[3]) - b[5];
                if (u < 900 && v < 900) return true;
            }
            return false;
        }

        static int PutOpening(int[] t, int[] ops, int id, int w, int at, int width, int height, int sill, int type, int hinge)
        {
            ops[0] = 0;
            int high = t[w + HBSchema.W_HEIGHT];
            if (sill > high - 400) sill = high - 400;
            if (sill + height > high) height = high - sill;
            int r = id > 0 ? HBEdit.AddCopy(ops, t, id) : HBEdit.Add(ops, HBEdit.OP_PUT, 0, HBSchema.K_OPENING, t[w + HBSchema.LEVEL]);
            if (r < 0) return HBRules.NO_SUCH_ID;
            ops[r + HBSchema.O_WALL] = t[w]; ops[r + HBSchema.O_OFFSET] = at; ops[r + HBSchema.O_WIDTH] = width; ops[r + HBSchema.O_HEIGHT] = height;
            ops[r + HBSchema.O_SILL] = sill;
            if (ops[r + HBSchema.O_TYPE] != type) ops[r + HBSchema.O_STYLE] = 0; // a look belongs to its kind of opening
            ops[r + HBSchema.O_TYPE] = type; ops[r + HBSchema.O_HINGE] = IsDoor(type) ? hinge : 0;
            return Settle(t, ops);
        }

        /// Last look at a batch of single records: checks it on a copy, and empties it when it does nothing.
        static int Settle(int[] t, int[] ops)
        {
            if (ops[0] == 1 && ops[2] > 0)
            {
                int o = HBStore.Find(t, ops[2]);
                if (o >= 0 && HBStore.Same(t, o, ops, 2)) { ops[0] = 0; return HBRules.NOTHING; }
            }
            int[] w = new int[t.Length], tmp = HBEdit.NewBatch(ops[0]), undo = HBEdit.NewBatch(ops[0]);
            int code = HBEdit.Try(t, ops, w, tmp, undo);
            for (int i = 0; i < ops[0] && code == HBRules.OK; i++) if (ops[HBEdit.OpAt(i)] == HBEdit.OP_PUT) code = HBRoom.OverHole(t, w, tmp[HBEdit.OpAt(i) + 1]);
            if (code != HBRules.OK) ops[0] = 0;
            return code;
        }

        /// A new opening of the usual size at the free place nearest to a point. type -1: the door that fits.
        public static int Opening(int[] t, int[] ops, int level, double x, double y, int type)
        {
            return OpeningSized(t, ops, level, x, y, type, 0, 0, -1);
        }

        /// The same with a given size, for one more like the last. 0 and, for the sill, -1 mean as usual.
        public static int OpeningSized(int[] t, int[] ops, int level, double x, double y, int type, int width, int height, int sill)
        {
            return OpeningAs(t, ops, level, x, y, type, 0, width, height, sill);
        }

        /// The same in a look of HBCatalog.
        public static int OpeningAs(int[] t, int[] ops, int level, double x, double y, int type, int style, int width, int height, int sill)
        {
            ops[0] = 0;
            double[] s = new double[1];
            int w = HBTools.NearestWall(t, level, x, y, 700, s);
            if (w < 0) return HBRules.FAR_FROM_WALL;
            if (type < 0) type = DoorFor(t, w, 0);
            if (IntoAir(t, w, type)) return HBRules.OUTSIDE_DOOR_UP;
            style = HBCatalog.Clamped(style, HBCatalog.OpeningStyles(type));
            if (width == 0) width = HBCatalog.OpeningSizeOf(type, style, 0);
            if (height == 0) height = HBCatalog.OpeningSizeOf(type, style, 1);
            if (sill < 0) sill = HBCatalog.OpeningSizeOf(type, style, 2);
            int at = Fit(t, w, 0, s[0], width, 600), least = HBCatalog.OpeningLimit(type, style, 0);
            // in a short wall a narrower one is better than none
            while (at < 0 && width > least) { width = System.Math.Max(least, width - 100); at = Fit(t, w, 0, s[0], width, 600); }
            if (at < 0) return HBRules.OPENING_OUTSIDE;
            int code = PutOpening(t, ops, 0, w, at, width, height, sill, type, Swing(t, w, 0, at, width));
            if (code == HBRules.OK) ops[2 + HBSchema.O_STYLE] = style;
            return code;
        }

        /// Another look for an opening. One that is too narrow or wide for it, or of the old look's usual size, takes the
        /// usual size of the new one, about its middle.
        public static int OpeningStyle(int[] t, int[] ops, int id, int style)
        {
            ops[0] = 0;
            int o = HBStore.Find(t, id);
            if (o < 0 || t[o + HBSchema.KIND] != HBSchema.K_OPENING) return HBRules.NO_SUCH_ID;
            int type = t[o + HBSchema.O_TYPE], was = t[o + HBSchema.O_STYLE], width = t[o + HBSchema.O_WIDTH], high = t[o + HBSchema.O_HEIGHT], sill = t[o + HBSchema.O_SILL];
            if (style < 0 || style >= HBCatalog.OpeningStyles(type)) return HBRules.BAD_TYPE;
            if (style == was) return HBRules.NOTHING;
            int w = HBStore.Find(t, t[o + HBSchema.O_WALL]), at = t[o + HBSchema.O_OFFSET], least = HBCatalog.OpeningLimit(type, style, 0);
            bool usual = width == HBCatalog.OpeningSizeOf(type, was, 0) && high == HBCatalog.OpeningSizeOf(type, was, 1) && sill == HBCatalog.OpeningSizeOf(type, was, 2);
            if (usual || width < least || width > HBCatalog.OpeningLimit(type, style, 1))
            {
                double mid = at + width * 0.5;
                width = HBCatalog.OpeningSizeOf(type, style, 0);
                if (usual || type != HBSchema.OP_WINDOW) { high = HBCatalog.OpeningSizeOf(type, style, 1); sill = HBCatalog.OpeningSizeOf(type, style, 2); }
                at = Fit(t, w, id, mid, width, 600);
                while (at < 0 && width > least) { width = System.Math.Max(least, width - 100); at = Fit(t, w, id, mid, width, 600); }
                if (at < 0) return HBRules.OPENING_OUTSIDE;
            }
            int code = PutOpening(t, ops, id, w, at, width, high, sill, type, t[o + HBSchema.O_HINGE]);
            if (code == HBRules.NOTHING) { HBEdit.AddCopy(ops, t, id); code = HBRules.OK; }
            if (code == HBRules.OK) ops[2 + HBSchema.O_STYLE] = style;
            return code;
        }

        /// An opening from a to b along a wall (mm from its start), in steps of 100 from a. type -1: a door, and past
        /// 1000 mm an open doorway. z0 and z1 give its height, for windows; equal means as usual.
        public static int OpeningSpan(int[] t, int[] ops, int wall, double a, double b, int z0, int z1, int type)
        {
            ops[0] = 0;
            int w = HBStore.Find(t, wall);
            if (w < 0 || t[w + HBSchema.KIND] != HBSchema.K_WALL) return HBRules.NO_SUCH_ID;
            bool free = type < 0;
            int width = HBGrid.Round(System.Math.Abs(b - a) / 100) * 100;
            if (free) type = width > OpeningLimit(HBSchema.OP_DOOR, 1) ? HBSchema.OP_PASSAGE : DoorFor(t, w, 0);
            if (IntoAir(t, w, type)) return HBRules.OUTSIDE_DOOR_UP;
            width = System.Math.Max(OpeningLimit(type, 0), System.Math.Min(OpeningLimit(type, 1), width));
            double[] lim = new double[2];
            double len = HBStore.WallLength(t, w);
            // a stroke may start in the corner, where nothing can stand
            double start = System.Math.Max(MARGIN + 1, System.Math.Min(len - MARGIN - 1, a));
            if (!Clear(t, w, 0, start, lim)) return HBRules.OPENING_OVERLAP;
            int room = (int)(lim[1] - lim[0]);
            if (room < OpeningLimit(type, 0)) return HBRules.OPENING_OUTSIDE;
            width = System.Math.Min(width, room);
            if (free && type == HBSchema.OP_PASSAGE && width <= OpeningLimit(HBSchema.OP_DOOR, 1)) type = DoorFor(t, w, 0);
            int at = HBGrid.Round((b >= a ? a : a - width) / 50) * 50;
            at = System.Math.Max((int)lim[0], System.Math.Min((int)lim[1] - width, at));
            int sill = HBTools.OpeningSize(type, 2), height = HBTools.OpeningSize(type, 1);
            if (z0 != z1 && type == HBSchema.OP_WINDOW)
            {
                sill = System.Math.Max(0, HBGrid.Round(System.Math.Min(z0, z1) / 50.0) * 50);
                height = System.Math.Max(400, HBGrid.Round(System.Math.Abs(z1 - z0) / 50.0) * 50);
            }
            return PutOpening(t, ops, 0, w, at, width, height, sill, type, Swing(t, w, 0, at, width));
        }

        /// Puts an existing opening with its middle near a point, on its own wall or another of its level.
        public static int OpeningMove(int[] t, int[] ops, int id, double x, double y)
        {
            ops[0] = 0;
            int o = HBStore.Find(t, id);
            if (o < 0 || t[o + HBSchema.KIND] != HBSchema.K_OPENING) return HBRules.NO_SUCH_ID;
            double[] s = new double[1], other = new double[1];
            int home = HBStore.Find(t, t[o + HBSchema.O_WALL]), w = home;
            // its own wall unless another is clearly nearer, so it does not flicker at corners
            double own = HBRules.WallDistance(t, home, x, y, s);
            int q = HBTools.NearestWall(t, t[o + HBSchema.LEVEL], x, y, 1500, other);
            if (q >= 0 && q != home && HBRules.WallDistance(t, q, x, y, other) < own - 150) { w = q; s[0] = other[0]; }
            else if (own > 1500) return HBRules.FAR_FROM_WALL;
            int type = t[o + HBSchema.O_TYPE], width = t[o + HBSchema.O_WIDTH];
            if (w != home && IsDoor(type) && t[w + HBSchema.W_ROLE] != t[home + HBSchema.W_ROLE]) type = DoorFor(t, w, id);
            if (w != home && IntoAir(t, w, type)) return HBRules.OUTSIDE_DOOR_UP;
            int at = Fit(t, w, id, s[0], width, 1500);
            if (at < 0) return HBRules.OPENING_OUTSIDE;
            return PutOpening(t, ops, id, w, at, width, t[o + HBSchema.O_HEIGHT], t[o + HBSchema.O_SILL], type, w == home ? t[o + HBSchema.O_HINGE] : Swing(t, w, id, at, width));
        }

        /// Moves the start (0) or end (1) of an opening to a distance along its wall; the other side stays. A door
        /// pulled wider than a door becomes an open doorway.
        public static int OpeningResize(int[] t, int[] ops, int id, int e, double along)
        {
            ops[0] = 0;
            int o = HBStore.Find(t, id);
            if (o < 0 || t[o + HBSchema.KIND] != HBSchema.K_OPENING) return HBRules.NO_SUCH_ID;
            int w = HBStore.Find(t, t[o + HBSchema.O_WALL]), type = t[o + HBSchema.O_TYPE], style = t[o + HBSchema.O_STYLE], a = t[o + HBSchema.O_OFFSET], b = a + t[o + HBSchema.O_WIDTH];
            double[] lim = new double[2];
            if (!Clear(t, w, id, (a + b) * 0.5, lim)) return HBRules.OPENING_OVERLAP;
            int width = HBGrid.Round((e == 0 ? b - along : along - a) / 100) * 100;
            if (IsDoor(type) && width > HBCatalog.OpeningLimit(type, style, 1) && !IntoAir(t, w, HBSchema.OP_PASSAGE)) { type = HBSchema.OP_PASSAGE; style = 0; }
            width = System.Math.Max(HBCatalog.OpeningLimit(type, style, 0), System.Math.Min(HBCatalog.OpeningLimit(type, style, 1), width));
            width = System.Math.Min(width, e == 0 ? b - (int)lim[0] : (int)lim[1] - a);
            if (width < 300) return HBRules.OPENING_OUTSIDE;
            return PutOpening(t, ops, id, w, e == 0 ? b - width : a, width, t[o + HBSchema.O_HEIGHT], t[o + HBSchema.O_SILL], type, t[o + HBSchema.O_HINGE]);
        }

        /// What a hand at (x, y) holds of an opening: 0 its start, 1 its end, -1 its middle.
        public static int OpeningGrip(int[] t, int id, double x, double y)
        {
            int o = HBStore.Find(t, id);
            if (o < 0 || t[o + HBSchema.KIND] != HBSchema.K_OPENING) return -1;
            double[] s = new double[1];
            HBRules.WallDistance(t, HBStore.Find(t, t[o + HBSchema.O_WALL]), x, y, s);
            double near = System.Math.Min(200, t[o + HBSchema.O_WIDTH] * 0.3);
            if (s[0] < t[o + HBSchema.O_OFFSET] + near) return 0;
            if (s[0] > t[o + HBSchema.O_OFFSET] + t[o + HBSchema.O_WIDTH] - near) return 1;
            return -1;
        }

        /// Another width, height or sill for an opening, about its middle. 0 (sill: -1) keeps.
        public static int OpeningShape(int[] t, int[] ops, int id, int width, int sill, int height)
        {
            ops[0] = 0;
            int o = HBStore.Find(t, id);
            if (o < 0 || t[o + HBSchema.KIND] != HBSchema.K_OPENING) return HBRules.NO_SUCH_ID;
            int w = HBStore.Find(t, t[o + HBSchema.O_WALL]), at = t[o + HBSchema.O_OFFSET];
            if (width > 0) at = Fit(t, w, id, at + t[o + HBSchema.O_WIDTH] * 0.5, width, 600);
            if (at < 0) return HBRules.OPENING_OUTSIDE;
            return PutOpening(t, ops, id, w, at, width > 0 ? width : t[o + HBSchema.O_WIDTH], height > 0 ? height : t[o + HBSchema.O_HEIGHT], sill >= 0 ? sill : t[o + HBSchema.O_SILL], t[o + HBSchema.O_TYPE], t[o + HBSchema.O_HINGE]);
        }

        /// The next of the four ways a door can swing.
        public static int Hinge(int[] t, int[] ops, int id)
        {
            ops[0] = 0;
            int o = HBStore.Find(t, id);
            if (o < 0) return HBRules.NO_SUCH_ID;
            if (t[o + HBSchema.KIND] != HBSchema.K_OPENING || !IsDoor(t[o + HBSchema.O_TYPE])) return HBRules.NOTHING;
            int r = HBEdit.AddCopy(ops, t, id);
            ops[r + HBSchema.O_HINGE] = (ops[r + HBSchema.O_HINGE] + 1) % 4;
            return HBRules.OK;
        }

        // ================================================================ room for a box

        /// Everything on a level that a box may not stand in, seen along one line: the box has its middle at (cx, cy),
        /// reaches hu to both sides along (ux, uy) and hn across. from/to are the shifts along the line that would put
        /// it into something; hard is 1 for walls, which it cannot jump over, and -1 for a toilet, which wants room beside it. high: walls and furniture always count,
        /// windows only for things taller than 1200 or hung in front of them. low: how high the underside of the box hangs,
        /// 0 when it stands; what is altogether above or below it does not count. Returns how many.
        static int Obstacles(int[] t, int level, int self, int low, int high, double cx, double cy, double ux, double uy, double hu, double hn, double[] from, double[] to, int[] hard)
        {
            int n = 0, end = HBStore.At(t[HBSchema.COUNT]);
            double[] b = new double[6]; // middle, direction, half length, half width
            for (int o = HBSchema.HEADER; o < end && n < from.Length; o += HBSchema.STRIDE)
            {
                if (t[o + HBSchema.LEVEL] != level || t[o] == self) continue;
                int kind = t[o + HBSchema.KIND];
                if (kind == HBSchema.K_WALL)
                {
                    double ax = t[o + HBSchema.X0] - cx, ay = t[o + HBSchema.Y0] - cy, dx = t[o + HBSchema.X1] - t[o + HBSchema.X0], dy = t[o + HBSchema.Y1] - t[o + HBSchema.Y0];
                    double half = t[o + HBSchema.W_THICK] * 0.5, band = hn + half - 5;
                    double qa = ux * ay - uy * ax, dq = ux * dy - uy * dx, k0 = 0, k1 = 1;
                    // the part of the wall that is beside the box
                    if (System.Math.Abs(dq) < 0.001) { if (System.Math.Abs(qa) >= band) continue; }
                    else
                    {
                        double p = (-band - qa) / dq, q = (band - qa) / dq;
                        k0 = System.Math.Max(0, System.Math.Min(p, q)); k1 = System.Math.Min(1, System.Math.Max(p, q));
                        if (k0 >= k1) continue;
                    }
                    double sa = (ax + dx * k0) * ux + (ay + dy * k0) * uy, sb = (ax + dx * k1) * ux + (ay + dy * k1) * uy;
                    from[n] = System.Math.Min(sa, sb) - half - WALL_GAP - hu; to[n] = System.Math.Max(sa, sb) + half + WALL_GAP + hu; hard[n] = 1;
                    n++;
                    continue;
                }
                if (!Footprint(t, o, low, high, b)) continue;
                double mx = b[0] - cx, my = b[1] - cy, along = System.Math.Abs(b[2] * ux + b[3] * uy), across = System.Math.Abs(b[3] * ux - b[2] * uy);
                if (System.Math.Abs(ux * my - uy * mx) >= hn + across * b[4] + along * b[5] - 5) continue;
                double s = mx * ux + my * uy, e = along * b[4] + across * b[5] + hu;
                from[n] = s - e; to[n] = s + e; hard[n] = kind == HBSchema.K_FURNITURE && t[o + HBSchema.U_TYPE] == HBSchema.FU_TOILET ? -1 : 0;
                n++;
            }
            return n;
        }

        /// The box a record keeps occupied on the floor: middle, direction, half length, half width. False for
        /// records that do not. Doors keep the space in front of them.
        static bool Footprint(int[] t, int o, int low, int high, double[] b)
        {
            int kind = t[o + HBSchema.KIND];
            if (kind == HBSchema.K_FURNITURE)
            {
                if (t[o + HBSchema.U_TYPE] == HBSchema.FU_RUG) return false;
                int under = HBProps.MountAt(t, o);
                if (low >= under + t[o + HBSchema.U_H] || (under > 0 && low + high <= under)) return false; // a cabinet over a counter
                b[0] = t[o + HBSchema.X0]; b[1] = t[o + HBSchema.Y0]; b[2] = HBStore.Cos(t[o + HBSchema.U_ROT]); b[3] = HBStore.Sin(t[o + HBSchema.U_ROT]);
                b[4] = t[o + HBSchema.U_D] * 0.5; b[5] = t[o + HBSchema.U_W] * 0.5;
                return true;
            }
            if (kind == HBSchema.K_STAIR)
            {
                double half = t[o + HBSchema.S_RUN] * 0.5;
                b[2] = HBStore.Cos(t[o + HBSchema.S_DIR]); b[3] = HBStore.Sin(t[o + HBSchema.S_DIR]);
                b[0] = t[o + HBSchema.X0] + half * b[2]; b[1] = t[o + HBSchema.Y0] + half * b[3];
                b[4] = half; b[5] = t[o + HBSchema.S_WIDTH] * 0.5;
                return true;
            }
            if (kind == HBSchema.K_FLOOR && t[o + HBSchema.FL_TYPE] == HBSchema.FLOOR_VOID)
            {
                if (low > 0) return false;
                b[0] = (t[o + HBSchema.X0] + t[o + HBSchema.X1]) * 0.5; b[1] = (t[o + HBSchema.Y0] + t[o + HBSchema.Y1]) * 0.5; b[2] = 1; b[3] = 0;
                b[4] = (t[o + HBSchema.X1] - t[o + HBSchema.X0]) * 0.5; b[5] = (t[o + HBSchema.Y1] - t[o + HBSchema.Y0]) * 0.5;
                return true;
            }
            if (kind != HBSchema.K_OPENING) return false;
            bool window = t[o + HBSchema.O_TYPE] == HBSchema.OP_WINDOW;
            if (window && (low > 0 ? low >= t[o + HBSchema.O_SILL] + t[o + HBSchema.O_HEIGHT] || low + high <= t[o + HBSchema.O_SILL] : high <= 1200 || high <= t[o + HBSchema.O_SILL])) return false;
            if (!window && low >= t[o + HBSchema.O_HEIGHT]) return false; // over the door
            int w = HBStore.Find(t, t[o + HBSchema.O_WALL]);
            double len = HBStore.WallLength(t, w), mid = t[o + HBSchema.O_OFFSET] + t[o + HBSchema.O_WIDTH] * 0.5;
            b[2] = (t[w + HBSchema.X1] - t[w + HBSchema.X0]) / len; b[3] = (t[w + HBSchema.Y1] - t[w + HBSchema.Y0]) / len;
            b[0] = t[w + HBSchema.X0] + b[2] * mid; b[1] = t[w + HBSchema.Y0] + b[3] * mid;
            b[4] = t[o + HBSchema.O_WIDTH] * 0.5; b[5] = t[w + HBSchema.W_THICK] * 0.5 + (window ? 200 : DOOR_ZONE);
            return true;
        }

        /// The smallest shift along (ux, uy), at most reach, that puts the box where it stands free; NO when there is
        /// none. With flush set it goes tight against a neighbour, corner or doorway within 200 mm.
        static double Slide(int[] t, int level, int self, int low, int high, double cx, double cy, double ux, double uy, double hu, double hn, double reach, bool flush)
        {
            double[] from = new double[96], to = new double[96];
            int[] hard = new int[96];
            int n = Obstacles(t, level, self, low, high, cx, cy, ux, uy, hu, hn, from, to, hard);
            double lo = -reach, hi = reach;
            for (int i = 0; i < n; i++)
            {
                if (hard[i] != 1) continue;
                if (from[i] + to[i] < 0) { if (to[i] > lo) lo = to[i]; } else if (from[i] < hi) hi = from[i];
            }
            double best = NO, near = NO;
            for (int i = -1; i < n * 2; i++)
            {
                double c = i < 0 ? 0 : i % 2 == 0 ? from[i / 2] : to[i / 2];
                if (c < lo - 0.5 || c > hi + 0.5 || (System.Math.Abs(c) >= System.Math.Abs(best) && System.Math.Abs(c) >= System.Math.Abs(near))) continue;
                bool free = true;
                for (int j = 0; j < n && free; j++) free = c >= to[j] - 1 || c <= from[j] + 1;
                if (!free) continue;
                if (System.Math.Abs(c) < System.Math.Abs(best)) best = c;
                if (i >= 0 && hard[i / 2] >= 0 && System.Math.Abs(c) <= FLUSH && System.Math.Abs(c) < System.Math.Abs(near)) near = c;
            }
            return flush && near < NO ? near : best;
        }

        /// True when a piece of furniture standing exactly there would be in a wall, another piece, a stair, a hole or
        /// the way of a door. self: a record to leave out, or 0.
        public static bool Blocked(int[] t, int level, int self, int type, double x, double y, int rot, int w, int d, int high)
        {
            double[] from = new double[96], to = new double[96];
            int[] hard = new int[96];
            int o = self > 0 ? HBStore.Find(t, self) : -1, low = Under(t, level, type, o < 0 || t[o + HBSchema.KIND] != HBSchema.K_FURNITURE ? 0 : t[o + HBSchema.U_STYLE], high);
            double c = HBStore.Cos(rot), s = HBStore.Sin(rot);
            int n = Obstacles(t, level, self, low, high, x, y, -s, c, w * 0.5, d * 0.5, from, to, hard);
            for (int i = 0; i < n; i++)
            {
                if (type == HBSchema.FU_RUG && hard[i] != 1) continue;
                double slack = hard[i] == 1 ? WALL_GAP + 5 : 5;
                if (from[i] + slack < 0 && to[i] - slack > 0) return true;
            }
            return false;
        }

        // ================================================================ furniture

        // How high the underside of a piece hangs over the floor of a level.
        static int Under(int[] t, int level, int type, int style, int high)
        {
            if (!HBCatalog.Hangs(type, style)) return 0;
            int o = HBStore.Find(t, level);
            return HBCatalog.MountOf(type, HBCatalog.Clamped(style, HBCatalog.Styles(type)), high, o < 0 ? 2440 : t[o + HBSchema.LV_HEIGHT]);
        }

        /// Smallest (max 0) or largest (max 1) width (which 0) or depth (which 1). Every usual size of HBCatalog fits.
        public static int SizeLimit(int type, int which, int max)
        {
            int usual = HBSchema.FurnitureSize(type, which), a = usual * 6 / 10, e = usual * 16 / 10;
            bool wide = which == 0;
            switch (type)
            {
                case HBSchema.FU_RUG: a = 600; e = 5000; break;
                case HBSchema.FU_CABINET: a = 300; e = wide ? 4500 : 1200; break;
                case HBSchema.FU_UPPER_CABINET: a = wide ? 300 : 200; e = wide ? 4500 : 700; break;
                case HBSchema.FU_ISLAND: a = wide ? 800 : 600; e = wide ? 4500 : 1600; break;
                case HBSchema.FU_WARDROBE: a = wide ? 600 : 400; e = wide ? 4500 : 800; break;
                case HBSchema.FU_TABLE: a = wide ? 600 : 500; e = wide ? 3500 : 1600; break;
                case HBSchema.FU_BOOKSHELF: a = wide ? 400 : 200; e = wide ? 4500 : 600; break;
                case HBSchema.FU_SOFA: a = wide ? 1300 : 750; e = wide ? 3500 : 1200; break;
                case HBSchema.FU_SECTIONAL: a = wide ? 1700 : 1200; e = wide ? 4500 : 3500; break;
                case HBSchema.FU_BED: a = wide ? 800 : 900; e = wide ? 2200 : 2300; break; // a daybed stands across
                case HBSchema.FU_BUNK_BED: if (wide) e = 1700; break;
                case HBSchema.FU_DESK: a = wide ? 900 : 450; e = wide ? 2600 : 1700; break;
                case HBSchema.FU_STOVE: if (wide) e = 1300; break;
                case HBSchema.FU_SINK: a = 380; e = wide ? 2200 : 800; break;
                case HBSchema.FU_SHOWER: a = 750; e = 2400; break;
                case HBSchema.FU_BATH: a = wide ? 650 : 1150; e = wide ? 1700 : 2100; break;
                case HBSchema.FU_WATER_HEATER: a = 230; e = 900; break;
                case HBSchema.FU_TV: a = wide ? 900 : 60; break;
                case HBSchema.FU_COFFEE_TABLE: if (wide) a = 400; break;
                case HBSchema.FU_LAMP: if (!wide) e = 1500; break;
                case HBSchema.FU_DRESSER: if (wide) a = 600; break;
                case HBSchema.FU_OTTOMAN: if (wide) e = 1600; break;
                case HBSchema.FU_BENCH: if (wide) { a = 500; e = 2600; } break;
                case HBSchema.FU_RANGE_HOOD: if (wide) e = 1600; break;
                case HBSchema.FU_HEAT_PUMP: if (!wide) { a = 150; e = 1000; } break;
                case HBSchema.FU_RADIATOR: a = wide ? 300 : 60; if (wide) e = 2500; break;
                case HBSchema.FU_FIREPLACE: if (wide) { a = 600; e = 2600; } break;
                case HBSchema.FU_MIRROR: a = wide ? 300 : 20; e = wide ? 2500 : 500; break;
                case HBSchema.FU_PIANO: if (!wide) { a = 350; e = 2800; } break;
                case HBSchema.FU_COAT_RACK: a = wide ? 300 : 80; if (wide) e = 2200; break;
                case HBSchema.FU_WORKBENCH: if (wide) { a = 500; e = 4500; } break;
                default: break;
            }
            return max == 0 ? a : e > 6000 ? 6000 : e;
        }

        /// Pieces that grow along the wall when dragged. The others turn.
        public static bool Stretches(int type)
        {
            return type == HBSchema.FU_CABINET || type == HBSchema.FU_WARDROBE || type == HBSchema.FU_TABLE || type == HBSchema.FU_BOOKSHELF || type == HBSchema.FU_UPPER_CABINET || type == HBSchema.FU_ISLAND
                || type == HBSchema.FU_BENCH || type == HBSchema.FU_WORKBENCH || type == HBSchema.FU_RADIATOR;
        }

        /// Pieces that belong tight against each other: kitchen, laundry, shelves, wardrobes, what stands beside a bed.
        static bool InRows(int type)
        {
            if (type == HBSchema.FU_RADIATOR || type == HBSchema.FU_ISLAND) return false;
            return Stretches(type) || type == HBSchema.FU_STOVE || type == HBSchema.FU_FRIDGE || type == HBSchema.FU_SINK || type == HBSchema.FU_DISHWASHER || type == HBSchema.FU_WASHER || type == HBSchema.FU_DRYER || type == HBSchema.FU_NIGHTSTAND
                || type == HBSchema.FU_BATH || type == HBSchema.FU_SHOWER || type == HBSchema.FU_RANGE_HOOD || type == HBSchema.FU_MICROWAVE || type == HBSchema.FU_DRESSER;
        }

        /// Pieces that stand free in a room. Near a wall they only line up with it.
        static bool StandsFree(int type)
        {
            return type == HBSchema.FU_TABLE || type == HBSchema.FU_COFFEE_TABLE || type == HBSchema.FU_CHAIR || type == HBSchema.FU_RUG || type == HBSchema.FU_ISLAND || type == HBSchema.FU_OTTOMAN || type == HBSchema.FU_STOOL || type == HBSchema.FU_OFFICE_CHAIR
                || type == HBSchema.FU_CEILING_FAN || type == HBSchema.FU_CAR || type == HBSchema.FU_TREADMILL || type == HBSchema.FU_POOL_TABLE;
        }

        static int Limited(int v, int type, int which)
        {
            if (v <= 0) return HBSchema.FurnitureSize(type, which);
            return System.Math.Max(SizeLimit(type, which, 0), System.Math.Min(SizeLimit(type, which, 1), v));
        }

        /// The multiple of 15 degrees that looks most nearly along (nx, ny).
        public static int Towards(double nx, double ny)
        {
            int at = 0;
            double best = -2;
            for (int a = 0; a < 360; a += 15)
            {
                double k = HBStore.Cos(a) * nx + HBStore.Sin(a) * ny;
                if (k > best + 0.000001) { best = k; at = a; }
            }
            return at;
        }

        /// Finds where a piece of furniture goes: p = x, y, rot, all in and out. rot as in Furniture.
        static int Spot(int[] t, int level, int self, int type, int style, int w, int d, int high, double[] p)
        {
            int low = Under(t, level, type, style, high);
            double x = p[0], y = p[1];
            int rot = (int)p[2];
            bool auto = rot < 0;
            double[] s = new double[1];
            int q = HBTools.NearestWall(t, level, x, y, 1300, s);
            if (auto) rot = rot <= -100 ? (-rot - 100) % 360 / 15 * 15 : 0;
            if (q >= 0)
            {
                double len = HBStore.WallLength(t, q), ux = (t[q + HBSchema.X1] - t[q + HBSchema.X0]) / len, uy = (t[q + HBSchema.Y1] - t[q + HBSchema.Y0]) / len;
                double nx = -uy, ny = ux, side = (x - t[q + HBSchema.X0]) * nx + (y - t[q + HBSchema.Y0]) * ny;
                if (side < 0) { nx = -nx; ny = -ny; side = -side; }
                bool back = !StandsFree(type) && s[0] >= 0 && s[0] <= len;
                if (auto) rot = Towards(nx, ny);
                double fx = HBStore.Cos(rot), fy = HBStore.Sin(rot), front = System.Math.Abs(fx * nx + fy * ny), slant = System.Math.Abs(fx * ny - fy * nx);
                double hn = (front * d + slant * w) * 0.5, hu = (front * w + slant * d) * 0.5, face = t[q + HBSchema.W_THICK] * 0.5 + WALL_GAP;
                // turned by hand it still touches the wall, but only when it is put close to it
                if (!auto) back = back && side - face - hn < 250;
                if (back)
                {
                    double chair = auto && type == HBSchema.FU_DESK ? DESK_CHAIR : 0, off = face + hn, at = HBGrid.Round(s[0] / 50) * 50;
                    double cx = t[q + HBSchema.X0] + ux * at + nx * off, cy = t[q + HBSchema.Y0] + uy * at + ny * off;
                    double go = Slide(t, level, self, low, high, cx + nx * chair, cy + ny * chair, ux, uy, hu, hn, 600, InRows(type));
                    if (go >= NO && chair > 0) { chair = 0; go = Slide(t, level, self, low, high, cx, cy, ux, uy, hu, hn, 600, InRows(type)); }
                    if (go >= NO) return HBRules.NO_ROOM;
                    p[0] = HBGrid.Round(cx + nx * chair + ux * go); p[1] = HBGrid.Round(cy + ny * chair + uy * go); p[2] = rot;
                    return HBRules.OK;
                }
            }
            x = HBGrid.Round(x / 50) * 50; y = HBGrid.Round(y / 50) * 50;
            p[2] = rot;
            if (type != HBSchema.FU_RUG)
            {
                double fx = HBStore.Cos(rot), fy = HBStore.Sin(rot);
                double a = Slide(t, level, self, low, high, x, y, -fy, fx, w * 0.5, d * 0.5, 600, false);
                if (a != 0)
                {
                    double b = Slide(t, level, self, low, high, x, y, fx, fy, d * 0.5, w * 0.5, 600, false);
                    if (a >= NO && b >= NO) return HBRules.NO_ROOM;
                    if (System.Math.Abs(a) <= System.Math.Abs(b)) { x -= fy * a; y += fx * a; } else { x += fx * b; y += fy * b; }
                }
            }
            p[0] = HBGrid.Round(x); p[1] = HBGrid.Round(y);
            return HBRules.OK;
        }

        static int PutFurniture(int[] t, int[] ops, int level, int id, int type, int style, double[] p, int w, int d, int high)
        {
            ops[0] = 0;
            int r = id > 0 ? HBEdit.AddCopy(ops, t, id) : HBEdit.Add(ops, HBEdit.OP_PUT, 0, HBSchema.K_FURNITURE, level);
            if (r < 0) return HBRules.NO_SUCH_ID;
            ops[r + HBSchema.X0] = HBGrid.Round(p[0]); ops[r + HBSchema.Y0] = HBGrid.Round(p[1]); ops[r + HBSchema.U_ROT] = (int)p[2]; ops[r + HBSchema.U_TYPE] = type;
            ops[r + HBSchema.U_W] = w; ops[r + HBSchema.U_D] = d; ops[r + HBSchema.U_H] = high; ops[r + HBSchema.U_STYLE] = style; ops[r + HBSchema.U_AUTO] = 0;
            return Settle(t, ops);
        }

        /// A new piece near a point. rot 0..345: just so. rot -(100 + deg): back to the nearest wall by itself, or deg
        /// when none is near. w, d 0: the usual size. It slides up to 600 mm to stand free.
        public static int Furniture(int[] t, int[] ops, int level, int type, double x, double y, int rot, int w, int d)
        {
            return FurnitureAs(t, ops, level, type, 0, x, y, rot, w, d, 0);
        }

        /// The same in a look of HBCatalog; w, d and high 0: the size that look comes in.
        public static int FurnitureAs(int[] t, int[] ops, int level, int type, int style, double x, double y, int rot, int w, int d, int high)
        {
            ops[0] = 0;
            if (HBStore.Find(t, level) < 0) return HBRules.NO_LEVEL;
            if (type < 0 || type >= HBSchema.FURNITURE_TYPES) return HBRules.BAD_TYPE;
            style = HBCatalog.Clamped(style, HBCatalog.Styles(type));
            w = Limited(w > 0 ? w : HBCatalog.SizeOf(type, style, 0), type, 0); d = Limited(d > 0 ? d : HBCatalog.SizeOf(type, style, 1), type, 1);
            if (high <= 0) high = HBCatalog.SizeOf(type, style, 2);
            double[] p = new double[3];
            p[0] = x; p[1] = y; p[2] = rot;
            int code = Spot(t, level, 0, type, style, w, d, high, p);
            return code != HBRules.OK ? code : PutFurniture(t, ops, level, 0, type, style, p, w, d, high);
        }

        /// The direction the furniture (or stair) in a batch ended up with.
        public static int Facing(int[] ops)
        {
            if (ops[0] < 1) return 0;
            return ops[2 + (ops[3] == HBSchema.K_STAIR ? HBSchema.S_DIR : HBSchema.U_ROT)];
        }

        /// Moves a piece. rot as in Furniture, or -2 to keep the way it looks.
        public static int FurnitureMove(int[] t, int[] ops, int id, double x, double y, int rot)
        {
            ops[0] = 0;
            int o = HBStore.Find(t, id);
            if (o < 0 || t[o + HBSchema.KIND] != HBSchema.K_FURNITURE) return HBRules.NO_SUCH_ID;
            double[] p = new double[3];
            p[0] = x; p[1] = y; p[2] = rot == -2 ? t[o + HBSchema.U_ROT] : rot;
            int type = t[o + HBSchema.U_TYPE], w = t[o + HBSchema.U_W], d = t[o + HBSchema.U_D], high = t[o + HBSchema.U_H], style = t[o + HBSchema.U_STYLE];
            int code = Spot(t, t[o + HBSchema.LEVEL], id, type, style, w, d, high, p);
            return code != HBRules.OK ? code : PutFurniture(t, ops, 0, id, type, style, p, w, d, high);
        }

        /// Turns a piece on the spot by a multiple of 15 degrees, making room for it when it needs a little.
        public static int FurnitureTurn(int[] t, int[] ops, int id, int by)
        {
            ops[0] = 0;
            int o = HBStore.Find(t, id);
            if (o < 0 || t[o + HBSchema.KIND] != HBSchema.K_FURNITURE) return HBRules.NO_SUCH_ID;
            return FurnitureMove(t, ops, id, t[o + HBSchema.X0], t[o + HBSchema.Y0], ((t[o + HBSchema.U_ROT] + by) % 360 + 360) % 360 / 15 * 15);
        }

        /// Another size; 0 keeps. Its back stays where it is.
        public static int FurnitureSize(int[] t, int[] ops, int id, int w, int d, int high)
        {
            ops[0] = 0;
            int o = HBStore.Find(t, id);
            if (o < 0 || t[o + HBSchema.KIND] != HBSchema.K_FURNITURE) return HBRules.NO_SUCH_ID;
            return Resize(t, ops, o, t[o + HBSchema.U_STYLE], w, d, high);
        }

        /// Another look. Where the old or the new one comes in a size of its own, or the piece still has the usual size, it
        /// takes the size of the new look; otherwise it keeps its size. Its back stays where it is.
        public static int FurnitureStyle(int[] t, int[] ops, int id, int style)
        {
            ops[0] = 0;
            int o = HBStore.Find(t, id);
            if (o < 0 || t[o + HBSchema.KIND] != HBSchema.K_FURNITURE) return HBRules.NO_SUCH_ID;
            int type = t[o + HBSchema.U_TYPE], was = HBProps.StyleOf(t, o);
            if (style < 0 || style >= HBCatalog.Styles(type)) return HBRules.BAD_TYPE;
            bool usual = t[o + HBSchema.U_W] == HBCatalog.SizeOf(type, was, 0) && t[o + HBSchema.U_D] == HBCatalog.SizeOf(type, was, 1) && t[o + HBSchema.U_H] == HBCatalog.SizeOf(type, was, 2);
            if (usual || HBCatalog.PresetOf(type, was) > 0 || HBCatalog.PresetOf(type, style) > 0) return Resize(t, ops, o, style, HBCatalog.SizeOf(type, style, 0), HBCatalog.SizeOf(type, style, 1), HBCatalog.SizeOf(type, style, 2));
            return Resize(t, ops, o, style, 0, 0, 0);
        }

        static int Resize(int[] t, int[] ops, int o, int style, int w, int d, int high)
        {
            int id = t[o], type = t[o + HBSchema.U_TYPE], rot = t[o + HBSchema.U_ROT];
            w = w > 0 ? Limited(w, type, 0) : t[o + HBSchema.U_W]; d = d > 0 ? Limited(d, type, 1) : t[o + HBSchema.U_D];
            if (high <= 0) high = t[o + HBSchema.U_H];
            double fx = HBStore.Cos(rot), fy = HBStore.Sin(rot), k = (d - t[o + HBSchema.U_D]) * 0.5;
            double[] p = new double[3];
            p[0] = t[o + HBSchema.X0] + fx * k; p[1] = t[o + HBSchema.Y0] + fy * k; p[2] = rot;
            if (type != HBSchema.FU_RUG)
            {
                double go = Slide(t, t[o + HBSchema.LEVEL], id, Under(t, t[o + HBSchema.LEVEL], type, style, high), high, p[0], p[1], -fy, fx, w * 0.5, d * 0.5, 600, false);
                if (go >= NO) return HBRules.NO_ROOM;
                p[0] -= fy * go; p[1] += fx * go;
            }
            return PutFurniture(t, ops, 0, id, type, style, p, w, d, high);
        }

        /// Pulls the left (0) or right (1) side of a piece, seen along the way it looks, to a point; the other side stays.
        public static int FurnitureStretch(int[] t, int[] ops, int id, int side, double x, double y)
        {
            ops[0] = 0;
            int o = HBStore.Find(t, id);
            if (o < 0 || t[o + HBSchema.KIND] != HBSchema.K_FURNITURE) return HBRules.NO_SUCH_ID;
            int type = t[o + HBSchema.U_TYPE], rot = t[o + HBSchema.U_ROT], was = t[o + HBSchema.U_W], d = t[o + HBSchema.U_D], high = t[o + HBSchema.U_H], style = t[o + HBSchema.U_STYLE];
            double sign = side == 0 ? 1 : -1, ux = -HBStore.Sin(rot) * sign, uy = HBStore.Cos(rot) * sign;
            double fixX = t[o + HBSchema.X0] - ux * was * 0.5, fixY = t[o + HBSchema.Y0] - uy * was * 0.5;
            int w = Limited(System.Math.Max(1, HBGrid.Round(((x - fixX) * ux + (y - fixY) * uy) / 50) * 50), type, 0);
            w = System.Math.Min(w, (int)Free(t, t[o + HBSchema.LEVEL], id, Under(t, t[o + HBSchema.LEVEL], type, style, high), high, fixX + ux * 50, fixY + uy * 50, ux, uy, 50, d * 0.5, 6000) + 100);
            if (w < SizeLimit(type, 0, 0)) return HBRules.NO_ROOM;
            double[] p = new double[3];
            p[0] = fixX + ux * w * 0.5; p[1] = fixY + uy * w * 0.5; p[2] = rot;
            return PutFurniture(t, ops, 0, id, type, style, p, w, d, high);
        }

        /// The end of a stretching piece within reach of a point: 0 left, 1 right (as FurnitureStretch wants it), -1 none.
        public static int FurnitureGrip(int[] t, int id, double x, double y, int reach)
        {
            int o = HBStore.Find(t, id);
            if (o < 0 || t[o + HBSchema.KIND] != HBSchema.K_FURNITURE || !Stretches(t[o + HBSchema.U_TYPE])) return -1;
            double a = (y - t[o + HBSchema.Y0]) * HBStore.Cos(t[o + HBSchema.U_ROT]) - (x - t[o + HBSchema.X0]) * HBStore.Sin(t[o + HBSchema.U_ROT]), half = t[o + HBSchema.U_W] * 0.5;
            double near = half - System.Math.Min(reach, half * 0.6);
            return a > near ? 0 : a < -near ? 1 : -1;
        }

        /// How far a box can go along (ux, uy) before it meets something, at most reach. Things it is in already do not count.
        static double Free(int[] t, int level, int self, int low, int high, double cx, double cy, double ux, double uy, double hu, double hn, double reach)
        {
            double[] from = new double[96], to = new double[96];
            int[] hard = new int[96];
            int n = Obstacles(t, level, self, low, high, cx, cy, ux, uy, hu, hn, from, to, hard);
            for (int i = 0; i < n; i++) if (to[i] > 1 && from[i] > -20 && from[i] < reach) reach = from[i];
            return System.Math.Max(0, reach);
        }

        /// A piece as wide as a drag from (x0, y0) to (x1, y1), along the wall next to the start, no farther than there is
        /// room. deg: which way it looks when no wall is near. A short drag gives the usual size.
        public static int FurnitureSpan(int[] t, int[] ops, int level, int type, double x0, double y0, double x1, double y1, int deg)
        {
            ops[0] = 0;
            if (HBStore.Find(t, level) < 0) return HBRules.NO_LEVEL;
            double[] s = new double[1];
            int q = HBTools.NearestWall(t, level, x0, y0, 1300, s);
            double ux = -HBStore.Sin(deg), uy = HBStore.Cos(deg);
            if (q >= 0) { double len = HBStore.WallLength(t, q); ux = (t[q + HBSchema.X1] - t[q + HBSchema.X0]) / len; uy = (t[q + HBSchema.Y1] - t[q + HBSchema.Y0]) / len; }
            double way = (x1 - x0) * ux + (y1 - y0) * uy;
            if (way < 0) { ux = -ux; uy = -uy; way = -way; }
            if (way < 300) return Furniture(t, ops, level, type, x0, y0, -(100 + deg), 0, 0);
            int d = HBSchema.FurnitureSize(type, 1), high = HBSchema.FurnitureSize(type, 2), w = Limited(HBGrid.Round(way / 50) * 50, type, 0);
            // where a narrow piece would stand at the start tells the line, then it grows from there
            double[] p = new double[3];
            int slim = SizeLimit(type, 0, 0);
            p[0] = x0 + ux * slim * 0.5; p[1] = y0 + uy * slim * 0.5; p[2] = -(100 + deg);
            int code = Spot(t, level, 0, type, 0, slim, d, high, p);
            if (code != HBRules.OK) return code;
            // it grows along its own width; in a corner it may have turned to the other wall, and then it keeps its usual size
            double vx = -HBStore.Sin((int)p[2]), vy = HBStore.Cos((int)p[2]), same = vx * ux + vy * uy;
            if (same < 0.7 && same > -0.7) return Furniture(t, ops, level, type, x0, y0, -(100 + deg), 0, 0);
            if (same < 0) { vx = -vx; vy = -vy; }
            if (type != HBSchema.FU_RUG) 
            {
                int room = (int)Free(t, level, 0, Under(t, level, type, 0, high), high, p[0], p[1], vx, vy, slim * 0.5, d * 0.5, 6000) + slim;
                if (w > room || (q >= 0 && room - w <= FLUSH && room <= SizeLimit(type, 0, 1))) w = room;
            }
            p[0] += vx * (w - slim) * 0.5; p[1] += vy * (w - slim) * 0.5;
            // beside a slanted wall the longer piece has to stand a little farther off
            if (Blocked(t, level, 0, type, p[0], p[1], (int)p[2], w, d, high)) { code = Spot(t, level, 0, type, 0, w, d, high, p); if (code != HBRules.OK) return code; }
            return PutFurniture(t, ops, level, 0, type, 0, p, w, d, high);
        }

        // ================================================================ stairs

        /// Stairs with their foot at a point, climbing in direction dir, or for dir -1 along the nearest wall towards the
        /// side with room. They slide up to 600 mm to fit, and the floor above opens.
        public static int Stair(int[] t, int[] ops, int level, double x, double y, int dir)
        {
            ops[0] = 0;
            if (HBStore.Find(t, level) < 0) return HBRules.NO_LEVEL;
            return StairOn(t, ops, level, 0, x, y, dir);
        }

        /// Moves stairs with their hole. dir -1 keeps the direction.
        public static int StairMove(int[] t, int[] ops, int id, double x, double y, int dir)
        {
            ops[0] = 0;
            int o = HBStore.Find(t, id);
            if (o < 0 || t[o + HBSchema.KIND] != HBSchema.K_STAIR) return HBRules.NO_SUCH_ID;
            return StairOn(t, ops, t[o + HBSchema.LEVEL], id, x, y, dir < 0 ? t[o + HBSchema.S_DIR] : dir);
        }

        static int StairOn(int[] t, int[] ops, int level, int id, double x, double y, int dir)
        {
            int[] one = HBEdit.NewBatch(2), without = HBRoom.Copy(t);
            int hole = 0;
            if (id > 0)
            {
                hole = HBRoom.HoleOf(t, HBStore.Find(t, id));
                HBStore.Delete(without, id);
                if (hole > 0) HBStore.Delete(without, hole);
            }
            HBTools.AddStair(without, one, level, 0, 0, 0);
            int run = one[2 + HBSchema.S_RUN], wide = one[2 + HBSchema.S_WIDTH];
            double best = NO, bx = 0, by = 0;
            double[] s = new double[1];
            int q = HBTools.NearestWall(without, level, x, y, 1300, s), found = -1;
            for (int k = 0; k < 2; k++)
            {
                if (dir >= 0 && k > 0) break;
                int a = dir;
                double px = HBGrid.Round(x / 50) * 50, py = HBGrid.Round(y / 50) * 50, ux = 0, uy = k == 0 ? 1 : -1;
                if (q >= 0)
                {
                    double len = HBStore.WallLength(without, q);
                    ux = (without[q + HBSchema.X1] - without[q + HBSchema.X0]) / len; uy = (without[q + HBSchema.Y1] - without[q + HBSchema.Y0]) / len;
                    if (k == 1) { ux = -ux; uy = -uy; }
                }
                if (dir < 0) a = Towards(ux, uy);
                double cx = HBStore.Cos(a), cy = HBStore.Sin(a);
                if (q >= 0 && System.Math.Abs(ux * cx + uy * cy) > 0.99)
                {
                    // beside the wall, touching it
                    double nx = -uy, ny = ux, side = (x - without[q + HBSchema.X0]) * nx + (y - without[q + HBSchema.Y0]) * ny, off = without[q + HBSchema.W_THICK] * 0.5 + WALL_GAP + wide * 0.5;
                    if (dir < 0 || System.Math.Abs(side) < off + 250)
                    {
                        double need = (side < 0 ? -off : off) - side;
                        px = x + nx * need; py = y + ny * need;
                    }
                }
                int foot = HBTools.STAIR_FOOT; // room to step on
                double go = Slide(without, level, 0, 0, 1000, px + cx * (run - foot) * 0.5, py + cy * (run - foot) * 0.5, cx, cy, (run + foot) * 0.5, wide * 0.5, 600, false);
                if (go >= NO || System.Math.Abs(go) >= best) continue;
                best = System.Math.Abs(go); found = a; bx = px + cx * go; by = py + cy * go;
            }
            if (found < 0) return HBRules.STAIR_ROOM;
            HBTools.AddStair(without, ops, level, HBGrid.Round(bx), HBGrid.Round(by), found);
            if (id > 0)
            {
                // the same records, moved, so that others still know them
                ops[2] = id;
                if (hole > 0) { if (ops[0] > 1) ops[HBEdit.OpAt(1) + 1] = hole; else HBEdit.Add(ops, HBEdit.OP_DELETE, hole, 0, 0); }
            }
            return Settle(t, ops);
        }

        // ================================================================ devices

        /// Slides an outlet, switch or panel to the wall face nearest to a point, a light along the ceiling. z is above
        /// the floor of its level.
        public static int DeviceMove(int[] t, int[] ops, int id, double x, double y, double z)
        {
            ops[0] = 0;
            int o = HBStore.Find(t, id);
            if (o < 0 || t[o + HBSchema.KIND] != HBSchema.K_ELECTRICAL || t[o + HBSchema.R_TYPE] == HBSchema.EL_CABLE) return HBRules.NO_SUCH_ID;
            int level = t[o + HBSchema.LEVEL], high = t[HBStore.Find(t, level) + HBSchema.LV_HEIGHT], r = 0;
            if (t[o + HBSchema.R_TYPE] == HBSchema.EL_LIGHT)
            {
                r = HBEdit.AddCopy(ops, t, id);
                ops[r + HBSchema.X0] = HBGrid.Round(x / 50) * 50; ops[r + HBSchema.Y0] = HBGrid.Round(y / 50) * 50;
                ops[r + HBSchema.R_X1] = ops[r + HBSchema.X0]; ops[r + HBSchema.R_Y1] = ops[r + HBSchema.Y0];
            }
            else
            {
                double[] s = new double[1];
                int q = HBTools.NearestWall(t, level, x, y, 700, s);
                if (q < 0) return HBRules.FAR_FROM_WALL;
                double len = HBStore.WallLength(t, q), ux = (t[q + HBSchema.X1] - t[q + HBSchema.X0]) / len, uy = (t[q + HBSchema.Y1] - t[q + HBSchema.Y0]) / len;
                double at = System.Math.Max(50, System.Math.Min(len - 50, HBGrid.Round(s[0] / 50) * 50)), half = t[q + HBSchema.W_THICK] * 0.5;
                if ((y - t[q + HBSchema.Y0]) * ux - (x - t[q + HBSchema.X0]) * uy < 0) half = -half;
                r = HBEdit.AddCopy(ops, t, id);
                double cx = t[q + HBSchema.X0] + ux * at, cy = t[q + HBSchema.Y0] + uy * at;
                ops[r + HBSchema.X0] = HBGrid.Round(cx - uy * half); ops[r + HBSchema.Y0] = HBGrid.Round(cy + ux * half);
                ops[r + HBSchema.R_X1] = HBGrid.Round(cx); ops[r + HBSchema.R_Y1] = HBGrid.Round(cy);
                int up = System.Math.Max(150, System.Math.Min(high - 150, HBGrid.Round(z / 50) * 50));
                ops[r + HBSchema.R_Z0] = up; ops[r + HBSchema.R_Z1] = up;
            }
            ops[r + HBSchema.R_AUTO] = 0;
            return Settle(t, ops);
        }

        // ================================================================ picking

        /// Ids of what is at a point (z above the floor of the level), the most useful first: opening, device, furniture
        /// (smaller before larger), wall, stair, cable and pipe, hole, rug, floor. mask: 1 << kind for each kind wanted, 0
        /// for all. Returns how many are in list; the next one is what a second press at the same spot means.
        public static int Pick(int[] t, int level, double x, double y, double z, int reach, int mask, int[] list)
        {
            double[] rank = new double[list.Length], s = new double[1], b = new double[6];
            int n = 0, end = HBStore.At(t[HBSchema.COUNT]);
            for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
            {
                int kind = t[o + HBSchema.KIND];
                if (t[o + HBSchema.LEVEL] != level || (mask != 0 && (mask & (1 << kind)) == 0)) continue;
                double r = -1;
                if (kind == HBSchema.K_OPENING)
                {
                    int w = HBStore.Find(t, t[o + HBSchema.O_WALL]);
                    double d = HBRules.WallDistance(t, w, x, y, s);
                    if (d <= t[w + HBSchema.W_THICK] * 0.5 + reach && s[0] >= t[o + HBSchema.O_OFFSET] - 30 && s[0] <= t[o + HBSchema.O_OFFSET] + t[o + HBSchema.O_WIDTH] + 30
                        && z >= t[o + HBSchema.O_SILL] - 50 && z <= t[o + HBSchema.O_SILL] + t[o + HBSchema.O_HEIGHT] + 50) r = d;
                }
                else if (kind == HBSchema.K_ELECTRICAL || kind == HBSchema.K_PLUMBING)
                {
                    double dx = t[o + HBSchema.R_X1] - t[o + HBSchema.X0], dy = t[o + HBSchema.R_Y1] - t[o + HBSchema.Y0], dz = t[o + HBSchema.R_Z1] - t[o + HBSchema.R_Z0], len = dx * dx + dy * dy + dz * dz, k = 0;
                    bool device = kind == HBSchema.K_ELECTRICAL && t[o + HBSchema.R_TYPE] != HBSchema.EL_CABLE;
                    double px = x - t[o + HBSchema.X0], py = y - t[o + HBSchema.Y0], pz = z - t[o + HBSchema.R_Z0];
                    if (len > 0 && !device) k = System.Math.Max(0, System.Math.Min(1, (px * dx + py * dy + pz * dz) / len));
                    px -= dx * k; py -= dy * k; pz -= dz * k;
                    double d = System.Math.Sqrt(px * px + py * py + pz * pz), size = !device ? 20 : t[o + HBSchema.R_TYPE] == HBSchema.EL_PANEL ? 350 : t[o + HBSchema.R_TYPE] == HBSchema.EL_LIGHT ? 150 : 80;
                    if (d <= size + System.Math.Min(reach, 60)) r = (device ? 1e8 : 5e8) + d;
                }
                else if (kind == HBSchema.K_FURNITURE || kind == HBSchema.K_STAIR)
                {
                    bool rug = kind == HBSchema.K_FURNITURE && t[o + HBSchema.U_TYPE] == HBSchema.FU_RUG;
                    if (rug) { b[0] = t[o + HBSchema.X0]; b[1] = t[o + HBSchema.Y0]; b[2] = HBStore.Cos(t[o + HBSchema.U_ROT]); b[3] = HBStore.Sin(t[o + HBSchema.U_ROT]); b[4] = t[o + HBSchema.U_D] * 0.5; b[5] = t[o + HBSchema.U_W] * 0.5; }
                    else Footprint(t, o, 0, 0, b);
                    double u = (x - b[0]) * b[2] + (y - b[1]) * b[3], v = (y - b[1]) * b[2] - (x - b[0]) * b[3];
                    double top = kind == HBSchema.K_FURNITURE ? t[o + HBSchema.U_H] + 50 : 4000;
                    if (System.Math.Abs(u) <= b[4] + 20 && System.Math.Abs(v) <= b[5] + 20 && z <= top) r = (rug ? 6.5e8 : kind == HBSchema.K_STAIR ? 4e8 : 2e8) + b[4] * b[5];
                }
                else if (kind == HBSchema.K_WALL)
                {
                    double d = HBRules.WallDistance(t, o, x, y, s);
                    if (d <= t[o + HBSchema.W_THICK] * 0.5 + System.Math.Min(reach, 60) && z <= t[o + HBSchema.W_HEIGHT] + 50) r = 3e8 + d;
                }
                else if (kind == HBSchema.K_FLOOR && y >= t[o + HBSchema.Y0] && y <= t[o + HBSchema.Y1] && z < 100 && x >= HBGeom.FloorEdge(t, o, 0, y) && x <= HBGeom.FloorEdge(t, o, 1, y))
                    r = t[o + HBSchema.FL_TYPE] == HBSchema.FLOOR_VOID ? 6e8 : 7e8;
                if (r < 0) continue;
                int i = n < list.Length ? n : list.Length - 1;
                if (n >= list.Length && rank[i] <= r) continue;
                while (i > 0 && rank[i - 1] > r) { rank[i] = rank[i - 1]; list[i] = list[i - 1]; i--; }
                rank[i] = r; list[i] = t[o];
                if (n < list.Length) n++;
            }
            return n;
        }
    }
}
