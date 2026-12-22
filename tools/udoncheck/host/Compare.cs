using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using UdonSharp;
using VRC.Udon.Common.Interfaces;

/// Runs KernelProbe twice, as ordinary C# and as Udon assembly on the Udon VM, with the same inputs,
/// and compares every public field after every call, bit for bit.
static class Compare
{
    static IUdonVM vm; static IUdonProgram prog; static object plain; static Type type; static FieldInfo[] fields;
    static readonly HashSet<string> warmed = new();
    static int calls, bad; static readonly SortedDictionary<string, (int n, double total, double worst)> time = new();

    // Processor time of this thread: other programs on the machine do not count.
    struct Spec { public long sec, nsec; }
    [System.Runtime.InteropServices.DllImport("libc")] static extern int clock_gettime(int id, out Spec t);
    static double Cpu() { clock_gettime(3, out var t); return t.sec * 1000.0 + t.nsec / 1e6; }

    static uint Addr(string f) => prog.SymbolTable.GetAddressFromSymbol(f);
    static object Clone(object v) => v is Array a ? a.Clone() : v;
    static T Get<T>(string f) => (T)type.GetField(f).GetValue(plain);
    static void Set(string f, object v)
    {
        type.GetField(f).SetValue(plain, Clone(v));
        vm.InspectHeap().SetHeapVariable(Addr(f), Clone(v), type.GetField(f).FieldType);
    }

    static bool Same(object a, object b)
    {
        if (a is int[] i1 && b is int[] i2) return i1.AsSpan().SequenceEqual(i2);
        if (a is byte[] b1 && b is byte[] b2) return b1.AsSpan().SequenceEqual(b2);
        if (a is double[] d1 && b is double[] d2) return System.Runtime.InteropServices.MemoryMarshal.Cast<double, long>(d1).SequenceEqual(System.Runtime.InteropServices.MemoryMarshal.Cast<double, long>(d2));
        if (a is Array x && b is Array y)
        {
            if (x.Length != y.Length) return false;
            for (int i = 0; i < x.Length; i++) if (!Same(x.GetValue(i), y.GetValue(i))) return false;
            return true;
        }
        if (a is double p && b is double q) return BitConverter.DoubleToInt64Bits(p) == BitConverter.DoubleToInt64Bits(q);
        return Equals(a, b);
    }

    static double Call(string method)
    {
        type.GetMethod(method).Invoke(plain, null);
        vm.SetProgramCounter(prog.EntryPoints.GetAddressFromSymbol(method));
        double from = Cpu();
        uint r = vm.Interpret();
        double ms = Cpu() - from;
        time.TryGetValue(method, out var t); bool first = !warmed.Contains(method); warmed.Add(method);
        if (!first) time[method] = (t.n + 1, t.total + ms, Math.Max(t.worst, ms)); // the first call pays for .NET's own compiling
        calls++;
        if (r != 0) { bad++; Console.WriteLine($"MISMATCH {method}: the VM stopped with {r}"); return ms; }
        foreach (var f in fields)
        {
            object u = vm.InspectHeap().GetHeapVariable(Addr(f.Name)), c = f.GetValue(plain);
            if (!Same(u, c)) { bad++; Console.WriteLine($"MISMATCH {method}.{f.Name}: Udon {Show(u)} C# {Show(c)}"); }
        }
        return ms;
    }
    static string Show(object o) => o is Array a ? $"[{a.Length}] {string.Join(",", a.Cast<object>().Take(12))}" : o?.ToString() ?? "null";

