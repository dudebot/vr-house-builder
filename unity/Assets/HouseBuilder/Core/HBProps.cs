namespace HouseBuilder
{
    /// What things look like: every piece of furniture, fixture, door, window, stair and device as a short
    /// list of solids in the format of HBGeom, drawn to the record's own width, depth and height.
    ///
    /// A shape is six numbers (kind, type, width, depth, height, extra), so equal pieces can share one mesh.
    /// Its solids are in the piece's own frame: x from back to front (the way it faces), y along its width,
    /// z up from its underside, the middle of the footprint at 0, 0. For a door or window x is the right
    /// hand side of the wall and y runs along the wall; for a stair x runs up the stair.
    /// The furniture itself is in HBFurniture, HBSeats, HBFixtures and HBMachines, doors and windows are in HBOpenings.
    public static class HBProps
    {
        // more shapes, for B_SHAPE. All of them fill the footprint and height of a bar.
        public const int OVAL = 2, SOFT = 3, BALL = 4, TAPER = 5; // upright cylinder, box with soft edges, ball, cone cut off at the top
        public const int SHAPES = 6;

        // more materials, for B_MAT, after those of HBGeom
        public const int P_WOOD = 19, P_WALNUT = 20, P_WHITE = 21, P_STEEL = 22, P_BLACK = 23, P_CHROME = 24, P_FABRIC = 25, P_CUSHION = 26, P_LINEN = 27, P_BLANKET = 28,
            P_CERAMIC = 29, P_WATER = 30, P_STONE = 31, P_CABINET = 32, P_SCREEN = 33, P_GLOW = 34, P_LEAF = 35, P_POT = 36, P_HOT = 37, P_COLD = 38, P_RUG = 39, P_RUG2 = 40,
            P_BRASS = 41, P_TANK = 42, P_TRIM = 43, P_SHADOW = 44, P_SWING = 45, P_BOOK = 46, P_LEAF2 = 47, P_PANEL = 48,
            P_BRICK = 49, P_COPPER = 50, P_FELT = 51, P_LEATHER = 52, P_GREY = 53, P_PAINT = 54, P_DENIM = 55, P_MIRROR = 56;
        public const int MATERIALS = 57; // the palette in the world has room for 64

        // a shape
        public const int S_KIND = 0, S_TYPE = 1, S_W = 2, S_D = 3, S_H = 4, S_EXTRA = 5, SHAPE = 6; // extra: the look of furniture; swing + 4 * look for doors and windows; the steps of a stair
        public const int MAX_PARTS = 160;

        /// Colour of a material as 0xRRGGBB.
        public static int Colour(int mat)
        {
            switch (mat)
            {
                case HBGeom.M_INTERIOR: return 0xF4F0E6;
                case HBGeom.M_EXTERIOR: return 0xC9D3D2;
                case HBGeom.M_FLOOR: return 0xC49A6C;
                case HBGeom.M_STAIR: return 0xEFEAE0;
                case HBGeom.M_GLASS: return 0xA9D8EA;
                case HBGeom.M_DOOR: return 0xF7F4EC;
                case HBGeom.M_ENTRY: return 0xB23A2E;
                case HBGeom.M_FURNITURE: return 0x8AA0A8;
                case HBGeom.M_CABLE: return 0xF2B20D;
                case HBGeom.M_DEVICE: return 0xFFFFFF;
                case HBGeom.M_LIGHT: return 0xFFF2B0;
                case HBGeom.M_PANEL: return 0x7D8890;
                case HBGeom.M_COLD: return 0x2B7BD6;
                case HBGeom.M_HOT: return 0xD6402B;
                case HBGeom.M_DRAIN: return 0x46584E;
                case HBGeom.M_VENT: return 0xC9C6D6;
                case HBGeom.M_STUD: return 0xE3C48F;
                case HBGeom.M_HEADER: return 0xCF9247;
                case HBGeom.M_PLATE: return 0xD6B076;
                case P_WOOD: return 0xB98B56;
                case P_WALNUT: return 0x7A5236;
                case P_WHITE: return 0xF6F7F7;
                case P_STEEL: return 0xB4BCC2;
                case P_BLACK: return 0x24282C;
                case P_CHROME: return 0xDCE4E8;
                case P_FABRIC: return 0x3F7F86;
                case P_CUSHION: return 0xE0A24A;
                case P_LINEN: return 0xFBF7EE;
                case P_BLANKET: return 0x5D7FA8;
                case P_CERAMIC: return 0xFFFFFF;
                case P_WATER: return 0x6FC3DE;
                case P_STONE: return 0x5B6067;
                case P_CABINET: return 0x7FA092;
                case P_SCREEN: return 0x1B2A3A;
                case P_GLOW: return 0xFFE6A6;
                case P_LEAF: return 0x4E9A4B;
                case P_POT: return 0xC4693F;
                case P_HOT: return 0xE0342B;
                case P_COLD: return 0x2B7BE0;
                case P_RUG: return 0xA8483F;
                case P_RUG2: return 0xE9D9B8;
                case P_BRASS: return 0xD0A244;
                case P_TANK: return 0xE4E2DA;
                case P_TRIM: return 0xFFFFFF;
                case P_SHADOW: return 0x3C4248;
                case P_SWING: return 0xF3C94F;
                case P_BOOK: return 0x8E3B46;
                case P_LEAF2: return 0x6DB65A;
                case P_PANEL: return 0xDDD6C6;
                case P_BRICK: return 0xA9583F;
                case P_COPPER: return 0xC27A4A;
                case P_FELT: return 0x2F7D54;
                case P_LEATHER: return 0x8B5A3A;
                case P_GREY: return 0xA3A7AB;
                case P_PAINT: return 0x3C6FA5;
                case P_DENIM: return 0x35506F;
                case P_MIRROR: return 0xC3D5DC;
                default: return 0xFF00FF;
            }
        }

        /// True for a material that shines by itself, so it is drawn without shading.
        public static bool Glows(int mat)
        {
            return mat == P_GLOW || mat == P_HOT || mat == P_COLD || mat == P_SWING || mat == HBGeom.M_LIGHT || mat == HBGeom.M_CABLE || mat == HBGeom.M_COLD || mat == HBGeom.M_HOT;
        }

        /// Furniture that a pipe or a cable of its own leads to.
        public static bool HasServices(int type)
        {
            return type == HBSchema.FU_STOVE || type == HBSchema.FU_FRIDGE || type == HBSchema.FU_SINK || type == HBSchema.FU_TOILET || type == HBSchema.FU_SHOWER || type == HBSchema.FU_BATH
                || type == HBSchema.FU_WATER_HEATER || type == HBSchema.FU_WASHER || type == HBSchema.FU_DRYER || type == HBSchema.FU_DISHWASHER
                || type == HBSchema.FU_RANGE_HOOD || type == HBSchema.FU_FURNACE || type == HBSchema.FU_HEAT_PUMP;
        }

        // ---------------------------------------------------------------- records

        /// The shape of a record, or false when it is a wall, floor, level, cable or pipe, which HBGeom draws.
        public static bool Shape(int[] t, int o, int[] s)
        {
            int kind = t[o + HBSchema.KIND];
            s[S_KIND] = kind; s[S_TYPE] = 0; s[S_EXTRA] = 0;
            if (kind == HBSchema.K_FURNITURE)
            {
                s[S_TYPE] = t[o + HBSchema.U_TYPE]; s[S_W] = t[o + HBSchema.U_W]; s[S_D] = t[o + HBSchema.U_D]; s[S_H] = t[o + HBSchema.U_H];
                s[S_EXTRA] = StyleOf(t, o);
                return true;
            }
            if (kind == HBSchema.K_OPENING)
            {
                int w = HBStore.Find(t, t[o + HBSchema.O_WALL]);
                if (w < 0) return false;
                s[S_TYPE] = t[o + HBSchema.O_TYPE]; s[S_W] = t[o + HBSchema.O_WIDTH]; s[S_D] = t[w + HBSchema.W_THICK]; s[S_H] = t[o + HBSchema.O_HEIGHT];
                s[S_EXTRA] = Swing(t, o, w) + 4 * StyleOf(t, o);
                return true;
            }
            if (kind == HBSchema.K_STAIR)
            {
                s[S_W] = t[o + HBSchema.S_WIDTH]; s[S_D] = t[o + HBSchema.S_RUN]; s[S_H] = HBGeom.StairRise(t, o); s[S_EXTRA] = t[o + HBSchema.S_STEPS];
                return true;
            }
            if (kind == HBSchema.K_ELECTRICAL && t[o + HBSchema.R_TYPE] != HBSchema.EL_CABLE)
            {
                int type = t[o + HBSchema.R_TYPE];
                s[S_TYPE] = type;
                s[S_W] = type == HBSchema.EL_PANEL ? 400 : type == HBSchema.EL_LIGHT ? 380 : 90;
                s[S_D] = type == HBSchema.EL_PANEL ? 60 : type == HBSchema.EL_LIGHT ? 380 : 20;
                s[S_H] = type == HBSchema.EL_PANEL ? 700 : type == HBSchema.EL_LIGHT ? 110 : 130;
                return true;
            }
            return false;
        }

        /// The look a piece of furniture or an opening is drawn with: one out of a newer code becomes the usual one.
        public static int StyleOf(int[] t, int o)
        {
            bool piece = t[o + HBSchema.KIND] == HBSchema.K_FURNITURE;
            int style = t[o + HBSchema.U_STYLE], type = piece ? t[o + HBSchema.U_TYPE] : t[o + HBSchema.O_TYPE]; // O_STYLE is the same field
            return style == 0 ? 0 : HBCatalog.Clamped(style, piece ? HBCatalog.Styles(type) : HBCatalog.OpeningStyles(type));
        }

        /// Height of the underside of a piece of furniture above its floor.
        public static int MountAt(int[] t, int o)
        {
            if (!HBCatalog.Hangs(t[o + HBSchema.U_TYPE], t[o + HBSchema.U_STYLE])) return 0;
            int lv = HBStore.Find(t, t[o + HBSchema.LEVEL]);
            return HBCatalog.MountOf(t[o + HBSchema.U_TYPE], StyleOf(t, o), t[o + HBSchema.U_H], lv < 0 ? 2440 : t[lv + HBSchema.LV_HEIGHT]);
        }

        /// Hinge end (bit 0) and the side a door opens to (bit 1: the right of the wall's direction).
        /// An outside door whose layout does not say opens inwards. For a window that stands out of the wall or opens,
        /// bit 1 says that outdoors is on the left.
        public static int Swing(int[] t, int o, int w)
        {
            int type = t[o + HBSchema.O_TYPE], look = t[o + HBSchema.O_STYLE];
            if (type == HBSchema.OP_PASSAGE) return 0;
            if (type == HBSchema.OP_WINDOW) return (look == HBCatalog.W_CASEMENT || look == HBCatalog.W_AWNING || look == HBCatalog.W_BAY) && Outside(t, w) < 0 ? 2 : 0;
            int e = t[o + HBSchema.O_HINGE] & 3;
            if (t[w + HBSchema.W_ROLE] != HBSchema.ROLE_EXTERIOR || e > 1) return e;
            return Outside(t, w) < 0 ? e + 2 : e;
        }

        /// Which side of a wall is outdoors: 1 its right hand side, -1 its left, 0 neither or both.
        public static int Outside(int[] t, int w)
        {
            double len = HBStore.WallLength(t, w);
            if (len < 1) return 0;
            double ux = (t[w + HBSchema.X1] - t[w + HBSchema.X0]) / len, uy = (t[w + HBSchema.Y1] - t[w + HBSchema.Y0]) / len;
            double mx = (t[w + HBSchema.X0] + t[w + HBSchema.X1]) * 0.5, my = (t[w + HBSchema.Y0] + t[w + HBSchema.Y1]) * 0.5, off = t[w + HBSchema.W_THICK] * 0.5 + 300;
            bool right = Indoors(t, t[w + HBSchema.LEVEL], mx + uy * off, my - ux * off), left = Indoors(t, t[w + HBSchema.LEVEL], mx - uy * off, my + ux * off);
            if (right == left) return 0;
            return right ? -1 : 1;
        }

        // over a floor, with a hole in it or not
        static bool Indoors(int[] t, int level, double x, double y)
        {
            int end = HBStore.At(t[HBSchema.COUNT]);
            for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
            {
                if (t[o + HBSchema.KIND] != HBSchema.K_FLOOR || t[o + HBSchema.LEVEL] != level) continue;
                if (y >= t[o + HBSchema.Y0] && y <= t[o + HBSchema.Y1] && x >= HBGeom.FloorEdge(t, o, 0, y) && x <= HBGeom.FloorEdge(t, o, 1, y)) return true;
            }
            return false;
        }

        /// Where the shape stands: x, y, z of its origin in mm, then the unit vector of its own x axis.
        public static void Pose(int[] t, int o, double[] p)
        {
            int kind = t[o + HBSchema.KIND], z = HBGeom.Elevation(t, t[o + HBSchema.LEVEL]);
            p[0] = t[o + HBSchema.X0]; p[1] = t[o + HBSchema.Y0]; p[2] = z; p[3] = 1; p[4] = 0;
            if (kind == HBSchema.K_FURNITURE)
            {
                p[3] = HBStore.Cos(t[o + HBSchema.U_ROT]); p[4] = HBStore.Sin(t[o + HBSchema.U_ROT]);
                p[2] = z + MountAt(t, o);
            }
            else if (kind == HBSchema.K_STAIR)
            {
                p[3] = HBStore.Cos(t[o + HBSchema.S_DIR]); p[4] = HBStore.Sin(t[o + HBSchema.S_DIR]);
                p[0] = p[0] + p[3] * t[o + HBSchema.S_RUN] * 0.5; p[1] = p[1] + p[4] * t[o + HBSchema.S_RUN] * 0.5;
            }
            else if (kind == HBSchema.K_OPENING)
            {
                int w = HBStore.Find(t, t[o + HBSchema.O_WALL]);
                if (w < 0) return;
                double len = HBStore.WallLength(t, w), at = t[o + HBSchema.O_OFFSET] + t[o + HBSchema.O_WIDTH] * 0.5;
                double ux = (t[w + HBSchema.X1] - t[w + HBSchema.X0]) / len, uy = (t[w + HBSchema.Y1] - t[w + HBSchema.Y0]) / len;
                p[0] = t[w + HBSchema.X0] + ux * at; p[1] = t[w + HBSchema.Y0] + uy * at; p[2] = z + t[o + HBSchema.O_SILL];
                p[3] = uy; p[4] = -ux;
            }
            else if (kind == HBSchema.K_ELECTRICAL)
            {
                int type = t[o + HBSchema.R_TYPE];
                double half = type == HBSchema.EL_PANEL ? 30 : 10;
                p[2] = z + t[o + HBSchema.R_Z0] - (type == HBSchema.EL_PANEL ? 350 : type == HBSchema.EL_LIGHT ? 80 : 65);
                if (type == HBSchema.EL_LIGHT) return;
                double dx = p[0] - t[o + HBSchema.R_X1], dy = p[1] - t[o + HBSchema.R_Y1], d = System.Math.Sqrt(dx * dx + dy * dy);
                if (d < 1) { OnWall(t, t[o + HBSchema.LEVEL], p, half); return; }
                // the second point is where the cable arrives inside the wall
                p[3] = dx / d; p[4] = dy / d;
                p[0] = p[0] + p[3] * half; p[1] = p[1] + p[4] * half;
            }
        }

        // Moves a device onto the face of the nearest wall, on the side it is on, and turns it to the room.
        static void OnWall(int[] t, int level, double[] p, double half)
        {
            int end = HBStore.At(t[HBSchema.COUNT]), best = -1;
            double[] s = new double[1];
            double reach = 400, along = 0;
            for (int w = HBSchema.HEADER; w < end; w += HBSchema.STRIDE)
            {
                if (t[w + HBSchema.KIND] != HBSchema.K_WALL || t[w + HBSchema.LEVEL] != level) continue;
                double d = HBRules.WallDistance(t, w, p[0], p[1], s);
                if (d < reach) { reach = d; best = w; along = s[0]; }
            }
            if (best < 0) return;
            double len = HBStore.WallLength(t, best);
            double ux = (t[best + HBSchema.X1] - t[best + HBSchema.X0]) / len, uy = (t[best + HBSchema.Y1] - t[best + HBSchema.Y0]) / len;
            // side > 0: on the right of the wall. Right on the centre line it looks indoors.
            double side = (p[0] - t[best + HBSchema.X0]) * uy - (p[1] - t[best + HBSchema.Y0]) * ux;
            bool right = side > 0.5 || (side > -0.5 && Outside(t, best) <= 0);
            double k = right ? 1 : -1, off = t[best + HBSchema.W_THICK] * 0.5 + half;
            p[3] = uy * k; p[4] = -ux * k;
            p[0] = t[best + HBSchema.X0] + ux * along + p[3] * off; p[1] = t[best + HBSchema.Y0] + uy * along + p[4] * off;
        }

        /// Solids of one record in the house's own coordinates, details and all, after the first n.
        /// Walls, floors, cables and pipes come from HBGeom. Returns the new count.
        public static int RecordParts(int[] t, int o, int[] b, int n)
        {
            int[] s = new int[SHAPE];
            if (!Shape(t, o, s)) return WithoutOpenings(b, n, HBGeom.RecordBoxes(t, o, b, n));
            double[] p = new double[5];
            Pose(t, o, p);
            int[] q = new int[MAX_PARTS * HBGeom.BSTRIDE];
            int count = Parts(s, q), z = HBGrid.Round(p[2]);
            for (int i = 0; i < count; i++)
            {
                int a = i * HBGeom.BSTRIDE, d = n * HBGeom.BSTRIDE;
                if (d + HBGeom.BSTRIDE > b.Length) return n;
                b[d + HBGeom.B_SHAPE] = q[a + HBGeom.B_SHAPE]; b[d + HBGeom.B_KIND] = s[S_KIND]; b[d + HBGeom.B_ID] = t[o];
                b[d + HBGeom.B_X0] = HBGrid.Round(p[0] + q[a + HBGeom.B_X0] * p[3] - q[a + HBGeom.B_Y0] * p[4]);
                b[d + HBGeom.B_Y0] = HBGrid.Round(p[1] + q[a + HBGeom.B_X0] * p[4] + q[a + HBGeom.B_Y0] * p[3]);
                b[d + HBGeom.B_Z0] = z + q[a + HBGeom.B_Z0];
                b[d + HBGeom.B_X1] = HBGrid.Round(p[0] + q[a + HBGeom.B_X1] * p[3] - q[a + HBGeom.B_Y1] * p[4]);
                b[d + HBGeom.B_Y1] = HBGrid.Round(p[1] + q[a + HBGeom.B_X1] * p[4] + q[a + HBGeom.B_Y1] * p[3]);
                b[d + HBGeom.B_Z1] = z + q[a + HBGeom.B_Z1];
                b[d + HBGeom.B_WIDTH] = q[a + HBGeom.B_WIDTH]; b[d + HBGeom.B_MAT] = q[a + HBGeom.B_MAT];
                n++;
            }
            return n;
        }

        /// HBGeom gives a wall plain boxes for its doors and windows too. Drops those between from and n,
        /// because an opening has a shape of its own here. Returns the new count.
        public static int WithoutOpenings(int[] b, int from, int n)
        {
            int m = from;
            for (int i = from; i < n; i++)
            {
                if (b[i * HBGeom.BSTRIDE + HBGeom.B_KIND] == HBSchema.K_OPENING) continue;
                if (i != m) System.Array.Copy(b, i * HBGeom.BSTRIDE, b, m * HBGeom.BSTRIDE, HBGeom.BSTRIDE);
                m++;
            }
            return m;
        }

        /// One plain solid round a whole record, for outlines: the length of a wall with its openings, the
        /// rectangle of a floor or hole, a run of pipe, the block of anything else. Returns the new count.
        public static int Envelope(int[] t, int o, int[] b, int n)
        {
            int kind = t[o + HBSchema.KIND], p = n * HBGeom.BSTRIDE, z = HBGeom.Elevation(t, t[o + HBSchema.LEVEL]);
            if (kind == HBSchema.K_LEVEL || p + HBGeom.BSTRIDE > b.Length) return n;
            int[] s = new int[SHAPE];
            if (Shape(t, o, s))
            {
                double[] q = new double[5];
                Pose(t, o, q);
                double half = s[S_D] * 0.5;
                n = Slab(b, n, 0, q[0] - q[3] * half, q[1] - q[4] * half, HBGrid.Round(q[2]), q[0] + q[3] * half, q[1] + q[4] * half, HBGrid.Round(q[2]) + s[S_H], s[S_W]);
            }
            else if (kind == HBSchema.K_WALL)
                n = Slab(b, n, 0, t[o + HBSchema.X0], t[o + HBSchema.Y0], z, t[o + HBSchema.X1], t[o + HBSchema.Y1], z + t[o + HBSchema.W_HEIGHT], t[o + HBSchema.W_THICK]);
            else if (kind == HBSchema.K_FLOOR)
                n = Box(b, n, HBGeom.BAR, 0, t[o + HBSchema.X0], t[o + HBSchema.Y0], z - 20, t[o + HBSchema.X1], t[o + HBSchema.Y1], z + 10);
            else
                n = HBGeom.RecordBoxes(t, o, b, n);
            if (n * HBGeom.BSTRIDE > p) { b[p + HBGeom.B_KIND] = kind; b[p + HBGeom.B_ID] = t[o]; }
            return n;
        }

        /// Solids of a shape in its own frame. Returns how many.
        public static int Parts(int[] s, int[] b)
        {
            int kind = s[S_KIND];
            if (kind == HBSchema.K_OPENING) return HBOpenings.Parts(s, b);
            if (kind == HBSchema.K_STAIR) return Stair(s, b);
            if (kind == HBSchema.K_ELECTRICAL) return Device(s, b);
            return HBFurniture.Parts(s[S_TYPE], s[S_EXTRA], s[S_W], s[S_D], s[S_H], b);
        }

        // ---------------------------------------------------------------- building blocks

        /// Fills the block from (x0, y0, z0) to (x1, y1, z1) with a shape.
        public static int Box(int[] b, int n, int shape, int mat, int x0, int y0, int z0, int x1, int y1, int z1)
        {
            int p = n * HBGeom.BSTRIDE;
            if (p + HBGeom.BSTRIDE > b.Length || x1 <= x0 || y1 <= y0 || z1 <= z0) return n;
            b[p] = shape; b[p + 1] = 0; b[p + 2] = 0;
            b[p + 3] = x0; b[p + 4] = HBGrid.Round((y0 + y1) * 0.5); b[p + 5] = z0;
            b[p + 6] = x1; b[p + 7] = b[p + 4]; b[p + 8] = z1;
            b[p + 9] = y1 - y0; b[p + 10] = mat;
            return n + 1;
        }

        /// A block and its mirror image on the other side of the middle line (y = 0).
        public static int Twin(int[] b, int n, int shape, int mat, int x0, int y0, int z0, int x1, int y1, int z1)
        {
            n = Box(b, n, shape, mat, x0, y0, z0, x1, y1, z1);
            return Box(b, n, shape, mat, x0, -y1, z0, x1, -y0, z1);
        }

        public static int Rod(int[] b, int n, int mat, int x0, int y0, int z0, int x1, int y1, int z1, int thick)
        {
            int p = n * HBGeom.BSTRIDE;
            if (p + HBGeom.BSTRIDE > b.Length) return n;
            b[p] = HBGeom.ROD; b[p + 1] = 0; b[p + 2] = 0;
            b[p + 3] = x0; b[p + 4] = y0; b[p + 5] = z0; b[p + 6] = x1; b[p + 7] = y1; b[p + 8] = z1;
            b[p + 9] = thick; b[p + 10] = mat;
            return n + 1;
        }

        // Upright board between two plan points, for things that stand at an angle.
        public static int Slab(int[] b, int n, int mat, double x0, double y0, int z0, double x1, double y1, int z1, int width)
        {
            int p = n * HBGeom.BSTRIDE;
            if (p + HBGeom.BSTRIDE > b.Length) return n;
            b[p] = HBGeom.BAR; b[p + 1] = 0; b[p + 2] = 0;
            b[p + 3] = HBGrid.Round(x0); b[p + 4] = HBGrid.Round(y0); b[p + 5] = z0;
            b[p + 6] = HBGrid.Round(x1); b[p + 7] = HBGrid.Round(y1); b[p + 8] = z1;
            b[p + 9] = width; b[p + 10] = mat;
            return n + 1;
        }

        // ---------------------------------------------------------------- devices, stairs

        static int Device(int[] s, int[] b)
        {
            int W = s[S_W] / 2, D = s[S_D] / 2, h = s[S_H], type = s[S_TYPE], n = 0;
            if (type == HBSchema.EL_OUTLET)
            {
                n = Box(b, n, HBGeom.BAR, P_WHITE, -D, -W, 0, D - 6, W, h);
                for (int i = 0; i < 2; i++)
                {
                    int z = h * (i == 0 ? 27 : 73) / 100;
                    n = Box(b, n, HBGeom.BAR, P_PANEL, D - 10, -28, z - 25, D - 2, 28, z + 25);
                    n = Box(b, n, HBGeom.BAR, P_BLACK, D - 8, -17, z - 6, D, -8, z + 17);
                    n = Box(b, n, HBGeom.BAR, P_BLACK, D - 8, 8, z - 6, D, 17, z + 17);
                    n = Box(b, n, HBGeom.BAR, P_BLACK, D - 8, -6, z - 19, D, 6, z - 9);
                }
                return n;
            }
            if (type == HBSchema.EL_SWITCH)
            {
                n = Box(b, n, HBGeom.BAR, P_WHITE, -D, -W, 0, D - 6, W, h);
                n = Box(b, n, HBGeom.BAR, P_SHADOW, D - 10, -23, h * 24 / 100, D - 4, 23, h * 76 / 100);
                n = Box(b, n, HBGeom.BAR, P_WHITE, D - 10, -18, h * 27 / 100, D + 2, 18, h * 50 / 100);
                return Box(b, n, HBGeom.BAR, P_PANEL, D - 10, -18, h * 50 / 100, D + 10, 18, h * 73 / 100);
            }
            if (type == HBSchema.EL_LIGHT)
            {
                n = Box(b, n, OVAL, P_BRASS, -D, -W, h - 40, D, W, h - 10);
                n = Box(b, n, OVAL, P_WHITE, -60, -60, h - 15, 60, 60, h + 40); // reaches the ceiling above it
                return Box(b, n, BALL, P_GLOW, -D + 25, -W + 25, 0, D - 25, W - 25, h * 130 / 100);
            }
            // breaker panel: grey door with a latch, two columns of breakers behind a window, a yellow warning
            n = Box(b, n, HBGeom.BAR, HBGeom.M_PANEL, -D, -W, 0, D - 12, W, h);
            n = Box(b, n, HBGeom.BAR, P_STEEL, D - 14, -W + 25, 25, D, W - 25, h - 25);
            n = Box(b, n, HBGeom.BAR, P_SHADOW, D - 4, -W + 95, h * 26 / 100, D + 4, W - 95, h * 78 / 100);
            for (int i = 0; i < 6; i++)
            {
                int z = h * 29 / 100 + (h * 47 / 100) * i / 6;
                n = Box(b, n, HBGeom.BAR, i == 5 ? P_HOT : P_WHITE, D, -78, z, D + 12, -8, z + h * 5 / 100);
                n = Box(b, n, HBGeom.BAR, P_WHITE, D, 8, z, D + 12, 78, z + h * 5 / 100);
            }
            n = Box(b, n, HBGeom.BAR, P_SWING, D - 4, -W + 95, h * 83 / 100, D + 4, W - 95, h * 91 / 100);
            n = Box(b, n, HBGeom.BAR, P_BLACK, D - 4, -12, h * 84 / 100, D + 6, 12, h * 90 / 100);
            return Rod(b, n, P_BLACK, D + 10, W - 55, h * 44 / 100, D + 10, W - 55, h * 56 / 100, 22);
        }

        // White risers, wooden treads, a banister on each side.
        static int Stair(int[] s, int[] b)
        {
            int W = s[S_W] / 2, run = s[S_D], rise = s[S_H], steps = s[S_EXTRA], n = 0;
            int treads = steps - 1; // the top riser lands on the floor above
            if (treads < 1) return 0;
            for (int i = 0; i < treads; i++)
            {
                int x0 = -run / 2 + run * i / treads, x1 = -run / 2 + run * (i + 1) / treads, top = rise * (i + 1) / steps, mid = (x0 + x1) / 2;
                n = Box(b, n, HBGeom.BAR, HBGeom.M_STAIR, x0, -W + 12, top - 240 < 0 ? 0 : top - 240, x1, W - 12, top - 32);
                n = Box(b, n, HBGeom.BAR, P_WALNUT, x0 - 28, -W, top - 34, x1, W, top);
                n = Rod(b, n, P_TRIM, mid, -W + 45, top - 5, mid, -W + 45, top + 860, 28);
                n = Rod(b, n, P_TRIM, mid, W - 45, top - 5, mid, W - 45, top + 860, 28);
            }
            int first = rise / steps, last = rise * treads / steps, a = -run / 2 + run / treads / 2, e = run / 2 - run / treads / 2;
            for (int k = -1; k <= 1; k += 2)
            {
                int y = k * (W - 45);
                n = Rod(b, n, P_WALNUT, a - 40, y, first + 845, e + 40, y, last + 885, 58);
                n = Box(b, n, HBGeom.BAR, P_WALNUT, a - 45, y - 42, 0, a + 40, y + 42, first + 960);
                n = Box(b, n, BALL, P_WALNUT, a - 55, y - 52, first + 940, a + 50, y + 52, first + 1050);
                n = Box(b, n, HBGeom.BAR, P_WALNUT, e - 40, y - 42, last - 100, e + 45, y + 42, last + 1000);
            }
            return n;
        }
    }
}
