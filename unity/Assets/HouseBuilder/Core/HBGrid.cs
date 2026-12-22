namespace HouseBuilder
{
    /// Square and hex grids behind the same four calls. UdonSharp has no interfaces, so the grid kind
    /// is the first argument instead of an object. Hex means the points of a triangular lattice: six
    /// directions 60 degrees apart, which is what walls along hexagon edges need.
    public static class HBGrid
    {
        public const int SQUARE = 0, HEX = 1;
        const double ROW = 0.8660254037844386; // sqrt(3) / 2

        public static int Round(double v) { return (int)System.Math.Floor(v + 0.5); }

        public static int Directions(int grid) { return grid == HEX ? 6 : 4; }

        /// Lattice coordinates (a, b) of the grid point nearest to a position in mm.
        public static void ToCell(int grid, int size, double x, double y, int[] ab)
        {
            if (grid != HEX) { ab[0] = Round(x / size); ab[1] = Round(y / size); return; }
            // the nearest lattice point is on one of the two rows around y
            int row = (int)System.Math.Floor(y / (size * ROW));
            double best = -1;
            for (int r = row; r <= row + 1; r++)
            {
                double shift = r * 0.5;
                int a = Round(x / size - shift);
                double dx = (a + shift) * size - x, dy = r * ROW * size - y;
                double d = dx * dx + dy * dy;
                if (best < 0 || d < best) { best = d; ab[0] = a; ab[1] = r; }
            }
        }

        /// Position in mm of a lattice point.
        public static void ToPoint(int grid, int size, int a, int b, int[] xy)
        {
            if (grid != HEX) { xy[0] = a * size; xy[1] = b * size; return; }
            xy[0] = Round((a + b * 0.5) * size);
            xy[1] = Round(b * ROW * size);
        }

        /// Lattice step in direction dir, counted anticlockwise from +x.
        public static void Step(int grid, int dir, int[] ab)
        {
            if (grid != HEX)
            {
                ab[0] = dir == 0 ? 1 : dir == 2 ? -1 : 0;
                ab[1] = dir == 1 ? 1 : dir == 3 ? -1 : 0;
                return;
            }
            ab[0] = dir == 0 || dir == 5 ? 1 : dir == 2 || dir == 3 ? -1 : 0;
            ab[1] = dir == 1 || dir == 2 ? 1 : dir == 4 || dir == 5 ? -1 : 0;
        }

        public static void Snap(int grid, int size, double x, double y, int[] xy)
        {
            int[] ab = new int[2];
            ToCell(grid, size, x, y, ab);
            ToPoint(grid, size, ab[0], ab[1], xy);
        }

        /// Snaps the free end of a wall that starts at a grid point so the wall runs along a grid
        /// direction. The start stays put; the end lands on a grid point.
        public static void SnapEnd(int grid, int size, int x0, int y0, double x, double y, int[] xy)
        {
            int[] from = new int[2], step = new int[2], p = new int[2];
            ToCell(grid, size, x0, y0, from);
            double best = -1;
            int dirs = Directions(grid);
            for (int d = 0; d < dirs; d++)
            {
                Step(grid, d, step);
                ToPoint(grid, size, step[0], step[1], p);
                double len2 = (double)p[0] * p[0] + (double)p[1] * p[1];
                double t = ((x - x0) * p[0] + (y - y0) * p[1]) / len2;
                int n = Round(t);
                if (n < 1) continue;
                ToPoint(grid, size, from[0] + step[0] * n, from[1] + step[1] * n, p);
                double dx = p[0] - x, dy = p[1] - y, e = dx * dx + dy * dy;
                if (best < 0 || e < best) { best = e; xy[0] = p[0]; xy[1] = p[1]; }
            }
            if (best < 0) { xy[0] = x0; xy[1] = y0; }
        }
    }
}
