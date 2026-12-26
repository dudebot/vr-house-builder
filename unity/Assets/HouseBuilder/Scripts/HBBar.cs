using HouseBuilder;
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

/// The bar of tools. Local to each player. On desktop the shader lays it on the bottom of the view, and wheel and
/// keys drive it. In VR it stands in reach and is worked by beam and trigger. It has no colliders and no canvas:
/// the beam meets it by arithmetic in Aim, so it can neither catch a stroke nor lose a press to VRChat's own menu.
/// It draws what HBHand says and hands presses back through HBHand.Do. The items, their mesh and their pictures
/// are made by Editor/HouseBuilderBar.cs.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
[DefaultExecutionOrder(100)] // after the hand
public class HBBar : UdonSharpBehaviour
{
    // items, in the order the editor builds them
    const int KINDS = 84;                                      // of all tools that have more than one, and the angle of the beam; Editor/HouseBuilderBar.cs counts them
    public const int I_TOOL = 0, I_KIND = HBMenu.TOOLS, I_SLOT = I_KIND + KINDS, I_BEFORE = I_SLOT + 3, I_UNDO = I_SLOT + 4, I_REDO = I_SLOT + 5, I_DOWN = I_SLOT + 6, I_UP = I_SLOT + 7, I_FLOOR = I_SLOT + 8, I_ABOVE = I_SLOT + 9, I_AWAY = I_SLOT + 10, I_WAKE = I_SLOT + 11,
        I_ALLOW = I_SLOT + 12, I_REFUSE = I_SLOT + 13, I_FLOORNO = I_SLOT + 14, FLOORNOS = 9, I_ASK = I_SLOT + 23, I_OFFER = I_SLOT + 24, I_THIRD = I_SLOT + 25, I_ASLEEP = I_SLOT + 26, I_PICK = I_SLOT + 27, I_LESS = I_SLOT + 28, I_MORE = I_SLOT + 29, I_PANEL = I_SLOT + 30, I_SAME = I_SLOT + 31,
        I_TURN = I_SLOT + 32, I_TABD = I_SLOT + 33, I_TABV = I_SLOT + 36, I_ASKSLOT = I_SLOT + 39, I_ASKCOPY = I_SLOT + 40, I_EMPTY = I_SLOT + 41, ITEMS = I_SLOT + 42;
    public const int ARRAY = 136; // ITEMS in HBBar.shader, a multiple of 4. Together with a quarter of it for _Look it has to fit into the 256 vectors an older Quest allows
    public const int PANEL_LETTERS = 420, OFFER_LETTERS = 70; // of the text mesh
    const float TOOL = 84, TOOL_STEP = 90, KIND_STEP = 96, SIDE = 72, SIDE_STEP = 79, LINE = 88;
    const float LOW = 12, KINDS_Y = 149;                       // desktop: units from the bottom edge
    const int ACROSS = 9, LINES = 3;                           // kinds in one row; VR: rows of pieces to be seen at once
    const float UNIT = 0.00085f;                               // VR: metres per unit for a player with eyes at 1.6 m
    const float ASIDE = 62f;                                   // degrees from straight ahead once a tool is picked: its inner edge stays 35 degrees off
    const float AHEAD = 0.55f, BELOW = 0.62f, SLOPE = 48.4f; // like a desk: under the line from a hand to the floor a few metres off
    const float HIGH_AHEAD = 0.83f, HIGH_BELOW = 0.02f;        // view from above: all the work lies 25 to 70 degrees down, so there it hangs at eye level, in front

    public HBHand hand;
    public HBFlowView flow;
    public MeshRenderer skin, letters;
    public MeshFilter lettersMesh;
    public int[] cmds, args;                 // what each item does
    public float[] halfW, halfH;             // its half size in units
    public float[] glyphs;                   // 9 numbers for each letter from space to ~: advance, x0, y0, x1, y1, u0, v0, u1, v1; in ems

    [HideInInspector] public int hover = -1; // item under the beam, -1 none

    private Vector4[] _place, _look;         // as drawn
    private Vector4[] _packed;               // _look as the shader takes it, four items to a vector
    private Vector4[] _placeTo, _lookTo;     // where it is going
    private MaterialPropertyBlock _block;
    private bool _moving, _ready, _onBar, _vr, _hasPanel;
    private int _tool = -1, _kind = -1, _slots;
    private float _kindsUntil, _thirdUntil, _fade;
    private bool _thirdSaid, _kindsUp, _wide;
    private float _leftBar;
    private string _offerWas = "";
    private Vector3[] _verts;
    private Vector2[] _uvs, _halves;
    private float _panelHigh = 100;
    private Color[] _tints;
    private int _lines;

