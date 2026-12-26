namespace HouseBuilder
{
    /// The byte form used for sync, saving and copying out of the world, and its text form.
    /// Version 2 may add 64 to the kind of a record (drawn by HBServices); version 1 never does and reads the same.
    /// Version 3 adds the styles of openings and furniture, and two bytes after the header: north and what HBServices is wanted for.
    /// The text people copy is HBCode; this one's text form is only for older codes.
    public static class HBPack
    {
        public const int VERSION = 3, HEAD = 18;
        public const int OK = 0, BAD_MAGIC = 1, BAD_VERSION = 2, TRUNCATED = 3, BAD_SUM = 4, TOO_BIG = 5, BAD_RECORD = 6;

        // Variable length integers: 7 bits a byte, sign folded into the low bit. b[pos], returns the new pos.
        public static int WriteInt(byte[] b, int pos, int v)
        {
            int z = v >= 0 ? v * 2 : -v * 2 - 1;
            while (z >= 128) { b[pos] = (byte)((z & 127) | 128); pos++; z = z >> 7; }
            b[pos] = (byte)z;
            return pos + 1;
        }

        /// Reads into r[0], returns the new position or -1 past the end.
        public static int ReadInt(byte[] b, int pos, int[] r)
        {
            int z = 0, shift = 0;
            while (true)
            {
                if (pos >= b.Length || shift > 28) return -1;
                int c = b[pos];
                pos++;
                z = z | ((c & 127) << shift);
                if (c < 128) break;
                shift += 7;
            }
            if (z < 0) return -1;
            r[0] = (z & 1) == 0 ? z >> 1 : -((z >> 1) + 1);
            return pos;
        }

        /// Second endpoints are stored relative to the first: straight walls then cost one byte.
        static int Base(int kind, int f)
        {
            if (kind == HBSchema.K_WALL || kind == HBSchema.K_FLOOR) return f == HBSchema.X1 ? HBSchema.X0 : f == HBSchema.Y1 ? HBSchema.Y0 : 0;
            if (kind == HBSchema.K_ELECTRICAL || kind == HBSchema.K_PLUMBING) return f == HBSchema.R_X1 ? HBSchema.X0 : f == HBSchema.R_Y1 ? HBSchema.Y0 : f == HBSchema.R_Z1 ? HBSchema.R_Z0 : 0;
            return 0;
        }

        const int AUTO = 64; // added to the kind of a record that HBServices drew
        static bool MayBeAuto(int kind) { return kind == HBSchema.K_ELECTRICAL || kind == HBSchema.K_PLUMBING || kind == HBSchema.K_FURNITURE; }

        public static int WriteRecord(byte[] b, int pos, int[] t, int o, int prevId)
        {
            int kind = t[o + HBSchema.KIND];
            b[pos] = (byte)(t[o + HBSchema.R_AUTO] == 1 && MayBeAuto(kind) ? kind + AUTO : kind); pos++;
            pos = WriteInt(b, pos, t[o] - prevId);
            pos = WriteInt(b, pos, t[o + HBSchema.LEVEL]);
            int end = HBSchema.F + HBSchema.FieldCount(kind);
            for (int f = HBSchema.F; f < end; f++)
            {
                int rel = Base(kind, f);
                pos = WriteInt(b, pos, rel == 0 ? t[o + f] : t[o + f] - t[o + rel]);
            }
            return pos;
        }

        public static int ReadRecord(byte[] b, int pos, int[] t, int o, int prevId, int[] r) { return ReadRecordOf(VERSION, b, pos, t, o, prevId, r); }

        static int ReadRecordOf(int version, byte[] b, int pos, int[] t, int o, int prevId, int[] r)
        {
            if (pos >= b.Length) return -1;
            int kind = b[pos]; pos++;
            int auto = kind >= AUTO ? 1 : 0;
            kind -= auto * AUTO;
            if (auto == 1 && !MayBeAuto(kind)) return -1;
            int n = HBSchema.FieldCountIn(version, kind);
            if (n == 0) return -1;
            for (int f = HBSchema.F; f < HBSchema.STRIDE; f++) t[o + f] = 0;
            t[o + HBSchema.KIND] = kind;
            t[o + HBSchema.R_AUTO] = auto;
            pos = ReadInt(b, pos, r); if (pos < 0) return -1;
            t[o] = prevId + r[0];
            pos = ReadInt(b, pos, r); if (pos < 0) return -1;
            t[o + HBSchema.LEVEL] = r[0];
            for (int f = HBSchema.F; f < HBSchema.F + n; f++)
            {
                pos = ReadInt(b, pos, r); if (pos < 0) return -1;
                int rel = Base(kind, f);
                t[o + f] = rel == 0 ? r[0] : r[0] + t[o + rel];
            }
            return pos;
        }

        /// Adler-style sum over b[from..to) written into b[at..at+4).
        static void Sum(byte[] b, int from, int to, int[] r)
        {
            int s1 = 1, s2 = 0;
            for (int i = from; i < to; i++) { s1 = (s1 + b[i]) % 65521; s2 = (s2 + s1) % 65521; }
            r[0] = s1; r[1] = s2;
        }

        static void W16(byte[] b, int p, int v) { b[p] = (byte)(v & 255); b[p + 1] = (byte)((v >> 8) & 255); }
        static int R16(byte[] b, int p) { return b[p] + b[p + 1] * 256; }

        /// Whole layout to bytes: 18 byte header, 2 bytes of north and services, records, nothing else.
        public static byte[] Pack(int[] t)
        {
            int n = t[HBSchema.COUNT];
            byte[] b = new byte[HEAD + 2 + n * 52];
            b[0] = 72; b[1] = 66; b[2] = (byte)VERSION; b[3] = (byte)t[HBSchema.GRID_KIND];
            W16(b, 4, t[HBSchema.GRID_SIZE]);
            W16(b, 6, t[HBSchema.BASELINE] & 65535);
            W16(b, 8, t[HBSchema.REVISION] & 65535); W16(b, 10, (t[HBSchema.REVISION] >> 16) & 32767);
            W16(b, 12, t[HBSchema.NEXT_ID]);
            W16(b, HEAD, t[HBSchema.NORTH] + t[HBSchema.WANTS] * 512);
            int pos = HEAD + 2, prev = 0;
            for (int i = 0; i < n; i++)
            {
                int o = HBSchema.HEADER + i * HBSchema.STRIDE;
                pos = WriteRecord(b, pos, t, o, prev);
                prev = t[o];
            }
            int[] r = new int[2];
            Sum(b, HEAD, pos, r);
            for (int i = 0; i < 14; i++) r[0] = (r[0] + b[i] * (i + 1)) % 65521;
            W16(b, 14, r[0]); W16(b, 16, r[1]);
            byte[] exact = new byte[pos];
            System.Array.Copy(b, 0, exact, 0, pos);
            return exact;
        }

        /// Checks the header and checksum without touching any table.
        public static int Check(byte[] b)
        {
            if (b.Length < HEAD || (b[2] >= 3 && b.Length < HEAD + 2)) return TRUNCATED;
            if (b[0] != 72 || b[1] != 66) return BAD_MAGIC;
            if (b[2] < 1 || b[2] > VERSION) return BAD_VERSION;
            int[] r = new int[2];
            Sum(b, HEAD, b.Length, r);
            for (int i = 0; i < 14; i++) r[0] = (r[0] + b[i] * (i + 1)) % 65521;
            if (R16(b, 14) != r[0] || R16(b, 16) != r[1]) return BAD_SUM;
            return OK;
        }

        public static int BaselineOf(byte[] b) { return R16(b, 6); }
        public static int RevisionOf(byte[] b) { return R16(b, 8) + R16(b, 10) * 65536; }

        /// Fills t from bytes. t is only changed when the result is OK.
        public static int Unpack(byte[] b, int[] t)
        {
            int code = Check(b);
            if (code != OK) return code;
            int cap = HBStore.Capacity(t);
            int[] n = new int[t.Length];
            int[] r = new int[1];
            int more = b[2] >= 3 ? R16(b, HEAD) : 0, pos = b[2] >= 3 ? HEAD + 2 : HEAD, prev = 0, count = 0;
            while (pos < b.Length)
            {
                if (count >= cap) return TOO_BIG;
                int o = HBSchema.HEADER + count * HBSchema.STRIDE;
                pos = ReadRecordOf(b[2], b, pos, n, o, prev, r);
                if (pos < 0) return BAD_RECORD;
                if (n[o] <= prev) return BAD_RECORD;
                prev = n[o];
                count++;
            }
            n[HBSchema.COUNT] = count;
            n[HBSchema.GRID_KIND] = b[3];
            n[HBSchema.GRID_SIZE] = R16(b, 4);
            n[HBSchema.BASELINE] = R16(b, 6);
            n[HBSchema.REVISION] = RevisionOf(b);
            n[HBSchema.NEXT_ID] = R16(b, 12);
            n[HBSchema.NORTH] = more & 511; n[HBSchema.WANTS] = more >> 9;
            if (n[HBSchema.NORTH] > 359 || n[HBSchema.WANTS] > 3 || n[HBSchema.NEXT_ID] <= prev || n[HBSchema.GRID_SIZE] < 1 || n[HBSchema.GRID_KIND] > 1) return BAD_RECORD;
            System.Array.Copy(n, 0, t, 0, t.Length);
            return OK;
        }

        // ---- text form, for copying a house out of the world by hand or through the log ----

        const string DIGITS = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_";

        /// Three bytes to four characters, no padding.
        public static string ToText(byte[] b, int from, int len)
        {
            string s = "";
            int end = from + len;
            for (int i = from; i < end; i += 3)
            {
                int v = b[i] * 65536 + (i + 1 < end ? b[i + 1] * 256 : 0) + (i + 2 < end ? b[i + 2] : 0);
                s = s + DIGITS[(v >> 18) & 63] + DIGITS[(v >> 12) & 63];
                if (i + 1 < end) s = s + DIGITS[(v >> 6) & 63];
                if (i + 2 < end) s = s + DIGITS[v & 63];
            }
            return s;
        }

        static int Digit(char c)
        {
            int v = (int)c;
            if (v >= 65 && v <= 90) return v - 65;
            if (v >= 97 && v <= 122) return v - 71;
            if (v >= 48 && v <= 57) return v + 4;
            if (v == 45) return 62;
            if (v == 95) return 63;
            return -1;
        }

        /// Ignores anything that is not a digit of the code, so line breaks and spaces do no harm.
        public static byte[] FromText(string s)
        {
            int n = 0, len = s.Length;
            int[] d = new int[len];
            for (int i = 0; i < len; i++) { int v = Digit(s[i]); if (v >= 0) { d[n] = v; n++; } }
            int bytes = n / 4 * 3 + (n % 4 == 3 ? 2 : n % 4 == 2 ? 1 : 0);
            byte[] b = new byte[bytes];
            int k = 0;
            for (int i = 0; i + 1 < n; i += 4)
            {
                int v = d[i] * 262144 + d[i + 1] * 4096 + (i + 2 < n ? d[i + 2] * 64 : 0) + (i + 3 < n ? d[i + 3] : 0);
                b[k] = (byte)((v >> 16) & 255); k++;
                if (i + 2 < n) { b[k] = (byte)((v >> 8) & 255); k++; }
                if (i + 3 < n) { b[k] = (byte)(v & 255); k++; }
            }
            return b;
        }
    }
}
