// A pretend VRChat, just enough to run the real HBHouse.cs for several players in one process.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace UnityEngine
{
    public class TextAreaAttribute : Attribute { }
    public static class Debug { public static Action<string> Out = _ => { }; public static void Log(object o) => Out(o.ToString()); }
    public static class Time { public static float time => (float)Net.Now; }
    public static class Mathf { public static int Min(int a, int b) => Math.Min(a, b); public const float Deg2Rad = (float)(Math.PI / 180); public static float Cos(float v) => (float)Math.Cos(v); public static float Sin(float v) => (float)Math.Sin(v); }
    public struct Vector3
    {
        public float x, y, z; public Vector3(float a, float b, float c) { x = a; y = b; z = c; }
        public static Vector3 up => new(0, 1, 0); public float sqrMagnitude => x * x + y * y + z * z;
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator *(Vector3 a, float f) => new(a.x * f, a.y * f, a.z * f);
    }
    public struct Quaternion { public static Quaternion LookRotation(Vector3 v) => default; }
    public class Transform { public Vector3 localPosition; public Vector3 position => localPosition; public Quaternion rotation; }
    public class LineRenderer { public bool enabled = true, loop; public int positionCount; public float startWidth, endWidth; public Vector3[] At = new Vector3[4]; public void SetPosition(int i, Vector3 v) => At[i] = v; }
    public class GameObject { public Transform transform = new(); public bool activeSelf = true; public void SetActive(bool on) => activeSelf = on; }
}
namespace TMPro { public class TextMeshPro { public string text = ""; public UnityEngine.GameObject gameObject = new(); public UnityEngine.Transform transform = new(); } public class TMP_InputField { public string text = ""; } }
namespace UdonSharp
{
    public enum BehaviourSyncMode { Manual }
    public class UdonBehaviourSyncModeAttribute : Attribute { public UdonBehaviourSyncModeAttribute(BehaviourSyncMode m) { } }
    public class UdonSyncedAttribute : Attribute { }
    public abstract class UdonSharpBehaviour : VRC.Udon.Common.Interfaces.IUdonEventReceiver
    {
        public Client client; public UnityEngine.GameObject gameObject = new();
        public void SendCustomEventDelayedSeconds(string n, float s) => Net.At(Net.Now + s, client, () => Net.Call(this, n));
        public void SendCustomEventDelayedFrames(string n, int f) => Net.At(Net.Now + f / 72.0, client, () => Net.Call(this, n));
        public void SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget t, string n, params object[] a) => Net.Send(client, t, n, a, GetType());
        public virtual void OnPlayerLeft(VRC.SDKBase.VRCPlayerApi p) { }
        public void RequestSerialization() => Net.Serialize(client);
        public virtual void OnDeserialization() { }
        public virtual void OnPostSerialization(VRC.Udon.Common.SerializationResult r) { }
        public virtual bool OnOwnershipRequest(VRC.SDKBase.VRCPlayerApi a, VRC.SDKBase.VRCPlayerApi b) => true;
        public virtual void OnOwnershipTransferred(VRC.SDKBase.VRCPlayerApi p) { }
        public virtual void OnPlayerRestored(VRC.SDKBase.VRCPlayerApi p) { }
        public virtual void OnPlayerDataStorageExceeded(VRC.SDKBase.VRCPlayerApi p) { }
        public virtual void OnStringLoadSuccess(VRC.SDK3.StringLoading.IVRCStringDownload r) { }
        public virtual void OnStringLoadError(VRC.SDK3.StringLoading.IVRCStringDownload r) { }
    }
}
namespace VRC.Udon.Common { public struct SerializationResult { public bool success; public int byteCount; } }
namespace VRC.Udon.Common.Interfaces { public enum NetworkEventTarget { All, Owner, Others, Self } public interface IUdonEventReceiver { } }
namespace VRC.SDKBase
{
    public class VRCPlayerApi { public static int GetPlayerCount() => Net.All.Count(c => c.here); public enum TrackingDataType { Head } public struct TrackingData { public UnityEngine.Vector3 position; } public TrackingData GetTrackingData(TrackingDataType t) => default; public int playerId; public string displayName => "player " + playerId; public bool isLocal => Net.Current.player == this; public bool IsOwner(UnityEngine.GameObject g) => Net.Current.owner == this; }
    public static class Networking { public static bool IsClogged => Net.Clogged; public static bool IsOwner(UnityEngine.GameObject g) => Net.Current.owner == Net.Current.player; public static VRCPlayerApi GetOwner(UnityEngine.GameObject g) => Net.Current.owner; public static VRCPlayerApi LocalPlayer => Net.Current.player; }
    public static class Utilities { public static bool IsValid(object o) => o != null; }
    public class VRCUrl { public string of = ""; public string Get() => of; }
}
namespace VRC.SDK3.UdonNetworkCalling
{
    public class NetworkCallableAttribute : Attribute { public NetworkCallableAttribute(int perSecond = 5) { } }
    public static class NetworkCalling { public static VRC.SDKBase.VRCPlayerApi CallingPlayer => Net.Caller; public static int GetQueuedEvents(VRC.Udon.Common.Interfaces.IUdonEventReceiver r, string n) => 0; }
}
namespace VRC.SDK3.Components { public class VRCUrlInputField { public VRC.SDKBase.VRCUrl GetUrl() => null; } }
namespace VRC.SDK3.StringLoading { public interface IVRCStringDownload { string Result { get; } string Error { get; } } public class Fetched : IVRCStringDownload { public string Result { get; set; } = ""; public string Error => ""; } public static class VRCStringDownloader { public static void LoadUrl(VRC.SDKBase.VRCUrl u, VRC.Udon.Common.Interfaces.IUdonEventReceiver r) { } } }
namespace VRC.SDK3.Persistence
{
    public static class PlayerData
    {
        public static readonly Dictionary<(VRC.SDKBase.VRCPlayerApi, string), byte[]> Store = new();
        public static void SetBytes(string k, byte[] b) => Store[(Net.Current.player, k)] = (byte[])b.Clone();
        public static bool TryGetBytes(VRC.SDKBase.VRCPlayerApi p, string k, out byte[] b) => Store.TryGetValue((p, k), out b);
    }
}
public class HBView { public int Shown; public void Show(int[] t) => Shown++; }
public class HBFlowView { public void Show(int[] t, int level) { } }
public class HBHand { public List<string> Said = new(); public void Say(string s) => Said.Add(s); public void HouseChanged() { } }