    // where it stands, in the player's own moving space
    private Vector3 _at, _atFrom, _atTo, _root, _head, _head3, _look3;
    private float _yaw, _yawFrom, _yawTo, _rootYaw, _headYaw, _glide = 1, _awaySince = -1, _busyUntil, _scale = 1;
    private bool _placed, _picked, _coming;  // _coming: gliding to the front because the player called it
    private int _side;                       // 0 in front, -1 at the left, 1 at the right
    private float _offBarAt, _slope = SLOPE, _slopeFrom, _slopeTo = SLOPE;
    private bool _high;

    private void Start() { Ready(); }

    private void Ready()
    {
        if (_ready) return;
        _ready = true;
        _place = new Vector4[ARRAY]; _look = new Vector4[ARRAY]; _placeTo = new Vector4[ARRAY]; _lookTo = new Vector4[ARRAY]; _packed = new Vector4[ARRAY / 4];
        _block = new MaterialPropertyBlock();
        int n = (PANEL_LETTERS + OFFER_LETTERS) * 4;
        _verts = new Vector3[n]; _uvs = new Vector2[n]; _halves = new Vector2[n]; _tints = new Color[n];
        Send();
    }

    // ---------------------------------------------------------------- what the hand calls

    /// Something the bar shows has changed.
    public void Refresh()
    {
        Ready();
        _vr = hand.vr;
        if (hand.tool != _tool || hand.kind != _kind || hand.slots != _slots) { _tool = hand.tool; _kind = hand.kind; _slots = hand.slots; Touched(); }
        if (hand.thirdPerson && !_thirdSaid && !_vr) { _thirdSaid = true; _thirdUntil = Time.time + 8f; }
        if (hand.offer != _offerWas) { _offerWas = hand.offer; Offer(_offerWas); }
        Arrange();
    }

    /// Desktop: wheel or key used, keep the kinds up a little longer.
    public void Touched() { _kindsUntil = Time.time + 2.5f; }

    /// Metres along the beam to the bar, or -1. Sets hover.
    public float Aim(Vector3 from, Vector3 dir)
    {
        int was = hover;
        hover = -1; _onBar = false;
        float far = -1;
        // After a pick the next pull belongs to the world. Until the bar stands at its new place, only a tile drawn under
        // the beam at this moment takes one; gaps, edges and the places it leaves or goes to let it through.
        bool parting = _glide < 1 ? !_coming : _picked && _side == 0 && !_high;
        if (_ready && _vr && _placed && !hand.stroke && (_glide >= 1 || parting))
        {
            Vector3 o = transform.InverseTransformPoint(from), d = transform.InverseTransformVector(dir);
            float s = d.z > 0.0001f && o.z < 0 ? -o.z / d.z : 99;
            if (s < 3f)
            {
                float x = o.x + d.x * s, y = o.y + d.y * s;
                for (int i = 0; i < ITEMS; i++)
                {
                    Vector4 p = parting ? _place[i] : _placeTo[i];
                    if (parting)
                    {
                        if (cmds[i] == HBMenu.CMD_NONE || p.w < 0.3f || Mathf.Abs(x - p.x) > halfW[i] * p.z || Mathf.Abs(y - p.y) > halfH[i] * p.z) continue;
                        _onBar = true; hover = i;
                        continue;
                    }
                    float h = halfH[i], py = p.y;
                    if (i == I_PANEL) { h = _panelHigh * 0.5f; py -= h; }
                    if (p.w < 0.05f || Mathf.Abs(x - p.x) > halfW[i] + 5 || Mathf.Abs(y - py) > h + 6) continue;
                    _onBar = true; // gaps between tiles belong to the bar: a near miss must not build behind it
                    if (cmds[i] != HBMenu.CMD_NONE) hover = i;
                }
                // A hand is about as high as the bar, so a beam meant for the floor can cross it. Whoever wants a tile
                // looks at it: the bar takes the beam only near the middle of the view.
                if (_onBar && Vector3.Angle(_look3, transform.TransformPoint(new Vector3(x, y, 0)) - _head3) > (_side != 0 ? 42 : was >= 0 ? 34 : 28)) { _onBar = false; hover = -1; }
                if (_onBar) { far = s; _busyUntil = Time.time + 1f; _offBarAt = Time.time; }
            }
        }
        // While it comes to the front the player wants the bar: a pull at the place it leaves or the one it goes to was
        // perhaps meant for a tile, so the bar takes it and does nothing.
        if (_ready && _vr && _placed && !hand.stroke && _glide < 1 && _coming)
        {
            far = Meets(from, dir, _atFrom, _yawFrom, _slopeFrom);
            if (far < 0) far = Meets(from, dir, _atTo, _yawTo, _slopeTo);
            if (far >= 0) { _onBar = true; if (hover != was && was >= 0) { _lookTo[was].y = 0; _moving = true; } return far; }
        }
        if (_onBar) { _leftBar = Time.time + 1.2f; if (!_wide) { _wide = true; Arrange(); } }
        if (hover != was && _ready) { if (was >= 0) _lookTo[was].y = 0; if (hover >= 0) _lookTo[hover].y = 1; _moving = true; }
        return far;
    }

