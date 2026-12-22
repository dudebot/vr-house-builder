using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using UnityEngine;
using VRC.Udon;
using VRC.Udon.Common.Delegates;
using VRC.Udon.Common.Interfaces;

/// What Udon programs read through Unity's Input class while a test runs. The compiled programs are the real
/// ones; only the entry "UnityEngineInput" in Udon's table of outside functions is exchanged, in memory, by this
/// editor code. Nothing in the world or in Packages/ knows about it.
/// It proves what our program does with a key or a wheel notch. It does not prove that the VRChat client delivers
/// that key or notch while a pickup is held.
public class HBTestInput : IUdonWrapperModule
{
    public static HBTestInput On { get; private set; }
    static readonly FieldInfo Modules = typeof(VRC.Udon.Wrapper.UdonWrapper).GetField("_wrapperModulesByName", BindingFlags.NonPublic | BindingFlags.Instance);

    readonly IUdonWrapperModule _real;
    readonly HashSet<KeyCode> _held = new HashSet<KeyCode>();
    readonly Dictionary<KeyCode, int> _down = new Dictionary<KeyCode, int>(), _up = new Dictionary<KeyCode, int>();
    float _notch; int _notchFrame = -1;
    /// Functions a program has looked up, so a test can say whether the world reads Input at all.
    public readonly HashSet<string> Asked = new HashSet<string>();

    HBTestInput(IUdonWrapperModule real) { _real = real; }

    static ConcurrentDictionary<string, IUdonWrapperModule> Table() { return (ConcurrentDictionary<string, IUdonWrapperModule>)Modules.GetValue(UdonManager.Instance.GetWrapper()); }

    public static void Install()
    {
        if (On != null) return;
        var table = Table();
        On = new HBTestInput(table["UnityEngineInput"]);
        table["UnityEngineInput"] = On;
    }

    public static void Remove()
    {
        if (On == null) return;
        Table()["UnityEngineInput"] = On._real;
        On = null;
    }

    // The test runs between frames, so what it sets is true during the next frame and gone after it.
    public void Press(KeyCode k) { _held.Add(k); _down[k] = Time.frameCount + 1; }
    public void Release(KeyCode k) { _held.Remove(k); _up[k] = Time.frameCount + 1; }
    /// way: notches in one frame; free-spinning wheels give fractions and bursts.
    public void Notch(float way) { _notch = way; _notchFrame = Time.frameCount + 1; }
    public void LetGoOfAll() { foreach (var k in new List<KeyCode>(_held)) Release(k); }

    static bool Now(Dictionary<KeyCode, int> when, KeyCode k) { return when.TryGetValue(k, out int f) && f == Time.frameCount; }
    static bool AnyNow(Dictionary<KeyCode, int> when) { foreach (int f in when.Values) if (f == Time.frameCount) return true; return false; }
    float Wheel => _notchFrame == Time.frameCount ? _notch : 0;
    static KeyCode Named(string s) { return Enum.TryParse(s.Length == 1 && char.IsDigit(s[0]) ? "Alpha" + s : s.Replace(" ", ""), true, out KeyCode k) ? k : KeyCode.None; }

    float Axis(string name)
    {
        if (name == "Mouse ScrollWheel") return Wheel * 0.1f;
        return 0; // no hand on the mouse or the sticks: looking and walking are done by the test's player
    }

    public string Name => _real.Name;
    public int GetExternFunctionParameterCount(string signature) { return _real.GetExternFunctionParameterCount(signature); }

