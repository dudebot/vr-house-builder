namespace HouseBuilder
{
    /// Reading and writing records in the layout table.
    public static class HBStore
    {
        public static int[] Create(int capacity, int grid, int gridSize)
        {
            int[] t = new int[HBSchema.HEADER + capacity * HBSchema.STRIDE];
            t[HBSchema.NEXT_ID] = 1;
            t[HBSchema.GRID_KIND] = grid;
            t[HBSchema.GRID_SIZE] = gridSize;
            return t;
        }

        public static int Count(int[] t) { return t[HBSchema.COUNT]; }
        public static int Capacity(int[] t) { return (t.Length - HBSchema.HEADER) / HBSchema.STRIDE; }
        /// Offset of the i-th record.
        public static int At(int i) { return HBSchema.HEADER + i * HBSchema.STRIDE; }

        /// Offset of the record with this id, or -1. Records stay sorted by id, so this is a binary search.
        public static int Find(int[] t, int id)
        {
            int lo = 0, hi = t[HBSchema.COUNT] - 1;
            while (lo <= hi)
            {
                int mid = (lo + hi) / 2;
                int o = HBSchema.HEADER + mid * HBSchema.STRIDE;
                int v = t[o];
                if (v == id) return o;
                if (v < id) lo = mid + 1; else hi = mid - 1;
            }
            return -1;
        }

        /// Adds or replaces the record held in src at offset s. False when the table is full.
        public static bool Put(int[] t, int[] src, int s)
        {
            int id = src[s];
            int o = Find(t, id);
            if (o < 0)
            {
                int n = t[HBSchema.COUNT];
                if (n >= Capacity(t)) return false;
                int i = n;
                while (i > 0 && t[HBSchema.HEADER + (i - 1) * HBSchema.STRIDE] > id) i--;
                o = HBSchema.HEADER + i * HBSchema.STRIDE;
                int len = (n - i) * HBSchema.STRIDE;
                if (len > 0) System.Array.Copy(t, o, t, o + HBSchema.STRIDE, len);
                t[HBSchema.COUNT] = n + 1;
            }
            System.Array.Copy(src, s, t, o, HBSchema.STRIDE);
            return true;
        }

        public static bool Delete(int[] t, int id)
        {
            int o = Find(t, id);
            if (o < 0) return false;
            int end = HBSchema.HEADER + t[HBSchema.COUNT] * HBSchema.STRIDE;
            int len = end - o - HBSchema.STRIDE;
            if (len > 0) System.Array.Copy(t, o + HBSchema.STRIDE, t, o, len);
            for (int i = end - HBSchema.STRIDE; i < end; i++) t[i] = 0;
            t[HBSchema.COUNT] = t[HBSchema.COUNT] - 1;
            return true;
        }

        public static bool Same(int[] a, int ao, int[] b, int bo)
        {
            for (int i = 0; i < HBSchema.STRIDE; i++) if (a[ao + i] != b[bo + i]) return false;
            return true;
        }

        public static double WallLength(int[] t, int w)
        {
            double dx = t[w + HBSchema.X1] - t[w + HBSchema.X0], dy = t[w + HBSchema.Y1] - t[w + HBSchema.Y0];
            return System.Math.Sqrt(dx * dx + dy * dy);
        }

        /// Cosine of a whole number of degrees that is a multiple of 15; other angles round to one.
        /// A table, not Math.Cos, so every host gets the same bits.
        public static double Cos(int deg)
        {
            int d = deg % 360;
            if (d < 0) d += 360;
            int k = (d + 7) / 15 % 24;
            if (k > 12) k = 24 - k;
            double s = 1;
            if (k > 6) { k = 12 - k; s = -1; }
            double c = 0;
            if (k == 0) c = 1;
            else if (k == 1) c = 0.9659258262890683;
            else if (k == 2) c = 0.8660254037844386;
            else if (k == 3) c = 0.7071067811865476;
            else if (k == 4) c = 0.5;
            else if (k == 5) c = 0.25881904510252074;
            return s * c;
        }

        public static double Sin(int deg) { return Cos(deg - 90); }
    }
}
