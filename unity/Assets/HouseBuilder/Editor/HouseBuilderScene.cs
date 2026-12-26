using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using HouseBuilder;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using VRC.SDK3.Components;
using VRC.SDKBase;
using VRC.Udon;

/// Menu "House Builder": makes the UdonSharp program assets, then the whole scene from nothing.
/// Safe to run again: it overwrites its own scene and generated assets and nothing else.
public static class HouseBuilderScene
{
    const string Root = "Assets/HouseBuilder", Made = Root + "/Generated", ScenePath = Root + "/HouseBuilder.unity";
    const string WorldPrefab = "Packages/com.vrchat.worlds/Samples/UdonExampleScene/Prefabs/VRCWorld.prefab";

    [MenuItem("House Builder/1  Make UdonSharp program assets")]
    public static void MakePrograms()
    {
        Directory.CreateDirectory(Made);
        if (Resources.Load("TMP Settings") == null) // the menu text needs these; Unity would otherwise ask in a window
            AssetDatabase.ImportPackage("Packages/com.unity.textmeshpro/Package Resources/TMP Essential Resources.unitypackage", false);
        AssetDatabase.Refresh();
        var known = new HashSet<string>(UdonSharpProgramAsset.GetAllUdonSharpPrograms().Where(p => p != null && p.sourceCsScript != null).Select(p => AssetDatabase.GetAssetPath(p.sourceCsScript)));
        foreach (string path in Directory.GetFiles(Root + "/Scripts", "*.cs").Select(p => p.Replace('\\', '/')))
        {
            if (known.Contains(path)) continue;
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
            var program = ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
            program.sourceCsScript = script;
            AssetDatabase.CreateAsset(program, Root + "/Scripts/" + Path.GetFileNameWithoutExtension(path) + ".asset");
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        UdonSharpProgramAsset.CompileAllCsPrograms(true);
        Debug.Log("House Builder: program assets are in " + Root + "/Scripts. When UdonSharp has finished compiling, run step 2.");
    }

    [MenuItem("House Builder/2  Build the scene")]
    public static void BuildScene()
    {
        if (UdonSharpEditorUtility.GetUdonSharpProgramAsset(typeof(HBHouse)) == null) { EditorUtility.DisplayDialog("House Builder", "Run step 1 first.", "OK"); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!UpdateLayers.AreLayersSetup()) UpdateLayers.SetupEditorLayers();
        if (!UpdateLayers.IsCollisionLayerMatrixSetup()) UpdateLayers.SetupCollisionLayerMatrix();
        Directory.CreateDirectory(Made);
        AssetDatabase.Refresh();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.75f, 0.78f, 0.8f);
        RenderSettings.skybox = Save(new Material(Need("House Builder/Sky")), Made + "/Sky.mat");

        // ---- world, spawn, ground ----
        World();
        Material ground = Solid("Ground", new Color(0.50f, 0.64f, 0.40f), 0f);
        GameObject plot = Primitive(PrimitiveType.Cube, "Ground", null, ground);
        plot.transform.position = new Vector3(0, -0.7f, 0);
        plot.transform.localScale = new Vector3(120, 1, 120); // top at -0.2: one easy step up onto the slab

        // The plan's origin. Plan x is Unity x, plan y is Unity z.
        Transform house = Empty("House", null);
        house.position = new Vector3(-6, 0, -4);

        // ---- drawing ----
        var view = house.gameObject.AddUdonSharpComponent<HBView>();
        Drawing(view, house);

        // ---- flow ----
        Transform flowRoot = Empty("Flow", house);
        var flow = flowRoot.gameObject.AddUdonSharpComponent<HBFlowView>();
        var picture = new Texture2D(64, 64, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "FlowPicture" };
        picture.SetPixels32(new Color32[64 * 64]); picture.Apply(false, false);
        Save(picture, Made + "/FlowPicture.asset");
        GameObject sheet = Primitive(PrimitiveType.Quad, "Sheet", flowRoot, Overlay("FlowSheet", Color.white, 0, -1, picture));
        UnityEngine.Object.DestroyImmediate(sheet.GetComponent<Collider>());
        sheet.transform.localRotation = Quaternion.Euler(90, 0, 0);
        flow.sheet = sheet.GetComponent<Renderer>(); flow.picture = picture;
        Material white = Solid("Dot", Color.white, 1f), red = Solid("RushLine", new Color(0.83f, 0.15f, 0.12f), 1f);
        flow.dots = Enumerable.Range(0, 40).Select(i => { var d = Primitive(PrimitiveType.Cube, "Dot", flowRoot, white); UnityEngine.Object.DestroyImmediate(d.GetComponent<Collider>()); d.transform.localScale = Vector3.one * 0.06f; d.SetActive(false); return d.transform; }).ToArray();
        flow.rushLines = Enumerable.Range(0, 6).Select(i => Line("Rush line", flowRoot, red, 0.05f, false)).ToArray();
        flow.arrows = Enumerable.Range(0, 24).Select(i => Line("Qi arrow", flowRoot, white, 0.1f, false)).ToArray();
        // marks over what a rule minds, and the sign that explains the one looked at
        flow.markColours = new[] { Solid("MarkMinor", new Color(0.95f, 0.8f, 0.15f), 0.8f), Solid("MarkFix", new Color(0.95f, 0.45f, 0.05f), 0.9f), Solid("MarkSerious", new Color(1f, 0.08f, 0.35f), 1f) };
        flow.marks = Enumerable.Range(0, 16).Select(i => { var g = Primitive(PrimitiveType.Cube, "Mark", flowRoot, flow.markColours[0]); UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.localScale = Vector3.one * 0.13f; g.transform.localRotation = Quaternion.Euler(45, 0, 35.3f); g.SetActive(false); return g.transform; }).ToArray();
        flow.markFaces = flow.marks.Select(g => g.GetComponent<Renderer>()).ToArray();
        var sign = new GameObject("Feng shui sign", typeof(RectTransform), typeof(Canvas));
        sign.transform.SetParent(flowRoot, false); sign.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace; ((RectTransform)sign.transform).sizeDelta = new Vector2(520, 180);
        var signBack = sign.AddComponent<Image>(); signBack.color = new Color(0.96f, 0.97f, 0.98f, 0.95f); signBack.raycastTarget = false;
        flow.tip = sign.transform; flow.tipText = Text(sign.transform, "", 14, 8, 492, 164, 24, TextAlignmentOptions.TopLeft); sign.SetActive(false);

        // ---- the builder: local to each player, nothing to hold, so no object sync on it ----
        Transform tool = Empty("Builder", null);
        var hand = tool.gameObject.AddUdonSharpComponent<HBHand>();
        var pointer = Empty("Pointer", tool).gameObject.AddUdonSharpComponent<HBPointer>();
        hand.pointer = pointer; pointer.hand = hand;
        hand.view = view; hand.flow = flow; hand.headFollower = view.head;
        hand.houseLayers = 1; // Default only
        Material teal = Solid("Beam", new Color(0.2f, 0.85f, 0.85f), 1f), yellow = Solid("Snap", new Color(1f, 0.85f, 0.2f), 1f), white2 = Save(new Material(Need("House Builder/Tag")) { color = Color.white, renderQueue = 3950 }, Made + "/Arrow.mat"); // in front of the wall it is about
        hand.beam = Line("Beam", tool, teal, 0.006f, true);
        Transform signs = Empty("Signs", house); // in the plan's own space
        hand.snapLine = Line("Snap line", signs, yellow, 0.03f, false);
        hand.rim = Line("Rim", signs, yellow, 0.03f, false); hand.rim.positionCount = 4; hand.rim.loop = true;
        hand.arrow = Line("Arrow", signs, white2, 0.03f, false); hand.arrow.positionCount = 8;
        hand.marker = Primitive(PrimitiveType.Sphere, "Marker", signs, yellow); UnityEngine.Object.DestroyImmediate(hand.marker.GetComponent<Collider>()); hand.marker.transform.localScale = Vector3.one * 0.12f; hand.marker.SetActive(false);
        hand.platform = Empty("Platform from above", house).gameObject; hand.platform.layer = LayerMask.NameToLayer("Environment"); // carries people, not the beam
        hand.platform.AddComponent<BoxCollider>().size = new Vector3(80, 0.1f, 80); hand.platform.SetActive(false);
        Tag(hand, tool);

        // ---- the shared house ----
        Transform shared = Empty("Shared house", null);
        var core = shared.gameObject.AddUdonSharpComponent<HBHouse>();
        core.view = view; core.flow = flow; core.hand = hand; hand.house = core;
        core.sampleCode = File.ReadAllText(Root + "/Data/two-storey.txt").Trim();

        // ---- what the others are drawing, faint, with their names ----
        Transform drawn = Empty("Strokes of others", house);
        var others = drawn.gameObject.AddUdonSharpComponent<HBOthers>();
        others.house = core; hand.others = others;
        Material faint = Solid("Stroke of another", new Color(0.55f, 0.75f, 1f), 0.5f);
        others.lines = Enumerable.Range(0, 8).Select(i => Line("Stroke " + i, drawn, faint, 0.05f, false)).ToArray();
        others.names = Enumerable.Range(0, 8).Select(i =>
        {
            var n = Empty("Name " + i, drawn).gameObject.AddComponent<TextMeshPro>();
            n.rectTransform.sizeDelta = new Vector2(4, 0.4f); n.fontSize = 1.6f; n.alignment = TextAlignmentOptions.Center; n.enableWordWrapping = false; n.color = new Color(0.8f, 0.9f, 1f, 0.8f); n.text = "";
            n.gameObject.SetActive(false);
            return n;
        }).ToArray();

        Board(core, hand, flow);
        HBBar bar = HouseBuilderBar.Make(hand, flow);
        hand.bar = bar; flow.bar = bar;
        HBTapMenu tap = HouseBuilderBar.MakeTapMenu();
        hand.tap = tap;
        foreach (UdonSharpBehaviour b in new UdonSharpBehaviour[] { view, flow, hand, pointer, core, others, bar, tap }) { UdonSharpEditorUtility.CopyProxyToUdon(b); EditorUtility.SetDirty(b); }

        if (!EditorSceneManager.SaveScene(scene, ScenePath)) { Debug.LogError("House Builder: could not save " + ScenePath); return; }
        if (!EditorBuildSettings.scenes.Any(s => s.path == ScenePath)) EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("House Builder: scene saved to " + ScenePath + ". Press Play to try it in ClientSim.");
    }