    /// Metres to the bar as it would stand at another place, or -1.
    private float Meets(Vector3 from, Vector3 dir, Vector3 at, float yaw, float slope)
    {
        Quaternion back = Quaternion.Inverse(Quaternion.Euler(slope, _rootYaw + yaw, 0));
        float unit = 1 / (UNIT * _scale);
        Vector3 o = back * (from - _root - Quaternion.Euler(0, _rootYaw, 0) * at) * unit, d = back * dir * unit;
        if (d.z < 0.0001f || o.z >= 0) return -1;
        float s = -o.z / d.z, x = o.x + d.x * s, y = o.y + d.y * s;
        if (s > 3f || Vector3.Angle(_look3, from + dir * s - _head3) > 42) return -1;
        for (int i = 0; i < ITEMS; i++)
        {
            Vector4 p = _placeTo[i];
            if (i != I_PANEL && p.w > 0.05f && Mathf.Abs(x - p.x) < halfW[i] + 5 && Mathf.Abs(y - p.y) < halfH[i] + 6) return s;
        }
        return -1;
    }

    /// Trigger down. True: the press was for the bar.
    public bool Press()
    {
        if (!_onBar) return false;
        if (hover >= 0)
        {
            int c = cmds[hover], a = args[hover];
            if (c == HBMenu.CMD_KINDSTEP) a *= ACROSS; // the arrows beside the pieces go on by a row
            _place[hover].z *= 0.88f; _moving = true; // it gives a little under the finger
            hand.Do(c, a);
            if (c == HBMenu.CMD_TOOL || c == HBMenu.CMD_KIND || c == HBMenu.CMD_ROW) _picked = true;
        }
        return true;
    }

    /// VR: stand in front of the player now.
    public void Come() { if (_vr && _placed) { _side = 0; _picked = false; Ideal(); Glide(); _coming = true; Arrange(); } }

    /// For tests: where an item stands in the room.
    public Vector3 TilePoint(int cmd, int arg)
    {
        for (int i = 0; i < ITEMS; i++) if (cmds[i] == cmd && args[i] == arg && _placeTo[i].w > 0.05f) return transform.TransformPoint(new Vector3(_placeTo[i].x, _placeTo[i].y, 0));
        return Vector3.zero;
    }

    // ---------------------------------------------------------------- where everything goes

    private void Put(int i, float x, float y, float scale, float alpha, bool chosen, int tone, bool state)
    {
        float st = state ? 1 : 0;
        if (_place[i].w < 0.01f) _place[i] = new Vector4(x, y, scale * 0.8f, 0); // new here: grow in place, do not fly in
        _placeTo[i] = new Vector4(x, y, scale, alpha);
        _look[i] = new Vector4(_look[i].x, _look[i].y, tone, st);
        _lookTo[i] = new Vector4(chosen ? 1 : 0, hover == i ? 1 : 0, tone, st);
    }

    public int FirstKind(int tool)
    {
        int n = I_KIND;
        for (int t = 0; t < tool; t++) if (HBMenu.Kinds(t) > 1) n += HBMenu.Kinds(t);
        return n;
    }

    private void Arrange()
    {
        for (int i = 0; i < ITEMS; i++) { _placeTo[i].w = 0; _lookTo[i].x = 0; _lookTo[i].y = 0; }
        if (_vr) Room();
        else
        {
            View();
            if (hand.asleep) for (int i = 0; i < ITEMS; i++) if (i != I_ASLEEP) _placeTo[i].w *= 0.4f;
        }
        if (_hasPanel && (hand.lit & 1) != 0) Put(I_PANEL, !_vr ? 0 : _side < 0 ? -640 : 640, _vr ? _panelHigh - 40 : LOW + _panelHigh, 1, 1, false, _vr ? 0 : 3, false); // placed by its upper edge
        _moving = true;
    }

    private void Tools(float y, bool on)
    {
        for (int i = 0; i < HBMenu.TOOLS; i++)
        {
            bool chosen = on && i == _tool;
            // grows upward, so it never leaves the screen
            Put(I_TOOL + i, (i - (HBMenu.TOOLS - 1) * 0.5f) * TOOL_STEP, chosen && !_vr ? y + TOOL * 0.05f : y, chosen ? 1.12f : 1, 1, chosen, i == HBMenu.T_DELETE ? 1 : 0, false);
        }
    }

