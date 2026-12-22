using System;
using HouseBuilder;
using UdonSharp;
using UnityEngine;

/// Draws the house. Walls and floors are pooled unit cubes, cables and pipes pooled cylinders, and everything
/// with a shape of its own (furniture, doors, windows, stairs, outlets) is one object with one mesh, put
/// together from the solids of HBProps and shared by all equal pieces. Also draws outlines, grips and ghosts.
/// Nothing here is networked: every client builds the same picture from the same table.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class HBView : UdonSharpBehaviour
{
    // A full table (1000 records) always fits: a wall takes one box and up to three more for each opening in it,
    // a pipe one rod, everything else one piece (a stair two). Only walls and floors use boxes, so furniture can
    // never push them out. When there are more different shapes than meshes, a piece is drawn as a stretched
    // standard one: detail goes first, nothing disappears.
    const int MAX_BOXES = 3200, MAX_RODS = 1000, MAX_PROPS = 1100, MAX_STUDS = 700, MAX_MESHES = 300, MAX_GHOSTS = 96, MAX_MARKS = 16, MAX_GRIPS = 8;
    const float BUDGET = 0.0025f; // seconds of work a frame
    const int HIDDEN = 1, XRAY = 2; // how a pooled object was drawn last

    public const int OFF = 0, HOVER = 1, SELECTED = 2, BAD = 3, GOOD = 4; // looks
    const int FRAME = 8, ARROW = 16;

    public GameObject cubePrefab;   // unit cube, box collider
    public GameObject rodPrefab;    // unit cylinder, y from -1 to 1, no collider
    public GameObject propPrefab;   // mesh filter, renderer, box collider
    public GameObject ghostPrefab;  // the same without a collider
    public Transform boxRoot, rodRoot, studRoot, propRoot, markRoot;
    public Material[] materials;    // by HBGeom.M_*
    public Material glassyShell;    // walls and floors while x-ray is on
    public Material propMaterial, propGlass, propShell; // solid, panes of glass, and everything while x-ray is on
    public Material[] markMaterials, ghostMaterials, frameMaterials; // by look: outlines, pieces, walls and floors
    public Material[] gripMaterials; // by look
    public Material areaMaterial, arrowMaterial; // outline on the floor, and the arrow in front of a ghost
    public Mesh[] partMeshes;       // one a shape, by HBGeom.BAR ... HBProps.TAPER, then a thin rod
    public Mesh[] gripMeshes;       // by grip shape: nothing, arrow, four arrows, post, dot, front arrow
    public Mesh[] readyMeshes;      // shapes made ahead by the scene builder
    public long[] readyKeys;
    public Transform head;          // follows the player, set by HBHand

    [NonSerialized] public bool xray, studs;
    [NonSerialized] public int missing, simplified; // solids left out, and pieces drawn as a stretched standard one, in the last drawing

    private int[] _table;
    private int[] _next, _shown, _rodShown;
    private GameObject[] _boxes, _rods, _studs, _props;
    private Renderer[] _boxR, _rodR, _studR, _propR;
    private int _boxCount, _rodCount, _studCount, _propCount;   // objects made so far
    private int _boxLive, _rodLive, _studLive, _propLive;       // objects in use
    private int[] _boxLook, _rodLook, _propLook;                // HIDDEN, XRAY
    private int _phase, _cursor, _n, _emitted, _nb, _nr, _np, _lost, _simple;
    private bool _again;
    private bool _shell;            // first all walls and floors, then what stands between them
    private int _top, _look;        // level shown last, and how the record at hand is drawn
    private int _lookLevel;         // the level _look belongs to
    private int[] _members, _info, _studBoxes;
    private int _studWall, _studN;
    private float _studTimer;
    private int[] _studWalls;

    // shapes
    private int[] _shape, _parts;    // of the record being drawn
    private int[] _shape2, _parts2;  // for ghosts and outlines, which may come in the middle of that
    private double[] _pose;
    private int[] _propIds;
    private float[] _propAt;        // six numbers each: place, direction, slope
    private MeshFilter[] _propF;
    private BoxCollider[] _propC;
    private Mesh[] _meshes;
    private long[] _keys;
    private int[] _used;
    private bool[] _panes;          // mesh has a second part of glass
    private int _meshCount, _tick;
    private Material[] _solidLook, _glassLook, _shellLook, _shellGlassLook;
    private CombineInstance[] _blank;
    // the shape being put together
    private Vector3 _stretch;
    private long _makingKey;
    private Mesh _solidPart, _glassPart;
    private int _making = -1, _made, _madeSolid, _madeGlass, _partCount;
    private CombineInstance[] _solids, _glasses;

    // outlines, grips, ghosts
    private Transform[] _marks, _grips;
    private Transform _area;
    private Renderer[] _markR, _gripR;
    private MeshFilter[] _gripF;
    private int[] _markIds, _markLooks;
    private GameObject[] _ghosts;
    private MeshFilter[] _ghostF;
    private Renderer[] _ghostR;
    private int _ghostCount, _ghostLive;
    private int[] _ghostLook;

    private void Start() { Init(); }

    private void Init()
    {
        if (_next != null) return;
        _next = new int[HBGeom.BSTRIDE * 200];
        _shown = new int[HBGeom.BSTRIDE * MAX_BOXES];
        _rodShown = new int[HBGeom.BSTRIDE * MAX_RODS];
        _boxes = new GameObject[MAX_BOXES]; _boxR = new Renderer[MAX_BOXES]; _boxLook = new int[MAX_BOXES];
        _rods = new GameObject[MAX_RODS]; _rodR = new Renderer[MAX_RODS]; _rodLook = new int[MAX_RODS];
        _studs = new GameObject[MAX_STUDS]; _studR = new Renderer[MAX_STUDS];
        _members = new int[HBFrame.MSTRIDE * 400]; _info = new int[HBFrame.INFO];
        _studBoxes = new int[HBGeom.BSTRIDE * MAX_STUDS];
        _studWalls = new int[6];

        _shape = new int[HBProps.SHAPE]; _shape2 = new int[HBProps.SHAPE]; _parts2 = new int[HBGeom.BSTRIDE * HBProps.MAX_PARTS]; _pose = new double[5];
        _parts = new int[HBGeom.BSTRIDE * HBProps.MAX_PARTS];
        _props = new GameObject[MAX_PROPS]; _propR = new Renderer[MAX_PROPS]; _propLook = new int[MAX_PROPS];
        _propF = new MeshFilter[MAX_PROPS]; _propC = new BoxCollider[MAX_PROPS]; _propIds = new int[MAX_PROPS]; _propAt = new float[MAX_PROPS * 6];
        _meshes = new Mesh[MAX_MESHES]; _keys = new long[MAX_MESHES]; _used = new int[MAX_MESHES]; _panes = new bool[MAX_MESHES];
        _blank = new CombineInstance[1];
        for (int i = 0; i < readyMeshes.Length && i < MAX_MESHES - 40; i++)
        {
            _meshes[i] = readyMeshes[i]; _keys[i] = readyKeys[i]; _panes[i] = readyMeshes[i].subMeshCount > 1;
            _meshCount++;
        }
        _solidLook = new Material[] { propMaterial }; _glassLook = new Material[] { propMaterial, propGlass };
        _shellLook = new Material[] { propShell }; _shellGlassLook = new Material[] { propShell, propShell };

        _marks = new Transform[MAX_MARKS]; _markR = new Renderer[MAX_MARKS]; _markIds = new int[MAX_MARKS]; _markLooks = new int[MAX_MARKS];
        _grips = new Transform[MAX_GRIPS]; _gripR = new Renderer[MAX_GRIPS]; _gripF = new MeshFilter[MAX_GRIPS];
        _ghosts = new GameObject[MAX_GHOSTS]; _ghostF = new MeshFilter[MAX_GHOSTS]; _ghostR = new Renderer[MAX_GHOSTS]; _ghostLook = new int[MAX_GHOSTS];
    }

    /// Draw this table. The work is spread over frames; calling again while busy restarts it.
    public void Show(int[] table)
    {
        Init();
        _table = table;
        if (_phase == 0) { _phase = 1; _cursor = HBSchema.HEADER; _shell = true; _nb = 0; _nr = 0; _np = 0; _n = 0; _emitted = 0; _lost = 0; _simple = 0; _lookLevel = 0; _making = -1; _tick++; }
        else _again = true;
        _studTimer = 0;
        for (int i = 0; i < MAX_MARKS; i++) if (_markIds[i] > 0) PlaceMark(i);
    }

    /// Draws the same table again.
    public void _Again() { Show(_table); }

    public void SetXray(bool on) { xray = on; Show(_table); }
    public void SetStuds(bool on) { studs = on; Show(_table); }

    /// Levels above this one are not drawn. Their colliders stay, so nobody falls through a floor that is only
    /// out of sight. 0 draws every level.
    public void SetTop(int level)
    {
        if (level == _top) return;
        _top = level;
        if (_table != null) Show(_table);
    }

    /// Record id behind a collider this view made, or 0.
    public int IdOf(Transform t)
    {
        if (t == null) return 0;
        Transform p = t.parent;
        if (p != boxRoot && p != propRoot) return 0;
        int i = t.GetSiblingIndex();
        if (p == propRoot) return i < _propLive ? _propIds[i] : 0;
        return i < _boxLive ? _shown[i * HBGeom.BSTRIDE + HBGeom.B_ID] : 0;
    }

    private void Update()
    {
        if (_phase == 0 && !studs) return;
        float stop = Time.realtimeSinceStartup + BUDGET;
        while (_phase != 0 && Time.realtimeSinceStartup < stop) Work();
        if (studs && _phase == 0) StudWork();
    }

    /// Finishes the drawing at once, for pictures taken in the editor.
    public void DrawNow() { while (_phase != 0) Work(); }

    private void Work()
    {
        // one record at a time: its solids first, then one solid at a time onto the pool
        if (_making >= 0) { MakePart(); return; }
        if (_emitted < _n) { Place(_emitted * HBGeom.BSTRIDE); _emitted++; return; }
        int end = HBStore.At(_table[HBSchema.COUNT]);
        if (_cursor < end)
        {
            int o = _cursor, kind = _table[o + HBSchema.KIND];
            _n = 0; _emitted = 0;
            _cursor += HBSchema.STRIDE;
            if (kind == HBSchema.K_LEVEL || (kind == HBSchema.K_WALL || kind == HBSchema.K_FLOOR) != _shell) return;
            if (_table[o + HBSchema.LEVEL] != _lookLevel)
            {
                _lookLevel = _table[o + HBSchema.LEVEL];
                _look = xray ? XRAY : 0;
                if (_top > 0 && HBGeom.Elevation(_table, _lookLevel) > HBGeom.Elevation(_table, _top)) _look += HIDDEN;
            }
            if (HBProps.Shape(_table, o, _shape))
            {
                if (FindMesh(_shape) < 0)
                {
                    if (StartMesh(_shape)) { _cursor = o; return; } // comes back when it is made
                    _simple++;
                }
                PlaceProp(o);
                return;
            }
            if (kind != HBSchema.K_WALL && kind != HBSchema.K_FLOOR && !xray) return; // cables and pipes
            _n = HBProps.WithoutOpenings(_next, 0, HBGeom.RecordBoxes(_table, o, _next, 0));
            if (kind == HBSchema.K_WALL && _table[o + HBSchema.W_ROLE] == HBSchema.ROLE_EXTERIOR && HBProps.Outside(_table, o) < 0) TurnRound();
            return;
        }
        if (_shell) { _shell = false; _cursor = HBSchema.HEADER; return; }
        for (int i = _nb; i < _boxLive; i++) _boxes[i].SetActive(false);
        for (int i = _nr; i < _rodLive; i++) _rods[i].SetActive(false);
        for (int i = _np; i < _propLive; i++) _props[i].SetActive(false);
        _boxLive = _nb; _rodLive = _nr; _propLive = _np;
        if (_lost + _simple > 0 && missing + simplified == 0) Debug.LogWarning("HB: very large house, " + _simple + " pieces drawn simpler, " + _lost + " solids left out");
        missing = _lost; simplified = _simple;
        _phase = 0;
        if (_again) { _again = false; Show(_table); }
    }

    // The outside of a wall is the +x side of its boxes: swap the ends when that looks indoors.
    private void TurnRound()
    {
        for (int i = 0; i < _n; i++)
        {
            int p = i * HBGeom.BSTRIDE, x = _next[p + 3], y = _next[p + 4];
            _next[p + 3] = _next[p + 6]; _next[p + 4] = _next[p + 7];
            _next[p + 6] = x; _next[p + 7] = y;
        }
    }

    private void Place(int p)
    {
        int mat = _next[p + HBGeom.B_MAT];
        bool rod = _next[p] == HBGeom.ROD;
        int slot = rod ? _nr : _nb;
        if (slot >= (rod ? MAX_RODS : MAX_BOXES)) { _lost++; return; }
        int[] shown = rod ? _rodShown : _shown;
        int[] looks = rod ? _rodLook : _boxLook;
        int q = slot * HBGeom.BSTRIDE;
        bool fresh = slot >= (rod ? _rodCount : _boxCount);
        bool active = slot < (rod ? _rodLive : _boxLive);
        if (rod) _nr++; else _nb++;
        bool same = !fresh && active && looks[slot] == _look;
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
        looks[slot] = _look;
        Fit(g.transform, _next, p, 0f);
        r.sharedMaterial = !rod && _look >= XRAY ? glassyShell : materials[mat];
        r.enabled = _look % 2 == 0;
        g.SetActive(true);
    }

    // ---------------------------------------------------------------- pieces with a shape

    private void PlaceProp(int o)
    {
        int m = FindMesh(_shape);
        _stretch = Vector3.one;
        if (m < 0) { m = Nearest(_shape); if (m < 0) { _lost++; return; } _stretch = StretchOf(m, _shape); }
        _used[m] = _tick;
        HBProps.Pose(_table, o, _pose);
        float x = (float)(_pose[0] * 0.001), y = (float)(_pose[2] * 0.001), z = (float)(_pose[1] * 0.001);
        PutProp(_table[o], m, x, y, z, 0f);
        if (_shape[0] == HBSchema.K_STAIR) PutProp(_table[o], -1, x, y, z, Mathf.Atan2(_shape[HBProps.S_H], _shape[HBProps.S_D] + (float)_shape[HBProps.S_D] / (_shape[HBProps.S_EXTRA] - 1)));
    }

    // One object at _pose with mesh m. m = -1 is the ramp people walk up on, a collider without a picture.
    private void PutProp(int id, int m, float x, float y, float z, float slope)
    {
        int slot = _np;
        if (slot >= MAX_PROPS) { _lost++; return; }
        _np++;
        float dx = (float)_pose[3], dz = (float)_pose[4];
        int a = slot * 6;
        Mesh mesh = m < 0 ? null : _meshes[m];
        bool fresh = slot >= _propCount;
        _propIds[slot] = id;
        if (!fresh && _stretch == Vector3.one && _props[slot].transform.localScale == _stretch && slot < _propLive && _propLook[slot] == _look && _propF[slot].sharedMesh == mesh && _propAt[a] == x && _propAt[a + 1] == y && _propAt[a + 2] == z
            && _propAt[a + 3] == dx && _propAt[a + 4] == dz && _propAt[a + 5] == slope) return;
        GameObject g;
        if (fresh)
        {
            g = Instantiate(propPrefab, propRoot, false);
            _props[slot] = g; _propR[slot] = g.GetComponent<Renderer>(); _propF[slot] = g.GetComponent<MeshFilter>(); _propC[slot] = g.GetComponent<BoxCollider>();
            _propCount++;
        }
        else g = _props[slot];
        _propAt[a] = x; _propAt[a + 1] = y; _propAt[a + 2] = z; _propAt[a + 3] = dx; _propAt[a + 4] = dz; _propAt[a + 5] = slope;
        _propLook[slot] = _look;
        _propF[slot].sharedMesh = mesh;
        // plan x, y, z are Unity x, z, y; the piece's own x is its front
        Quaternion turn = Quaternion.LookRotation(new Vector3(-dz, 0, dx));
        Transform t = g.transform;
        BoxCollider c = _propC[slot];
        Renderer r = _propR[slot];
        float w = _shape[HBProps.S_W] * 0.001f, d = _shape[HBProps.S_D] * 0.001f, h = _shape[HBProps.S_H] * 0.001f;
        int kind = _shape[0], type = _shape[HBProps.S_TYPE];
        c.enabled = true;
        c.isTrigger = false;
        if (m < 0)
        {
            // the plane through the edges of the steps, from one tread before the first
            float tread = d / (_shape[HBProps.S_EXTRA] - 1), run = d + tread;
            r.enabled = false;
            t.localScale = Vector3.one;
            t.localRotation = turn * Quaternion.Euler(0, 0, slope * Mathf.Rad2Deg);
            t.localPosition = new Vector3(x, y, z) + turn * new Vector3(-tread * 0.5f, h * 0.5f, 0);
            c.center = new Vector3(0, -0.05f, 0);
            c.size = new Vector3(Mathf.Sqrt(run * run + h * h), 0.1f, w);
            g.SetActive(true);
            return;
        }
        t.localRotation = turn;
        t.localPosition = new Vector3(x, y, z);
        t.localScale = _stretch;
        d /= _stretch.x; h /= _stretch.y; w /= _stretch.z;
        if (kind == HBSchema.K_STAIR) c.enabled = false;
        else if (kind == HBSchema.K_OPENING)
        {
            c.enabled = type != HBSchema.OP_PASSAGE; // the beam goes through an empty doorway
            c.isTrigger = type != HBSchema.OP_WINDOW; // and people through a door
        }
        else if (kind == HBSchema.K_ELECTRICAL || h < 0.05f) c.isTrigger = true;
        c.center = new Vector3(0, h * 0.5f, 0);
        c.size = new Vector3(d, h, w);
        if (_look >= XRAY && kind != HBSchema.K_ELECTRICAL) r.sharedMaterials = _panes[m] ? _shellGlassLook : _shellLook;
        else r.sharedMaterials = _panes[m] ? _glassLook : _solidLook;
        // x-ray is for the pipes and cables: of the rest only what they lead to stays, faintly
        r.enabled = _look % 2 == 0 && (_look < XRAY || kind == HBSchema.K_ELECTRICAL || (kind == HBSchema.K_FURNITURE && HBProps.HasServices(type)));
        g.SetActive(true);
    }

    /// Name of a shape as one number, the same in the scene builder.
    public long KeyOf(int[] s)
    {
        long k = s[HBProps.S_KIND];
        k = k * 64 + s[HBProps.S_TYPE];
        k = k * 32768 + s[HBProps.S_W];
        k = k * 32768 + s[HBProps.S_D];
        k = k * 32768 + s[HBProps.S_H];
        return k * 256 + s[HBProps.S_EXTRA];
    }

    private int FindMesh(int[] s)
    {
        int i = Array.IndexOf(_keys, KeyOf(s));
        return i < _meshCount ? i : -1;
    }

    // Begins the mesh of a shape in a free slot, or in place of the one unused for longest. False when every
    // mesh is on show.
    private bool StartMesh(int[] s)
    {
        int m = Array.IndexOf(_keys, 0L);
        if (m == _meshCount) _meshCount++;
        if (m < 0)
        {
            m = readyMeshes.Length < MAX_MESHES - 40 ? readyMeshes.Length : MAX_MESHES - 40; // ready ones stay
            for (int i = m + 1; i < MAX_MESHES; i++) if (_used[i] < _used[m]) m = i;
            if (_used[m] == _tick) return false;
        }
        _keys[m] = 0;
        _making = m;
        _makingKey = KeyOf(s);
        BeginParts(s);
        return true;
    }

    private void BeginParts(int[] s)
    {
        _partCount = HBProps.Parts(s, _parts);
        int glass = 0;
        for (int i = 0; i < _partCount; i++) if (_parts[i * HBGeom.BSTRIDE + HBGeom.B_MAT] == HBGeom.M_GLASS) glass++;
        _solids = new CombineInstance[_partCount - glass];
        _glasses = new CombineInstance[glass];
        _made = 0; _madeSolid = 0; _madeGlass = 0;
    }

    private void MakePart()
    {
        if (_made < _partCount) { AddPart(); return; }
        _meshes[_making] = Join(_meshes[_making]);
        _panes[_making] = _madeGlass > 0;
        _used[_making] = _tick;
        _keys[_making] = _makingKey;
        _making = -1;
    }

    private void AddPart()
    {
        int p = _made * HBGeom.BSTRIDE, mat = _parts[p + HBGeom.B_MAT], shape = _parts[p];
        CombineInstance c = _blank[0];
        c.mesh = partMeshes[shape == HBGeom.ROD && _parts[p + HBGeom.B_WIDTH] < 60 ? HBProps.SHAPES : shape];
        c.transform = PartMatrix(p);
        c.lightmapScaleOffset = new Vector4(1, 1, (mat + 0.5f) / 64f, 0); // moves the second UV to the colour's column
        if (mat == HBGeom.M_GLASS) { _glasses[_madeGlass] = c; _madeGlass++; } else { _solids[_madeSolid] = c; _madeSolid++; }
        _made++;
    }

    private Mesh Join(Mesh into)
    {
        if (into == null) into = new Mesh();
        if (_madeGlass == 0) { into.CombineMeshes(_solids, true, true, true); return into; }
        if (_solidPart == null) { _solidPart = new Mesh(); _glassPart = new Mesh(); }
        _solidPart.CombineMeshes(_solids, true, true, true);
        _glassPart.CombineMeshes(_glasses, true, true, true);
        CombineInstance[] both = new CombineInstance[2];
        CombineInstance a = _blank[0], b = _blank[0];
        a.mesh = _solidPart; b.mesh = _glassPart;
        both[0] = a; both[1] = b;
        into.CombineMeshes(both, false, false); // two parts, for two materials
        return into;
    }

    /// The mesh of a shape at once, for the scene builder.
    public Mesh Bake(int[] s)
    {
        if (_parts == null) { _parts = new int[HBGeom.BSTRIDE * HBProps.MAX_PARTS]; _blank = new CombineInstance[1]; }
        BeginParts(s);
        while (_made < _partCount) AddPart();
        return Join(null);
    }

    private Matrix4x4 PartMatrix(int p)
    {
        Vector3 a = new Vector3(_parts[p + 3] * 0.001f, _parts[p + 5] * 0.001f, _parts[p + 4] * 0.001f), e = new Vector3(_parts[p + 6] * 0.001f, _parts[p + 8] * 0.001f, _parts[p + 7] * 0.001f);
        float width = _parts[p + 9] * 0.001f;
        if (_parts[p] == HBGeom.ROD) return Matrix4x4.TRS((a + e) * 0.5f, Quaternion.FromToRotation(Vector3.up, e - a), new Vector3(width, (e - a).magnitude, width));
        Vector3 along = new Vector3(e.x - a.x, 0, e.z - a.z);
        return Matrix4x4.TRS((a + e) * 0.5f, Quaternion.LookRotation(along), new Vector3(width, e.y - a.y, along.magnitude));
    }

    // ---------------------------------------------------------------- outlines, grips, ghosts

    /// Outlines a record. slot 0..15; look OFF, HOVER, SELECTED, BAD or GOOD. It follows the record when the
    /// house is drawn again, and hides when the record is gone.
    public void Mark(int slot, int id, int look)
    {
        Init();
        if (look == OFF || id <= 0) { if (_markIds[slot] > 0) _marks[slot].gameObject.SetActive(false); _markIds[slot] = 0; return; }
        if (_markIds[slot] == id && _markLooks[slot] == look) return;
        if (_marks[slot] == null)
        {
            GameObject g = Instantiate(ghostPrefab, markRoot, false);
            _marks[slot] = g.transform; _markR[slot] = g.GetComponent<Renderer>();
            g.GetComponent<MeshFilter>().sharedMesh = partMeshes[HBGeom.BAR];
        }
        _markIds[slot] = id; _markLooks[slot] = look;
        _markR[slot].sharedMaterial = markMaterials[look];
        PlaceMark(slot);
    }

    private void PlaceMark(int slot)
    {
        int o = _table == null ? -1 : HBStore.Find(_table, _markIds[slot]);
        int n = o < 0 ? 0 : HBProps.Envelope(_table, o, _parts2, 0);
        _marks[slot].gameObject.SetActive(n > 0);
        if (n > 0) FitBox(_marks[slot], _parts2, 0, 0.03f);
    }

    /// A handle to grab, drawn at a point of the plan in mm. slot 0..7; shape 0 off, 1 arrow both ways along
    /// (dirX, dirY), 2 arrows four ways, 3 a post for a wall end, 4 a dot for a corner on the floor.
    public void Grip(int slot, int shape, float x, float y, float z, float dirX, float dirY, int look)
    {
        Init();
        if (shape <= 0 && _grips[slot] == null) return;
        if (_grips[slot] == null)
        {
            GameObject g = Instantiate(ghostPrefab, markRoot, false);
            _grips[slot] = g.transform; _gripR[slot] = g.GetComponent<Renderer>(); _gripF[slot] = g.GetComponent<MeshFilter>();
        }
        _grips[slot].gameObject.SetActive(shape > 0);
        if (shape <= 0) return;
        _gripF[slot].sharedMesh = gripMeshes[shape];
        _gripR[slot].sharedMaterial = gripMaterials[look];
        _grips[slot].localPosition = new Vector3(x * 0.001f, z * 0.001f + 0.02f, y * 0.001f);
        if (dirX != 0 || dirY != 0) _grips[slot].localRotation = Quaternion.LookRotation(new Vector3(-dirY, 0, dirX));
    }

    /// A thin yellow rectangle on the floor between two corners of the plan, in mm; on = false hides it.
    public void Area(bool on, float x0, float y0, float x1, float y1, float z)
    {
        Init();
        if (_area == null)
        {
            if (!on) return;
            GameObject g = Instantiate(ghostPrefab, markRoot, false);
            _area = g.transform;
            g.GetComponent<MeshFilter>().sharedMesh = partMeshes[HBGeom.BAR];
            g.GetComponent<Renderer>().sharedMaterial = areaMaterial;
        }
        _area.gameObject.SetActive(on);
        _area.localPosition = new Vector3((x0 + x1) * 0.0005f, z * 0.001f + 0.02f, (y0 + y1) * 0.0005f);
        _area.localScale = new Vector3(Mathf.Abs(x1 - x0) * 0.001f + 0.04f, 0.02f, Mathf.Abs(y1 - y0) * 0.001f + 0.04f);
    }

    /// Draws the record at offset o of any table see-through, as ghosts n and on. look GOOD or HOVER, SELECTED for a
    /// fainter one, BAD. Furniture gets an arrow on the floor in front. Returns the next free n; end with GhostEnd.
    public int Ghost(int n, int[] table, int o, int look)
    {
        Init();
        if (o < 0) return n;
        if (!HBProps.Shape(table, o, _shape2))
        {
            int c = HBProps.WithoutOpenings(_parts2, 0, HBGeom.RecordBoxes(table, o, _parts2, 0));
            for (int i = 0; i < c && n < MAX_GHOSTS; i++)
            {
                int p = i * HBGeom.BSTRIDE;
                GhostAt(n, partMeshes[HBGeom.BAR], false, look + FRAME); // faint with sharp edges: one may stand inside it
                FitBox(_ghosts[n].transform, _parts2, p, 0.01f);
                n++;
            }
            return n;
        }
        if (n + 1 >= MAX_GHOSTS) return n;
        float d = _shape2[HBProps.S_D];
        int m = FindMesh(_shape2), kind = _shape2[0];
        Vector3 scale = Vector3.one;
        if (m < 0)
        {
            // while a size is being dragged the standard piece is stretched; the real one is made when it stands
            m = Nearest(_shape2);
            if (m < 0)
            {
                if (!StartMesh(_shape2)) return n;
                while (_making >= 0) MakePart();
                m = FindMesh(_shape2);
            }
            else
            {
                scale = StretchOf(m, _shape2);
            }
        }
        _used[m] = _tick;
        HBProps.Pose(table, o, _pose);
        Quaternion turn = Quaternion.LookRotation(new Vector3((float)-_pose[4], 0, (float)_pose[3]));
        Vector3 at = new Vector3((float)(_pose[0] * 0.001), (float)(_pose[2] * 0.001), (float)(_pose[1] * 0.001));
        GhostAt(n, _meshes[m], _panes[m], look);
        Transform t = _ghosts[n].transform;
        t.localPosition = at; t.localRotation = turn; t.localScale = scale;
        n++;
        if (kind != HBSchema.K_FURNITURE) return n;
        GhostAt(n, gripMeshes[5], false, look == BAD ? BAD : ARROW);
        t = _ghosts[n].transform;
        t.localPosition = at + turn * new Vector3(d * 0.0005f + 0.1f, 0.02f, 0); t.localRotation = turn; t.localScale = Vector3.one;
        return n + 1;
    }

    /// Hides the ghosts from n on.
    public void GhostEnd(int n)
    {
        Init();
        for (int i = n; i < _ghostLive; i++) _ghosts[i].SetActive(false);
        _ghostLive = n;
    }

    private void GhostAt(int n, Mesh mesh, bool panes, int look)
    {
        if (n >= _ghostCount)
        {
            GameObject g = Instantiate(ghostPrefab, markRoot, false);
            _ghosts[n] = g; _ghostF[n] = g.GetComponent<MeshFilter>(); _ghostR[n] = g.GetComponent<Renderer>();
            _ghostCount++;
        }
        if (_ghostF[n].sharedMesh != mesh || _ghostLook[n] != look)
        {
            _ghostF[n].sharedMesh = mesh;
            _ghostLook[n] = look;
            Material[] pair = panes ? new Material[2] : new Material[1];
            pair[0] = look == ARROW ? arrowMaterial : look >= FRAME ? frameMaterials[look - FRAME] : ghostMaterials[look];
            if (panes) pair[1] = ghostMaterials[look];
            _ghostR[n].sharedMaterials = pair;
        }
        _ghosts[n].SetActive(true);
        if (n >= _ghostLive) _ghostLive = n + 1;
    }

    // How much a finished mesh has to be stretched to the size of a shape.
    private Vector3 StretchOf(int m, int[] s)
    {
        long k = _keys[m] / 256, k1 = k / 32768, k2 = k1 / 32768, k3 = k2 / 32768; // no % on long in Udon
        float h = k - k1 * 32768, d = k1 - k2 * 32768, w = k2 - k3 * 32768;
        return new Vector3(s[HBProps.S_D] / d, s[HBProps.S_H] / h, s[HBProps.S_W] / w);
    }

    // A finished mesh of the same kind of thing in another size, or -1.
    private int Nearest(int[] s)
    {
        long type = (long)s[HBProps.S_KIND] * 64 + s[HBProps.S_TYPE];
        for (int i = 0; i < _meshCount; i++)
        {
            long k = _keys[i];
            if (k / 256 / 32768 / 32768 / 32768 == type && k - k / 256 * 256 == s[HBProps.S_EXTRA]) return i;
        }
        return -1;
    }

    // Like Fit, but with meshes one unit long in every direction, and a run of pipe becomes a box.
    private void FitBox(Transform t, int[] b, int p, float grow)
    {
        Vector3 a = new Vector3(b[p + 3] * 0.001f, b[p + 5] * 0.001f, b[p + 4] * 0.001f), e = new Vector3(b[p + 6] * 0.001f, b[p + 8] * 0.001f, b[p + 7] * 0.001f);
        if (b[p] != HBGeom.ROD) { Fit(t, b, p, grow); return; }
        float width = Mathf.Max(0.025f, b[p + 9] * 0.001f) + grow;
        t.localRotation = Quaternion.FromToRotation(Vector3.up, e - a);
        t.localPosition = (a + e) * 0.5f;
        t.localScale = new Vector3(width, (e - a).magnitude + grow, width);
    }

    /// Lays a unit cube or cylinder over one solid. Plan x, y, z are Unity x, z, y, in metres.
    public void Fit(Transform t, int[] b, int p, float grow)
    {
        Vector3 a = new Vector3(b[p + 3] * 0.001f, b[p + 5] * 0.001f, b[p + 4] * 0.001f), e = new Vector3(b[p + 6] * 0.001f, b[p + 8] * 0.001f, b[p + 7] * 0.001f);
        float width = b[p + 9] * 0.001f;
        if (b[p] != HBGeom.ROD)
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
