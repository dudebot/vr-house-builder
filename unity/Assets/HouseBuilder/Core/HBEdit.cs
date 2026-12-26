namespace HouseBuilder
{
    /// Every change is a small batch of operations that applies completely or not at all.
    /// ops[0] is the number of operations; each one is an op code followed by a record.
    /// New records use id 0, or a negative id when a later operation in the batch refers to them.
    public static class HBEdit
    {
        public const int OP_PUT = 1, OP_DELETE = 2, OP_GRID = 3;
        public const int OPSTRIDE = 13;
        public const int MAX_OPS = 400;
        public const int MAX_BYTES = 14500; // an edit travels with what it changes, in one 15 KB event

        public static int[] NewBatch(int max) { return new int[1 + max * OPSTRIDE]; }
        public static int OpAt(int i) { return 1 + i * OPSTRIDE; }

        /// Appends an operation and returns the offset of its (empty) record, or -1 when full.
        public static int Add(int[] ops, int op, int id, int kind, int level)
        {
            int p = 1 + ops[0] * OPSTRIDE;
            if (p + OPSTRIDE > ops.Length) return -1;
            for (int i = 0; i < OPSTRIDE; i++) ops[p + i] = 0;
            ops[p] = op; ops[p + 1] = id; ops[p + 2] = kind; ops[p + 3] = level;
            ops[0] = ops[0] + 1;
            return p + 1;
        }

        public static void AddWall(int[] ops, int id, int level, int x0, int y0, int x1, int y1, int height, int thick, int role)
        {
            int r = Add(ops, OP_PUT, id, HBSchema.K_WALL, level);
            if (r < 0) return;
            ops[r + HBSchema.X0] = x0; ops[r + HBSchema.Y0] = y0; ops[r + HBSchema.X1] = x1; ops[r + HBSchema.Y1] = y1;
            ops[r + HBSchema.W_HEIGHT] = height; ops[r + HBSchema.W_THICK] = thick; ops[r + HBSchema.W_ROLE] = role;
        }

        public static void AddOpening(int[] ops, int id, int level, int wall, int offset, int width, int height, int sill, int type)
        {
            int r = Add(ops, OP_PUT, id, HBSchema.K_OPENING, level);
            if (r < 0) return;
            ops[r + HBSchema.O_WALL] = wall; ops[r + HBSchema.O_OFFSET] = offset; ops[r + HBSchema.O_WIDTH] = width;
            ops[r + HBSchema.O_HEIGHT] = height; ops[r + HBSchema.O_SILL] = sill; ops[r + HBSchema.O_TYPE] = type;
        }

        /// Copies an existing record into the batch so its fields can be changed. Offset or -1.
        public static int AddCopy(int[] ops, int[] t, int id)
        {
            int o = HBStore.Find(t, id);
            if (o < 0) return -1;
            int r = Add(ops, OP_PUT, id, 0, 0);
            if (r >= 0) System.Array.Copy(t, o, ops, r, HBSchema.STRIDE);
            return r;
        }

        /// Deletes a record and whatever hangs on it: a wall takes its openings along.
        public static bool AddDelete(int[] ops, int[] t, int id)
        {
            int end = HBStore.At(t[HBSchema.COUNT]);
            for (int p = HBSchema.HEADER; p < end; p += HBSchema.STRIDE)
                if (t[p + HBSchema.KIND] == HBSchema.K_OPENING && t[p + HBSchema.O_WALL] == id)
                    if (Add(ops, OP_DELETE, t[p], 0, 0) < 0) return false;
            return Add(ops, OP_DELETE, id, 0, 0) >= 0;
        }

        static void Raw(int[] t, int[] ops)
        {
            for (int i = 0; i < ops[0]; i++)
            {
                int p = 1 + i * OPSTRIDE;
                if (ops[p] == OP_PUT) HBStore.Put(t, ops, p + 1);
                else if (ops[p] == OP_DELETE) HBStore.Delete(t, ops[p + 1]);
                else { t[HBSchema.GRID_KIND] = ops[p + 1 + HBSchema.F]; t[HBSchema.GRID_SIZE] = ops[p + 2 + HBSchema.F]; t[HBSchema.NORTH] = ops[p + 3 + HBSchema.F]; t[HBSchema.WANTS] = ops[p + 4 + HBSchema.F]; }
            }
        }

        /// Changes what belongs to the house as a whole: grid, north, and which services HBServices drew.
        public static void AddHeader(int[] ops, int grid, int size, int north, int wants)
        {
            int r = Add(ops, OP_GRID, 0, 0, 0);
            if (r < 0) return;
            ops[r + HBSchema.F] = grid; ops[r + HBSchema.F + 1] = size; ops[r + HBSchema.F + 2] = north; ops[r + HBSchema.F + 3] = wants;
        }

        static int Named(int[] named, int names, int id)
        {
            for (int i = 0; i < names; i++) if (named[i * 2] == id) return named[i * 2 + 1];
            return id;
        }

        /// What a batch would do: scratch becomes the house afterwards and tmp the batch with its final
        /// ids. ops and t stay as they are. scratch must be as long as t.
        public static int Try(int[] t, int[] ops, int[] scratch, int[] tmp, int[] undo)
        {
            System.Array.Copy(t, 0, scratch, 0, t.Length);
            int len = 1 + ops[0] * OPSTRIDE;
            if (len > tmp.Length) return HBRules.TOO_MUCH;
            System.Array.Copy(ops, 0, tmp, 0, len);
            return Apply(scratch, tmp, undo);
        }

        /// Ids a finished batch put in place. Returns how many.
        public static int Touched(int[] ops, int[] ids) { return Ids(ops, OP_PUT, ids); }
        /// Ids a finished batch deleted.
        public static int Gone(int[] ops, int[] ids) { return Ids(ops, OP_DELETE, ids); }

        static int Ids(int[] ops, int op, int[] ids)
        {
            int n = 0;
            for (int i = 0; i < ops[0] && n < ids.Length; i++)
            {
                int p = 1 + i * OPSTRIDE;
                if (ops[p] == op) { ids[n] = ops[p + 1]; n++; }
            }
            return n;
        }

        /// True when a batch, with the state it expects, or its undo would not fit in one network event.
        public static bool TooBig(int[] t, int[] ops)
        {
            if (ops[0] > MAX_OPS) return true;
            if (ops[0] * 2 * 53 <= MAX_BYTES) return false;
            int[] e = Expect(t, ops);
            // the undo puts the old records back, deletes the new ones, and carries the edit itself along as what it expects
            return ToBytes(ops).Length + ToBytes(e).Length + 4 * (ops[0] - e[0]) > MAX_BYTES;
        }

        /// Applies ops to t. On success ops holds the final ids, undo holds the reverse batch and the
        /// revision goes up by one. On failure t is exactly as before and the rule code comes back.
        /// undo must have room for as many operations as ops.
        public static int Apply(int[] t, int[] ops, int[] undo)
        {
            int n = ops[0];
            if (n < 1 || n > MAX_OPS || 1 + n * OPSTRIDE > ops.Length || 1 + n * OPSTRIDE > undo.Length) return HBRules.BAD_EDIT;
            int next = t[HBSchema.NEXT_ID];
            int code = HBRules.OK;

            // 1. give new records their ids
            int[] named = new int[n * 2];
            int names = 0;
            for (int i = 0; i < n; i++)
            {
                int p = 1 + i * OPSTRIDE;
                if (ops[p] < OP_PUT || ops[p] > OP_GRID) { t[HBSchema.NEXT_ID] = next; return HBRules.BAD_EDIT; }
                int id = ops[p + 1];
                if (ops[p] != OP_PUT) continue;
                if (id > 0)
                {
                    // an id keeps its kind for good: a wall never turns into a chair, not even by way of a delete
                    int was = HBStore.Find(t, id);
                    if (id >= next || (was >= 0 && t[was + HBSchema.KIND] != ops[p + 1 + HBSchema.KIND])) { t[HBSchema.NEXT_ID] = next; return id >= next ? HBRules.NO_SUCH_ID : HBRules.BAD_EDIT; }
                    continue;
                }
                if (t[HBSchema.NEXT_ID] > 65000) { t[HBSchema.NEXT_ID] = next; return HBRules.TABLE_FULL; }
                int fresh = t[HBSchema.NEXT_ID];
                t[HBSchema.NEXT_ID] = fresh + 1;
                ops[p + 1] = fresh;
                if (id < 0) { named[names * 2] = id; named[names * 2 + 1] = fresh; names++; }
            }
            for (int i = 0; i < n && names > 0; i++)
            {
                int p = 1 + i * OPSTRIDE;
                if (ops[p] != OP_PUT) continue;
                if (ops[p + 1 + HBSchema.LEVEL] < 0) ops[p + 1 + HBSchema.LEVEL] = Named(named, names, ops[p + 1 + HBSchema.LEVEL]);
                if (ops[p + 1 + HBSchema.KIND] == HBSchema.K_OPENING && ops[p + 1 + HBSchema.O_WALL] < 0) ops[p + 1 + HBSchema.O_WALL] = Named(named, names, ops[p + 1 + HBSchema.O_WALL]);
            }

            // 2. apply, writing the reverse operation for each one from the back
            undo[0] = n;
            int done = 0;
            for (int i = 0; i < n && code == HBRules.OK; i++)
            {
                int p = 1 + i * OPSTRIDE, u = 1 + (n - 1 - i) * OPSTRIDE;
                for (int k = 0; k < OPSTRIDE; k++) undo[u + k] = 0;
                if (ops[p] == OP_GRID)
                {
                    int gk = ops[p + 1 + HBSchema.F], gs = ops[p + 2 + HBSchema.F], gn = ops[p + 3 + HBSchema.F], gw = ops[p + 4 + HBSchema.F];
                    if (gk < 0 || gk > 1 || gs < 10 || gs > 2000 || gn < 0 || gn > 359 || gw < 0 || gw > 3) { code = HBRules.BAD_SIZE; break; }
                    undo[u] = OP_GRID;
                    undo[u + 1 + HBSchema.F] = t[HBSchema.GRID_KIND]; undo[u + 2 + HBSchema.F] = t[HBSchema.GRID_SIZE]; undo[u + 3 + HBSchema.F] = t[HBSchema.NORTH]; undo[u + 4 + HBSchema.F] = t[HBSchema.WANTS];
                    t[HBSchema.GRID_KIND] = gk; t[HBSchema.GRID_SIZE] = gs; t[HBSchema.NORTH] = gn; t[HBSchema.WANTS] = gw;
                    done++;
                    continue;
                }
                int id = ops[p + 1];
                int o = HBStore.Find(t, id);
                if (ops[p] == OP_DELETE && o < 0) { code = HBRules.NO_SUCH_ID; break; }
                if (o >= 0) { undo[u] = OP_PUT; System.Array.Copy(t, o, undo, u + 1, HBSchema.STRIDE); }
                else { undo[u] = OP_DELETE; undo[u + 1] = id; }
                if (ops[p] == OP_DELETE) HBStore.Delete(t, id);
                else if (!HBStore.Put(t, ops, p + 1)) { code = HBRules.TABLE_FULL; break; }
                done++;
            }

            // 3. check what was touched, now that the whole batch is in place
            for (int i = 0; i < n && code == HBRules.OK; i++)
            {
                int p = 1 + i * OPSTRIDE;
                if (ops[p] == OP_GRID) continue;
                int id = ops[p + 1];
                int o = HBStore.Find(t, id);
                if (o < 0)
                {
                    // only levels and walls carry other records, and looking for those walks the whole house
                    int gone = undo[1 + (n - 1 - i) * OPSTRIDE + 1 + HBSchema.KIND];
                    if ((gone == HBSchema.K_LEVEL || gone == HBSchema.K_WALL) && HBRules.InUse(t, id)) code = HBRules.IN_USE;
                    continue;
                }
                code = HBRules.CheckRecord(t, o);
                int kind = t[o + HBSchema.KIND];
                if (code == HBRules.OK && kind == HBSchema.K_WALL)
                {
                    int end = HBStore.At(t[HBSchema.COUNT]);
                    for (int w = HBSchema.HEADER; w < end && code == HBRules.OK; w += HBSchema.STRIDE)
                        if (t[w + HBSchema.KIND] == HBSchema.K_OPENING && t[w + HBSchema.O_WALL] == id) code = HBRules.CheckRecord(t, w);
                }
            }

            if (code != HBRules.OK)
            {
                for (int i = n - done; i < n; i++)
                {
                    int u = 1 + i * OPSTRIDE;
                    if (undo[u] == OP_PUT) HBStore.Put(t, undo, u + 1);
                    else if (undo[u] == OP_DELETE) HBStore.Delete(t, undo[u + 1]);
                    else { t[HBSchema.GRID_KIND] = undo[u + 1 + HBSchema.F]; t[HBSchema.GRID_SIZE] = undo[u + 2 + HBSchema.F]; t[HBSchema.NORTH] = undo[u + 3 + HBSchema.F]; t[HBSchema.WANTS] = undo[u + 4 + HBSchema.F]; }
                }
                t[HBSchema.NEXT_ID] = next;
                return code;
            }
            t[HBSchema.REVISION] = t[HBSchema.REVISION] + 1;
            return HBRules.OK;
        }

        /// What a batch takes for granted: the present state of every record it changes or deletes. Sent
        /// along, so the referee can refuse a change that was worked out from an older house.
        public static int[] Expect(int[] t, int[] ops)
        {
            int[] e = NewBatch(System.Math.Max(1, ops[0]));
            for (int i = 0; i < ops[0]; i++)
            {
                int p = 1 + i * OPSTRIDE;
                if (ops[p] != OP_GRID && ops[p + 1] > 0) AddCopy(e, t, ops[p + 1]);
            }
            return e;
        }

        /// True while the table still holds exactly what this batch left behind, so its undo is safe.
        public static bool Untouched(int[] t, int[] ops)
        {
            for (int i = 0; i < ops[0]; i++)
            {
                int p = 1 + i * OPSTRIDE;
                bool last = true; // only the last operation on an id says how it ended
                for (int j = i + 1; j < ops[0]; j++) if (ops[1 + j * OPSTRIDE + 1] == ops[p + 1] && (ops[1 + j * OPSTRIDE] == OP_GRID) == (ops[p] == OP_GRID)) last = false;
                if (!last) continue;
                if (ops[p] == OP_GRID) { if (t[HBSchema.GRID_KIND] != ops[p + 1 + HBSchema.F] || t[HBSchema.GRID_SIZE] != ops[p + 2 + HBSchema.F] || t[HBSchema.NORTH] != ops[p + 3 + HBSchema.F] || t[HBSchema.WANTS] != ops[p + 4 + HBSchema.F]) return false; continue; }
                int o = HBStore.Find(t, ops[p + 1]);
                if (ops[p] == OP_DELETE) { if (o >= 0) return false; }
                else if (o < 0 || !HBStore.Same(t, o, ops, p + 1)) return false;
            }
            return true;
        }

        // ---- bytes, for network events ----

        public static byte[] ToBytes(int[] ops)
        {
            int n = ops[0];
            byte[] b = new byte[2 + n * 53];
            int pos = HBPack.WriteInt(b, 0, n);
            for (int i = 0; i < n; i++)
            {
                int p = 1 + i * OPSTRIDE;
                b[pos] = (byte)ops[p]; pos++;
                if (ops[p] == OP_PUT) pos = HBPack.WriteRecord(b, pos, ops, p + 1, 0);
                else if (ops[p] == OP_DELETE) pos = HBPack.WriteInt(b, pos, ops[p + 1]);
                else for (int f = 1; f <= 4; f++) pos = HBPack.WriteInt(b, pos, ops[p + f + HBSchema.F]);
            }
            byte[] exact = new byte[pos];
            System.Array.Copy(b, 0, exact, 0, pos);
            return exact;
        }

        /// The batch held in b, or an empty batch when the bytes are not one.
        public static int[] FromBytes(byte[] b)
        {
            int[] none = new int[1];
            int[] r = new int[1];
            int pos = HBPack.ReadInt(b, 0, r);
            if (pos < 0 || r[0] < 1 || r[0] > MAX_OPS) return none;
            int n = r[0];
            int[] ops = NewBatch(n);
            for (int i = 0; i < n; i++)
            {
                int p = 1 + i * OPSTRIDE;
                if (pos >= b.Length) return none;
                ops[p] = b[pos]; pos++;
                if (ops[p] == OP_PUT) { pos = HBPack.ReadRecord(b, pos, ops, p + 1, 0, r); if (pos < 0) return none; }
                else if (ops[p] == OP_DELETE) { pos = HBPack.ReadInt(b, pos, r); if (pos < 0) return none; ops[p + 1] = r[0]; }
                else if (ops[p] == OP_GRID)
                {
                    for (int f = 1; f <= 4; f++) { pos = HBPack.ReadInt(b, pos, r); if (pos < 0) return none; ops[p + f + HBSchema.F] = r[0]; }
                }
                else return none;
            }
            if (pos != b.Length) return none;
            ops[0] = n;
            return ops;
        }
    }
}
