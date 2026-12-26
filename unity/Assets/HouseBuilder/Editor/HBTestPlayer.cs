using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HouseBuilder;
using UdonSharp;
using UdonSharpEditor;
using UnityEngine;
using VRC.SDK3.ClientSim;
using VRC.SDK3.Components;
using VRC.SDK3.Rendering;
using VRC.SDKBase;
using VRC.Udon;
using VRC.Udon.Common;

/// The simulated player, desktop or VR, and what it can do: look, press, drag, release, scroll, key, stick, walk.
/// It moves the head and hand, sends the VRC events ClientSim sends, and sets what Input returns. It calls nothing
/// in our scripts, except Event(), which is counted as a shortcut and fails a walkthrough. Results are read back
/// from the running Udon programs.
///
/// VR here means: IsUserInVR is true and both hands hang free of the head. The angle between a real controller and
/// its tracking data is the client's business, and so is how a headset feels: neither is tested.
public class HBTestPlayer
{
    const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
    static readonly Quaternion HandRest = Quaternion.Euler(-35, 0, -90); // ClientSim's hand when it points straight ahead

    public UdonBehaviour House, Hand, View, Flow;
    public HBHand Tool;
    public bool VR;
    public float Jitter;              // degrees of tremble while aiming and dragging
    public float Tremor;              // degrees a hand wanders about the spot, slowly, as a real one does; Jitter jumps every frame
    public bool TwicePerClick;        // the client can deliver InputUse twice in one frame
    public float Wobble;              // degrees the aim slips between press and release of a click
    public float Slipped;             // degrees the last such slip really turned the aim
    public bool Quick;                // press and release of a click arrive in the same frame
    public int Hitch;                 // milliseconds the game stands still in the middle of a drag
    public System.Random Dice = new System.Random(5);
    public ClientSimPlayer Body;
    public string LastWalk = "";
    public string OffAim = "";        // why the last spot could not be aimed at, or empty
    public int Shortcuts;             // Event() calls: things no player can do

    ClientSimInputBase _input;
    object _events; MethodInfo _useEvent, _grabEvent, _dropEvent; // ClientSim's queue of Udon input events, without its pickup handling
    ClientSimTrackingProviderBase _tracking;
    Transform _hand, _handRay, _tip, _neck;
    Camera _behind;
    Vector3 _look, _aim;              // where the head is turned so that the beam meets _aim
    bool _pressed;