public class Client
{
    public VRC.SDKBase.VRCPlayerApi player, owner; // who this player's copy of VRChat thinks owns the object
    public HBHouse house; public HBOthers others; public bool here = true;
    public object Of(Type t) => t == typeof(HBOthers) ? others : house;
}

public static class Net
{
    public static double Now; public static Client Current; public static VRC.SDKBase.VRCPlayerApi Caller;
    public static List<Client> All = new(); public static double Loss; public static Random Rng;
    static readonly PriorityQueue<(Client to, Action run), (double, long)> queue = new(); static long order; static int nextId;
    static readonly Dictionary<(Client, Client), double> line = new(); // events between two players keep their order
    public static byte[] Wire = Array.Empty<byte>(); public static int Events, Dropped, Bytes, Snapshots; public static double WireFree;
    static readonly BindingFlags any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static readonly FieldInfo snap = typeof(HBHouse).GetField("_snapshot", any);
    // every synced field travels with the house, as VRChat sends them: all or none
    static readonly FieldInfo[] small = typeof(HBHouse).GetFields(any).Where(f => f != snap && f.GetCustomAttribute<UdonSharp.UdonSyncedAttribute>() != null).ToArray();
    static object[] Others(HBHouse h) => small.Select(f => Copy(f.GetValue(h))).ToArray();
    static object[] wireOthers = Array.Empty<object>();
    static void Arrive(HBHouse h, byte[] b, object[] others) { snap.SetValue(h, b.Clone()); for (int i = 0; i < others.Length; i++) small[i].SetValue(h, Copy(others[i])); h.OnDeserialization(); }

    public static Client Deaf; // misses every snapshot while it is set
    public static bool Clogged; public static readonly List<(double at, int from, object[] what)> Strokes = new();
    /// Update of everybody's HBOthers, 72 times a second, up to this moment. `each` runs before every frame.
    public static void Play(double until, Action each = null) { while (Now < until) { each?.Invoke(); foreach (var c in All.Where(c => c.here)) As(c, () => Call(c.others, "Update")); Run(Now + 1 / 72.0); } }
    public static void Reset(int seed, double loss) { Strokes.Clear(); Clogged = false; Deaf = null; Now = 0; order = 0; nextId = 0; Loss = loss; Rng = new Random(seed); All = new(); queue.Clear(); line.Clear(); Wire = Array.Empty<byte>(); wireOthers = Array.Empty<object>(); Events = Dropped = Bytes = Snapshots = 0; WireFree = 0; VRC.SDK3.Persistence.PlayerData.Store.Clear(); }
    public static void At(double t, Client to, Action a) => queue.Enqueue((to, a), (t, order++));
    public static void As(Client c, Action a) { var was = Current; Current = c; try { a(); } finally { Current = was; } }
    public static void Call(object o, string n, params object[] a) => (o.GetType().GetMethod(n, any) ?? throw new Exception("no method " + n)).Invoke(o, a);
    public static void Run(double until) { while (queue.TryPeek(out var e, out var p) && p.Item1 <= until) { queue.Dequeue(); Now = Math.Max(Now, p.Item1); if (e.to.here) As(e.to, e.run); } Now = until; }