    /// The words at the crosshair or the beam's end: dark plate, white letters, in front of everything.
    static void Tag(HBHand hand, Transform parent)
    {
        hand.tag = Empty("Tag", parent);
        GameObject plate = Primitive(PrimitiveType.Quad, "Plate", hand.tag, Save(new Material(Need("House Builder/Tag")) { color = new Color(0.03f, 0.05f, 0.07f, 0.9f), renderQueue = 4000 }, Made + "/TagPlate.mat"));
        UnityEngine.Object.DestroyImmediate(plate.GetComponent<Collider>());
        hand.tagPlate = plate.transform;
        GameObject edge = Primitive(PrimitiveType.Quad, "Edge", hand.tag, Save(new Material(Need("House Builder/Tag")) { color = new Color(1f, 0.45f, 0.1f, 1f), renderQueue = 3990 }, Made + "/TagEdge.mat"));
        UnityEngine.Object.DestroyImmediate(edge.GetComponent<Collider>());
        edge.SetActive(false);
        hand.tagEdge = edge.transform;
        var letters = Empty("Letters", hand.tag).gameObject.AddComponent<TextMeshPro>();
        letters.rectTransform.sizeDelta = new Vector2(4, 0.4f); letters.fontSize = 1; letters.alignment = TextAlignmentOptions.Center; letters.enableWordWrapping = false; letters.color = Color.white; letters.text = "";
        letters.fontSharedMaterial = Save(new Material(letters.font.material) { shader = Need("TextMeshPro/Distance Field Overlay"), renderQueue = 4010 }, Made + "/TagLetters.mat");
        hand.tagLetters = letters;
        GameObject cross = Primitive(PrimitiveType.Quad, "Crosshair", parent, Save(new Material(Need("House Builder/Tag")) { color = new Color(1f, 1f, 1f, 0.9f), renderQueue = 4005 }, Made + "/Cross.mat"));
        UnityEngine.Object.DestroyImmediate(cross.GetComponent<Collider>());
        cross.transform.localScale = Vector3.one * 0.003f;
        hand.cross = cross.transform;
    }