    private void View()
    {
        bool up = Time.time < _kindsUntil || hand.ask || _slots > 0;
        _kindsUp = up;
        bool third = Time.time < _thirdUntil;
        if (hand.allow)
        {
            Put(I_OFFER, -96, KINDS_Y, 1, 1, true, 0, false);
            Put(I_ALLOW, 219, KINDS_Y, 1, 1, false, 0, false);
            Put(I_REFUSE, 315, KINDS_Y, 1, 1, false, 0, false);
        }
        else if (hand.asleep && hand.building) Put(I_ASLEEP, 0, KINDS_Y, 1, 1, false, 0, false);
        else if (third) Put(I_THIRD, 0, KINDS_Y, 1, 1, false, 0, false);
        if (!hand.building) { Put(I_WAKE, 0, LOW + 26, 1, 1, false, 0, false); return; }
        Tools(LOW + TOOL * 0.5f, true);
        float side = (HBMenu.TOOLS - 1) * 0.5f * TOOL_STEP + TOOL * 0.5f + 18 + SIDE * 0.5f, low = LOW + SIDE * 0.5f;
        Put(I_FLOOR, -side - 2 * SIDE_STEP - 24, low, 1, 1, false, 0, false);
        FloorNo(-side - 2 * SIDE_STEP - 24, low);
        if (hand.untouched) Put(I_EMPTY, -side - SIDE_STEP * 0.5f, low, 1, 1, false, 0, false); // nothing to undo yet
        else
        {
            Put(I_UNDO, -side - SIDE_STEP, low, 1, 1, false, 0, false);
            Put(I_TURN, -side, low, 1, 1, false, 0, false);
        }
        Put(I_SAME, side, low, 1, 1, false, 0, false);
        Put(I_ABOVE, side + SIDE_STEP, low, 1, 1, hand.above, 0, false);
        Put(I_AWAY, side + 2 * SIDE_STEP, low, 1, 1, false, 0, false);
        if (hand.allow || hand.asleep || third) return;
        if (hand.ask) { Ask(KINDS_Y); return; }
        if (_slots > 0) { Slots(KINDS_Y); return; }
        int n = HBMenu.Kinds(_tool), start = 0, first = FirstKind(_tool);
        if (n < 2) return;
        if (_tool == HBMenu.T_FURNITURE)
        {
            int row = HBMenu.RowOf(_kind); // one of its three rows at a time
            start = HBMenu.RowFirst(row); n = HBMenu.RowLength(row);
        }
        int show = Mathf.Min(n, _tool == HBMenu.T_FURNITURE ? ACROSS : n);
        int from = Mathf.Clamp(_kind - start - show / 2, 0, n - show);
        for (int k = Mathf.Max(0, from - 1); k < Mathf.Min(n, from + show + 1); k++)
        {
            bool inside = k >= from && k < from + show, chosen = start + k == _kind;
            Kind(first + start + k, start + k, (k - from - (show - 1) * 0.5f) * KIND_STEP, KINDS_Y, inside && (up || chosen) ? 1 : 0, chosen); // the chosen one stays when the row goes
        }
        if (!up) return;
        float edge = show * 0.5f * KIND_STEP + 18; // always there: they teach the keys
        if (_tool == HBMenu.T_FURNITURE) for (int i = 0; i < 3; i++) Put(I_TABD + i, -edge - 60, KINDS_Y + 27 - 27 * i, 1, 1, i == HBMenu.RowOf(_kind), 0, false);
        Put(I_LESS, -edge, KINDS_Y, 1, 1, false, 0, false);
        Put(I_MORE, edge, KINDS_Y, 1, 1, false, 0, false);
    }

    private void Kind(int item, int k, float x, float y, float alpha, bool chosen)
    {
        bool state = false;
        if (_tool == HBMenu.T_HOUSE)
        {
            int bit = k == HBMenu.H_FLOW ? 1 : k == HBMenu.H_INSIDE ? 2 : k == HBMenu.H_STUDS ? 4 : k == HBMenu.H_SERVICES ? 24 : k == HBMenu.H_WHO ? 32 : 0;
            if (k == HBMenu.H_WHO && !hand.host) alpha *= 0.4f; // not theirs to say
            state = (hand.lit & bit) != 0;
        }
        Put(item, x, chosen && !_vr ? y + 2 : y, chosen ? 1.1f : 1, alpha, chosen, 0, state);
    }

    private void FloorNo(float x, float y) { Put(I_FLOORNO + Mathf.Clamp(hand.floorNo, 1, FLOORNOS) - 1, x, y, 1, 1, false, 0, false); }

    private bool Full(int slot) { return slot < HBMenu.SLOTS && (hand.slotsFull >> slot & 1) != 0; }