    public UdonExternDelegate GetExternFunctionDelegate(string signature)
    {
        Asked.Add(signature);
        switch (signature)
        {
            case "__GetKeyDown__UnityEngineKeyCode__SystemBoolean": return (h, a) => h.SetHeapVariable(a[1], Now(_down, h.GetHeapVariable<KeyCode>(a[0])));
            case "__GetKeyUp__UnityEngineKeyCode__SystemBoolean": return (h, a) => h.SetHeapVariable(a[1], Now(_up, h.GetHeapVariable<KeyCode>(a[0])));
            case "__GetKey__UnityEngineKeyCode__SystemBoolean": return (h, a) => h.SetHeapVariable(a[1], _held.Contains(h.GetHeapVariable<KeyCode>(a[0])));
            case "__GetKeyDown__SystemString__SystemBoolean": return (h, a) => h.SetHeapVariable(a[1], Now(_down, Named(h.GetHeapVariable<string>(a[0]))));
            case "__GetKeyUp__SystemString__SystemBoolean": return (h, a) => h.SetHeapVariable(a[1], Now(_up, Named(h.GetHeapVariable<string>(a[0]))));
            case "__GetKey__SystemString__SystemBoolean": return (h, a) => h.SetHeapVariable(a[1], _held.Contains(Named(h.GetHeapVariable<string>(a[0]))));
            case "__GetMouseButtonDown__SystemInt32__SystemBoolean": return (h, a) => h.SetHeapVariable(a[1], Now(_down, KeyCode.Mouse0 + h.GetHeapVariable<int>(a[0])));
            case "__GetMouseButtonUp__SystemInt32__SystemBoolean": return (h, a) => h.SetHeapVariable(a[1], Now(_up, KeyCode.Mouse0 + h.GetHeapVariable<int>(a[0])));
            case "__GetMouseButton__SystemInt32__SystemBoolean": return (h, a) => h.SetHeapVariable(a[1], _held.Contains(KeyCode.Mouse0 + h.GetHeapVariable<int>(a[0])));
            case "__GetAxis__SystemString__SystemSingle":
            case "__GetAxisRaw__SystemString__SystemSingle": return (h, a) => h.SetHeapVariable(a[1], Axis(h.GetHeapVariable<string>(a[0])));
            case "__get_anyKeyDown__SystemBoolean": return (h, a) => h.SetHeapVariable(a[0], AnyNow(_down));
            case "__get_anyKey__SystemBoolean": return (h, a) => h.SetHeapVariable(a[0], _held.Count > 0);
        }
        return _real.GetExternFunctionDelegate(signature);
    }

    // ---------------------------------------------------------------- the control

    const string Probe = @".data_start
    key: %UnityEngineKeyCode, null
    axis: %SystemString, null
    gotKey: %SystemBoolean, null
    gotAxis: %SystemSingle, null
.data_end
.code_start
    .export _start
    _start:
        PUSH, key
        PUSH, gotKey
        EXTERN, ""UnityEngineInput.__GetKeyDown__UnityEngineKeyCode__SystemBoolean""
        PUSH, axis
        PUSH, gotAxis
        EXTERN, ""UnityEngineInput.__GetAxis__SystemString__SystemSingle""
        JUMP, 0xFFFFFFFC
.code_end
";

    /// One small Udon program, run on a fresh machine each time: what does it see of the T key and the wheel?
    static string See()
    {
        IUdonProgram p = VRC.Udon.Editor.UdonEditorManager.Instance.Assemble(Probe);
        IUdonVM vm = UdonManager.Instance.ConstructUdonVM();
        vm.LoadProgram(p);
        IUdonHeap h = vm.InspectHeap();
        uint At(string s) { return p.SymbolTable.GetAddressFromSymbol(s); }
        h.SetHeapVariable(At("key"), KeyCode.T); h.SetHeapVariable(At("axis"), "Mouse ScrollWheel");
        vm.SetProgramCounter(p.EntryPoints.GetAddressFromSymbol("_start"));
        uint r = vm.Interpret();
        return (r == 0 ? "" : "VM stopped with " + r + ": ") + "key " + h.GetHeapVariable<bool>(At("gotKey")) + ", axis " + h.GetHeapVariable<float>(At("gotAxis")).ToString("F1");
    }

    /// The same program must see a scripted key and notch with the exchange on, nothing the frame after, and
    /// nothing with the exchange off.
    public static IEnumerator Control(Action<string, bool, string> check)
    {
        const string nothing = "key False, axis 0.0", both = "key True, axis 0.1";
        Install();
        string idle = See();
        On.Press(KeyCode.T); On.Notch(1);
        yield return null; // now inside the frame the press belongs to
        string on = See();
        yield return null;
        string after = See();
        On.Release(KeyCode.T);
        On.Press(KeyCode.T); On.Notch(1);
        HBTestInput mine = On;
        Remove();
        yield return null;
        string off = See();
        Install();
        check("input control: replacement on, nothing pressed, program sees nothing", idle == nothing, idle);
        check("input control: replacement on, T and one notch, program sees both", on == both, on);
        check("input control: gone one frame later", after == nothing, after);
        check("input control: replacement off, same presses, program sees nothing", off == nothing, off);
        On.LetGoOfAll();
    }
}

