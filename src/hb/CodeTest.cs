namespace HouseBuilder;

/// The house code (HBCode): written and read back, damaged on purpose, and how long it gets.
public static class CodeTest
{
    static int[] New() => HBStore.Create(LayoutJson.Capacity, 0, 100);

    /// The house without ids: what refers to a level or wall says where that one is instead. Order does not count.
    static string Plain(int[] t, bool exact)
    {
        string At(int o, int from, int n) => string.Join(",", t[(o + from)..(o + from + n)]);
        int Id(int o, int f) => HBStore.Find(t, t[o + f]);
        int levels = 0; var no = new Dictionary<int, int>();
        for (int i = 0; i < HBStore.Count(t); i++) if (t[HBStore.At(i) + 1] == HBSchema.K_LEVEL) no[t[HBStore.At(i)]] = levels++;
        var all = new List<string>();
        for (int i = 0; i < HBStore.Count(t); i++)
        {
            int o = HBStore.At(i), kind = t[o + 1];
            if (!exact && kind >= HBSchema.K_FURNITURE && t[o + HBSchema.R_AUTO] == 1) continue;
            string s = kind + "|" + (kind == HBSchema.K_LEVEL ? no[t[o]] : no[t[o + 2]]) + "|";
            all.Add(s + (kind == HBSchema.K_OPENING ? At(Id(o, HBSchema.O_WALL), 3, 7) + "|" + At(o, 4, 7) : At(o, 3, HBSchema.FieldCount(kind)) + (kind is >= HBSchema.K_FURNITURE and <= HBSchema.K_PLUMBING ? "|" + t[o + HBSchema.R_AUTO] : "")));
        }
        all.Sort(StringComparer.Ordinal);
        return $"{t[HBSchema.GRID_KIND]},{t[HBSchema.GRID_SIZE]},{t[HBSchema.NORTH]},{HBCode.Wants(t)}\n" + string.Join("\n", all);
    }

    /// "" or what went wrong.
    static string Check(int[] t, int exact, Random r, out string code)
    {
        code = HBCode.Write(t, exact); if (code == "") return "not written";
        var u = New(); int said = HBCode.Read(code, u); if (said != 0) return "not read, " + said;
        if (Plain(t, exact == 1) != Plain(u, true)) return "another house came back";
        var packed = New(); if (HBPack.Unpack(HBPack.Pack(u), packed) != 0 || !packed.AsSpan().SequenceEqual(u)) return "packing lost something";
        if (!HBRules.CheckAll(u)) return "the rules refuse it";
        if (HBCode.Write(u, 1) != code) return "written again it is another code";
        // as chat programs hand it on
        string wild = "Look: `\"" + string.Join("\n  ", code.Chunk(37).Select(c => new string(c))) + "\"` nice, is it not? "; if (HBCode.Read(wild, u) != 0) return "not read from a chat";
        if (HBCode.Read(code.Replace("--", "\u2014"), u) != 0) return "not read with long dashes";
        var before = (int[])u.Clone();
        for (int k = 0; k < 6; k++)
        {
            int at = 4 + r.Next(code.Length - 4); string bad = k < 3 ? code[..at] : code[..at] + "ABCDEFGHabcdefgh0123-_"[r.Next(22)] + code[(at + 1)..];
            if (bad != code && HBCode.Read(bad, u) == 0) { if (Plain(t, exact == 1) == Plain(u, true)) { u = (int[])before.Clone(); continue; } return $"a damaged code was accepted ({(k < 3 ? "cut off" : "changed")} at {at} of {code.Length})"; } // -0 for 0 is still the same house
        }
        if (HBCode.Read(code[..^1], u) == 0) return "accepted without its last character";
        return u.AsSpan().SequenceEqual(before) ? "" : "a refused code changed the house";
    }