    /// The tile whose second press is awaited.
    private int Asked()
    {
        if (_slots > 0) return hand.slot >= HBMenu.SLOTS ? I_BEFORE : I_SLOT + hand.slot;
        if (_tool == HBMenu.T_HOUSE && (_kind == HBMenu.H_EXAMPLE || _kind == HBMenu.H_EMPTY || _kind == HBMenu.H_REMOVE)) return FirstKind(HBMenu.T_HOUSE) + _kind;
        return I_UP; // up from the top floor: copy it?
    }

    private void Question(float x, float y)
    {
        int i = Asked();
        Put(i == I_UP ? I_ASKCOPY : _slots == 1 ? I_ASKSLOT : I_ASK, x, y, 1, 1, true, 2, _slots == 0 && _kind == HBMenu.H_REMOVE);
    }

    private void Ask(float y)
    {
        int i = Asked();
        if (i == I_UP) i = FirstKind(HBMenu.T_HOUSE) + HBMenu.H_COPYUP; // desktop has no tile of its own for it
        Put(i, -217, y, 1, 1, true, 2, _slots > 0 && Full(hand.slot));
        Question(51, y);
    }

    /// VR: the tile stays under the beam, for the second pull, and turns the colour of the question above it.
    private void AskHere(float y)
    {
        int i = Asked();
        Vector4 p = _placeTo[i];
        Put(i, p.x, p.y, p.z, 1, true, 2, _lookTo[i].w > 0.5f);
        Question(0, y);
    }

    private void Slots(float y)
    {
        int n = _slots == 2 ? HBMenu.SLOTS + 1 : HBMenu.SLOTS;
        for (int i = 0; i < n; i++) Put(i == HBMenu.SLOTS ? I_BEFORE : I_SLOT + i, (i - (n - 1) * 0.5f) * KIND_STEP, y, hand.slot == i ? 1.1f : 1, 1, hand.slot == i, 0, Full(i));
    }

    /// VR: everything is a tile to pull on. Furniture shows three rows of its pieces at once, the arrows beside them bring the others.
    private void Room()
    {
        bool on = hand.building;
        float y = -86;
        Tools(0, on);
        if (hand.untouched) Put(I_EMPTY, -315 + SIDE_STEP * 0.5f, y, 1, 1, false, 0, false);
        else
        {
            Put(I_UNDO, -315, y, 1, 1, false, 0, false);
            Put(I_REDO, -236, y, 1, 1, false, 0, false);
        }
        Put(I_DOWN, -137, y, 1, hand.floorNo > 1 ? 1 : 0.35f, false, 0, false);
        FloorNo(-39, y);
        Put(I_UP, 59, y, 1, 1, false, 0, false); // on the top floor it offers to copy that floor up
        Put(I_ABOVE, 157, y, 1, 1, hand.above, 0, false);
        Put(I_SAME, 236, y, 1, 1, false, 0, false);
        if (on) Put(I_AWAY, 315, y, 1, 1, false, 0, false);
        y = 91;
        if (hand.allow)
        {
            Put(I_OFFER, -96, y, 1, 1, true, 0, false);
            Put(I_ALLOW, 219, y, 1, 1, false, 0, false);
            Put(I_REFUSE, 315, y, 1, 1, false, 0, false);
            y += LINE;
        }
        if (!on) { Put(I_PICK, 0, y, 1, 1, false, 0, false); return; }
        y = Kinds(y);
        if (hand.ask) AskHere(y);
    }

    /// Rows of kinds from y up. Returns where the next row would go.
    private float Kinds(float y)
    {
        if (_slots > 0) { Slots(y); return y + LINE; }
        int n = HBMenu.Kinds(_tool), first = FirstKind(_tool);
        if (n < 2) return y;
        if (_tool == HBMenu.T_FURNITURE)
        {
            int row = HBMenu.RowOf(_kind), start = HBMenu.RowFirst(row), count = HBMenu.RowLength(row), lines = (count + ACROSS - 1) / ACROSS;
            for (int i = 0; i < 3; i++) Put(I_TABV + i, (i - 1) * 140, y - 6, 1, 1, i == row, 0, false);
            y += 76;
            // Three lines of pieces, each one pull away, but only while the beam is on the bar: all the time they
            // would hide the very floor the furniture goes on. The line with the chosen piece is always the lowest.
            int home = (_kind - start) / ACROSS;
            if (lines > LINES)
            {
                float edge = ACROSS * 0.5f * KIND_STEP + 18;
                Put(I_LESS, -edge, y, 1, 1, false, 0, false);
                Put(I_MORE, edge, y, 1, 1, false, 0, false);
            }
            for (int k = 0; k < count; k++)
            {
                int line = (k / ACROSS - home + lines) % lines, inLine = Mathf.Min(ACROSS, count - k / ACROSS * ACROSS);
                if (line >= LINES || (line > 0 && !_wide)) continue;
                Kind(first + start + k, start + k, (k % ACROSS - (inLine - 1) * 0.5f) * KIND_STEP, y + line * LINE, 1, start + k == _kind);
            }
            return y + (_wide ? Mathf.Min(lines, LINES) : 1) * LINE;
        }
        if (_tool == HBMenu.T_HOUSE) n++; // the angle of the beam matters in VR only
        int across = n > ACROSS ? (n + 1) / 2 : n;
        for (int k = 0; k < n; k++)
        {
            int r = n > across ? 1 - k / across : 0, inRow = Mathf.Min(across, n - k / across * across);
            Kind(first + k, k, (k % across - (inRow - 1) * 0.5f) * KIND_STEP, y + r * LINE, 1, k == _kind);
        }
        return y + (n > across ? 2 : 1) * LINE;
    }

