using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HouseBuilder;
using TMPro;
using UdonSharpEditor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// Makes the bar: its pictures (rendered from the same shapes the house is drawn with), its one mesh, its material.
public static class HouseBuilderBar
{
    const string Made = "Assets/HouseBuilder/Generated";
    const int CELL = 128, ACROSS = 8, DOWN = 13;

    /// Adds the bar to the scene. The caller copies the proxies to Udon afterwards, as for the other scripts.
    public static HBBar Make(HBHand hand, HBFlowView flow)
    {
        var bar = new GameObject("Bar").AddUdonSharpComponent<HBBar>();
        Fill(bar, hand, flow);
        return bar;
    }

    /// The small menu at a tapped thing. Call after Make: it shares the bar's material.
    public static HBTapMenu MakeTapMenu()
    {
        var tap = new GameObject("Tap menu").AddUdonSharpComponent<HBTapMenu>();
        FillTapMenu(tap);
        return tap;
    }

    public static void FillTapMenu(HBTapMenu tap)
    {
        var b = new Builder(Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF"));
        int[] pictures = { P_DOOR, P_WINDOW, P_FURNITURE, P_WALL, P_BUILD, P_MOVE, P_DRAW, P_TURN, P_LOOK, P_SAME, P_DELETE }; // by HBMenu.TAP_*
        if (pictures.Length != HBMenu.TAPS || HBTapMenu.LINE >= HBBar.ARRAY) throw new Exception("HBMenu.TAP_* and the pictures of the tap menu have drifted apart");
        for (int i = 0; i < HBMenu.TAPS; i++)
        {
            b.Begin(i, HBTapMenu.WIDE, HBTapMenu.HIGH, HBMenu.CMD_NONE, 0);
            string word = HBMenu.TapName(i);
            if (word.Length > 11) // two lines under a smaller picture
            {
                b.Picture(pictures[i], 0, 20, 42);
                b.Word(word, 0, -28, 19, 94, 4); b.Word(word, 0, -28, 21, 94, 3);
                continue;
            }
            b.Picture(pictures[i], 0, 14, 54);
            b.Word(word, 0, -34, b.Fit(word, 20, 94), 99, 4);   // desktop
            b.Word(word, 0, -35.5f, b.Fit(word, 25, 94), 99, 3); // VR: as large as the tile lets it
        }
        b.Line(HBTapMenu.LINE);
        tap.skin = Skin(tap.transform, "Tiles", b.Mesh("TapMenu"), AssetDatabase.LoadAssetAtPath<Material>(Made + "/Bar.mat"), 0);
        tap.skin.enabled = false;
    }

    /// Apart from Make so that a test can fill a plain component.
    public static void Fill(HBBar bar, HBHand hand, HBFlowView flow)
    {
        Directory.CreateDirectory(Made);
        var font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (font == null) throw new Exception("Run step 1 first: the text needs the TextMesh Pro resources.");
        var m = new Material(Shader.Find("House Builder/Bar")) { renderQueue = 4000 };
        m.SetTexture("_Pics", Pictures()); m.SetTexture("_Font", font.atlasTexture); m.SetFloat("_FontSpread", font.atlasPadding + 1);
        Save(m, Made + "/Bar.mat");
        var b = new Builder(font);
        Items(b);
        bar.hand = hand; bar.flow = flow;
        bar.cmds = b.cmds; bar.args = b.args; bar.halfW = b.halfW; bar.halfH = b.halfH; bar.glyphs = b.Glyphs();
        bar.skin = Skin(bar.transform, "Tiles", b.Mesh("BarTiles"), m, 0);
        bar.letters = Skin(bar.transform, "Letters", Letters(), m, 1); bar.letters.enabled = false;
        bar.lettersMesh = bar.letters.GetComponent<MeshFilter>();
    }

    static MeshRenderer Skin(Transform root, string name, Mesh mesh, Material m, int order)
    {
        var g = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        g.transform.SetParent(root, false);
        g.GetComponent<MeshFilter>().sharedMesh = mesh;
        var r = g.GetComponent<MeshRenderer>();
        r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.sortingOrder = order;
        r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.allowOcclusionWhenDynamic = false;
        return r;
    }

    static T Save<T>(T asset, string path) where T : UnityEngine.Object { AssetDatabase.DeleteAsset(path); AssetDatabase.CreateAsset(asset, path); return asset; }

    // ---------------------------------------------------------------- the items

    // pictures, by cell
    const int P_BUILD = 0, P_SLANT = 1, P_FLOOR = 2, P_HOLE = 3, P_DOOR = 4, P_DOORWAY = 5, P_WINDOW = 6, P_HIGH = 7, P_STAIRS = 8, P_DELETE = 9, P_HOUSE = 10, P_HOUSEITEM = 11 /* 12 of them */,
        P_ROOM = 23 /* 7 */, P_PIECE = 30 /* by HBSchema.FU_* */, P_FULL = P_PIECE + HBSchema.FURNITURE_TYPES, P_FREE = P_FULL + 1, P_BEFORE = P_FULL + 2, P_UNDO = P_FULL + 3, P_REDO = P_FULL + 4, P_DOWN = P_FULL + 5, P_UP = P_FULL + 6, P_ABOVE = P_FULL + 7, P_AWAY = P_FULL + 8,
        P_YES = P_FULL + 9, P_NO = P_FULL + 10, P_LESS = P_FULL + 11, P_MORE = P_FULL + 12, P_SAME = P_FULL + 13, P_TURN = P_FULL + 14, P_FURNITURE = P_FULL + 15, P_CHANGE = P_FULL + 16, P_MOVE = P_FULL + 17, P_LOOK = P_FULL + 18, P_WALL = P_FULL + 19, P_DRAW = P_FULL + 20,
        CELLS = P_FULL + 21; // no more than ACROSS x DOWN

    static readonly Color White = Color.white, Ink = new Color(0.02f, 0.03f, 0.04f, 1);

    static void Items(Builder b)
    {
        int[] toolPic = { P_CHANGE, P_BUILD, P_DOOR, P_WINDOW, P_FURNITURE, P_STAIRS, P_DELETE, P_HOUSE };
        for (int t = 0; t < HBMenu.TOOLS; t++)
        {
            b.Begin(HBBar.I_TOOL + t, 84, 84, HBMenu.CMD_TOOL, t);
            b.Picture(toolPic[t], 2, 10, 60);
            b.Word(HBMenu.ToolName(t), 0, -34.5f, 17.5f, 79);
            b.Key((t + 1).ToString(), -30, 30);
        }
        int item = HBBar.I_KIND;
        for (int t = 0; t < HBMenu.TOOLS; t++)
        {
            int n = HBMenu.Kinds(t);
            if (n < 2) continue;
            if (t == HBMenu.T_HOUSE) n++; // the angle of the beam, in VR
            for (int k = 0; k < n; k++, item++)
            {
                b.Begin(item, 90, 78, HBMenu.CMD_KIND, k);
                int set = t == HBMenu.T_FURNITURE ? HBMenu.SetOf(k) : -1, list = t == HBMenu.T_FURNITURE ? HBMenu.ListOf(k) : -1;
                int p = t == HBMenu.T_BUILD ? P_BUILD + k : t == HBMenu.T_DOOR ? P_DOOR + k : t == HBMenu.T_WINDOW ? P_WINDOW + k : t == HBMenu.T_HOUSE ? P_HOUSEITEM + k
                    : list >= 0 ? P_ROOM + list : set >= 0 ? P_ROOM + set : P_PIECE + HBMenu.PieceOf(k);
                bool who = t == HBMenu.T_HOUSE && k == HBMenu.H_WHO;
                bool two = who || b.Word(HBMenu.KindName(t, k), 0, -31.5f, 16, 86);
                if (who) { b.Word("Builds: only me", 0, -31.5f, 16, 86, 3); b.Word("Builds: everyone", 0, -31.5f, 16, 86, 4); }
                b.Picture(p, 0, two ? 16 : 11, two ? 44 : 55);
                if (set >= 0) b.Badge("ALL", 26, 28, new Color(0.8f, 0.32f, 0.02f, 1));
                if (list >= 0) b.Badge("NEXT", 21, 28, new Color(0.02f, 0.3f, 0.34f, 1));
                if (t == HBMenu.T_HOUSE && (k == HBMenu.H_FLOW || k == HBMenu.H_INSIDE || k == HBMenu.H_STUDS)) b.Lamp(34, 29, new Color(0.1f, 0.85f, 0.25f, 1));
                if (t == HBMenu.T_HOUSE && k == HBMenu.H_SERVICES) b.Lamp(34, 29, new Color(1, 0.45f, 0.02f, 1));
            }
        }
        if (item != HBBar.I_SLOT) throw new Exception("HBBar.I_* and HBMenu have drifted apart: kinds end at " + item);
        for (int i = 0; i <= HBMenu.SLOTS; i++)
        {
            b.Begin(HBBar.I_SLOT + i, 90, 78, HBMenu.CMD_SLOT, i);
            if (i == HBMenu.SLOTS) { b.Word("Before last change", 0, -31.5f, 16, 86); b.Picture(P_BEFORE, 0, 13, 46); continue; }
            b.Picture(P_FULL, 10, 10, 52, 3); b.Picture(P_FREE, 10, 10, 52, 4);
            b.Word((i + 1).ToString(), -31, 2, 30, 40);
            b.Word("Full", 0, -31.5f, 16, 84, 3); b.Word("Empty", 0, -31.5f, 16, 84, 4);
        }
        Side(b, HBBar.I_UNDO, "Undo", "U", P_UNDO, HBMenu.CMD_UNDO, 0);
        Side(b, HBBar.I_REDO, "Redo", "", P_REDO, HBMenu.CMD_REDO, 0);
        Side(b, HBBar.I_DOWN, "Down", "", P_DOWN, HBMenu.CMD_FLOOR, -1);
        Side(b, HBBar.I_UP, "Up", "", P_UP, HBMenu.CMD_FLOOR, 1);
        Side(b, HBBar.I_ABOVE, "Top view", "F", P_ABOVE, HBMenu.CMD_ABOVE, 0);
        Side(b, HBBar.I_AWAY, "Put away", "B", P_AWAY, HBMenu.CMD_AWAY, 0);
        Side(b, HBBar.I_SAME, "Same", "G", P_SAME, HBMenu.CMD_SAME, 0);
        Side(b, HBBar.I_TURN, "Turn", "T", P_TURN, HBMenu.CMD_TURN, 0);
        b.Begin(HBBar.I_EMPTY, 151, 72, HBMenu.CMD_EMPTY, 0);
        b.Picture(P_HOUSEITEM + HBMenu.H_EMPTY, 6, 11, 50); b.Word("Start empty", 0, -28, 17, 142); b.Key("0", -63, 24);
        b.Begin(HBBar.I_FLOOR, 100, 72, HBMenu.CMD_NONE, 0);
        b.Picture(P_UP, -4, 16, 20); b.Key("PgUp", 25, 16); b.Picture(P_DOWN, -4, -16, 20); b.Key("PgDn", 25, -16);
        for (int i = 0; i < HBBar.FLOORNOS; i++)
        {
            b.Begin(HBBar.I_FLOORNO + i, 72, 72, HBMenu.CMD_NONE, 0, 2);
            b.Word((i + 1).ToString(), -30, -4, 32, 40, 1); b.Word("Floor", -29, -26, 14.5f, 38, 1);
            b.Word((i + 1).ToString(), 0, -4, 36, 60, 2); b.Word("Floor", 0, -28, 15.5f, 60, 2);
        }
        b.Begin(HBBar.I_WAKE, 210, 48, HBMenu.CMD_AWAY, 0);
        b.Key("B", -80, 0, 26, 17); b.Word("Start building", 16, -6, 19, 160);
        Side(b, HBBar.I_ALLOW, "Allow", "K", P_YES, HBMenu.CMD_ALLOW, 0, 90, 70);
        Side(b, HBBar.I_REFUSE, "Refuse", "N", P_NO, HBMenu.CMD_REFUSE, 0, 90, 70);
        b.Begin(HBBar.I_ASK, 430, 70, HBMenu.CMD_NONE, 0);
        b.Word("This replaces the whole house.", 0, 7, 21, 410, 4); b.Word("This removes the whole floor.", 0, 7, 21, 410, 3);
        b.Word("Click again to do it. Change the tool to keep it.", 0, -19, 16, 410, 1); b.Word("Pull again to do it. Pull another tile to keep it.", 0, -19, 16, 410, 2);
        b.Begin(HBBar.I_ASKSLOT, 430, 70, HBMenu.CMD_NONE, 0);
        b.Word("There is a house in this slot already.", 0, 7, 21, 410); b.Word("Click again to replace it. Q or E: another slot.", 0, -19, 16, 410, 1); b.Word("Pull again to replace it.", 0, -19, 16, 410, 2);
        b.Begin(HBBar.I_ASKCOPY, 430, 70, HBMenu.CMD_NONE, 0);
        b.Word("There is no floor above this one yet.", 0, 7, 21, 410); b.Key("PgUp", -98, -14, 19, 13); b.Word("again: copy this one up.", 14, -19, 16, 300, 1); b.Word("Pull Up again to copy this one up.", 0, -19, 16, 410, 2);
        b.Begin(HBBar.I_OFFER, 520, 70, HBMenu.CMD_NONE, 0); b.Word("It replaces the house for everybody here.", -92, -19, 16, 480);
        b.Begin(HBBar.I_THIRD, 470, 50, HBMenu.CMD_NONE, 0);
        b.Key("F5", -206, 0, 26, 15); b.Word("goes back to first person. Building works here too.", 18, -5.5f, 17, 415);
        b.Begin(HBBar.I_ASLEEP, 400, 50, HBMenu.CMD_NONE, 0);
        b.Word("Keys asleep. Click or walk to wake them.", 0, -6, 18, 385);
        b.Begin(HBBar.I_PICK, 380, 50, HBMenu.CMD_NONE, 0);
        b.Word("Point at a tool and pull to start building", 0, -6, 18, 365);
        b.Begin(HBBar.I_LESS, 30, 78, HBMenu.CMD_KINDSTEP, -1); b.Picture(P_LESS, 0, -10, 24); b.Key("Q", 0, 18);
        b.Begin(HBBar.I_MORE, 30, 78, HBMenu.CMD_KINDSTEP, 1); b.Picture(P_MORE, 0, -10, 24); b.Key("E", 0, 18);
        b.halfW[HBBar.I_PANEL] = 165; // its plate is made while playing, to fit the text
        string[] rows = { "Rooms", "Pieces", "Sets" };
        for (int i = 0; i < 3; i++)
        {
            b.Begin(HBBar.I_TABD + i, 72, 24, HBMenu.CMD_ROW, i, 0, 8); b.Word(rows[i], 0, -5, 15, 66); if (i == 1) b.Key("4", -49, 0);
            b.Begin(HBBar.I_TABV + i, 130, 66, HBMenu.CMD_ROW, i); b.Word(rows[i], 0, -8, 24, 120);
        }
    }

    static void Side(Builder b, int item, string word, string key, int picture, int cmd, int arg, float w = 72, float h = 72)
    {
        b.Begin(item, w, h, cmd, arg);
        b.Picture(picture, key.Length > 0 ? 5 : 0, 9, 42);
        b.Word(word, 0, h * -0.5f + 8.5f, 15.5f, w - 5);
        if (key.Length > 0) b.Key(key, w * -0.5f + 12, h * 0.5f - 12);
    }

    // ---------------------------------------------------------------- the mesh

    class Builder
    {
        readonly List<Vector3> _v = new List<Vector3>(); readonly List<Color> _c = new List<Color>();
        readonly List<Vector2> _uv = new List<Vector2>(), _item = new List<Vector2>(), _half = new List<Vector2>();
        public int[] cmds = new int[HBBar.ITEMS], args = new int[HBBar.ITEMS];
        public float[] halfW = new float[HBBar.ITEMS], halfH = new float[HBBar.ITEMS];
        readonly float[] _glyphs;
        int _now;

        public Builder(TMP_FontAsset font)
        {
            float em = font.faceInfo.pointSize, pad = font.atlasPadding, w = font.atlasWidth, h = font.atlasHeight;
            _glyphs = new float[95 * 9];
            for (int i = 0; i < 95; i++)
            {
                if (!font.characterLookupTable.TryGetValue((uint)(i + 32), out var ch)) throw new Exception("The font has no letter " + (char)(i + 32));
                var m = ch.glyph.metrics; var r = ch.glyph.glyphRect;
                float[] g = { m.horizontalAdvance / em, (m.horizontalBearingX - pad) / em, (m.horizontalBearingY - m.height - pad) / em, (m.horizontalBearingX + m.width + pad) / em, (m.horizontalBearingY + pad) / em,
                    (r.x - pad) / w, (r.y - pad) / h, (r.x + r.width + pad) / w, (r.y + r.height + pad) / h };
                Array.Copy(g, 0, _glyphs, i * 9, 9);
            }
        }

        public float[] Glyphs() { return _glyphs; }

        public void Begin(int item, float w, float h, int cmd, int arg, int when = 0, float edge = 10) // edge: room for the shadow
        {
            _now = item; cmds[item] = cmd; args[item] = arg; halfW[item] = w / 2; halfH[item] = h / 2;
            Quad(0, 0, w / 2 + edge, h / 2 + edge, 0, new Rect(-w / 2 - edge, -h / 2 - edge, w + 2 * edge, h + 2 * edge), White, when, new Vector2(w / 2, h / 2));
        }

        /// From the middle of the tiles to _Tip, wherever that is.
        public void Line(int item) { _now = item; Quad(0, 0, 1.4f, 0.5f, 4, new Rect(0, 0, 1, 1), White, 0, Vector2.zero); }

        void Quad(float x, float y, float hw, float hh, int part, Rect uv, Color c, int when, Vector2 half)
        {
            for (int i = 0; i < 4; i++)
            {
                bool r = i > 1, t = i == 1 || i == 2;
                _v.Add(new Vector3(x + (r ? hw : -hw), y + (t ? hh : -hh), part)); _c.Add(c);
                _uv.Add(new Vector2(r ? uv.xMax : uv.xMin, t ? uv.yMax : uv.yMin)); _item.Add(new Vector2(_now, when)); _half.Add(half);
            }
        }

        public void Picture(int cell, float x, float y, float size, int when = 0)
        {
            float u = (cell % ACROSS) / (float)ACROSS, v = (cell / ACROSS) / (float)DOWN;
            Quad(x, y, size / 2, size / 2, 1, new Rect(u, v, 1f / ACROSS, 1f / DOWN), White, when, Vector2.zero);
        }

        float Width(string s, float size) { return s.Sum(ch => _glyphs[(ch - 32) * 9]) * size; }

        /// The largest size up to `size` at which s is no wider than `wide`.
        public float Fit(string s, float size, float wide) { return Mathf.Min(size, wide / Width(s, 1)); }

        /// Centred on x, baseline at y. Shrinks a little to fit, else breaks into two lines. True when it did.
        public bool Word(string s, float x, float y, float size, float wide, int when = 0) { return Word(s, x, y, size, wide, when, White); }

        bool Word(string s, float x, float y, float size, float wide, int when, Color c)
        {
            float w = Width(s, size), least = size * 0.88f;
            if (w * 0.88f > wide)
            {
                int best = -1;
                for (int i = 0; i < s.Length; i++) if (s[i] == ' ' && (best < 0 || Math.Abs(i - s.Length / 2f) < Math.Abs(best - s.Length / 2f))) best = i;
                if (best < 0) throw new Exception("Too long for its tile: " + s);
                string one = s.Substring(0, best), two = s.Substring(best + 1);
                Line(one, x, y + 10.5f, Mathf.Min(least, least * wide / Width(one, least)), when, c);
                Line(two, x, y + 10.5f - least * 1.02f, Mathf.Min(least, least * wide / Width(two, least)), when, c);
                return true;
            }
            Line(s, x, y, w > wide ? size * wide / w : size, when, c);
            return false;
        }

        void Line(string s, float x, float y, float size, int when, Color c)
        {
            x -= Width(s, size) / 2;
            foreach (char ch in s)
            {
                int g = (ch - 32) * 9;
                float l = x + _glyphs[g + 1] * size, b = y + _glyphs[g + 2] * size, r = x + _glyphs[g + 3] * size, t = y + _glyphs[g + 4] * size;
                if (ch != ' ') Quad((l + r) / 2, (b + t) / 2, (r - l) / 2, (t - b) / 2, 2, Rect.MinMaxRect(_glyphs[g + 5], _glyphs[g + 6], _glyphs[g + 7], _glyphs[g + 8]), c, when, Vector2.zero);
                x += _glyphs[g] * size;
            }
        }

        void Chip(float x, float y, float hw, float hh, Color c, int when) { Quad(x, y, hw + 1, hh + 1, 3, new Rect(-hw - 1, -hh - 1, 2 * hw + 2, 2 * hh + 2), c, when, new Vector2(hw, hh)); }

        /// A key as on a keyboard, desktop only.
        public void Key(string s, float x, float y, float high = 18, float size = 13.5f)
        {
            float hw = Mathf.Max(high / 2, Width(s, size) / 2 + 4);
            Chip(x, y - 1.5f, hw, high / 2, new Color(0.25f, 0.29f, 0.33f, 1), 1);
            Chip(x, y, hw, high / 2, new Color(0.86f, 0.9f, 0.93f, 1), 1);
            Word(s, x, y - size * 0.35f, size, 99, 1, Ink);
        }

        public void Badge(string s, float x, float y, Color c) { Chip(x, y, Width(s, 11.5f) / 2 + 4, 7.5f, c, 0); Word(s, x, y - 4, 11.5f, 99, 0, White); }

        public void Lamp(float x, float y, Color c) { Chip(x, y, 6.5f, 6.5f, Ink, 3); Chip(x, y, 5, 5, c, 3); }

        public Mesh Mesh(string name)
        {
            var m = new Mesh { name = name };
            m.SetVertices(_v); m.SetColors(_c); m.SetUVs(0, _uv); m.SetUVs(1, _item); m.SetUVs(2, _half);
            m.SetTriangles(Quads(_v.Count / 4), 0);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 1000000); // the shader decides where it is, so it must never be culled
            Debug.Log("House Builder: bar mesh, " + _v.Count / 4 + " quads");
            return Save(m, Made + "/" + name + ".asset");
        }
    }

