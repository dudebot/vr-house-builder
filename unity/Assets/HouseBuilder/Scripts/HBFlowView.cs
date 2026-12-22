using System;
using HouseBuilder;
using TMPro;
using UdonSharp;
using UnityEngine;

/// Runs the feng shui flow a little every frame and paints it on the floor of the current level.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class HBFlowView : UdonSharpBehaviour
{
    const int SIDE = 64, DOTS = 40, PATH = 160, PATHS = 8;
    const float BUDGET = 0.003f;    // seconds of work a frame
    const int CHUNK = 60;           // cells between looks at the clock

    public Renderer sheet;          // a 1 x 1 quad facing up
    public Texture2D picture;       // 64 x 64, made by the scene builder, read and write enabled
    public Transform[] dots;
    public LineRenderer[] rushLines;
    public TextMeshProUGUI readout;

    [NonSerialized] public bool on = true;

    private int[] _table, _m, _cls, _list, _path, _pathLen, _rush;
    private double[] _f, _right, _up, _fix, _pull, _phi, _speed;
    private Color32[] _pixels;
    private int _level, _pathCount, _paintRow;
    private bool _painting, _begun;
    private Color32[] _colours;

    private void Init()
    {
        if (_m != null) return;
        _m = HBFlow.NewMeta(); _f = new double[HBFlow.FMETA];
        _cls = new int[HBFlow.MAX_CELLS]; _list = new int[HBFlow.MAX_CELLS];
        _right = new double[HBFlow.MAX_CELLS]; _up = new double[HBFlow.MAX_CELLS]; _fix = new double[HBFlow.MAX_CELLS];
        _pull = new double[HBFlow.MAX_CELLS]; _phi = new double[HBFlow.MAX_CELLS]; _speed = new double[HBFlow.MAX_CELLS];
        _pixels = new Color32[SIDE * SIDE];
        _path = new int[PATHS * PATH * 2]; _pathLen = new int[PATHS]; _rush = new int[HBAdvice.LSTRIDE * 8];
        _colours = new Color32[6];
        _colours[HBFlow.C_OUT] = new Color32(0, 0, 0, 0);
        _colours[HBFlow.C_SEALED] = new Color32(141, 141, 148, 200);
        _colours[HBFlow.C_DEAD] = new Color32(90, 74, 140, 215);
        _colours[HBFlow.C_CALM] = new Color32(63, 143, 184, 215);
        _colours[HBFlow.C_LIVELY] = new Color32(124, 201, 156, 215);
        _colours[HBFlow.C_RUSH] = new Color32(240, 106, 53, 225);
    }

    /// The house changed, or a wall is being dragged: rough picture first, then finer ones.
    public void Show(int[] table, int level)
    {
        Init();
        _table = table; _level = level;
        if (_drafting) { _again = true; return; } // finish this rough picture first, or a moving wall never shows one
        Restart();
    }

    private bool _drafting, _again;

    private void Restart()
    {
        _again = false; _painting = false; _begun = true; _drafting = true;
        HBFlow.Begin(_table, _level, _m, _phi);
        HBFlow.Draft(_m, 8);
    }

    public void SetOn(bool value)
    {
        on = value;
        sheet.enabled = value;
        for (int i = 0; i < dots.Length; i++) dots[i].gameObject.SetActive(false);
        for (int i = 0; i < rushLines.Length; i++) rushLines[i].enabled = false;
        _drafting = false;
        if (value && _begun) Show(_table, _level);
    }

    private void Update()
    {
        if (!_begun || !on) return;
        if (_painting) { Paint(); return; }
        MoveDots();
        if (_m[HBFlow.PHASE] == HBFlow.DONE && _m[HBFlow.SETTLED_YET] == 1) return;
        float stop = Time.realtimeSinceStartup + BUDGET;
        while (Time.realtimeSinceStartup < stop)
        {
            if (HBFlow.Step(_table, _m, _f, _cls, _right, _up, _fix, _pull, _phi, _speed, _list, CHUNK) != HBFlow.DONE) continue;
            _painting = true; _paintRow = 0;
            return;
        }
    }

    // Eight rows a frame, then the words and lines.
    private void Paint()
    {
        int nx = _m[HBFlow.NX], ny = _m[HBFlow.NY], stop = Mathf.Min(SIDE, _paintRow + 8);
        for (int y = _paintRow; y < stop; y++)
            for (int x = 0; x < SIDE; x++)
                _pixels[y * SIDE + x] = x < nx && y < ny ? _colours[_cls[y * nx + x]] : _colours[0];
        _paintRow = stop;
        if (stop < SIDE) return;
        _painting = false;
        picture.SetPixels32(_pixels);
        picture.Apply(false);
        float side = SIDE * _m[HBFlow.SIZE] * 0.001f, z = HBGeom.Elevation(_table, _level) * 0.001f;
        sheet.transform.localScale = new Vector3(side, side, 1f);
        sheet.transform.localPosition = new Vector3(_m[HBFlow.OX] * 0.001f + side * 0.5f, z + 0.012f, _m[HBFlow.OY] * 0.001f + side * 0.5f);
        FindPaths();
        Lines(z);
        Words();
        _drafting = false;
        if (_again) Restart();
        else if (_m[HBFlow.SETTLED_YET] == 0) HBFlow.Refine(_m, 40);
    }

    private void FindPaths()
    {
        _pathCount = 0;
        int[] one = new int[PATH * 2];
        int live = _m[HBFlow.LIVE], found = 0;
        for (int c = 0; c < live && _pathCount < PATHS; c++)
        {
            int i = _list[c];
            if (_fix[i] <= 0) break; // the sources come first in the list
            found++;
            for (int k = -1; k <= 1 && _pathCount < PATHS; k += 2)
            {
                int n = HBFlow.Trace(_m, _cls, _right, _up, _phi, HBFlow.CentreX(_m, i) + k * 60, HBFlow.CentreY(_m, i) + k * 60, one);
                if (n < 6) continue;
                Array.Copy(one, 0, _path, _pathCount * PATH * 2, n * 2);
                _pathLen[_pathCount] = n;
                _pathCount++;
            }
        }
    }

    private void MoveDots()
    {
        float z = HBGeom.Elevation(_table, _level) * 0.001f + 0.12f, now = Time.time * 5f;
        for (int k = 0; k < dots.Length; k++)
        {
            bool use = _pathCount > 0;
            if (dots[k].gameObject.activeSelf != use) dots[k].gameObject.SetActive(use);
            if (!use) continue;
            int p = k % _pathCount, n = _pathLen[p] - 1;
            float at = Mathf.Repeat(now + k * 7.3f, n);
            int i = Mathf.Min((int)at, n - 1), q = (p * PATH + i) * 2;
            float u = at - i;
            dots[k].localPosition = new Vector3(Mathf.Lerp(_path[q], _path[q + 2], u) * 0.001f, z, Mathf.Lerp(_path[q + 1], _path[q + 3], u) * 0.001f);
        }
    }

    private void Lines(float z)
    {
        int n = HBAdvice.RushLines(_table, _level, _rush);
        for (int i = 0; i < rushLines.Length; i++)
        {
            rushLines[i].enabled = i < n;
            if (i >= n) continue;
            int p = i * HBAdvice.LSTRIDE;
            rushLines[i].SetPosition(0, new Vector3(_rush[p + 2] * 0.001f, z + 0.06f, _rush[p + 3] * 0.001f));
            rushLines[i].SetPosition(1, new Vector3(_rush[p + 4] * 0.001f, z + 0.06f, _rush[p + 5] * 0.001f));
        }
        _rushCount = n;
    }

    private int _rushCount;

    private void Words()
    {
        string s = "<b>Flow on this level</b>\n";
        int reached = Mathf.Max(1, _m[HBFlow.REACHED]);
        if (_m[HBFlow.NX] == 0) s += "Lay a floor to see the flow.\n";
        else if (_m[HBFlow.SOURCES] == 0) s += "Nothing comes in: add an entry door, or a stair from below.\n";
        else
        {
            if (_m[HBFlow.SINKS] == 0) s += "Nothing leads out, so nothing moves.\n";
            s += Mathf.RoundToInt(100f * _m[HBFlow.DEAD] / reached) + " % dead zone, " + Mathf.RoundToInt(100f * _m[HBFlow.RUSH] / reached) + " % rushing\n";
            if (_m[HBFlow.SEALED] > 0) s += "Part of the floor is sealed off.\n";
            if (_rushCount > 0) s += _rushCount + " straight run(s) from the entry to a way out (red)\n";
        }
        s += "\n<b>Commanding position (tradition)</b>\n";
        int end = HBStore.At(_table[HBSchema.COUNT]), shown = 0;
        string[] names = HBSchema.EnumNames(HBSchema.K_FURNITURE, HBSchema.U_TYPE).Split(',');
        for (int o = HBSchema.HEADER; o < end && shown < 8; o += HBSchema.STRIDE)
        {
            if (_table[o + HBSchema.KIND] != HBSchema.K_FURNITURE || _table[o + HBSchema.LEVEL] != _level || !HBAdvice.Judged(_table[o + HBSchema.U_TYPE])) continue;
            shown++;
            int c = HBAdvice.Commanding(_table, o);
            s += names[_table[o + HBSchema.U_TYPE]] + ": ";
            if (c == HBAdvice.ALL) { s += "well placed\n"; continue; }
            bool first = true;
            for (int bit = 1; bit <= 8; bit *= 2)
            {
                if ((c & bit) != 0) continue;
                s += (first ? "" : ", ") + HBAdvice.CommandText(bit, false);
                first = false;
            }
            s += "\n";
        }
        if (shown == 0) s += "No bed, desk or stove here.\n";
        readout.text = s + "\n<size=70%>A teaching aid, not airflow engineering.</size>";
    }
}
