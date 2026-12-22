using System;
using System.IO;
using HouseBuilder;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Pictures of the bar in every state, without playing: -executeMethod HouseBuilderBarShots.Run -shots <dir> [-only text]
public static class HouseBuilderBarShots
{
    static HBBar _bar; static HBHand _hand; static Camera _cam; static string _dir, _only = "";
    static Vector3 _head; static float _yaw, _now;

    public static void Run()
    {
        try
        {
            string[] a = Environment.GetCommandLineArgs();
            _dir = a[Array.IndexOf(a, "-shots") + 1]; if (Array.IndexOf(a, "-only") > 0) _only = a[Array.IndexOf(a, "-only") + 1];
            Directory.CreateDirectory(_dir);
            Go();
            EditorApplication.Exit(0);
        }
        catch (Exception e) { Debug.LogError("[ProjectChecks] " + e.ToString().Replace('\n', ' ')); EditorApplication.Exit(1); }
    }

    static void Go()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        _cam = new GameObject("Eye", typeof(Camera)).GetComponent<Camera>();
        _cam.clearFlags = CameraClearFlags.SolidColor; _cam.backgroundColor = new Color(0.8f, 0.87f, 0.92f); _cam.nearClipPlane = 0.02f; _cam.fieldOfView = 60;
        Backdrop();
        _bar = new GameObject("Bar").AddComponent<HBBar>(); _hand = new GameObject("Hand").AddComponent<HBHand>();
        HouseBuilderBar.Fill(_bar, _hand, null);
        File.Copy("Assets/HouseBuilder/Generated/BarPictures.png", _dir + "/pictures.png", true);
        Head(new Vector3(0, 1.6f, -5), 0, 8);
        Desk(); Vr();
    }

    static void Backdrop()
    {
        void Box(Vector3 at, Vector3 size, Color c)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube); b.transform.position = at; b.transform.localScale = size;
            b.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("House Builder/Solid")) { color = c };
        }
        Box(new Vector3(0, -0.6f, 0), new Vector3(60, 1, 60), new Color(0.55f, 0.62f, 0.5f)); Box(new Vector3(0, -0.05f, 2), new Vector3(12, 0.1f, 9), new Color(0.77f, 0.6f, 0.42f));
        Box(new Vector3(-3, 1.35f, 3), new Vector3(0.12f, 2.7f, 6), new Color(0.95f, 0.94f, 0.9f)); Box(new Vector3(1, 1.35f, 6), new Vector3(8, 2.7f, 0.17f), new Color(0.95f, 0.94f, 0.9f));
        Box(new Vector3(4, 0.4f, 1), new Vector3(2, 0.8f, 0.9f), new Color(0.25f, 0.5f, 0.53f));
    }

    static void Reset(bool vr)
    {
        _hand.vr = vr; _hand.building = true; _hand.stroke = _hand.ask = _hand.allow = _hand.above = _hand.asleep = _hand.thirdPerson = false; _hand.offer = "";
        _hand.tool = 0; _hand.kind = 0; _hand.slots = 0; _hand.slot = 0; _hand.slotsFull = 5; _hand.floorNo = 1; _hand.floors = 2; _hand.lit = 0;
    }

    static void Run(float seconds) { for (float t = 0; t < seconds; t += 0.03f) _bar.Step(0.03f); }
    static void Settle() { _bar.Refresh(); Run(1.5f); }

    static void Desk()
    {
        for (int t = 0; t < HBMenu.TOOLS; t++) { Reset(false); _hand.tool = t; Settle(); Shot("desk-tool" + (t + 1), 1920, 1080, t > 0); }
        Reset(false); _hand.tool = HBMenu.T_FURNITURE; _hand.kind = 18; Settle(); Shot("desk-pieces", 1920, 1080, true);
        _hand.kind = 31; Settle(); Shot("desk-pieces-end", 1920, 1080, true);
        _hand.kind = 34; Settle(); Shot("desk-sets", 1920, 1080, true);
        Reset(false); _hand.tool = HBMenu.T_HOUSE; _hand.lit = 1 | 8; _hand.kind = HBMenu.H_WIRING;
        _bar.Panel("Feng shui: 7 things to look at", "! Bed in line with the door x2\nMove the bed along the wall, or put something solid at its foot.", "! 12 m2 with no way in\nGive that room a door.", "+ Nothing else against the rules", "and 4 more"); Settle();
        Shot("desk-flow", 1920, 1080, false); Shot("desk-flow-43", 1440, 1080, false); Shot("desk-flow-ultra", 3440, 1440, false);
        _bar.Panel("Feng shui on this floor", "+ Nothing against the rules here", "+ Qi reaches every room", "", ""); Settle(); Shot("desk-flow-good", 1920, 1080, true);
        _bar.Panel("Feng shui: 1 minor", "! Mirror\nTurn it.", "", "", ""); Settle(); Shot("desk-flow-one", 1920, 1080, true);
        _bar.Panel("Feng shui", "", "", "", ""); Settle(); Shot("desk-flow-none", 1920, 1080, true);
        _bar.Panel("Feng shui: 7 things to look at", "! Bed in line with the door x2\nMove the bed along the wall, or put something solid at its foot.", "! 12 m2 with no way in\nGive that room a door.", "+ Nothing else against the rules", "and 4 more");
        Reset(false); _hand.tool = HBMenu.T_HOUSE; _hand.kind = HBMenu.H_EMPTY; _hand.ask = true; Settle(); Shot("desk-ask", 1920, 1080, true);
        Reset(false); _hand.tool = HBMenu.T_HOUSE; _hand.kind = HBMenu.H_SAVE; _hand.slots = 1; _hand.slot = 1; Settle(); Shot("desk-slots", 1920, 1080, true);
        _hand.kind = HBMenu.H_LOAD; _hand.slots = 2; _hand.slot = 2; Settle(); Shot("desk-slots-load", 1920, 1080, true);
        _hand.ask = true; Settle(); Shot("desk-slots-ask", 1920, 1080, true);
        _hand.slots = 1; Settle(); Shot("desk-save-ask", 1920, 1080, true);
        Reset(false); _hand.ask = true; Settle(); Shot("desk-copy-ask", 1920, 1080, true);
        Reset(false); _hand.offer = "Annabel wants to load another house."; _hand.allow = true; Settle(); Shot("desk-offer", 1920, 1080, true);
        Reset(false); _hand.asleep = true; Settle(); Shot("desk-asleep", 1920, 1080, true);
        Reset(false); _hand.building = false; Settle(); Shot("desk-away", 1920, 1080, true);
        Reset(false); _hand.thirdPerson = true; Settle(); Shot("desk-third", 1920, 1080, true); Shot("desk-third-small", 1280, 720, true);
    }

    static void Head(Vector3 at, float yaw, float down) { _head = at; _yaw = yaw; _cam.transform.SetPositionAndRotation(at, Quaternion.Euler(down, yaw, 0)); }
    static void Stand(float seconds) { for (float t = 0; t < seconds; t += 0.02f) { _now += 0.02f; _bar.Stand(Vector3.zero, 0, _head, _cam.transform.forward, 1.6f, _now, 0.02f); } }

    static void Point(int cmd, int arg)
    {
        Stand(0.6f); // a quick turn is over
        Vector3 at = _bar.TilePoint(cmd, arg), from = _head + new Vector3(0.25f, -0.35f, 0.15f);
        float far = _bar.Aim(from, (at - from).normalized);
        bool right = _bar.hover >= 0 && _bar.cmds[_bar.hover] == cmd && _bar.args[_bar.hover] == arg;
        Debug.Log("[PlayTest] beam at command " + cmd + " " + arg + ": " + far.ToString("0.00") + " m, " + (right ? "right tile" : "WRONG tile " + _bar.hover));
        Run(1);
    }

    static void Vr()
    {
        _cam.fieldOfView = 95;
        Reset(true); _hand.building = false; Settle(); Head(_head, 0, 10); Stand(1); Shot("vr-start", 1600, 1600, false);
        Reset(true); Settle(); Shot("vr-build", 1600, 1600, false);
        Head(_head, 0, 38); Stand(0.1f);
        for (int t = 0; t < HBMenu.TOOLS; t++) Point(HBMenu.CMD_TOOL, t);
        // Build picked: the floor ahead must be free for either hand, held at any height
        _hand.kind = 0; Settle(); int bad = 0, tried = 0;
        foreach (int hand in new[] { 1, -1 })
        {
            Head(_head, 0, 15); _bar.Aside(-hand); Stand(1); Settle();
            for (float far = 1.5f; far <= 8; far += 0.5f) for (int turn = -30; turn <= 30; turn += 10) for (float low = 0.2f; low < 0.85f; low += 0.1f)
            {
                Vector3 spot = _head + Quaternion.Euler(0, turn, 0) * new Vector3(0, 0, far) + Vector3.down * 1.6f, from = _head + new Vector3(0.22f * hand, -low, 0.3f);
                Head(_head, turn * 0.7f, Mathf.Atan2(1.6f, far) * Mathf.Rad2Deg); Stand(0.02f);
                tried++;
                if (_bar.Aim(from, (spot - from).normalized) >= 0) { bad++; Debug.Log("[PlayTest] FAIL the bar is in the way: " + (hand > 0 ? "right" : "left") + " hand " + low.ToString("0.0") + " m under the eyes, floor " + far + " m off, " + turn + " degrees"); }
            }
            foreach (int far in new[] { 2, 4, 8 })
            {
                Vector3 spot = _head + new Vector3(0, -1.6f, far), from = _head + new Vector3(0.22f * hand, -0.45f, 0.3f);
                Head(_head, 0, Mathf.Atan2(1.6f, far) * Mathf.Rad2Deg); Stand(0.02f);
                var beam = GameObject.CreatePrimitive(PrimitiveType.Cube); beam.transform.position = (spot + from) / 2; beam.transform.rotation = Quaternion.LookRotation(spot - from); beam.transform.localScale = new Vector3(0.008f, 0.008f, (spot - from).magnitude);
                beam.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("House Builder/Solid")) { color = new Color(0.2f, 0.9f, 0.9f) };
                Shot("vr-floor-" + (hand > 0 ? "right-" : "left-") + far, 1600, 1600, false);
                UnityEngine.Object.DestroyImmediate(beam);
            }
            Head(_head, -hand * 45, 35); Stand(2); Point(HBMenu.CMD_TOOL, 0); Point(HBMenu.CMD_TOOL, 6); Shot("vr-side-" + (hand > 0 ? "right" : "left"), 1600, 1600, false);
            Head(_head, 0, 15); Stand(2);
        }
        Debug.Log("[PlayTest] " + (bad == 0 ? "ok   " : "FAIL ") + "beams to the floor past the bar: " + (tried - bad) + " of " + tried);
        // the view from above: wherever the player turns, the beam down to the plot must be free
        Vector3 ground = _head; bad = tried = 0;
        _hand.above = true; Head(new Vector3(0, 7.6f, 2), 0, 45); _bar.High(true, 0); Stand(1); Settle();
        for (int turn = 0; turn < 360; turn += 15) for (float far = 2; far <= 13; far += 1) foreach (int hand in new[] { 1, -1 })
        {
            Vector3 spot = _head + Quaternion.Euler(0, turn, 0) * new Vector3(0, -7.6f, far), from = _head + Quaternion.Euler(0, turn, 0) * new Vector3(0.22f * hand, -0.4f, 0.3f);
            Head(_head, turn, Mathf.Atan2(7.6f, far) * Mathf.Rad2Deg); Stand(0.8f);
            tried++;
            if (_bar.Aim(from, (spot - from).normalized) >= 0) { bad++; Debug.Log("[PlayTest] FAIL from above, the bar is in the way: " + turn + " degrees, " + far + " m"); }
        }
        Debug.Log("[PlayTest] " + (bad == 0 ? "ok   " : "FAIL ") + "beams from above to the plot: " + (tried - bad) + " of " + tried);
        Head(_head, 0, 45); Stand(3); Shot("vr-above-work", 1600, 1600, false); Head(_head, 0, 0); Stand(1); Point(HBMenu.CMD_TOOL, 0); Point(HBMenu.CMD_TOOL, 6); Shot("vr-above-bar", 1600, 1600, false);
        _hand.above = false; Head(ground, 0, 15); _bar.High(false, -1); Stand(1);
        _now += 2; Head(_head, 0, 38); _bar.Come(); Stand(1);
        Point(HBMenu.CMD_TOOL, 2); Shot("vr-point", 1600, 1600, false);
        Reset(true); _hand.tool = HBMenu.T_FURNITURE; _hand.kind = 2; Settle(); Shot("vr-rooms", 1600, 1600, false);
        _hand.kind = 20; Settle(); Point(HBMenu.CMD_KIND, 20); Shot("vr-pieces-open", 1600, 1600, false); Point(HBMenu.CMD_KIND, 9); Point(HBMenu.CMD_ROW, 2);
        Reset(true); _hand.tool = HBMenu.T_HOUSE; _hand.lit = 1 | 4 | 16; _hand.floorNo = 2; Settle(); Shot("vr-house-panel", 1600, 1600, false);
        Reset(true); _hand.tool = HBMenu.T_HOUSE; _hand.kind = HBMenu.H_REMOVE; _hand.ask = true; Settle(); Shot("vr-ask", 1600, 1600, false); Point(HBMenu.CMD_KIND, HBMenu.H_REMOVE);
        Reset(true); _hand.ask = true; Settle(); Shot("vr-ask-copy", 1600, 1600, false); Point(HBMenu.CMD_FLOOR, 1);
        Reset(true); _hand.offer = "Annabel wants to load another house."; _hand.allow = true; Settle(); Shot("vr-offer", 1600, 1600, false);
        Reset(true); _hand.stroke = true; Settle(); Shot("vr-stroke", 1600, 1600, false);
        _hand.stroke = false; _now += 2;
        Head(new Vector3(1.5f, 1.6f, -4), -60, 30); Stand(0.3f); Settle(); Shot("vr-turned-before", 1600, 1600, false); Stand(2.5f); Settle(); Shot("vr-turned-after", 1600, 1600, false);
    }

    static void Shot(string name, int w, int h, bool bottom)
    {
        if (!name.Contains(_only)) return;
        var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
        _cam.targetTexture = rt; _cam.aspect = (float)w / h; _cam.Render();
        RenderTexture.active = rt;
        var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
        RenderTexture.active = null; _cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt);
        if (bottom) { var low = new Texture2D(w, h / 4, TextureFormat.RGB24, false); low.SetPixels(t.GetPixels(0, 0, w, h / 4)); UnityEngine.Object.DestroyImmediate(t); t = low; }
        File.WriteAllBytes(_dir + "/" + name + ".png", t.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(t);
    }
}