    public static T Var<T>(UdonBehaviour u, string name, T none = default) { return u != null && u.TryGetProgramVariable(name, out object v) && v is T t ? t : none; }
    public static UdonBehaviour Program<T>() where T : UdonSharpBehaviour { var p = UnityEngine.Object.FindObjectOfType<T>(); return p ? UdonSharpEditorUtility.GetBackingUdonBehaviour(p) : null; }
    static T Field<T>(object o, string name) where T : class { var f = o.GetType().GetField(name, Hidden); return f == null ? null : f.GetValue(o) as T; }
    // ClientSim's objects are flagged as not saved, which FindObjectsOfType leaves out.
    public static IEnumerable<T> InScene<T>() where T : Component { return Resources.FindObjectsOfTypeAll<T>().Where(c => c.gameObject.scene.IsValid()); }
    public static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }
    public static IEnumerator Seconds(float s) { float end = Time.time + s; while (Time.time < end) yield return null; }
    public static IEnumerator Until(Func<bool> f, float limit) { float end = Time.time + limit; while (!f() && Time.time < end) yield return null; }

    public int[] Table => Var<int[]>(House, "table");
    public int Level => Var<int>(House, "level");
    public Camera Eye => _behind != null ? _behind : Body.GetCameraProvider().GetCamera();
    /// The tool of December 2026 was a pickup with a tip; its successor works with empty hands.
    public bool ToolIsPickup => _tip != null;
    bool Holding => ToolIsPickup && Var<bool>(Hand, "_held");
    float Elevation { get { int o = Level == 0 ? -1 : HBStore.Find(Table, Level); return o < 0 ? 0 : Table[o + HBSchema.LV_ELEV] * 0.001f; } }

    /// Plan metres on the level the player works on, z above its floor.
    public Vector3 Plan(float x, float y, float z = 0) { return View.transform.TransformPoint(new Vector3(x, Elevation + z, y)); }

    // ---------------------------------------------------------------- coming in

    public IEnumerator Enter(bool vr)
    {
        VR = vr;
        yield return Until(() => ClientSimMain.HasInstance() && Networking.LocalPlayer != null, 20);
        Tool = UnityEngine.Object.FindObjectOfType<HBHand>();
        House = Program<HBHouse>(); Hand = Program<HBHand>(); View = Program<HBView>(); Flow = Program<HBFlowView>();
        _tip = Field<Transform>(Tool, "tip");
        yield return Until(() => (Body = InScene<ClientSimPlayer>().FirstOrDefault(p => p.Player != null && p.Player.isLocal && p.GetPlayerController() != null)) != null, 20);
        _input = (ClientSimInputBase)InScene<ClientSimInputManager>().First().GetInput();
        _tracking = (ClientSimTrackingProviderBase)Body.GetTrackingProvider();
        _events = Field<ClientSimUdonInput>(InScene<ClientSimUdonInputBehaviour>().First(), "_udonInput");
        _useEvent = typeof(ClientSimUdonInput).GetMethod("UseInput", Hidden); _grabEvent = typeof(ClientSimUdonInput).GetMethod("GrabInput", Hidden); _dropEvent = typeof(ClientSimUdonInput).GetMethod("DropInput", Hidden);
        // ClientSim opens its own menu at launch, and nothing can be grabbed behind it. Close it as a player would.
        var pause = InScene<ClientSimMenu>().First();
        yield return Until(() => pause.isActiveAndEnabled, 5);
        yield return Seconds(0.5f);
        pause.GetType().GetMethod("ToggleMenu", Hidden, null, new[] { typeof(bool) }, null).Invoke(pause, new object[] { false });
        yield return Frames(3);
        // Canvas clicks do not work here, whatever the machine: nothing may pass by leaning on them.
        foreach (var r in InScene<UnityEngine.UI.GraphicRaycaster>()) r.enabled = false;
        GrowLegs();
        if (vr) FreeTheHands();
        yield return Until(() => Var<bool>(House, "_loaded"), 10);
        yield return Until(() => Var<int>(View, "_phase") == 0, 25);
    }

    void FreeTheHands()
    {
        typeof(ClientSimPlayer).GetProperty("IsUserVR").GetSetMethod(true).Invoke(Body, new object[] { true });
        Transform space = _tracking.GetTrackingTransform(VRCPlayerApi.TrackingDataType.Origin);
        _tracking.GetTrackingTransform(VRCPlayerApi.TrackingDataType.LeftHand).SetParent(space, true);
        _hand = _tracking.GetTrackingTransform(VRCPlayerApi.TrackingDataType.RightHand);
        _hand.SetParent(space, true);
        _neck = Field<Transform>(_tracking, "playerXRotationBase");
        _tracking.enabled = false; // its Update puts the head back to where a mouse left it
        _handRay = new GameObject("Test hand ray").transform;
        _handRay.SetParent(_hand, false);
        _handRay.localRotation = Quaternion.Inverse(HandRest);
        var caster = InScene<ClientSimPlayerRaycaster>().First();
        typeof(ClientSimPlayerRaycaster).GetField("_rightHandRaycaster", Hidden).SetValue(caster, new ClientSimRaycaster(new ClientSimTransformRayProvider(_handRay),
            Field<IClientSimInteractiveLayerProvider>(caster, "_interactiveLayerProvider"), Field<IClientSimInteractManager>(caster, "_interactManager")));
    }

    /// Third person on desktop: the screen camera stands behind and above, the tracked head stays where it was.
    public void ThirdPerson(bool on)
    {
        Camera first = Body.GetCameraProvider().GetCamera();
        if (_behind != null) { UnityEngine.Object.DestroyImmediate(_behind.gameObject); _behind = null; }
        if (on)
        {
            _behind = new GameObject("Third person camera").AddComponent<Camera>();
            _behind.CopyFrom(first); _behind.enabled = false;
            _behind.transform.SetParent(first.transform, false);
            _behind.transform.localPosition = new Vector3(0.4f, 0.35f, -2f); _behind.transform.localRotation = Quaternion.identity;
        }
        typeof(VRCCameraSettings).GetProperty("ScreenCameraRef", Hidden).SetValue(null, on ? _behind : first);
        VRCCameraSettings seen = VRCCameraSettings.ScreenCamera;
        typeof(VRCCameraSettings).GetField("GetCameraMode", Hidden).SetValue(seen, (Func<VRCCameraMode>)(() => VRCCameraMode.Screen));
    }

    /// How far the screen camera, as the world is told of it, stands from the tracked head.
    public float CameraFromHead() { return Vector3.Distance(VRCCameraSettings.ScreenCamera.Position, Networking.LocalPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position); }

    // ---------------------------------------------------------------- aiming

    /// The ray that decides what is pointed at: the held tool's, else in VR the beam the world draws (what a player
    /// steers by) or the bare hand, else on desktop the middle of the screen.
    void Ray(out Vector3 o, out Vector3 d)
    {
        if (Holding) { o = _tip.position; d = _tip.forward; return; }
        if (!VR) { o = Eye.transform.position; d = Eye.transform.forward; return; }
        var beam = Field<LineRenderer>(Tool, "beam");
        if (!ToolIsPickup && beam != null && beam.enabled && beam.gameObject.activeInHierarchy && beam.positionCount > 1)
        {
            Vector3 a = beam.GetPosition(0), b = beam.GetPosition(beam.positionCount - 1);
            if (!beam.useWorldSpace) { a = beam.transform.TransformPoint(a); b = beam.transform.TransformPoint(b); }
            if ((b - a).sqrMagnitude > 0.0004f) { o = a; d = (b - a).normalized; return; }
        }
        o = _handRay.position; d = _handRay.forward;
    }

    /// VR: is a beam drawn that the player could steer by? Without one the rig aims with the bare hand, as a person would, and misses.
    public bool BeamShown { get { var b = Field<LineRenderer>(Tool, "beam"); return b != null && b.enabled && b.gameObject.activeInHierarchy && b.positionCount > 1; } }

    /// Degrees between where the hand's tracking data points and where the drawn beam goes.
    public float BeamAngle() { Vector3 o, d; Ray(out o, out d); return Vector3.Angle(Networking.LocalPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.RightHand).rotation * Vector3.forward, d); }

    /// Seen from beside the player: the hand (orange box, pointing as its tracking data does), the beam and what it meets.
    public Texture2D Beside(Vector3 target)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        UnityEngine.Object.DestroyImmediate(box.GetComponent<Collider>());
        box.transform.SetPositionAndRotation(_hand.position, _hand.rotation); box.transform.localScale = new Vector3(0.03f, 0.03f, 0.16f);
        box.GetComponent<Renderer>().material.color = new Color(1f, 0.45f, 0.05f);
        Vector3 mid = (_hand.position + target) / 2, side = Vector3.Cross(Vector3.up, target - _hand.position).normalized, from = mid + side * 0.7f + Vector3.up * 0.45f;
        var t = Take(Eye, from, Quaternion.LookRotation(mid - from), 60, 700, 500);
        UnityEngine.Object.DestroyImmediate(box);
        return t;
    }

    void Turn(Vector3 p)
    {
        if (VR)
        {
            // only the head: a player in VR does not swing the play area about to look at something
            for (int i = 0; i < 2; i++) _neck.rotation = Quaternion.LookRotation(p - _tracking.GetTrackingTransform(VRCPlayerApi.TrackingDataType.Head).position);
            return;
        }
        Body.GetPlayerController().LookTowardsPoint(p);
        _tracking.LookTowardsPoint(p);
    }

    /// One frame's worth of turning towards p. The error left over is seen and corrected next frame, as people do.
    void Track(Vector3 p)
    {
        _aim = p;
        Vector3 at = p;
        if (Jitter > 0)
        {
            Vector3 off = new Vector3((float)Dice.NextDouble() - 0.5f, (float)Dice.NextDouble() - 0.5f, (float)Dice.NextDouble() - 0.5f) * 2;
            at += off * Vector3.Distance(p, Eye.transform.position) * Mathf.Tan(Jitter * Mathf.Deg2Rad);
        }
        if (Tremor > 0)
        {
            // a random walk pulled back to the middle, about 0.3 s long, never further out than Tremor
            float dt = Mathf.Min(Time.deltaTime, 0.05f), keep = Mathf.Exp(-dt / 0.3f), kick = Mathf.Sqrt(1 - keep * keep) * Tremor * 0.5f;
            _wander = Vector2.ClampMagnitude(_wander * keep + new Vector2(Bell(), Bell()) * kick, Tremor);
            Vector3 eye = Eye.transform.position, way = p - eye, side = Vector3.Cross(Vector3.up, way).normalized, up = Vector3.Cross(way, side).normalized;
            at += (side * Mathf.Tan(_wander.x * Mathf.Deg2Rad) + up * Mathf.Tan(_wander.y * Mathf.Deg2Rad)) * way.magnitude;
        }
        if (!VR) { Turn(_look + (at - p)); return; }
        Vector3 o, d;
        Ray(out o, out d);
        Quaternion inv = Quaternion.Inverse(_hand.rotation), beam = inv * Quaternion.LookRotation(d, _hand.up);
        Vector3 off2 = inv * (o - _hand.position);
        Turn(p);
        Vector3 head = _tracking.GetTrackingTransform(VRCPlayerApi.TrackingDataType.Head).position, ahead = p - head; ahead.y = 0;
        Quaternion yaw = ahead.sqrMagnitude > 0.001f ? Quaternion.LookRotation(ahead) : Quaternion.identity;
        Vector3 place = head + yaw * new Vector3(0.2f, -0.4f, 0.3f);
        // the beam sits a little off the hand: solve for the turn that sends it through the spot
        Quaternion r = _hand.rotation;
        for (int i = 0; i < 6; i++) r = Quaternion.LookRotation(at - (place + r * off2)) * Quaternion.Inverse(beam);
        _hand.SetPositionAndRotation(place, r);
    }

    Vector2 _wander;
    float Bell() { return Mathf.Sqrt(-2 * Mathf.Log(1 - (float)Dice.NextDouble() * 0.9999f)) * Mathf.Cos(6.2832f * (float)Dice.NextDouble()); }

    Vector3 Error(Vector3 p) { Vector3 o, d; Ray(out o, out d); return p - (o + d * Vector3.Dot(p - o, d)); }
    void Correct(Vector3 p) { if (!VR) _look += Error(p); }

    /// Where the beam through p goes on to meet the floor worked on. A wall held low follows this spot.
    public IEnumerator FloorBehind(Vector3 p, Action<Vector3> found)
    {
        yield return Aim(p);
        Vector3 o, d; Ray(out o, out d);
        float y = Plan(0, 0).y;
        found(o + d * ((y - o.y) / Mathf.Min(d.y, -0.01f)));
    }

    /// ClientSim lets a desktop player look 70 degrees down and 80 up. Whether the client does the same is not known here.
    void CheckAim(Vector3 p)
    {
        float off = Error(p).magnitude;
        if (off < 0.1f) return;
        Vector3 o, d; Ray(out o, out d);
        float down = Mathf.Asin(Mathf.Clamp((o.y - p.y) / Vector3.Distance(o, p), -1, 1)) * Mathf.Rad2Deg;
        OffAim = "aim ends " + off.ToString("F2") + " m beside the spot, which lies " + down.ToString("F0") + " degrees down" + (!VR && down > 69 ? ": steeper than the 70 a desktop player can look in ClientSim" : "");
    }

    /// Brings the beam onto p and keeps it there a few frames.
    public IEnumerator Aim(Vector3 p)
    {
        _look = p;
        float j = Jitter, tr = Tremor; Jitter = 0; Tremor = 0;
        for (int i = 0; i < 12; i++)
        {
            Track(p);
            yield return Frames(2);
            if (Error(p).magnitude < 0.01f) break;
            Correct(p);
        }
        CheckAim(p); _arrived = Time.frameCount;
        if (Error(p).magnitude > 0.03f) Debug.Log("[PlayTest] note: could not aim exactly at " + p + ", off by " + Error(p).magnitude.ToString("F2") + " m");
        Jitter = j; Tremor = tr;
        for (int i = 0; i < 3; i++) { Track(p); yield return null; }
    }

    // ---------------------------------------------------------------- buttons

    void Tell(MethodInfo what, bool down) { what.Invoke(_events, new object[] { down, HandType.RIGHT }); }

    void Use(bool down)
    {
        // Unity knows of the button before VRChat tells anybody
        if (!VR) { if (down) HBTestInput.On?.Press(KeyCode.Mouse0); else HBTestInput.On?.Release(KeyCode.Mouse0); }
        _input.SendUseEvent(down, HandType.RIGHT);
        if (TwicePerClick) Tell(_useEvent, down);
        if (!VR) Tell(_grabEvent, down); // VRChat lists the left mouse button for both Use and Grab
    }
    /// For comparing with the browser version: where the ray of each press starts, how steep it is, what it meets. Plan metres.
    public bool Trace;
    int _arrived;                     // frame in which the last drag came to rest on its spot
    void Say(string when)
    {
        Vector3 o, d; Ray(out o, out d);
        Vector3 a = View.transform.InverseTransformPoint(o);
        bool hit = Physics.Raycast(o, d, out RaycastHit h, 60, 1, QueryTriggerInteraction.Collide);
        Vector3 b = hit ? View.transform.InverseTransformPoint(h.point) : Vector3.zero, w = View.transform.InverseTransformPoint(_aim);
        string P3(Vector3 v) { return v.x.ToString("F2") + "," + v.z.ToString("F2") + "," + v.y.ToString("F2"); }
        Debug.Log("[PlayTest] ray " + when + " from " + P3(a) + " aimed at " + P3(w) + ", " + (Mathf.Asin(-d.y) * Mathf.Rad2Deg).ToString("F0") + " degrees down, passes it by " + (Error(_aim).magnitude * 1000).ToString("F0") + " mm, meets " + (hit ? P3(b) + " (" + h.transform.name + ")" : "nothing"));
    }

    public void Down() { if (Trace) Say("press"); _pressed = true; Use(true); }
    public void Up() { if (!_pressed) return; if (Trace) Say("release, " + (Time.frameCount - _arrived) + " frames at rest,"); _pressed = false; Use(false); }

    public IEnumerator Pull(Vector3 p)
    {
        yield return Aim(p);
        Down();
        if (!Quick) yield return Hold(2);
        if (Wobble > 0)
        {
            Vector3 eye = VR ? _hand.position : Eye.transform.position;
            Vector3 o, before, after, to = eye + Quaternion.AngleAxis(-Wobble, Eye.transform.right) * (p - eye);
            Ray(out o, out before);
            yield return Frames(1); _look += to - _aim; Track(to); yield return Frames(3);
            Ray(out o, out after);
            Slipped = Vector3.Angle(before, after);
        }
        else if (!Quick) yield return Hold(2);
        Up();
        yield return Frames(4);
    }

    IEnumerator Hold(int frames) { for (int i = 0; i < frames; i++) { Track(_aim); yield return null; } }

    /// Press at the first point, move the beam through the others at a hand's pace, release. `before` runs just before letting go.
    public IEnumerator Drag(IList<Vector3> path, Action before = null, bool letGo = true)
    {
        yield return Aim(path[0]);
        Down();
        yield return Hold(5);
        for (int k = 1; k < path.Count; k++)
        {
            int n = Mathf.Clamp(Mathf.CeilToInt(Vector3.Distance(path[k - 1], path[k]) / 0.25f), 6, 40);
            for (int i = 1; i <= n; i++)
            {
                Vector3 p = Vector3.Lerp(path[k - 1], path[k], i / (float)n); _look += p - _aim; Track(p);
                if (Hitch > 0 && i == n / 2) System.Threading.Thread.Sleep(Hitch);
                yield return null;
            }
            float j = Jitter, tr = Tremor; Jitter = 0; Tremor = 0;
            for (int i = 0; i < 8; i++) { Track(path[k]); yield return Frames(2); if (Error(path[k]).magnitude < 0.01f) break; Correct(path[k]); }
            CheckAim(path[k]); _arrived = Time.frameCount;
            Jitter = j; Tremor = tr;
            yield return Hold(4);
        }
        if (before != null) before();
        if (letGo) Up();
        yield return Frames(5);
    }

    /// Keeps the beam near the spot last aimed at, for a time instead of a number of frames.
    public IEnumerator Rest(float seconds) { float end = Time.time + seconds; while (Time.time < end) { Track(_aim); yield return null; } }

    /// A press as a hand gives it: `held` seconds long, `times` times with `gap` seconds between.
    public IEnumerator Click(Vector3 p, float held, int times = 1, float gap = 0.12f)
    {
        yield return Aim(p);
        for (int i = 0; i < times; i++)
        {
            if (i > 0) yield return Rest(gap);
            Down(); yield return Rest(held); Up(); yield return Frames(1);
        }
        yield return Frames(3);
    }

    /// Press, wait, then move on to the second spot in `time` seconds and let go at once: no settling, no correcting on the way.
    public IEnumerator Stroke(Vector3 from, Vector3 to, float wait, float time, bool aimed = false)
    {
        if (!aimed) yield return Aim(from);
        Down(); yield return Rest(wait);
        float start = Time.time, f = 0;
        while (f < 1) { f = Mathf.Clamp01((Time.time - start) / time); Vector3 p = Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, f)); _look += p - _aim; Track(p); yield return null; }
        yield return Rest(0.15f);
        Up(); yield return Frames(4);
    }

    /// Turns to a spot in one frame, without settling: for things that move.
    public void Snap(Vector3 p) { _look = p; for (int i = 0; i < 3; i++) Track(p); }

    /// Straight ahead: nothing is aimed at, only the head and hand turn.
    public Vector3 Ahead(float metres) { Vector3 o, d; Ray(out o, out d); return o + d * metres; }
    /// Degrees between the beam and a spot, seen from where the beam starts.
    public float Off(Vector3 spot) { Vector3 o, d; Ray(out o, out d); return Vector3.Angle(d, spot - o); }

    // ---------------------------------------------------------------- the menu at a thing

    public static readonly string[] Taps = { "TAP_DOOR", "TAP_WINDOW", "TAP_FURNISH", "TAP_WALL", "TAP_ROOM", "TAP_MOVE", "TAP_DRAW", "TAP_TURN", "TAP_LOOK", "TAP_SAME", "TAP_DELETE" };
    static int Number(string name) { FieldInfo f = typeof(HBSchema).Assembly.GetTypes().Where(t => t.Name == "HBMenu").Select(t => t.GetField(name, Hidden)).FirstOrDefault(x => x != null); return f == null ? -1 : (int)f.GetRawConstantValue(); }
    UdonSharpBehaviour TapMenu()
    {
        Type type = typeof(HBHand).Assembly.GetType("HBTapMenu");
        return type == null ? null : UnityEngine.Object.FindObjectOfType(type, true) as UdonSharpBehaviour;
    }
    public bool HasTapMenu => TapMenu() != null;
    public bool MenuOpen { get { var m = TapMenu(); return m != null && Var<bool>(UdonSharpEditorUtility.GetBackingUdonBehaviour(m), "open"); } }
    public int MenuHover { get { var m = TapMenu(); return m == null ? -1 : Var<int>(UdonSharpEditorUtility.GetBackingUdonBehaviour(m), "hover", -1); } }
    /// Middle of a tile of the menu, or zero when it does not show. name: one of Taps.
    public Vector3 Tap(string name)
    {
        var m = TapMenu(); int n = Number(name);
        if (m == null || n < 0) return Vector3.zero;
        UdonSharpEditorUtility.CopyUdonToProxy(m); // public values only; the place needs private ones as well
        var u = UdonSharpEditorUtility.GetBackingUdonBehaviour(m);
        foreach (FieldInfo f in m.GetType().GetFields(BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            if (f.FieldType.IsPrimitive && u.TryGetProgramVariable(f.Name, out object v) && v != null && v.GetType() == f.FieldType) f.SetValue(m, v);
        return (Vector3)m.GetType().GetMethod("TilePoint", Hidden).Invoke(m, new object[] { n });
    }
    public static int TapNumber(string name) { return Number(name); }
    /// What stands on the tile, for a player who reads.
    public static string TapWord(string name)
    {
        MethodInfo m = typeof(HBSchema).Assembly.GetTypes().Where(t => t.Name == "HBMenu").Select(t => t.GetMethod("TapName", Hidden)).FirstOrDefault(x => x != null);
        return m == null ? "" : (string)m.Invoke(null, new object[] { Number(name) });
    }
    public List<string> Showing() { return Taps.Where(t => Tap(t) != Vector3.zero).ToList(); }

    public IEnumerator Grab(Vector3 p)
    {
        yield return Aim(p); yield return Frames(4);
        _input.SendGrabEvent(true, HandType.RIGHT); yield return Frames(3);
        _input.SendGrabEvent(false, HandType.RIGHT); yield return Seconds(0.7f);
    }

    public IEnumerator Drop() { _input.SendDropEvent(true, HandType.RIGHT); yield return Frames(3); _input.SendDropEvent(false, HandType.RIGHT); yield return Frames(5); }

    /// Some other thing to hold, a cup say. The building must go on with it in the hand.
    public IEnumerator HoldSomething(Action<bool> held)
    {
        var cup = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cup.SetActive(false);
        cup.name = "Cup"; cup.layer = LayerMask.NameToLayer("Pickup"); cup.transform.localScale = Vector3.one * 0.08f;
        cup.GetComponent<Collider>().isTrigger = true;
        var rb = cup.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
        var p = cup.AddComponent<VRCPickup>(); p.AutoHold = VRC_Pickup.AutoHoldMode.Yes; p.proximity = 3; p.orientation = VRC_Pickup.PickupOrientation.Any;
        cup.transform.position = Eye.transform.position + Quaternion.Euler(0, Eye.transform.eulerAngles.y, 0) * new Vector3(0, -0.4f, 0.9f);
        cup.SetActive(true);
        yield return Frames(3);
        yield return Grab(cup.transform.position);
        held(p.IsHeld);
    }

    public IEnumerator Scroll(int notches)
    {
        NoDesk();
        for (int i = 0; i < Mathf.Abs(notches); i++) { HBTestInput.On.Notch(Math.Sign(notches)); yield return Frames(4); }
    }

    /// A free-spinning wheel or touchpad: many small steps, or several notches in one frame.
    public IEnumerator Roll(float each, int times) { NoDesk(); for (int i = 0; i < times; i++) { HBTestInput.On.Notch(each); yield return Frames(1); } yield return Frames(4); }

    /// A player in VR has no wheel and no keys: a test that uses them there is wrong.
    void NoDesk() { if (VR) throw new InvalidOperationException("a VR player has no keyboard and no wheel"); }

    public IEnumerator Key(KeyCode k) { NoDesk(); HBTestInput.On.Press(k); yield return Frames(3); HBTestInput.On.Release(k); yield return Frames(3); }

    /// Right stick out and back, as the values VRChat sends on the way.
    public IEnumerator Flick(string way)
    {
        string axis = way == "up" || way == "down" ? UdonManager.UDON_LOOK_VERTICAL : UdonManager.UDON_LOOK_HORIZONTAL;
        float s = way == "up" || way == "right" ? 1 : -1;
        foreach (float v in new[] { 0.4f, 0.9f, 1f, 0.5f, 0f }) { UdonManager.Instance.RunInputAction(axis, new UdonInputEventArgs(s * v, HandType.RIGHT)); yield return Frames(2); }
    }

    /// Desktop: right mouse, which VRChat also reports as Drop. VR: a short grip, whose release arrives as InputGrab(false).
    void CancelButton(bool down)
    {
        if (VR) { Tell(_grabEvent, down); return; }
        if (down) HBTestInput.On.Press(KeyCode.Mouse1); else HBTestInput.On.Release(KeyCode.Mouse1);
        Tell(_dropEvent, down);
    }
    public IEnumerator Cancel() { CancelButton(true); yield return Frames(4); CancelButton(false); yield return Frames(4); }

    /// Esc with the button still down: VRChat's menu opens and a release arrives, though no finger has moved.
    /// Which of the two the world hears of first is the client's affair.
    public IEnumerator EscapeWhilePressed(bool releaseFirst)
    {
        if (!releaseFirst) HBTestInput.On.Press(KeyCode.Escape);
        Tell(_useEvent, false); Tell(_grabEvent, false);
        if (releaseFirst) { yield return Frames(2); HBTestInput.On.Press(KeyCode.Escape); }
        yield return Frames(3); HBTestInput.On.Release(KeyCode.Escape); }
    /// A release that never arrives, as when the hand loses tracking. The button is up all the same.
    public void LoseRelease() { _pressed = false; if (!VR) HBTestInput.On?.Release(KeyCode.Mouse0); }
    /// Trigger of the other hand, wherever that hand is.
    public IEnumerator OtherHand() { _useEvent.Invoke(_events, new object[] { true, HandType.LEFT }); yield return Frames(4); _useEvent.Invoke(_events, new object[] { false, HandType.LEFT }); yield return Frames(4); }
    public void Grip(bool down) { Tell(_grabEvent, down); }

    /// Keys struck one after another, as when a chat line is typed.
    public IEnumerator Type(params KeyCode[] keys) { NoDesk(); foreach (KeyCode k in keys) { HBTestInput.On.Press(k); yield return Frames(2); HBTestInput.On.Release(k); yield return Frames(1); } }

    /// Opening VRChat's menu or chat lets go of everything: releases arrive, no presses.
    public void MenuOpens() { Tell(_useEvent, false); Tell(typeof(ClientSimUdonInput).GetMethod("JumpInput", Hidden), false); }

    /// Where a tile of the bar stands in VR, or zero when it does not show. what: a name such as CMD_TOOL.
    public Vector3 Tile(string what, int arg)
    {
        Type bar = typeof(HBHand).Assembly.GetType("HBBar");
        var b = bar == null ? null : UnityEngine.Object.FindObjectOfType(bar) as UdonSharpBehaviour;
        if (b == null) return Vector3.zero;
        FieldInfo f = typeof(HBSchema).Assembly.GetTypes().Where(t => t.Name == "HBMenu" || t == bar).Select(t => t.GetField(what, Hidden)).FirstOrDefault(x => x != null);
        MethodInfo m = bar.GetMethod("TilePoint", Hidden);
        if (f == null || m == null) return Vector3.zero;
        UdonSharpEditorUtility.CopyUdonToProxy(b); // the place is worked out by the same C#, from the running program's values
        return (Vector3)m.Invoke(b, new object[] { (int)f.GetRawConstantValue(), arg });
    }

    /// Is this item of the bar (a name such as I_PICK) showing in the running world?
    public bool BarShows(string item)
    {
        Type bar = typeof(HBHand).Assembly.GetType("HBBar");
        var b = bar == null ? null : UnityEngine.Object.FindObjectOfType(bar) as UdonSharpBehaviour;
        FieldInfo f = bar == null ? null : bar.GetField(item, Hidden);
        if (b == null || f == null) return false;
        var place = Var<Vector4[]>(UdonSharpEditorUtility.GetBackingUdonBehaviour(b), "_place");
        return place != null && place[(int)f.GetRawConstantValue()].w > 0.5f;
    }

    /// The words under the crosshair, as the running program has them.
    public string Tag => Var(Hand, "tagText", "");

    public IEnumerator Respawn() { Networking.LocalPlayer.Respawn(); yield return Frames(10); }

    /// Not something a player can do. For trying the rig on a tool that has no working way to change modes.
    public IEnumerator Event(UdonBehaviour u, string name) { Shortcuts++; u.SendCustomEvent(name); yield return Frames(3); }

    // ---------------------------------------------------------------- moving

    /// Keeps the height when the player is lifted above the plot (view from above).
    public IEnumerator Stand(Vector3 p)
    {
        float y = Networking.LocalPlayer.GetPosition().y;
        if (y > p.y + 4) p.y = y;
        Networking.LocalPlayer.TeleportTo(p + Vector3.up * 0.05f, Networking.LocalPlayer.GetRotation());
        yield return Frames(10);
    }

    /// Movement as the sticks or W A S D give it. ClientSim's own player code turns it into steps, with its speed, gravity and step height.
    class Legs : ClientSimInputBase
    {
        public Vector2 Push;
        public override float GetMovementHorizontal() { return Push.x; }
        public override float GetMovementVertical() { return Push.y; }
        public override float GetLookHorizontal() { return 0; }
        public override float GetLookVertical() { return 0; }
        public override float GetPickupRotateUpDown() { return 0; }
        public override float GetPickupRotateLeftRight() { return 0; }
        public override float GetPickupRotateCwCcw() { return 0; }
        public override float GetPickupManipulateDistance() { return 0; }
    }
    readonly Legs _legs = new Legs();

    void GrowLegs()
    {
        object body = Body.GetPlayerController();
        body.GetType().GetField("_input", Hidden).SetValue(body, _legs);
        typeof(ClientSimUdonInput).GetField("_input", Hidden).SetValue(_events, _legs); // so InputMove reaches the world as well
    }

    public readonly List<Vector3> Trail = new List<Vector3>(); // where the last walk went, plan metres with height

    public string BodySize()
    {
        var c = Body.GetComponentInChildren<CharacterController>();
        return "ClientSim's body: " + c.height.ToString("F2") + " high, radius " + c.radius.ToString("F2") + ", skin " + c.skinWidth.ToString("F2") + ", from " + (c.transform.TransformPoint(c.center).y - c.height / 2 - Networking.LocalPlayer.GetPosition().y).ToString("F2") + " above the feet, eyes at " + (Eye.transform.position.y - Networking.LocalPlayer.GetPosition().y).ToString("F2");
    }

    /// Solid things within 6 cm of the player's body, with their extent in plan metres.
    string Touching()
    {
        var c = Body.GetComponentInChildren<CharacterController>();
        Vector3 mid = c.transform.TransformPoint(c.center); float r = c.radius + 0.06f, half = Mathf.Max(0, c.height / 2 - c.radius);
        var all = Physics.OverlapCapsule(mid + Vector3.up * half, mid - Vector3.up * half, r, ~0, QueryTriggerInteraction.Ignore).Where(h => h != c && !h.transform.IsChildOf(c.transform));
        string P3(Vector3 v) { return v.x.ToString("F2") + "," + v.z.ToString("F2") + "," + v.y.ToString("F2"); }
        return "(body radius " + c.radius.ToString("F2") + ", step " + c.stepOffset.ToString("F2") + ", slope " + c.slopeLimit.ToString("F0") + ") " + string.Join("; ", all.Select(h => (h.transform.parent ? h.transform.parent.name + "/" : "") + h.name + " " + h.GetType().Name + " " + P3(View.transform.InverseTransformPoint(h.bounds.min)) + " to " + P3(View.transform.InverseTransformPoint(h.bounds.max))));
    }

    /// Walks straight towards a spot, no way-finding. Walls and furniture stop it. LastWalk says where it got stuck.
    public IEnumerator Walk(Vector3 to)
    {
        float left = 0, best = float.MaxValue, start = Time.time, stuck = Time.time;
        Trail.Clear();
        while (Time.time - start < 30)
        {
            Vector3 at = Networking.LocalPlayer.GetPosition(), d = to - at; d.y = 0;
            left = d.magnitude;
            Vector3 local = View.transform.InverseTransformPoint(at);
            if (Trail.Count == 0 || Vector3.Distance(Trail[Trail.Count - 1], local) > 0.1f) Trail.Add(local);
            if (left < 0.1f) break;
            if (left < best - 0.02f) { best = left; stuck = Time.time; } else if (Time.time - stuck > 1f) break;
            Turn(new Vector3(to.x, Eye.transform.position.y - 0.3f, to.z) + d.normalized * 2);
            Vector3 push = Body.GetPlayerController().transform.InverseTransformDirection(d.normalized) * Mathf.Clamp(left / 0.5f, 0.3f, 1);
            _legs.Push = new Vector2(push.x, push.z);
            yield return null;
        }
        _legs.Push = Vector2.zero;
        yield return Frames(5);
        LastWalk = "";
        if (left < 0.1f) yield break;
        Vector3 p = View.transform.InverseTransformPoint(Networking.LocalPlayer.GetPosition()), way = to - Networking.LocalPlayer.GetPosition(); way.y = 0;
        string front = Physics.CapsuleCast(Networking.LocalPlayer.GetPosition() + Vector3.up * 0.3f, Networking.LocalPlayer.GetPosition() + Vector3.up * 1.5f, 0.15f, way.normalized, out RaycastHit h, 0.4f, ~0, QueryTriggerInteraction.Ignore) ? h.collider.name : "nothing solid";
        LastWalk = "stopped " + left.ToString("F2") + " m short at " + p.x.ToString("F2") + "," + p.z.ToString("F2") + ", height " + p.y.ToString("F2") + "; in front: " + front + "; touching: " + Touching() + "; last way: " + string.Join(" ", Trail.Skip(Math.Max(0, Trail.Count - 6)).Select(v => v.x.ToString("F2") + "," + v.z.ToString("F2") + "," + v.y.ToString("F2")));
    }

    // ---------------------------------------------------------------- reading the house

    public static IEnumerable<int> Records(int[] t, int kind)
    {
        for (int o = HBSchema.HEADER; o < HBStore.At(t[HBSchema.COUNT]); o += HBSchema.STRIDE) if (kind == 0 || t[o + HBSchema.KIND] == kind) yield return o;
    }
    public int Count(int kind) { return Records(Table, kind).Count(); }

    /// Can the spot be seen from where the player stands, or does something stand in front?
    public bool InView(Vector3 spot)
    {
        Vector3 from = Eye.transform.position, way = spot - from;
        return !Physics.Raycast(from, way.normalized, out RaycastHit h, way.magnitude - 0.1f, 1, QueryTriggerInteraction.Collide);
    }

    /// Every record as text, in an order that does not depend on history.
    public static string Print(int[] t) { return string.Join("\n", Records(t, 0).Select(o => string.Join(",", Enumerable.Range(o, HBSchema.STRIDE).Select(i => t[i]))).OrderBy(s => s, StringComparer.Ordinal)); }

    // ---------------------------------------------------------------- pictures

    static readonly Color Sky = new Color(0.8f, 0.87f, 0.92f);

    static Texture2D Take(Camera like, Vector3 pos, Quaternion rot, float fov, int w, int h)
    {
        var cam = new GameObject("Shot").AddComponent<Camera>();
        cam.CopyFrom(like); cam.stereoTargetEye = StereoTargetEyeMask.None;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Sky; cam.fieldOfView = fov;
        cam.transform.SetPositionAndRotation(pos, rot);
        var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
        cam.targetTexture = rt; cam.aspect = w / (float)h; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
        RenderTexture.active = null; cam.targetTexture = null;
        RenderTexture.ReleaseTemporary(rt);
        UnityEngine.Object.DestroyImmediate(cam.gameObject);
        return tex;
    }

    /// What the player sees, with the desktop crosshair drawn in.
    public Texture2D Seen()
    {
        var t = Take(Eye, Eye.transform.position, Eye.transform.rotation, VR ? 80 : 60, 800, 500);
        if (!VR) for (int i = -6; i <= 6; i++) { if (Math.Abs(i) < 2) continue; t.SetPixel(400 + i, 250, Color.black); t.SetPixel(400, 250 + i, Color.black); }
        t.Apply();
        return t;
    }

    /// The whole plot from above and behind.
    public Texture2D Above()
    {
        Vector3 mid = Plan(6.1f, 3.8f, 0), from = mid + new Vector3(-3.5f, 13.5f, -11f);
        // the bar is drawn into whatever camera looks; it belongs to the player's view only
        Type bar = typeof(HBHand).Assembly.GetType("HBBar");
        var parts = bar == null ? new Renderer[0] : UnityEngine.Object.FindObjectsOfType(bar).SelectMany(b => ((Component)b).GetComponentsInChildren<Renderer>()).Where(r => r.enabled).ToArray();
        foreach (var r in parts) r.enabled = false;
        var t = Take(Eye, from, Quaternion.LookRotation(mid - from), 50, 560, 500);
        foreach (var r in parts) r.enabled = true;
        return t;
    }

    public static void Save(string file, params Texture2D[] side)
    {
        var all = new Texture2D(side.Sum(t => t.width) + 8 * (side.Length - 1), side.Max(t => t.height), TextureFormat.RGB24, false);
        int x = 0;
        foreach (var t in side) { all.SetPixels(x, 0, t.width, t.height, t.GetPixels()); x += t.width + 8; }
        all.Apply();
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        File.WriteAllBytes(file, all.EncodeToJPG(82));
        foreach (var t in side) UnityEngine.Object.DestroyImmediate(t);
        UnityEngine.Object.DestroyImmediate(all);
    }
}