    static int[] Quads(int n) { return Enumerable.Range(0, n).SelectMany(i => new[] { i * 4, i * 4 + 1, i * 4 + 2, i * 4, i * 4 + 2, i * 4 + 3 }).ToArray(); }

    /// Letters that change while playing: first those of the panel, then those of the offer.
    static Mesh Letters()
    {
        int n = HBBar.PANEL_LETTERS + HBBar.OFFER_LETTERS;
        var m = new Mesh { name = "BarLetters" };
        m.SetVertices(Enumerable.Repeat(new Vector3(0, 0, 2), n * 4).ToList()); m.SetColors(Enumerable.Repeat(White, n * 4).ToList());
        m.SetUVs(0, new List<Vector2>(new Vector2[n * 4])); m.SetUVs(2, new List<Vector2>(new Vector2[n * 4]));
        m.SetUVs(1, Enumerable.Range(0, n * 4).Select(i => new Vector2(i < HBBar.PANEL_LETTERS * 4 ? HBBar.I_PANEL : HBBar.I_OFFER, 0)).ToList());
        m.SetTriangles(Quads(n), 0);
        m.bounds = new Bounds(Vector3.zero, Vector3.one * 1000000);
        m.MarkDynamic();
        return Save(m, Made + "/BarLetters.asset");
    }

