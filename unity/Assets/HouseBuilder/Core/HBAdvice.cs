namespace HouseBuilder
{
    /// The traditional part, kept apart from the simulation: straight runs from the front door to a way
    /// out, and the commanding position for beds, desks and stoves. Pure line of sight on the plan.
    public static class HBAdvice
    {
        // does the line from a to b cross a wall on this level? doors: 0 closed doors block, 1 doors are open
        public static bool Blocked(int[] t, int level, double ax, double ay, double bx, double by, int skipWall, int doors)
        {
            int end = HBStore.At(t[HBSchema.COUNT]);
            double rx = bx - ax, ry = by - ay;
            for (int w = HBSchema.HEADER; w < end; w += HBSchema.STRIDE)
            {
                if (t[w + HBSchema.KIND] != HBSchema.K_WALL || t[w + HBSchema.LEVEL] != level || t[w] == skipWall) continue;
                double wx = t[w + HBSchema.X0], wy = t[w + HBSchema.Y0], sx = t[w + HBSchema.X1] - wx, sy = t[w + HBSchema.Y1] - wy;
                double d = rx * sy - ry * sx;
                if (d == 0) continue;
                double u = ((wx - ax) * sy - (wy - ay) * sx) / d, v = ((wx - ax) * ry - (wy - ay) * rx) / d;
                if (u < 0 || u > 1 || v < 0 || v > 1) continue;
                double at = v * HBStore.WallLength(t, w);
                bool open = false;
                for (int o = HBSchema.HEADER; o < end && !open; o += HBSchema.STRIDE)
                {
                    if (t[o + HBSchema.KIND] != HBSchema.K_OPENING || t[o + HBSchema.O_WALL] != t[w]) continue;
                    int type = t[o + HBSchema.O_TYPE];
                    if (type != HBSchema.OP_PASSAGE && !(doors == 1 && type == HBSchema.OP_DOOR)) continue;
                    if (at >= t[o + HBSchema.O_OFFSET] && at <= t[o + HBSchema.O_OFFSET] + t[o + HBSchema.O_WIDTH]) open = true;
                }
                if (!open) return true;
            }
            return false;
        }

        /// Middle of an opening, in p[0], p[1]; unit normal (left of the wall) in p[2], p[3].
        public static void OpeningMid(int[] t, int o, double[] p)
        {
            int w = HBStore.Find(t, t[o + HBSchema.O_WALL]);
            double len = HBStore.WallLength(t, w);
            double ux = (t[w + HBSchema.X1] - t[w + HBSchema.X0]) / len, uy = (t[w + HBSchema.Y1] - t[w + HBSchema.Y0]) / len;
            double s = t[o + HBSchema.O_OFFSET] + t[o + HBSchema.O_WIDTH] * 0.5;
            p[0] = t[w + HBSchema.X0] + ux * s; p[1] = t[w + HBSchema.Y0] + uy * s;
            p[2] = -uy; p[3] = ux;
        }

        public const int LSTRIDE = 6;

        /// Straight rush lines: entry to a back door or window with nothing in the way, doors open.
        /// Fills entry id, exit id, x0, y0, x1, y1. Returns how many.
        public static int RushLines(int[] t, int level, int[] list)
        {
            int n = 0, end = HBStore.At(t[HBSchema.COUNT]);
            double[] a = new double[4], b = new double[4];
            for (int e = HBSchema.HEADER; e < end; e += HBSchema.STRIDE)
            {
                if (t[e + HBSchema.KIND] != HBSchema.K_OPENING || t[e + HBSchema.LEVEL] != level || t[e + HBSchema.O_TYPE] != HBSchema.OP_ENTRY) continue;
                OpeningMid(t, e, a);
                for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
                {
                    if (t[o + HBSchema.KIND] != HBSchema.K_OPENING || t[o + HBSchema.LEVEL] != level || t[o + HBSchema.O_WALL] == t[e + HBSchema.O_WALL]) continue;
                    int type = t[o + HBSchema.O_TYPE];
                    if (type != HBSchema.OP_WINDOW && type != HBSchema.OP_BACKDOOR) continue;
                    OpeningMid(t, o, b);
                    double dx = b[0] - a[0], dy = b[1] - a[1], len = System.Math.Sqrt(dx * dx + dy * dy);
                    // only what lies fairly square to the entry counts as a straight run
                    double square = System.Math.Abs(dx * a[2] + dy * a[3]) / len;
                    if (square < 0.86) continue;
                    double k = 0.5 * t[HBStore.Find(t, t[o + HBSchema.O_WALL]) + HBSchema.W_THICK] / len + 0.01;
                    double j = 0.5 * t[HBStore.Find(t, t[e + HBSchema.O_WALL]) + HBSchema.W_THICK] / len + 0.01;
                    if (Blocked(t, level, a[0] + dx * j, a[1] + dy * j, b[0] - dx * k, b[1] - dy * k, 0, 1)) continue;
                    if ((n + 1) * LSTRIDE > list.Length) return n;
                    int p = n * LSTRIDE;
                    list[p] = t[e]; list[p + 1] = t[o];
                    list[p + 2] = HBGrid.Round(a[0]); list[p + 3] = HBGrid.Round(a[1]); list[p + 4] = HBGrid.Round(b[0]); list[p + 5] = HBGrid.Round(b[1]);
                    n++;
                }
            }
            return n;
        }

        public const int SEES_DOOR = 1, OUT_OF_LINE = 2, WALL_BEHIND = 4, NOT_BACK_TO_DOOR = 8, ALL = 15;

        public static bool Judged(int type) { return type == HBSchema.FU_BED || type == HBSchema.FU_DESK || type == HBSchema.FU_STOVE; }

        /// Commanding position of one bed, desk or stove as a set of the flags above.
        /// Furniture faces its front. The person lies with the head at the back of a bed, sits behind a desk
        /// (its back) looking over it, and stands in front of a stove looking at it.
        public static int Commanding(int[] t, int o)
        {
            int type = t[o + HBSchema.U_TYPE], level = t[o + HBSchema.LEVEL];
            double c = HBStore.Cos(t[o + HBSchema.U_ROT]), s = HBStore.Sin(t[o + HBSchema.U_ROT]);
            double half = t[o + HBSchema.U_D] * 0.5;
            double at = type == HBSchema.FU_BED ? -half + 300 : type == HBSchema.FU_DESK ? -half - 350 : half + 350;
            double lookX = type == HBSchema.FU_STOVE ? -c : c, lookY = type == HBSchema.FU_STOVE ? -s : s;
            double px = t[o + HBSchema.X0] + c * at, py = t[o + HBSchema.Y0] + s * at;
            int flags = 0;

            // a solid wall within reach behind the person (for a stove: behind the stove)
            double back = type == HBSchema.FU_BED ? 750 : type == HBSchema.FU_DESK ? 1300 : half * 2 + 750;
            double qx = px - c * back, qy = py - s * back;
            if (SolidBetween(t, level, px, py, qx, qy)) flags |= WALL_BEHIND;

            // doors of this room: the ones in sight with every door shut
            int end = HBStore.At(t[HBSchema.COUNT]);
            bool sees = false, inLine = false, backTo = false;
            double[] d = new double[4];
            for (int q = HBSchema.HEADER; q < end; q += HBSchema.STRIDE)
            {
                if (t[q + HBSchema.KIND] != HBSchema.K_OPENING || t[q + HBSchema.LEVEL] != level || t[q + HBSchema.O_TYPE] == HBSchema.OP_WINDOW) continue;
                OpeningMid(t, q, d);
                double vx = d[0] - px, vy = d[1] - py, dist = System.Math.Sqrt(vx * vx + vy * vy);
                if (dist < 1) continue;
                double stop = 1 - System.Math.Min(0.5, (t[HBStore.Find(t, t[q + HBSchema.O_WALL]) + HBSchema.W_THICK] * 0.5 + 20) / dist);
                if (Blocked(t, level, px, py, px + vx * stop, py + vy * stop, t[q + HBSchema.O_WALL], 0)) continue;
                double ahead = (vx * lookX + vy * lookY) / dist;
                if (ahead > -0.25) sees = true; // in front or to the side
                if (ahead < -0.7) backTo = true;
                // straight in front of the doorway
                double off = vx * d[3] * -1 + vy * d[2];
                if (System.Math.Abs(off) < t[q + HBSchema.O_WIDTH] * 0.5 + 150) inLine = true;
            }
            if (sees) flags |= SEES_DOOR;
            if (!inLine) flags |= OUT_OF_LINE;
            if (!backTo) flags |= NOT_BACK_TO_DOOR;
            return flags;
        }

        /// A wall, and not a hole in it, between two points.
        static bool SolidBetween(int[] t, int level, double ax, double ay, double bx, double by)
        {
            int end = HBStore.At(t[HBSchema.COUNT]);
            double rx = bx - ax, ry = by - ay;
            bool solid = false;
            for (int w = HBSchema.HEADER; w < end; w += HBSchema.STRIDE)
            {
                if (t[w + HBSchema.KIND] != HBSchema.K_WALL || t[w + HBSchema.LEVEL] != level) continue;
                double wx = t[w + HBSchema.X0], wy = t[w + HBSchema.Y0], sx = t[w + HBSchema.X1] - wx, sy = t[w + HBSchema.Y1] - wy;
                double d = rx * sy - ry * sx;
                if (d == 0) continue;
                double u = ((wx - ax) * sy - (wy - ay) * sx) / d, v = ((wx - ax) * ry - (wy - ay) * rx) / d;
                if (u < 0 || u > 1 || v < 0 || v > 1) continue;
                solid = true;
                double at = v * HBStore.WallLength(t, w);
                for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
                    if (t[o + HBSchema.KIND] == HBSchema.K_OPENING && t[o + HBSchema.O_WALL] == t[w] && at >= t[o + HBSchema.O_OFFSET] && at <= t[o + HBSchema.O_OFFSET] + t[o + HBSchema.O_WIDTH]) return false;
            }
            return solid;
        }

        public static string CommandText(int flag, bool good)
        {
            if (flag == SEES_DOOR) return good ? "sees the door" : "cannot see the door";
            if (flag == OUT_OF_LINE) return good ? "out of the door's straight line" : "directly in line with the door";
            if (flag == WALL_BEHIND) return good ? "solid wall behind" : "no solid wall behind";
            if (flag == NOT_BACK_TO_DOOR) return good ? "back is not to the door" : "back is to the door";
            return "";
        }
    }
}
