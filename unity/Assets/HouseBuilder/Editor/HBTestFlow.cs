using System;
using System.IO;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

/// Looks at the feng shui display in the running world: what the panel says, how long a step takes in Udon,
/// and pictures from above, from inside and of the sign at a mark. In batch mode:
/// -executeMethod HBTestFlow.Run -shots DIR [-code FILE with a house as text]
public static class HBTestFlow
{
    const string Flag = "HouseBuilder.FlowTest";
    static double _next, _deadline; static int _part, _aim;

    static string Arg(string name) { string[] a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, name); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    public static void Run()
    {
        SessionState.SetBool(Flag, true);
        EditorSceneManager.OpenScene("Assets/HouseBuilder/HouseBuilder.unity");
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Hook()
    {
        if (!SessionState.GetBool(Flag, false)) return;
        _deadline = EditorApplication.timeSinceStartup + 200;
        EditorApplication.update += Tick;
    }

    static UdonBehaviour Program<T>() where T : UdonSharp.UdonSharpBehaviour { return UdonSharpEditorUtility.GetBackingUdonBehaviour(UnityEngine.Object.FindObjectOfType<T>()); }
    static T Var<T>(UdonBehaviour u, string name) { object v = u.GetProgramVariable(name); return v == null ? default(T) : (T)v; }

    static void Tick()
    {
        double now = EditorApplication.timeSinceStartup;
        if (now > _deadline) { Debug.Log("[PlayTest] FAIL flow display: not finished in time"); End(1); return; }
        if (!EditorApplication.isPlaying || now < _next || Networking.LocalPlayer == null) return;
        UdonBehaviour flow = Program<HBFlowView>(), house = Program<HBHouse>();
        if (!Var<bool>(house, "_loaded") || Var<int>(flow, "_stage") != 0 || Var<bool>(flow, "_again") || !Var<bool>(flow, "_begun")) { _next = now + 0.5; return; }
        try
        {
            if (_part == 0) { foreach (var menu in Resources.FindObjectsOfTypeAll<VRC.SDK3.ClientSim.ClientSimMenu>()) if (menu.gameObject.scene.IsValid()) menu.GetType().GetMethod("ToggleMenu", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance, null, new[] { typeof(bool) }, null).Invoke(menu, new object[] { false }); _part = 1; _next = now + 4; return; }
            if (_part == 1) { Report("example", flow, house); if (!Stand(flow)) throw new Exception("no place to look at a mark from"); _part = 5; _next = now + 2; return; }
            if (_part == 5) { Sign("example", flow); _part = Arg("-code") == null ? 3 : 2; return; }
            if (_part == 2)
            {
                var view = UnityEngine.Object.FindObjectOfType<HBHouse>();
                view.codeField.text = File.ReadAllText(Arg("-code")).Trim();
                house.SendCustomEvent("_LoadCode");
                _part = 4; _next = now + 12; return;
            }
            if (_part == 4) { Report("other", flow, house); if (!Stand(flow)) throw new Exception("no place to look at a mark from"); _part = 6; _next = now + 2; return; }
            if (_part == 6) { Sign("other", flow); _part = 3; return; }
            Debug.Log("[PlayTest] PASS flow display"); End(0);
        }
        catch (Exception e) { Debug.Log("[PlayTest] FAIL flow display: " + e); End(1); }
    }

    static void End(int code) { EditorApplication.update -= Tick; SessionState.SetBool(Flag, false); EditorApplication.Exit(code); }

    static void Report(string name, UdonBehaviour flow, UdonBehaviour house)
    {
        Debug.Log("[PlayTest] " + name + ": slowest step " + Var<float>(flow, "slowest").ToString("F2") + " ms at " + Var<int>(flow, "slowestWhere") + ", last picture took " + Var<float>(flow, "worked").ToString("F0") + " ms in " + Var<float>(flow, "tookFrames") + " frames, " + Var<int>(flow, "findingCount") + " findings, records " + Var<int[]>(house, "table")[0]);
        foreach (string s in new[] { "panelTitle", "panelA", "panelB", "panelC", "panelMore" }) Debug.Log("[PlayTest] " + name + " " + s + ": " + Var<string>(flow, s).Replace("\n", " | "));
        Transform at = UnityEngine.Object.FindObjectOfType<HBView>().transform;
        Shot(name + "-above", at.TransformPoint(new Vector3(6, 13, 4)), at.TransformPoint(new Vector3(6, 0, 4.4f)), true);
        Shot(name + "-door", at.TransformPoint(new Vector3(5.3f, 1.6f, 0.3f)), at.TransformPoint(new Vector3(5.6f, 0.5f, 4)), false);
    }

    // Puts the player 2.5 m from the first mark with a free view of it. The world must do the rest by itself.
    static bool Stand(UdonBehaviour flow)
    {
        int n = Var<int>(flow, "_markCount"); Transform[] all = Var<Transform[]>(flow, "marks");
        for (int k = 0; k < n; k++)
            for (int a = 0; a < 360; a += 30)
            {
                Vector3 way = Quaternion.Euler(0, a, 0) * Vector3.forward, foot = all[k].position - way * 2.2f; foot.y = 0.05f;
                Vector3 eye = foot + Vector3.up * 1.6f, to = all[k].position - eye;
                if (Physics.Raycast(eye, to.normalized, to.magnitude - 0.5f, 1) || Physics.CheckSphere(foot + Vector3.up, 0.3f, 1)) continue;
                Networking.LocalPlayer.TeleportTo(foot, Quaternion.Euler(0, a, 0)); return true;
            }
        return false;
    }

    static void Sign(string name, UdonBehaviour flow)
    {
        var head = Networking.LocalPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        bool open = Var<Transform>(flow, "tip").gameObject.activeSelf;
        Debug.Log("[PlayTest] " + name + " sign " + (open ? "opens: " + Var<TMPro.TextMeshProUGUI>(flow, "tipText").text.Replace("\n", " | ") : "DID NOT OPEN"));
        Shot(name + "-sign", head.position, head.position + head.rotation * Vector3.forward, false);
        if (!open) throw new Exception("no sign at a mark in plain view");
    }

    static void Shot(string name, Vector3 from, Vector3 at, bool cut)
    {
        string dir = Arg("-shots") ?? "Temp/Shots"; Directory.CreateDirectory(dir);
        Camera cam = new GameObject("Shot").AddComponent<Camera>();
        cam.transform.position = from; cam.transform.LookAt(at, cut ? Vector3.forward : Vector3.up);
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.8f, 0.87f, 0.92f); cam.fieldOfView = 60;
        cam.nearClipPlane = cut ? from.y - 2.2f : 0.05f; // from above: cut the house open under the ceiling
        var rt = RenderTexture.GetTemporary(1280, 800, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
        cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
        var tex = new Texture2D(1280, 800, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1280, 800), 0, 0); tex.Apply();
        RenderTexture.active = null; cam.targetTexture = null;
        File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
        RenderTexture.ReleaseTemporary(rt); UnityEngine.Object.DestroyImmediate(cam.gameObject);
    }
}