    // ---------------------------------------------------------------- the pictures

    static Texture2D Pictures()
    {
        if (CELLS > ACROSS * DOWN) throw new Exception("The sheet of pictures is too small: " + CELLS + " cells");
        var sheet = new Color[CELL * ACROSS * CELL * DOWN];
        using (var draw = new Drawer())
            for (int i = 0; i < CELLS; i++)
            {
                draw.Clear();
                Picture(draw, i);
                Color[] cell = draw.Finish();
                for (int y = 0; y < CELL; y++) Array.Copy(cell, y * CELL, sheet, ((i / ACROSS) * CELL + y) * CELL * ACROSS + (i % ACROSS) * CELL, CELL);
            }
        var t = new Texture2D(CELL * ACROSS, CELL * DOWN, TextureFormat.RGBA32, false);
        t.SetPixels(sheet);
        string path = Made + "/BarPictures.png";
        File.WriteAllBytes(path, t.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var im = (TextureImporter)AssetImporter.GetAtPath(path);
        im.npotScale = TextureImporterNPOTScale.None; im.alphaIsTransparency = true; im.mipmapEnabled = true; im.wrapMode = TextureWrapMode.Clamp;
        im.filterMode = FilterMode.Trilinear; im.anisoLevel = 4; im.mipMapBias = -0.6f; im.maxTextureSize = 2048; im.textureCompression = TextureImporterCompression.CompressedHQ;
        im.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = 2048, format = TextureImporterFormat.ASTC_5x5 });
        im.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Color Hex(int rgb) { return new Color((rgb >> 16) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f); }

