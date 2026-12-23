// Builds and plays the world without clicking. Lives in Assets/Editor. Nothing here signs in or uploads.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UdonSharp;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.SDK3.Components;
using VRC.SDKBase;
using VRC.Udon;

public static class WorldStarter
{
    const string Scripts = "Assets/World/Scripts", ScenePath = "Assets/World/World.unity", Flag = "WorldStarter.Smoke";
    const string WorldPrefab = "Packages/com.vrchat.worlds/Samples/UdonExampleScene/Prefabs/VRCWorld.prefab";

    // 1. -executeMethod WorldStarter.MakePrograms -quit       every new script needs a program asset before it can compile
    public static void MakePrograms()
    {
        AssetDatabase.Refresh();
        var known = new HashSet<string>(UdonSharpProgramAsset.GetAllUdonSharpPrograms().Where(p => p != null && p.sourceCsScript != null).Select(p => AssetDatabase.GetAssetPath(p.sourceCsScript)));
        int made = 0;
        foreach (string path in Directory.GetFiles(Scripts, "*.cs", SearchOption.AllDirectories).Select(p => p.Replace('\\', '/')).Where(p => !known.Contains(p)))
        {
            var script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
            if (script == null || script.GetClass() == null || !script.GetClass().IsSubclassOf(typeof(UdonSharpBehaviour))) continue;
            var program = ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
            program.sourceCsScript = script;
            AssetDatabase.CreateAsset(program, Path.ChangeExtension(path, ".asset"));
            made++;
        }
        AssetDatabase.SaveAssets();
        UdonSharpProgramAsset.CompileAllCsPrograms(true);
        Debug.Log("[WorldStarter] " + made + " program assets made");
    }

    // 2. -executeMethod ProjectChecks.CompileUdon             (no -quit)
    // 3. -executeMethod WorldStarter.BuildScene -quit         the scene is written by code, so it can be rebuilt and reviewed
    public static void BuildScene()
    {
        if (!UpdateLayers.AreLayersSetup()) UpdateLayers.SetupEditorLayers();
        if (!UpdateLayers.IsCollisionLayerMatrixSetup()) UpdateLayers.SetupCollisionLayerMatrix();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var world = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(WorldPrefab));
        var spawn = new GameObject("Spawn").transform;
        spawn.position = new Vector3(0, 0.1f, -3);
        var descriptor = world.GetComponent<VRCSceneDescriptor>();
        descriptor.spawns = new[] { spawn };
        descriptor.RespawnHeightY = -20;

        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(50, -30, 0);
        var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ground.name = "Ground";
        ground.transform.position = new Vector3(0, -0.5f, 0);
        ground.transform.localScale = new Vector3(40, 1, 40);

        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = "Hello";
        cube.transform.position = new Vector3(0, 1.2f, 0);
        cube.AddUdonSharpComponent<HelloWorld>();

        if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new Exception("could not save " + ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        Debug.Log("[WorldStarter] scene written to " + ScenePath);
    }

    // 4. -executeMethod WorldStarter.Smoke                    (no -quit) plays the scene in ClientSim, takes a picture, counts errors
    public static void Smoke()
    {
        SessionState.SetBool(Flag, true);
        EditorSceneManager.OpenScene(ScenePath);
        EditorApplication.EnterPlaymode();
    }

    static readonly List<string> Errors = new List<string>();
    static double _start;
    static float _since;
    static bool _pressed;

    [InitializeOnLoadMethod]
    static void Hook()
    {
        if (!SessionState.GetBool(Flag, false)) return;
        _start = EditorApplication.timeSinceStartup;
        Application.logMessageReceived += (text, stack, type) =>
        {
            // Unity's own search for Android phones sometimes throws; it is not the world
            if (type == LogType.Exception && stack.Contains("UnityEditor.Android.TargetScanWorker")) return;
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) Errors.Add(text.Split('\n')[0]);
        };
        EditorApplication.update += Tick;
    }

    static void Tick()
    {
        if (EditorApplication.timeSinceStartup - _start > 120) { Errors.Add("not finished after 120 s"); End(false); return; }
        if (!EditorApplication.isPlaying || Networking.LocalPlayer == null) return;
        if (_since == 0) { _since = Time.time; return; }
        if (!_pressed && Time.time - _since > 2) { _pressed = true; GameObject.Find("Hello").GetComponent<UdonBehaviour>().Interact(); }
        if (Time.time - _since > 4) { Picture(); End((int)GameObject.Find("Hello").GetComponent<UdonBehaviour>().GetProgramVariable("presses") == 1); }
    }

    static void Picture()
    {
        var cam = new GameObject("Picture").AddComponent<Camera>();
        cam.transform.position = new Vector3(3, 2.5f, -5);
        cam.transform.LookAt(new Vector3(0, 1, 0));
        cam.cullingMask = ~LayerMask.GetMask("UI", "UiMenu", "InternalUI"); // ClientSim opens its own menu in front of the player
        var rt = new RenderTexture(1280, 720, 24);
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
        Directory.CreateDirectory("Logs");
        File.WriteAllBytes("Logs/smoke.jpg", tex.EncodeToJPG(85));
    }

    static void End(bool worked)
    {
        EditorApplication.update -= Tick;
        SessionState.SetBool(Flag, false);
        foreach (string e in Errors.Distinct()) Debug.Log("[WorldStarter] error: " + e);
        bool ok = worked && Errors.Count == 0;
        Debug.Log("[WorldStarter] Smoke " + (ok ? "PASS" : "FAIL") + ", the cube " + (worked ? "answered" : "did not answer") + ", " + Errors.Count + " errors, picture in Logs/smoke.jpg");
        EditorApplication.Exit(ok ? 0 : 1);
    }
}