    public static int Random(int tries)
    {
        int wrong = 0, sizes = 0, drawn = 0, lines = 0, longest = 0, made = 0, records = 0; object gate = new();
        void Bad(string what) { lock (gate) { wrong++; if (wrong < 12) Console.WriteLine("WRONG " + what); } }
        Parallel.For(0, tries, seed =>
        {
            var r = new Random(seed); int[] t; try { t = Services.House(seed); } catch (Exception) { return; }
            Mess(t, r);
            string why = Check(t, 0, r, out var code); if (why != "") Bad($"house {seed}: {why}");
            why = Check(t, 1, r, out var all); if (why != "") Bad($"house {seed}, exact: {why}");
            lock (gate) { made++; sizes += code.Length; longest = Math.Max(longest, code.Length); records += HBStore.Count(t); }
            if (seed % 10 != 0) return;
            foreach (int what in new[] { HBServices.PLUMBING, HBServices.ELECTRIC }) Services.Run(t, what);
            why = Check(t, 0, r, out _); if (why != "") Bad($"house {seed} with wiring: {why}");
            why = Check(t, 1, r, out all); if (why != "") Bad($"house {seed} with wiring, exact: {why}");
            lock (gate) { drawn++; lines += all.Length; }
        });
        // houses from everywhere on the plot, sizes nobody uses: legal is enough
        for (int seed = 0; seed < tries / 4 + 1; seed++) { var r = new Random(seed); string why = Check(Odd(r), 1, r, out _); if (why != "") Bad($"odd house {seed}: {why}"); }
        // any text at all: an answer, no crash
        for (int seed = 0; seed < tries; seed++)
        {
            var r = new Random(seed); var s = "HB3." + new string(Enumerable.Range(0, r.Next(900)).Select(_ => "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_"[r.Next(64)]).ToArray());
            if (HBCode.Read(s, New()) == 0) Bad("noise is a house: " + s);
        }
        foreach (var (text, code) in new[] { ("", 3), ("hello", 3), ("HB3.", 3), ("HB4.AAAA", 2) }) if (HBCode.Read(text, New()) is var got && (got == 0 || (code == 2 && got != 2))) Bad($"\"{text}\" gives {got}");
        { var t = Services.House(1); var b = HBPack.Pack(t); var u = New(); if (HBCode.Read(HBPack.ToText(b, 0, b.Length), u) != 0 || Plain(t, true) != Plain(u, true)) Bad("the old text form is not read"); }
        { var t = Services.House(1); if (HBCode.Read(HBCode.Write(t, 1), HBStore.Create(20, 0, 100)) != HBPack.TOO_BIG) Bad("a house that does not fit is not called too big"); }
        foreach (var (name, code, sum) in Kept) { var t = New(); int got = HBCode.Read(code, t); if (got != 0 || Hash(t) != sum) Bad($"the code kept for \"{name}\" no longer reads as it did ({got}, {Hash(t)}). Codes people saved would break: change HBCode.PREFIX or take the change back"); }
        Console.WriteLine($"{(wrong == 0 ? "ok   " : "WRONG")} {made} random houses of {records / Math.Max(1, made)} records written and read back: {sizes / Math.Max(1, made)} characters on average, longest {longest}; {drawn} with every drawn line: {lines / Math.Max(1, drawn)}");
        return wrong == 0 ? 0 : 1;
    }