    // ---------------------------------------------------------------- the board: text in and out, nothing that builds

    static void Board(HBHouse house, HBHand hand, HBFlowView flow)
    {
        var board = new GameObject("Board", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var rect = (RectTransform)board.transform;
        board.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        rect.sizeDelta = new Vector2(900, 640); rect.localScale = Vector3.one * 0.0014f;
        rect.position = new Vector3(3.6f, 1.25f, -6.2f); rect.rotation = Quaternion.LookRotation(new Vector3(0.75f, 0, 1)); // beside the way in, not in it
        board.AddComponent<BoxCollider>().size = new Vector3(900, 640, 1);
        board.GetComponent<BoxCollider>().isTrigger = true;
        board.AddComponent<VRCUiShape>();
        board.AddComponent<Image>().color = new Color(0.96f, 0.97f, 0.98f, 1);
        hand.menu = board.transform; // a press on it never builds

        flow.readout = Text(board.transform, "", 24, 20, 852, 430, 21, TextAlignmentOptions.TopLeft);
        RectTransform line = Place(board.transform, "Line", 24, 462, 852, 2, typeof(Image)); line.GetComponent<Image>().color = new Color(0.8f, 0.84f, 0.86f);
        Text(board.transform, "<b>Take the house out, or bring one in</b>  (needs a keyboard; the floor plan page makes these codes)", 24, 474, 852, 28, 19, TextAlignmentOptions.Left);
        house.codeField = (TMP_InputField)Field(board.transform, "House code", 24, 512, 430, 46, false);
        Button(board.transform, "Show code", 464, 512, 125, 46, house, "_ShowCode");
        Button(board.transform, "Load code", 597, 512, 125, 46, house, "_LoadCode");
        Button(board.transform, "Write to log", 730, 512, 146, 46, house, "_WriteLog");
        house.urlField = (VRCUrlInputField)Field(board.transform, "Web address of a house code", 24, 570, 565, 46, true);
        Button(board.transform, "Load address", 597, 570, 160, 46, house, "_LoadUrl");
        foreach (var t in board.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 0;
    }

    static RectTransform Place(Transform parent, string name, float x, float y, float w, float h, params Type[] parts)
    {
        var g = new GameObject(name, new[] { typeof(RectTransform) }.Concat(parts).ToArray());
        var r = (RectTransform)g.transform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
        r.anchoredPosition = new Vector2(x, -y); r.sizeDelta = new Vector2(w, h);
        return r;
    }

    static TextMeshProUGUI Text(Transform parent, string s, float x, float y, float w, float h, float size, TextAlignmentOptions align)
    {
        var t = Place(parent, "Text", x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        t.text = s; t.fontSize = size; t.alignment = align; t.color = new Color(0.12f, 0.16f, 0.2f); t.raycastTarget = false;
        return t;
    }

    static void Button(Transform parent, string label, float x, float y, float w, float h, UdonSharpBehaviour target, string method)
    {
        if (target.GetType().GetMethod(method) == null) throw new Exception("No method " + method + " on " + target.GetType().Name);
        var r = Place(parent, label, x, y, w, h, typeof(Image), typeof(Button));
        r.GetComponent<Image>().color = Color.white;
        var b = r.GetComponent<Button>();
        b.navigation = new Navigation { mode = Navigation.Mode.None };
        b.colors = new ColorBlock { normalColor = new Color(0.86f, 0.91f, 0.92f), highlightedColor = new Color(0.62f, 0.86f, 0.87f), pressedColor = new Color(0.05f, 0.43f, 0.46f), selectedColor = new Color(0.86f, 0.91f, 0.92f), disabledColor = Color.grey, colorMultiplier = 1, fadeDuration = 0.05f };
        UnityEditor.Events.UnityEventTools.AddStringPersistentListener(b.onClick, new UnityAction<string>(UdonSharpEditorUtility.GetBackingUdonBehaviour(target).SendCustomEvent), method);
        Text(r, label, 6, 0, w - 12, h, Mathf.Min(19, h * 0.42f), TextAlignmentOptions.Center);
    }

    static Component Field(Transform parent, string hint, float x, float y, float w, float h, bool url)
    {
        var r = Place(parent, hint, x, y, w, h, typeof(Image));
        r.GetComponent<Image>().color = Color.white;
        RectTransform area = Place(r, "Area", 8, 4, w - 16, h - 8, typeof(RectMask2D));
        if (url)
        {
            // VRCUrlInputField builds on the old Unity text field
            var f = r.gameObject.AddComponent<VRCUrlInputField>();
            Text Old(string s, float grey) { var t = Place(area, "Text", 0, 0, w - 16, h - 8).gameObject.AddComponent<Text>(); t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); t.fontSize = 18; t.text = s; t.color = new Color(grey, grey, grey); t.alignment = TextAnchor.MiddleLeft; t.supportRichText = false; return t; }
            f.placeholder = Old(hint, 0.5f); f.textComponent = Old("", 0.1f); f.navigation = new Navigation { mode = Navigation.Mode.None };
            return f;
        }
        var n = r.gameObject.AddComponent<TMP_InputField>();
        n.textViewport = area; n.placeholder = Text(area, hint, 0, 0, w - 16, h - 8, 18, TextAlignmentOptions.Left); n.placeholder.color = Color.grey;
        n.textComponent = Text(area, "", 0, 0, w - 16, h - 8, 18, TextAlignmentOptions.Left);
        n.navigation = new Navigation { mode = Navigation.Mode.None }; n.lineType = TMP_InputField.LineType.SingleLine; n.characterLimit = 24000;
        return n;
    }

    // ---------------------------------------------------------------- pieces

    static void World()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(WorldPrefab);
        GameObject world = prefab != null ? (GameObject)PrefabUtility.InstantiatePrefab(prefab) : new GameObject("VRCWorld");
        var d = world.GetComponent<VRCSceneDescriptor>();
        if (d == null) d = world.AddComponent<VRCSceneDescriptor>();
        Transform spawn = Empty("Spawn", null);
        spawn.position = new Vector3(0, -0.15f, -8);
        d.spawns = new[] { spawn };
        d.RespawnHeightY = -20;
        var light = new GameObject("Sun", typeof(Light)).GetComponent<Light>(); // avatars need one; the house does not
        light.type = LightType.Directional; light.intensity = 0.8f; light.shadows = LightShadows.None; light.transform.rotation = Quaternion.Euler(50, -30, 0);
        var cam = new GameObject("Reference camera", typeof(Camera)).GetComponent<Camera>();
        cam.nearClipPlane = 0.02f; cam.farClipPlane = 300; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.8f, 0.87f, 0.92f); cam.gameObject.SetActive(false);
        d.ReferenceCamera = cam.gameObject;
        var events = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));
    }

    // Everything HBView needs: pools, templates, materials, and the meshes that can be made ahead.
    static void Drawing(HBView view, Transform house)
    {
        view.boxRoot = Empty("Boxes", house); view.rodRoot = Empty("Rods", house); view.studRoot = Empty("Studs", house); view.propRoot = Empty("Pieces", house); view.markRoot = Empty("Marks", house);
        view.head = Empty("Head", null);
        view.materials = Materials();
        view.glassyShell = Outline("Shell", new Color(0.93f, 0.98f, 1f, 0.3f), 0.06f, 0, 0.01f);

        // one small palette for everything with a shape: a column a colour, alpha is glow
        var palette = new Texture2D(64, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Palette" };
        for (int i = 0; i < 64; i++) { Color c = Rgb(i); c.a = HBProps.Glows(i) ? 1 : 0; palette.SetPixel(i, 0, c); }
        palette.Apply(false, false);
        Save(palette, Made + "/Palette.asset");
        view.propMaterial = Prop("Pieces", palette, Color.clear, 1, 0, 0);
        view.propGlass = Overlay("Pane", new Color(0.62f, 0.85f, 0.95f, 0.28f), 2, 0, null);
        view.propShell = Prop("PiecesShell", palette, new Color(0.8f, 0.88f, 0.95f, 0.5f), 0.18f, 0, 0);
        Color teal = new Color(0.02f, 0.72f, 0.70f), red = new Color(0.95f, 0.16f, 0.10f), green = new Color(0.25f, 0.80f, 0.25f), amber = new Color(1f, 0.72f, 0.1f);
        view.ghostMaterials = new[] { null, Prop("GhostHover", palette, Tint(teal, 0.55f), 0.72f, 0, 0), Prop("GhostFaint", palette, Tint(teal, 0.6f), 0.35f, 0, 0), Prop("GhostStriped", palette, Tint(red, 0.8f), 0.7f, 0.55f, 0), Prop("GhostGreen", palette, Tint(green, 0.55f), 0.72f, 0, 0) };
        view.markMaterials = new[] { null, Outline("MarkHover", new Color(0.3f, 1f, 1f), 0.10f, 0), Outline("MarkSelected", amber, 0.16f, 0), Outline("MarkBad", red, 0.14f, 1), Outline("MarkGood", green, 0.12f, 0), Outline("MarkThin", new Color(0.3f, 1f, 1f, 0.8f), 0f, 0, 0.008f) };

        view.frameMaterials = new[] { null, Outline("FrameHover", teal, 0.22f, 0), Outline("FrameFaint", teal, 0.10f, 0), Outline("FrameBad", red, 0.22f, 1), Outline("FrameGood", green, 0.22f, 0) };
        view.gripMaterials = new[] { null, Solid("GripHover", new Color(0.3f, 0.95f, 0.95f), 0.5f), Solid("GripSelected", amber, 0.5f), Solid("GripBad", red, 0.5f), Solid("GripGood", green, 0.5f) };
        view.arrowMaterial = Solid("FrontArrow", new Color(1f, 0.85f, 0.1f), 0.8f);
        view.areaMaterial = Outline("Area", new Color(1f, 0.85f, 0.1f), 0, 0);

        Transform store = Empty("Templates", null);
        GameObject cube = Primitive(PrimitiveType.Cube, "Cube", store, view.materials[0]);
        GameObject rod = Primitive(PrimitiveType.Cylinder, "Rod", store, view.materials[0]); UnityEngine.Object.DestroyImmediate(rod.GetComponent<Collider>());
        GameObject piece = Primitive(PrimitiveType.Cube, "Piece", store, view.propMaterial);
        GameObject ghost = Primitive(PrimitiveType.Cube, "Ghost", store, view.propMaterial); UnityEngine.Object.DestroyImmediate(ghost.GetComponent<Collider>());
        foreach (GameObject g in new[] { cube, rod, piece, ghost }) g.SetActive(false);
        view.cubePrefab = cube; view.rodPrefab = rod; view.propPrefab = piece; view.ghostPrefab = ghost;

        HBMeshes.Fill(view, Made + "/Shapes.asset", File.ReadAllText(Root + "/Data/two-storey.txt").Trim());
    }

    static Color Rgb(int mat) { int c = HBProps.Colour(mat); return new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255); }
    static Color Tint(Color c, float much) { c.a = much; return c; }

    static Material[] Materials()
    {
        // by HBGeom.M_*, colours from the kernel
        string[] names = { "Interior", "Exterior", "Floor", "Stair", "Glass", "Door", "Entry", "Furniture", "Cable", "Device", "Light", "Panel", "Cold", "Hot", "Drain", "Vent", "Stud", "Header", "Plate" };
        if (names.Length != HBGeom.MATERIALS) throw new Exception("Materials() and HBGeom.M_* have drifted apart");
        return names.Select((name, i) =>
        {
            if (i == HBGeom.M_GLASS) return Overlay(name, new Color(0.62f, 0.85f, 0.95f, 0.28f), 0, 0, null);
            if (i != HBGeom.M_EXTERIOR && i != HBGeom.M_FLOOR) return Solid(name, Rgb(i), HBProps.Glows(i) ? 0.9f : 0f);
            var m = new Material(Need("House Builder/Surface")) { color = Rgb(i), enableInstancing = true };
            m.SetColor("_Inside", i == HBGeom.M_FLOOR ? new Color(0.98f, 0.97f, 0.94f) : Rgb(HBGeom.M_INTERIOR));
            if (i == HBGeom.M_FLOOR) { m.SetFloat("_Floor", 1); m.EnableKeyword("_FLOOR_ON"); }
            return Save(m, Made + "/" + name + ".mat");
        }).ToArray();
    }

    static Material Prop(string name, Texture palette, Color tint, float alpha, float stripes, float offset)
    {
        var m = new Material(Need("House Builder/Prop")) { enableInstancing = true };
        m.SetTexture("_Palette", palette); m.SetColor("_Tint", tint); m.SetFloat("_Alpha", alpha); m.SetFloat("_Stripes", stripes); m.SetFloat("_Offset", offset);
        if (alpha < 1)
        {
            // see-through, but only the nearest surface of each piece: it writes depth
            m.SetFloat("_Src", (float)UnityEngine.Rendering.BlendMode.SrcAlpha); m.SetFloat("_Dst", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.renderQueue = 3000;
        }
        return Save(m, Made + "/" + name + ".mat");
    }

    static Material Outline(string name, Color c, float fill, float stripes, float edge = 0.02f)
    {
        var m = new Material(Need("House Builder/Mark")) { color = c, enableInstancing = true };
        m.SetFloat("_Fill", fill); m.SetFloat("_Stripes", stripes); m.SetFloat("_Edge", edge);
        return Save(m, Made + "/" + name + ".mat");
    }

    static Material Solid(string name, Color c, float glow)
    {
        var m = new Material(Need("House Builder/Solid")) { color = c, enableInstancing = true };
        m.SetFloat("_Glow", glow);
        return Save(m, Made + "/" + name + ".mat");
    }

    static Material Overlay(string name, Color c, int cull, float offset, Texture picture)
    {
        var m = new Material(Need("House Builder/Overlay")) { color = c, enableInstancing = true, mainTexture = picture };
        m.SetFloat("_Cull", cull); m.SetFloat("_Offset", offset);
        return Save(m, Made + "/" + name + ".mat");
    }

    static Shader Need(string name) { var s = Shader.Find(name); if (s == null) throw new Exception("Shader missing: " + name); return s; }

    static T Save<T>(T asset, string path) where T : UnityEngine.Object
    {
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    static Transform Empty(string name, Transform parent) { var t = new GameObject(name).transform; t.SetParent(parent, false); return t; }

    static GameObject Primitive(PrimitiveType type, string name, Transform parent, Material m)
    {
        var g = GameObject.CreatePrimitive(type);
        g.name = name; g.transform.SetParent(parent, false);
        var r = g.GetComponent<Renderer>();
        r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        return g;
    }

    static LineRenderer Line(string name, Transform parent, Material m, float width, bool world)
    {
        var l = Empty(name, parent).gameObject.AddComponent<LineRenderer>();
        l.sharedMaterial = m; l.startWidth = l.endWidth = width; l.positionCount = 2; l.useWorldSpace = world;
        l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; l.receiveShadows = false; l.enabled = false;
        return l;
    }
}