    // ---------------------------------------------------------------- every frame

    public override void PostLateUpdate()
    {
        if (!_ready || hand == null) return;
        if (_vr)
        {
            Follow();
            // In front it stands between hand and floor. So once a tool is picked, or work begins, it makes way to the side of the other hand.
            bool right = hand.pointer == null || hand.pointer.right;
            int side = right ? -1 : 1;
            if (hand.above != _high && !hand.stroke)
                High(hand.above, hand.building ? side : 0);
            bool make = _high ? false : _side == 0 ? (_picked && Time.time - _offBarAt > 0.15f) || hand.stroke : _side != side;
            if (make && hand.building && !hand.stroke && _glide >= 1) Aside(side);
            if (_side == 0 && hand.stroke) _picked = true;
            if (_wide && (Time.time > _leftBar || hand.stroke)) { _wide = false; Arrange(); }
        }
        else if (_kindsUp && Time.time > _kindsUntil && !hand.ask && _slots == 0) Arrange(); // the row has had its time
        if (_thirdUntil > 0 && Time.time > _thirdUntil) { _thirdUntil = 0; Arrange(); }
        Step(Time.deltaTime);
    }

    public void Step(float dt)
    {
        float fade = _vr && hand.stroke ? 0.25f : 1;
        if (_fade != fade) { _fade = Mathf.MoveTowards(_fade, fade, dt * 6); _moving = true; }
        if (!_moving) return;
        float k = 1 - Mathf.Exp(-dt * 20);
        bool still = _fade == fade;
        for (int i = 0; i < ITEMS; i++)
        {
            Vector4 a = _place[i], b = _placeTo[i];
            if (a.w == 0 && b.w == 0) continue;
            Vector4 la = _look[i], lb = _lookTo[i];
            if ((a - b).sqrMagnitude + (la - lb).sqrMagnitude < 0.0004f) { _place[i] = b; _look[i] = lb; continue; }
            still = false;
            _place[i] = Vector4.Lerp(a, b, k);
            _look[i] = Vector4.Lerp(la, lb, k);
        }
        _moving = !still;
        Send();
    }

    private void Send()
    {
        _block.SetVectorArray("_Place", _place);
        for (int i = 0; i < ARRAY; i += 4) _packed[i / 4] = new Vector4(Pack(i), Pack(i + 1), Pack(i + 2), Pack(i + 3));
        _block.SetVectorArray("_Look", _packed);
        _block.SetFloat("_Hud", _vr ? 0 : 1);
        _block.SetFloat("_Fade", _fade);
        skin.SetPropertyBlock(_block);
        letters.SetPropertyBlock(_block);
        letters.enabled = _place[I_PANEL].w > 0 || _place[I_OFFER].w > 0;
    }

    /// Chosen and pointed at in 256 steps each, tone and state, in one number: HBBar.shader takes it apart, HBTapMenu makes the same.
    private float Pack(int i)
    {
        if (i >= ITEMS || _place[i].w < 0.004f) return 0;
        Vector4 l = _look[i];
        return l.z + (l.w > 0.5f ? 4 : 0) + 8 * Mathf.Round(l.x * 255) + 2048 * Mathf.Round(l.y * 255);
    }

    // ---------------------------------------------------------------- VR: standing in reach

    /// Kept in the player's own space (the play area), so walking with the stick and snap turns carry it along
    /// rigidly; only the player's real movements make it glide after them.
    private void Follow()
    {
        VRCPlayerApi me = Networking.LocalPlayer;
        if (!Utilities.IsValid(me)) return;
        VRCPlayerApi.TrackingData root = me.GetTrackingData(VRCPlayerApi.TrackingDataType.Origin);
        VRCPlayerApi.TrackingData head = me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        Stand(root.position, root.rotation.eulerAngles.y, head.position, head.rotation * Vector3.forward, me.GetAvatarEyeHeightAsMeters(), Time.time, Time.deltaTime);
    }