    static string Hash(int[] t) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.ASCII.GetBytes(Plain(t, true))))[..12];
    // Codes as somebody may have saved them. Made with: hb code FILE OUT
    static readonly (string, string, string)[] Kept =
    {
        ("example house", "HB3.ggHnUFd1DObdF1A1FTMkFs1xyw9QarycofbfXM3ovZnvYnrfijIGrkLKQWuJ7pKOHkyZnUUyaQ40Yot71MJGD8ze1S_iXWWUlCunltMzvHFTw1KQMK3X7hlB_FsqupJzvuNhQ7E-d-8pzveO4d3xKvNbdFR_YPHoqt9EgsH7HGA5n829dsJWTxYXRgBa4V8igCr41xjJXHLoCbDJ45EPAuPw6hxPnbH5XMtPYVRfqoGg", "0B3CF65B5E09"),
        ("hexagon cabin", "HB3.Z_2bRqJ-X-cuLZEzlTK8f-Vu4gVH9CVyTtbfxdIRhUxy7hCO4g3QnBlx5eE0jPRramKmF6DUGM_xePZaf", "10ED39873A39"),
        ("bad luck house", "HB3.mgIMS5mbhcKeX3Bq-fUzQ9DIB4O9MybGOcERQ4RmAaxQTEFIUd92r3Ppzj9sUSDirW8sZn8QnowwQIBnFNIVfuurnakGtBA8MZ-eQhvVd72rMAk3ZLFpaRLwVKjhYsk3eOyPBxZ0TpycsCrZUDOPBk-TExRdLV3unVdKGmoOq26dv3Q3EJgO4EwGl46aL3zPzPAJISM4pEe8ajw_YWAz", "9CC6345E7CA1"),
    };

    /// What the makers of random houses do not do: styles, tags, north, pieces moved a little.
    static void Mess(int[] t, Random r)
    {
        t[HBSchema.NORTH] = r.Next(3) == 0 ? r.Next(360) : 0; t[HBSchema.GRID_SIZE] = r.Next(3) switch { 0 => 100, 1 => 50, _ => r.Next(10, 2001) }; t[HBSchema.WANTS] = r.Next(4);
        var ops = HBEdit.NewBatch(1); var undo = HBEdit.NewBatch(1);
        for (int k = r.Next(12); k > 0; k--)
        {
            ops[0] = 0; int o = HBStore.At(r.Next(HBStore.Count(t))), kind = t[o + 1];
            if (r.Next(4) == 0) { int q = HBEdit.Add(ops, HBEdit.OP_PUT, 0, HBSchema.K_ROOM, t[HBStore.At(0)]); ops[q + 3] = r.Next(12000); ops[q + 4] = r.Next(9000); ops[q + 5] = r.Next(HBSchema.USES); }
            else if (kind == HBSchema.K_LEVEL) continue;
            else { int q = HBEdit.AddCopy(ops, t, t[o]); if (kind == HBSchema.K_FURNITURE || kind == HBSchema.K_OPENING) ops[q + 10] = r.Next(HBSchema.MAX_STYLES); ops[q + 3 + r.Next(6)] += r.Next(-60, 60); if (kind == HBSchema.K_FURNITURE) ops[q + 5] = r.Next(24) * 15; }
            HBEdit.Apply(t, ops, undo);
        }
    }

    /// Legal records with values from the whole range.
    static int[] Odd(Random r)
    {
        var h = new HouseMaker(r.Next(2), r.Next(10, 2001)); var t = h.T; t[HBSchema.NORTH] = r.Next(360); var ops = HBEdit.NewBatch(1); var undo = HBEdit.NewBatch(1); int L = HBRules.LIMIT;
        int P() => r.Next(-L, L + 1); int Any(int kind) { var a = Enumerable.Range(0, HBStore.Count(t)).Select(HBStore.At).Where(o => t[o + 1] == kind).ToArray(); return a.Length == 0 ? 0 : t[a[r.Next(a.Length)]]; }
        for (int k = 0; k < 120; k++)
        {
            int kind = k < 3 ? 1 : r.Next(1, HBSchema.KINDS), wall = Any(2); if (kind == 3 && wall == 0) continue; ops[0] = 0;
            int o = HBEdit.Add(ops, HBEdit.OP_PUT, 0, kind, kind == 1 ? 0 : kind == 3 ? t[HBStore.Find(t, wall) + 2] : Any(1)), x = P(), y = P();
            int[] f = kind switch
            {
                1 => new[] { r.Next(-10000, 20001), r.Next(2000, 6001), r.Next(0, 1001) }, 2 => new[] { x, y, r.Next(3) == 0 ? x : P(), P(), r.Next(300, 6001), r.Next(50, 501), r.Next(2) },
                3 => new[] { wall, r.Next(0, (int)HBStore.WallLength(t, HBStore.Find(t, wall))), r.Next(300, 6001), r.Next(300, 2000), r.Next(0, 2000), r.Next(5), r.Next(4), r.Next(32) },
                4 => new[] { x, y, Math.Min(L, x + r.Next(100, 20000)), Math.Min(L, y + r.Next(100, 20000)), r.Next(2), r.Next(2) == 0 ? 0 : r.Next(-900, 900), r.Next(-900, 900) },
                5 => new[] { x, y, r.Next(24) * 15, r.Next(600, 3001), r.Next(500, 10001), r.Next(2, 41) }, 6 => new[] { x, y, r.Next(24) * 15, r.Next(HBSchema.FURNITURE_TYPES), r.Next(100, 6001), r.Next(100, 6001), r.Next(10, 4001), r.Next(32), r.Next(2) },
                9 => new[] { x, y, r.Next(HBSchema.USES) }, _ => new[] { x, y, r.Next(-2000, 8001), r.Next(3) == 0 ? x : P(), P(), r.Next(-2000, 8001), r.Next(4), r.Next(6, 100), r.Next(2) },
            };
            f.CopyTo(ops, o + 3); HBEdit.Apply(t, ops, undo);
        }
        return t;
    }
}