/// Counts the time a program spends on the Udon machine. Sits between the UdonBehaviour and its machine.
public class HBTestClock : IUdonVM
{
    static readonly FieldInfo Vm = typeof(UdonBehaviour).GetField("_udonVM", BindingFlags.NonPublic | BindingFlags.Instance);
    static readonly Stopwatch All = new Stopwatch(); static int _all;
    /// Milliseconds in any of the fitted programs since last taken, each moment counted once.
    public static double TakeAll() { double ms = All.Elapsed.TotalMilliseconds; All.Reset(); return ms; }
    // Processor cycles of this thread only: a moment in which Windows ran another program does not count.
    [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern bool QueryThreadCycleTime(System.IntPtr thread, out ulong cycles);
    [System.Runtime.InteropServices.DllImport("kernel32.dll")] static extern System.IntPtr GetCurrentThread();
    static ulong Cycles() { ulong c; QueryThreadCycleTime(GetCurrentThread(), out c); return c; }
    static double _perMs;
    /// Cycles in a millisecond, from the best of several short spins.
    static double PerMs() { if (_perMs > 0) return _perMs; for (int i = 0; i < 20; i++) { var w = Stopwatch.StartNew(); ulong a = Cycles(); while (w.Elapsed.TotalMilliseconds < 2) { } _perMs = System.Math.Max(_perMs, (Cycles() - a) / w.Elapsed.TotalMilliseconds); } return _perMs; }
    static ulong _allFrom; static double _allCpu;
    /// Processor time in any of the fitted programs since last taken, each moment counted once.
    public static double TakeAllCpu() { double ms = _allCpu / PerMs(); _allCpu = 0; return ms; }
    /// The clock's own control: 20 ms of plain work, by the wall and by the processor.
    public static void Try(out double wall, out double cpu)
    {
        PerMs();
        var w = Stopwatch.StartNew(); ulong a = Cycles();
        while (w.Elapsed.TotalMilliseconds < 20) { }
        cpu = (Cycles() - a) / PerMs(); wall = w.Elapsed.TotalMilliseconds;
        // asleep, the wall goes on and the processor does not
        w.Restart(); a = Cycles(); System.Threading.Thread.Sleep(20);
        Slept = (Cycles() - a) / PerMs();
    }
    public static double Slept;
    ulong _from; double _cpu;
    /// Milliseconds of processor time since last taken, nested calls included.
    public double TakeCpu() { double ms = _cpu / PerMs(); _cpu = 0; return ms; }
    readonly IUdonVM _vm; readonly Stopwatch _watch = new Stopwatch(); int _depth;
    public readonly string Program;
    /// Milliseconds since last taken, calls made from this program into others included.
    public double Take() { double ms = _watch.Elapsed.TotalMilliseconds; _watch.Reset(); return ms; }

    HBTestClock(IUdonVM vm, string program) { _vm = vm; Program = program; }

    public static HBTestClock Fit(UdonBehaviour u, string name)
    {
        var vm = (IUdonVM)Vm.GetValue(u);
        if (vm is HBTestClock had) return had;
        var c = new HBTestClock(vm, name);
        Vm.SetValue(u, c);
        return c;
    }

    public uint Interpret()
    {
        if (_depth++ == 0) { _watch.Start(); _from = Cycles(); }
        if (_all++ == 0) { All.Start(); _allFrom = Cycles(); }
        try { return _vm.Interpret(); }
        finally { if (--_depth == 0) { _cpu += Cycles() - _from; _watch.Stop(); } if (--_all == 0) { _allCpu += Cycles() - _allFrom; All.Stop(); } }
    }
    public bool LoadProgram(IUdonProgram p) { return _vm.LoadProgram(p); }
    public IUdonProgram RetrieveProgram() { return _vm.RetrieveProgram(); }
    public void SetProgramCounter(uint at) { _vm.SetProgramCounter(at); }
    public uint GetProgramCounter() { return _vm.GetProgramCounter(); }
    public IUdonHeap InspectHeap() { return _vm.InspectHeap(); }
    public bool DebugLogging { get => _vm.DebugLogging; set => _vm.DebugLogging = value; }
}
