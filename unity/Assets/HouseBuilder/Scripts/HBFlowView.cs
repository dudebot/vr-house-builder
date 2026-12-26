using System;
using HouseBuilder;
using TMPro;
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

/// Feng shui on the current level: qi painted on the floor and walking through the house as dots, a mark over
/// everything a rule minds, the rule in words when the player looks at a mark, and a short list for the panel.
/// Works a little every frame: the picture (HBFlow), then the rules (HBAdvice), then the drawing. After that, in
/// peace, the other floors and how all rooms hang together (HBTopo); then the picture once more, with the strength
/// qi has in every room, the ways by which it leaves, and what the net of rooms adds to the findings.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class HBFlowView : UdonSharpBehaviour
{
    const int SIDE = 64, PATH = 200, PATHS = 16, CALM_STEPS = 16;
    const float BUDGET = 0.003f;    // seconds of work a frame
    const int CHUNK = 60;           // cells between looks at the clock
    const float WALK = 5f, RACE = 4f; // dots: path points a second (about 1.2 m), metres a second on a straight run
    const float LOOK_FAR = 7f, LOOK_NEAR = 0.97f; // a mark is looked at within 7 m and about 14 degrees

    public Renderer sheet;          // a 1 x 1 quad facing up
    public Texture2D picture;       // 64 x 64, made by the scene builder, read and write enabled
    public Transform[] dots;
    public LineRenderer[] rushLines; // straight runs; the last one shows the finding being looked at
    public LineRenderer[] arrows;   // one at every opening where a fair share goes through, pointed the way it goes; may be missing
    public Transform[] marks;       // one over each offending thing, worst first
    public Renderer[] markFaces;
    public Material[] markColours;  // minor, worth fixing, serious
    public Transform tip;           // the sign beside the mark that is looked at
    public TextMeshProUGUI tipText;
    public TextMeshProUGUI readout; // the overview on the board, may be missing
    public UdonSharpBehaviour bar;  // gets _FlowPanel when the five texts below change

    [NonSerialized] public string panelTitle = "", panelA = "", panelB = "", panelC = "", panelMore = "";
    [NonSerialized] public bool on = true;
    [NonSerialized] public int findingCount;
    [NonSerialized] public float slowest, tookFrames, worked; // for tests: longest single step in ms, frames for the last picture, ms of work in it
    [NonSerialized] public int slowestWhere; // 100 + phase of HBFlow, 200 + phase of HBAdvice, 300 + stage of the net

    private int[] _table, _m, _cls, _list, _path, _pathLen, _one, _job, _found, _markFinding, _markId, _rush;
    private double[] _f, _right, _up, _fix, _pull, _phi, _speed, _tmp;
    // the whole house: the net, and a second set of everything for the floors that are not shown
    private int[] _g, _m2, _cls2, _list2, _job2, _found2, _dotPath, _bad;
    private double[] _q, _f2, _right2, _up2, _fix2, _pull2, _phi2, _speed2, _pathWeight;
    private bool[] _pathOut;
    private bool _netOk;
    private int _net, _netLevel;
    private Color32[] _pixels, _colours;
    private int _level, _pathCount, _runCount, _paintRow, _room, _stage, _markCount, _looked, _startFrame;
    private bool _begun, _again;
    private float _nextLook;
    const int REST = 0, FLOW = 1, RULES = 2, PAINT = 3, ROUTES = 4, NET = 5;
    const int N_SHOWN = 0, N_FLOW = 1, N_RULES = 2, N_GATHER = 3, N_STREAM = 4, N_PAINT = 5; // of the net
    const float LEAST = 0.03f; // an arrow for this share of all qi and more

    private void Init()
    {
        if (_m != null) return;
        _m = HBFlow.NewMeta(); _f = new double[HBFlow.FMETA];
        _cls = new int[HBFlow.MAX_CELLS]; _list = new int[HBFlow.MAX_CELLS];
        _right = new double[HBFlow.MAX_CELLS]; _up = new double[HBFlow.MAX_CELLS]; _fix = new double[HBFlow.MAX_CELLS];
        _pull = new double[HBFlow.MAX_CELLS]; _phi = new double[HBFlow.MAX_CELLS]; _speed = new double[HBFlow.MAX_CELLS];
        _job = HBAdvice.NewJob(); _tmp = HBAdvice.NewTmp(); _found = HBAdvice.NewFound();
        _pixels = new Color32[SIDE * SIDE];
        _path = new int[PATHS * PATH * 2]; _pathLen = new int[PATHS]; _one = new int[PATH * 2]; _rush = new int[rushLines.Length];
        _markFinding = new int[marks.Length]; _markId = new int[marks.Length];
        _looked = -1;
        _g = HBTopo.NewGraph(); _q = HBTopo.NewValues(); _bad = new int[4];
        _pathWeight = new double[PATHS]; _pathOut = new bool[PATHS]; _dotPath = new int[dots.Length];
        // classes first, then the shades of a room from its edge to the middle where qi gathers
        _colours = new Color32[6 + CALM_STEPS];
        _colours[HBFlow.C_OUT] = new Color32(0, 0, 0, 0);
        _colours[HBFlow.C_SEALED] = new Color32(141, 141, 148, 210);
        _colours[HBFlow.C_DEAD] = new Color32(98, 74, 140, 220);
        _colours[HBFlow.C_LIVELY] = new Color32(92, 184, 130, 220);
        _colours[HBFlow.C_RUSH] = new Color32(240, 106, 53, 230);
        Color32 edge = new Color32(214, 232, 240, 150), mid = new Color32(70, 146, 196, 220);
        for (int i = 0; i < CALM_STEPS; i++) _colours[6 + i] = Color32.Lerp(edge, mid, i / (CALM_STEPS - 1f));
    }

    /// The house changed, or a wall is being dragged.
    public void Show(int[] table, int level)
    {
        Init();
        _table = table; _level = level;
        if (_stage != REST && on) { _again = true; return; } // finish this picture first, or a moving wall never shows one
        Restart();
    }

    private void Restart()
    {
        _again = false; _begun = true; _netOk = false; _stage = FLOW; _startFrame = Time.frameCount; worked = 0;
        HBFlow.Begin(_table, _level, _m, _phi);
    }

    public void SetOn(bool value)
    {
        on = value;
        sheet.enabled = value;
        _stage = REST; _pathCount = 0; _runCount = 0;
        for (int i = 0; i < dots.Length; i++) dots[i].gameObject.SetActive(false);
        for (int i = 0; i < rushLines.Length; i++) rushLines[i].enabled = false;
        HideArrows(0);
        HideMarks();
        if (value) { if (_begun) Restart(); }
        else { findingCount = 0; Panel("", "", "", "", ""); }
    }

    private void Update()
    {
        if (!_begun || !on) return;
        MoveDots();
        LookAtMarks();
        if (_stage == REST) return;
        if (_stage == PAINT) { Paint(); return; }
        if (_stage == ROUTES) { Route(); return; }
        if (_stage == NET) { Net(); return; }
        float at = Time.realtimeSinceStartup, stop = at + BUDGET;
        while (at < stop)
        {
            int where = _stage == FLOW ? 100 + _m[HBFlow.PHASE] : 200 + _job[1];
            if (_stage == FLOW)
            {
                if (HBFlow.Step(_table, _m, _f, _cls, _right, _up, _fix, _pull, _phi, _speed, _list, CHUNK) == HBFlow.DONE)
                {
                    // the rules rewrite the findings, so nothing may point at the old ones
                    _stage = RULES; findingCount = 0; _runCount = 0; _hold = _looked >= 0 ? _markId[_looked] : 0;
                    HideMarks();
                    HBAdvice.Begin(_level, _job);
                }
            }
            else if (_m[HBFlow.NX] == 0 || HBAdvice.Step(_table, _m, _f, _pull, _job, _tmp, _found))
            {
                if (_m[HBFlow.NX] > 0) HBAdvice.PaintRuns(_job, _found, _m, _cls, _right, _up, _speed);
                _stage = PAINT; _paintRow = 0;
                return;
            }
            float now = Time.realtimeSinceStartup;
            worked += (now - at) * 1000f;
            if ((now - at) * 1000f > slowest) { slowest = (now - at) * 1000f; slowestWhere = where; }
            at = now;
        }
    }

    private int _hold; // the thing whose sign was open before the rules ran again

    // The other floors one after the other, the net, and then the shown floor again with what came out of it.
    private void Net()
    {
        if (_again) { Restart(); return; }
        float at = Time.realtimeSinceStartup, stop = at + BUDGET;
        while (at < stop && _stage == NET)
        {
            int where = 300 + _net;
            if (_net == N_SHOWN)
            {
                if (_g[HBTopo.G_LEVELS] == 0) { HBTopo.Begin(_table, _g); _bad[1] = 0; _bad[2] = 0; _bad[3] = 0; _netLevel = -1; }
                else if (HBTopo.Gather(_table, _m, _f, _pull, _fix, _job, _tmp, _g, _q)) NextFloor();
            }
            else if (_net == N_FLOW)
            {
                // the rooms are enough here, not where qi walks
                if (HBFlow.Step(_table, _m2, _f2, _cls2, _right2, _up2, _fix2, _pull2, _phi2, _speed2, _list2, CHUNK) >= HBFlow.CLEAR) { HBAdvice.Begin(HBTopo.LevelId(_g, _netLevel), _job2); _net = _m2[HBFlow.NX] == 0 ? N_GATHER : N_RULES; }
            }
            else if (_net == N_RULES) { if (HBAdvice.Step(_table, _m2, _f2, _pull2, _job2, _tmp, _found2)) { CountBad(_job2, _found2); _net = N_GATHER; } }
            else if (_net == N_GATHER) { if (HBTopo.Gather(_table, _m2, _f2, _pull2, _fix2, _job2, _tmp, _g, _q)) NextFloor(); }
            else if (_net == N_STREAM)
            {
                if (HBTopo.Step(_g, _q, CHUNK))
                {
                    for (int i = 0; i < HBTopo.Levels(_g); i++)
                    {
                        if (HBTopo.LevelId(_g, i) == _level) continue;
                        HBAdvice.Begin(HBTopo.LevelId(_g, i), _job2); HBAdvice.Net(_g, _q, _job2, _found2); CountBad(_job2, _found2);
                    }
                    // the findings change places, so nothing may point at the old ones
                    findingCount = 0; _runCount = 0; _hold = _looked >= 0 ? _markId[_looked] : 0;
                    HideMarks();
                    HBAdvice.Net(_g, _q, _job, _found); CountBad(_job, _found);
                    _g[HBTopo.G_PAINT] = 0; _net = N_PAINT;
                }
            }
            else if (HBTopo.Paint(_g, _q, _m, _cls, _right, _up, _pull, _phi, _speed, CHUNK)) { _netOk = true; _stage = PAINT; _paintRow = 0; }
            float now = Time.realtimeSinceStartup;
            worked += (now - at) * 1000f;
            if ((now - at) * 1000f > slowest) { slowest = (now - at) * 1000f; slowestWhere = where; }
            at = now;
        }
    }

    private void NextFloor()
    {
        _netLevel++;
        if (_netLevel < HBTopo.Levels(_g) && HBTopo.LevelId(_g, _netLevel) == _level) _netLevel++;
        if (_netLevel >= HBTopo.Levels(_g)) { _net = N_STREAM; if (_job2 == null) { _job2 = HBAdvice.NewJob(); _found2 = HBAdvice.NewFound(); } return; }
        if (_m2 == null)
        {
            _m2 = HBFlow.NewMeta(); _f2 = new double[HBFlow.FMETA]; _cls2 = new int[HBFlow.MAX_CELLS]; _list2 = new int[HBFlow.MAX_CELLS];
            _right2 = new double[HBFlow.MAX_CELLS]; _up2 = new double[HBFlow.MAX_CELLS]; _fix2 = new double[HBFlow.MAX_CELLS];
            _pull2 = new double[HBFlow.MAX_CELLS]; _phi2 = new double[HBFlow.MAX_CELLS]; _speed2 = new double[HBFlow.MAX_CELLS];
            _job2 = HBAdvice.NewJob(); _found2 = HBAdvice.NewFound();
        }
        HBFlow.Begin(_table, HBTopo.LevelId(_g, _netLevel), _m2, _phi2);
        _net = N_FLOW;
    }

    // Findings of a floor by how bad they are, for the mark of the house.
    private void CountBad(int[] job, int[] found)
    {
        int n = HBAdvice.Count(job);
        for (int k = 0; k < n; k++) { int sev = found[k * HBAdvice.FSTRIDE + HBAdvice.F_SEV]; _bad[sev] = _bad[sev] + 1; }
    }

    // Eight rows a frame, then the words and marks.
    private void Paint()
    {
        int nx = _m[HBFlow.NX], ny = _m[HBFlow.NY], stop = Mathf.Min(SIDE, _paintRow + 8);
        for (int y = _paintRow; y < stop; y++)
            for (int x = 0; x < SIDE; x++)
            {
                int c = 0;
                if (x < nx && y < ny)
                {
                    int i = y * nx + x;
                    c = _cls[i];
                    if (c == HBFlow.C_CALM) c = 6 + Mathf.Clamp((int)((_speed[i] - 0.2) * 1.43 * CALM_STEPS), 0, CALM_STEPS - 1);
                }
                _pixels[y * SIDE + x] = _colours[c];
            }
        _paintRow = stop;
        if (stop < SIDE) return;
        picture.SetPixels32(_pixels);
        picture.Apply(false);
        float side = SIDE * _m[HBFlow.SIZE] * 0.001f, z = HBGeom.Elevation(_table, _level) * 0.001f;
        if (nx == 0) side = 1f;
        sheet.transform.localScale = new Vector3(side, side, 1f);
        sheet.transform.localPosition = new Vector3(_m[HBFlow.OX] * 0.001f + side * 0.5f, z + 0.012f, _m[HBFlow.OY] * 0.001f + side * 0.5f);
        findingCount = nx == 0 ? 0 : HBAdvice.Count(_job);
        Lines(z);
        Arrows(z);
        Marks(z);
        Words();
        _pathCount = 0; _room = 0; _stage = ROUTES;
    }

    // One way a frame: 0 to the stair, then the rooms. With the net known: first where qi leaves this floor, then the rooms.
    private void Route()
    {
        int ways = _netOk ? _g[HBTopo.G_EDGES] : 0, last = ways + _m[HBFlow.ROOMS], n = 0;
        if (_m[HBFlow.NX] > 0)
            while (n < 4 && _room <= last && _pathCount < PATHS)
            {
                int r = _room - ways;
                bool leaves = r < 0;
                _room++;
                if (r == 0 && _netOk) continue; // the stairs were among the edges
                if (leaves && _pathCount >= PATHS / 2) continue; // room for the rooms
                double weight = leaves ? System.Math.Abs(HBTopo.Flow(_q, r + ways)) : _netOk ? HBTopo.Value(_q, HBTopo.NodeOf(_g, _level, r), HBTopo.N_STAY) : 1;
                if (leaves && weight < LEAST) continue;
                n = leaves ? HBTopo.Way(_g, _q, _m, _pull, _phi, r + ways, _one) : HBFlow.Route(_m, _f, _pull, _phi, r, _one);
                if (n < 4) { if (!leaves) break; continue; } // a step to a room took its time: go on next frame
                Array.Copy(_one, 0, _path, _pathCount * PATH * 2, n * 2);
                _pathLen[_pathCount] = n; _pathWeight[_pathCount] = weight; _pathOut[_pathCount] = leaves;
                _pathCount++;
            }
        if (_m[HBFlow.NX] > 0 && _room <= last && _pathCount < PATHS) { Deal(); return; }
        Deal();
        if (!_netOk && _m[HBFlow.NX] > 0 && !_again) { _stage = NET; _net = N_SHOWN; _g[HBTopo.G_LEVELS] = 0; return; }
        _stage = REST; tookFrames = Time.frameCount - _startFrame;
        if (_again) Restart();
    }

    // Gives out the dots: every way at least one, and more where more goes.
    private void Deal()
    {
        double sum = 0, given = 0;
        for (int i = 0; i < _pathCount; i++) sum += _pathWeight[i];
        if (sum <= 0) { _pathCount = 0; return; }
        int free = dots.Length - _runCount * 3, k = 0;
        for (int i = 0; i < _pathCount; i++)
        {
            given += _pathWeight[i];
            int stop = Mathf.Max(k + 1, Mathf.RoundToInt((float)(given / sum * free)));
            for (; k < stop && k < free; k++) _dotPath[k] = i;
        }
        for (; k < dots.Length; k++) _dotPath[k] = _pathCount - 1;
    }

    // The first three dots of every straight run race along it; the others stroll into the rooms and fade there.
    private void MoveDots()
    {
        float z = HBGeom.Elevation(_table, _level) * 0.001f + 0.12f, now = Time.time;
        int racing = _runCount * 3;
        for (int k = 0; k < dots.Length; k++)
        {
            bool use = k < racing || _pathCount > 0;
            if (dots[k].gameObject.activeSelf != use) dots[k].gameObject.SetActive(use);
            if (!use) continue;
            if (k < racing)
            {
                int p = _rush[k / 3] * HBAdvice.FSTRIDE;
                Vector3 a = new Vector3(_found[p + HBAdvice.F_X0] * 0.001f, z, _found[p + HBAdvice.F_Y0] * 0.001f), b = new Vector3(_found[p + HBAdvice.F_X1] * 0.001f, z, _found[p + HBAdvice.F_Y1] * 0.001f);
                float far = Mathf.Max(0.1f, Vector3.Distance(a, b));
                dots[k].localPosition = Vector3.Lerp(a, b, Mathf.Repeat(now * RACE / far + (k % 3) * 0.333f, 1f));
                dots[k].localScale = new Vector3(0.07f, 0.07f, 0.07f);
                continue;
            }
            int w = _dotPath[k - racing], n = _pathLen[w] - 1;
            float at = Mathf.Repeat(now * WALK + k * 7.3f, n);
            int i = Mathf.Min((int)at, n - 1), q = (w * PATH + i) * 2;
            float u = at - i, size = 0.07f * Mathf.Clamp01((n - at) / (_pathOut[w] ? 3f : 12f)); // what leaves is seen to go out
            dots[k].localPosition = new Vector3(Mathf.Lerp(_path[q], _path[q + 2], u) * 0.001f, z, Mathf.Lerp(_path[q + 1], _path[q + 3], u) * 0.001f);
            dots[k].localScale = new Vector3(size, size, size);
        }
    }

    private void Line(LineRenderer line, int finding, float z)
    {
        int p = finding * HBAdvice.FSTRIDE;
        line.SetPosition(0, new Vector3(_found[p + HBAdvice.F_X0] * 0.001f, z, _found[p + HBAdvice.F_Y0] * 0.001f));
        line.SetPosition(1, new Vector3(_found[p + HBAdvice.F_X1] * 0.001f, z, _found[p + HBAdvice.F_Y1] * 0.001f));
        line.enabled = true;
    }

    private void Lines(float z)
    {
        _runCount = 0;
        for (int k = 0; k < findingCount && _runCount < rushLines.Length - 1; k++)
        {
            if (!HBAdvice.IsRun(_found[k * HBAdvice.FSTRIDE])) continue;
            _rush[_runCount] = k;
            Line(rushLines[_runCount], k, z + 0.06f);
            _runCount++;
        }
        for (int i = _runCount; i < rushLines.Length; i++) rushLines[i].enabled = false;
    }

    private void HideArrows(int from)
    {
        if (arrows == null) return;
        for (int i = from; i < arrows.Length; i++) arrows[i].enabled = false;
    }

    // Half a metre through every opening and at the stairs, as wide as much goes through.
    private void Arrows(float z)
    {
        if (arrows == null) return;
        int n = 0;
        if (_netOk)
            for (int e = 0; e < _g[HBTopo.G_EDGES] && n < arrows.Length; e++)
            {
                float v = (float)HBTopo.Flow(_q, e);
                int kind = HBTopo.Edge(_g, e, HBTopo.E_KIND);
                if (Mathf.Abs(v) < LEAST || kind > HBTopo.WINDOW) continue;
                bool top = kind == HBTopo.STAIR && HBTopo.Edge(_g, e, HBTopo.E_LEVEL) != _level;
                if (top) { if (HBTopo.Node(_g, HBTopo.Edge(_g, e, HBTopo.E_B), HBTopo.N_LEVEL) != _level) continue; }
                else if (HBTopo.Edge(_g, e, HBTopo.E_LEVEL) != _level) continue;
                float way = v > 0 ? 0.00035f : -0.00035f, x = HBTopo.Edge(_g, e, top ? HBTopo.E_X1 : HBTopo.E_X) * 0.001f, y = HBTopo.Edge(_g, e, top ? HBTopo.E_Y1 : HBTopo.E_Y) * 0.001f, dx = HBTopo.Edge(_g, e, HBTopo.E_NX) * way, dy = HBTopo.Edge(_g, e, HBTopo.E_NY) * way;
                LineRenderer a = arrows[n];
                a.SetPosition(0, new Vector3(x - dx, z + 0.05f, y - dy)); a.SetPosition(1, new Vector3(x + dx, z + 0.05f, y + dy));
                a.startWidth = 0.12f + 0.5f * Mathf.Sqrt(Mathf.Abs(v)); a.endWidth = 0f; // a wedge that points the way
                a.enabled = true;
                n++;
            }
        HideArrows(n);
    }

    // ---------- marks ----------

    private void HideMarks()
    {
        for (int i = 0; i < marks.Length; i++) marks[i].gameObject.SetActive(false);
        tip.gameObject.SetActive(false);
        rushLines[rushLines.Length - 1].enabled = false;
        _markCount = 0; _looked = -1;
    }

    // One mark for each thing, for the worst rule against it.
    private void Marks(float z)
    {
        HideMarks();
        for (int k = 0; k < findingCount && _markCount < marks.Length; k++)
        {
            int p = k * HBAdvice.FSTRIDE, id = _found[p + HBAdvice.F_ID];
            bool twice = false;
            for (int i = 0; i < _markCount; i++) if (id != 0 && _markId[i] == id) twice = true;
            if (twice) continue;
            marks[_markCount].localPosition = Above(id, p, z);
            markFaces[_markCount].sharedMaterial = markColours[_found[p + HBAdvice.F_SEV] - 1];
            marks[_markCount].gameObject.SetActive(true);
            _markFinding[_markCount] = k; _markId[_markCount] = id;
            _markCount++;
            if (id != 0 && id == _hold) LookAt(_markCount - 1);
        }
    }

    // Where the mark of a thing floats, in the house's own metres.
    private Vector3 Above(int id, int p, float z)
    {
        int o = id == 0 ? -1 : HBStore.Find(_table, id);
        if (o < 0) return new Vector3(_found[p + HBAdvice.F_X0] * 0.001f, z + 1.5f, _found[p + HBAdvice.F_Y0] * 0.001f);
        int kind = _table[o + HBSchema.KIND];
        if (kind == HBSchema.K_FURNITURE) return new Vector3(_table[o + HBSchema.X0] * 0.001f, z + Mathf.Clamp(_table[o + HBSchema.U_H] * 0.001f + 0.3f, 1.35f, 2.2f), _table[o + HBSchema.Y0] * 0.001f);
        if (kind == HBSchema.K_STAIR) return new Vector3(_table[o + HBSchema.X0] * 0.001f, z + 1.5f, _table[o + HBSchema.Y0] * 0.001f);
        if (kind == HBSchema.K_OPENING)
        {
            // in the opening itself, so it shows from both sides
            int w = HBStore.Find(_table, _table[o + HBSchema.O_WALL]);
            float t = (float)((_table[o + HBSchema.O_OFFSET] + _table[o + HBSchema.O_WIDTH] * 0.5) / HBStore.WallLength(_table, w));
            return new Vector3(Mathf.Lerp(_table[w + HBSchema.X0], _table[w + HBSchema.X1], t) * 0.001f, z + 1.6f, Mathf.Lerp(_table[w + HBSchema.Y0], _table[w + HBSchema.Y1], t) * 0.001f);
        }
        return new Vector3(_found[p + HBAdvice.F_X1] * 0.001f, z + 1.5f, _found[p + HBAdvice.F_Y1] * 0.001f);
    }

    // Ten times a second: which mark is the player looking at? While one is, its sign turns with the player.
    private void LookAtMarks()
    {
        if (_markCount == 0) return;
        bool search = Time.time >= _nextLook;
        if (!search && _looked < 0) return;
        VRCPlayerApi me = Networking.LocalPlayer;
        if (!Utilities.IsValid(me)) return;
        VRCPlayerApi.TrackingData head = me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        Vector3 eye = head.position;
        if (search)
        {
            _nextLook = Time.time + 0.1f;
            Vector3 ahead = head.rotation * Vector3.forward;
            int best = -1; float most = LOOK_NEAR;
            for (int i = 0; i < _markCount; i++)
            {
                Vector3 to = marks[i].position - eye;
                float far = to.magnitude;
                if (far > LOOK_FAR || far < 0.2f) continue;
                float aim = Vector3.Dot(to, ahead) / far;
                if (i == _looked) aim += 0.01f; // do not flicker between two
                if (aim <= most) continue;
                // not through a wall; what the mark belongs to may be in the way of its last half metre
                RaycastHit hit;
                if (Physics.Raycast(eye, to / far, out hit, far - 0.5f, 1, QueryTriggerInteraction.Ignore)) continue;
                most = aim; best = i;
            }
            if (best != _looked) LookAt(best);
        }
        if (_looked < 0) return;
        Vector3 from = marks[_looked].position - eye;
        float size = Mathf.Clamp(from.magnitude, 1f, LOOK_FAR) * 0.0011f; // as large to the eye from near and far
        tip.rotation = Quaternion.LookRotation(from);
        tip.localScale = new Vector3(size, size, size);
        tip.position = marks[_looked].position - tip.forward * 0.15f - tip.up * (size * 100f + 0.12f);
    }

    private void LookAt(int mark)
    {
        _looked = mark;
        LineRenderer line = rushLines[rushLines.Length - 1];
        line.enabled = false;
        tip.gameObject.SetActive(mark >= 0);
        if (mark < 0) return;
        tipText.text = About(_markFinding[mark]);
        Line(line, _markFinding[mark], HBGeom.Elevation(_table, _level) * 0.001f + 0.09f);
    }

    private string About(int finding)
    {
        int rule = _found[finding * HBAdvice.FSTRIDE], id = _found[finding * HBAdvice.FSTRIDE + HBAdvice.F_ID], more = 0;
        for (int k = finding + 1; k < findingCount; k++) if (id != 0 && _found[k * HBAdvice.FSTRIDE + HBAdvice.F_ID] == id) more++;
        return "<b>" + HBAdvice.Name(rule) + "</b>\n" + HBAdvice.Says(rule) + "\n<b>" + HBAdvice.Fix(rule) + "</b>\n<size=75%>Held by: " + HBAdvice.Who(rule) + (more > 0 ? " (" + more + " more about this one)" : "") + "</size>";
    }

    /// The worst finding about a record, or -1.
    public int FindingFor(int id)
    {
        if (!on || id == 0) return -1;
        for (int k = 0; k < findingCount; k++) if (_found[k * HBAdvice.FSTRIDE + HBAdvice.F_ID] == id) return k;
        return -1;
    }

    /// Two lines for the beam when it points at a record: the rule and its fix, "" when nothing is wrong.
    public string Tip(int id)
    {
        int k = FindingFor(id);
        return k < 0 ? "" : HBAdvice.Name(_found[k * HBAdvice.FSTRIDE]) + "\n" + HBAdvice.Fix(_found[k * HBAdvice.FSTRIDE]);
    }

    // ---------- words ----------

    private void Panel(string title, string a, string b, string c, string more)
    {
        if (title == panelTitle && a == panelA && b == panelB && c == panelC && more == panelMore) return;
        panelTitle = title; panelA = a; panelB = b; panelC = c; panelMore = more;
        if (bar != null) bar.SendCustomEvent("_FlowPanel");
    }

    // Where the qi of the whole house goes, and the mark, for the board.
    private string Balance()
    {
        return "<b>Whole house: " + HBTopo.Score(_q, _bad[3], _bad[2], _bad[1]) + " of 100</b> (our mark). Of the qi that comes in " + Share(_q[HBTopo.Q_KEPT]) + " stays, " + Share(_q[HBTopo.Q_RUN]) + " runs straight out, " + Share(_q[HBTopo.Q_DOORS] + _q[HBTopo.Q_WINDOWS]) + " leaves by other doors and windows, " + Share(_q[HBTopo.Q_DRAINS]) + " by drains and chimneys.\n";
    }

    private string Share(double v) { return Mathf.RoundToInt((float)(v * 100)) + "%"; }

    private void Words()
    {
        string[] lines = new string[3];
        string board = "<b>Feng shui on this floor</b>\n", title;
        int n = 0, listed = 0, grave = 0, fix = 0, minor = 0, left = 0;
        double cell = _m[HBFlow.SIZE] * 0.001; cell = cell * cell;
        int shut = Mathf.RoundToInt((float)(_m[HBFlow.SEALED] * cell)), stale = Mathf.RoundToInt((float)(_m[HBFlow.DEAD] * cell));
        bool empty = _m[HBFlow.NX] == 0, entered = _m[HBFlow.SOURCES] > 0 && !(_netOk && _q[HBTopo.Q_TOTAL] == 0), house = _netOk && _q[HBTopo.Q_TOTAL] > 0;
        if (empty) { lines[0] = "! Nothing to judge yet\nDraw a room."; n = 1; }
        else if (!entered) { lines[0] = house ? "! Qi cannot get to this floor\nIt needs a stair." : _netOk || _level == HBGeom.LowestLevel(_table) ? "! Qi cannot get in\nAdd a front door." : "! Qi cannot get up here\nIt needs a stair that ends on this floor."; n = 1; }
        else
        {
            if (shut > 0) { lines[n] = "! " + shut + " m2 with no way in\nGive that room a door."; n++; }
            if (stale > 0) { lines[n] = "! " + stale + " m2 cut off by furniture\nLeave a way past it."; n++; }
        }
        for (int i = 0; i < n; i++) board += lines[i].Substring(2) + "\n";
        // each rule once, with how often it was broken
        for (int k = 0; k < findingCount; k++)
        {
            int p = k * HBAdvice.FSTRIDE, rule = _found[p], sev = _found[p + HBAdvice.F_SEV], times = 1;
            if (rule == HBAdvice.NO_WAY_IN && shut > 0) continue; // said above
            if (sev == 3) grave++; else if (sev == 2) fix++; else minor++;
            bool before = false;
            for (int j = 0; j < k; j++) if (_found[j * HBAdvice.FSTRIDE] == rule) before = true;
            if (before) continue;
            for (int j = k + 1; j < findingCount; j++) if (_found[j * HBAdvice.FSTRIDE] == rule) times++;
            string name = HBAdvice.Name(rule) + (times > 1 ? " x" + times : "");
            if (n < 3) { lines[n] = (sev == 1 ? "- " : "! ") + name + "\n" + HBAdvice.Fix(rule); n++; }
            else left += times;
            if (listed < 8) board += "<color=" + (sev == 3 ? "#c02010" : sev == 2 ? "#b05a00" : "#7a6a00") + ">" + name + "</color>. " + HBAdvice.Fix(rule) + "\n";
            listed++;
        }
        if (n == 0) { lines[0] = "+ Nothing against the rules here"; lines[1] = "+ Qi reaches every room"; board += "Nothing against the rules, and qi reaches every room.\n"; }
        else if (findingCount == 0 && entered && n < 3) lines[n] = "+ Nothing else against the rules";
        if (listed > 8) board += "and " + (listed - 8) + " more\n";
        if (house) board += Balance();
        if (grave > 0) title = "Feng shui: " + grave + " serious, " + (fix + minor) + " smaller";
        else if (fix + minor > 0) title = "Feng shui: " + (fix > 0 ? fix + " to fix, " : "") + minor + " minor";
        else title = "Feng shui on this floor";
        for (int i = 0; i < 3; i++) if (lines[i] == null) lines[i] = "";
        if (empty) Panel("", "", "", "", ""); // nothing to judge: the panel stays away, the board says why
        else Panel(title, lines[0], lines[1], lines[2], left > 0 ? "and " + left + " more" : "");
        if (readout == null) return;
        if (!empty && HBAdvice.TooBig(_job)) board += "This floor is too big to judge all of it.\n";
        readout.text = board + "\n<size=80%><color=#2f8f58>Green</color> the way in, <color=#2f78a8>blue</color> gathers, <color=#d05018>orange</color> rushes, <color=#624a8c>violet</color> goes stale, grey no way in.\nThe rules are tradition; the colours are our drawing of it. Not airflow.</size>";
    }
}