    public void Stand(Vector3 root, float rootYaw, Vector3 head, Vector3 look, float eyes, float now, float dt)
    {
        _root = root; _rootYaw = rootYaw; _head3 = head; _look3 = look;
        Quaternion back = Quaternion.Euler(0, -_rootYaw, 0);
        _scale = Mathf.Clamp(eyes / 1.6f, 0.15f, 5f);
        _head = back * (head - _root);
        look = back * look;
        if (look.x * look.x + look.z * look.z > 0.03f) _headYaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg; // straight down has no direction: keep the last
        if (!_placed) { _placed = true; Ideal(); _at = _atTo; _yaw = _yawTo; _slope = _slopeTo; }
        if (_glide < 1)
        {
            _glide = Mathf.Min(1, _glide + dt / 0.3f);
            float e = _glide * _glide * (3 - 2 * _glide);
            _slope = Mathf.Lerp(_slopeFrom, _slopeTo, e);
            _at = Vector3.Lerp(_atFrom, _atTo, e); _yaw = Mathf.LerpAngle(_yawFrom, _yawTo, e);
        }
        else
        {
            Vector3 eyesThen = _at - Quaternion.Euler(0, _yaw, 0) * Seat() * _scale; // where the head was when it was put here
            bool away = Mathf.Abs(Mathf.DeltaAngle(_headYaw + _side * ASIDE, _yaw)) > 50 || (_head - eyesThen).magnitude > 0.8f * _scale;
            // Turned towards it and looking down: they may be reaching for it, so it waits, but not for ever.
            bool reach = look.y < -0.45f && Mathf.Abs(Mathf.DeltaAngle(_headYaw, _yaw)) < 40;
            // Turned beyond it: nobody reaches that way, so it goes on at once.
            bool passed = _side != 0 && Mathf.DeltaAngle(_headYaw, _yaw) * _side < -25;
            if (hand.stroke) _busyUntil = now + 1f;
            if (!away) _awaySince = -1;
            else if (_awaySince < 0) _awaySince = now;
            else if (now - _awaySince > (reach ? 2f : passed ? 0.1f : 0.5f) && now > _busyUntil) { Ideal(); Glide(); }
        }
        transform.SetPositionAndRotation(_root + Quaternion.Euler(0, _rootYaw, 0) * _at, Quaternion.Euler(_slope, _rootYaw + _yaw, 0)); // square to the line from the eyes
        transform.localScale = Vector3.one * (UNIT * _scale);
    }

    /// Into the view from above, or back down.
    public void High(bool on, int side) { _high = on; Aside(on ? 0 : side); }

    private Vector3 Seat() { return _high ? new Vector3(0, -HIGH_BELOW, HIGH_AHEAD) : new Vector3(0, -BELOW, AHEAD); }

    private void Ideal()
    {
        _yawTo = _headYaw + _side * ASIDE;
        _atTo = _head + Quaternion.Euler(0, _yawTo, 0) * Seat() * _scale;
        _slopeTo = _high ? 2f : SLOPE;
    }

    public void Aside(int side) { _side = side; _picked = false; Ideal(); Glide(); Arrange(); }

    private void Glide() { _atFrom = _at; _yawFrom = _yaw; _slopeFrom = _slope; _glide = 0; _awaySince = -1; _coming = false; }

    // ---------------------------------------------------------------- text that is not known beforehand

    /// The short feng shui list beside the bar, shown while Chi flow is on. Each line is a name, a line break and what
    /// to do about it. "! " in front gives it a red dot, "- " a yellow one (minor), "+ " a green one. All empty: no panel. The plate fits the text.
    public void Panel(string title, string a, string b, string c, string more)
    {
        Ready();
        _hasPanel = a.Length + b.Length + c.Length > 0;
        const float X = -138, WIDE = 291;
        Color soft = new Color(0.62f, 0.7f, 0.75f, 1);
        float y = -24; // down from the plate's upper edge
        int n = Write(1, PANEL_LETTERS, title, -152, y, 17, 305, 1, Color.white);
        y -= 24;
        for (int i = 0; i < 3; i++)
        {
            string s = i == 0 ? a : i == 1 ? b : c;
            if (s.Length == 0) continue;
            bool bad = s.StartsWith("! "), good = s.StartsWith("+ "), minor = s.StartsWith("- ");
            if (bad || good || minor) { Dot(n, -147, y + 5, minor ? new Color(1, 0.65f, 0.03f, 1) : bad ? new Color(1, 0.15f, 0.08f, 1) : new Color(0.1f, 0.75f, 0.2f, 1)); n++; s = s.Substring(2); }
            int cut = s.IndexOf("\n");
            string fix = cut < 0 ? "" : s.Substring(cut + 1);
            if (cut >= 0) s = s.Substring(0, cut);
            n = Write(n, PANEL_LETTERS, s, X, y, 15.5f, WIDE, 2, Color.white);
            y -= _lines * 18;
            if (fix.Length > 0) { n = Write(n, PANEL_LETTERS, fix, X, y, 14.5f, WIDE, 2, soft); y -= _lines * 17; }
            y -= 6;
        }
        if (more.Length > 0) { n = Write(n, PANEL_LETTERS, more, X, y, 14.5f, WIDE, 1, soft); y -= 18; }
        Blank(n, PANEL_LETTERS);
        _panelHigh = 6 - y;
        Plate(165, _panelHigh * 0.5f);
        Upload();
        if (hand != null) Arrange();
    }

