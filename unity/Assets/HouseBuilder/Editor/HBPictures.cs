using System;
using System.Collections.Generic;
using System.IO;
using HouseBuilder;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Pictures of every shape on a labelled plot, and of the example house, taken without playing.
/// In batch mode: -executeMethod HBPictures.Run -shots DIR   Needs the scene from step 2.
/// This runs the same HBView code as plain C#; the play test shows that Udon runs it too.
public static class HBPictures
{
    static string _dir;
    static HBView _view;
    static int[] _t;
    static int _id;

    [MenuItem("House Builder/4  Pictures of all shapes")]
    public static void Run()
    {
        string[] a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, "-shots");
        _dir = i >= 0 && i + 1 < a.Length ? a[i + 1] : "Temp/HouseBuilderPictures";
        Directory.CreateDirectory(_dir);
        EditorSceneManager.OpenScene("Assets/HouseBuilder/HouseBuilder.unity");
        _view = UnityEngine.Object.FindObjectOfType<HBView>();
        Plot();
        House();
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    // How long the drawing takes on the Udon machine, in ClientSim. -executeMethod HBPictures.Time
    public static void Time()
    {
        SessionState.SetBool("HBPictures.Time", true);
        EditorSceneManager.OpenScene("Assets/HouseBuilder/HouseBuilder.unity");
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Hook()
    {
        if (!SessionState.GetBool("HBPictures.Time", false)) return;
        double start = EditorApplication.timeSinceStartup;
        EditorApplication.update += () =>
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup < start + 25 || !SessionState.GetBool("HBPictures.Time", false)) return;
            if (_step == 0) try { Measure(); } catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); return; }
            if (Watch(_step++)) return;
            SessionState.SetBool("HBPictures.Time", false);
            EditorApplication.Exit(0);
        };
    }

    // Calls a method with parameters on the Udon machine: every parameter of that name is set, whichever method it is of.
    static void Call(VRC.Udon.UdonBehaviour b, string method, params (string name, object value)[] with)
    {
        var program = b.programSource.SerializedProgramAsset.RetrieveProgram();
        foreach (var p in with)
            foreach (string symbol in program.SymbolTable.GetSymbols())
                if (System.Text.RegularExpressions.Regex.IsMatch(symbol, "^__\\d+_" + p.name + "__param$")) b.SetProgramVariable(symbol, p.value);
        foreach (string entry in program.EntryPoints.GetExportedSymbols())
            if (entry == method || System.Text.RegularExpressions.Regex.IsMatch(entry, "^__\\d+_" + method + "$")) { b.SendCustomEvent(entry); return; }
        throw new Exception("no Udon entry point for " + method);
    }

    // Outlines, ghosts, hidden levels and the ramp on the stairs, all through Udon.
    static void Tools(VRC.Udon.UdonBehaviour view)
    {
        var proxy = UnityEngine.Object.FindObjectOfType<HBView>();
        int[] t = (int[])view.GetProgramVariable("_table");
        int bed = -1, wall = -1, stair = -1, low = HBGeom.LowestLevel(t);
        for (int i = 0; i < t[HBSchema.COUNT]; i++)
        {
            int o = HBStore.At(i), kind = t[o + HBSchema.KIND];
            if (kind == HBSchema.K_FURNITURE && t[o + HBSchema.U_TYPE] == HBSchema.FU_BED) bed = o; else if (kind == HBSchema.K_WALL) wall = o; else if (kind == HBSchema.K_STAIR) stair = o;
        }
        int Lit(Transform root) { int n = 0; foreach (Renderer r in root.GetComponentsInChildren<Renderer>()) if (r.enabled) n++; return n; }
        Call(view, "Mark", ("slot", 0), ("id", t[bed]), ("look", 1)); int one = Lit(proxy.markRoot);
        Call(view, "Ghost", ("n", 0), ("table", t), ("o", bed), ("look", 1)); int two = Lit(proxy.markRoot);
        Call(view, "Ghost", ("n", 2), ("table", t), ("o", wall), ("look", 3)); int three = Lit(proxy.markRoot);
        Call(view, "GhostEnd", ("n", 0)); Call(view, "Mark", ("slot", 0), ("id", 0), ("look", 0)); int none = Lit(proxy.markRoot);
        Debug.Log("[Pictures] Udon tools: objects shown after an outline, a bed ghost with arrow, a wall ghost, all off: " + one + ", " + two + ", " + three + ", " + none + " (want 1, 3, more, 0)");
        int all = Lit(proxy.propRoot);
        Call(view, "SetTop", ("level", low)); view.SendCustomEvent("DrawNow"); int ground = Lit(proxy.propRoot), colliders = proxy.propRoot.GetComponentsInChildren<BoxCollider>().Length;
        Call(view, "SetTop", ("level", 0)); view.SendCustomEvent("DrawNow");
        Debug.Log("[Pictures] Udon tools: pieces drawn " + all + ", with the top level hidden " + ground + " while " + colliders + " objects keep their colliders, shown again " + Lit(proxy.propRoot));
        if (stair < 0) return;
        // straight down along the middle of the stairs: a steady climb without steps
        Physics.SyncTransforms();
        double c = HBStore.Cos(t[stair + HBSchema.S_DIR]), s = HBStore.Sin(t[stair + HBSchema.S_DIR]); int run = t[stair + HBSchema.S_RUN];
        string heights = "";
        for (int k = 0; k <= 10; k++)
        {
            float x = (float)(t[stair + 3] + c * run * k / 10), y = (float)(t[stair + 4] + s * run * k / 10), rise = HBGeom.StairRise(t, stair);
            Vector3 from = proxy.transform.TransformPoint(new Vector3(x, rise + 500, y) * 0.001f);
            heights += Physics.Raycast(from, Vector3.down, out RaycastHit hit, 5) ? " " + Mathf.RoundToInt(proxy.transform.InverseTransformPoint(hit.point).y * 1000) : " none";
        }
        Debug.Log("[Pictures] stair, height underfoot from foot to head in mm:" + heights + " of " + HBGeom.StairRise(t, stair));
    }

    static int _step;
    static Camera _eye;
    static Unity.Profiling.ProfilerRecorder _calls, _passes, _tris;

    // Draw calls Unity counts for one eye at a few places, each watched for some frames. False when done.
    static bool Watch(int step)
    {
        const int FRAMES = 40;
        _view = UnityEngine.Object.FindObjectOfType<HBView>();
        (string name, Vector3 from, Vector3 at)[] places =
        {
            ("outside, whole house", new Vector3(-9, 3, -11), new Vector3(0, 2, 0)), ("living room", P(4000, 8500, 1600), P(500, 500, 900)), ("kitchen", P(7600, 8500, 1600), P(11500, 3500, 900)), ("upstairs", P(6000, 7500, 4300), P(10000, 2000, 3500)),
        };
        int i = step / FRAMES, k = step % FRAMES;
        if (_eye == null)
        {
            _eye = new GameObject("Eye").AddComponent<Camera>();
            _eye.fieldOfView = 90; _eye.nearClipPlane = 0.05f; _eye.farClipPlane = 300;
            _eye.targetTexture = new RenderTexture(1440, 1584, 24) { antiAliasing = 4 };
            foreach (Camera c in Camera.allCameras) if (c != _eye) c.enabled = false;
            _calls = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count");
            _passes = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "SetPass Calls Count"); _tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count");
        }
        if (i >= places.Length) return false;
        _eye.transform.position = places[i].from; _eye.transform.LookAt(places[i].at);
        _eye.Render();
        long c1 = _calls.CurrentValue, p1 = _passes.CurrentValue, t1 = _tris.CurrentValue; // of several pictures: divide by the triangles
        if (k < FRAMES - 1) return true;
        // what is in view gives the bounds: at best one call for each pair of mesh and material, at worst one for
        // each part of each object; Unity's counter says how much instancing really saved
        var planes = GeometryUtility.CalculateFrustumPlanes(_eye);
        var pairs = new HashSet<string>(); int parts = 0; long tris = 0;
        foreach (Renderer r in UnityEngine.Object.FindObjectsOfType<Renderer>())
        {
            var f = r.GetComponent<MeshFilter>();
            if (!r.enabled || f == null || f.sharedMesh == null || !GeometryUtility.TestPlanesAABB(planes, r.bounds)) continue;
            tris += f.sharedMesh.triangles.Length / 3;
            for (int m = 0; m < f.sharedMesh.subMeshCount && m < r.sharedMaterials.Length; m++) { parts++; pairs.Add(f.sharedMesh.GetInstanceID() + "/" + m + "/" + r.sharedMaterials[m].GetInstanceID()); }
        }
        Debug.Log("[Pictures] one eye, " + places[i].name + ": " + pairs.Count + " to " + parts + " draw calls, " + tris + " triangles in view; Unity counts " + c1 + " calls, " + p1 + " set pass, " + t1 + " triangles");
        return true;
    }

    static void Measure()
    {
        var view = UdonSharpEditor.UdonSharpEditorUtility.GetBackingUdonBehaviour(UnityEngine.Object.FindObjectOfType<HBView>());
        double Run(string what, int count)
        {
            var w = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < count; i++) { view.SetProgramVariable("_phase", 0); view.SendCustomEvent("_Again"); view.SendCustomEvent("DrawNow"); }
            Debug.Log("[Pictures] Udon: " + what + " " + (w.Elapsed.TotalMilliseconds / count).ToString("0.0") + " ms");
            return w.Elapsed.TotalMilliseconds / count;
        }
        Run("warming up", 2);
        int records = ((int[])view.GetProgramVariable("_table"))[HBSchema.COUNT], made = (int)view.GetProgramVariable("_meshCount");
        Run("house of " + records + " records drawn again, nothing changed", 5);
        view.SetProgramVariable("xray", true); Run("x-ray on, everything changes", 1);
        view.SetProgramVariable("xray", false); Run("x-ray off, everything changes", 1);
        view.SetProgramVariable("_keys", new long[300]); view.SetProgramVariable("_meshCount", 0);
        double all = Run("every shape of the house made from nothing", 1);
        Tools(view);
        Debug.Log("[Pictures] Udon: meshes ready at the start " + made + ", used by the house " + view.GetProgramVariable("_meshCount"));
    }

    static int Rec(int kind, int level, params int[] f)
    {
        var r = new int[HBSchema.STRIDE];
        r[HBSchema.ID] = ++_id; r[HBSchema.KIND] = kind; r[HBSchema.LEVEL] = level;
        Array.Copy(f, 0, r, HBSchema.F, f.Length);
        HBStore.Put(_t, r, 0);
        return _id;
    }

    static void Label(string s, float x, float y, float z)
    {
        var g = new GameObject("Label", typeof(TextMeshPro));
        g.transform.SetParent(_view.markRoot, false);
        g.transform.localPosition = new Vector3(x, z, y) * 0.001f;
        var t = g.GetComponent<TextMeshPro>();
        t.text = s; t.fontSize = 2.2f; t.alignment = TextAlignmentOptions.Center; t.color = new Color(0.1f, 0.12f, 0.15f);
        t.rectTransform.sizeDelta = new Vector2(3, 0.4f);
    }

    static string[] Words(int kind, int field) { return HBSchema.EnumNames(kind, field).Split(','); }

    static void Plot()
    {
        _t = HBStore.Create(1000, 0, 500); _id = 0;
        int lv = Rec(HBSchema.K_LEVEL, 0, 0, 2440, 300);
        Rec(HBSchema.K_LEVEL, 0, 2740, 2440, 300);
        string[] names = Words(HBSchema.K_FURNITURE, HBSchema.U_TYPE);
        int sizes = 2000 + (names.Length + 4) / 5 * 5500; // the row of other sizes, after the last of the types
        Rec(HBSchema.K_FLOOR, lv, -1000, -1000, 21000, 33000, 0, 0, 0);
        Rec(HBSchema.K_FLOOR, lv, -1000, 33000, 21000, sizes + 3500, 0, 0, 0);
        int first = _id + 1;
        // rows of five, fronts to the camera (towards -y); a desk is seen from the chair
        for (int i = 0; i < names.Length; i++)
        {
            int x = 1600 + i % 5 * 2700, y = 1500 + i / 5 * 5500, d = HBSchema.FurnitureSize(i, 1);
            Rec(HBSchema.K_FURNITURE, lv, x, y, i == HBSchema.FU_DESK ? 90 : 270, i, HBSchema.FurnitureSize(i, 0), d, HBSchema.FurnitureSize(i, 2));
            Label(names[i], x, y - d / 2 - 550, 170);
        }
        (int type, int w, int d)[] more = { (HBSchema.FU_CABINET, 400, 610), (HBSchema.FU_CABINET, 2700, 610), (HBSchema.FU_SINK, 600, 480), (HBSchema.FU_TABLE, 2400, 1000), (HBSchema.FU_BED, 1000, 2050) };
        int at = 700;
        foreach (var m in more)
        {
            at += m.w / 2;
            Rec(HBSchema.K_FURNITURE, lv, at, sizes, 270, m.type, m.w, m.d, HBSchema.FurnitureSize(m.type, 2));
            Label(names[m.type] + " " + m.w, at, sizes - m.d / 2 - 550, 170);
            at += m.w / 2 + 900;
        }
        // a wall with one opening of each type, a wall with the devices, a stair
        int wall = Rec(HBSchema.K_WALL, lv, 14500, 3000, 20900, 3000, 2440, 170, HBSchema.ROLE_EXTERIOR);
        string[] ops = Words(HBSchema.K_OPENING, HBSchema.O_TYPE);
        int off = 200;
        for (int i = 0; i < ops.Length; i++)
        {
            int w = i == HBSchema.OP_PASSAGE ? 1200 : HBTools.OpeningSize(i, 0);
            Rec(HBSchema.K_OPENING, lv, wall, off, w, HBTools.OpeningSize(i, 1), HBTools.OpeningSize(i, 2), i, i == 1 ? 3 : 2);
            Label(ops[i], 14500 + off + w / 2, 2850, 2600);
            off += w + 270;
        }
        Rec(HBSchema.K_WALL, lv, 14500, 8000, 20900, 8000, 2440, 115, HBSchema.ROLE_INTERIOR);
        string[] el = Words(HBSchema.K_ELECTRICAL, HBSchema.R_TYPE);
        for (int i = 1; i < el.Length; i++)
        {
            int x = 14500 + i * 1000, z = i == HBSchema.EL_LIGHT ? 2410 : i == HBSchema.EL_PANEL ? 1400 : 1200, y = i == HBSchema.EL_LIGHT ? 7300 : 7940;
            Rec(HBSchema.K_ELECTRICAL, lv, x, y, z, x, y, z, i, 1);
            Label(el[i], x, 7900, 1950);
        }
        Rec(HBSchema.K_STAIR, lv, 16000, 11500, 0, 1000, 3640, 15);
        Label("stair", 17500, 10800, 170);

        _view.Show(_t); _view.DrawNow();
        Report("plot");
        for (int row = 0; row * 5 < names.Length; row++)
            for (int half = 0; half < 2; half++)
                Shot("plot-row" + (row + 1) + (half == 0 ? "a" : "b"), P(half == 0 ? 2950 : 9700, 1500 + row * 5500 - 4300, 1600), P(half == 0 ? 2950 : 9700, 1500 + row * 5500, 700), 55);
        Shot("plot-sizes", P(5500, sizes - 5200, 1700), P(5500, sizes, 500), 65);
        Shot("plot-openings", P(17600, -2300, 1600), P(17600, 3000, 1300), 60);
        Shot("plot-openings-behind", P(17600, 7300, 1600), P(17600, 3000, 1300), 65);
        Shot("plot-devices", P(17000, 5000, 1600), P(17000, 8000, 1500), 60);
        Shot("plot-stair", P(13500, 8600, 1700), P(17500, 11500, 1500), 60);

        // looks: outlines, then ghosts and grips over the second row
        for (int i = 0; i < 4; i++) _view.Mark(i, first + i, i + 1);
        Shot("looks-marks", P(5650, -3800, 1700), P(5650, 1500, 500), 65);
        for (int i = 0; i < 4; i++) _view.Mark(i, 0, 0);
        int[] all = _t;
        _t = HBStore.Create(20, 0, 500);
        for (int i = 0; i < 4; i++) HBStore.Put(_t, all, HBStore.Find(all, i == 0 ? 1 : i == 1 ? 2 : i == 2 ? 3 : first));
        _view.Show(_t); _view.DrawNow();
        int g = 0;
        for (int i = 0; i < 4; i++) g = _view.Ghost(g, all, HBStore.Find(all, first + 5 + i), i + 1);
        _view.GhostEnd(g);
        for (int i = 1; i <= 4; i++) _view.Grip(i, i, 1600 + i * 1500, 4600, i == 3 ? 500 : 0, 1, 0, HBView.GOOD);
        Shot("looks-ghosts", P(5650, 2400, 1700), P(5650, 7000, 600), 65);
        _view.GhostEnd(0);
        for (int i = 1; i <= 4; i++) _view.Grip(i, 0, 0, 0, 0, 0, 0, 0);
        foreach (var l in _view.markRoot.GetComponentsInChildren<TextMeshPro>()) UnityEngine.Object.DestroyImmediate(l.gameObject);
    }

    static void House()
    {
        _t = HBStore.Create(1000, 0, 500);
        HBPack.Unpack(HBPack.FromText(File.ReadAllText("Assets/HouseBuilder/Data/two-storey.txt").Trim()), _t);
        _view.Show(_t); _view.DrawNow();
        Report("house");
        int low = HBGeom.LowestLevel(_t), end = HBStore.At(_t[HBSchema.COUNT]);
        int x0 = int.MaxValue, y0 = int.MaxValue, x1 = int.MinValue, y1 = int.MinValue;
        for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
            if (_t[o + HBSchema.KIND] == HBSchema.K_FLOOR && _t[o + HBSchema.FL_TYPE] == HBSchema.FLOOR_SOLID) { x0 = Math.Min(x0, _t[o + 3]); y0 = Math.Min(y0, _t[o + 4]); x1 = Math.Max(x1, _t[o + 5]); y1 = Math.Max(y1, _t[o + 6]); }
        float mx = (x0 + x1) / 2f, my = (y0 + y1) / 2f;
        Shot("house-front", P(x0 - 5000, y0 - 9000, 2600), P(mx, my, 2200), 60);
        Shot("house-back", P(x1 + 6000, y1 + 8000, 2600), P(mx, my, 2200), 60);
        // inside: stand in front of the first two pieces of each main type
        var seen = new Dictionary<int, int>();
        int[] main = { HBSchema.FU_BED, HBSchema.FU_DESK, HBSchema.FU_STOVE, HBSchema.FU_SOFA, HBSchema.FU_TOILET, HBSchema.FU_TABLE, HBSchema.FU_WASHER };
        for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
        {
            int type = _t[o + HBSchema.U_TYPE];
            if (_t[o + HBSchema.KIND] != HBSchema.K_FURNITURE || Array.IndexOf(main, type) < 0) continue;
            seen.TryGetValue(type, out int n); seen[type] = n + 1;
            if (n > 1) continue;
            float c = (float)HBStore.Cos(_t[o + HBSchema.U_ROT]), s = (float)HBStore.Sin(_t[o + HBSchema.U_ROT]), z = HBGeom.Elevation(_t, _t[o + HBSchema.LEVEL]);
            float back = _t[o + HBSchema.U_D] / 2f + (type == HBSchema.FU_TOILET || type == HBSchema.FU_WASHER ? 1300 : 2300);
            Shot("house-" + Words(HBSchema.K_FURNITURE, HBSchema.U_TYPE)[type] + (n + 1), P(_t[o + 3] + c * back - s * 500, _t[o + 4] + s * back + c * 500, z + 1600), P(_t[o + 3], _t[o + 4], z + 700), 80);
        }
        _view.SetTop(low); _view.DrawNow();
        Report("house, ground floor only");
        Shot("house-ground-from-above", P(mx, y0 - 4500, 10500), P(mx, my, 0), 60);
        _view.SetTop(0); _view.DrawNow();
        Shot("house-upper-from-above", P(mx, y0 - 4500, 12500), P(mx, my, 2700), 60);
        _view.SetXray(true); _view.DrawNow();
        Report("house, x-ray");
        Shot("xray-front", P(x0 - 4000, y0 - 7000, 4500), P(mx, my, 2200), 60);
        // from the middle of the house towards the middle of the pipes
        double px = 0, py = 0; int pipes = 0;
        for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
            if (_t[o + HBSchema.KIND] == HBSchema.K_PLUMBING && _t[o + HBSchema.LEVEL] == low) { px += _t[o + 3]; py += _t[o + 4]; pipes++; }
        if (pipes > 0) Shot("xray-inside", P(mx - 500, my + 1500, 1600), P((float)(px / pipes), (float)(py / pipes), 1200), 75);
        _view.SetXray(false); _view.DrawNow();
    }

    static Vector3 P(float x, float y, float z) { return _view.transform.TransformPoint(new Vector3(x, z, y) * 0.001f); }

    // What there is to draw: objects, triangles, and pairs of equal mesh and material, which is what instancing
    // can bring the draw calls down to.
    static void Report(string what)
    {
        long tris = 0; int objects = 0, boxes = 0; var groups = new HashSet<string>();
        foreach (Renderer r in _view.GetComponentsInChildren<Renderer>())
        {
            var f = r.GetComponent<MeshFilter>();
            if (!r.enabled || r.GetComponent<TextMeshPro>() != null || f == null || f.sharedMesh == null) continue;
            objects++;
            if (r.transform.parent == _view.boxRoot) boxes++;
            tris += f.sharedMesh.triangles.Length / 3;
            for (int i = 0; i < f.sharedMesh.subMeshCount; i++) groups.Add(f.sharedMesh.GetInstanceID() + "/" + i + "/" + r.sharedMaterials[i].name);
        }
        Debug.Log("[Pictures] " + what + ": " + _t[HBSchema.COUNT] + " records, " + objects + " objects (" + boxes + " boxes), " + tris + " triangles, " + groups.Count + " mesh and material pairs, " + _view.missing + " left out");
    }

    static void Shot(string name, Vector3 from, Vector3 at, float fov)
    {
        var cam = new GameObject("Shot").AddComponent<Camera>();
        cam.transform.position = from; cam.transform.LookAt(at);
        cam.fieldOfView = fov; cam.nearClipPlane = 0.05f; cam.farClipPlane = 300; cam.clearFlags = CameraClearFlags.Skybox;
        var rt = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        RenderTexture.active = null; cam.targetTexture = null;
        File.WriteAllBytes(Path.Combine(_dir, name + ".png"), tex.EncodeToPNG());
        RenderTexture.ReleaseTemporary(rt);
        UnityEngine.Object.DestroyImmediate(tex); UnityEngine.Object.DestroyImmediate(cam.gameObject);
    }
}