    static readonly Color Wall = Hex(0xF4EFE4), Wall2 = Hex(0xDCE7EA), Wood = Hex(0xC9985F), Stud = Hex(0xE3C48F), Red = Hex(0xE5533D), Green = Hex(0x43C06B), Teal = Hex(0x35C3C1), Blue = Hex(0x3E8EF0),
        Yellow = Hex(0xFFC93C), Grass = Hex(0x7DBB62), Dark = Hex(0x26313B), Roof = Hex(0xD0503C), Pale = Hex(0xF4F7F9), Grey = Hex(0x9AA9B4), Sky = Hex(0x6DB9DA);

    static void Picture(Drawer d, int i)
    {
        if (i >= P_PIECE && i < P_PIECE + HBSchema.FURNITURE_TYPES) { d.Piece(i - P_PIECE, 0, 0, 0); if (i - P_PIECE == HBSchema.FU_RUG) d.pitch = 45; return; }
        if (i >= P_ROOM && i < P_ROOM + HBMenu.SETS) { RoomPicture(d, i - P_ROOM); return; }
        switch (i)
        {
            case P_BUILD: Shell(d, 0, 1300, Teal, 420); break;
            case P_SLANT:
                d.Box(Grey, -1800, -1800, -160, 1800, 1800, -20);
                for (int x = 0; x < 4; x++) for (int y = 0; y < 4; y++) d.Box((x + y) % 2 == 0 ? Hex(0xC3CDD4) : Hex(0x7F8E99), -1800 + x * 900, -1800 + y * 900, -20, -900 + x * 900, -900 + y * 900, 0);
                d.Beam(Wall, -1500, -1500, 0, 1500, 1500, 1000, 200);
                break;
            case P_FLOOR: Planks(d, -1800, -1800, 1800, 1800, 0); break;
            case P_HOLE:
                Planks(d, -1800, -1800, 1800, -800, 0); Planks(d, -1800, 800, 1800, 1800, 0); Planks(d, -1800, -800, -800, 800, 0); Planks(d, 800, -800, 1800, 800, 0);
                d.Box(Dark, -800, -800, -300, 800, 800, -180);
                break;
            case P_DOOR: d.Opening(HBSchema.OP_ENTRY, 900, 2030, 0); WallRound(d, 900, 0, 2030, 1050, 2450); break;
            case P_DOORWAY: d.Opening(HBSchema.OP_PASSAGE, 1300, 2030, 0); WallRound(d, 1300, 0, 2030, 1250, 2500); break;
            case P_WINDOW: d.Opening(HBSchema.OP_WINDOW, 1500, 1200, 800); WallRound(d, 1500, 800, 2000, 1250, 2500); break;
            case P_HIGH: d.Opening(HBSchema.OP_WINDOW, 1500, 600, 1650); WallRound(d, 1500, 1650, 2250, 1250, 2600); break;
            case P_STAIRS:
                for (int s = 0; s < 6; s++) { d.Box(Pale, 540 - s * 360, -600, 0, 900 - s * 360, 600, s * 280 + 230); d.Box(Wood, 540 - s * 360, -640, s * 280 + 230, 940 - s * 360, 640, s * 280 + 290); }
                break;
            case P_DELETE: // a bin
                d.Flat(RBox(0, -0.18f, 0.44f, 0.56f, 0.1f), Pale); d.Flat(RBox(0, 0.68f, 0.2f, 0.09f, 0.06f), Pale); d.Flat(RBox(0, 0.52f, 0.62f, 0.09f, 0.08f), Pale);
                for (int k = -1; k <= 1; k++) d.Bare(Seg(k * 0.22f, 0.12f, k * 0.2f, -0.5f, 0.05f), Red);
                break;
            case P_HOUSE: House(d); break;
            case P_HOUSEITEM + HBMenu.H_FLOW: d.Flat(p => p.magnitude - 0.82f, p => Taiji(p / 0.8f)); break;
            case P_HOUSEITEM + HBMenu.H_INSIDE: Frame(d); d.Box(Wall, -70, 100, 0, 90, 1500, 2400); d.Rod(Red, 60, -900, 0, 60, -900, 1500, 110); d.Rod(Blue, 60, -1200, 0, 60, -1200, 1500, 110); d.Rod(Yellow, 60, -300, 0, 60, -300, 2400, 90); break;
            case P_HOUSEITEM + HBMenu.H_STUDS: Frame(d); break;
            case P_HOUSEITEM + HBMenu.H_COPYUP: Shell(d, 0, 1000, Wall, 300); Shell(d, 2600, 1000, Wall, 300); d.Flat(Arrow(0.66f, -0.5f, 0.66f, 0.6f), Green); break;
            case P_HOUSEITEM + HBMenu.H_SERVICES: // pipes and a flash
                Pipes(d); d.Flat(Poly(-0.42f, 0.95f, -0.92f, 0.16f, -0.56f, 0.16f, -0.7f, -0.45f, -0.06f, 0.4f, -0.44f, 0.4f), Yellow);
                break;
            case P_HOUSEITEM + HBMenu.H_WHO: // two people
                d.Flat(p => Mathf.Min((p - new Vector2(0.38f, 0.42f)).magnitude - 0.25f, Mathf.Max((p - new Vector2(0.38f, -0.42f)).magnitude - 0.48f, -0.55f - p.y)), Grey);
                d.Flat(p => Mathf.Min((p - new Vector2(-0.22f, 0.3f)).magnitude - 0.31f, Mathf.Max((p - new Vector2(-0.22f, -0.7f)).magnitude - 0.6f, -0.78f - p.y)), Pale);
                break;
            case P_HOUSEITEM + HBMenu.H_SAVE: // a disk
                d.Flat(RBox(0, 0, 0.72f, 0.72f, 0.12f), Blue); d.Bare(RBox(0.04f, 0.46f, 0.34f, 0.25f, 0.03f), Pale); d.Bare(RBox(0.2f, 0.46f, 0.08f, 0.17f, 0.02f), Blue); d.Bare(RBox(0, -0.3f, 0.5f, 0.34f, 0.04f), Pale);
                d.Bare(Seg(-0.32f, -0.2f, 0.32f, -0.2f, 0.035f), Grey); d.Bare(Seg(-0.32f, -0.4f, 0.32f, -0.4f, 0.035f), Grey);
                break;
            case P_HOUSEITEM + HBMenu.H_LOAD: // a folder with an arrow out of it
                d.Flat(RBox(-0.36f, 0.3f, 0.36f, 0.18f, 0.08f), Hex(0xE0A021)); d.Flat(RBox(0, -0.12f, 0.76f, 0.48f, 0.1f), Yellow); d.Flat(Arrow(0, -0.42f, 0, 0.8f), Pale);
                break;
            case P_HOUSEITEM + HBMenu.H_EXAMPLE: House(d); d.Flat(Star(0.52f, 0.5f, 0.42f), Yellow); break;
            case P_HOUSEITEM + HBMenu.H_REMOVE: Shell(d, 0, 1100, Wall, 300); Cross(d, 0.42f, -0.4f, 0.32f); break;
            case P_HOUSEITEM + HBMenu.H_EMPTY:
                d.Box(Grass, -1800, -1800, -200, 1800, 1800, 0);
                foreach (int x in new[] { -1500, 1500 }) foreach (int y in new[] { -1500, 1500 }) { d.Box(Wood, x - 80, y - 80, 0, x + 80, y + 80, 700); d.Box(Red, x - 90, y - 90, 450, x + 90, y + 90, 720); }
                break;
            case P_HOUSEITEM + HBMenu.H_BEAM:
                d.Flat(RBox(-0.55f, -0.5f, 0.2f, 0.3f, 0.12f), Pale); d.Flat(Seg(-0.4f, -0.3f, 0.75f, -0.3f, 0.05f), Grey); d.Flat(Seg(-0.4f, -0.3f, 0.55f, 0.62f, 0.07f), Teal); d.Flat(Arc(-0.4f, -0.3f, 0.75f, 0, 44, 0.05f), Yellow);
                break;
            case P_FULL: House(d); break;
            case P_FREE:
                for (int s = -1; s <= 1; s++)
                {
                    float o = s * 0.44f;
                    d.Bare(Seg(o - 0.12f, 0.68f, o + 0.12f, 0.68f, 0.045f), Grey); d.Bare(Seg(o - 0.12f, -0.68f, o + 0.12f, -0.68f, 0.045f), Grey);
                    d.Bare(Seg(0.68f, o - 0.12f, 0.68f, o + 0.12f, 0.045f), Grey); d.Bare(Seg(-0.68f, o - 0.12f, -0.68f, o + 0.12f, 0.045f), Grey);
                }
                break;
            case P_BEFORE: // a clock running back
                d.Flat(Arc(0, 0, 0.68f, -120, 150, 0.09f), Pale); d.Flat(Poly(-0.9f, 0.6f, -0.24f, 0.6f, -0.66f, 0.05f), Pale); d.Bare(Seg(0, 0, 0, 0.36f, 0.07f), Pale); d.Bare(Seg(0, 0, 0.26f, -0.12f, 0.07f), Pale);
                break;
            case P_UNDO: Bend(d, 1); break;
            case P_REDO: Bend(d, -1); break;
            case P_DOWN: d.Flat(Arrow(0, 0.75f, 0, -0.75f), Pale); break;
            case P_UP: d.Flat(Arrow(0, -0.75f, 0, 0.75f), Pale); break;
            case P_ABOVE: // an eye above a plan
                d.Flat(p => Mathf.Max(new Vector2(p.x, p.y + 0.35f).magnitude - 0.98f, new Vector2(p.x, p.y - 0.75f).magnitude - 0.98f), Pale); d.Bare(p => (p - new Vector2(0, 0.2f)).magnitude - 0.33f, Blue); d.Bare(p => (p - new Vector2(0, 0.2f)).magnitude - 0.16f, Dark);
                d.Flat(Seg(-0.6f, -0.62f, 0.6f, -0.62f, 0.09f), Teal);
                break;
            case P_AWAY: d.Flat(Seg(-0.6f, -0.68f, 0.6f, -0.68f, 0.09f), Pale); d.Flat(Arrow(0, 0.72f, 0, -0.4f), Pale); break;
            case P_YES: d.Flat(p => Mathf.Min(Seg(-0.6f, -0.05f, -0.16f, -0.5f, 0.15f)(p), Seg(-0.16f, -0.5f, 0.64f, 0.5f, 0.15f)(p)), Green); break;
            case P_NO: Cross(d, 0, 0, 0.55f); break;
            case P_LESS: d.Bare(p => Mathf.Min(Seg(0.3f, 0.6f, -0.3f, 0, 0.13f)(p), Seg(-0.3f, 0, 0.3f, -0.6f, 0.13f)(p)), Pale); break;
            case P_MORE: d.Bare(p => Mathf.Min(Seg(-0.3f, 0.6f, 0.3f, 0, 0.13f)(p), Seg(0.3f, 0, -0.3f, -0.6f, 0.13f)(p)), Pale); break;
            case P_SAME: d.Flat(RBox(-0.2f, 0.2f, 0.5f, 0.5f, 0.1f), Grey); d.Flat(RBox(0.22f, -0.22f, 0.5f, 0.5f, 0.1f), Pale); d.Bare(Seg(-0.02f, -0.22f, 0.46f, -0.22f, 0.07f), Teal); d.Bare(Seg(0.22f, -0.46f, 0.22f, 0.02f, 0.07f), Teal); break;
            case P_TURN: d.Flat(p => Mathf.Min(Arc(0, 0, 0.6f, 75, 350, 0.1f)(p), Poly(0.62f, 0.62f, 0.1f, 0.95f, 0.1f, 0.25f)(p)), Pale); break;
            case P_FURNITURE: d.Piece(HBSchema.FU_SOFA, 0, 0, 0); break;
            case P_CHANGE: // a pointer on a thing that is there
                d.Flat(RBox(-0.18f, 0.2f, 0.62f, 0.62f, 0.12f), Teal);
                d.Flat(Poly(0.02f, 0.3f, 0.02f, -0.82f, 0.29f, -0.56f, 0.45f, -0.92f, 0.66f, -0.82f, 0.5f, -0.48f, 0.86f, -0.46f), Pale);
                break;
            case P_MOVE: // four ways
                d.Flat(p => { p = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)); if (p.y > p.x) p = new Vector2(p.y, p.x); return Mathf.Min(Seg(0, 0, 0.6f, 0, 0.09f)(p), Poly(0.9f, 0, 0.56f, 0.28f, 0.56f, -0.28f)(p)); }, Pale);
                break;
            case P_LOOK: // a palette
                d.Flat(p => Mathf.Max(new Vector2(p.x, p.y * 1.18f).magnitude - 0.88f, 0.24f - (p - new Vector2(0.34f, -0.36f)).magnitude), Hex(0xE8D3B0));
                d.Bare(p => (p - new Vector2(-0.48f, 0.02f)).magnitude - 0.17f, Red); d.Bare(p => (p - new Vector2(-0.18f, 0.42f)).magnitude - 0.17f, Yellow); d.Bare(p => (p - new Vector2(0.28f, 0.4f)).magnitude - 0.17f, Green); d.Bare(p => (p - new Vector2(-0.22f, -0.4f)).magnitude - 0.17f, Blue);
                break;
            case P_WALL: d.Box(Wood, -900, -1500, -100, 900, 1500, 0); d.Box(Wall, -110, -1500, 0, 110, 1500, 1500); break;
            case P_DRAW: // a pencil that starts at a wall
                d.Flat(RBox(-0.74f, 0, 0.13f, 0.86f, 0.05f), Wall); d.Flat(Seg(-0.6f, -0.62f, 0.2f, -0.62f, 0.09f), Teal);
                d.Flat(Poly(-0.02f, -0.5f, 0.12f, -0.12f, 0.66f, 0.74f, 0.92f, 0.58f, 0.36f, -0.28f), Yellow); d.Bare(Poly(0, -0.48f, 0.08f, -0.28f, 0.17f, -0.33f), Dark);
                break;
        }
    }

    /// An open room seen from above: walls round a wooden floor, the two in front cut low.
    static void Shell(Drawer d, int z, int high, Color front, int low)
    {
        const int R = 1700, T = 220;
        Planks(d, -R, -R, R, R, z);
        d.Box(Wall, -R, -R, z, -R + T, R, z + high); d.Box(Wall2, -R + T, R - T, z, R, R, z + high);
        d.Box(front, R - T, -R, z, R, R - T, z + low); d.Box(front, -R + T, -R, z, R - T, -R + T, z + low);
    }

    static void Planks(Drawer d, int x0, int y0, int x1, int y1, int z)
    {
        d.Box(Hex(0x8A6540), x0, y0, z - 190, x1, y1, z - 20);
        for (int y = y0; y < y1; y += 400) d.Box((y - y0) / 400 % 2 == 0 ? Wood : Hex(0xB98750), x0, y, z - 20, x1, Mathf.Min(y1, y + 400), z);
    }

    static void WallRound(Drawer d, int w, int low, int high, int half, int top)
    {
        d.Box(Wall2, -90, -half, 0, 90, -w / 2 - 20, top); d.Box(Wall2, -90, w / 2 + 20, 0, 90, half, top);
        d.Box(Wall2, -90, -w / 2 - 20, high + 40, 90, w / 2 + 20, top);
        if (low > 0) d.Box(Wall2, -90, -w / 2 - 20, 0, 90, w / 2 + 20, low);
    }

    static void Frame(Drawer d)
    {
        d.Box(Stud, -70, -1500, 0, 70, 1500, 110); d.Box(Stud, -70, -1500, 2290, 70, 1500, 2400);
        for (int k = 0; k < 6; k++) d.Box(Stud, -70, -1500 + k * 578, 110, 70, -1390 + k * 578, 2290);
    }

    static void House(Drawer d)
    {
        d.Box(Wall, -1500, -1700, 0, 1300, 1700, 1900);
        d.Prism(Roof, -1800, -2000, 1900, 1600, 2000, 3500);
        d.Box(Red, 1290, -350, 0, 1340, 450, 1450); d.Box(Sky, 1290, 750, 750, 1340, 1400, 1400); d.Box(Sky, 1290, -1350, 750, 1340, -700, 1400); d.Box(Sky, -800, -1740, 750, 500, -1690, 1400);
        d.Box(Hex(0x9C5A45), -900, 700, 2600, -500, 1100, 3900);
    }

    static void Pipes(Drawer d)
    {
        Color joint = Hex(0xCBD5DB);
        d.Rod(Blue, 0, -1300, 500, 0, 300, 500, 330); d.Rod(Blue, 0, 300, 500, 0, 300, 2100, 330); d.Box(joint, -230, 70, 270, 230, 530, 730);
        d.Rod(Red, 0, -1300, 1300, 0, -500, 1300, 330); d.Rod(Red, 0, -500, 1300, 0, -500, 2100, 330); d.Box(joint, -230, -730, 1070, 230, -270, 1530);
        d.Flat(p => { Vector2 q = p - new Vector2(0.55f, -0.42f); return q.y > 0.12f ? Mathf.Abs(q.x) * 0.86f + (q.y - 0.12f) * 0.5f - 0.235f : q.magnitude - 0.3f; }, Hex(0x7CC8F5));
    }

    static void RoomPicture(Drawer d, int room)
    {
        // the corner of a room with what makes it that room. Back walls at -x and +y
        int R = room == 0 ? 1400 : room == 6 ? 1150 : room == 1 ? 1100 : 1350, H = room == 2 || room == 3 || room == 5 || room == 6 ? 1450 : 1050;
        int[] paint = { 0xCFC6E6, 0xBFE3E8, 0xF3E3B5, 0xC9E2C4, 0xF2CDB8, 0xC6D6EC, 0xDADFE2 };
        d.Box(room == 1 ? Hex(0xBFD9DF) : room == 2 || room == 6 ? Hex(0xD9D6CC) : Wood, -R, -R, -140, R, R, 0);
        d.Box(Hex(paint[room]), -R - 130, -R, -140, -R, R + 130, H); d.Box(Hex(paint[room]), -R, R, -140, R, R + 130, H);
        if (room == 0) { d.Piece(HBSchema.FU_BED, -R + 1030, -200, 0); d.Piece(HBSchema.FU_NIGHTSTAND, -R + 220, 1000, 0); }
        if (room == 1) { d.Piece(HBSchema.FU_TOILET, -R + 360, -600, 0); d.Piece(HBSchema.FU_BATH, -250, R - 390, 90); }
        if (room == 2) { d.Piece(HBSchema.FU_STOVE, -R + 330, -300, 0); d.Piece(HBSchema.FU_FRIDGE, -R + 380, 900, 0); d.Piece(HBSchema.FU_SINK, -R + 290, -1080, 0); }
        if (room == 3) { d.Piece(HBSchema.FU_SOFA, -R + 460, -100, 0); d.Piece(HBSchema.FU_COFFEE_TABLE, 350, -100, 0); d.Piece(HBSchema.FU_LAMP, -R + 250, 1220, 0); }
        if (room == 4) d.Piece(HBSchema.FU_TABLE, -50, 0, 0);
        if (room == 5) { d.Piece(HBSchema.FU_DESK, 100, R - 370, 90); d.Piece(HBSchema.FU_BOOKSHELF, -R + 170, -450, 0); }
        if (room == 6) { d.Piece(HBSchema.FU_WASHER, -R + 360, -750, 0); d.Piece(HBSchema.FU_DRYER, -R + 360, -20, 0); d.Piece(HBSchema.FU_WATER_HEATER, -R + 300, 800, 0); }
    }

    static void Bend(Drawer d, int side)
    {
        d.Flat(p => { p.x *= side; return Mathf.Min(Mathf.Min(Seg(-0.5f, 0.28f, 0.2f, 0.28f, 0.11f)(p), Arc(0.2f, -0.12f, 0.4f, -90, 90, 0.11f)(p)), Mathf.Min(Seg(-0.2f, -0.52f, 0.2f, -0.52f, 0.11f)(p), Poly(-0.85f, 0.28f, -0.3f, 0.75f, -0.3f, -0.19f)(p))); }, Pale);
    }

    static void Cross(Drawer d, float x, float y, float r) { d.Flat(p => Mathf.Min(Seg(x - r, y - r, x + r, y + r, 0.15f)(p), Seg(x - r, y + r, x + r, y - r, 0.15f)(p)), Red); }

    static Color Taiji(Vector2 p)
    {
        Vector2 up = p - new Vector2(0, 0.5f), low = p + new Vector2(0, 0.5f);
        bool white = up.magnitude < 0.5f || (p.x < 0 && low.magnitude >= 0.5f);
        if (up.magnitude < 0.16f) white = false; else if (low.magnitude < 0.16f) white = true;
        return p.magnitude > 1 || white ? Pale : Dark;
    }

    // distances to flat shapes; the picture runs from -1 to 1, y up
    static Func<Vector2, float> RBox(float x, float y, float hx, float hy, float r) { return p => { var q = new Vector2(Mathf.Abs(p.x - x) - hx + r, Mathf.Abs(p.y - y) - hy + r); return new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - r; }; }
    static Func<Vector2, float> Seg(float x0, float y0, float x1, float y1, float r) { var a = new Vector2(x0, y0); var b = new Vector2(x1, y1) - a; return p => (p - a - b * Mathf.Clamp01(Vector2.Dot(p - a, b) / b.sqrMagnitude)).magnitude - r; }
    static Func<Vector2, float> Arc(float x, float y, float r, float from, float to, float w)
    {
        return p =>
        {
            Vector2 q = p - new Vector2(x, y);
            float a = Mathf.Repeat(Mathf.Atan2(q.y, q.x) * Mathf.Rad2Deg - from, 360);
            if (a <= to - from) return Mathf.Abs(q.magnitude - r) - w;
            Vector2 e = r * new Vector2(Mathf.Cos(from * Mathf.Deg2Rad), Mathf.Sin(from * Mathf.Deg2Rad)), f = r * new Vector2(Mathf.Cos(to * Mathf.Deg2Rad), Mathf.Sin(to * Mathf.Deg2Rad));
            return Mathf.Min((q - e).magnitude, (q - f).magnitude) - w;
        };
    }
    static Func<Vector2, float> Poly(params float[] v)
    {
        int n = v.Length / 2;
        return p =>
        {
            float d = 99; bool inside = false;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                Vector2 a = new Vector2(v[2 * i], v[2 * i + 1]), b = new Vector2(v[2 * j], v[2 * j + 1]);
                d = Mathf.Min(d, Seg(a.x, a.y, b.x, b.y, 0)(p));
                if (a.y > p.y != b.y > p.y && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return (inside ? -d : d) - 0.03f;
        };
    }
    static Func<Vector2, float> Star(float x, float y, float r) { return Poly(Enumerable.Range(0, 10).SelectMany(i => { float a = Mathf.PI / 2 + i * Mathf.PI / 5, k = i % 2 == 0 ? r : r * 0.45f; return new[] { x + k * Mathf.Cos(a), y + k * Mathf.Sin(a) }; }).ToArray()); }
    static Func<Vector2, float> Arrow(float x0, float y0, float x1, float y1)
    {
        Vector2 a = new Vector2(x0, y0), b = new Vector2(x1, y1), u = (b - a).normalized, s = new Vector2(-u.y, u.x), n = b - u * 0.46f, l = n + s * 0.42f, r = n - s * 0.42f;
        return p => Mathf.Min(Seg(a.x, a.y, n.x, n.y, 0.12f)(p), Poly(b.x, b.y, l.x, l.y, r.x, r.y)(p));
    }

    /// Renders solids with the graphics card and flat shapes by arithmetic, into one cell.
    class Drawer : IDisposable
    {
        const int BIG = CELL * 6;
        readonly RenderTexture _rt = new RenderTexture(BIG, BIG, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        readonly Texture2D _read = new Texture2D(BIG, BIG, TextureFormat.RGBA32, false);
        readonly Material _m = new Material(Shader.Find("Hidden/House Builder/Picture"));
        readonly Mesh[] _shapes;
        readonly List<(Mesh mesh, Matrix4x4 at, Color c, bool glow)> _solids = new List<(Mesh, Matrix4x4, Color, bool)>();
        readonly List<(Func<Vector2, float> d, Func<Vector2, Color> c, bool rim)> _flats = new List<(Func<Vector2, float>, Func<Vector2, Color>, bool)>();
        public float pitch, yaw;

        public Drawer()
        {
            Mesh Of(PrimitiveType t) { var g = GameObject.CreatePrimitive(t); var m = g.GetComponent<MeshFilter>().sharedMesh; UnityEngine.Object.DestroyImmediate(g); return m; }
            _shapes = new[] { Of(PrimitiveType.Cube), Of(PrimitiveType.Cylinder), Of(PrimitiveType.Sphere), Lathe(), Wedge() };
        }

        public void Dispose() { UnityEngine.Object.DestroyImmediate(_rt); UnityEngine.Object.DestroyImmediate(_read); UnityEngine.Object.DestroyImmediate(_m); UnityEngine.Object.DestroyImmediate(_shapes[3]); UnityEngine.Object.DestroyImmediate(_shapes[4]); }

        public void Clear() { _solids.Clear(); _flats.Clear(); pitch = 27; yaw = 38; }

        static Mesh Lathe() // cone cut off at the top, 1 x 1 x 1
        {
            var v = new List<Vector3>(); const int N = 24;
            Vector3 P(float r, float t, float y) { return new Vector3(r * Mathf.Cos(t), y, r * Mathf.Sin(t)); }
            for (int i = 0; i < N; i++)
            {
                float a = i * 2 * Mathf.PI / N, b = (i + 1) * 2 * Mathf.PI / N;
                v.AddRange(new[] { P(0.5f, a, -0.5f), P(0.32f, a, 0.5f), P(0.32f, b, 0.5f), P(0.5f, a, -0.5f), P(0.32f, b, 0.5f), P(0.5f, b, -0.5f), P(0.32f, a, 0.5f), new Vector3(0, 0.5f, 0), P(0.32f, b, 0.5f) });
            }
            return Raw(v);
        }

        static Mesh Wedge() // a roof: ridge along z
        {
            Vector3 a = new Vector3(-0.5f, -0.5f, -0.5f), b = new Vector3(0.5f, -0.5f, -0.5f), c = new Vector3(0, 0.5f, -0.5f), z = Vector3.forward;
            return Raw(new List<Vector3> { a, c, b, a + z, b + z, c + z, b, c, c + z, b, c + z, b + z, a, c + z, c, a, a + z, c + z });
        }

        static Mesh Raw(List<Vector3> v) { var m = new Mesh(); m.SetVertices(v); m.SetTriangles(Enumerable.Range(0, v.Count).ToArray(), 0); m.RecalculateNormals(); m.RecalculateBounds(); return m; }

        // x forward, y along the width, z up, millimetres, as in HBProps
        static Vector3 U(float x, float y, float z) { return new Vector3(x, z, y) * 0.001f; }

        public void Box(Color c, float x0, float y0, float z0, float x1, float y1, float z1) { Solid(0, Matrix4x4.TRS(U((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), Quaternion.identity, U(x1 - x0, y1 - y0, z1 - z0)), c, false); }
        public void Prism(Color c, float x0, float y0, float z0, float x1, float y1, float z1) { Solid(4, Matrix4x4.TRS(U((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), Quaternion.identity, U(x1 - x0, y1 - y0, z1 - z0)), c, false); }
        public void Beam(Color c, int x0, int y0, int z0, int x1, int y1, int z1, int wide) { Part(new[] { HBGeom.BAR, 0, 0, x0, y0, z0, x1, y1, z1, wide, 0 }, 0, Matrix4x4.identity, c, false); }
        public void Rod(Color c, int x0, int y0, int z0, int x1, int y1, int z1, int thick) { Part(new[] { HBGeom.ROD, 0, 0, x0, y0, z0, x1, y1, z1, thick, 0 }, 0, Matrix4x4.identity, c, false); }

        void Solid(int shape, Matrix4x4 at, Color c, bool glow) { _solids.Add((_shapes[shape], at, c, glow)); }

        void Part(int[] b, int p, Matrix4x4 at, Color c, bool glow)
        {
            Vector3 a = U(b[p + 3], b[p + 4], b[p + 5]), e = U(b[p + 6], b[p + 7], b[p + 8]);
            float width = b[p + 9] * 0.001f;
            int s = b[p];
            if (s == HBGeom.ROD) { Vector3 d = e - a; Solid(1, at * Matrix4x4.TRS((a + e) / 2, Quaternion.FromToRotation(Vector3.up, d), new Vector3(width, d.magnitude / 2, width)), c, glow); return; }
            Vector3 along = new Vector3(e.x - a.x, 0, e.z - a.z);
            var turn = along.magnitude > 0.0001f ? Quaternion.LookRotation(along) : Quaternion.identity;
            float high = e.y - a.y;
            if (s == HBProps.OVAL) high /= 2; // Unity's cylinder is two high
            Solid(s == HBProps.OVAL ? 1 : s == HBProps.BALL ? 2 : s == HBProps.TAPER ? 3 : 0, at * Matrix4x4.TRS((a + e) / 2, turn, new Vector3(width, high, along.magnitude)), c, glow);
        }

        void Parts(int[] s, Matrix4x4 at)
        {
            var b = new int[HBProps.MAX_PARTS * HBGeom.BSTRIDE];
            int n = HBProps.Parts(s, b);
            for (int i = 0; i < n; i++) { int mat = b[i * HBGeom.BSTRIDE + HBGeom.B_MAT]; Part(b, i * HBGeom.BSTRIDE, at, Hex(HBProps.Colour(mat)), HBProps.Glows(mat)); }
        }

        /// A piece of furniture as the house shows it, turned by degrees in plan.
        public void Piece(int type, float x, float y, float turn)
        {
            Parts(new[] { HBSchema.K_FURNITURE, type, HBSchema.FurnitureSize(type, 0), HBSchema.FurnitureSize(type, 1), HBSchema.FurnitureSize(type, 2), 0 }, Matrix4x4.TRS(U(x, y, 0), Quaternion.Euler(0, turn, 0), Vector3.one));
        }

        public void Opening(int type, int w, int h, int sill) { Parts(new[] { HBSchema.K_OPENING, type, w, 180, h, 3 }, Matrix4x4.Translate(U(0, 0, sill))); }

        public void Flat(Func<Vector2, float> d, Color c) { _flats.Add((d, p => c, true)); }
        public void Flat(Func<Vector2, float> d, Func<Vector2, Color> c) { _flats.Add((d, c, true)); }
        public void Bare(Func<Vector2, float> d, Color c) { _flats.Add((d, p => c, false)); }

        public Color[] Finish()
        {
            var o = new Color[CELL * CELL]; // premultiplied until the end
            if (_solids.Count > 0)
            {
                // looking at the front (+x) and the -y side from above
                var look = Quaternion.LookRotation(new Vector3(-Mathf.Cos(yaw * Mathf.Deg2Rad) * Mathf.Cos(pitch * Mathf.Deg2Rad), -Mathf.Sin(pitch * Mathf.Deg2Rad), Mathf.Sin(yaw * Mathf.Deg2Rad) * Mathf.Cos(pitch * Mathf.Deg2Rad)));
                var back = Matrix4x4.Rotate(Quaternion.Inverse(look));
                Vector3 lo = Vector3.one * 1e9f, hi = -lo;
                foreach (var s in _solids) { var m = back * s.at; foreach (var v in s.mesh.vertices) { Vector3 p = m.MultiplyPoint3x4(v); lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); } }
                Vector3 mid = (lo + hi) / 2;
                float half = Mathf.Max(hi.x - lo.x, hi.y - lo.y) / 2 * 1.06f, deep = hi.z - lo.z + 2;
                Matrix4x4 view = Matrix4x4.Scale(new Vector3(1, 1, -1)) * Matrix4x4.Translate(-new Vector3(mid.x, mid.y, lo.z - 1)) * back;
                var cb = new CommandBuffer();
                cb.SetRenderTarget(_rt); cb.ClearRenderTarget(true, true, Color.clear);
                cb.SetViewProjectionMatrices(view, Matrix4x4.Ortho(-half, half, -half, half, 0, deep));
                foreach (var s in _solids) { var block = new MaterialPropertyBlock(); block.SetColor("_Color", s.c); block.SetFloat("_Glow", s.glow ? 1 : 0); cb.DrawMesh(s.mesh, s.at, _m, 0, 0, block); }
                Graphics.ExecuteCommandBuffer(cb); cb.Release();
                RenderTexture.active = _rt; _read.ReadPixels(new Rect(0, 0, BIG, BIG), 0, 0); RenderTexture.active = null;
                Color[] big = _read.GetPixels();
                const int K = BIG / CELL;
                for (int y = 0; y < CELL; y++) for (int x = 0; x < CELL; x++)
                    {
                        Color sum = Color.clear;
                        for (int j = 0; j < K; j++) for (int i = 0; i < K; i++) { Color c = big[(y * K + j) * BIG + x * K + i]; if (c.a > 0.5f) sum += new Color(c.r, c.g, c.b, 1); }
                        o[y * CELL + x] = sum / (K * K);
                    }
                o = Rim(o, 2.2f);
            }
            foreach (var f in _flats)
            {
                var layer = new Color[CELL * CELL];
                for (int y = 0; y < CELL; y++) for (int x = 0; x < CELL; x++)
                    {
                        Color sum = Color.clear;
                        for (int j = 0; j < 4; j++) for (int i = 0; i < 4; i++)
                            {
                                var p = new Vector2((x + (i + 0.5f) / 4) / CELL * 2 - 1, (y + (j + 0.5f) / 4) / CELL * 2 - 1);
                                if (f.d(p) <= 0) { Color c = f.c(p); c.a = 1; sum += c; }
                            }
                        layer[y * CELL + x] = sum / 16;
                    }
                if (f.rim) layer = Rim(layer, 3.2f);
                for (int i = 0; i < o.Length; i++) o[i] = layer[i] + o[i] * (1 - layer[i].a);
            }
            for (int i = 0; i < o.Length; i++) { float a = o[i].a; if (a > 0) { o[i] /= a; o[i].a = a; } }
            for (int i = 0; i < CELL; i++) { o[i].a = 0; o[(CELL - 1) * CELL + i].a = 0; o[i * CELL].a = 0; o[i * CELL + CELL - 1].a = 0; } // neighbours must not bleed in
            return o;
        }

        /// A thin dark line round everything, so it stands off any tile colour.
        static Color[] Rim(Color[] c, float r)
        {
            var o = new Color[c.Length]; int R = Mathf.CeilToInt(r);
            for (int y = 0; y < CELL; y++) for (int x = 0; x < CELL; x++)
                {
                    float a = 0;
                    for (int j = -R; j <= R; j++) for (int i = -R; i <= R; i++)
                        {
                            int u = x + i, v = y + j;
                            if (u < 0 || v < 0 || u >= CELL || v >= CELL) continue;
                            a = Mathf.Max(a, c[v * CELL + u].a * Mathf.Clamp01(r + 0.5f - Mathf.Sqrt(i * i + j * j)));
                        }
                    Color k = c[y * CELL + x];
                    o[y * CELL + x] = k + new Color(0.02f, 0.03f, 0.05f, 1) * (a * 0.8f * (1 - k.a));
                }
            return o;
        }
    }
}