    /// The panel's plate, the first four corners of the letters' mesh.
    private void Plate(float w, float h)
    {
        for (int i = 0; i < 4; i++)
        {
            float x = i < 2 ? -w - 10 : w + 10, y = i == 1 || i == 2 ? h + 10 : -h - 10;
            _verts[i] = new Vector3(x, y - h, 0); _uvs[i] = new Vector2(x, y); _tints[i] = Color.white; _halves[i] = new Vector2(w, h);
        }
    }

    /// The flow view has new findings.
    public void _FlowPanel() { Panel(flow.panelTitle, flow.panelA, flow.panelB, flow.panelC, flow.panelMore); }

    private void Offer(string s)
    {
        int end = PANEL_LETTERS + OFFER_LETTERS;
        Blank(Write(PANEL_LETTERS, end, s, -240, 7, 20, 480, 1, Color.white), end);
        Upload();
    }

    private void Dot(int n, float x, float y, Color tint)
    {
        for (int i = 0; i < 4; i++)
        {
            float a = i < 2 ? -6 : 6, b = i == 1 || i == 2 ? 6 : -6;
            _verts[n * 4 + i] = new Vector3(x + a, y + b, 3); _uvs[n * 4 + i] = new Vector2(a, b); _tints[n * 4 + i] = tint;
        }
    }

    private void Blank(int from, int to) { for (int i = from * 4; i < to * 4; i++) _verts[i] = new Vector3(0, 0, 2); }

    private void Upload()
    {
        Mesh m = lettersMesh.mesh;
        m.vertices = _verts; m.uv = _uvs; m.uv3 = _halves; m.colors = _tints;
        m.bounds = new Bounds(Vector3.zero, Vector3.one * 1000000f);
        _moving = true;
    }

    /// Lays out s from letter n on, first baseline at y, broken at spaces into at most `lines` lines. Returns the next letter.
    private int Write(int n, int end, string s, float x0, float y, float size, float wide, int lines, Color tint)
    {
        float x = x0;
        int line = 1, len = s.Length;
        for (int i = 0; i < len; i++)
        {
            if (s[i] == '\n') { if (line == lines) break; line++; x = x0; y -= size * 1.17f; continue; }
            int ch = s[i] - 32;
            if (ch < 0 || ch > 94) ch = 31; // ?
            if (ch == 0 && line < lines)
            {
                float w = 0;
                for (int j = i; j < len && (j == i || (s[j] != ' ' && s[j] != '\n')); j++) w += glyphs[Mathf.Clamp(s[j] - 32, 0, 94) * 9] * size;
                if (x + w - x0 > wide) { line++; x = x0; y -= size * 1.17f; continue; }
            }
            int g = ch * 9;
            if (ch > 0 && n < end && x + glyphs[g] * size - x0 <= wide)
            {
                int v = n * 4;
                float l = x + glyphs[g + 1] * size, b = y + glyphs[g + 2] * size, r = x + glyphs[g + 3] * size, t = y + glyphs[g + 4] * size;
                _verts[v] = new Vector3(l, b, 2); _verts[v + 1] = new Vector3(l, t, 2); _verts[v + 2] = new Vector3(r, t, 2); _verts[v + 3] = new Vector3(r, b, 2);
                _uvs[v] = new Vector2(glyphs[g + 5], glyphs[g + 6]); _uvs[v + 1] = new Vector2(glyphs[g + 5], glyphs[g + 8]); _uvs[v + 2] = new Vector2(glyphs[g + 7], glyphs[g + 8]); _uvs[v + 3] = new Vector2(glyphs[g + 7], glyphs[g + 6]);
                _tints[v] = tint; _tints[v + 1] = tint; _tints[v + 2] = tint; _tints[v + 3] = tint;
                n++;
            }
            x += glyphs[g] * size;
        }
        _lines = line;
        return n;
    }
}
