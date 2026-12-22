namespace HouseBuilder
{
    /// Stud framing for one wall, cut into panels. Typical US light framing used as a drawing convention:
    /// NOT ENGINEERED. Header sizes are placeholders by width, nothing here knows about loads.
    public static class HBFrame
    {
        public const int PLY = 38;            // 2x lumber is 38 mm thick
        public const int SPACING = 406;       // 16 inches on centre
        public const int MAX_PANEL = 3658;    // 12 ft
        public const int MIN_PANEL = 610;     // no slivers

        public const int R_BOTTOM = 0, R_TOP = 1, R_CAP = 2, R_STUD = 3, R_END = 4, R_KING = 5, R_JACK = 6, R_HEADER = 7, R_SILL = 8, R_CRIPPLE = 9, R_BACKER = 10, R_FLAT = 11;

        // a member: panel number, role, position along the wall, bottom height, length, 0 upright or 1 lying,
        // size along the wall (upright) or up (lying), depth through the wall, opening id or 0, pieces side by side
        public const int MSTRIDE = 10, M_PANEL = 0, M_ROLE = 1, M_X = 2, M_Z = 3, M_LEN = 4, M_LYING = 5, M_FACE = 6, M_DEPTH = 7, M_OPENING = 8, M_PLIES = 9;

        // info[]: how the wall was cut
        public const int I_START = 0, I_END = 1, I_PANELS = 2, I_DEPTH = 3, I_STUD = 4, I_PROBLEM = 5, I_SEAMS = 8, INFO = 40;
        public const int P_NONE = 0, P_HEADROOM = 1, P_ANGLE = 2, P_CROWDED = 4, P_LONG = 8, P_SHIM = 16;

        public static string RoleName(int role)
        {
            switch (role)
            {
                case R_BOTTOM: return "bottom plate";
                case R_TOP: return "top plate";
                case R_CAP: return "cap plate";
                case R_STUD: return "stud";
                case R_END: return "end stud";
                case R_KING: return "king stud";
                case R_JACK: return "jack stud";
                case R_HEADER: return "header";
                case R_SILL: return "sill";
                case R_CRIPPLE: return "cripple";
                case R_BACKER: return "backer";
                case R_FLAT: return "header plate";
                default: return "";
            }
        }

        /// Lumber depth for a finished wall thickness: 2x6 from 150 mm, else 2x4.
        public static int Depth(int thickness) { return thickness >= 150 ? 140 : 89; }

        /// Placeholder header depth by opening width.
        public static int HeaderDepth(int width) { return width <= 1200 ? 140 : width <= 1800 ? 184 : width <= 2400 ? 235 : 286; }

        /// Id of the wall that carries straight on from this end of wall o, or 0.
        static int CarriesOn(int[] t, int o, int px, int py)
        {
            double len = HBStore.WallLength(t, o);
            double ux = (t[o + HBSchema.X1] - t[o + HBSchema.X0]) / len, uy = (t[o + HBSchema.Y1] - t[o + HBSchema.Y0]) / len;
            int end = HBStore.At(t[HBSchema.COUNT]);
            for (int w = HBSchema.HEADER; w < end; w += HBSchema.STRIDE)
            {
                if (w == o || t[w + HBSchema.KIND] != HBSchema.K_WALL || t[w + HBSchema.LEVEL] != t[o + HBSchema.LEVEL]) continue;
                double wl = HBStore.WallLength(t, w);
                double sin = (ux * (t[w + HBSchema.Y1] - t[w + HBSchema.Y0]) - uy * (t[w + HBSchema.X1] - t[w + HBSchema.X0])) / wl;
                if (sin > 0.05 || sin < -0.05) continue;
                for (int e = 0; e < 2; e++)
                {
                    int dx = t[w + (e == 0 ? HBSchema.X0 : HBSchema.X1)] - px, dy = t[w + (e == 0 ? HBSchema.Y0 : HBSchema.Y1)] - py;
                    if (dx <= 10 && dx >= -10 && dy <= 10 && dy >= -10) return t[w]; // no squares: they overflow across a big plot
                }
            }
            return 0;
        }

        /// How far this end of the wall runs past its end point: plus where it runs through a corner, minus
        /// where it stops against another wall, 0 for a free end or a straight joint. At a corner the wall
        /// with the lower id runs through. Two walls in one line count as one run, and win from a single wall.
        public static int EndShift(int[] t, int o, int which, int[] info)
        {
            int px = t[o + (which == 0 ? HBSchema.X0 : HBSchema.X1)], py = t[o + (which == 0 ? HBSchema.Y0 : HBSchema.Y1)];
            double len = HBStore.WallLength(t, o), way = which == 0 ? -1 : 1;
            // unit vector pointing out of this end
            double vx = way * (t[o + HBSchema.X1] - t[o + HBSchema.X0]) / len, vy = way * (t[o + HBSchema.Y1] - t[o + HBSchema.Y0]) / len;
            int end = HBStore.At(t[HBSchema.COUNT]), shift = 0;
            int partner = CarriesOn(t, o, px, py);
            int rank = partner > 0 ? System.Math.Min(partner, t[o]) : t[o];
            double[] s = new double[1];
            bool cut = false;
            for (int w = HBSchema.HEADER; w < end; w += HBSchema.STRIDE)
            {
                if (w == o || t[w + HBSchema.KIND] != HBSchema.K_WALL || t[w + HBSchema.LEVEL] != t[o + HBSchema.LEVEL]) continue;
                double wl = HBStore.WallLength(t, w);
                double wx = (t[w + HBSchema.X1] - t[w + HBSchema.X0]) / wl, wy = (t[w + HBSchema.Y1] - t[w + HBSchema.Y0]) / wl;
                double sin = vx * wy - vy * wx;
                if (sin < 0.05 && sin > -0.05) continue; // carries straight on
                if (HBRules.WallDistance(t, w, px, py, s) > Depth(t[w + HBSchema.W_THICK]) * 0.5 + 1) continue;
                double steep = System.Math.Abs(sin);
                if (steep < 0.99) info[I_PROBLEM] = info[I_PROBLEM] | P_ANGLE;
                // from this end point on to the other wall's centre line; not 0 when the ends do not quite meet
                double ahead = ((t[w + HBSchema.X0] - px) * wy - (t[w + HBSchema.Y0] - py) * wx) / sin;
                double half = Depth(t[w + HBSchema.W_THICK]) * 0.5 / steep;
                bool through = false;
                if (s[0] < 60 || s[0] > wl - 60)
                {
                    int e = s[0] < 60 ? 0 : 1;
                    int other = CarriesOn(t, w, t[w + (e == 0 ? HBSchema.X0 : HBSchema.X1)], t[w + (e == 0 ? HBSchema.Y0 : HBSchema.Y1)]);
                    if (partner > 0) through = other == 0 || rank < System.Math.Min(other, t[w]);
                    else through = other == 0 && t[o] < t[w];
                }
                if (through)
                {
                    if (!cut && partner == 0) shift = System.Math.Max(shift, HBGrid.Round(ahead + half));
                    continue; // of two walls in line, each simply runs up to the other
                }
                int back = HBGrid.Round(ahead - half);
                shift = cut ? System.Math.Min(shift, back) : back;
                cut = true;
            }
            return shift;
        }

        static int Emit(int[] m, int n, int panel, int role, int x, int z, int len, int lying, int face, int depth, int opening, int plies)
        {
            int p = n * MSTRIDE;
            if (p + MSTRIDE > m.Length || len < 10) return n;
            m[p] = panel; m[p + 1] = role; m[p + 2] = x; m[p + 3] = z; m[p + 4] = len; m[p + 5] = lying; m[p + 6] = face; m[p + 7] = depth; m[p + 8] = opening; m[p + 9] = plies;
            return n + 1;
        }

        /// Frames the wall at offset o. Positions run along the wall in mm from its first point.
        /// Panel k spans info[I_SEAMS + k] to info[I_SEAMS + k + 1]. Returns the number of members.
        public static int FrameWall(int[] t, int o, int[] m, int[] info)
        {
            for (int i = 0; i < INFO; i++) info[i] = 0;
            int height = t[o + HBSchema.W_HEIGHT], depth = Depth(t[o + HBSchema.W_THICK]);
            int start = -EndShift(t, o, 0, info);
            int stop = HBGrid.Round(HBStore.WallLength(t, o)) + EndShift(t, o, 1, info);
            int stud = height - 3 * PLY, under = height - 2 * PLY; // underside of the top plates
            info[I_START] = start; info[I_END] = stop; info[I_DEPTH] = depth; info[I_STUD] = stud;

            int[] ops = new int[HBSchema.MAX_OPENINGS];
            int count = HBGeom.WallOpenings(t, t[o], ops);
            int panels = Seams(t, ops, count, start, stop, info);
            info[I_PANELS] = panels;

            // what stands along the wall already: pairs from, to
            int[] taken = new int[400];
            int used = 0, n = 0;

            for (int k = 0; k < panels; k++)
            {
                int a = info[I_SEAMS + k], b = info[I_SEAMS + k + 1];
                n = Emit(m, n, k, R_TOP, a, under, b - a, 1, PLY, depth, 0, 1);
                n = Emit(m, n, k, R_END, a, PLY, stud, 0, PLY, depth, 0, 1);
                n = Emit(m, n, k, R_END, b - PLY, PLY, stud, 0, PLY, depth, 0, 1);
                used = Take(taken, used, a, a + PLY);
                used = Take(taken, used, b - PLY, b);
                // the bottom plate stops at doorways
                int from = a;
                for (int i = 0; i < count; i++)
                {
                    int p = ops[i], x = t[p + HBSchema.O_OFFSET], w = t[p + HBSchema.O_WIDTH];
                    if (t[p + HBSchema.O_SILL] > 0 || x < a || x + w > b) continue;
                    n = Emit(m, n, k, R_BOTTOM, from, 0, x - from, 1, PLY, depth, 0, 1);
                    from = x + w;
                }
                n = Emit(m, n, k, R_BOTTOM, from, 0, b - from, 1, PLY, depth, 0, 1);
            }
            // the cap plate ties the panels together: its joints sit one plate run away from the seams
            int cap = start;
            while (cap < stop)
            {
                int to = stop - cap <= MAX_PANEL ? stop : cap + MAX_PANEL;
                for (int k = 1; k < panels; k++) if (System.Math.Abs(info[I_SEAMS + k] - to) < 610 && to != stop) to = info[I_SEAMS + k] - 610;
                n = Emit(m, n, PanelAt(info, cap), R_CAP, cap, height - PLY, to - cap, 1, PLY, depth, 0, 1);
                cap = to;
            }

            for (int i = 0; i < count; i++)
            {
                int p = ops[i], id = t[p], x = t[p + HBSchema.O_OFFSET], w = t[p + HBSchema.O_WIDTH];
                int sill = t[p + HBSchema.O_SILL], head = sill + t[p + HBSchema.O_HEIGHT], k = PanelAt(info, x + w / 2);
                int hd = HeaderDepth(w), room = under - head;
                if (x - 2 * PLY < info[I_SEAMS + k] || x + w + 2 * PLY > info[I_SEAMS + k + 1]) info[I_PROBLEM] = info[I_PROBLEM] | P_CROWDED;
                if (room < 89) { info[I_PROBLEM] = info[I_PROBLEM] | P_HEADROOM; hd = room; }
                else if (room < hd) { info[I_PROBLEM] = info[I_PROBLEM] | P_HEADROOM; hd = 89; }
                n = Upright(m, n, taken, used, k, R_KING, x - 2 * PLY, PLY, stud, depth, id);
                n = Upright(m, n, taken, used, k, R_KING, x + w + PLY, PLY, stud, depth, id);
                used = Take(taken, used, x - 2 * PLY, x + w + 2 * PLY);
                n = Emit(m, n, k, R_JACK, x - PLY, PLY, head - PLY, 0, PLY, depth, id, 1);
                n = Emit(m, n, k, R_JACK, x + w, PLY, head - PLY, 0, PLY, depth, id, 1);
                if (hd >= 10) n = Emit(m, n, k, R_HEADER, x - PLY, head, w + 2 * PLY, 1, hd, depth, id, depth > 100 ? 3 : 2);
                int above = head + hd;
                bool plate = under - above >= 2 * PLY + 75; // room for cripples worth cutting
                if (plate) { n = Emit(m, n, k, R_FLAT, x - PLY, above, w + 2 * PLY, 1, PLY, depth, id, 1); above += PLY; }
                else while (under - above >= PLY) { n = Emit(m, n, k, R_FLAT, x - PLY, above, w + 2 * PLY, 1, PLY, depth, id, 1); above += PLY; } // pack it solid
                if (!plate && under > above) info[I_PROBLEM] = info[I_PROBLEM] | P_SHIM;
                bool below = sill > 2 * PLY + 10;
                if (below) n = Emit(m, n, k, R_SILL, x, sill - PLY, w, 1, PLY, depth, id, 1);
                // cripples keep the stud layout above and below the opening
                for (int s = Layout(start, x - PLY); s < x + w; s += SPACING)
                {
                    if (plate && s >= x) n = Emit(m, n, k, R_CRIPPLE, s, above, under - above, 0, PLY, depth, id, 1);
                    if (below && s >= x + PLY && s + 2 * PLY <= x + w) n = Emit(m, n, k, R_CRIPPLE, s, PLY, sill - 2 * PLY, 0, PLY, depth, id, 1);
                }
                if (below)
                {
                    n = Emit(m, n, k, R_CRIPPLE, x, PLY, sill - 2 * PLY, 0, PLY, depth, id, 1);
                    n = Emit(m, n, k, R_CRIPPLE, x + w - PLY, PLY, sill - 2 * PLY, 0, PLY, depth, id, 1);
                }
            }

            for (int s = Layout(start, start); s + PLY <= stop; s += SPACING)
            {
                int at = s;
                // Something stands partly in the way: go right beside it, so no bay grows past the spacing.
                for (int i = 0; i < used; i++)
                {
                    int a = taken[i * 2], b = taken[i * 2 + 1];
                    if (s >= b || a >= s + PLY) continue;
                    if (s < a) at = a - PLY; else if (s + PLY > b) at = b;
                    if (at != s) break;
                }
                if (at < start || at + PLY > stop || !Free(taken, used, at, at + PLY)) continue;
                n = Emit(m, n, PanelAt(info, at + PLY / 2), R_STUD, at, PLY, stud, 0, PLY, depth, 0, 1);
                used = Take(taken, used, at, at + PLY);
            }
            return Backers(t, o, m, n, info, taken, used, stud, depth);
        }

        // First stud position at or after x that is on the layout. Studs are centred on multiples of SPACING.
        static int Layout(int start, int x)
        {
            int s = start + SPACING - PLY / 2;
            while (s < x) s += SPACING;
            return s;
        }

        static int Take(int[] taken, int used, int a, int b)
        {
            if (used * 2 + 1 >= taken.Length) return used;
            taken[used * 2] = a; taken[used * 2 + 1] = b;
            return used + 1;
        }

        static bool Free(int[] taken, int used, int a, int b)
        {
            for (int i = 0; i < used; i++) if (a < taken[i * 2 + 1] && taken[i * 2] < b) return false;
            return true;
        }

        // A king stud that would land on a panel's end stud is that end stud.
        static int Upright(int[] m, int n, int[] taken, int used, int panel, int role, int x, int z, int len, int depth, int opening)
        {
            if (!Free(taken, used, x, x + PLY)) return n;
            return Emit(m, n, panel, role, x, z, len, 0, PLY, depth, opening, 1);
        }

        static int PanelAt(int[] info, int x)
        {
            int k = 0;
            while (k < info[I_PANELS] - 1 && x >= info[I_SEAMS + k + 1]) k++;
            return k;
        }

        // Nailing for a wall that butts into the middle of this one: a stud each side of its lumber.
        static int Backers(int[] t, int o, int[] m, int n, int[] info, int[] taken, int used, int stud, int depth)
        {
            int end = HBStore.At(t[HBSchema.COUNT]);
            double len = HBStore.WallLength(t, o);
            double[] s = new double[1];
            for (int w = HBSchema.HEADER; w < end; w += HBSchema.STRIDE)
            {
                if (w == o || t[w + HBSchema.KIND] != HBSchema.K_WALL || t[w + HBSchema.LEVEL] != t[o + HBSchema.LEVEL]) continue;
                for (int e = 0; e < 2; e++)
                {
                    double d = HBRules.WallDistance(t, o, t[w + (e == 0 ? HBSchema.X0 : HBSchema.X1)], t[w + (e == 0 ? HBSchema.Y0 : HBSchema.Y1)], s);
                    if (d > depth * 0.5 + 1 || s[0] < 60 || s[0] > len - 60) continue;
                    int half = Depth(t[w + HBSchema.W_THICK]) / 2;
                    for (int side = 0; side < 2; side++)
                    {
                        int x = HBGrid.Round(s[0]) + (side == 0 ? -half - PLY / 2 : half - PLY / 2);
                        if (x < info[I_START] || x + PLY > info[I_END] || !Free(taken, used, x, x + PLY)) continue;
                        n = Emit(m, n, PanelAt(info, x + PLY / 2), R_BACKER, x, PLY, stud, 0, PLY, depth, 0, 1);
                        used = Take(taken, used, x, x + PLY);
                    }
                }
            }
            return n;
        }

        // Cuts the wall into panels of at most MAX_PANEL without cutting through an opening's framing.
        static int Seams(int[] t, int[] ops, int count, int start, int stop, int[] info)
        {
            int k = 0, a = start;
            info[I_SEAMS] = start;
            while (stop - a > MAX_PANEL && k < INFO - I_SEAMS - 2)
            {
                int b = a + MAX_PANEL;
                if (stop - b < MIN_PANEL) b = stop - MIN_PANEL;
                // from the last opening back: move the seam to the near side of any framing it would cut
                for (int i = count - 1; i >= 0; i--)
                {
                    int x = t[ops[i] + HBSchema.O_OFFSET] - 3 * PLY, y = t[ops[i] + HBSchema.O_OFFSET] + t[ops[i] + HBSchema.O_WIDTH] + 3 * PLY;
                    if (b > x && b < y) b = x;
                }
                if (b - a < MIN_PANEL)
                {
                    // no room before the opening: run past it instead and accept a long panel
                    b = a + MIN_PANEL;
                    for (int i = 0; i < count; i++)
                    {
                        int x = t[ops[i] + HBSchema.O_OFFSET] - 3 * PLY, y = t[ops[i] + HBSchema.O_OFFSET] + t[ops[i] + HBSchema.O_WIDTH] + 3 * PLY;
                        if (b > x && b < y) b = y;
                    }
                }
                if (stop - b < MIN_PANEL) break; // what is left would be a sliver: keep it in this panel
                if (b - a > MAX_PANEL) info[I_PROBLEM] = info[I_PROBLEM] | P_LONG;
                k++;
                info[I_SEAMS + k] = b;
                a = b;
            }
            if (stop - a > MAX_PANEL) info[I_PROBLEM] = info[I_PROBLEM] | P_LONG;
            k++;
            info[I_SEAMS + k] = stop;
            return k;
        }

        /// Solids for the x-ray view, in the same form as HBGeom. Appends after the first n.
        public static int StudBoxes(int[] t, int o, int[] m, int members, int[] b, int n)
        {
            double len = HBStore.WallLength(t, o);
            double x = t[o + HBSchema.X0], y = t[o + HBSchema.Y0];
            double ux = (t[o + HBSchema.X1] - x) / len, uy = (t[o + HBSchema.Y1] - y) / len;
            int z = HBGeom.Elevation(t, t[o + HBSchema.LEVEL]);
            for (int i = 0; i < members; i++)
            {
                int q = i * MSTRIDE, p = n * HBGeom.BSTRIDE;
                if (p + HBGeom.BSTRIDE > b.Length) return n;
                int along = m[q + M_LYING] == 1 ? m[q + M_LEN] : m[q + M_FACE], tall = m[q + M_LYING] == 1 ? m[q + M_FACE] : m[q + M_LEN];
                int a = m[q + M_X], e = a + along;
                b[p] = HBGeom.BAR; b[p + 1] = HBSchema.K_WALL; b[p + 2] = t[o];
                b[p + 3] = HBGrid.Round(x + ux * a); b[p + 4] = HBGrid.Round(y + uy * a); b[p + 5] = z + m[q + M_Z];
                b[p + 6] = HBGrid.Round(x + ux * e); b[p + 7] = HBGrid.Round(y + uy * e); b[p + 8] = z + m[q + M_Z] + tall;
                b[p + 9] = m[q + M_DEPTH];
                b[p + 10] = m[q + M_ROLE] == R_HEADER ? HBGeom.M_HEADER : m[q + M_LYING] == 1 ? HBGeom.M_PLATE : HBGeom.M_STUD;
                n++;
            }
            return n;
        }
    }
}
