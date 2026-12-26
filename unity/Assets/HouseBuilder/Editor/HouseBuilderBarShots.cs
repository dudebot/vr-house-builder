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
        Desk(); Vr(); Tap();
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
        _hand.tool = 0; _hand.kind = 0; _hand.slots = 0; _hand.slot = 0; _hand.slotsFull = 5; _hand.floorNo = 1; _hand.floors = 2; _hand.lit = 0; _hand.untouched = false; _hand.host = true;
    }

    static void Run(float seconds) { for (float t = 0; t < seconds; t += 0.03f) _bar.Step(0.03f); }
    static void Settle() { _bar.Refresh(); Run(1.5f); }

    static void Desk()
    {
        for (int t = 0; t < HBMenu.TOOLS; t++) { Reset(false); _hand.tool = t; Settle(); Shot("desk-tool" + (t + 1), 1920, 1080, t > 0); }
        Reset(false); _hand.tool = HBMenu.T_FURNITURE; _hand.kind = 18; Settle(); Shot("desk-pieces", 1920, 1080, true);
        _hand.kind = HBMenu.RowFirst(2) - 1; Settle(); Shot("desk-pieces-end", 1920, 1080, true);
        _hand.kind = HBMenu.KindIn(2, 2); Settle(); Shot("desk-sets", 1920, 1080, true);
        Reset(false); _hand.tool = HBMenu.T_HOUSE; _hand.lit = 1 | 8; _hand.kind = HBMenu.H_SERVICES;
        _bar.Panel("Feng shui: 7 things to look at", "! Bed in line with the door x2\nMove the bed along the wall, or put something solid at its foot.", "- 12 m2 with no way in\nGive that room a door.", "+ Nothing else against the rules", "and 4 more"); Settle();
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
        Reset(false); _hand.untouched = true; Settle(); Shot("desk-untouched", 1920, 1080, true);
        Reset(false); _hand.tool = HBMenu.T_HOUSE; _hand.kind = HBMenu.H_WHO; _hand.lit = 32; Settle(); Shot("desk-who-me", 1920, 1080, true);
        _hand.lit = 0; _hand.host = false; _hand.kind = 0; Settle(); Shot("desk-who-all", 1920, 1080, true);
        Reset(false); _hand.asleep = true; Settle(); Shot("desk-asleep", 1920, 1080, true);
        Reset(false); _hand.building = false; Settle(); Shot("desk-away", 1920, 1080, true);
        Reset(false); _hand.thirdPerson = true; Settle(); Shot("desk-third", 1920, 1080, true); Shot("desk-third-small", 1280, 720, true);
    }

    // ---------------------------------------------------------------- the menu at a tapped thing

    static HBTapMenu _tap; static int _bad, _tried; static bool _vrTap;

    static void Tap()
    {
        _bar.gameObject.SetActive(false); _cam.fieldOfView = 60;
        _tap = new GameObject("Tap menu").AddComponent<HBTapMenu>(); HouseBuilderBar.FillTapMenu(_tap);
        void Thing(int[] s, Vector3 at, float turn)
        {
            var b = new int[HBProps.MAX_PARTS * HBGeom.BSTRIDE]; int n = HBProps.Parts(s, b);
            for (int i = 0; i < n; i++)
            {
                int p = i * HBGeom.BSTRIDE; int c = HBProps.Colour(b[p + HBGeom.B_MAT]);
                Vector3 a = new Vector3(b[p + 3], b[p + 5], b[p + 4]) * 0.001f, e = new Vector3(b[p + 6], b[p + 8], b[p + 7]) * 0.001f, along = new Vector3(e.x - a.x, 0, e.z - a.z);
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Quaternion q = Quaternion.Euler(0, turn, 0);
                g.transform.position = at + q * ((a + e) / 2); g.transform.rotation = q * (along.magnitude > 0.001f ? Quaternion.LookRotation(along) : Quaternion.identity);
                g.transform.localScale = new Vector3(Mathf.Max(0.02f, b[p + 9] * 0.001f), Mathf.Max(0.02f, e.y - a.y), Mathf.Max(0.02f, along.magnitude));
                g.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("House Builder/Solid")) { color = new Color((c >> 16) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f) };
            }
        }
        Thing(new[] { HBSchema.K_OPENING, HBSchema.OP_ENTRY, 900, 170, 2030, 3 }, new Vector3(-1, 0, 5.9f), 90);
        Thing(new[] { HBSchema.K_FURNITURE, HBSchema.FU_SOFA, 2100, 900, 800, 0 }, new Vector3(1.5f, 0, 5.3f), 90);
        int always = 1 << HBMenu.TAP_MOVE | 1 << HBMenu.TAP_DELETE, wall = always | 1 << HBMenu.TAP_DOOR | 1 << HBMenu.TAP_WINDOW | 1 << HBMenu.TAP_DRAW, thing = always | 1 << HBMenu.TAP_TURN | 1 << HBMenu.TAP_LOOK | 1 << HBMenu.TAP_SAME, fixedThing = always | 1 << HBMenu.TAP_SAME,
            floor = 1 << HBMenu.TAP_FURNISH | 1 << HBMenu.TAP_WALL | 1 << HBMenu.TAP_ROOM | 1 << HBMenu.TAP_DELETE;
        foreach (float d in new[] { 2f, 3f, 8f }) Look("tap-wall-" + d + "m", new Vector3(3, 1.6f, 5.9f - d), new Vector3(3, 1.3f, 5.9f), wall, -1);
        Look("tap-wall-hover", new Vector3(3, 1.6f, 2.9f), new Vector3(3, 1.3f, 5.9f), wall, HBMenu.TAP_WINDOW);
        Look("tap-door", new Vector3(-1, 1.6f, 2.9f), new Vector3(-0.9f, 1.1f, 5.9f), thing, -1);
        Look("tap-sofa-delete", new Vector3(1.5f, 1.6f, 2.5f), new Vector3(1.5f, 0.5f, 5), thing, HBMenu.TAP_DELETE);
        Look("tap-window", new Vector3(3, 1.6f, 2.9f), new Vector3(3, 1.3f, 5.9f), fixedThing, -1);
        Look("tap-floor", new Vector3(3, 1.6f, 1), new Vector3(3, 0, 4), floor, -1);
        Look("tap-steep-up", new Vector3(3, 0.6f, 5.2f), new Vector3(3, 2.65f, 5.9f), wall, -1);
        Look("tap-from-above", new Vector3(3, 7.6f, 3), new Vector3(1.5f, 0.6f, 5), thing, -1);
        _cam.fieldOfView = 95; _vrTap = true;
        Look("tap-vr-wall", new Vector3(3, 1.6f, 2.9f), new Vector3(3, 1.3f, 5.9f), wall, -1);
        Look("tap-vr-floor", new Vector3(3, 1.6f, 1), new Vector3(3, 0, 4), floor, HBMenu.TAP_ROOM);
        Look("tap-vr-sofa", new Vector3(1.5f, 1.6f, 2.5f), new Vector3(1.5f, 0.5f, 5), thing, HBMenu.TAP_TURN);
        // no tile under the beam at opening, wherever the player looks and holds the hand
        foreach (bool vr in new[] { false, true }) for (int pitch = -85; pitch <= 85; pitch += 5) foreach (float d in new[] { 0.6f, 1.5f, 3f, 8f, 20f }) for (float low = -0.4f; low <= 0.7f; low += 0.1f) foreach (float side in new[] { -0.25f, 0.25f })
        {
            Vector3 eye = new Vector3(0, 1.6f, 0); Quaternion look = Quaternion.Euler(pitch, 30, 0); Vector3 target = eye + look * Vector3.forward * d;
            Vector3 from = vr ? eye + Quaternion.Euler(0, 30, 0) * new Vector3(side, -low, 0.3f) : eye, dir = (target - from).normalized;
            _tap.Open(target, eye, look, from, dir, vr, wall); _tried++;
            if (_tap.Aim(from, dir) >= 0) { _bad++; if (_bad < 12) Debug.Log("[PlayTest] FAIL tap menu under the beam: " + (vr ? "VR" : "desktop") + " pitch " + pitch + ", " + d + " m, hand " + low.ToString("0.0") + " low, side " + side); }
            _tap.Close();
        }
        Debug.Log("[PlayTest] " + (_bad == 0 ? "ok   " : "FAIL ") + "no tile under the beam at opening: " + (_tried - _bad) + " of " + _tried);
    }

    static void Look(string name, Vector3 eye, Vector3 target, int tiles, int hover)
    {
        Quaternion look = Quaternion.LookRotation(target - eye); _cam.transform.SetPositionAndRotation(eye, look);
        Vector3 from = _vrTap ? eye + Quaternion.Euler(0, look.eulerAngles.y, 0) * new Vector3(0.22f, -0.4f, 0.3f) : eye;
        _tap.Open(target, eye, look, from, (target - from).normalized, _vrTap, tiles);
        if (name == "tap-wall-3m" || name == "tap-vr-wall")
        {
            Vector3 a = _tap.TilePoint(0), b = _tap.TilePoint(1);
            Debug.Log("[PlayTest] " + name + ": pitch of tiles " + ((a - b).magnitude * 1000).ToString("F0") + " mm, tile " + (_tap.transform.lossyScale.x * HBTapMenu.WIDE * 1000).ToString("F0") + " x " + (_tap.transform.lossyScale.y * HBTapMenu.HIGH * 1000).ToString("F0")
                + " mm, " + Vector3.Angle(target - eye, _tap.transform.position - eye).ToString("F1") + " degrees from the crosshair, " + (_tap.transform.position - eye).magnitude.ToString("F2") + " m off");
        }
        if (hover >= 0)
        {
            _cam.transform.rotation = Quaternion.LookRotation(_tap.TilePoint(hover) - eye);
            _tap.Aim(from, (_tap.TilePoint(hover) - from).normalized);
            if (_tap.hover != hover) Debug.Log("[PlayTest] FAIL " + name + ": tile " + _tap.hover + " instead of " + hover);
        }
        _tap.Grown();
        var cross = GameObject.CreatePrimitive(PrimitiveType.Sphere); cross.transform.position = _cam.transform.position + _cam.transform.forward * 0.5f; cross.transform.localScale = Vector3.one * 0.004f;
        cross.GetComponent<Renderer>().sharedMaterial = new Material(Shader.Find("House Builder/Solid")) { color = Color.black };
        Shot(name, 1280, 720, false);
        UnityEngine.Object.DestroyImmediate(cross); _tap.Close();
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
        _hand.untouched = true; Settle(); Shot("vr-untouched", 1600, 1600, false);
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
            Head(_head, -hand * 45, 35); Stand(2); Point(HBMenu.CMD_TOOL, 0); Point(HBMenu.CMD_TOOL, HBMenu.TOOLS - 1); Shot("vr-side-" + (hand > 0 ? "right" : "left"), 1600, 1600, false);
            Head(_head, 0, 15); Stand(2);
        }
        Debug.Log("[PlayTest] " + (bad == 0 ? "ok   " : "FAIL ") + "beams to the floor past the bar: " + (tried - bad) + " of " + tried);
        // after a pick only a tile drawn under the beam takes a pull; coming to the front the bar takes those at its old and new place
        var picked = typeof(HBBar).GetField("_picked", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Vector3 Hold() { return _head + new Vector3(0.25f, -0.35f, 0.15f); }
        bool Takes(Vector3 at) { return _bar.Aim(Hold(), (at - Hold()).normalized) >= 0; }
        Head(_head, 0, 38); _bar.Come(); Stand(1); Settle();
        Vector3 t3 = _bar.TilePoint(HBMenu.CMD_TOOL, 3), t4 = _bar.TilePoint(HBMenu.CMD_TOOL, 4), t6 = _bar.TilePoint(HBMenu.CMD_TOOL, HBMenu.TOOLS - 1), gap = (t3 + t4) / 2;
        bool before = Takes(gap); // a resting bar keeps its gaps
        picked.SetValue(_bar, true);
        bool gapFree = !Takes(gap), tileTakes = Takes(t4) && _bar.hover == HBBar.I_TOOL + 4;
        _bar.Aside(-1); Vector3 goal; Stand(0.16f);
        bool oldFree = !Takes(t6), drawn = Takes(_bar.TilePoint(HBMenu.CMD_TOOL, 5)) && _bar.hover == HBBar.I_TOOL + 5;
        Stand(1); goal = _bar.TilePoint(HBMenu.CMD_TOOL, 5);
        _bar.Come(); Stand(1); _bar.Aside(-1); Head(_head, -45, 35); Stand(0.04f); bool newFree = !Takes(goal);
        Head(_head, 0, 38); Stand(3); _bar.Aside(-1); Stand(1); _bar.Come(); Stand(0.04f); bool frontTaken = Takes(t3) && _bar.hover < 0;
        Debug.Log("[PlayTest] " + (before && gapFree && tileTakes && oldFree && drawn && newFree && frontTaken ? "ok   " : "FAIL ") + "after a pick: resting gap taken " + before + "; then gap free " + gapFree + ", tile takes " + tileTakes
            + "; gliding: old place free " + oldFree + ", new place free " + newFree + ", drawn tile takes " + drawn + "; coming to the front: place taken, does nothing " + frontTaken);
        Head(_head, 0, 38); Stand(3);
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
        Head(_head, 0, 45); Stand(3); Shot("vr-above-work", 1600, 1600, false); Head(_head, 0, 0); Stand(1); Point(HBMenu.CMD_TOOL, 0); Point(HBMenu.CMD_TOOL, HBMenu.TOOLS - 1); Shot("vr-above-bar", 1600, 1600, false);
        _hand.above = false; Head(ground, 0, 15); _bar.High(false, -1); Stand(1);
        _now += 2; Head(_head, 0, 38); _bar.Come(); Stand(1);
        Point(HBMenu.CMD_TOOL, 2); Shot("vr-point", 1600, 1600, false);
        Reset(true); _hand.tool = HBMenu.T_FURNITURE; _hand.kind = 2; Settle(); Shot("vr-rooms", 1600, 1600, false);
        _hand.kind = 20; Settle(); Point(HBMenu.CMD_KIND, 20); Shot("vr-pieces-open", 1600, 1600, false); Point(HBMenu.CMD_KIND, 9 + HBMenu.LISTS); Point(HBMenu.CMD_KIND, 35 + HBMenu.LISTS); Point(HBMenu.CMD_KINDSTEP, 1); Point(HBMenu.CMD_ROW, 2);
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
