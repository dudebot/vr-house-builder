using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HouseBuilder;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDK3.ClientSim;
using VRC.SDKBase;
using VRC.Udon;
using VRC.Udon.Common;

/// Plays the world in ClientSim the way a player would: look, grip, trigger. Every edit goes through the
/// simulated player's grab and use inputs, the held tool and the menu board; nothing calls the tool directly.
/// Teleporting stands in for walking. Results are read back from the running Udon programs.
/// Menu "House Builder > 3", or in batch mode: -executeMethod HouseBuilderPlayTest.Run [-shots DIR]
public static class HouseBuilderPlayTest
{
    const string Flag = "HouseBuilder.PlayTest", Shots = "HouseBuilder.Shots";
    static readonly Stack<IEnumerator> Work = new Stack<IEnumerator>();
    static readonly List<string> Failures = new List<string>(), Errors = new List<string>();
    static int _checks, _frame, _shot;
    static double _deadline;

    [MenuItem("House Builder/3  Play test")]
    public static void Run()
    {
        string[] a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-shots");
        SessionState.SetString(Shots, i >= 0 && i + 1 < a.Length ? a[i + 1] : "Temp/HouseBuilderShots");
        SessionState.SetBool(Flag, true);
        EditorSceneManager.OpenScene("Assets/HouseBuilder/HouseBuilder.unity");
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Hook()
    {
        if (!SessionState.GetBool(Flag, false)) return;
        _deadline = EditorApplication.timeSinceStartup + 240;
        Application.logMessageReceived += (text, stack, type) =>
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) Errors.Add(text.Split('\n')[0]);
        };
        Work.Push(Test());
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        if (EditorApplication.timeSinceStartup > _deadline) { Check("finished in time", false, "still waiting after 240 s"); Finish(); return; }
        if (!EditorApplication.isPlaying || Time.frameCount == _frame) return;
        _frame = Time.frameCount;
        try
        {
            while (Work.Count > 0)
            {
                if (!Work.Peek().MoveNext()) { Work.Pop(); continue; }
                if (Work.Peek().Current is IEnumerator inner) { Work.Push(inner); continue; }
                return;
            }
        }
        catch (Exception e) { Check("test ran to the end", false, e.ToString()); }
        Finish();
    }

    static void Finish()
    {
        EditorApplication.update -= Tick;
        SessionState.SetBool(Flag, false);
        foreach (var e in Errors.GroupBy(x => x)) Debug.Log("[PlayTest] console error x" + e.Count() + ": " + e.Key);
        bool ok = Failures.Count == 0 && Errors.Count == 0;
        Debug.Log("[PlayTest] " + (ok ? "PASS" : "FAIL") + ": " + (_checks - Failures.Count) + " of " + _checks + " checks, " + Errors.Count + " console errors");
        if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        else EditorApplication.ExitPlaymode();
    }

    static void Check(string what, bool good, string detail = "")
    {
        _checks++;
        if (!good) Failures.Add(what);
        Debug.Log("[PlayTest] " + (good ? "ok   " : "FAIL ") + what + (detail.Length > 0 ? "  (" + detail + ")" : ""));
    }

    // ---------------------------------------------------------------- the running world

    static UdonBehaviour _house, _hand, _view, _flow;
    static HBHand _tool;
    static ClientSimInputBase _input;
    static ClientSimPlayer _player;
    static Transform _menu;
    static HandType _side = HandType.RIGHT;

    static T Var<T>(UdonBehaviour u, string name) { return (T)u.GetProgramVariable(name); }
    static int[] Table => Var<int[]>(_house, "table");
    static int Count => Table[HBSchema.COUNT];
    static Camera Eye => _player.GetCameraProvider().GetCamera();

    static int Kind(int kind)
    {
        int[] t = Table; int n = 0;
        for (int o = HBSchema.HEADER; o < HBStore.At(t[HBSchema.COUNT]); o += HBSchema.STRIDE) if (t[o + HBSchema.KIND] == kind) n++;
        return n;
    }

    static bool HasWall(int x0, int y0, int x1, int y1)
    {
        int[] t = Table;
        for (int o = HBSchema.HEADER; o < HBStore.At(t[HBSchema.COUNT]); o += HBSchema.STRIDE)
        {
            if (t[o + HBSchema.KIND] != HBSchema.K_WALL) continue;
            int a = t[o + HBSchema.X0], b = t[o + HBSchema.Y0], c = t[o + HBSchema.X1], d = t[o + HBSchema.Y1];
            if ((a == x0 && b == y0 && c == x1 && d == y1) || (a == x1 && b == y1 && c == x0 && d == y0)) return true;
        }
        return false;
    }

    /// y of the 4 m test wall, wherever it has been dragged to.
    static int LongWall()
    {
        int[] t = Table;
        for (int o = HBSchema.HEADER; o < HBStore.At(t[HBSchema.COUNT]); o += HBSchema.STRIDE)
            if (t[o + HBSchema.KIND] == HBSchema.K_WALL && t[o + 4] == t[o + 6] && Mathf.Abs(t[o + 3] - t[o + 5]) == 4000) return t[o + 4];
        return int.MinValue;
    }

    static int LastOf(int kind, int field)
    {
        int[] t = Table; int v = -1;
        for (int o = HBSchema.HEADER; o < HBStore.At(t[HBSchema.COUNT]); o += HBSchema.STRIDE) if (t[o + HBSchema.KIND] == kind) v = t[o + field];
        return v;
    }

    static string Walls()
    {
        int[] t = Table; string s = "";
        for (int o = HBSchema.HEADER; o < HBStore.At(t[HBSchema.COUNT]); o += HBSchema.STRIDE)
            if (t[o + HBSchema.KIND] == HBSchema.K_WALL) s += "[" + t[o + 3] + "," + t[o + 4] + " to " + t[o + 5] + "," + t[o + 6] + "] ";
        return s;
    }

    static int Lit(string root, bool rods)
    {
        return Resources.FindObjectsOfTypeAll<Transform>().Where(x => x.name == root && x.gameObject.scene.IsValid() && x.parent != null && x.parent.name == "House")
            .SelectMany(x => x.Cast<Transform>()).Count(x => x.gameObject.activeSelf && x.GetComponent<Renderer>().enabled);
    }

    // ---------------------------------------------------------------- the player

    static IEnumerator Frames(int n) { for (int i = 0; i < n; i++) yield return null; }
    static IEnumerator Seconds(float s) { float end = Time.time + s; while (Time.time < end) yield return null; }
    static IEnumerator Until(Func<bool> f, float limit) { float end = Time.time + limit; while (!f() && Time.time < end) yield return null; }

    static void Look(Vector3 p)
    {
        _player.GetPlayerController().LookTowardsPoint(p);
        ((ClientSimTrackingProviderBase)_player.GetTrackingProvider()).LookTowardsPoint(p);
    }

    /// Turns the head until the tool, which sits below and beside the eye, points at p.
    static IEnumerator Point(Vector3 p)
    {
        Vector3 look = p;
        for (int i = 0; i < 8; i++)
        {
            Look(look);
            yield return Frames(3);
            Vector3 o = _tool.tip.position, d = _tool.tip.forward;
            Vector3 miss = p - (o + d * Vector3.Dot(p - o, d));
            if (miss.magnitude < 0.01f) yield break;
            look += miss;
        }
        Debug.Log("[PlayTest] note: could not aim the tool exactly at " + p);
    }

    static IEnumerator Trigger()
    {
        Mouse();
        _input.SendUseEvent(true, _side); Mouse();
        yield return Frames(3);
        _input.SendUseEvent(false, _side); Mouse();
        yield return Frames(6);
    }

    /// Unity's UI ignores presses when the machine reports no mouse, as in batch mode. Then run its own press
    /// handling by hand: same raycast, same buttons, same ClientSim filter; only the "is there a mouse" test is skipped.
    static void Mouse()
    {
        if (Input.mousePresent) return;
        CursorLockMode was = Cursor.lockState;
        Cursor.lockState = CursorLockMode.None; // ClientSim's module does the same around its own processing
        ProcessMouse.Invoke(InScene<ClientSimInputModule>().First(), null);
        Cursor.lockState = was;
    }

    static readonly System.Reflection.MethodInfo ProcessMouse = typeof(UnityEngine.EventSystems.StandaloneInputModule)
        .GetMethod("ProcessMouseEvent", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance, null, Type.EmptyTypes, null);

    static IEnumerator PointAndPull(Vector3 p) { yield return Point(p); yield return Trigger(); }

    static Vector3 _face = Vector3.back; // which way the player turns to open the menu: somewhere without a wall in the way

    /// Points the tool at the sky and pulls, which brings the board, then presses buttons on it with the trigger.
    static IEnumerator Press(params string[] labels)
    {
        yield return Point(Eye.transform.position + _face + Vector3.up * 2.4f);
        yield return Trigger();
        Vector3 near = _menu.position - Eye.transform.position;
        if (near.magnitude > 1.5f) Check("pointing at the sky brings the menu", false, near.magnitude.ToString("F1") + " m away");
        foreach (string label in labels)
        {
            Button b = _menu.GetComponentsInChildren<Button>().First(x => x.name == label);
            int clicks = 0;
            UnityEngine.Events.UnityAction count = () => clicks++;
            b.onClick.AddListener(count);
            var r = (RectTransform)b.transform;
            // Unity drops clicks while its window is not in front, which a batch run never is.
            foreach (var e in InScene<UnityEngine.EventSystems.EventSystem>())
                typeof(UnityEngine.EventSystems.EventSystem).GetMethod("OnApplicationFocus", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(e, new object[] { true });
            for (int i = 0; i < 3; i++) { Look(r.TransformPoint(r.rect.center)); yield return Frames(2); }
            yield return Trigger();
            b.onClick.RemoveListener(count);
            if (clicks == 1) continue;
            Physics.Raycast(Eye.transform.position, Eye.transform.forward, out RaycastHit hit, 100);
            Check("button '" + label + "' takes one press", false, clicks + " presses; looking at " + (hit.transform ? hit.transform.name : "nothing") + ", " + Pointer());
        }
    }

    static string Pointer()
    {
        var es = UnityEngine.EventSystems.EventSystem.current;
        var input = es.currentInputModule != null ? es.currentInputModule.input : null;
        var hits = new List<UnityEngine.EventSystems.RaycastResult>();
        Vector2 at = input != null ? input.mousePosition : Vector2.zero;
        es.RaycastAll(new UnityEngine.EventSystems.PointerEventData(es) { position = at }, hits);
        return "mouse present " + Input.mousePresent + ", module " + es.currentInputModule + ", at " + at + " of " + Screen.width + "x" + Screen.height + ", eye " + Eye.pixelRect + ", board camera " + _menu.GetComponent<Canvas>().worldCamera + ", UI under it: " + string.Join(", ", hits.Select(h => h.gameObject.name));
    }

    static IEnumerator Stand(Vector3 p) { Networking.LocalPlayer.TeleportTo(p, Quaternion.identity); yield return Frames(10); }

    static Vector3 Plan(float x, float y, float z = 0) { return _view.transform.TransformPoint(new Vector3(x, z, y)); }

    static void Shot(string name, Vector3? from = null, Vector3? at = null)
    {
        string dir = SessionState.GetString(Shots, "Temp/HouseBuilderShots");
        Directory.CreateDirectory(dir);
        Camera eye = Eye, cam = new GameObject("Shot").AddComponent<Camera>();
        cam.CopyFrom(eye);
        cam.stereoTargetEye = StereoTargetEyeMask.None;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.8f, 0.87f, 0.92f);
        cam.fieldOfView = 65;
        if (from.HasValue) { cam.transform.position = from.Value; cam.transform.LookAt(at.Value); }
        var rt = RenderTexture.GetTemporary(1280, 800, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 800, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0); tex.Apply();
        RenderTexture.active = null; cam.targetTexture = null;
        File.WriteAllBytes(Path.Combine(dir, (++_shot).ToString("00") + "-" + name + ".png"), tex.EncodeToPNG());
        RenderTexture.ReleaseTemporary(rt);
        UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(cam.gameObject);
    }

    // ---------------------------------------------------------------- the test

    static UdonBehaviour Program<T>() where T : UdonSharpBehaviour { return UdonSharpEditorUtility.GetBackingUdonBehaviour(UnityEngine.Object.FindObjectOfType<T>()); }

    // ClientSim's objects are flagged as not saved, which FindObjectsOfType leaves out.
    static IEnumerable<T> InScene<T>() where T : Component { return Resources.FindObjectsOfTypeAll<T>().Where(c => c.gameObject.scene.IsValid()); }

    static IEnumerator Test()
    {
        yield return Until(() => ClientSimMain.HasInstance() && Networking.LocalPlayer != null, 20);
        _tool = UnityEngine.Object.FindObjectOfType<HBHand>();
        _house = Program<HBHouse>(); _hand = Program<HBHand>(); _view = Program<HBView>(); _flow = Program<HBFlowView>();
        yield return Until(() => (_player = InScene<ClientSimPlayer>().FirstOrDefault(p => p.Player != null && p.Player.isLocal && p.GetPlayerController() != null)) != null, 20);
        _input = (ClientSimInputBase)InScene<ClientSimInputManager>().First().GetInput();
        _menu = _tool.menu;
        // ClientSim opens its own menu at launch, and nothing can be grabbed behind it. Close it as a player would.
        var pause = InScene<ClientSimMenu>().First();
        yield return Until(() => _input != null && pause.isActiveAndEnabled, 5);
        yield return Seconds(0.5f);
        pause.GetType().GetMethod("ToggleMenu", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance, null, new[] { typeof(bool) }, null).Invoke(pause, new object[] { false });
        yield return Frames(3);
        Check("Udon programs are running", _house.enabled && _hand.enabled && _view.enabled && _flow.enabled);

        // the sample house
        yield return Until(() => Var<bool>(_house, "_loaded"), 10);
        yield return Until(() => Var<int>(_view, "_phase") == 0 && Var<int[]>(_flow, "_m") != null && Var<int[]>(_flow, "_m")[HBFlow.SETTLED_YET] == 1, 25);
        int sample = Count;
        Check("sample house loads", sample > 100, sample + " records, " + Lit("Boxes", false) + " boxes drawn");
        Check("flow settles", Var<int[]>(_flow, "_m")[HBFlow.SETTLED_YET] == 1 && Var<int[]>(_flow, "_m")[HBFlow.REACHED] > 0);
        Vector3 mid = new Vector3(0, 1, 0), high = new Vector3(-9, 9, -11);
        Shot("sample-outside", high, mid);
        Shot("spawn-view");

        Debug.Log("[PlayTest] pointer: " + Pointer());

        // grip picks the tool up
        Look(_tool.transform.position);
        yield return Frames(5);
        _input.SendGrabEvent(true, _side); yield return Frames(3);
        _input.SendGrabEvent(false, _side); yield return Seconds(0.8f);
        Check("grip picks up the tool and it stays held", Var<bool>(_hand, "_held"));
        float off = Vector3.Angle(_tool.tip.forward, Eye.transform.forward);
        Check("the tool points where the player looks", off < 10, off.ToString("F1") + " degrees off");
        Shot("tool-in-hand");

        // inside the sample house
        yield return Stand(new Vector3(-1.8f, 0.1f, -3.2f)); // the living room
        Look(new Vector3(-4, 0.2f, 1)); yield return Seconds(0.5f);
        Shot("flow-inside");
        _face = new Vector3(-1, 0, 0.6f).normalized;
        yield return Press("X-ray wires, pipes");
        Shot("menu-called");
        yield return Until(() => Var<int>(_view, "_phase") == 0, 10);
        Check("x-ray shows wires and pipes", Var<bool>(_view, "xray") && Lit("Rods", true) > 20, Lit("Rods", true) + " rods visible");
        Shot("xray-outside", high, mid);
        Look(new Vector3(-4, 0.8f, 2)); yield return Frames(5);
        Shot("xray-inside");
        yield return Press("X-ray studs");
        yield return Seconds(3);
        Check("x-ray shows studs near the player", Lit("Studs", false) > 10, Lit("Studs", false) + " stud boxes");
        Look(new Vector3(-4, 0.8f, 2)); yield return Frames(5);
        Shot("xray-studs");
        yield return Press("X-ray studs", "X-ray wires, pipes");
        yield return Until(() => Var<int>(_view, "_phase") == 0, 10);
        Check("x-ray switches off", !Var<bool>(_view, "xray") && Lit("Rods", true) == 0 && Lit("Studs", false) == 0);
        yield return Press("Flow"); yield return Frames(5);
        Check("flow switches off", !Var<bool>(_flow, "on") && !_tool.flow.sheet.enabled);
        yield return Press("Flow"); yield return Frames(5);
        Check("flow switches on", Var<bool>(_flow, "on") && _tool.flow.sheet.enabled);

        int before = Var<int>(_house, "level"); float y = Networking.LocalPlayer.GetPosition().y;
        yield return Press("Go up, add level"); yield return Seconds(0.5f);
        Check("go up a level", Var<int>(_house, "level") != before && Networking.LocalPlayer.GetPosition().y > y + 2, "rose " + (Networking.LocalPlayer.GetPosition().y - y).ToString("F2") + " m");
        yield return Press("Go down"); yield return Seconds(0.5f);
        Check("go down again", Var<int>(_house, "level") == before);

        // an empty plot: every kind of edit, by trigger
        yield return Press("Save 1"); yield return Seconds(0.5f);
        yield return Press("New empty plot"); yield return Seconds(1);
        Check("new plot is a level and a floor", Count == 2, Count + " records");
        yield return Stand(Plan(0, -3.2f, 0.1f));
        _face = Vector3.back;
        yield return Press("Wall");
        Check("pressing a menu button does not build behind the board", !Var<bool>(_hand, "_drawing") && Count == 2);
        yield return Press("Stop drawing");
        yield return Point(Plan(-2, 0)); yield return Trigger();
        yield return Point(Plan(1, 0)); yield return Frames(5);
        Shot("wall-ghost");
        yield return Point(Plan(2, 0)); yield return Trigger(); yield return Seconds(0.3f);
        Check("two pulls place a snapped wall", HasWall(-2000, 0, 2000, 0), Walls());
        yield return PointAndPull(Plan(2.04f, 2.03f)); yield return Seconds(0.3f);
        Check("the next pull chains a wall from the corner, snapped to the grid", HasWall(2000, 0, 2000, 2000), Walls());
        yield return Press("Stop drawing");
        Look(Plan(0, 1, 0.5f)); yield return Seconds(1);
        Shot("two-walls", Plan(-5, -5, 5), Plan(0, 0, 0.5f));

        int n = Count;
        yield return Press("Undo mine"); yield return Seconds(0.3f);
        Check("undo takes back the last wall only", Count == n - 1 && HasWall(-2000, 0, 2000, 0) && !HasWall(2000, 0, 2000, 2000), Walls());
        yield return Press("Redo mine"); yield return Seconds(0.3f);
        Check("redo brings it back", Count == n && HasWall(2000, 0, 2000, 2000), Walls());

        yield return Press("Door, window");
        yield return PointAndPull(Plan(0.3f, -0.06f, 1.0f)); yield return Seconds(0.3f);
        Check("a door goes into the wall it points at", Kind(HBSchema.K_OPENING) == 1);
        yield return Press("Furniture");
        yield return PointAndPull(Plan(-3, -1)); yield return Seconds(0.3f);
        Check("furniture is placed", Kind(HBSchema.K_FURNITURE) == 1);
        Shot("door-and-bed", Plan(-5, -5, 4), Plan(0, 0, 0.5f));

        yield return Press("Move wall");
        yield return Point(Plan(-1.4f, -0.06f, 0.15f));
        _input.SendUseEvent(true, _side); yield return Frames(4);
        Vector3 foot = _view.transform.InverseTransformPoint(_tool.tip.position + _tool.tip.forward * (_tool.tip.position.y / -_tool.tip.forward.y));
        for (int i = 1; i <= 5; i++) { yield return Point(Plan(-1.4f, foot.z + i * 0.2f)); yield return Frames(3); }
        yield return Seconds(1);
        Shot("dragging-wall", Plan(-5, -5, 5), Plan(0, 0, 0.5f));
        _input.SendUseEvent(false, _side); yield return Seconds(0.5f);
        Check("a wall grabbed at its foot follows the beam along the floor", Mathf.Abs(LongWall() - 1000) <= 100, "aimed 1000 mm further, moved " + LongWall());
        yield return Press("Undo mine"); yield return Seconds(0.3f);

        yield return Press("Move wall");
        yield return Point(Plan(-1.4f, -0.06f, 1.6f)); // about level with the hand
        _input.SendUseEvent(true, _side); yield return Frames(4);
        VRCPlayerApi me = Networking.LocalPlayer;
        for (int i = 0; i < 6; i++) { me.TeleportTo(me.GetPosition() + Vector3.forward * 0.1f, me.GetRotation()); yield return Frames(8); }
        _input.SendUseEvent(false, _side); yield return Seconds(0.5f);
        Check("a wall grabbed at chest height follows a step forward", Mathf.Abs(LongWall() - 600) <= 100, "stepped 600 mm, moved " + LongWall());
        yield return Stand(Plan(0, -3.2f, 0.1f));
        yield return Press("Undo mine"); yield return Seconds(0.3f);
        Check("undo puts the dragged wall back", HasWall(-2000, 0, 2000, 0), Walls());

        int walls = Kind(HBSchema.K_WALL);
        yield return Press("Remove");
        yield return PointAndPull(Plan(-1.4f, -0.06f, 1.0f)); yield return Seconds(0.3f);
        Check("remove takes the wall and its door", Kind(HBSchema.K_WALL) == walls - 1 && Kind(HBSchema.K_OPENING) == 0, Walls());
        yield return Press("Undo mine"); yield return Seconds(0.3f);
        Check("undo restores the wall and its door", Kind(HBSchema.K_WALL) == walls && Kind(HBSchema.K_OPENING) == 1);

        // the other tools and types
        yield return Press("Door, window", "Next type", "Next type", "Next type");
        yield return PointAndPull(Plan(-1.3f, -0.06f, 1.2f)); yield return Seconds(0.3f);
        Check("a window goes in beside the door", Kind(HBSchema.K_OPENING) == 2 && LastOf(HBSchema.K_OPENING, HBSchema.O_TYPE) == HBSchema.OP_WINDOW);
        yield return Press("Wire, pipe");
        yield return PointAndPull(Plan(-1.8f, -0.06f, 0.4f)); yield return PointAndPull(Plan(-1.8f, -0.06f, 2.0f)); yield return Seconds(0.3f);
        Check("two pulls run a cable up a wall", Kind(HBSchema.K_ELECTRICAL) == 1);
        yield return Press("Next type", "Next type", "Next type", "Next type", "Next type");
        yield return PointAndPull(Plan(1.6f, -0.06f, 0.5f)); yield return Seconds(0.3f);
        Check("one pull sets an outlet", Kind(HBSchema.K_ELECTRICAL) == 2 && LastOf(HBSchema.K_ELECTRICAL, HBSchema.R_TYPE) == HBSchema.EL_OUTLET);
        yield return Press("Furniture", "Next type", "Turn furniture");
        yield return PointAndPull(Plan(3.2f, -1.5f)); yield return Seconds(0.3f);
        Check("a turned desk is placed", Kind(HBSchema.K_FURNITURE) == 2 && LastOf(HBSchema.K_FURNITURE, HBSchema.U_TYPE) == HBSchema.FU_DESK && LastOf(HBSchema.K_FURNITURE, HBSchema.U_ROT) == 90);
        Shot("all-tools", Plan(-4, -6, 4), Plan(0, 0, 0.5f));
        yield return Press("Change grid"); yield return Seconds(0.3f);
        Check("the grid changes", Table[HBSchema.GRID_SIZE] == 500 && Table[HBSchema.GRID_KIND] == HBGrid.SQUARE);
        yield return Press("Change grid", "Change grid"); yield return Seconds(0.3f);
        Check("and comes round again", Table[HBSchema.GRID_SIZE] == 100 && Table[HBSchema.GRID_KIND] == HBGrid.SQUARE);
        yield return Press("Show code"); yield return Seconds(0.3f);
        int had = Count;
        yield return Press("New empty plot"); yield return Seconds(0.8f);
        yield return Press("Load code"); yield return Seconds(0.8f);
        Check("a house survives going out as text and back in", Count == had, Count + " of " + had + " records");

        // floors: one beside the slab, then away again
        yield return Stand(Plan(3.5f, -3.2f, 0.1f));
        yield return Press("Floor, stair");
        yield return PointAndPull(Plan(5, -4)); yield return PointAndPull(Plan(7, -1)); yield return Seconds(0.3f);
        Check("two pulls place a floor", Kind(HBSchema.K_FLOOR) == 2);
        Shot("second-floor-slab", Plan(-5, -6, 6), Plan(2, -1, 0));
        yield return Press("Remove");
        yield return PointAndPull(Plan(6, -2.5f)); yield return Seconds(0.3f);
        Check("remove takes the floor", Kind(HBSchema.K_FLOOR) == 1);
        yield return Press("Undo mine"); yield return Seconds(0.3f);
        Check("undo brings the floor back", Kind(HBSchema.K_FLOOR) == 2);

        // a second level with a floor over part of the first, then a stair up to it
        yield return Press("Go up, add level"); yield return Seconds(0.3f);
        yield return Press("Go up, add level"); yield return Seconds(1.5f); // no floor up there yet: the player lands on the first one again
        int upper = Var<int>(_house, "level");
        yield return Press("Floor, stair");
        yield return PointAndPull(Plan(2.5f, -1.5f, 2.74f)); yield return PointAndPull(Plan(5, 3.5f, 2.74f)); yield return Seconds(0.3f);
        Check("a floor can be laid on the level above", Kind(HBSchema.K_FLOOR) == 3 && LastOf(HBSchema.K_FLOOR, HBSchema.LEVEL) == upper);
        yield return Press("Go down"); yield return Seconds(1);
        Check("going down while already on the ground stays above it", Mathf.Abs(Networking.LocalPlayer.GetPosition().y) < 0.3f, "at " + Networking.LocalPlayer.GetPosition().y.ToString("F2") + " m");
        yield return Press("Floor, stair", "Next type", "Next type");
        yield return Point(Plan(4.3f, -1)); yield return Frames(5);
        Shot("stair-ghost", Plan(-1, -5, 3), Plan(4, 0, 1));
        yield return Trigger(); yield return Seconds(0.5f);
        Check("one pull places a stair and cuts its hole in the floor above", Kind(HBSchema.K_STAIR) == 1 && Kind(HBSchema.K_FLOOR) == 4 && LastOf(HBSchema.K_FLOOR, HBSchema.FL_TYPE) == HBSchema.FLOOR_VOID);
        yield return Press("Move wall"); yield return Seconds(0.5f);
        Shot("stair", Plan(-1, -5, 3), Plan(4, 0, 1));
        Shot("stair-hole", Plan(1, -3, 6), Plan(4.3f, 1, 2));
        yield return Press("Undo mine"); yield return Seconds(0.3f);
        Check("undo takes the stair and its hole together", Kind(HBSchema.K_STAIR) == 0 && Kind(HBSchema.K_FLOOR) == 3);

        // the saved sample comes back
        yield return Press("Load 1"); yield return Seconds(1.5f);
        Check("a saved house loads again", Count == sample, Count + " of " + sample + " records");

        _input.SendDropEvent(true, _side); yield return Frames(3); _input.SendDropEvent(false, _side); yield return Frames(5);
        Check("the tool can be put down", !Var<bool>(_hand, "_held"));

        // speed: whole frame, sample house, flow running
        yield return Stand(new Vector3(0, 0.1f, -1.5f));
        float worst = 0, sum = 0; int frames = 0; float from = Time.realtimeSinceStartup, last = from;
        while (last - from < 3) { yield return null; float now = Time.realtimeSinceStartup; worst = Mathf.Max(worst, now - last); sum += now - last; last = now; frames++; }
        Debug.Log("[PlayTest] frame time in the editor: " + (sum / frames * 1000).ToString("F1") + " ms average, " + (worst * 1000).ToString("F1") + " ms worst (says little about a Quest)");
    }
}
