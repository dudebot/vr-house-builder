using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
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
        RenderSettings.skybox = null;

        // ---- world, spawn, ground ----
        World();
        Material ground = Solid("Ground", new Color(0.55f, 0.62f, 0.5f), 0f);
        GameObject plot = Primitive(PrimitiveType.Cube, "Ground", null, ground);
        plot.transform.position = new Vector3(0, -0.7f, 0);
        plot.transform.localScale = new Vector3(120, 1, 120); // top at -0.2: one easy step up onto the slab

        // The plan's origin. Plan x is Unity x, plan y is Unity z.
        Transform house = Empty("House", null);
        house.position = new Vector3(-6, 0, -4);

        // ---- drawing ----
        var view = house.gameObject.AddUdonSharpComponent<HBView>();
        view.boxRoot = Empty("Boxes", house); view.rodRoot = Empty("Rods", house); view.studRoot = Empty("Studs", house);
        view.head = Empty("Head", null);
        view.materials = Materials();
        view.glassyShell = Overlay("Shell", new Color(0.85f, 0.9f, 0.95f, 0.13f), 2, 0, null);
        Transform store = Empty("Templates", null);
        GameObject cube = Primitive(PrimitiveType.Cube, "Cube", store, view.materials[0]);
        GameObject rod = Primitive(PrimitiveType.Cylinder, "Rod", store, view.materials[0]);
        UnityEngine.Object.DestroyImmediate(rod.GetComponent<Collider>());
        cube.SetActive(false); rod.SetActive(false);
        view.cubePrefab = cube; view.rodPrefab = rod;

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

        // ---- the hand tool: local to each player, so no object sync on it ----
        Transform tool = Empty("Builder", null);
        tool.position = new Vector3(0, 0.95f, -6.6f);
        var body = tool.gameObject.AddComponent<Rigidbody>(); body.useGravity = false; body.isKinematic = true;
        var grip = tool.gameObject.AddComponent<BoxCollider>(); grip.size = new Vector3(0.05f, 0.05f, 0.26f); grip.isTrigger = true;
        tool.gameObject.layer = LayerMask.NameToLayer("Pickup");
        Material dark = Solid("Tool", new Color(0.1f, 0.42f, 0.45f), 0.2f);
        GameObject handle = Primitive(PrimitiveType.Cube, "Handle", tool, dark); handle.transform.localScale = new Vector3(0.035f, 0.045f, 0.22f); UnityEngine.Object.DestroyImmediate(handle.GetComponent<Collider>());
        Transform tip = Empty("Tip", tool); tip.localPosition = new Vector3(0, 0, 0.13f);
        Transform hold = Empty("Hold", tool); hold.localPosition = new Vector3(0, 0, -0.05f);
        hold.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.right); // a gun grip points along its X axis with Z up; this turns that onto the tool's Z
        var pickup = tool.gameObject.AddComponent<VRCPickup>();
        pickup.AutoHold = VRC_Pickup.AutoHoldMode.Yes; pickup.orientation = VRC_Pickup.PickupOrientation.Gun; pickup.ExactGun = hold;
        pickup.InteractionText = "Builder"; pickup.UseText = "Build"; pickup.proximity = 3; pickup.allowManipulationWhenEquipped = false; pickup.DisallowTheft = true;
        var hand = tool.gameObject.AddUdonSharpComponent<HBHand>();
        hand.tip = tip; hand.view = view; hand.flow = flow; hand.headFollower = view.head;
        hand.beam = Line("Beam", tool, Solid("Beam", new Color(0.2f, 0.85f, 0.85f), 1f), 0.006f, true); hand.beam.enabled = false;
        hand.houseLayers = 1; // Default only
        hand.ghostRoot = Empty("Ghosts", house);
        hand.ghostGood = Overlay("GhostGood", new Color(0.05f, 0.6f, 0.6f, 0.5f), 2, 0, null); hand.ghostBad = Overlay("GhostBad", new Color(0.8f, 0.2f, 0.1f, 0.5f), 2, 0, null);
        hand.ghosts = Enumerable.Range(0, 24).Select(i => { var g = Primitive(PrimitiveType.Cube, "Ghost", hand.ghostRoot, hand.ghostGood); UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>()); g.SetActive(false); return g.transform; }).ToArray();
        hand.ghostRenderers = hand.ghosts.Select(g => g.GetComponent<Renderer>()).ToArray();
        hand.marker = Primitive(PrimitiveType.Sphere, "Marker", hand.ghostRoot, hand.ghostGood); UnityEngine.Object.DestroyImmediate(hand.marker.GetComponent<Collider>()); hand.marker.transform.localScale = Vector3.one * 0.12f; hand.marker.SetActive(false);

        // ---- the shared house ----
        Transform shared = Empty("Shared house", null);
        var core = shared.gameObject.AddUdonSharpComponent<HBHouse>();
        core.view = view; core.flow = flow; core.hand = hand; hand.house = core;
        core.sampleCode = File.ReadAllText(Root + "/Data/two-storey.txt").Trim();

        Menu(core, hand, flow);
        foreach (UdonSharpBehaviour b in new UdonSharpBehaviour[] { view, flow, hand, core }) { UdonSharpEditorUtility.CopyProxyToUdon(b); EditorUtility.SetDirty(b); }

        if (!EditorSceneManager.SaveScene(scene, ScenePath)) { Debug.LogError("House Builder: could not save " + ScenePath); return; }
        if (!EditorBuildSettings.scenes.Any(s => s.path == ScenePath)) EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("House Builder: scene saved to " + ScenePath + ". Press Play to try it in ClientSim.");
    }

    // ---------------------------------------------------------------- menu board

    static void Menu(HBHouse house, HBHand hand, HBFlowView flow)
    {
        var board = new GameObject("Menu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var rect = (RectTransform)board.transform;
        board.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        rect.sizeDelta = new Vector2(1000, 720); rect.localScale = Vector3.one * 0.001f;
        rect.position = new Vector3(1.1f, 1.35f, -5.6f); rect.rotation = Quaternion.LookRotation(new Vector3(0.45f, 0, 1));
        board.AddComponent<BoxCollider>().size = new Vector3(1000, 720, 1);
        board.GetComponent<BoxCollider>().isTrigger = true;
        board.AddComponent<VRCUiShape>();
        board.layer = 0;
        var back = board.AddComponent<Image>(); back.color = new Color(0.96f, 0.97f, 0.98f, 0.97f);
        hand.menu = board.transform;

        string[][] columns =
        {
            new[] { "TOOL", "Wall|h_ToolWall", "Door, window|h_ToolOpening", "Furniture|h_ToolFurniture", "Floor, stair|h_ToolFloor", "Wire, pipe|h_ToolRun", "Move wall|h_ToolMove", "Remove|h_ToolRemove" },
            new[] { "TYPE", "Next type|h_NextOption", "Previous type|h_PrevOption", "Turn furniture|h_Turn", "Stop drawing|h_Stop", "Undo mine|c_Undo", "Redo mine|c_Redo", "Change grid|h_ToggleGrid" },
            new[] { "SHOW", "Flow|h_ToggleFlow", "X-ray wires, pipes|h_ToggleXray", "X-ray studs|h_ToggleStuds", "Go up, add level|h_LevelUp", "Go down|h_LevelDown", "New empty plot|c_NewPlot", "Sample house|c_LoadSample", "Bring last back|c_BringBack" },
            new[] { "SAVE", "Save 1|c_Save1", "Save 2|c_Save2", "Save 3|c_Save3", "Load 1|c_Load1", "Load 2|c_Load2", "Load 3|c_Load3", "Allow a load|c_Allow" },
        };
        for (int c = 0; c < columns.Length; c++)
        {
            Text(board.transform, columns[c][0], 20 + c * 155, 20, 145, 30, 20, TextAlignmentOptions.Left);
            for (int i = 1; i < columns[c].Length; i++)
            {
                string[] p = columns[c][i].Split('|');
                Button(board.transform, p[0], 20 + c * 155, 55 + (i - 1) * 54, 145, 48, p[1][0] == 'h' ? (UdonSharpBehaviour)hand : house, p[1].Substring(1));
            }
        }
        flow.readout = Text(board.transform, "", 650, 20, 330, 470, 19, TextAlignmentOptions.TopLeft);
        hand.toolText = Text(board.transform, "", 20, 500, 610, 60, 22, TextAlignmentOptions.TopLeft);
        hand.sayText = Text(board.transform, "", 20, 565, 610, 40, 22, TextAlignmentOptions.TopLeft); hand.sayText.color = new Color(0.65f, 0.25f, 0.05f);

        // in and out as text: useful on a PC, harmless in a headset
        house.codeField = (TMP_InputField)Field(board.transform, "House code", 20, 615, 470, 40, false);
        Button(board.transform, "Show code", 500, 615, 110, 40, house, "_ShowCode");
        Button(board.transform, "Load code", 620, 615, 110, 40, house, "_LoadCode");
        Button(board.transform, "Write to log (PC)", 740, 615, 240, 40, house, "_WriteLog");
        house.urlField = (VRCUrlInputField)Field(board.transform, "Web address of a house code", 20, 665, 590, 40, true);
        Button(board.transform, "Load address", 620, 665, 170, 40, house, "_LoadUrl");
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

    static Material[] Materials()
    {
        // same order as HBGeom.M_*
        var c = new (string name, float r, float g, float b, float glow)[]
        {
            ("Interior", .95f, .94f, .90f, 0), ("Exterior", .85f, .80f, .72f, 0), ("Floor", .73f, .66f, .56f, 0), ("Stair", .66f, .55f, .41f, 0), ("Glass", .62f, .82f, .90f, 0),
            ("Door", .61f, .48f, .33f, 0), ("Entry", .70f, .23f, .18f, 0), ("Furniture", .54f, .63f, .66f, 0), ("Cable", .95f, .70f, .05f, 1), ("Device", 1f, .82f, .29f, 1), ("Light", 1f, .95f, .69f, 1),
            ("Panel", .35f, .39f, .42f, 0), ("Cold", .17f, .48f, .84f, .8f), ("Hot", .84f, .25f, .17f, .8f), ("Drain", .29f, .31f, .34f, 0), ("Vent", .56f, .48f, .75f, 0), ("Stud", .89f, .77f, .56f, 0), ("Header", .81f, .57f, .28f, 0), ("Plate", .84f, .69f, .46f, 0),
        };
        if (c.Length != HouseBuilder.HBGeom.MATERIALS) throw new Exception("Materials() and HBGeom.M_* have drifted apart");
        return c.Select(m => m.name == "Glass" ? Overlay(m.name, new Color(m.r, m.g, m.b, 0.4f), 0, 0, null) : Solid(m.name, new Color(m.r, m.g, m.b), m.glow)).ToArray();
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
