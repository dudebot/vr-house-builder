namespace HouseBuilder
{
    /// The house code: the text people copy between the web page and VRChat. Made to be short; HBPack is the form for
    /// sync and saving. docs/CODE.md describes it.
    ///
    /// Every value is guessed first (the usual size, a wall that starts where the last one ended, a sofa with its back
    /// to a wall) and an adaptive range coder writes how good the guess was. The same functions write and read: Bit
    /// writes the bit it is given, or ignores it and returns the one in the code. So the two can not drift apart, and
    /// t[o] = Num(c, k, t[o]) changes nothing while writing.
    ///
    /// The order of the calls, the guesses and the numbers in them ARE the format: any change needs a new PREFIX. That
    /// goes for HBSchema.FurnitureSize and HBCatalog.PresetSize too: sizes may be added at the end, never changed.
    public static class HBCode
    {
        public const string PREFIX = "HB3.";
        const int VERSION = 3;
        const string DIGITS = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_";

        // ---- the coder's memory, one int[] ----
        const int LO = 0, HI = 1, X = 2, READ = 3, POS = 4, LEN = 5, BAD = 6, GRID = 7, ANGLE = 8,
            THICK = 10, // last thickness of an inner and an outer wall
            BOX = 12;   // x from, x to, y from, y to of the walls so far, then of the walls of one level

        // The last different values of a kind, newest first: a count and up to LONG values.
        const int L_X = 0, L_Y = 1, L_Z = 2, L_WIDTH = 3, L_HIGH = 5, L_SILL = 7, LISTS = 9, LONG = 32; // the last three twice: doors, windows
        const int LIST = 16, CAND = LIST + LISTS * (LONG + 1), MAX_CANDS = 160;
        const int LINES = 1 + 2 * 24; // per axis: how many walls run across it, then where and how thick

        // Contexts. Each is one number: the chance of a 1 in 32768 parts, times 32, plus how often it was used.
        const int NB = 36, LB = 3 + NB, CB = 5 + LB, RB = 1 + NB + CB; // what Num, Len, Coord and Near need
        const int CTX = CAND + MAX_CANDS, C_HEAD = CTX, C_COUNT = C_HEAD + 4, C_LEVEL = C_COUNT + 10 * NB,
            C_TWIN = C_LEVEL + 3 + 3 * CB, C_WALL = C_TWIN + 1 + NB, C_WLEN = C_WALL + 16, C_WPOS = C_WLEN + 2 * LB,
            C_MORE = C_WPOS + 4 * RB, C_OTWIN = C_MORE + 8, C_OTYPE = C_OTWIN + 2 + NB, C_HINGE = C_OTYPE + 16, C_OSTYLE = C_HINGE + 12, C_OPLACE = C_OSTYLE + 1 + NB, C_OSIZE = C_OPLACE + 4,
            C_STAIR = C_OSIZE + 6 * RB, C_FLOOR = C_STAIR + 8 + 2 * LB + 2 * RB, C_PIECE = C_FLOOR + 3 + 2 * CB + 4 * RB,
            C_PSTYLE = C_PIECE + 16 + NB, C_PSIZE = C_PSTYLE + 1 + NB, C_PPOS = C_PSIZE + 4 + NB + 3 * LB,
            C_ROOM = C_PPOS + 2 * RB, C_LINE = C_ROOM + 32 + 2 * CB, LINE_SIZE = 128 + NB + 6 * RB, BUF = C_LINE + 2 * LINE_SIZE; // from BUF on the digits, 0..63
        const int EVEN = -1; // no context: half and half

        // ================================================================ text

        /// The house as text. exact 0 leaves out what HBServices drew and asks the other side to draw it again, so
        /// drawn lines may come out a little differently there; 1 writes them all. Records come back with other ids,
        /// in the order of the code. "" when t is not a house that keeps the rules.
        public static string Write(int[] t, int exact)
        {
            int cap = HBStore.Capacity(t);
            int[] n = new int[HBSchema.KINDS * (cap + 1)], h = Ordered(t, exact, n);
            if (h.Length == 1) return "";
            int[] c = Start(1000 + h[HBSchema.COUNT] * 70, 0);
            House(c, h, n);
            int sum = Sum(h);
            for (int i = 18; i >= 0; i -= 6) Tree(c, EVEN, 6, (sum >> i) & 63);
            if (c[BAD] != 0) return "";
            int more = Rest(c), last = Last(c, more), end = c[POS] + more;
            for (int i = 0; i < more; i++) c[BUF + c[POS] + i] = (last >> (6 * (more - 1 - i))) & 63;
            string s = PREFIX;
            for (int i = 0; i < end; )
            {
                string part = ""; // joined in pieces: every + copies the whole string
                for (int to = System.Math.Min(end, i + 50); i < to; i++) part = part + DIGITS[c[BUF + i]];
                s = s + part;
            }
            return s;
        }

        /// The house in a code, or HBPack.OK's opposite: what is wrong, and t stays as it was. Finds the code in any
        /// text around it and skips spaces and line breaks. Also takes the bare HBPack text of older worlds.
        public static int Read(string s, int[] t)
        {
            int at = -1, len = s.Length;
            for (int i = 0; i + 3 < len && at < 0; i++)
            {
                if ((int)s[i] != 72 || (int)s[i + 1] != 66 || (int)s[i + 3] != 46) continue;
                int v = (int)s[i + 2] - 48;
                if (v == VERSION) at = i + 4; else if (v >= 0 && v <= 9) return HBPack.BAD_VERSION;
            }
            if (at < 0) return HBPack.Unpack(HBPack.FromText(s), t);
            int[] c = Start(2 * (len - at), 1);
            int n = 0;
            for (; at < len; at++)
            {
                int u = (int)s[at], d = Digit(u);
                if (d < 0) continue;
                c[BUF + n] = d; n++;
                if (u == 8212) { c[BUF + n] = d; n++; }
            }
            c[LEN] = n;
            for (int i = 0; i < 5; i++) c[X] = c[X] * 64 + c[BUF + i]; // zeros after the end

            int[] h = new int[t.Length];
            House(c, h, new int[HBSchema.KINDS * (HBStore.Capacity(t) + 1)]);
            if (c[BAD] == HBPack.TOO_BIG && c[POS] <= n) return HBPack.TOO_BIG;
            int sum = c[BAD] == 0 ? Sum(h) : 0, said = 0;
            for (int i = 0; i < 4; i++) said = said * 64 + Tree(c, EVEN, 6, 0);
            int more = Rest(c);
            if (c[POS] + more > n) return HBPack.TRUNCATED;
            if (c[BAD] != 0) return HBPack.BAD_RECORD;
            if (said != sum || c[X] >> (30 - 6 * more) != Last(c, more)) return HBPack.BAD_SUM;
            System.Array.Copy(h, 0, t, 0, t.Length);
            return HBPack.OK;
        }

        /// Phones and word processors turn two hyphens into one long dash (8212) and one into a short one.
        static int Digit(int v)
        {
            if (v >= 65 && v <= 90) return v - 65;
            if (v >= 97 && v <= 122) return v - 71;
            if (v >= 48 && v <= 57) return v + 4;
            if (v == 45 || v == 8211 || v == 8212) return 62;
            return v == 95 ? 63 : -1;
        }

        /// The services a house asks for: bit 0 pipes, bit 1 wiring. Drawn lines count, also where nobody set the header.
        public static int Wants(int[] t) { return t[HBSchema.WANTS] | Drawn(t); }

        /// Services that are asked for but not drawn.
        public static int Missing(int[] t) { int d = Drawn(t); return ((d & 1) == 0 ? t[HBSchema.WANTS] & 1 : 0) + ((d & 2) == 0 ? t[HBSchema.WANTS] & 2 : 0); }

        static bool IsDrawn(int[] t, int o) { return t[o + HBSchema.R_AUTO] == 1 && t[o + HBSchema.KIND] >= HBSchema.K_FURNITURE && t[o + HBSchema.KIND] <= HBSchema.K_PLUMBING; }

        static int Drawn(int[] t)
        {
            int end = HBStore.At(t[HBSchema.COUNT]), pipes = 0, wires = 0;
            for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
            {
                if (!IsDrawn(t, o)) continue;
                if (t[o + HBSchema.KIND] == HBSchema.K_ELECTRICAL) wires = 2; else pipes = 1; // furniture: a water heater
            }
            return pipes + wires;
        }

        /// 24 bits over everything a house is.
        static int Sum(int[] t)
        {
            int h = t[HBSchema.COUNT] * 4096 + t[HBSchema.GRID_KIND] * 2048 + t[HBSchema.GRID_SIZE], end = HBStore.At(t[HBSchema.COUNT]);
            h = (h % 16777213 * 61 + t[HBSchema.NORTH] * 4 + t[HBSchema.WANTS]) % 16777213;
            for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
                for (int f = 1; f < HBSchema.STRIDE; f++) h = (h * 61 + (t[o + f] & 16777215)) % 16777213;
            return h;
        }

        // ================================================================ the coder

        static int[] Start(int digits, int read)
        {
            int[] c = new int[BUF + digits + 8];
            c[HI] = 1073741823; c[READ] = read;
            c[BOX + 1] = -1; c[BOX + 3] = -1;
            c[THICK] = 115; c[THICK + 1] = 170;
            for (int i = CTX; i < BUF; i++) c[i] = 16384 * 32;
            return c;
        }

        /// One yes or no. k is its context: the more often it was the same there, the less it costs.
        static int Bit(int[] c, int k, int bit)
        {
            if (k < 0) return Raw(c, 16384, bit);
            int s = c[k], p = s >> 5, n = s & 31;
            bit = Raw(c, p, bit);
            p += ((bit == 1 ? 32748 : 20) - p) * 2 / (2 * n + 3);
            c[k] = p * 32 + (n < 30 ? n + 1 : n);
            return bit;
        }

        /// One bit that is 1 in p of 32768 cases. LO..HI is what is left of 30 bits; as soon as both ends agree on
        /// their first six, those are a digit of the text.
        static int Raw(int[] c, int p, int bit)
        {
            int lo = c[LO], hi = c[HI], r = hi - lo;
            int mid = lo + (r >> 15) * p + (((r & 32767) * p) >> 15);
            if (c[READ] == 1) bit = c[X] <= mid ? 1 : 0;
            if (bit == 1) hi = mid; else lo = mid + 1;
            while ((lo >> 24) == (hi >> 24))
            {
                int pos = c[POS];
                if (c[READ] == 1)
                {
                    c[X] = ((c[X] & 16777215) << 6) | (pos + 5 < c[LEN] ? c[BUF + pos + 5] : 0);
                    if (pos > c[LEN]) Fail(c); // long past the end: a cut-off code
                }
                else if (BUF + pos + 8 < c.Length) c[BUF + pos] = lo >> 24;
                else Fail(c);
                c[POS] = pos + 1;
                lo = (lo & 16777215) << 6;
                hi = ((hi & 16777215) << 6) | 63;
            }
            c[LO] = lo; c[HI] = hi;
            return bit;
        }

        static void Fail(int[] c) { if (c[BAD] == 0) c[BAD] = HBPack.BAD_RECORD; }

        /// How many digits have to follow so that the code ends inside LO..HI whatever text comes after it.
        static int Rest(int[] c)
        {
            int n = 1;
            while (n < 5 && ((Last(c, n) + 1) << (30 - 6 * n)) - 1 > c[HI]) n++;
            return n;
        }

        /// The first n digits at or above LO, as one number.
        static int Last(int[] c, int n) { int s = 30 - 6 * n; return (c[LO] + (1 << s) - 1) >> s; }

        /// A few bits, the high one first, each with its own context after k. Needs 1 << bits contexts.
        static int Tree(int[] c, int k, int bits, int v)
        {
            int at = 1;
            for (int i = bits - 1; i >= 0; i--) at = at * 2 + Bit(c, k < 0 ? EVEN : k + at, (v >> i) & 1);
            return at - (1 << bits);
        }

        /// A number from 0 to 131000: how many binary digits it has, then those.
        static int Num(int[] c, int k, int v)
        {
            int m = v + 1, n = 0;
            if (c[READ] == 0)
            {
                if (v < 0 || v > 131000) { Fail(c); return 0; }
                while (m >> (n + 1) > 0) n++;
            }
            int i = 0;
            while (i < 17 && Bit(c, k + i, i < n ? 1 : 0) == 1) i++;
            int r = 1;
            for (int b = i - 1; b >= 0; b--) r = r * 2 + Bit(c, b == i - 1 ? k + 18 + i : EVEN, (m >> b) & 1);
            return r - 1;
        }

        /// A number between lo and hi, each as likely as the other.
        static int Span(int[] c, int v, int lo, int hi)
        {
            int n = hi - lo + 1, at = lo;
            if (n < 1 || n > 131072 || (c[READ] == 0 && (v < lo || v > hi))) { Fail(c); return lo; }
            while (n > 1)
            {
                int half = 1;
                while (half * 2 < n) half = half * 2;
                int p = n > 65536 ? (half >> 2) * 32768 / ((n + 3) >> 2) : half * 32768 / n; // must stay below 2^31
                if (Raw(c, p, v < at + half ? 1 : 0) == 1) n = half; else { at += half; n -= half; }
            }
            return at;
        }

        /// The first of grid, 50 mm, 10 mm and 1 mm that v is a multiple of.
        static int Unit(int[] c, int k, int v)
        {
            if (Bit(c, k, v % c[GRID] == 0 ? 1 : 0) == 1) return c[GRID];
            if (Bit(c, k + 1, v % 50 == 0 ? 1 : 0) == 1) return 50;
            return Bit(c, k + 2, v % 10 == 0 ? 1 : 0) == 1 ? 10 : 1;
        }

        /// A length in mm, not negative.
        static int Len(int[] c, int k, int v)
        {
            int u = Unit(c, k, v);
            return u * Num(c, k + 3, v / u);
        }

        /// a / b rounded down, also below zero.
        static int Div(int a, int b) { return a >= 0 ? a / b : -((b - 1 - a) / b); }

        /// A coordinate, likely within the walls. axis 0 is x, 1 is y, 2 any other length.
        static int Coord(int[] c, int k, int axis, int v)
        {
            int lo = axis < 2 ? c[BOX + axis * 2] : 1, hi = axis < 2 ? c[BOX + axis * 2 + 1] : 0;
            if (hi > lo && Bit(c, k, v >= lo && v <= hi ? 1 : 0) == 1)
            {
                int u = Unit(c, k + 1, v);
                return u * Span(c, Div(v, u), Div(lo + u - 1, u), Div(hi, u));
            }
            int minus = Bit(c, k + 4, v < 0 ? 1 : 0), w = Len(c, k + 5, minus == 1 ? -v : v);
            return minus == 1 ? -w : w;
        }

        static void Push(int[] c, int list, int v)
        {
            int a = LIST + list * (LONG + 1), n = c[a], i = 0;
            while (i < n && c[a + 1 + i] != v) i++;
            if (i == n) { if (n < LONG) c[a] = n + 1; else i = n - 1; }
            for (; i > 0; i--) c[a + 1 + i] = c[a + i];
            c[a + 1] = v;
        }

        /// A coordinate or size that was often there before. axis as in Coord.
        static int Near(int[] c, int k, int list, int axis, int v)
        {
            int a = LIST + list * (LONG + 1), n = c[a], i = 0;
            if (c[READ] == 0) while (i < n && c[a + 1 + i] != v) i++;
            if (n > 0 && Bit(c, k, i < n ? 1 : 0) == 1)
            {
                i = Num(c, k + 1, i);
                if (i >= n) { Fail(c); i = 0; }
                v = c[a + 1 + i];
            }
            else v = Coord(c, k + 1 + NB, axis, v);
            Push(c, list, v);
            return v;
        }

        /// guess, or another length.
        static int Guess(int[] c, int flag, int k, int guess, int v) { return Bit(c, flag, v == guess ? 1 : 0) == 1 ? guess : Len(c, k, v); }

        // ================================================================ the house

        /// The kinds in the order of the code: stairs before floors, because they say where the hole is.
        static int Kind(int i) { return i == 4 ? HBSchema.K_STAIR : i == 5 ? HBSchema.K_FLOOR : i; }

        /// Copies the house into the order of the code: by kind, then level; openings along their wall, furniture by
        /// type, the rest as it was built. n[i * (capacity + 1) + level] receives how many there are of the i-th kind.
        /// One number instead of a table when a record refers to something that is not there.
        static int[] Ordered(int[] t, int exact, int[] n)
        {
            int[] none = new int[1], place = new int[t[HBSchema.NEXT_ID] + 1]; // by old id: 1 + index of the level or wall
            int count = t[HBSchema.COUNT], end = HBStore.At(count), step = HBStore.Capacity(t) + 1, levels = 0;
            for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE) if (t[o + HBSchema.KIND] == HBSchema.K_LEVEL) { levels++; place[t[o]] = levels; }
            int[] group = new int[count], next = new int[HBSchema.KINDS * (levels + 1)];
            for (int i = 0; i < count; i++)
            {
                int o = HBStore.At(i), kind = t[o + HBSchema.KIND], level = kind == HBSchema.K_LEVEL ? 1 : place[t[o + HBSchema.LEVEL]];
                group[i] = -1;
                if (exact == 0 && IsDrawn(t, o)) continue;
                if (level == 0) return none;
                group[i] = Kind(kind) * levels + level - 1; // Kind also turns a kind into its place: it only swaps two
                next[group[i]] = next[group[i]] + 1;
            }
            int sum = 0;
            for (int k = 1; k < HBSchema.KINDS; k++)
                for (int i = 0; i < levels; i++) { int g = k * levels + i, m = next[g]; next[g] = sum; sum += m; n[k * step + i] = m; }
            int[] order = new int[sum + 1], key = new int[sum + 1];
            for (int i = 0; i < count; i++)
            {
                if (group[i] < 0) continue;
                int o = HBStore.At(i), kind = t[o + HBSchema.KIND], at = next[group[i]];
                next[group[i]] = at + 1;
                order[at] = o;
                if (kind == HBSchema.K_WALL) place[t[o]] = at + 1;
                else if (kind == HBSchema.K_FURNITURE) key[at] = t[o + HBSchema.U_TYPE];
            }
            int[] h = new int[HBSchema.HEADER + (sum + 1) * HBSchema.STRIDE]; // one empty place, so the last wall sees no more openings
            for (int i = 0; i < HBSchema.HEADER; i++) h[i] = t[i];
            h[HBSchema.WANTS] = Wants(t); h[HBSchema.COUNT] = sum;
            for (int i = 0; i < sum; i++)
            {
                int kind = t[order[i] + HBSchema.KIND], o = order[i], j = i;
                if (kind == HBSchema.K_OPENING)
                {
                    int w = HBStore.Find(t, t[o + HBSchema.O_WALL]);
                    if (w < 0 || t[w + HBSchema.KIND] != HBSchema.K_WALL) return none;
                    key[i] = place[t[o + HBSchema.O_WALL]] * 131072 + t[o + HBSchema.O_OFFSET];
                }
                if (kind != HBSchema.K_OPENING && kind != HBSchema.K_FURNITURE) continue;
                int first = kind == HBSchema.K_FURNITURE ? next[group[(o - HBSchema.HEADER) / HBSchema.STRIDE]] - n[HBSchema.K_FURNITURE * step + place[t[o + HBSchema.LEVEL]] - 1] : n[step] + Total(n, 2 * step, levels), v = key[i];
                while (j > first && key[j - 1] > v) { key[j] = key[j - 1]; order[j] = order[j - 1]; j--; }
                key[j] = v; order[j] = o;
            }
            for (int i = 0; i < sum; i++)
            {
                int o = HBStore.At(i), fields = HBSchema.FieldCount(t[order[i] + HBSchema.KIND]);
                System.Array.Copy(t, order[i], h, o, HBSchema.F + fields); // what lies behind the last field means nothing
                if (IsDrawn(t, order[i])) h[o + HBSchema.R_AUTO] = 1;
                h[o] = i + 1;
                if (h[o + HBSchema.KIND] != HBSchema.K_LEVEL) h[o + HBSchema.LEVEL] = place[h[o + HBSchema.LEVEL]];
                if (h[o + HBSchema.KIND] == HBSchema.K_OPENING) h[o + HBSchema.O_WALL] = place[h[o + HBSchema.O_WALL]];
            }
            return h;
        }

        static int Total(int[] n, int from, int many) { int s = 0; for (int i = 0; i < many; i++) s += n[from + i]; return s; }

        /// Everything after the prefix but the check sum. Writing, h is Ordered; reading, it is filled the same way.
        static void House(int[] c, int[] h, int[] n)
        {
            int cap = HBStore.Capacity(h), step = n.Length / HBSchema.KINDS;
            h[HBSchema.GRID_KIND] = Bit(c, C_HEAD, h[HBSchema.GRID_KIND]);
            int g = h[HBSchema.GRID_SIZE];
            if (Bit(c, C_HEAD + 1, g == 100 ? 1 : 0) == 1) g = 100;
            else if (Bit(c, C_HEAD + 2, g == 50 ? 1 : 0) == 1) g = 50;
            else g = Span(c, g, 1, 2000);
            h[HBSchema.GRID_SIZE] = g; c[GRID] = g;
            h[HBSchema.NORTH] = Bit(c, C_HEAD + 3, h[HBSchema.NORTH] == 0 ? 1 : 0) == 1 ? 0 : Span(c, h[HBSchema.NORTH], 0, 359);
            h[HBSchema.WANTS] = Tree(c, EVEN, 2, h[HBSchema.WANTS]);

            int levels = Num(c, C_COUNT, n[step]);
            if (levels > cap) { c[BAD] = HBPack.TOO_BIG; return; }
            n[step] = levels;
            for (int i = 0; i < levels && c[BAD] == 0; i++) Level(c, h, HBStore.At(i), i);

            // the usual sizes, the most usual last
            Push(c, L_WIDTH, 1500); Push(c, L_WIDTH, 762); Push(c, L_WIDTH, 915); Push(c, L_WIDTH, 813);
            Push(c, L_WIDTH + 1, 1800); Push(c, L_WIDTH + 1, 600); Push(c, L_WIDTH + 1, 900); Push(c, L_WIDTH + 1, 1200);
            Push(c, L_HIGH, 2130); Push(c, L_HIGH, 2080); Push(c, L_HIGH + 1, 1200);
            Push(c, L_SILL, 0); Push(c, L_SILL + 1, 900);

            int at = levels, from = HBStore.At(levels); // where the walls of the level below start
            int[] below = new int[cap + 1];             // of every wall, the offset of the wall below that it repeats, or 0
            for (int i = 0; i < levels && c[BAD] == 0; i++)
            {
                int m = Num(c, C_COUNT + 2 * NB, n[2 * step + i]), s = from, end = HBStore.At(at);
                if (at + m > cap) { c[BAD] = HBPack.TOO_BIG; return; }
                n[2 * step + i] = m;
                from = end;
                for (int j = 0; j < m && c[BAD] == 0; j++)
                {
                    int o = Head(h, at, HBSchema.K_WALL, i + 1);
                    if (s < end) below[at] = Twin(c, h, o, s, end);
                    if (below[at] > 0) s = below[at] + HBSchema.STRIDE; else Wall(c, h, o, j == 0);
                    h[o + HBSchema.W_HEIGHT] = Guess(c, C_WALL + 15, C_WLEN + LB, h[HBStore.At(i) + HBSchema.LV_HEIGHT], h[o + HBSchema.W_HEIGHT]);
                    Wider(c, h, o);
                    Sane(c, h, o);
                    at++;
                }
            }
            at = Openings(c, h, levels, at, below);

            int[] lines = new int[2 * LINES];
            for (int k = 4; k < HBSchema.KINDS && c[BAD] == 0; k++)
            {
                int kind = Kind(k), wall = levels;
                for (int i = 0; i < levels && c[BAD] == 0; i++)
                {
                    int m = Num(c, C_COUNT + k * NB, n[k * step + i]), first = HBStore.At(at), w = wall;
                    if (at + m > cap) { c[BAD] = HBPack.TOO_BIG; return; }
                    wall += n[2 * step + i];
                    if (m > 0) Around(c, h, HBStore.At(w), HBStore.At(wall), lines);
                    for (int j = 0; j < m && c[BAD] == 0; j++)
                    {
                        int o = Head(h, at, kind, i + 1);
                        if (kind == HBSchema.K_STAIR) Stair(c, h, o, i + 1 < levels ? HBStore.At(i + 1) : 0);
                        else if (kind == HBSchema.K_FLOOR) Floor(c, h, o);
                        else if (kind == HBSchema.K_FURNITURE) Piece(c, h, o, first, lines);
                        else if (kind == HBSchema.K_ROOM) Room(c, h, o);
                        else Line(c, h, o, j == 0, kind == HBSchema.K_PLUMBING ? C_LINE + LINE_SIZE : C_LINE);
                        Sane(c, h, o);
                        at++;
                    }
                }
            }
            h[HBSchema.COUNT] = at; h[HBSchema.NEXT_ID] = at + 1;
        }

        static int Head(int[] t, int i, int kind, int level)
        {
            int o = HBStore.At(i);
            t[o] = i + 1; t[o + HBSchema.KIND] = kind; t[o + HBSchema.LEVEL] = level;
            return o;
        }

        /// No legal house has larger numbers. A damaged code could, and sums would run over.
        static void Sane(int[] c, int[] t, int o)
        {
            for (int f = HBSchema.F; f < HBSchema.STRIDE; f++) if (t[o + f] > 131000 || t[o + f] < -131000) Fail(c);
        }

        static void Level(int[] c, int[] t, int o, int i)
        {
            Head(t, i, HBSchema.K_LEVEL, 0);
            int p = o - HBSchema.STRIDE, up = 0, high = 2440, deep = 300;
            if (i > 0) { high = t[p + HBSchema.LV_HEIGHT]; deep = t[p + HBSchema.LV_DEPTH]; up = t[p + HBSchema.LV_ELEV] + high + deep; }
            t[o + HBSchema.LV_HEIGHT] = Guess(c, C_LEVEL, C_LEVEL + 3, high, t[o + HBSchema.LV_HEIGHT]);
            t[o + HBSchema.LV_DEPTH] = Guess(c, C_LEVEL + 1, C_LEVEL + 3 + CB, deep, t[o + HBSchema.LV_DEPTH]);
            t[o + HBSchema.LV_ELEV] = Bit(c, C_LEVEL + 2, t[o + HBSchema.LV_ELEV] == up ? 1 : 0) == 1 ? up : Coord(c, C_LEVEL + 3 + 2 * CB, 2, t[o + HBSchema.LV_ELEV]);
            Sane(c, t, o);
        }

        // ---------------------------------------------------------------- walls

        static void Wider(int[] c, int[] t, int o)
        {
            for (int f = 0; f < 4; f++)
            {
                int b = BOX + (f & 1) * 2, v = t[o + HBSchema.X0 + f];
                if (c[b] > c[b + 1]) { c[b] = v; c[b + 1] = v; }
                else if (v < c[b]) c[b] = v;
                else if (v > c[b + 1]) c[b + 1] = v;
            }
        }

        /// A wall that stands on one of s..end, the walls of the level below that have not been repeated yet, in the
        /// same order. Returns the offset of that one, or 0.
        static int Twin(int[] c, int[] t, int o, int s, int end)
        {
            int w = s;
            if (c[READ] == 0) while (w < end && !Same(t, o, w)) w += HBSchema.STRIDE;
            if (Bit(c, C_TWIN, w < end ? 1 : 0) == 0) return 0;
            w = s + HBSchema.STRIDE * Num(c, C_TWIN + 1, (w - s) / HBSchema.STRIDE);
            if (w >= end) { Fail(c); return 0; }
            for (int f = 0; f < 4; f++) t[o + HBSchema.X0 + f] = t[w + HBSchema.X0 + f];
            t[o + HBSchema.W_THICK] = t[w + HBSchema.W_THICK]; t[o + HBSchema.W_ROLE] = t[w + HBSchema.W_ROLE];
            return w;
        }

        static bool Same(int[] t, int a, int b)
        {
            for (int f = 0; f < 4; f++) if (t[a + HBSchema.X0 + f] != t[b + HBSchema.X0 + f]) return false;
            return t[a + HBSchema.W_THICK] == t[b + HBSchema.W_THICK] && t[a + HBSchema.W_ROLE] == t[b + HBSchema.W_ROLE];
        }

        static void Wall(int[] c, int[] t, int o, bool first)
        {
            int p = o - HBSchema.STRIDE, role = Bit(c, C_WALL + (first ? 2 : t[p + HBSchema.W_ROLE]), t[o + HBSchema.W_ROLE]);
            t[o + HBSchema.W_ROLE] = role;
            c[THICK + role] = Guess(c, C_WALL + 3 + role, C_WLEN, c[THICK + role], t[o + HBSchema.W_THICK]);
            t[o + HBSchema.W_THICK] = c[THICK + role];
            if (!first && Bit(c, C_WALL + 5 + role, t[o + HBSchema.X0] == t[p + HBSchema.X1] && t[o + HBSchema.Y0] == t[p + HBSchema.Y1] ? 1 : 0) == 1)
            {
                t[o + HBSchema.X0] = t[p + HBSchema.X1]; t[o + HBSchema.Y0] = t[p + HBSchema.Y1];
            }
            else
            {
                t[o + HBSchema.X0] = Near(c, C_WPOS, L_X, 0, t[o + HBSchema.X0]);
                t[o + HBSchema.Y0] = Near(c, C_WPOS + RB, L_Y, 1, t[o + HBSchema.Y0]);
            }
            // along x, along y, or neither
            int was = first ? 0 : t[p + HBSchema.Y0] == t[p + HBSchema.Y1] ? 1 : t[p + HBSchema.X0] == t[p + HBSchema.X1] ? 2 : 3;
            bool ax = false, ay = Bit(c, C_WALL + 7 + was, t[o + HBSchema.Y0] == t[o + HBSchema.Y1] ? 1 : 0) == 1;
            if (!ay) ax = Bit(c, C_WALL + 11 + was, t[o + HBSchema.X0] == t[o + HBSchema.X1] ? 1 : 0) == 1;
            t[o + HBSchema.X1] = ax ? t[o + HBSchema.X0] : Near(c, C_WPOS + 2 * RB, L_X, 0, t[o + HBSchema.X1]);
            t[o + HBSchema.Y1] = ay ? t[o + HBSchema.Y0] : Near(c, C_WPOS + 3 * RB, L_Y, 1, t[o + HBSchema.Y1]);
        }

        // ---------------------------------------------------------------- doors and windows

        /// Those of all walls, each wall from its start on. Returns the next free place.
        static int Openings(int[] c, int[] t, int wall, int at, int[] below)
        {
            int cap = HBStore.Capacity(t), walls = at;
            int[] start = new int[at + 1]; // of every wall, its first opening
            for (int w = wall; w < walls && c[BAD] == 0; w++)
            {
                int o = HBStore.At(w), n = 0, end = 0, twin = 0, last = 0;
                start[w] = at;
                if (below[w] > 0) { int b = (below[w] - HBSchema.HEADER) / HBSchema.STRIDE; twin = HBStore.At(start[b]); last = HBStore.At(start[b + 1]); }
                while (c[BAD] == 0)
                {
                    int p = HBStore.At(at), more = 0;
                    if (c[READ] == 0 && t[p + HBSchema.KIND] == HBSchema.K_OPENING && t[p + HBSchema.O_WALL] == w + 1) more = 1;
                    if (Bit(c, C_MORE + (below[w] > 0 ? (twin < last ? 6 : 7) : (n > 1 ? 2 : n) * 2 + t[o + HBSchema.W_ROLE]), more) == 0) break;
                    if (at >= cap) { c[BAD] = HBPack.TOO_BIG; return at; }
                    Head(t, at, HBSchema.K_OPENING, t[o + HBSchema.LEVEL]);
                    t[p + HBSchema.O_WALL] = w + 1;
                    twin = Opening(c, t, p, o, end, twin, last);
                    end = t[p + HBSchema.O_OFFSET] + t[p + HBSchema.O_WIDTH];
                    Sane(c, t, p);
                    at++; n++;
                }
                start[w + 1] = at;
            }
            return at;
        }

        /// s..last are the openings in the wall below that have not been repeated yet, end is where the one before ended.
        /// Returns the first that is left of s..last.
        static int Opening(int[] c, int[] t, int o, int wall, int end, int s, int last)
        {
            bool placed = false;
            if (s < last)
            {
                int q = s;
                if (c[READ] == 0) while (q < last && (t[o + HBSchema.O_OFFSET] != t[q + HBSchema.O_OFFSET] || t[o + HBSchema.O_WIDTH] != t[q + HBSchema.O_WIDTH])) q += HBSchema.STRIDE;
                if (Bit(c, C_OTWIN, q < last ? 1 : 0) == 1)
                {
                    q = s + HBSchema.STRIDE * Num(c, C_OTWIN + 2, (q - s) / HBSchema.STRIDE);
                    if (q >= last) { Fail(c); return last; }
                    t[o + HBSchema.O_OFFSET] = t[q + HBSchema.O_OFFSET]; t[o + HBSchema.O_WIDTH] = t[q + HBSchema.O_WIDTH];
                    s = q + HBSchema.STRIDE; placed = true;
                    int same = 1;
                    for (int f = HBSchema.O_HEIGHT; f <= HBSchema.O_STYLE; f++) if (t[o + f] != t[q + f]) same = 0;
                    if (Bit(c, C_OTWIN + 1, same) == 1)
                    {
                        for (int f = HBSchema.O_HEIGHT; f <= HBSchema.O_STYLE; f++) t[o + f] = t[q + f];
                        return s;
                    }
                }
            }
            int type = Tree(c, C_OTYPE + t[wall + HBSchema.W_ROLE] * 8, 3, t[o + HBSchema.O_TYPE]), window = type == HBSchema.OP_WINDOW ? 1 : 0;
            t[o + HBSchema.O_TYPE] = type;
            t[o + HBSchema.O_HEIGHT] = Near(c, C_OSIZE + window * RB, L_HIGH + window, 2, t[o + HBSchema.O_HEIGHT]);
            t[o + HBSchema.O_SILL] = Near(c, C_OSIZE + (2 + window) * RB, L_SILL + window, 2, t[o + HBSchema.O_SILL]);
            t[o + HBSchema.O_HINGE] = Tree(c, C_HINGE + (window == 1 ? 4 : type == HBSchema.OP_PASSAGE ? 8 : 0), 2, t[o + HBSchema.O_HINGE]);
            t[o + HBSchema.O_STYLE] = Style(c, C_OSTYLE, 0, t[o + HBSchema.O_STYLE]);
            if (placed) return s;
            int w = Near(c, C_OSIZE + (4 + window) * RB, L_WIDTH + window, 2, t[o + HBSchema.O_WIDTH]), at = t[o + HBSchema.O_OFFSET];
            t[o + HBSchema.O_WIDTH] = w;
            int room = (int)HBStore.WallLength(t, wall) - w, mid = room / 2;
            if (mid >= end && Bit(c, C_OPLACE, at == mid ? 1 : 0) == 1) { t[o + HBSchema.O_OFFSET] = mid; return s; }
            int u = Unit(c, C_OPLACE + 1, at);
            t[o + HBSchema.O_OFFSET] = u * Span(c, at / u, (end + u - 1) / u, Div(room, u));
            return s;
        }

        static int Style(int[] c, int k, int guess, int v) { return Bit(c, k, v == guess ? 1 : 0) == 1 ? guess : Num(c, k + 1, v); }

        // ---------------------------------------------------------------- stairs and floors

        /// A multiple of 15 degrees. k has 5 contexts. Quarter turns count from the angle of the last piece, for houses at a slant.
        static int Turn(int[] c, int k, int v)
        {
            if (Bit(c, k, v % 90 == c[ANGLE] ? 1 : 0) == 1) return c[ANGLE] + 90 * Tree(c, k + 1, 2, v / 90);
            v = 15 * Span(c, v / 15, 0, 23);
            c[ANGLE] = v % 90;
            return v;
        }

        static void Stair(int[] c, int[] t, int o, int above)
        {
            int level = HBStore.At(t[o + HBSchema.LEVEL] - 1);
            int rise = above > 0 ? t[above + HBSchema.LV_ELEV] - t[level + HBSchema.LV_ELEV] : t[level + HBSchema.LV_HEIGHT] + 300;
            int x = Near(c, C_STAIR + 8 + 2 * LB, L_X, 0, t[o + HBSchema.X0]), y = Near(c, C_STAIR + 8 + 2 * LB + RB, L_Y, 1, t[o + HBSchema.Y0]);
            int dir = Turn(c, C_STAIR, t[o + HBSchema.S_DIR]), wide = Guess(c, C_STAIR + 5, C_STAIR + 8, 1000, t[o + HBSchema.S_WIDTH]);
            int steps = Div(rise + 189, 190);
            if (Bit(c, C_STAIR + 6, t[o + HBSchema.S_STEPS] == steps ? 1 : 0) == 0) steps = Span(c, t[o + HBSchema.S_STEPS], 0, 63);
            int run = Guess(c, C_STAIR + 7, C_STAIR + 8 + LB, (steps - 1) * 260, t[o + HBSchema.S_RUN]);
            t[o + HBSchema.X0] = x; t[o + HBSchema.Y0] = y; t[o + HBSchema.S_DIR] = dir; t[o + HBSchema.S_WIDTH] = wide; t[o + HBSchema.S_RUN] = run; t[o + HBSchema.S_STEPS] = steps;
            // the sides and the top are edges of the hole in the floor above
            if (dir % 180 == 0) { Push(c, L_Y, y + wide / 2); Push(c, L_Y, y - wide / 2); Push(c, L_X, dir == 0 ? x + run : x - run); }
            else if (dir % 90 == 0) { Push(c, L_X, x + wide / 2); Push(c, L_X, x - wide / 2); Push(c, L_Y, dir == 90 ? y + run : y - run); }
        }

        static void Floor(int[] c, int[] t, int o)
        {
            int type = Bit(c, C_FLOOR, t[o + HBSchema.FL_TYPE]), k = C_FLOOR + 3, all = 1;
            t[o + HBSchema.FL_TYPE] = type;
            for (int f = 0; f < 4; f++) if (t[o + HBSchema.X0 + f] != c[BOX + (f & 1) * 2 + (f >> 1)]) all = 0;
            if (c[BOX] < c[BOX + 1] && type == HBSchema.FLOOR_SOLID && Bit(c, C_FLOOR + 1, all) == 1) for (int f = 0; f < 4; f++) t[o + HBSchema.X0 + f] = c[BOX + (f & 1) * 2 + (f >> 1)];
            else for (int f = 0; f < 4; f++) t[o + HBSchema.X0 + f] = Near(c, k + 2 * CB + f * RB, (f & 1) == 0 ? L_X : L_Y, f & 1, t[o + HBSchema.X0 + f]);
            int plain = Bit(c, C_FLOOR + 2, t[o + HBSchema.FL_SKEW0] == 0 && t[o + HBSchema.FL_SKEW1] == 0 ? 1 : 0);
            t[o + HBSchema.FL_SKEW0] = plain == 1 ? 0 : Coord(c, k, 2, t[o + HBSchema.FL_SKEW0]);
            t[o + HBSchema.FL_SKEW1] = plain == 1 ? 0 : Coord(c, k + CB, 2, t[o + HBSchema.FL_SKEW1]);
        }

        // ---------------------------------------------------------------- furniture and rooms

        /// The box around the walls of a level, and which run along y (axis 0: their x) and along x (axis 1).
        static void Around(int[] c, int[] t, int from, int to, int[] lines)
        {
            c[BOX] = 0; c[BOX + 1] = -1; c[BOX + 2] = 0; c[BOX + 3] = -1;
            lines[0] = 0; lines[LINES] = 0;
            for (int o = from; o < to; o += HBSchema.STRIDE)
            {
                Wider(c, t, o);
                for (int a = 0; a < 2; a++)
                {
                    int v = t[o + HBSchema.X0 + a], b = a * LINES, n = lines[b], i = 0;
                    if (v != t[o + HBSchema.X1 + a]) continue;
                    while (i < n && lines[b + 1 + i * 2] != v) i++;
                    if (i < n || b + 2 + n * 2 >= (a + 1) * LINES) continue;
                    lines[b + 1 + n * 2] = v; lines[b + 2 + n * 2] = t[o + HBSchema.W_THICK];
                    lines[b] = n + 1;
                }
            }
        }

        static void Piece(int[] c, int[] t, int o, int first, int[] lines)
        {
            int p = o - HBSchema.STRIDE, last = o > first ? t[p + HBSchema.U_TYPE] : 0;
            t[o + HBSchema.U_AUTO] = Bit(c, C_PIECE, t[o + HBSchema.U_AUTO]);
            int type = last + Num(c, C_PIECE + 16, t[o + HBSchema.U_TYPE] - last);
            if (type >= HBSchema.FURNITURE_TYPES) { Fail(c); return; }
            t[o + HBSchema.U_TYPE] = type;
            bool again = o > first && last == type;
            t[o + HBSchema.U_STYLE] = Style(c, C_PSTYLE, again ? t[p + HBSchema.U_STYLE] : 0, t[o + HBSchema.U_STYLE]);

            // the size of the one before, a usual one, or its own
            int size = -1;
            if (again && Bit(c, C_PSIZE, Sized(t, o, t[p + HBSchema.U_W], t[p + HBSchema.U_D], t[p + HBSchema.U_H]) ? 1 : 0) == 1)
            {
                t[o + HBSchema.U_W] = t[p + HBSchema.U_W]; t[o + HBSchema.U_D] = t[p + HBSchema.U_D]; t[o + HBSchema.U_H] = t[p + HBSchema.U_H];
            }
            else
            {
                if (c[READ] == 0)
                {
                    int all = HBCatalog.Presets(type);
                    for (int i = 0; i < all && size < 0; i++) if (Sized(t, o, HBCatalog.PresetSize(type, i, 0), HBCatalog.PresetSize(type, i, 1), HBCatalog.PresetSize(type, i, 2))) size = i;
                }
                int which = Num(c, C_PSIZE + 4, size == 0 ? 0 : size < 0 ? 1 : size + 1); // 0 the first, 1 its own, 2 the second and so on
                bool own = which == 1;
                if (which > 0) which--;
                if (which >= HBCatalog.Presets(type) && !own) { Fail(c); return; }
                for (int f = 0; f < 3; f++)
                {
                    int usual = own ? HBSchema.FurnitureSize(type, f) : HBCatalog.PresetSize(type, which, f);
                    t[o + HBSchema.U_W + f] = own ? Guess(c, C_PSIZE + 1 + f, C_PSIZE + 4 + NB + f * LB, usual, t[o + HBSchema.U_W + f]) : usual;
                }
            }

            int rot = Turn(c, C_PIECE + 2, t[o + HBSchema.U_ROT]);
            t[o + HBSchema.U_ROT] = rot;
            if (rot % 90 != 0)
            {
                t[o + HBSchema.X0] = Coord(c, C_PPOS + 1 + NB, 0, t[o + HBSchema.X0]);
                t[o + HBSchema.Y0] = Coord(c, C_PPOS + RB + 1 + NB, 1, t[o + HBSchema.Y0]);
                return;
            }
            int back = rot % 180 == 0 ? 0 : 1; // the axis it looks along
            t[o + HBSchema.X0 + back] = Place(c, t, o, first, back, rot < 180 ? 1 : -1, lines);
            t[o + HBSchema.X0 + 1 - back] = Place(c, t, o, first, 1 - back, 0, lines);
        }

        static bool Sized(int[] t, int o, int w, int d, int h) { return t[o + HBSchema.U_W] == w && t[o + HBSchema.U_D] == d && t[o + HBSchema.U_H] == h; }

        /// How far a piece reaches along an axis.
        static int Reach(int[] t, int o, int axis) { return t[o + ((t[o + HBSchema.U_ROT] % 180 == 0) == (axis == 0) ? HBSchema.U_D : HBSchema.U_W)]; }

        static int Half(int twice) { return (twice + 1) >> 1; } // half a millimetre goes up, as HBGrid.Round does

        /// Where a piece stands along an axis. way: 1 or -1 when its back is on that axis (which way it looks), 0 across.
        /// Likely against a wall, 15 mm off as HBPlace puts it, or in line with or touching a neighbour.
        static int Place(int[] c, int[] t, int o, int first, int axis, int way, int[] lines)
        {
            int n = 0, size = Reach(t, o, axis), v = t[o + HBSchema.X0 + axis], k = C_PPOS + (way == 0 ? RB : 0);
            if (way == 0)
            {
                int near = System.Math.Max(first, o - 20 * HBSchema.STRIDE);
                for (int p = o - HBSchema.STRIDE; p >= near; p -= HBSchema.STRIDE)
                {
                    int q = t[p + HBSchema.X0 + axis], both = t[p + HBSchema.U_ROT] % 90 == 0 ? Reach(t, p, axis) + size : 0;
                    c[CAND + n] = q; n++;
                    if (both > 0) { c[CAND + n] = Half(2 * q - both); c[CAND + n + 1] = Half(2 * q + both); n += 2; }
                }
            }
            for (int i = lines[axis * LINES] - 1; i >= 0; i--)
            {
                int at = 2 * lines[axis * LINES + 1 + i * 2], off = lines[axis * LINES + 2 + i * 2] + 30 + size;
                if (way >= 0) { c[CAND + n] = Half(at + off); n++; }
                if (way <= 0) { c[CAND + n] = Half(at - off); n++; }
            }
            int j = 0;
            if (c[READ] == 0) while (j < n && c[CAND + j] != v) j++;
            if (n > 0 && Bit(c, k, j < n ? 1 : 0) == 1)
            {
                j = Num(c, k + 1, j);
                if (j >= n) { Fail(c); return 0; }
                return c[CAND + j];
            }
            return Coord(c, k + 1 + NB, axis, v);
        }

        static void Room(int[] c, int[] t, int o)
        {
            t[o + HBSchema.X0] = Coord(c, C_ROOM + 32, 0, t[o + HBSchema.X0]);
            t[o + HBSchema.Y0] = Coord(c, C_ROOM + 32 + CB, 1, t[o + HBSchema.Y0]);
            t[o + HBSchema.T_USE] = Tree(c, C_ROOM, 5, t[o + HBSchema.T_USE]);
        }

        // ---------------------------------------------------------------- wiring and pipes

        static void Line(int[] c, int[] t, int o, bool first, int k)
        {
            int p = o - HBSchema.STRIDE, was = first ? 7 : t[p + HBSchema.R_TYPE], size = first ? 0 : t[p + HBSchema.R_SIZE];
            t[o + HBSchema.R_AUTO] = Bit(c, k + (first ? 0 : t[p + HBSchema.R_AUTO]), t[o + HBSchema.R_AUTO]);
            int type = Tree(c, k + 64 + (was & 7) * 8, 3, t[o + HBSchema.R_TYPE]);
            t[o + HBSchema.R_TYPE] = type;
            if (Bit(c, k + 2, t[o + HBSchema.R_SIZE] == size ? 1 : 0) == 0) size = Bit(c, k + 3, t[o + HBSchema.R_SIZE] == size + 1 ? 1 : 0) == 1 ? size + 1 : Num(c, k + 128, t[o + HBSchema.R_SIZE]);
            t[o + HBSchema.R_SIZE] = size;
            // most run along one axis, and start or end where another one did
            int moved = 0, line = type == 0 || k > C_LINE ? 0 : 1;
            for (int a = 0; a < 3; a++)
            {
                int f = a == 0 ? HBSchema.X0 : a == 1 ? HBSchema.Y0 : HBSchema.R_Z0, to = f + HBSchema.R_X1 - HBSchema.X0, q = k + 128 + NB + a * 2 * RB;
                int from = Near(c, q, L_X + a, a, t[o + f]);
                t[o + f] = from;
                if (Bit(c, k + 4 + line * 8 + a * 2 + moved, t[o + to] == from ? 1 : 0) == 1) t[o + to] = from;
                else { t[o + to] = Near(c, q + RB, L_X + a, a, t[o + to]); moved = 1; }
            }
        }
    }
}
