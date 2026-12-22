namespace HouseBuilder
{
    /// What to do with each network message. The object owner is the only one who numbers edits.
    /// State is (baseline, revision): the baseline goes up when a new owner takes over or a saved
    /// house is loaded, so two histories can never be mistaken for each other.
    public static class HBSync
    {
        public const int IGNORE = 0, APPLIED = 1, NEED_SNAPSHOT = 2, REJECTED = 3;
        public const int UNDO_FLAG = 1;

        /// Baselines are 16 bit and wrap; newer means less than half the circle ahead.
        public static bool Newer(int a, int b)
        {
            int d = (a - b) & 65535;
            return d > 0 && d < 32768;
        }

        /// Owner: checks and applies a request. result[0] gets the rule code. Returns the bytes to
        /// broadcast (ids filled in), or null when refused. expect, when given, is what the request takes
        /// for granted (see HBEdit.Expect), or for an undo the batch being undone; if any of it changed
        /// since, the request is refused. undo receives the reverse batch.
        public static byte[] Accept(int[] t, byte[] request, byte[] expect, int[] result, int[] undo)
        {
            int[] ops = HBEdit.FromBytes(request);
            if (ops[0] == 0) { result[0] = HBRules.BAD_EDIT; return null; }
            if (expect != null && expect.Length > 0)
            {
                int[] was = HBEdit.FromBytes(expect);
                if (was[0] == 0 || !HBEdit.Untouched(t, was)) { result[0] = HBRules.STALE; return null; }
            }
            result[0] = HBEdit.Apply(t, ops, undo);
            if (result[0] != HBRules.OK) return null;
            return HBEdit.ToBytes(ops);
        }

        /// Everyone else: an edit the owner numbered (baseline, revision). undo receives the reverse
        /// batch when it was applied and may be sized with NewBatch(MAX_OPS).
        public static int Receive(int[] t, int baseline, int revision, byte[] edit, int[] undo)
        {
            if (baseline != t[HBSchema.BASELINE]) return Newer(baseline, t[HBSchema.BASELINE]) ? NEED_SNAPSHOT : IGNORE;
            int have = t[HBSchema.REVISION];
            if (revision <= have) return IGNORE;
            if (revision != have + 1) return NEED_SNAPSHOT;
            int[] ops = HBEdit.FromBytes(edit);
            if (ops[0] == 0) return NEED_SNAPSHOT;
            // The owner's ids are final, so they can lie beyond this copy's next id.
            for (int i = 0; i < ops[0]; i++)
            {
                int p = 1 + i * HBEdit.OPSTRIDE;
                if (ops[p] == HBEdit.OP_PUT && ops[p + 1] >= t[HBSchema.NEXT_ID]) t[HBSchema.NEXT_ID] = ops[p + 1] + 1;
            }
            return HBEdit.Apply(t, ops, undo) == HBRules.OK ? APPLIED : NEED_SNAPSHOT;
        }

        /// A snapshot arrived. Loads it if it is a newer history, or further along the same one.
        /// first loads it whatever its number: for a client that has nothing yet.
        public static int Snapshot(int[] t, byte[] snap, bool first)
        {
            if (HBPack.Check(snap) != HBPack.OK) return NEED_SNAPSHOT;
            int b = HBPack.BaselineOf(snap);
            bool take = first || Newer(b, t[HBSchema.BASELINE]) || (b == t[HBSchema.BASELINE] && HBPack.RevisionOf(snap) > t[HBSchema.REVISION]);
            if (!take) return IGNORE;
            return HBPack.Unpack(snap, t) == HBPack.OK ? APPLIED : NEED_SNAPSHOT;
        }

        /// New owner, or a loaded house: start a history nobody else can have.
        public static void NewBaseline(int[] t, int seen)
        {
            int b = t[HBSchema.BASELINE];
            if (Newer(seen, b)) b = seen;
            t[HBSchema.BASELINE] = (b + 1) & 65535;
        }
    }
}