    public static int Run(UdonSharpProgramAsset asset, string[] layouts)
    {
        prog = asset.program; type = asset.scriptClass;
        vm = new VRC.Udon.ClientBindings.UdonClientInterface().ConstructUdonVM(); vm.LoadProgram(prog);
        plain = Activator.CreateInstance(type);
        fields = type.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        const int H = 8, S = 12, CAP = 600, CELLS = 4096;
        var rng = new Random(7);

        foreach (var a in fields.Where(x => x.FieldType.IsArray)) Set(a.Name, Array.CreateInstance(a.FieldType.GetElementType(), 1));
        Set("text", ""); Call("DoSnap");
        foreach (var path in layouts)
        {
            Set("packed", File.ReadAllBytes(path)); Set("table", new int[H + CAP * S]);
            Set("list", new int[CELLS]); Set("boxes", new int[11 * 1500]); Set("members", new int[10 * 400]); Set("info", new int[40]);
            foreach (var d in new[] { "right", "up", "fix", "pull", "phi", "speed" }) Set(d, new double[CELLS]);
            Set("f", new double[427]); Set("job", new int[4020]); Set("tmp", new double[16]); Set("found", new int[320]); Set("m", new int[24]); Set("cls", new int[CELLS]); Set("undo", new int[1 + 200 * 13]);
            for (int twice = 0; twice < 2; twice++) { Call("DoUnpack"); Call("DoPack"); Call("DoText"); Call("DoAudit"); Call("DoBoxes"); }
            var t = Get<int[]>("table"); int n = t[0]; var walls = new List<int>(); var levels = new List<int>();
            for (int i = 0; i < n; i++)
            {
                int o = H + i * S, id = t[o], kind = t[o + 1];
                Set("wall", id);
                if (kind == 1) { levels.Add(id); Set("level", id); }
                if (kind == 2) { walls.Add(id); Call("DoWallBoxes"); Call("DoFrame"); }
            }
            foreach (int lv in levels)
            {
                Set("level", lv);
                Settle(lv, "cold start", path);
                // move an interior wall one grid step: the usual edit while building
                int w = walls.First(id => { int o = Enumerable.Range(0, n).Select(i => H + i * S).First(q => t[q] == id); return t[o + 2] == lv && t[o + 9] == 0; });
                var ops = Batch(t, w, 100);
                Set("ops", ops); Call("DoApply"); Call("DoOpsBytes");
                Settle(lv, "after moving a wall 100 mm", path);
                Set("ops", (int[])Get<int[]>("undo").Clone()); Call("DoApply");
            }
            for (int k = 0; k < 30; k++) { Set("level", levels[rng.Next(levels.Count)]); Set("budget", rng.Next(14000) - 1000); Set("count", rng.Next(10000) - 1000); Call("DoTools"); }
            // random edits, most of them refused by the rules, must agree too
            for (int k = 0; k < 40; k++)
            {
                int o = H + rng.Next(n) * S; var ops = new int[1 + 13]; ops[0] = 1; ops[1] = rng.Next(5) == 0 ? 2 : 1;
                var cur = Get<int[]>("table"); Array.Copy(cur, o, ops, 2, S);
                if (ops[1] == 1) ops[2 + 3 + rng.Next(7)] += rng.Next(-2000, 2000);
                if (rng.Next(6) == 0) ops[2] = 0;
                Set("ops", ops); Call("DoApply");
            }
            Set("ops", Batch(Get<int[]>("table"), walls[0], 0)); Call("DoOpsBytes");
            Set("packed", Get<byte[]>("bytes")); Call("DoAccept");
        }
        Console.WriteLine($"{calls} calls compared field by field, {bad} differences");
        Console.WriteLine("processor time on the Udon VM hosted by .NET on this machine, ms:");
        foreach (var k in time) Console.WriteLine($"  {k.Key,-14}{k.Value.n,5} calls   average {k.Value.total / k.Value.n,8:F2}   worst {k.Value.worst,8:F2}");
        return bad == 0 ? 0 : 1;
    }

    static int[] Batch(int[] t, int id, int dx)
    {
        var ops = new int[1 + 13]; ops[0] = 1; ops[1] = 1;
        for (int i = 0; i < t[0]; i++) if (t[8 + i * 12] == id) Array.Copy(t, 8 + i * 12, ops, 2, 12);
        ops[2 + 3] += dx; ops[2 + 5] += dx;
        return ops;
    }

    static void Settle(int lv, string what, string path)
    {
        double total = Call("DoBegin"), worst = 0; int steps = 0;
        Set("budget", 300);
        do { double ms = Call("DoStep"); total += ms; worst = Math.Max(worst, ms); steps++; } while (Get<int>("phase") != 11 && steps < 20000);
        Call("DoAdviceBegin"); do Call("DoAdvice"); while (Get<int>("code") == 0); Call("DoPaintRuns");
        var m = Get<int[]>("m");
        Console.WriteLine($"  flow {Path.GetFileNameWithoutExtension(path)} level {lv}, {what}: {m[11]} cells, {m[21]} visits, {steps} steps, {total:F0} ms on the VM, longest step {worst:F1} ms");
    }
}
