using System;
using HouseBuilder;
using UdonSharp;
using UnityEngine;

/// Draws the house with pooled unit cubes and cylinders that share a few instanced materials.
/// Nothing here is networked: every client builds the same picture from the same table.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class HBView : UdonSharpBehaviour
{
    const int MAX_BOXES = 1600, MAX_RODS = 500, MAX_STUDS = 700;
    const float BUDGET = 0.0025f; // seconds of work a frame

    public GameObject cubePrefab;   // unit cube, box collider
    public GameObject rodPrefab;    // unit cylinder, y from -1 to 1, no collider
    public Transform boxRoot, rodRoot, studRoot;
    public Material[] materials;    // by HBGeom.M_*
    public Material glassyShell;    // walls, floors and doors while x-ray is on
    public Transform head;          // follows the player, set by HBHand

    [NonSerialized] public bool xray, studs;

    private int[] _table;
    private int[] _next, _shown, _rodShown;
    private GameObject[] _boxes, _rods, _studs;
    private Renderer[] _boxR, _rodR, _studR;
    private int _boxCount, _rodCount, _studCount;   // objects made so far
    private int _boxLive, _rodLive, _studLive;      // objects in use
    private int _phase, _cursor, _n, _emitted, _nb, _nr;
    private bool _again;
    private bool _drawnXray;
    private int[] _members, _info, _studBoxes;
    private int _studWall, _studN;
    private float _studTimer;
    private int[] _studWalls;

    private void Start() { Init(); }

    private void Init()
    {
        if (_next != null) return;
        _next = new int[HBGeom.BSTRIDE * 200];
        _shown = new int[HBGeom.BSTRIDE * MAX_BOXES];
        _rodShown = new int[HBGeom.BSTRIDE * MAX_RODS];
        _boxes = new GameObject[MAX_BOXES]; _boxR = new Renderer[MAX_BOXES];
        _rods = new GameObject[MAX_RODS]; _rodR = new Renderer[MAX_RODS];
        _studs = new GameObject[MAX_STUDS]; _studR = new Renderer[MAX_STUDS];
        _members = new int[HBFrame.MSTRIDE * 400]; _info = new int[HBFrame.INFO];
        _studBoxes = new int[HBGeom.BSTRIDE * MAX_STUDS];
        _studWalls = new int[6];
    }

    /// Draw this table. The work is spread over frames; calling again while busy restarts it.
    public void Show(int[] table)
    {
        Init();
        _table = table;
        if (_phase == 0) { _phase = 1; _cursor = HBSchema.HEADER; _nb = 0; _nr = 0; _n = 0; _emitted = 0; }
        else _again = true;
        _studTimer = 0;
    }

    public void SetXray(bool on) { xray = on; Show(_table); }
    public void SetStuds(bool on) { studs = on; Show(_table); }

    /// Record id behind a collider this view made, or 0.
    public int IdOf(Transform t)
    {
        if (t == null || t.parent != boxRoot) return 0;
        int i = t.GetSiblingIndex();
        return i < _boxLive ? _shown[i * HBGeom.BSTRIDE + HBGeom.B_ID] : 0;
    }

    private void Update()
    {
        if (_phase == 0 && !studs) return;
        float stop = Time.realtimeSinceStartup + BUDGET;
        while (_phase != 0 && Time.realtimeSinceStartup < stop) Work();
        if (studs && _phase == 0) StudWork();
    }

    private void Work()
    {
        // one record at a time: its solids first, then one solid at a time onto the pool
        if (_emitted < _n) { Place(_emitted * HBGeom.BSTRIDE); _emitted++; return; }
        int end = HBStore.At(_table[HBSchema.COUNT]);
        if (_cursor < end)
        {
            _n = HBGeom.RecordBoxes(_table, _cursor, _next, 0);
            _emitted = 0;
            _cursor += HBSchema.STRIDE;
            return;
        }
        for (int i = _nb; i < _boxLive; i++) _boxes[i].SetActive(false);
        for (int i = _nr; i < _rodLive; i++) _rods[i].SetActive(false);
        _boxLive = _nb; _rodLive = _nr;
        _drawnXray = xray;
        _phase = 0;
        if (_again) { _again = false; Show(_table); }
    }

    private void Place(int p)
    {
        int mat = _next[p + HBGeom.B_MAT];
        bool rod = _next[p] == HBGeom.ROD;
        int slot = rod ? _nr : _nb;
        if (slot >= (rod ? MAX_RODS : MAX_BOXES)) return;
        int[] shown = rod ? _rodShown : _shown;
        int q = slot * HBGeom.BSTRIDE;
        bool fresh = slot >= (rod ? _rodCount : _boxCount);
        bool active = slot < (rod ? _rodLive : _boxLive);
        if (rod) _nr++; else _nb++;
        bool same = !fresh && active && _drawnXray == xray;
        for (int i = 0; i < HBGeom.BSTRIDE && same; i++) if (shown[q + i] != _next[p + i]) same = false;
        if (same) return;
        GameObject g;
        Renderer r;
        if (fresh)
        {
            g = Instantiate(rod ? rodPrefab : cubePrefab, rod ? rodRoot : boxRoot, false);
            r = g.GetComponent<Renderer>();
            if (rod) { _rods[slot] = g; _rodR[slot] = r; _rodCount++; } else { _boxes[slot] = g; _boxR[slot] = r; _boxCount++; }
        }
        else { g = rod ? _rods[slot] : _boxes[slot]; r = rod ? _rodR[slot] : _boxR[slot]; }
        for (int i = 0; i < HBGeom.BSTRIDE; i++) shown[q + i] = _next[p + i];
        Fit(g.transform, _next, p, 0f);
        bool service = mat >= HBGeom.M_CABLE && mat <= HBGeom.M_VENT;
        r.sharedMaterial = xray && !service && mat != HBGeom.M_GLASS ? glassyShell : materials[mat];
        r.enabled = !service || xray;
        if (!rod)
        {
            Collider c = g.GetComponent<Collider>();
            c.enabled = !service || xray;
            c.isTrigger = service || mat == HBGeom.M_DOOR || mat == HBGeom.M_ENTRY; // doors let people through
        }
        g.SetActive(true);
    }

    /// Lays a unit cube or cylinder over one solid. Plan x, y, z are Unity x, z, y, in metres.
    public void Fit(Transform t, int[] b, int p, float grow)
    {
        Vector3 a = new Vector3(b[p + 3] * 0.001f, b[p + 5] * 0.001f, b[p + 4] * 0.001f), e = new Vector3(b[p + 6] * 0.001f, b[p + 8] * 0.001f, b[p + 7] * 0.001f);
        float width = b[p + 9] * 0.001f;
        if (b[p] == HBGeom.BAR)
        {
            Vector3 along = new Vector3(e.x - a.x, 0, e.z - a.z);
            float len = along.magnitude;
            t.localRotation = len > 0.0001f ? Quaternion.LookRotation(along) : Quaternion.identity;
            t.localPosition = (a + e) * 0.5f;
            t.localScale = new Vector3(width + grow, e.y - a.y + grow, len + grow);
            return;
        }
        Vector3 d = e - a;
        t.localRotation = Quaternion.FromToRotation(Vector3.up, d);
        t.localPosition = (a + e) * 0.5f;
        width = Mathf.Max(0.025f, width);
        t.localScale = new Vector3(width, d.magnitude * 0.5f, width);
    }

    // Studs of the few walls around the player: a whole house of studs is too much for a headset.
    private void StudWork()
    {
        if (_studWall < 0 || _studWall >= _studWalls.Length)
        {
            _studTimer -= Time.deltaTime;
            if (_studTimer > 0) return;
            _studTimer = 1f;
            PickWalls();
            _studWall = 0; _studN = 0;
            return;
        }
        int o = _studWalls[_studWall] > 0 ? HBStore.Find(_table, _studWalls[_studWall]) : -1;
        _studWall++;
        if (o >= 0)
        {
            int from = _studN;
            int members = HBFrame.FrameWall(_table, o, _members, _info);
            _studN = HBFrame.StudBoxes(_table, o, _members, members, _studBoxes, from);
            for (int i = from; i < _studN; i++)
            {
                if (i >= _studCount)
                {
                    _studs[i] = Instantiate(cubePrefab, studRoot, false);
                    _studR[i] = _studs[i].GetComponent<Renderer>();
                    _studs[i].GetComponent<Collider>().enabled = false;
                    _studCount++;
                }
                Fit(_studs[i].transform, _studBoxes, i * HBGeom.BSTRIDE, 0f);
                _studR[i].sharedMaterial = materials[_studBoxes[i * HBGeom.BSTRIDE + HBGeom.B_MAT]];
                _studs[i].SetActive(true);
            }
        }
        if (_studWall < _studWalls.Length) return;
        for (int i = _studN; i < _studLive; i++) _studs[i].SetActive(false);
        _studLive = _studN;
    }

    private void PickWalls()
    {
        Vector3 at = transform.InverseTransformPoint(head.position);
        double x = at.x * 1000.0, y = at.z * 1000.0;
        double[] s = new double[1], best = new double[_studWalls.Length];
        for (int i = 0; i < best.Length; i++) { best[i] = 6000; _studWalls[i] = 0; }
        int end = HBStore.At(_table[HBSchema.COUNT]);
        int z = (int)(at.y * 1000f);
        for (int w = HBSchema.HEADER; w < end; w += HBSchema.STRIDE)
        {
            if (_table[w + HBSchema.KIND] != HBSchema.K_WALL) continue;
            int bottom = HBGeom.Elevation(_table, _table[w + HBSchema.LEVEL]);
            if (z < bottom - 300 || z > bottom + _table[w + HBSchema.W_HEIGHT] + 300) continue;
            double d = HBRules.WallDistance(_table, w, x, y, s);
            for (int i = 0; i < best.Length; i++)
            {
                if (d >= best[i]) continue;
                for (int k = best.Length - 1; k > i; k--) { best[k] = best[k - 1]; _studWalls[k] = _studWalls[k - 1]; }
                best[i] = d; _studWalls[i] = _table[w];
                break;
            }
        }
    }

    public void HideStuds()
    {
        for (int i = 0; i < _studLive; i++) _studs[i].SetActive(false);
        _studLive = 0; _studWall = -1; _studTimer = 0;
    }
}