    static double Lag() => 0.04 + Rng.NextDouble() * 0.12;
    static object Copy(object o) => o is Array a ? a.Clone() : o;
    static int Size(object o) => o is byte[] b ? b.Length : 4;

    public static void Send(Client from, VRC.Udon.Common.Interfaces.NetworkEventTarget t, string n, object[] a, Type on = null)
    {
        on ??= typeof(HBHouse); if (on == typeof(HBOthers)) Strokes.Add((Now, from.player.playerId, a));
        var m = on.GetMethod(n, BindingFlags.Instance | BindingFlags.Public) ?? throw new Exception(n + " is not public");
        if (m.GetCustomAttribute<VRC.SDK3.UdonNetworkCalling.NetworkCallableAttribute>() == null) throw new Exception(n + " is not NetworkCallable");
        int size = a.Sum(Size); if (size > 16384 || a.Length > 8) throw new Exception(n + ": event too large");
        void Deliver(Client to) { var args = a.Select(Copy).ToArray(); var was = Caller; Caller = from.player; try { m.Invoke(to.Of(on), args); } finally { Caller = was; } }
        foreach (var to in All.Where(c => c.here).ToList())
        {
            bool self = to == from;
            if (t == VRC.Udon.Common.Interfaces.NetworkEventTarget.Owner ? to.player != from.owner : t == VRC.Udon.Common.Interfaces.NetworkEventTarget.Others && self) continue;
            if (self) { Deliver(to); continue; } // VRChat runs it at once for the sender
            Events++; Bytes += size;
            if (Rng.NextDouble() < Loss) { Dropped++; continue; }
            double when = Math.Max(Now + Lag(), line.GetValueOrDefault((from, to))) + 1e-6; line[(from, to)] = when;
            At(when, to, () => Deliver(to));
        }
    }

    /// Manual sync: goes out when the 11 KB/s line is free, with what the variable holds at that moment.
    public static void Serialize(Client from)
    {
        double go = Math.Max(Now + 0.05, WireFree); WireFree = go;
        At(go, from, () =>
        {
            if (from.owner != from.player) return;
            var b = (byte[])((byte[])snap.GetValue(from.house)).Clone(); Wire = b; var rest = Others(from.house); wireOthers = rest; Snapshots++; Bytes += b.Length * (All.Count(c => c.here) - 1); WireFree = Now + b.Length / 11000.0;
            foreach (var to in All.Where(c => c.here && c != from).ToList()) At(Now + Lag() + b.Length / 11000.0, to, () => { if (to.owner != from.player || to == Deaf) return; Arrive(to.house, b, rest); });
            from.house.OnPostSerialization(new VRC.Udon.Common.SerializationResult { success = true, byteCount = b.Length });
        });
    }

    public static Client Join(string sample, bool early = false)
    {
        var c = new Client { player = new VRC.SDKBase.VRCPlayerApi { playerId = ++nextId } };
        c.owner = All.FirstOrDefault(x => x.here)?.owner ?? c.player; if (!All.Any(x => x.here && x.player == c.owner) && c.owner != c.player) c.owner = All.First(x => x.here).player;
        c.house = new HBHouse { client = c, view = new HBView(), flow = new HBFlowView(), hand = new HBHand(), sampleCode = sample, codeField = new TMPro.TMP_InputField(), urlField = new() };
        c.others = new HBOthers { client = c, house = c.house, lines = new[] { new UnityEngine.LineRenderer(), new UnityEngine.LineRenderer(), new UnityEngine.LineRenderer() }, names = new[] { new TMPro.TextMeshPro(), new TMPro.TextMeshPro(), new TMPro.TextMeshPro() } };
        As(c, () => Call(c.others, "Start"));
        All.Add(c); if (early && Wire.Length > 0) { As(c, () => { Arrive(c.house, Wire, wireOthers); Call(c.house, "Start"); }); return c; }
        As(c, () => { Call(c.house, "Start"); c.house.OnPlayerRestored(c.player); });
        if (Wire.Length > 0) { var b = (byte[])Wire.Clone(); var rest = wireOthers; At(Now + 0.3 + Lag(), c, () => { if (c.owner == c.player) return; Arrive(c.house, b, rest); }); }
        return c;
    }

    public static void Leave(Client c)
    {
        c.here = false; foreach (var x in All.Where(x => x.here)) At(Now + Lag(), x, () => x.others.OnPlayerLeft(c.player));
        if (c.owner != c.player) return; // what is already on its way still arrives
        var heir = All.Where(x => x.here).OrderBy(x => x.player.playerId).FirstOrDefault(); if (heir == null) return;
        foreach (var x in All.Where(x => x.here)) At(Now + 0.2 + Lag(), x, () => { x.owner = heir.player; x.house.OnOwnershipTransferred(heir.player); });
    }
}
