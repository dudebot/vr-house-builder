using System;
using HouseBuilder;
using TMPro;
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

/// The builder: which tool is chosen, what the beam is on, and what a press, a drag and a release do.
/// docs/UX.md is the description; the names of states and strokes here are the ones used there.
/// It is not synced, so every player has their own. HBPointer brings the input, HBBar shows the tools,
/// HBHouse carries the finished edits to everybody.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class HBHand : UdonSharpBehaviour
{
    // states
    public const int AWAY = 0, IDLE = 1, HOVER = 2, PRESSED = 3, DRAGGING = 4, PINNED = 5;
    // what a press takes hold of
    public const int V_NONE = 0, V_DRAW = 1, V_WALL = 2, V_END = 3, V_OPEN = 4, V_SLIDE = 5, V_EDGE = 6, V_PIECE = 7, V_SET = 8, V_MOVE = 9,
        V_STRETCH = 10, V_STAIR = 11, V_CLIMB = 12, V_DELETE = 13, V_HOUSE = 14, V_DEVICE = 15, V_SPOT = 16; // V_SPOT: a place on the floor, for the menu of Change
    const int L_HOVER = 1, L_HELD = 2, L_THIN = 5, L_GOOD = 1, L_WAIT = 2, L_BAD = 3; // looks of marks and ghosts in HBView
    const int REACH = 300, GRID = 500, STEP = 100, GHOSTS = 40;
    const float RANGE = 25f, FAR = 40f, ABOVE = 6f;
    const int UNSET = int.MinValue;

    public HBHouse house;
    public HBView view;
    public HBFlowView flow;
    public HBBar bar;
    public HBPointer pointer;
    public HBOthers others;           // shows a stroke to everybody else while it is drawn
    public HBTapMenu tap;             // the small menu a tap on an existing thing opens
    public LineRenderer beam, snapLine, arrow, rim;
    public Transform menu;            // the board: a press on it is never a building press
    public Transform headFollower;    // where the player's head is, for the view
    public GameObject marker;         // dot on the snapped point
    public Transform tag, tagPlate, tagEdge, cross;
    public TextMeshPro tagLetters;
    public GameObject platform;       // invisible floor to stand on in the view from above
    public LayerMask houseLayers;

    // what the bar reads
    [NonSerialized] public bool building, stroke, vr, thirdPerson, asleep, ask, allow, above, untouched, host;
    [NonSerialized] public int tool, kind, slots, slot, slotsFull, floorNo = 1, floors = 1, lit;
    [NonSerialized] public string offer = "";
    // what a test reads
    [NonSerialized] public int state, verb, menuId;
    [NonSerialized] public bool menuOpen;
    [NonSerialized] public string tagText = "";
    [NonSerialized] public float worstPlan, planTime; // milliseconds: the slowest plan so far, and the last

    private int[] _kinds;             // chosen kind of each tool
    private bool _started;

    // the beam in the house: plan mm, heights above the current floor
    private int _hitId, _hitAt, _hitKind;
    private double _hitX, _hitY, _hitZ, _floorX, _floorY, _x, _y, _z;
    private float _hitDist, _floorDist, _wallDist;
    private bool _floor, _board;
    private bool _hitTop;             // it lies on top of the thing, not on a side
    private RaycastHit _hit;
    private int _elev;
    private Vector3 _tip;             // where the beam ends for the eye, in the world

    // the target and the plan for it
    private int _thing;               // record under the beam, whatever the tool makes of it
    private int _id, _end;            // record a press would take hold of, and which end of it
    private int _sx, _sy;             // snapped point
    private int _keyVerb, _keyId, _keyThing, _keyX = UNSET, _keyY, _keyZ;
    private int[] _xy, _ops, _tryOps, _tryUndo, _scratch, _ids, _got, _info, _ghost;
    private double[] _along;
    private int _code;                // of the plan: HBRules.OK is good
    private string _line = "";
    private string _miss = "", _why = "";  // why there is nothing to press here (every frame), why the plan is refused (as long as the plan stands)
    private int _turn = -1;           // chosen with T for the next piece; -1 turns by itself
    private int _lastTurn, _free = -1; // direction of the last ghost; of the last piece placed, -1 before the first
    private int _step;                // next piece of a room list outside a room
    private int _piece = -1;          // furniture type a press would place
    private int _likeW, _likeD, _likeH, _likeSill, _likeType; // size taken over with "same again", 0 = usual
    private bool _sameArmed;

    // the stroke
    private int _x0, _y0;             // where it started, snapped
    private double _rawX, _rawY;      // and not snapped
    private Vector3 _pressFrom, _pressDir;
    private float _planeZ;            // height of that plane above the current floor, mm
    private double _normX, _normY, _grabX, _grabY;
    private bool _onlyDrag;            // the press fell beside an open menu: as a tap it does no more
    private int _parked;               // that menu's thing, while it is not known yet whether this is half of a double click
    private int _onTile = -1;          // tile of the menu that is held down
    // begun in the menu: the thing follows the beam, or a corner stands at the tapped spot, and the next press ends it
    private bool _carry;
    private int _back = -1, _only;    // tool to go back to afterwards, or -1; what may be drawn: 0 both, 1 a wall, 2 a room
    private int _spot;                // floor piece or hole at the spot pointed at, 0 = none that could be deleted
    private bool _second, _swallow;   // finishing a pinned corner; the coming release means nothing
    private int[] _was;               // the grabbed record as it was
    private int[] _many;              // records a delete stroke has crossed
    private int _manyCount, _manyType;
    private float _pressedAt;

    // after the release
    private int _sent = -1, _goUpFrom;
    private float _sentAt;
    private bool _slowSaid;

    private int[] _empties;           // open doorways and holes of this floor, as record offsets
    private int _emptyCount, _wallCount, _minX, _minY, _maxX, _maxY;
    private bool _dirty = true, _onBar;
    private int _over = -1;

    private void Start() { Init(); }

    private void Init()
    {
        if (_started) return;
        _started = true;
        _kinds = new int[HBMenu.TOOLS]; _hints = new int[HBMenu.TOOLS];
        _xy = new int[2]; _along = new double[1]; _got = new int[1]; _info = new int[9]; _ghost = new int[HBSchema.STRIDE];
        _ops = HBEdit.NewBatch(HBEdit.MAX_OPS); _tryOps = HBEdit.NewBatch(HBEdit.MAX_OPS); _tryUndo = HBEdit.NewBatch(HBEdit.MAX_OPS);
        _ids = new int[HBEdit.MAX_OPS]; _was = new int[HBSchema.STRIDE]; _many = new int[60]; _empties = new int[64];
        marker.SetActive(false); snapLine.enabled = false; arrow.enabled = false; rim.enabled = false; beam.enabled = false; platform.SetActive(false);
    }

    /// Desktop or VR: asked of the client in every frame, never assumed. Until the player has chosen anything,
    /// building is on for a desktop and off in VR, where a trigger is also how an avatar makes a fist.
    private void Meet(VRCPlayerApi me)
    {
        if (!_met) _metAt = Time.time;
        _met = true;
        vr = pointer.vr;
        if (!_chose)
        {
            Cancel();
            building = !vr;
            state = building ? IDLE : AWAY;
            if (!building) ClearGhost();
            Again();
        }
        bool empty = me.GetPickupInHand(VRC_Pickup.PickupHand.Right) == null && me.GetPickupInHand(VRC_Pickup.PickupHand.Left) == null;
#if UNITY_ANDROID
        Log("player " + (vr ? "quest" : "phone") + ", " + (empty ? "empty hands" : "holding"));
#else
        Log("player " + (vr ? "pcvr" : "desktop") + ", " + (empty ? "empty hands" : "holding"));
#endif
        _dirty = true; _tagDirty = true;
        bar.Refresh();
    }
    private bool _met, _chose;

    // ---------------------------------------------------------------- choosing: bar, keys and stick all end here

    /// The one entry for commands (HBMenu.CMD_*).
    public void Do(int cmd, int arg)
    {
        Init();
        _chose = true;
        if (Busy()) { if (cmd == HBMenu.CMD_UNDO) Cancel(); return; }
        if (menuOpen)
        {
            if (cmd == HBMenu.CMD_SAME && menuId > 0) { int like = menuId; CloseMenu("chosen"); Same(like); bar.Refresh(); return; }
            CloseMenu("a command");
            if (cmd == HBMenu.CMD_UNDO) return;
        }
        if (state == PINNED) { Cancel(); if (cmd == HBMenu.CMD_UNDO) return; }
        bool wakes = cmd == HBMenu.CMD_TOOL || cmd == HBMenu.CMD_KIND || cmd == HBMenu.CMD_AWAY || cmd == HBMenu.CMD_ALLOW || cmd == HBMenu.CMD_REFUSE || cmd == HBMenu.CMD_EMPTY
            || (cmd == HBMenu.CMD_ABOVE && vr); // its tile is there before any tool is picked
        if (!building && !wakes) return;
        if (house.table != null && house.level != 0) AimAgain();
        if (cmd != HBMenu.CMD_KIND && cmd != HBMenu.CMD_SLOT && cmd != HBMenu.CMD_FLOOR) DropAsk();
        if (cmd != HBMenu.CMD_SAME) _sameArmed = false;
        switch (cmd)
        {
            case HBMenu.CMD_TOOL: SetTool(arg); break;
            case HBMenu.CMD_KIND: SetKind(arg); if (vr && _onBar && tool == HBMenu.T_HOUSE) HouseItem(); break;
            case HBMenu.CMD_KINDSTEP: StepKind(arg); break;
            case HBMenu.CMD_ROW:
                int room = HBMenu.RoomOf(kind);
                SetKind(HBMenu.KindIn(arg, room));
                break;
            case HBMenu.CMD_SLOT: slot = arg; HouseItem(); break;
            case HBMenu.CMD_UNDO: Log("cmd undo by " + Source()); house._Undo(); break;
            case HBMenu.CMD_REDO: Log("cmd redo by " + Source()); house._Redo(); break;
            case HBMenu.CMD_FLOOR: Floor(arg); break;
            case HBMenu.CMD_ABOVE: SetAbove(!above); break;
            case HBMenu.CMD_AWAY: SetBuilding(!building); break;
            case HBMenu.CMD_ALLOW: house._Allow(); break;
            case HBMenu.CMD_REFUSE: house._Refuse(); break;
            case HBMenu.CMD_TURN: TurnKey(); break;
            case HBMenu.CMD_EMPTY: StartEmpty(); break;
            case HBMenu.CMD_SAME:
                if (_onBar) { _sameArmed = !_sameArmed; Say(_sameArmed ? "Now pull on the thing to copy." : "Same: off."); }
                else Same(_thing);
                break;
        }
        bar.Refresh();
    }

    private string Source() { return _onBar ? "bar" : pointer.source; }
    private bool Busy() { return state == PRESSED || state == DRAGGING; }

    public void StepTool(int way) { if (building && !Busy()) Do(HBMenu.CMD_TOOL, (tool + way + HBMenu.TOOLS) % HBMenu.TOOLS); }

    /// 1 to 8. The number of the chosen tool goes back to its first kind, in Furniture to the next row at the same room.
    public void NumberKey(int i, bool shift)
    {
        if (Busy()) return;
        bool again = building && i == tool && slots == 0 && _back < 0;
        if (shift) { if (!again) Do(HBMenu.CMD_TOOL, i); Do(HBMenu.CMD_KINDSTEP, 1); }
        else if (!again) Do(HBMenu.CMD_TOOL, i);
        else if (i == HBMenu.T_FURNITURE) Do(HBMenu.CMD_ROW, (HBMenu.RowOf(kind) + 1) % 3);
        else Do(HBMenu.CMD_KIND, 0);
    }

    private void SetTool(int t)
    {
        if (t < 0 || t >= HBMenu.TOOLS) return;
        if (!building) SetBuilding(true);
        if (t != tool) { tool = t; kind = _kinds[t]; Fresh(); }
        slots = 0;
        Named("tool " + HBMenu.ToolName(tool));
    }

    private void SetKind(int k)
    {
        if (!building) SetBuilding(true);
        if (k < 0 || (k >= HBMenu.Kinds(tool) && !(vr && tool == HBMenu.T_HOUSE && k == HBMenu.H_BEAM))) return;
        if (k != kind) { Fresh(); DropAsk(); }
        kind = k; _kinds[tool] = k; slots = 0;
        Named("kind " + HBMenu.KindName(tool, k));
    }

    private void Fresh() { _turn = -1; _step = 0; _likeW = 0; _likeD = 0; _likeH = 0; _likeSill = 0; }

    private void Named(string what)
    {
        _namedAt = Time.time;
        Log(what + " by " + Source());
        Unsay();
        Again();
    }

    private void StepKind(int way)
    {
        if (slots != 0)
        {
            int n = slots == 2 ? HBMenu.SLOTS + 1 : HBMenu.SLOTS;
            slot = (slot + way + n) % n;
            Again();
            return;
        }
        int first = 0, count = HBMenu.Kinds(tool);
        if (tool == HBMenu.T_FURNITURE) { first = HBMenu.RowFirst(HBMenu.RowOf(kind)); count = HBMenu.RowLength(HBMenu.RowOf(kind)); }
        if (count < 2) { Say(HBMenu.ToolName(tool) + " has only one kind."); return; }
        SetKind(first + (kind - first + way + count) % count);
    }

    /// Same again: tool, kind and size of the thing pointed at. Nothing in the house changes.
    private void Same(int id)
    {
        int[] t = house.table;
        int o = id > 0 ? HBStore.Find(t, id) : -1;
        if (o < 0) { Refuse("Point at something first."); return; }
        int k = t[o + HBSchema.KIND];
        Log("cmd same by " + Source());
        if (k == HBSchema.K_WALL) { SetTool(HBMenu.T_BUILD); SetKind(HBMenu.B_ROOM); }
        else if (k == HBSchema.K_STAIR) SetTool(HBMenu.T_STAIRS);
        else if (k == HBSchema.K_OPENING)
        {
            int type = t[o + HBSchema.O_TYPE];
            if (type == HBSchema.OP_WINDOW) { SetTool(HBMenu.T_WINDOW); SetKind(t[o + HBSchema.O_SILL] > 1100 ? 1 : 0); }
            else { SetTool(HBMenu.T_DOOR); SetKind(type == HBSchema.OP_PASSAGE ? 1 : 0); }
            _likeType = type;
            _likeW = t[o + HBSchema.O_WIDTH]; _likeH = t[o + HBSchema.O_HEIGHT]; _likeSill = t[o + HBSchema.O_SILL];
        }
        else if (k == HBSchema.K_FURNITURE)
        {
            SetTool(HBMenu.T_FURNITURE);
            for (int i = HBMenu.RowFirst(1); i < HBMenu.RowFirst(2); i++) if (HBMenu.PieceOf(i) == t[o + HBSchema.U_TYPE]) { SetKind(i); break; }
            _likeW = t[o + HBSchema.U_W]; _likeD = t[o + HBSchema.U_D];
        }
        else { Refuse("That can't be copied."); return; }
        Say("Same again: " + HBMenu.KindName(tool, kind).ToLower() + ".");
    }

    private void SetBuilding(bool on)
    {
        _chose = true;
        if (on == building) return;
        Cancel();
        building = on;
        state = on ? IDLE : AWAY;
        if (!on) { ClearGhost(); if (above) SetAbove(false); slots = 0; }
        Log("cmd " + (on ? "build" : "away") + " by " + Source());
        Say(on ? "Building." : vr ? "Put away." : "Put away. B brings it back.");
        _dirty = true;
        Again();
    }

    public void SleepChanged() { asleep = pointer.asleep; if (_started) bar.Refresh(); _tagDirty = true; }

    /// The click that woke the keys. It builds nothing, and says so.
    public void Woken() { _swallow = true; Say("Awake. Click again."); }

    // ---------------------------------------------------------------- floors and the view from above

    private void Floor(int way)
    {
        int[] t = house.table;
        int to = way > 0 ? HBGeom.LevelAbove(t, house.level) : HBGeom.LevelBelow(t, house.level);
        Log("cmd " + (way > 0 ? "up" : "down") + " by " + Source());
        if (to >= 0) { DropAsk(); GoTo(t[to]); return; }
        if (way < 0) { DropAsk(); Say("This is the lowest floor."); return; }
        if (Sure(40, "No floor above. Again: copy this one up.")) CopyUp();
    }

    /// Makes a level the current one and puts the player on it, at its own height.
    private void GoTo(int id)
    {
        house.SetLevel(id);
        Recount();
        Stand();
        Say("Floor " + floorNo);
    }

    private void Stand()
    {
        VRCPlayerApi me = Networking.LocalPlayer;
        Vector3 at = view.transform.InverseTransformPoint(me.GetPosition());
        at.y = HBGeom.Elevation(house.table, house.level) * 0.001f + (above ? ABOVE : 0f);
        platform.transform.localPosition = new Vector3(at.x, at.y - 0.05f, at.z);
        platform.SetActive(above);
        me.TeleportTo(view.transform.TransformPoint(at + Vector3.up * 0.03f), me.GetRotation());
    }

    private void SetAbove(bool on)
    {
        above = on;
        if (on) _sawAbove = true;
        Log("cmd view by " + Source());
        Stand();
        Say(on ? "From above. " + (vr ? "Top view again: back down." : "F: back down.") : "Back on floor " + floorNo + ".");
    }
    private bool _sawAbove;

    // The current floor is the one the feet are on; keys and tiles hold until the feet change floor.
    private int _feet, _feetNew;
    private float _feetSince, _feetNext;

    private void FollowFeet()
    {
        if (Time.time < _feetNext) return;
        _feetNext = Time.time + 0.1f;
        VRCPlayerApi me = Networking.LocalPlayer;
        Vector3 at = view.transform.InverseTransformPoint(me.GetPosition()) * 1000f;
        ShowLevels(at);
        if (above || stroke || !me.IsPlayerGrounded()) return;
        int[] t = house.table;
        int end = HBStore.At(t[HBSchema.COUNT]), on = 0, low = HBGeom.LowestLevel(t);
        for (int o = HBSchema.HEADER; o < end && on == 0; o += HBSchema.STRIDE)
        {
            if (t[o + HBSchema.KIND] != HBSchema.K_LEVEL) continue;
            float d = at.y - t[o + HBSchema.LV_ELEV];
            if (d < 300 && d > (t[o] == low ? -600 : -300)) on = t[o]; // the ground lies a step below the lowest floor
        }
        if (on == 0) return;
        if (on != _feetNew) { _feetNew = on; _feetSince = Time.time; return; }
        if (on == _feet || Time.time - _feetSince < 0.5f) return;
        bool first = _feet == 0;
        _feet = on;
        if (first || on == house.level) return;
        CloseMenu("another floor");
        house.SetLevel(on);
        Recount();
        if (building) Say("Floor " + floorNo);
    }

    // Upper floors are out of the way while building, and there for anybody who only looks.
    private void ShowLevels(Vector3 at)
    {
        const int EDGE = 1500;
        bool outside = !above && (at.x < _minX - EDGE || at.x > _maxX + EDGE || at.z < _minY - EDGE || at.z > _maxY + EDGE);
        view.SetTop((building || above) && (stroke || !outside) ? house.level : 0);
    }

    // ---------------------------------------------------------------- House: things that are pressed, not placed

    private int _askItem = -1;
    private float _askAt, _insideUntil;

    private void DropAsk() { if (ask) { ask = false; _askItem = -1; _tagDirty = true; bar.Refresh(); } }

    /// True when this is the second, meant, press. The first one asks.
    private bool Sure(int item, string question)
    {
        float since = Time.time - _askAt;
        if (ask && _askItem == item && since < 0.7f) return false; // half of a double click is no answer
        if (ask && _askItem == item && since < 4f) { DropAsk(); return true; }
        ask = true; _askItem = item; _askAt = Time.time;
        bar.Refresh();
        Say(question);
        return false;
    }

    /// An impatient click more must neither replace the next house nor touch anything in it.
    private void Replacing()
    {
        SetTool(HBMenu.T_CHANGE);
        _deafUntil = Time.time + 1f;
    }
    private float _deafUntil;

    /// Another house stands here: whoever comes to one changes it, and only an empty plot is there to be built on.
    private void Meets()
    {
        int to = _wallCount == 0 ? HBMenu.T_BUILD : HBMenu.T_CHANGE;
        if (stroke) Let();
        if (to == tool) return;
        tool = to; kind = _kinds[to]; slots = 0;
        Fresh();
    }
    private int _houseIs = UNSET;

    /// While nobody has built anything there is nothing to lose, so there is no second question. The next press draws.
    private void StartEmpty()
    {
        if (!house.untouched) { Say("Someone has started building already."); return; }
        SetTool(HBMenu.T_BUILD);
        SetKind(HBMenu.B_ROOM);
        Log("cmd start empty by " + Source());
        house.StartEmpty();
    }
    private float _metAt = -100;

    private void HouseItem()
    {
        const string ALL = "Replaces the whole house. Press again.";
        if (slots == 1)
        {
            if ((slotsFull & (1 << slot)) != 0 && !Sure(20 + slot, "Slot " + (slot + 1) + " is full. Press again to replace.")) return;
            house.Save(slot);
            slots = 0; Changed();
            return;
        }
        if (slots == 2)
        {
            if (slot < HBMenu.SLOTS && (slotsFull & (1 << slot)) == 0) { Say("Nothing saved there."); return; }
            if (!Sure(30 + slot, ALL)) return;
            int from = slot;
            Replacing();
            if (from < HBMenu.SLOTS) house.LoadSaved(from); else house._BringBack();
            Changed();
            return;
        }
        Log("cmd " + HBMenu.KindName(HBMenu.T_HOUSE, kind) + " by " + Source());
        switch (kind)
        {
            case HBMenu.H_FLOW: flow.SetOn(!flow.on); Say(flow.on ? "Chi flow is on." : "Chi flow is off."); break;
            case HBMenu.H_INSIDE: _insideUntil = 0; view.SetXray(!view.xray); Say(view.xray ? "Walls are see-through." : "Walls are solid."); break;
            case HBMenu.H_STUDS: view.SetStuds(!view.studs); if (!view.studs) view.HideStuds(); Say(view.studs ? "Studs of the walls near you." : "Studs are hidden."); break;
            case HBMenu.H_COPYUP: CopyUp(); break;
            case HBMenu.H_SERVICES: Inside(); house.Route(); break;
            case HBMenu.H_SAVE: slots = 1; slot = 0; slotsFull = house.SlotsFull(); Again(); break;
            case HBMenu.H_LOAD: slots = 2; slot = 0; slotsFull = house.SlotsFull(); Again(); break;
            case HBMenu.H_EXAMPLE: if (Sure(kind, ALL)) { Replacing(); house._LoadSample(); } break;
            case HBMenu.H_EMPTY: if (Sure(kind, ALL)) { Replacing(); house._NewPlot(); } break;
            case HBMenu.H_REMOVE: RemoveFloor(); break;
            case HBMenu.H_WHO: house.SetLock(!house.locked); break;
            case HBMenu.H_BEAM:
                Say("Beam angle: " + pointer.NextAngle());
                Log("beam left=" + pointer.leftTurn.ToString("F0") + " right=" + pointer.rightTurn.ToString("F0"));
                break;
        }
        Changed();
    }

    private void Changed()
    {
        lit = (flow.on ? 1 : 0) | (view.xray ? 2 : 0) | (view.studs ? 4 : 0) | ((house.outdated & 1) != 0 ? 8 : 0) | ((house.outdated & 2) != 0 ? 16 : 0) | (house.locked ? 32 : 0);
        untouched = house.untouched; host = Networking.IsOwner(house.gameObject);
        _tagDirty = true;
        bar.Refresh();
    }

    // Wiring and pipes are inside the walls, so the walls open for a moment.
    private void Inside()
    {
        if (view.xray && _insideUntil == 0) return;
        view.SetXray(true);
        _insideUntil = Time.time + 5f;
        SendCustomEventDelayedSeconds(nameof(_CloseWalls), 5.1f);
    }

    public void _CloseWalls()
    {
        if (_insideUntil == 0 || Time.time < _insideUntil) return;
        _insideUntil = 0;
        view.SetXray(false);
        Changed();
    }

    private void CopyUp()
    {
        int from = house.level;
        _pressedAt = Time.time;
        _ops[0] = 0;
        int code = HBRoom.CopyUp(house.table, _ops, from, 1);
        if (code != HBRules.OK) { Refuse(code == HBRules.NOTHING ? "Nothing here to copy." : house.Reason(code)); return; }
        _tryOps[0] = 0;
        Send("copy floor up");
        if (_sent >= 0) _goUpFrom = from;
    }

    private void RemoveFloor()
    {
        int[] t = house.table;
        if (floors < 2) { Say("The last floor has to stay."); return; }
        if (!Sure(HBMenu.H_REMOVE, "Removes this whole floor. Press again.")) return;
        _pressedAt = Time.time;
        _ops[0] = 0;
        int code = HBRoom.Delete(t, _ops, house.level);
        if (code != HBRules.OK) { Refuse(house.Reason(code)); return; }
        _tryOps[0] = 0;
        Send("remove floor");
    }

    // ---------------------------------------------------------------- where the beam goes

    /// Finds the first thing of the current floor on the beam, and where the beam meets the floor's plane.
    private void Look()
    {
        int[] t = house.table;
        _hitId = 0; _hitAt = -1; _hitKind = 0; _hitDist = RANGE * 2; _board = false;
        Vector3 a = pointer.from, dir = pointer.dir;
        bool rugs = tool != HBMenu.T_FURNITURE, runs = tool == HBMenu.T_DELETE;
        float done = 0;
        for (int i = 0; i < 6; i++)
        {
            if (!Physics.Raycast(a, dir, out _hit, RANGE - done, houseLayers, QueryTriggerInteraction.Collide)) break;
            Transform hit = _hit.transform;
            float at = done + _hit.distance;
            if (hit == menu) { _board = true; _hitDist = at; break; }
            int id = view.IdOf(hit), o = id > 0 ? HBStore.Find(t, id) : -1;
            if (o >= 0 && t[o + HBSchema.LEVEL] == house.level)
            {
                int k = t[o + HBSchema.KIND];
                bool through = k == HBSchema.K_FURNITURE ? !rugs && t[o + HBSchema.U_TYPE] == HBSchema.FU_RUG
                    : !runs && (k == HBSchema.K_PLUMBING || (k == HBSchema.K_ELECTRICAL && t[o + HBSchema.R_TYPE] == HBSchema.EL_CABLE));
                if (!through) { _hitId = id; _hitAt = o; _hitKind = k; _hitDist = at; _hitTop = _hit.normal.y > 0.7f; break; }
            }
            // other floors, the ground, a rug: the beam goes on behind the surface
            a = _hit.point + dir * 0.01f;
            done = at + 0.01f;
        }
        if (_hitId > 0) { Vector3 p = view.transform.InverseTransformPoint(pointer.from + dir * _hitDist) * 1000f; _hitX = p.x; _hitY = p.z; _hitZ = p.y - _elev; }
        Plane(0);
        if (_board) { _floor = false; return; }
        if (!_floor || _hitId == 0) return;
        // the slab's own top is the plane; anything else has to be nearer than the plane to count
        if (_hitKind == HBSchema.K_FLOOR) return;
        if (_hitDist <= _floorDist + 0.01f) _floor = false; else { _hitId = 0; _hitKind = 0; _hitAt = -1; }
    }

    /// Where the beam meets the level plane z mm above the current floor.
    private void Plane(float z)
    {
        Vector3 o = view.transform.InverseTransformPoint(pointer.from), d = view.transform.InverseTransformDirection(pointer.dir);
        _floor = false;
        if (Mathf.Abs(d.y) < 0.01f) return;
        float s = ((_elev + z) * 0.001f - o.y) / d.y;
        if (s < 0 || s > FAR) return;
        _floor = true; _floorDist = s;
        _floorX = (o.x + d.x * s) * 1000.0; _floorY = (o.z + d.z * s) * 1000.0;
    }

    /// Where the beam crosses the upright plane through a wall's middle. False when it runs along the wall.
    private bool OnWall(int[] t, int w)
    {
        Vector3 o = view.transform.InverseTransformPoint(pointer.from) * 1000f, d = view.transform.InverseTransformDirection(pointer.dir);
        double len = HBStore.WallLength(t, w), nx = -(t[w + HBSchema.Y1] - t[w + HBSchema.Y0]) / len, ny = (t[w + HBSchema.X1] - t[w + HBSchema.X0]) / len;
        double toward = d.x * nx + d.z * ny;
        if (Math.Abs(toward) < 0.03) return false;
        double s = ((t[w + HBSchema.X0] - o.x) * nx + (t[w + HBSchema.Y0] - o.z) * ny) / toward;
        if (s < 0 || s > FAR * 1000) return false;
        _x = o.x + d.x * s; _y = o.z + d.z * s; _z = o.y + d.y * s - _elev;
        _wallDist = (float)(s * 0.001);
        return true;
    }

    /// An open doorway or a hole under the beam, as a record offset or -1: they have nothing to hit.
    /// edge: only this close to its rim, or 0 for anywhere.
    private int Empty(int edge)
    {
        int[] t = house.table;
        for (int i = 0; i < _emptyCount; i++)
        {
            int o = _empties[i];
            if (t[o + HBSchema.KIND] == HBSchema.K_FLOOR)
            {
                if ((tool != HBMenu.T_DELETE && tool != HBMenu.T_CHANGE) || !_floor || _hitId > 0) continue;
                if (_floorX > t[o + HBSchema.X0] && _floorX < t[o + HBSchema.X1] && _floorY > t[o + HBSchema.Y0] && _floorY < t[o + HBSchema.Y1]) return o;
                continue;
            }
            int w = HBStore.Find(t, t[o + HBSchema.O_WALL]);
            if (w < 0 || !OnWall(t, w)) continue;
            if (_wallDist > _hitDist || (_floor && _wallDist > _floorDist + 0.1f)) continue;
            HBRules.WallDistance(t, w, _x, _y, _along);
            double a = _along[0] - t[o + HBSchema.O_OFFSET], b = t[o + HBSchema.O_WIDTH] - a, top = t[o + HBSchema.O_SILL] + t[o + HBSchema.O_HEIGHT] - _z;
            if (a < 0 || b < 0 || top < 0 || _z < t[o + HBSchema.O_SILL]) continue;
            if (edge == 0 || a < edge || b < edge || top < edge) return o;
        }
        return -1;
    }

    // ---------------------------------------------------------------- what a press would take hold of (UX, section 5)

    private void Target()
    {
        int[] t = house.table;
        verb = V_NONE; _id = 0; _thing = 0; _end = -1; _miss = ""; _spot = 0;
        if (_board) { if (tool == HBMenu.T_HOUSE) verb = V_HOUSE; else _miss = "That is the board."; return; }
        bool slab = _hitKind == HBSchema.K_FLOOR, draws = tool == HBMenu.T_BUILD, change = tool == HBMenu.T_CHANGE;
        int k = slab ? 0 : _hitKind, o = _hitAt;
        bool ground = k == 0 && (_floor || slab);
        double fx = _floor ? _floorX : _hitX, fy = _floor ? _floorY : _hitY;
        if (k != 0) _thing = t[o];
        // A wall is a wall from its foot to its top. Only with Build, and only where walls meet, its foot and its top are
        // where the next room begins: from above a corner is nothing but wall. A tap there still opens the wall's menu.
        if (k == HBSchema.K_WALL && (draws || change) && NearJoint(o) && draws && (_hitTop || _hitZ < 300)) { k = 0; ground = true; fx = _hitX; fy = _hitY; }

        // things without a solid: in Change and Build only near their rim, so that a doorway can be looked and drawn through
        if (_emptyCount > 0 && (draws || change || k == 0))
        {
            int e = Empty(tool == HBMenu.T_DOOR || tool == HBMenu.T_WINDOW || tool == HBMenu.T_DELETE ? 0 : 250);
            if (e >= 0)
            {
                _thing = t[e];
                if (t[e + HBSchema.KIND] == HBSchema.K_FLOOR)
                {
                    _x = _floorX; _y = _floorY; _z = 0;
                    if (change) { verb = V_SPOT; _spot = t[e]; } else { verb = V_DELETE; _id = t[e]; }
                    return;
                }
                if (tool != HBMenu.T_FURNITURE && tool != HBMenu.T_STAIRS)
                {
                    o = e; k = HBSchema.K_OPENING; ground = false;
                    _hitX = _x; _hitY = _y; _hitZ = _z; _hitDist = _wallDist;
                }
            }
        }
        _x = ground ? fx : _hitX; _y = ground ? fy : _hitY; _z = ground ? 0 : _hitZ;

        if (tool == HBMenu.T_HOUSE) { verb = V_HOUSE; _id = _thing; return; } // outlined all the same, for X, G and T
        if (tool == HBMenu.T_DELETE)
        {
            if (k != 0) { verb = V_DELETE; _id = t[o]; }
            else if (slab && Bare(_hitAt)) { verb = V_DELETE; _id = _hitId; }
            else _miss = ground ? "Nothing here to delete." : "Point at what should go.";
            return;
        }
        if (tool == HBMenu.T_FURNITURE && HBMenu.SetOf(kind) >= 0 && (k == 0 ? ground : k == HBSchema.K_WALL)) { verb = V_SET; return; }
        if (k == 0)
        {
            if (!ground) _miss = "Point at the floor or a wall.";
            else if (change) { verb = V_SPOT; if (slab && Bare(_hitAt)) _spot = _hitId; }
            else if (draws) verb = V_DRAW;
            else if (tool == HBMenu.T_FURNITURE) verb = V_PIECE;
            else if (tool == HBMenu.T_STAIRS) verb = V_STAIR;
            else _miss = "Point at a wall.";
            return;
        }
        if (k == HBSchema.K_WALL)
        {
            if (tool == HBMenu.T_FURNITURE) { verb = V_PIECE; return; }
            if (tool == HBMenu.T_STAIRS) { verb = V_STAIR; return; }
            _id = t[o];
            if (!draws && !change) { verb = V_OPEN; OnWall(t, o); return; } // measured on the wall's middle, like the drag: seen from the side its face is up to 100 mm off
            _end = _freeEnd; // NearJoint has just worked it out
            verb = _end >= 0 ? V_END : V_WALL;
            return;
        }
        if (k == HBSchema.K_OPENING)
        {
            _id = t[o];
            OnWall(t, HBStore.Find(t, t[o + HBSchema.O_WALL]));
            _end = HBPlace.OpeningGrip(t, _id, _x, _y);
            verb = _end >= 0 ? V_EDGE : V_SLIDE;
            return;
        }
        _id = t[o];
        if (k == HBSchema.K_FURNITURE) { _end = HBPlace.FurnitureGrip(t, _id, _x, _y, 200); verb = _end >= 0 ? V_STRETCH : V_MOVE; }
        else if (k == HBSchema.K_STAIR) verb = V_CLIMB;
        else if (k == HBSchema.K_ELECTRICAL) verb = V_DEVICE;
        else { _id = 0; _miss = "Point at the floor or a wall."; }
    }

    // The next questions come every frame while the beam wanders over one wall, so the last answer is kept.
    private int _nearWall, _nearPart, _freeEnd, _bareId;
    private bool _nearJoint, _bare;

    /// Is the beam near a corner or a T of this wall? Also finds the free end it is close to: _freeEnd, or -1.
    private bool NearJoint(int w)
    {
        int[] t = house.table;
        HBRules.WallDistance(t, w, _hitX, _hitY, _along);
        int part = HBGrid.Round(_along[0] / 50);
        if (_nearWall == t[w] && _nearPart == part) return _nearJoint;
        _nearWall = t[w]; _nearPart = part;
        double at = _along[0], len = HBStore.WallLength(t, w), near = Math.Min(300, len * 0.25);
        bool join0 = false, join1 = false;
        _nearJoint = false;
        int end = HBStore.At(t[HBSchema.COUNT]);
        for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
        {
            if (t[o + HBSchema.KIND] != HBSchema.K_WALL || o == w || t[o + HBSchema.LEVEL] != house.level) continue;
            double touch = t[o + HBSchema.W_THICK] * 0.5 + 5;
            if (!join0 && HBRules.WallDistance(t, o, t[w + HBSchema.X0], t[w + HBSchema.Y0], _along) < touch) join0 = true;
            if (!join1 && HBRules.WallDistance(t, o, t[w + HBSchema.X1], t[w + HBSchema.Y1], _along) < touch) join1 = true;
            if (HBRules.WallDistance(t, w, t[o + HBSchema.X0], t[o + HBSchema.Y0], _along) < 5 && Math.Abs(_along[0] - at) < near) _nearJoint = true;
            if (HBRules.WallDistance(t, w, t[o + HBSchema.X1], t[o + HBSchema.Y1], _along) < 5 && Math.Abs(_along[0] - at) < near) _nearJoint = true;
        }
        if ((join0 && at < near) || (join1 && len - at < near)) _nearJoint = true;
        _freeEnd = !join0 && at < 400 && at <= len - at ? 0 : !join1 && len - at < 400 ? 1 : -1;
        return _nearJoint;
    }

    /// A piece of floor that carries no wall.
    private bool Bare(int f)
    {
        int[] t = house.table;
        if (_bareId == t[f]) return _bare;
        _bareId = t[f]; _bare = true;
        int end = HBStore.At(t[HBSchema.COUNT]);
        for (int w = HBSchema.HEADER; w < end && _bare; w += HBSchema.STRIDE)
        {
            if (t[w + HBSchema.KIND] != HBSchema.K_WALL || t[w + HBSchema.LEVEL] != house.level) continue;
            double x = (t[w + HBSchema.X0] + t[w + HBSchema.X1]) * 0.5, y = (t[w + HBSchema.Y0] + t[w + HBSchema.Y1]) * 0.5;
            if (x >= t[f + HBSchema.X0] - 50 && x <= t[f + HBSchema.X1] + 50 && y >= t[f + HBSchema.Y0] - 50 && y <= t[f + HBSchema.Y1] + 50) _bare = false;
        }
        return _bare;
    }

    // ---------------------------------------------------------------- each frame

    public override void PostLateUpdate()
    {
        VRCPlayerApi me = Networking.LocalPlayer;
        if (!Utilities.IsValid(me)) return;
        Init();
        FlushLog();
        pointer.Aim();
        headFollower.position = me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
        if (!_met || vr != pointer.vr) Meet(me);
        if (thirdPerson != pointer.thirdPerson)
        {
            thirdPerson = pointer.thirdPerson;
            Log("third person " + (thirdPerson ? "on" : "off"));
            bar.Refresh();
        }
        if (offer != house.offer) { offer = house.offer; allow = offer.Length > 0; bar.Refresh(); }
        if (ask && Time.time - _askAt > 4f) DropAsk();

        int over = -1;
        float menuDist = menuOpen ? tap.Aim(pointer.from, pointer.dir) : -1f;
        float barDist = vr && !stroke ? bar.Aim(pointer.from, menuDist >= 0 ? -pointer.dir : pointer.dir) : -1f; // the menu stands in front
        if (barDist >= 0) over = bar.hover;
        if (over != _over) { _over = over; if (over >= 0) pointer.Tick(0.02f, 0.3f); }

        _tip = pointer.from + pointer.dir * 2f;
        if (house.table == null || house.level == 0)
        {
            if (_line.Length == 0) { _line = "The house is on its way."; _tagDirty = true; }
            ShowTag();
            return;
        }
        if (_dirty) Recount();
        FollowFeet();
        if (_sent >= 0 && !stroke) Hear();
        if (building)
        {
            if (stroke) Follow();
            else if (menuOpen) MenuFrame(menuDist, barDist);
            else if (barDist >= 0) { Nothing(); _tip = pointer.from + pointer.dir * barDist; }
            else Hover();
        }
        else _tip = pointer.from + pointer.dir * (barDist >= 0 ? barDist : 1f);
        // always there in VR, put away or not: nobody can hit a tile with a beam they cannot see
        if (beam.enabled != vr) beam.enabled = vr;
        if (vr) { beam.SetPosition(0, pointer.from); beam.SetPosition(1, _tip); }
        ShowTag();
    }

    /// Takes the answer to the last edit, wherever the beam is: on the bar or put away, too.
    private void Hear()
    {
        int answer = house.Answer(_sent);
        if (answer == -1 && Time.time - _sentAt < 6f)
        {
            if (Time.time - _sentAt > 2f && !_slowSaid) { _slowSaid = true; Say("Waiting for the host."); }
            return;
        }
        if (answer == -1) Say("No answer from the host. Try again.");
        Answered(answer);
        if (answer != HBRules.OK) _built = false;
    }

    private void Hover()
    {
        if (_sent >= 0) { Look(); Tip(); return; } // the ghost of the last edit stays until everybody has it
        if (_built)
        {
            if (Vector3.Angle(_pressDir, pointer.dir) < (vr ? 2.5f : 1.5f) && (pointer.from - _pressFrom).magnitude < (vr ? 0.06f : 0.25f))
            {
                Look(); Target(); Tip();
                int x = tool == HBMenu.T_DELETE ? 0 : Deletable(); // what X would take is outlined here too
                view.Mark(0, x, x > 0 ? L_THIN : 0);
                bool menus = Moves() || (verb == V_DRAW && KindOf(_thing) == HBSchema.K_WALL); // what a tap here would do now
                state = IDLE; verb = V_NONE; _id = 0; _why = "";
                string more = _builtGone ? (vr ? "Undo, on the bar, brings it back." : "U brings it back.")
                    : vr ? (menus ? "Pull on it: menu, with Delete." : "Undo, on the bar, takes it back.") : "U takes it back." + (menus ? " Click: menu." : "") + (x > 0 ? " X: delete." : "");
                if (_line != _builtLine || _hint != more) { _line = _builtLine; _hint = more; _tagDirty = true; }
                return;
            }
            _built = false;
            Again();
        }
        Look();
        Target();
        Tip();
        state = verb == V_NONE ? IDLE : HOVER;
        Snap(false);
        if (NewKey()) Plan(false);
    }

    private void Tip()
    {
        float d = _floor && _floorDist < _hitDist + 0.02f ? _floorDist : _hitId > 0 || _board || verb == V_SLIDE || verb == V_EDGE ? _hitDist : 5f;
        _tip = pointer.from + pointer.dir * d;
    }

    private void Nothing()
    {
        if (verb == V_NONE && _keyVerb == V_NONE && _keyId == -1) return;
        verb = V_NONE; state = IDLE; _id = 0; _thing = 0; _why = ""; _hint = "";
        _keyVerb = V_NONE; _keyId = -1;
        ClearGhost();
        _line = ""; _tagDirty = true;
    }

    /// Forgets the last plan, so the next frame makes a new one.
    private void Again() { _keyX = UNSET; _keyVerb = -1; }

    private bool NewKey()
    {
        int z = _manyCount * 8 + _end + 1;
        if (_keyVerb == verb && _keyId == _id && _keyThing == _thing && _keyX == _sx && _keyY == _sy && _keyZ == z) return false;
        _keyVerb = verb; _keyId = _id; _keyThing = _thing; _keyX = _sx; _keyY = _sy; _keyZ = z;
        return true;
    }

    private void RoundTo(double x, double y, int step) { _sx = HBGrid.Round(x / step) * step; _sy = HBGrid.Round(y / step) * step; }

    /// Rounds the beam's point to what makes a difference for this stroke, so the slow part runs seldom.
    private void Snap(bool drag)
    {
        int[] t = house.table;
        int lv = house.level;
        bool hex = t[HBSchema.GRID_KIND] == HBGrid.HEX;
        if (verb == V_DRAW)
        {
            bool wall = kind == HBMenu.B_SLANTED || (hex && kind == HBMenu.B_ROOM);
            if (wall && hex && drag) HBRoom.SnapWallTo(t, lv, _x0, _y0, _x, _y, REACH, GRID, _xy);
            else if (wall) HBRoom.SnapWall(t, lv, _x, _y, REACH, GRID, _xy);
            else HBRoom.SnapCorner(t, lv, _x, _y, REACH, GRID, _xy);
            _sx = _xy[0]; _sy = _xy[1];
            if (_only == 1 && drag && !wall) { if (Math.Abs(_sx - _x0) < Math.Abs(_sy - _y0)) _sx = _x0; else _sy = _y0; } // "Wall from here" stays a wall
            return;
        }
        if (!drag)
        {
            if (verb == V_OPEN || verb == V_PIECE) RoundTo(_x, _y, 50);
            else if (verb == V_STAIR) RoundTo(_x, _y, 100);
            else if (verb == V_SET) RoundTo(_x, _y, 250);
            else { _sx = 0; _sy = 0; }
            return;
        }
        int o = HBStore.Find(t, _id);
        if (verb == V_WALL)
        {
            // half steps: the kernel makes whole ones of them, or clicks onto the line of another wall
            _sx = HBGrid.Round(((_x - _rawX) * _normX + (_y - _rawY) * _normY) / 50) * 50; _sy = 0;
        }
        else if (verb == V_END && o >= 0)
        {
            HBRoom.SnapWallTo(t, lv, t[o + (_end == 0 ? HBSchema.X1 : HBSchema.X0)], t[o + (_end == 0 ? HBSchema.Y1 : HBSchema.Y0)], _x + _grabX, _y + _grabY, REACH, STEP, _xy);
            _sx = _xy[0]; _sy = _xy[1];
        }
        else if ((verb == V_OPEN || verb == V_EDGE) && o >= 0)
        {
            HBRules.WallDistance(t, verb == V_OPEN ? o : HBStore.Find(t, t[o + HBSchema.O_WALL]), _x, _y, _along);
            _sx = verb == V_OPEN ? HBGrid.Round(_rawX) + HBGrid.Round((_along[0] - _rawX) / STEP) * STEP : HBGrid.Round(_along[0] / STEP) * STEP;
            _sy = 0;
        }
        else if (verb == V_MOVE || verb == V_CLIMB || verb == V_DEVICE) RoundTo(_x + _grabX, _y + _grabY, 50);
        else if (verb == V_SET) RoundTo(_x, _y, 250);
        else if (verb == V_PIECE || verb == V_STAIR)
        {
            // close to the start a direction is nobody's guess
            double dx = _x - _rawX, dy = _y - _rawY;
            if (dx * dx + dy * dy < 90000) { _sx = _x0; _sy = _y0; return; }
            if (verb == V_PIECE && HBPlace.Stretches(_piece)) { RoundTo(_x, _y, STEP); return; }
            _sx = UNSET + 1; // only the direction counts, and _sy carries it
            if (hex && verb == V_PIECE) _sy = (HBGrid.Round(Math.Atan2(dy, dx) * 57.29578 / 30) * 30 + 720) % 360;
            else _sy = Math.Abs(dx) > Math.Abs(dy) ? (dx > 0 ? 0 : 180) : dy > 0 ? 90 : 270;
        }
        else RoundTo(_x, _y, STEP);
    }

    // ---------------------------------------------------------------- press, follow, release

    /// Trigger down. other: this hand did not build until now.
    public void Press(bool other)
    {
        Init();
        _swallow = true; // until a stroke really begins
        _onTile = -1;
        if (menuOpen && tap.Aim(pointer.from, pointer.dir) >= 0 && tap.hover >= 0) { _onTile = tap.hover; _tileAt = Time.time; pointer.Tick(0.02f, 0.4f); return; } // done on release, if still there
        if (vr && !Busy() && OnBar())
        {
            _onBar = true;
            Log("press " + Hands() + " hit=bar " + bar.hover);
            bool took = bar.Press();
            _onBar = false;
            if (took)
            {
                if (bar.hover < 0 && building) Say("The bar was in the way. Pull again.");
                pointer.Tick(0.04f, 0.6f);
                return;
            }
        }
        if (!building) return;
        if (Time.time < _deafUntil) { Log("no: a click too many, a moment after a choice"); return; }
        if (other) { Say("This hand builds now."); return; }
        if (house.codeField != null && house.codeField.isFocused) return;
        bool closes = menuOpen;
        if (closes) Park();
        if (house.table == null || house.level == 0) { Say("The house is on its way."); return; }
        if (_dirty) Recount();
        if (_sent >= 0) Answered(house.Answer(_sent));
        _built = false;
        _pressedAt = Time.time; _namedAt = -10;
        if (state == PINNED)
        {
            Follow();
            if (_carry)
            {
                _second = true; _swallow = false; _onlyDrag = false;
                Log("press " + Hands() + " puts it down");
                Hold(PRESSED);
                return;
            }
            // near the corner it may become the drag that was meant at first; without one the corner stays pinned
            double px = _x - _x0, py = _y - _y0;
            Vector3 pin = view.transform.TransformPoint(At(_x0, _y0, 0)) - pointer.from;
            _second = px * px + py * py > 360000 && Vector3.Angle(pin, pointer.dir) > 3f;
            _swallow = false; _onlyDrag = false;
            DropAsk();
            Log("press " + Hands() + (_second ? " second corner" : " at the pinned corner"));
            Hold(PRESSED);
            return;
        }
        Look();
        Target();
        Tip();
        Log("press " + Hands() + " " + HBMenu.ToolName(tool) + "/" + HBMenu.KindName(tool, kind) + " hit=" + (_board ? "board" : _thing > 0 ? HBSchema.KindName(KindOf(_thing)) + " " + _thing : _floor ? "floor" : "none") + " -> " + VerbName());
        Unsay();
        if (_sameArmed) { _sameArmed = false; Same(_thing); bar.Refresh(); return; }
        if (verb == V_NONE) { if (!closes) Refuse(_miss); else Unpark(); return; }
        if (verb == V_HOUSE) { HouseItem(); return; }
        DropAsk(); // whoever goes on building has not said yes
        Snap(false);
        if (NewKey()) Plan(false);
        _second = false; _swallow = false;
        _onlyDrag = closes; _carry = false; _back = -1; _only = 0;
        _x0 = _sx; _y0 = _sy; _rawX = _x; _rawY = _y;
        _pressTip = pointer.from + pointer.dir * _hitDist;
        Grab();
        pointer.Tick(0.02f, 0.4f);
        Hold(PRESSED);
    }

    /// Is the beam on the bar? With a corner pinned only a tile counts.
    private bool OnBar()
    {
        if (state != PINNED) return bar.Aim(pointer.from, pointer.dir) >= 0;
        stroke = false; // the bar steps back from a stroke, but this one is only waiting
        bool on = bar.Aim(pointer.from, pointer.dir) >= 0 && bar.hover >= 0;
        stroke = true;
        return on; // the command takes the corner away itself: for Undo that is all it does
    }

    private string Hands() { return !vr ? "desk" : pointer.right ? "R" : "L"; }

    private void Hold(int s)
    {
        state = s;
        bool was = stroke;
        stroke = s == PRESSED || s == DRAGGING || s == PINNED;
        _pressFrom = pointer.from; _pressDir = pointer.dir;
        if (was != stroke) bar.Refresh();
        if (was && !stroke) others.Stop();
    }

    private bool Moves() { return verb == V_WALL || verb == V_END || verb == V_SLIDE || verb == V_EDGE || verb == V_MOVE || verb == V_STRETCH || verb == V_CLIMB || verb == V_DEVICE; }

    /// Remembers what was grabbed and how it follows the beam.
    private void Grab()
    {
        int[] t = house.table;
        _rested = false; _tilt = 0; _planeZ = 0; _manyCount = 0; _grabX = 0; _grabY = 0;
        if (_id == 0) return;
        int o = HBStore.Find(t, _id);
        Array.Copy(t, o, _was, 0, HBSchema.STRIDE);
        if (verb == V_DELETE) { _many[0] = _id; _manyCount = 1; _manyType = TypeOf(o); return; }
        if (verb == V_SLIDE || verb == V_EDGE || verb == V_OPEN)
        {
            HBRules.WallDistance(t, verb == V_OPEN ? o : HBStore.Find(t, t[o + HBSchema.O_WALL]), _x, _y, _along);
            _rawX = _along[0]; // along the wall
            if (verb == V_SLIDE) _grabX = _along[0] - t[o + HBSchema.O_OFFSET] - t[o + HBSchema.O_WIDTH] * 0.5;
            return;
        }
        // The grabbed spot stays under the beam: it moves on the level plane through that spot. A flat beam hardly
        // meets such a plane, so it is tilted down once to the thing's foot and keeps that tilt: looking up then
        // pushes the thing away, looking down pulls it near.
        Vector3 d = view.transform.InverseTransformDirection(pointer.dir), e = view.transform.InverseTransformPoint(pointer.from) * 1000f;
        if (d.y > -0.342f)
        {
            float dx = (float)_x - e.x, dy = (float)_y - e.z;
            _tilt = Mathf.Atan2(_elev - e.y, Mathf.Max(100f, Mathf.Sqrt(dx * dx + dy * dy))) - Mathf.Asin(d.y);
        }
        else _planeZ = (float)_z;
        if (verb == V_WALL)
        {
            double len = HBStore.WallLength(t, o);
            _normX = -(t[o + HBSchema.Y1] - t[o + HBSchema.Y0]) / len; _normY = (t[o + HBSchema.X1] - t[o + HBSchema.X0]) / len;
        }
        else if (verb == V_END) { _grabX = t[o + (_end == 0 ? HBSchema.X0 : HBSchema.X1)] - _x; _grabY = t[o + (_end == 0 ? HBSchema.Y0 : HBSchema.Y1)] - _y; }
        else if (verb != V_STRETCH) { _grabX = t[o + HBSchema.X0] - _x; _grabY = t[o + HBSchema.Y0] - _y; }
    }
    private float _tilt; // radians added to the beam's slope during this stroke

    private int TypeOf(int o)
    {
        int[] t = house.table;
        int k = t[o + HBSchema.KIND];
        return k * 10 + (k != HBSchema.K_OPENING ? 0 : t[o + HBSchema.O_TYPE] == HBSchema.OP_WINDOW ? 1 : 2);
    }

    /// The point the stroke follows now. False when the beam has left it: the last good one stays.
    private bool StrokePoint()
    {
        int[] t = house.table;
        if (_carry && verb != V_SLIDE)
        {
            // carried things go where the player looks, as new furniture does: to the foot of a wall or onto the floor
            Look();
            int c = HBStore.Find(t, _id);
            if (c < 0 || _board || (_hitId == 0 && !_floor)) return false;
            bool self = _hitId == _id;
            _x = self ? t[c + HBSchema.X0] : _hitId > 0 ? _hitX : _floorX; _y = self ? t[c + HBSchema.Y0] : _hitId > 0 ? _hitY : _floorY;
            _tip = pointer.from + pointer.dir * (_hitId > 0 ? _hitDist : _floorDist);
            return true;
        }
        if (verb == V_OPEN || verb == V_EDGE || verb == V_SLIDE)
        {
            int o = HBStore.Find(t, _id);
            if (o < 0) return false;
            int w = verb == V_OPEN ? o : HBStore.Find(t, t[o + HBSchema.O_WALL]);
            if (verb == V_SLIDE)
            {
                Look(); // a door may change walls
                if (_hitKind == HBSchema.K_WALL && _hitAt != w) { _x = _hitX; _y = _hitY; _tip = pointer.from + pointer.dir * _hitDist; return true; }
            }
            if (!OnWall(t, w)) return false;
            _tip = pointer.from + pointer.dir * _wallDist;
            return true;
        }
        if (_tilt != 0)
        {
            Vector3 d = view.transform.InverseTransformDirection(pointer.dir), from = view.transform.InverseTransformPoint(pointer.from);
            float slope = Mathf.Asin(d.y) + _tilt, flat = Mathf.Sqrt(d.x * d.x + d.z * d.z);
            if (slope > -0.02f || slope < -1.5f || flat < 0.01f) return false;
            float far = (_elev * 0.001f - from.y) / Mathf.Tan(slope);
            if (far < 0 || far > FAR) return false;
            _x = (from.x + d.x / flat * far) * 1000.0; _y = (from.z + d.z / flat * far) * 1000.0;
            _tip = pointer.from + pointer.dir * (far / Mathf.Max(0.1f, flat));
            return true;
        }
        Plane(_planeZ);
        if (!_floor) return false;
        _x = _floorX; _y = _floorY;
        _tip = pointer.from + pointer.dir * _floorDist;
        return true;
    }

    private void Follow()
    {
        if (state == PRESSED && !_second)
        {
            // a hand is never quite still: a press is a tap until the aim has clearly moved
            float turned = Vector3.Angle(_pressDir, pointer.dir), walked = (pointer.from - _pressFrom).magnitude;
            if (turned < (vr ? 2.5f : 1.5f) && walked < (vr ? 0.06f : 0.25f) && !Stepped()) { _tip = pointer.from + pointer.dir * Mathf.Min(_hitDist, _floor ? _floorDist : 5f); return; }
            state = DRAGGING;
            DropParked("a drag beside it");
        }
        if (verb == V_DELETE) { Sweep(); if (NewKey()) Plan(true); return; }
        if (_pictureDue) { Finish(); return; }
        if (!StrokePoint()) return;
        Snap(true);
        if (!NewKey()) return;
        if (state != PINNED) pointer.Tick(0.02f, 0.25f);
        Plan(true);
    }

    /// VR, far away: one step in length is less than the hand's dead zone. So once the pull has come to rest, a whole
    /// step along the thing's length counts as a drag too.
    private bool Stepped()
    {
        if (!vr || Time.time - _pressedAt < 0.15f) return false;
        bool opening = verb == V_OPEN || verb == V_EDGE;
        if (!opening && verb != V_STRETCH && (verb != V_PIECE || !HBPlace.Stretches(_piece))) return false;
        int[] t = house.table;
        int o = _id > 0 ? HBStore.Find(t, _id) : -1;
        if ((o < 0 && verb != V_PIECE) || !StrokePoint()) return false;
        double at;
        if (opening) { HBRules.WallDistance(t, verb == V_OPEN ? o : HBStore.Find(t, t[o + HBSchema.O_WALL]), _x, _y, _along); at = _along[0]; }
        else
        {
            int turn = verb == V_PIECE ? _lastTurn : t[o + HBSchema.U_ROT];
            at = _y * HBStore.Cos(turn) - _x * HBStore.Sin(turn);
        }
        if (!_rested) { _rested = true; _restAt = at; }
        return Math.Abs(at - _restAt) >= STEP;
    }
    private bool _rested;
    private double _restAt;

    /// A delete stroke collects everything of the first thing's type. Walls go one by one: too much hangs on them.
    private void Sweep()
    {
        Look(); Target(); Tip();
        int id = _id;
        verb = V_DELETE; _id = _many[0]; _end = -1;
        int o = id > 0 ? HBStore.Find(house.table, id) : -1;
        if (o < 0 || _manyCount >= _many.Length || TypeOf(o) != _manyType) return;
        int k = house.table[o + HBSchema.KIND];
        if (k != HBSchema.K_OPENING && k != HBSchema.K_FURNITURE && k != HBSchema.K_STAIR) return;
        for (int i = 0; i < _manyCount; i++) if (_many[i] == id) return;
        _many[_manyCount] = id; _manyCount++;
        pointer.Tick(0.02f, 0.4f);
    }

    /// Trigger up.
    public void Release()
    {
        if (_onTile >= 0)
        {
            int tile = _onTile;
            _onTile = -1; _swallow = false;
            if (!menuOpen) return;
            if (tap.Aim(pointer.from, pointer.dir) >= 0 && tap.hover == tile) Choose(tile); else Log("menu: let go beside the tile");
            return;
        }
        if (_swallow) { _swallow = false; return; }
        if (!Busy()) return;
        if (_dirty) Recount(); // never send a plan for a house that has changed since
        if (!Busy()) { _swallow = false; return; }
        if (_pictureDue) Finish();
        Follow(); // the aim may have moved since the last frame, or there was no frame in between
        if (_pictureDue) Finish();
        bool dragged = state == DRAGGING;
        if (!dragged && !_second)
        {
            if (_onlyDrag) { int menu = _parked; _parked = 0; Let(); _parked = menu; Unpark(); return; }
            if (verb == V_DRAW && KindOf(_thing) == HBSchema.K_WALL) { _id = _thing; OpenMenu(); return; } // a corner of what stands there
            if (verb == V_DRAW) { Hold(PINNED); Again(); Log("pinned"); pointer.Tick(0.03f, 0.5f); return; }
            if (Moves() || verb == V_SPOT)
            {
                Log("tap, the aim turned " + Vector3.Angle(_pressDir, pointer.dir).ToString("F1") + " degrees, the hand moved " + (pointer.from - _pressFrom).magnitude.ToString("F2") + " m");
                OpenMenu();
                return;
            }
        }
        if (_code != HBRules.OK)
        {
            string why = _why;
            Log("plan refused with code " + _code + ", " + VerbName() + (dragged ? ", dragged" : ", tapped"));
            bool still = _code == HBRules.NOTHING && (Moves() || (verb == V_DRAW && _sx == _x0 && _sy == _y0));
            if (dragged && verb == V_OPEN) why += " To move the wall, choose Change.";
            if (_carry && !still) { _second = false; Hold(PINNED); Again(); Refuse(why); return; } // still in hand: the next press may find a better place
            bool carried = _carry;
            Let();
            if (carried) Say("Left where it was.");
            if (still) Log("no: back where it was"); else Refuse(why);
            return;
        }
        _hints[tool]++;
        string did = VerbName();
        if (verb == V_WALL) did += " " + _got[0] + " mm, aimed at " + _sx;
        if (verb == V_PIECE) { _free = _lastTurn; _turn = -1; _step++; }
        _second = false; _manyCount = 0;
        string built = verb == V_DELETE ? "Deleted" + _line.Substring(6) : verb == V_WALL ? "Wall moved " + M(_got[0]) : verb == V_SLIDE || verb == V_MOVE || verb == V_CLIMB || verb == V_DEVICE ? "Moved" : "Done: " + (verb == V_DRAW ? _line.Substring(4) : _line);
        Hold(HOVER);
        Send(did);
        Home();
        if (_sent < 0) return;
        Built(built);
    }

    /// A stroke that began in the menu is over: nothing is carried, and the tool is the one from before.
    private void Home()
    {
        _carry = false; _only = 0;
        int to = _back;
        _back = -1;
        if (to < 0 || to == tool) return;
        tool = to; kind = _kinds[to];
        Fresh();
        Again();
        bar.Refresh();
    }

    /// What was just done, for line 1. It stays until the player aims at something else.
    private void Built(string words)
    {
        _built = true;
        _builtGone = words.StartsWith("Deleted");
        _builtLine = words + (words.EndsWith(".") ? "" : ".");
    }

    // Right after an edit the beam still rests on what was just made; a new ghost or a reason there would only confuse.
    private bool _built, _builtGone;
    private string _builtLine = "";

    private void AimAgain()
    {
        if (!_built) return;
        _built = false;
        Look(); Target(); Snap(false); Again();
    }

    /// Hands a good plan to the referee. Its ghost, made from _tryOps and _scratch, waits for the answer.
    private void Send(string what)
    {
        int n = _ops[0];
        Unsay(); // whatever an earlier press was refused for is over
        ClearGhost();
        Ghosts(_tryOps, _scratch, L_WAIT);
        float from = Time.realtimeSinceStartup;
        _sent = house.Submit(_ops);
        float took = (Time.realtimeSinceStartup - from) * 1000f;
        _sentAt = Time.time; _slowSaid = false;
        Log((_sent < 0 ? "no: not sent, " : "done ") + what + ", " + n + " ops, held " + HBGrid.Round((Time.time - _pressedAt) * 1000) + " ms, slowest plan " + _slowest.ToString("F1") + " ms, sending " + took.ToString("F1") + " ms");
        _slowest = 0;
        if (_sent < 0) Let(); else pointer.Tick(0.06f, 0.8f);
    }

    private void Answered(int code)
    {
        _sent = -1;
        int from = _goUpFrom;
        _goUpFrom = 0;
        ClearGhost();
        Again();
        if (menuOpen)
        {
            if (_looking) // the menu goes on with the thing as it looks now
            {
                _looking = false;
                int own = HBStore.Find(house.table, menuId);
                if (own >= 0) Array.Copy(house.table, own, _menuWas, 0, HBSchema.STRIDE);
                KeysAgain();
                _changedAt = -10; _keysChangedAt = -10;
            }
            Preview(_menuHover);
        }
        if (code > HBRules.OK) { pointer.Tick(0.04f, 1f); Log("no: " + house.Reason(code)); }
        if (code != HBRules.OK || from == 0) return;
        int up = HBGeom.LevelAbove(house.table, from);
        if (up >= 0) GoTo(house.table[up]);
    }

    /// Ends a stroke without a change.
    private void Let()
    {
        _second = false; _manyCount = 0; _pictureDue = false;
        DropParked("the stroke ended");
        if (stroke) Hold(building ? HOVER : AWAY);
        Home();
        ClearGhost();
        Again();
    }

    /// Stops what is going on, as if it had never begun. True when there was something to stop.
    public bool Cancel()
    {
        if (!_started) return false;
        if (menuOpen) { CloseMenu("cancel"); return true; }
        if (_sameArmed) { _sameArmed = false; Unsay(); return true; }
        if (!stroke && slots != 0) { slots = 0; DropAsk(); Unsay(); Again(); Changed(); return true; }
        if (!stroke) { bool asked = ask; DropAsk(); if (asked) Unsay(); return asked; }
        if (Busy()) _swallow = true; else _deafUntil = 0; // a corner or a thing in hand is given up: the next press is meant
        Let();
        Unsay(); // the ghost is gone: that says it
        Log("cancelled");
        return true;
    }

    public void NoKey() { if (!Cancel()) Do(HBMenu.CMD_REFUSE, 0); }
    public void ShortGrip() { if (building && _over < 0 && Turnable()) TurnKey(); else bar.Come(); }

    /// Says why nothing happened, where the player looks and in the hand.
    private void Refuse(string why)
    {
        if (why.Length == 0) why = "That did not work. Try again.";
        if (tagText.Contains(why)) _flashUntil = Time.time + 0.3f; // it says so already: at least it moves
        Say(why);
        Log("no: " + why);
        pointer.Tick(0.03f, 1f);
        if (vr) SendCustomEventDelayedSeconds(nameof(_SecondTick), 0.09f);
    }
    public void _SecondTick() { pointer.Tick(0.03f, 1f); }

    // ---------------------------------------------------------------- keys that act on what is under the beam

    private int KindOf(int id) { int o = id > 0 ? HBStore.Find(house.table, id) : -1; return o < 0 ? 0 : house.table[o + HBSchema.KIND]; }

    private bool Turnable()
    {
        return verb == V_PIECE || verb == V_STAIR || Turns(_id);
    }

    private bool Turns(int id)
    {
        int k = KindOf(id);
        return k == HBSchema.K_FURNITURE || k == HBSchema.K_STAIR || (k == HBSchema.K_OPENING && house.table[HBStore.Find(house.table, id) + HBSchema.O_TYPE] <= HBSchema.OP_BACKDOOR);
    }

    public void TurnKey()
    {
        if (!building || Busy() || _sent >= 0) return;
        if (menuOpen)
        {
            _tileAt = Time.time;
            if (Offered(HBMenu.TAP_TURN)) Choose(HBMenu.TAP_TURN); else Refuse("This does not turn.");
            return;
        }
        if (_carry) { Say("Put it down first."); return; }
        if (state == PINNED) Cancel();
        AimAgain();
        int by = house.table[HBSchema.GRID_KIND] == HBGrid.HEX ? 30 : 90;
        bool ghost = verb == V_PIECE || verb == V_STAIR || (_onBar && (tool == HBMenu.T_FURNITURE || tool == HBMenu.T_STAIRS));
        if (ghost) { Unsay(); _turn = (_lastTurn + by) % 360; _lastTurn = _turn; Log("cmd turn by " + Source()); Again(); return; }
        if (!Turnable()) { Refuse("Point at furniture, a door or stairs to turn it."); return; }
        Log("cmd turn by " + Source());
        PlanTurn(_id);
        Quick("turn");
    }

    private void PlanTurn(int id)
    {
        int[] t = house.table;
        int o = HBStore.Find(t, id), k = t[o + HBSchema.KIND];
        _ops[0] = 0;
        if (k == HBSchema.K_FURNITURE) _code = HBPlace.FurnitureTurn(t, _ops, id, t[HBSchema.GRID_KIND] == HBGrid.HEX ? 30 : 90);
        else if (k == HBSchema.K_STAIR) _code = HBPlace.StairMove(t, _ops, id, t[o + HBSchema.X0], t[o + HBSchema.Y0], (t[o + HBSchema.S_DIR] + 90) % 360);
        else _code = HBPlace.Hinge(t, _ops, id);
    }

    /// What X would delete: the thing under the crosshair, whatever tool is chosen. Floors and holes only with Delete.
    private int Deletable()
    {
        if (tool == HBMenu.T_HOUSE) return 0;
        if (tool == HBMenu.T_DELETE) return _id;
        int k = KindOf(_thing);
        return k == HBSchema.K_WALL || k == HBSchema.K_OPENING || k == HBSchema.K_FURNITURE || k == HBSchema.K_STAIR || k == HBSchema.K_ELECTRICAL ? _thing : 0;
    }

    public void DeleteKey()
    {
        if (!building || Busy() || _sent >= 0) return;
        if (menuOpen) { _tileAt = Time.time; Choose(HBMenu.TAP_DELETE); return; }
        if (_carry) { int held = _id; Cancel(); Log("cmd delete by " + Source()); DeleteThing(held); return; }
        if (state == PINNED) Cancel();
        AimAgain();
        int id = Deletable();
        if (id == 0) { Refuse(tool == HBMenu.T_HOUSE ? "X does not delete with House chosen." : "Nothing here to delete."); return; }
        Log("cmd delete by " + Source());
        DeleteThing(id);
    }

    private void DeleteThing(int id)
    {
        _ops[0] = 0;
        _code = HBRoom.Delete(house.table, _ops, id);
        _id = id; _manyCount = 0;
        string words = "Deleted" + DeleteWords(house.table).Substring(6);
        Hold(state); // from this aim on
        if (Quick("delete")) Built(words);
    }

    /// Tries and sends a plan that needs no stroke.
    private bool Quick(string what)
    {
        _pressedAt = Time.time;
        if (_code == HBRules.OK) _code = HBEdit.Try(house.table, _ops, Scratch(), _tryOps, _tryUndo);
        if (_code == HBRules.OK) { Send(what); return _sent >= 0; }
        Refuse(_code == HBRules.NOTHING ? "Nothing to change here." : house.Reason(_code));
        Again();
        return false;
    }

    private float _slowest; // milliseconds in one frame, since the last edit was sent

    private int[] Scratch()
    {
        if (_scratch == null || _scratch.Length != house.table.Length) _scratch = new int[house.table.Length];
        return _scratch;
    }

    // ---------------------------------------------------------------- the menu a tap on an existing thing opens

    private Vector3 _pressTip, _menuFrom;
    private float _menuSince;
    private bool _onFloor, _looking;  // the menu is for a spot of the floor; a new look is on its way to the house
    private int _menuTiles, _menuX, _menuY, _menuHover, _menuBase, _menuLevel;
    private int[] _menuWas, _seenOps;  // the thing as it was tapped, and the edit the player has been shown
    private int[] _keyDelete, _keyTurn; // what X and T would do, as the menu's first line tells it
    private float _tileAt, _changedAt = -10, _keysChangedAt = -10;

    private bool Offered(int tile) { return (_menuTiles & (1 << tile)) != 0; }

    /// The tapped thing and the tapped spot are kept; whatever is chosen acts on them, wherever the beam is by then.
    private void OpenMenu()
    {
        _onFloor = verb == V_SPOT;
        int id = _onFloor ? _spot : _id, k = KindOf(id);
        int[] t = house.table;
        const int ALWAYS = (1 << HBMenu.TAP_MOVE) | (1 << HBMenu.TAP_DELETE);
        if (_onFloor)
        {
            bool hole = id > 0 && t[HBStore.Find(t, id) + HBSchema.FL_TYPE] == HBSchema.FLOOR_VOID;
            _menuTiles = (hole ? 0 : (1 << HBMenu.TAP_FURNISH) | (1 << HBMenu.TAP_WALL) | (1 << HBMenu.TAP_ROOM)) | (id > 0 ? 1 << HBMenu.TAP_DELETE : 0);
            _menuX = HBGrid.Round(_rawX); _menuY = HBGrid.Round(_rawY);
        }
        else if (k == HBSchema.K_WALL)
        {
            _menuTiles = ALWAYS | (1 << HBMenu.TAP_DOOR) | (1 << HBMenu.TAP_WINDOW) | (1 << HBMenu.TAP_DRAW);
            // straight across to the wall's middle line, so that no other wall is nearer
            int w = HBStore.Find(t, id);
            HBRules.WallDistance(t, w, _rawX, _rawY, _along);
            double part = _along[0] / HBStore.WallLength(t, w);
            _menuX = HBGrid.Round(t[w + HBSchema.X0] + (t[w + HBSchema.X1] - t[w + HBSchema.X0]) * part);
            _menuY = HBGrid.Round(t[w + HBSchema.Y0] + (t[w + HBSchema.Y1] - t[w + HBSchema.Y0]) * part);
        }
        else if (k == HBSchema.K_ELECTRICAL) _menuTiles = ALWAYS;
        else _menuTiles = ALWAYS | (Turns(id) ? 1 << HBMenu.TAP_TURN : 0) | (HBMenu.Looks(t, HBStore.Find(t, id)) > 1 ? 1 << HBMenu.TAP_LOOK : 0) | (1 << HBMenu.TAP_SAME);
        if (_menuWas == null) { _menuWas = new int[HBSchema.STRIDE]; _seenOps = HBEdit.NewBatch(HBEdit.MAX_OPS); _keyDelete = HBEdit.NewBatch(HBEdit.MAX_OPS); _keyTurn = HBEdit.NewBatch(HBEdit.MAX_OPS); }
        if (id > 0) Array.Copy(t, HBStore.Find(t, id), _menuWas, 0, HBSchema.STRIDE);
        _looking = false;
        _menuBase = t[HBSchema.BASELINE]; _menuLevel = house.level; _changedAt = -10; _keysChangedAt = -10;
        Let();
        Unsay();
        menuOpen = true; menuId = id;
        _menuSince = Time.time; _menuFrom = Networking.LocalPlayer.GetPosition();
        state = IDLE; verb = V_NONE; _id = id; _thing = 0;
        tap.Open(_pressTip, pointer.eye, pointer.look, pointer.from, pointer.dir, vr, _menuTiles);
        Log("menu for " + (id > 0 ? HBSchema.KindName(k) + " " + id : "the floor"));
        pointer.Tick(0.03f, 0.5f);
        _menuHover = -1;
        KeysAgain();
        Preview(-1);
    }

    private void CloseMenu(string why)
    {
        DropParked(why);
        if (!menuOpen) return;
        LeaveMenu();
        tap.Close();
        ClearGhost();
        Log("menu closed: " + why);
    }

    private void LeaveMenu()
    {
        menuOpen = false; menuId = 0; _id = 0; _why = ""; _hint = ""; _line = "";
        Again();
        _tagDirty = true;
    }

    /// A press beside the menu begins a stroke like any other. The menu is still to be seen until it is clear what the
    /// press was: a drag closes it, a tap closes it too, but not the second tap of a double click.
    private void Park()
    {
        int id = menuId > 0 ? menuId : -1;
        LeaveMenu();
        ClearGhost();
        _parked = id;
    }

    private void Unpark()
    {
        if (_parked == 0) return;
        if (Time.time - _menuSince > 0.35f) { DropParked("a press beside it"); return; }
        menuOpen = true; menuId = Math.Max(0, _parked); _parked = 0;
        state = IDLE; verb = V_NONE; _id = menuId; _thing = 0; _menuHover = -1;
        _seenOps[0] = 0;
        MenuAgain(); // the house may have changed in the meantime
    }

    private void DropParked(string why)
    {
        if (_parked == 0) return;
        _parked = 0;
        tap.Close();
        Log("menu closed: " + why);
    }

    /// Closes the menu when its thing is not what was tapped any more.
    private bool Stale()
    {
        int[] t = house.table;
        int o = menuId > 0 ? HBStore.Find(t, menuId) : -1;
        if (t[HBSchema.BASELINE] == _menuBase && house.level == _menuLevel && (menuId == 0 || (o >= 0 && (_looking || HBStore.Same(t, o, _menuWas, 0))))) return false;
        CloseMenu("the thing changed");
        Refuse("Someone else changed that.");
        return true;
    }

    /// The house changed with the menu open. What the tile under the beam would do may be something else now.
    private void MenuAgain()
    {
        if (Stale()) return;
        PlanTile(_menuHover);
        if (!SameOps(_ops, _seenOps)) _changedAt = Time.time;
        if (KeysAgain()) _keysChangedAt = Time.time;
        Preview(_menuHover);
    }

    /// Works out what X and T would do. True when that is something else than before.
    private bool KeysAgain()
    {
        PlanTile(HBMenu.TAP_DELETE);
        bool other = !SameOps(_ops, _keyDelete);
        Array.Copy(_ops, _keyDelete, HBEdit.OpAt(_ops[0]));
        if (!Offered(HBMenu.TAP_TURN)) return other;
        PlanTile(HBMenu.TAP_TURN);
        other = other || !SameOps(_ops, _keyTurn);
        Array.Copy(_ops, _keyTurn, HBEdit.OpAt(_ops[0]));
        return other;
    }

    private bool SameOps(int[] a, int[] b)
    {
        if (a[0] != b[0]) return false;
        int n = HBEdit.OpAt(a[0]);
        for (int i = 1; i < n; i++) if (a[i] != b[i]) return false;
        return true;
    }

    private void MenuFrame(float menuDist, float barDist)
    {
        if (Time.time - _menuSince > 10f) { CloseMenu("10 s"); return; }
        if ((Networking.LocalPlayer.GetPosition() - _menuFrom).magnitude > 2f) { CloseMenu("walked away"); return; }
        if (menuDist >= 0 || barDist >= 0) _tip = pointer.from + pointer.dir * (menuDist >= 0 ? menuDist : barDist);
        else if (vr) { Look(); Tip(); }
        int over = menuDist >= 0 ? tap.hover : -1;
        if (over == _menuHover) return;
        _menuHover = over;
        if (over >= 0) pointer.Tick(0.02f, 0.3f);
        Preview(over);
    }

    /// Works out what a tile would do, into _ops and _code.
    private void PlanTile(int tile)
    {
        _ops[0] = 0; _code = HBRules.NOTHING;
        if (menuId == 0) return; // over bare floor every tile only begins something
        if (tile == HBMenu.TAP_TURN) PlanTurn(menuId);
        else if (tile == HBMenu.TAP_LOOK) _code = HBMenu.NextLook(house.table, _ops, menuId);
        else if (tile == HBMenu.TAP_DELETE) _code = HBRoom.Delete(house.table, _ops, menuId);
        else if (tile == HBMenu.TAP_DOOR || tile == HBMenu.TAP_WINDOW)
        {
            _code = HBPlace.OpeningSized(house.table, _ops, house.level, _menuX, _menuY, tile == HBMenu.TAP_DOOR ? -1 : HBSchema.OP_WINDOW, 0, 0, -1);
            if (_code == HBRules.OK && _ops[HBEdit.OpAt(0) + 1 + HBSchema.O_WALL] != menuId) { _ops[0] = 0; _code = HBRules.OPENING_OUTSIDE; } // never in another wall than the tapped one
        }
    }

    /// Shows what the tile under the beam would do, or with -1 just the thing the menu is for.
    private void Preview(int tile)
    {
        float from = Time.realtimeSinceStartup;
        int[] t = house.table;
        ClearGhost();
        _why = ""; _hint = ""; _manyCount = 0; _tagDirty = true;
        view.Mark(0, menuId, tile == HBMenu.TAP_DELETE ? L_BAD : tile == HBMenu.TAP_DOOR || tile == HBMenu.TAP_WINDOW ? L_THIN : L_HOVER); // thin, so that the new opening stands out
        _seenOps[0] = 0;
        if (tile < 0)
        {
            string what = DeleteWords(t);
            _line = _onFloor && !Offered(HBMenu.TAP_FURNISH) ? "Hole in the floor" : _onFloor ? "What goes here?" : what.Length > 8 ? what.Substring(7, 1).ToUpper() + what.Substring(8) : "";
            _hint = vr ? "Pull on a tile. Beside it: close." : "Click a tile. Beside it: close.";
            return;
        }
        _line = tile == HBMenu.TAP_DELETE ? DeleteWords(t) : HBMenu.TapName(tile);
        if (tile == HBMenu.TAP_MOVE) _hint = "Then " + (vr ? "pull" : "click") + " where it should go.";
        if (tile == HBMenu.TAP_WALL || tile == HBMenu.TAP_ROOM || tile == HBMenu.TAP_DRAW) _hint = "Then " + (vr ? "pull" : "click") + (tile == HBMenu.TAP_WALL ? " at its other end." : " at the other corner.");
        if (tile == HBMenu.TAP_FURNISH) _hint = "Choose on the bar, then " + (vr ? "pull." : "click.");
        if (tile == HBMenu.TAP_SAME || _hint.Length > 0) return;
        PlanTile(tile);
        Array.Copy(_ops, _seenOps, HBEdit.OpAt(_ops[0]));
        if (_code == HBRules.OK) _code = HBEdit.Try(t, _ops, Scratch(), _tryOps, _tryUndo);
        if (_code == HBRules.OK)
        {
            if (tile == HBMenu.TAP_LOOK) // no ghost: the thing itself changes with each press, and shows better what it looks like
            {
                int o = HBStore.Find(t, menuId);
                _line = "Look: " + HBMenu.LookName(t, o) + ", " + (HBMenu.LookOf(t, o) + 1) + " of " + HBMenu.Looks(t, o);
                _hint = vr ? "Pull: the next one." : "Click: the next one.";
            }
            else if (tile != HBMenu.TAP_DELETE) Ghosts(_tryOps, _scratch, L_GOOD);
            int r = tile == HBMenu.TAP_DOOR || tile == HBMenu.TAP_WINDOW ? OpeningIn() : -1;
            if (r >= 0) _line = OpeningWords(_scratch, r);
        }
        else { _why = house.Reason(_code); view.GhostEnd(Refused(t)); }
        Spent(from);
    }

    private void Choose(int tile)
    {
        int id = menuId;
        Log("menu: " + HBMenu.TapName(tile));
        if (_dirty) Recount(); // looks at the thing again, and at what the tile would do
        if (!menuOpen) return;
        if (!Offered(tile)) { Refuse(tile == HBMenu.TAP_DELETE ? "Nothing here to delete." : "That does not go here."); return; }
        if (_sent >= 0) { Say("One moment."); return; }
        if ((tile == _menuHover ? _changedAt : _keysChangedAt) > _tileAt - 0.3f)
        {
            // it would do something else than what stood there when the player decided
            _changedAt = -10; _keysChangedAt = -10;
            Refuse("Someone changed that. Look again.");
            return;
        }
        if (tile == HBMenu.TAP_SAME) { CloseMenu("chosen"); Same(id); bar.Refresh(); return; }
        if (tile == HBMenu.TAP_MOVE) { CloseMenu("chosen"); Carry(id); return; }
        if (tile == HBMenu.TAP_WALL || tile == HBMenu.TAP_ROOM || tile == HBMenu.TAP_DRAW) { CloseMenu("chosen"); DrawFrom(tile == HBMenu.TAP_WALL ? 1 : tile == HBMenu.TAP_ROOM ? 2 : 0); return; }
        if (tile == HBMenu.TAP_FURNISH)
        {
            CloseMenu("chosen");
            SetTool(HBMenu.T_FURNITURE);
            _deafUntil = Time.time + DOUBLE;
            Say(vr ? "Pull to place it. The bar has the others." : "Click to place it. E and Q: others.");
            bar.Refresh();
            return;
        }
        if (tile == HBMenu.TAP_LOOK)
        {
            PlanTile(tile);
            _looking = true; _menuSince = Time.time; // the menu stays, for the next look
            if (!Quick("look")) { _looking = false; Preview(_menuHover); }
            return;
        }
        PlanTile(tile);
        string words = tile == HBMenu.TAP_DELETE ? "Deleted" + DeleteWords(house.table).Substring(6) : "Turned";
        Hold(state); // what was done stays named until the aim leaves this spot
        if (!Quick(tile == HBMenu.TAP_TURN ? "turn" : tile == HBMenu.TAP_DELETE ? "delete" : tile == HBMenu.TAP_DOOR ? "new door" : "new window")) { Preview(_menuHover); return; } // the reason is told, the other tiles are still there
        int r = tile == HBMenu.TAP_DOOR || tile == HBMenu.TAP_WINDOW ? OpeningIn() : -1;
        LeaveMenu();
        tap.Close();
        Log("menu closed: chosen");
        Built(r >= 0 ? "Done: " + OpeningWords(_scratch, r) : words);
    }

    const float DOUBLE = 0.35f; // the second half of a double click on a tile must not end what the tile has just begun

    /// Move: the thing follows the beam with no trigger held, and the next press puts it down.
    private void Carry(int id)
    {
        int[] t = house.table;
        int o = HBStore.Find(t, id), k = KindOf(id);
        if (o < 0) { Refuse(house.Reason(HBRules.NO_SUCH_ID)); return; }
        verb = k == HBSchema.K_WALL ? V_WALL : k == HBSchema.K_OPENING ? V_SLIDE : k == HBSchema.K_FURNITURE ? V_MOVE : k == HBSchema.K_STAIR ? V_CLIMB : V_DEVICE;
        _id = id; _thing = id; _end = -1; _spot = 0;
        _x = t[o + HBSchema.X0]; _y = t[o + HBSchema.Y0]; _z = 0; _rawX = _x; _rawY = _y;
        Grab();
        _tilt = 0; _planeZ = 0; _grabX = 0; _grabY = 0; // its middle, or the line of the wall, comes to where the beam is
        _x0 = UNSET + 2; _y0 = UNSET + 2;
        _carry = true;
        Wait();
        Log("carries " + HBSchema.KindName(k) + " " + id);
    }

    /// The first corner of a room or wall at the tapped spot, as if it had been pinned with Build.
    private void DrawFrom(int only)
    {
        int from = tool;
        SetTool(HBMenu.T_BUILD);
        SetKind(HBMenu.B_ROOM);
        _back = from; _only = only;
        verb = V_DRAW; _id = 0; _thing = 0; _end = -1;
        _x = _menuX; _y = _menuY; _z = 0;
        Snap(false);
        _x0 = _sx; _y0 = _sy; _rawX = _x; _rawY = _y;
        Grab();
        Wait();
        Log("pinned from the menu");
        bar.Refresh();
    }

    private void Wait()
    {
        _second = false; _onlyDrag = false; _swallow = false; _namedAt = -10;
        _deafUntil = Time.time + DOUBLE;
        Hold(PINNED);
        Again();
        pointer.Tick(0.03f, 0.5f);
    }

    private string OpeningWords(int[] t, int o) { return OpeningName(t[o + HBSchema.O_TYPE]) + " " + (t[o + HBSchema.O_WIDTH] * 0.001).ToString("F2") + " m"; }

    // ---------------------------------------------------------------- the plan: the only place where strokes ask the kernel for edits

    private void Plan(bool drag)
    {
        float from = Time.realtimeSinceStartup;
        int[] t = house.table;
        int lv = house.level, o = _id > 0 ? HBStore.Find(t, _id) : -1;
        _why = verb == V_NONE ? _miss : verb == V_SPOT && drag ? "To draw a room or a wall, choose Build." : "";
        _ops[0] = 0; _code = HBRules.NOTHING; _got[0] = 0;
        bool start = drag && _sx == _x0 && _sy == _y0;
        switch (verb)
        {
            case V_DRAW: if (drag && !start) PlanDraw(t, lv); break;
            case V_WALL:
                if (!drag || _sx == 0) break;
                _code = HBRoom.MoveWallFar(t, _ops, _id, _sx, STEP, _got);
                if (_ops[0] > 0 && _got[0] != 0) { if (_code != HBRules.OK && _code != HBRules.NOTHING) _why = house.Reason(_code); _code = HBRules.OK; }
                break;
            case V_END: if (drag && o >= 0) _code = HBRoom.MoveWallEnd(t, _ops, _id, _end, _sx, _sy); break;
            case V_OPEN: PlanOpening(t, lv, o, drag); break;
            case V_SLIDE: if (drag && o >= 0) PlanSlide(t, lv, o); break;
            case V_EDGE: if (drag) _code = HBPlace.OpeningResize(t, _ops, _id, _end, _sx); break;
            case V_PIECE: PlanPiece(t, lv, drag); break;
            case V_SET:
                _code = HBSets.Furnish(t, _ops, lv, HBMenu.SetOf(kind), _x, _y);
                if (_code == HBRules.NOTHING) _why = "Nothing more fits in here.";
                else if (_code == HBRules.LOOSE) _why = "Close the room with walls first.";
                else if (_code == HBRules.ROOM_SMALL) _why = "Too small for " + (HBMenu.SetOf(kind) == 3 ? "a living room." : HBMenu.SetOf(kind) == 4 ? "a dining room." : "a " + HBMenu.RoomName(HBMenu.SetOf(kind)).ToLower() + ".");
                break;
            case V_MOVE: if (drag && o >= 0) _code = HBPlace.FurnitureMove(t, _ops, _id, _sx, _sy, -(100 + t[o + HBSchema.U_ROT])); break;
            case V_STRETCH: if (drag) _code = HBPlace.FurnitureStretch(t, _ops, _id, _end, _sx, _sy); break;
            case V_STAIR:
                _code = HBPlace.Stair(t, _ops, lv, drag ? _x0 : _sx, drag ? _y0 : _sy, drag && !start ? _sy : _turn);
                if (_ops[0] > 0) _lastTurn = _ops[HBEdit.OpAt(0) + 1 + HBSchema.S_DIR];
                break;
            case V_CLIMB: if (drag) _code = HBPlace.StairMove(t, _ops, _id, _sx, _sy, -1); break;
            case V_DEVICE: if (drag && o >= 0) _code = HBPlace.DeviceMove(t, _ops, _id, _sx, _sy, t[o + HBSchema.R_Z0]); break;
            case V_DELETE: _code = _manyCount > 1 ? HBRoom.DeleteMany(t, _ops, _many, _manyCount) : HBRoom.Delete(t, _ops, _id); break;
        }
        if (verb == V_WALL && _code == HBRules.OK)
        {
            // The kernel has checked every record of this move already; a second check costs as much again, and in a
            // full house that is a jerk in the hand. So the picture is laid on without one, and one frame later.
            _pictureDue = true;
            Spent(from);
            return;
        }
        if (_code == HBRules.OK) _code = HBEdit.Try(t, _ops, Scratch(), _tryOps, _tryUndo);
        Show(t, drag);
        Spent(from);
    }

    private bool _pictureDue;

    /// Second half of planning a wall's move.
    private void Finish()
    {
        _pictureDue = false;
        float from = Time.realtimeSinceStartup;
        int[] t = house.table, s = Scratch();
        Array.Copy(t, s, s.Length);
        Array.Copy(_ops, _tryOps, HBEdit.OpAt(_ops[0]));
        for (int i = 0; i < _ops[0]; i++)
        {
            int p = HBEdit.OpAt(i);
            if (_ops[p] == HBEdit.OP_PUT) HBStore.Put(s, _ops, p + 1); else if (_ops[p] == HBEdit.OP_DELETE) HBStore.Delete(s, _ops[p + 1]);
        }
        Show(t, true);
        Spent(from);
    }

    private void Show(int[] t, bool drag)
    {
        bool good = _code == HBRules.OK;
        if (!good && _why.Length == 0 && _code != HBRules.NOTHING) _why = house.Reason(_code);
        Picture(t, drag, good);
        Words(t, drag, good);
    }

    private void Spent(float from)
    {
        planTime = (Time.realtimeSinceStartup - from) * 1000f;
        if (planTime > worstPlan) worstPlan = planTime;
        if (planTime > _slowest) _slowest = planTime;
    }

    private void PlanDraw(int[] t, int lv)
    {
        bool flat = _sx == _x0 || _sy == _y0;
        if (_only == 2 && flat) { _code = HBRules.BAD_SIZE; _why = "Go further in both directions."; }
        else if (kind == HBMenu.B_SLANTED || (kind == HBMenu.B_ROOM && (flat || t[HBSchema.GRID_KIND] == HBGrid.HEX))) _code = HBRoom.Wall(t, _ops, lv, _x0, _y0, _sx, _sy, -1);
        else if (kind == HBMenu.B_ROOM) _code = HBRoom.Room(t, _ops, lv, _x0, _y0, _sx, _sy);
        else if (flat) { _code = HBRules.BAD_SIZE; _why = "Drag from corner to corner."; }
        else _code = HBRoom.Floor(t, _ops, lv, Math.Min(_x0, _sx), Math.Min(_y0, _sy), Math.Max(_x0, _sx), Math.Max(_y0, _sy), kind == HBMenu.B_HOLE ? HBSchema.FLOOR_VOID : HBSchema.FLOOR_SOLID);
        if (_code == HBRules.NOTHING) _why = kind == HBMenu.B_ROOM && !flat ? "That room is already there." : "That is already there.";
    }

    private void PlanOpening(int[] t, int lv, int w, bool drag)
    {
        if (w < 0) { _code = HBRules.NO_WALL; return; }
        bool door = tool == HBMenu.T_DOOR, high = !door && kind == 1, like = _likeW > 0;
        int type = !door ? HBSchema.OP_WINDOW : kind == 0 ? -1 : HBSchema.OP_PASSAGE, a = HBGrid.Round(_rawX);
        if (like && door && (_likeType == HBSchema.OP_ENTRY || _likeType == HBSchema.OP_BACKDOOR) && t[w + HBSchema.W_ROLE] == HBSchema.ROLE_EXTERIOR) type = _likeType;
        int sill = like ? _likeSill : high ? 1350 : -1, tall = like ? _likeH : high ? 750 : 0;
        if (drag && Math.Abs(_sx - a) >= 300)
        {
            if (door && Math.Abs(_sx - a) > 1000) type = HBSchema.OP_PASSAGE; // wider than any door: it becomes an open doorway
            _code = HBPlace.OpeningSpan(t, _ops, t[w], a, _sx, sill, tall == 0 ? sill : sill + tall, type);
        }
        else _code = HBPlace.OpeningSized(t, _ops, lv, drag ? _x0 : _sx, drag ? _y0 : _sy, type, _likeW, tall, sill);
    }

    private void PlanSlide(int[] t, int lv, int o)
    {
        int w = HBTools.NearestWall(t, lv, _x, _y, 400, _along);
        if (w < 0) return;
        // the grabbed spot stays under the beam
        double len = HBStore.WallLength(t, w), mid = HBGrid.Round((_along[0] - (t[w] == t[o + HBSchema.O_WALL] ? _grabX : 0)) / STEP) * STEP;
        mid = Math.Max(0, Math.Min(len, mid)) / len;
        _code = HBPlace.OpeningMove(t, _ops, _id, t[w + HBSchema.X0] + (t[w + HBSchema.X1] - t[w + HBSchema.X0]) * mid, t[w + HBSchema.Y0] + (t[w + HBSchema.Y1] - t[w + HBSchema.Y0]) * mid);
    }

    private void PlanPiece(int[] t, int lv, bool drag)
    {
        int list = HBMenu.ListOf(kind);
        if (!drag)
        {
            _piece = HBMenu.PieceOf(kind);
            _info[1] = 0;
            if (list >= 0)
            {
                _piece = HBSets.NextPiece(t, lv, list, _x, _y, _info);
                if (_info[2] == 0) // no closed room to look into: the list just goes on after each press
                {
                    int n = 0;
                    while (HBSets.ListPiece(list, n) >= 0) n++;
                    if (n == 0) return;
                    int need = HBSets.Needed(list), at = _step % n;
                    _info[8] = at < need ? 0 : 1; _info[0] = at + 1; _info[1] = need;
                    _piece = HBSets.ListPiece(list, _step % n);
                }
            }
        }
        if (_piece < 0) { _why = "Nothing more on this list."; return; }
        bool aimed = drag && (_sx != _x0 || _sy != _y0);
        int free = _free;
        if (free < 0) // the first piece looks at the player
        {
            Vector3 d = view.transform.InverseTransformDirection(pointer.dir);
            free = Mathf.Abs(d.x) > Mathf.Abs(d.z) ? (d.x > 0 ? 180 : 0) : d.z > 0 ? 270 : 90;
        }
        if (aimed && HBPlace.Stretches(_piece)) _code = HBPlace.FurnitureSpan(t, _ops, lv, _piece, _x0, _y0, _sx, _sy, free);
        else _code = HBPlace.Furniture(t, _ops, lv, _piece, drag ? _x0 : _sx, drag ? _y0 : _sy, aimed ? _sy : _turn >= 0 ? _turn : -(100 + free), _likeW, _likeD);
        if (_ops[0] > 0) _lastTurn = HBPlace.Facing(_ops);
    }

    // ---------------------------------------------------------------- picture

    private void ClearGhost()
    {
        view.GhostEnd(0);
        view.Mark(0, 0, 0);
        marker.SetActive(false); snapLine.enabled = false; arrow.enabled = false; rim.enabled = false;
    }

    private void Picture(int[] t, bool drag, bool good)
    {
        int n = 0;
        if (verb == V_DELETE)
        {
            view.Mark(0, _id, L_BAD);
            for (int i = 1; i < _manyCount; i++) n = GhostOf(n, t, _many[i], L_BAD);
        }
        else
        {
            // whatever X would delete is outlined; thin when the press itself does something else
            bool mark = _id > 0 && verb != V_OPEN;
            int thin = mark || drag ? 0 : Deletable();
            view.Mark(0, mark ? _id : thin, mark ? (drag ? L_HELD : L_HOVER) : thin > 0 ? L_THIN : 0);
            if (good) { Ghosts(_tryOps, _scratch, L_GOOD); n = _ghosts; }
            else if (_code != HBRules.NOTHING) n = Refused(t);
        }
        view.GhostEnd(n);
        if (drag && good) Share();

        bool draws = verb == V_DRAW, line = false, box = draws && drag && _sx != _x0 && _sy != _y0 && kind != HBMenu.B_SLANTED;
        marker.SetActive(draws);
        if (draws)
        {
            marker.transform.localPosition = At(_sx, _sy, 20);
            int w = HBTools.NearestWall(t, house.level, _sx, _sy, 3, _along);
            line = w >= 0;
            if (line) { snapLine.SetPosition(0, At(t[w + HBSchema.X0], t[w + HBSchema.Y0], 30)); snapLine.SetPosition(1, At(t[w + HBSchema.X1], t[w + HBSchema.Y1], 30)); }
        }
        snapLine.enabled = line;
        rim.enabled = box;
        if (box) { rim.SetPosition(0, At(_x0, _y0, 40)); rim.SetPosition(1, At(_sx, _y0, 40)); rim.SetPosition(2, At(_sx, _sy, 40)); rim.SetPosition(3, At(_x0, _sy, 40)); }
        Arrow(t);
    }
    private int _ghosts;

    private Vector3 At(double x, double y, double z) { return new Vector3((float)x * 0.001f, (float)(_elev + z) * 0.001f, (float)y * 0.001f); }

    /// The outline of a good preview, for the other players.
    private void Share()
    {
        int lv = house.level;
        if (verb == V_DRAW)
        {
            bool wall = _sx == _x0 || _sy == _y0 || kind == HBMenu.B_SLANTED || (kind == HBMenu.B_ROOM && house.table[HBSchema.GRID_KIND] == HBGrid.HEX);
            others.Mine(wall ? HBOthers.SEGMENT : HBOthers.RECT, lv, _x0, _y0, _sx, _sy, 0);
            return;
        }
        int[] s = _scratch;
        int o = verb == V_PIECE ? MadeIn(HBSchema.K_FURNITURE) : verb == V_STAIR ? MadeIn(HBSchema.K_STAIR) : verb == V_OPEN ? MadeIn(HBSchema.K_OPENING) : HBStore.Find(s, _id);
        if (o < 0) return;
        int k = s[o + HBSchema.KIND];
        if (k == HBSchema.K_WALL) others.Mine(HBOthers.SEGMENT, lv, s[o + HBSchema.X0], s[o + HBSchema.Y0], s[o + HBSchema.X1], s[o + HBSchema.Y1], 0);
        else if (k == HBSchema.K_OPENING)
        {
            int w = HBStore.Find(s, s[o + HBSchema.O_WALL]);
            if (w < 0) return;
            double len = HBStore.WallLength(s, w), ux = (s[w + HBSchema.X1] - s[w + HBSchema.X0]) / len, uy = (s[w + HBSchema.Y1] - s[w + HBSchema.Y0]) / len, a = s[o + HBSchema.O_OFFSET], b = a + s[o + HBSchema.O_WIDTH];
            others.Mine(HBOthers.SEGMENT, lv, HBGrid.Round(s[w + HBSchema.X0] + ux * a), HBGrid.Round(s[w + HBSchema.Y0] + uy * a), HBGrid.Round(s[w + HBSchema.X0] + ux * b), HBGrid.Round(s[w + HBSchema.Y0] + uy * b), 0);
        }
        else if (k == HBSchema.K_FURNITURE) others.Mine(HBOthers.BOX, lv, s[o + HBSchema.X0], s[o + HBSchema.Y0], s[o + HBSchema.U_W], s[o + HBSchema.U_D], s[o + HBSchema.U_ROT]);
        else if (k == HBSchema.K_STAIR)
        {
            int dir = s[o + HBSchema.S_DIR], run = s[o + HBSchema.S_RUN]; // the record's point is the middle of the first step's edge
            others.Mine(HBOthers.BOX, lv, s[o + HBSchema.X0] + HBGrid.Round(HBStore.Cos(dir) * run * 0.5), s[o + HBSchema.Y0] + HBGrid.Round(HBStore.Sin(dir) * run * 0.5), s[o + HBSchema.S_WIDTH], run, dir);
        }
    }

    private int GhostOf(int n, int[] t, int id, int look)
    {
        int o = HBStore.Find(t, id);
        return o < 0 || n >= GHOSTS ? n : view.Ghost(n, t, o, look);
    }

    /// Everything a tried batch put in place.
    private void Ghosts(int[] ops, int[] t, int look)
    {
        int count = ops[0] == 0 ? 0 : HBEdit.Touched(ops, _ids);
        _ghosts = 0;
        for (int i = 0; i < count; i++) _ghosts = GhostOf(_ghosts, t, _ids[i], look);
        view.GhostEnd(_ghosts);
    }

    /// A refused batch is in no table: its records are laid over a copy, just to show where they would go.
    private int Refused(int[] t)
    {
        int n = 0;
        int[] s = Scratch();
        Array.Copy(t, s, s.Length);
        for (int i = 0; i < _ops[0] && i < GHOSTS; i++)
        {
            int p = HBEdit.OpAt(i);
            if (_ops[p] != HBEdit.OP_PUT) continue;
            Array.Copy(_ops, p + 1, _ghost, 0, HBSchema.STRIDE);
            if (_ghost[0] <= 0) _ghost[0] = 65100 + i;
            if (_ghost[HBSchema.LEVEL] <= 0 || !HBStore.Put(s, _ghost, 0)) continue;
            n = GhostOf(n, s, _ghost[0], L_BAD);
        }
        return n;
    }

    /// Which way a grabbed thing can go.
    private void Arrow(int[] t)
    {
        int o = _id > 0 && state != DRAGGING && !_carry ? HBStore.Find(t, _id) : -1;
        double ax = 0, ay = 0;
        bool both = verb != V_END;
        if (o >= 0 && verb == V_STRETCH) { ax = -HBStore.Sin(t[o + HBSchema.U_ROT]); ay = HBStore.Cos(t[o + HBSchema.U_ROT]); }
        else if (o >= 0 && (verb == V_WALL || verb == V_END || verb == V_SLIDE || verb == V_EDGE))
        {
            int w = verb == V_WALL || verb == V_END ? o : HBStore.Find(t, t[o + HBSchema.O_WALL]);
            double len = HBStore.WallLength(t, w), ux = (t[w + HBSchema.X1] - t[w + HBSchema.X0]) / len, uy = (t[w + HBSchema.Y1] - t[w + HBSchema.Y0]) / len;
            ax = verb == V_WALL ? -uy : ux; ay = verb == V_WALL ? ux : uy;
            if (verb == V_END && _end == 0) { ax = -ax; ay = -ay; }
        }
        arrow.enabled = ax != 0 || ay != 0;
        if (!arrow.enabled) return;
        const double L = 350, B = 90;
        double z = Math.Max(120, _z), s = both ? -L : 0, h = both ? B : 0;
        // one line, drawn as: head, tip, head, tip, other tip, head, tip, head
        arrow.SetPosition(0, At(_x + ax * (s + h), _y + ay * (s + h), z + h));
        arrow.SetPosition(1, At(_x + ax * s, _y + ay * s, z));
        arrow.SetPosition(2, At(_x + ax * (s + h), _y + ay * (s + h), z - h));
        arrow.SetPosition(3, At(_x + ax * s, _y + ay * s, z));
        arrow.SetPosition(4, At(_x + ax * L, _y + ay * L, z));
        arrow.SetPosition(5, At(_x + ax * (L - B), _y + ay * (L - B), z + B));
        arrow.SetPosition(6, At(_x + ax * L, _y + ay * L, z));
        arrow.SetPosition(7, At(_x + ax * (L - B), _y + ay * (L - B), z - B));
    }

    // ---------------------------------------------------------------- words: the tag under the crosshair or at the beam's end

    private string _said = "", _hint = "";
    private float _saidAt = -10, _namedAt = -10;
    private bool _tagDirty = true, _tagNamed, _tagSaid;
    private bool _steep;
    private int _steepTold;          // a hint, not a nag: three times, four seconds each
    private float _steepUntil;
    private float _flashUntil = -1;
    private int[] _hints;

    /// A message for the second line: 4 seconds, or until the next press.
    public void Say(string text) { _said = text; _saidAt = Time.time; _tagDirty = true; }
    private void Unsay() { _said = ""; _tagDirty = true; }

    private string M(double mm) { return (Math.Abs(mm) * 0.001).ToString("F1") + " m"; }

    private string KindWords() { return HBMenu.KindName(tool, kind) + (tool != HBMenu.T_HOUSE || kind != HBMenu.H_WHO ? "" : house.locked ? ": only " + (host ? "me" : Networking.GetOwner(house.gameObject).displayName) : ": everyone"); }

    private string VerbName()
    {
        switch (verb)
        {
            case V_DRAW: return "draw";
            case V_WALL: return "move wall";
            case V_END: return "stretch wall";
            case V_OPEN: return "new " + HBMenu.KindName(tool, kind).ToLower();
            case V_SLIDE: return "slide opening";
            case V_EDGE: return "widen opening";
            case V_PIECE: return "place " + (_piece < 0 ? "furniture" : HBMenu.PieceName(_piece).ToLower());
            case V_SET: return "furnish";
            case V_MOVE: return "move furniture";
            case V_STRETCH: return "stretch furniture";
            case V_STAIR: return "place stairs";
            case V_CLIMB: return "move stairs";
            case V_DELETE: return "delete";
            case V_HOUSE: return "house item";
            case V_DEVICE: return "move device";
            case V_SPOT: return "menu";
            default: return "nothing";
        }
    }

    /// What a press or a release does now, for the first line, and the hint for the second.
    private void Words(int[] t, bool drag, bool good)
    {
        string click = vr ? "Pull" : "Click", s = KindWords();
        int o = _id > 0 ? HBStore.Find(t, _id) : -1;
        _hint = "";
        switch (verb)
        {
            case V_DRAW:
                double dx = _sx - _x0, dy = _sy - _y0;
                bool wall = kind == HBMenu.B_SLANTED || (kind == HBMenu.B_ROOM && (dx == 0 || dy == 0 || t[HBSchema.GRID_KIND] == HBGrid.HEX));
                if (!drag && KindOf(_thing) == HBSchema.K_WALL) _hint = "Drag: draw from this wall. " + click + ": menu.";
                else if (!drag) _hint = kind == HBMenu.B_ROOM ? "Hold and drag a room. Straight = wall." : kind == HBMenu.B_SLANTED ? "Hold and drag along the wall." : "Hold and drag corner to corner.";
                else if (wall) s = "New wall " + M(Math.Sqrt(dx * dx + dy * dy));
                else s = (kind == HBMenu.B_FLOOR ? "New floor " : kind == HBMenu.B_HOLE ? "New hole " : "New room ") + (Math.Abs(dx) * 0.001).ToString("F1") + " x " + M(dy);
                if (state == PINNED) { _hint = click + (_only == 1 ? " its other end." : _only == 2 ? " the other corner." : " the other corner, or drag."); if (dx == 0 && dy == 0) s = "First corner"; }
                else if (_wallCount == 0 && !_sawAbove && !drag) { s = _hint; _hint = vr ? "Tile: From above" : "F: look from above"; }
                break;
            case V_WALL: s = drag && _got[0] != 0 ? "Move wall " + M(_got[0]) : "Drag to move this wall"; break;
            case V_END: s = drag && good ? "Wall " + M(HBStore.WallLength(_scratch, HBStore.Find(_scratch, _id))) : "Drag to stretch this wall"; break;
            case V_OPEN:
            case V_EDGE:
                int r = good ? OpeningIn() : -1;
                if (r >= 0) s = OpeningWords(_scratch, r);
                else if (verb == V_EDGE) s = "Drag to widen this " + OpeningName(t[o + HBSchema.O_TYPE]).ToLower();
                if (verb == V_OPEN) _hint = click + ". Drag = wider.";
                break;
            case V_SLIDE: s = "Drag to slide this " + OpeningName(t[o + HBSchema.O_TYPE]).ToLower(); break;
            case V_PIECE:
                if (_piece < 0) break;
                s = HBMenu.PieceName(_piece) + (drag && good && HBPlace.Stretches(_piece) ? " " + M(_ops[HBEdit.OpAt(0) + 1 + HBSchema.U_W]) : "");
                if (_info[1] > 0) s = _info[8] == 1 ? "Extra: " + s.ToLower() : s + ", " + _info[0] + " of " + _info[1];
                _hint = click + " to place. " + (HBPlace.Stretches(_piece) ? "Drag = longer." : "Drag = turn.");
                break;
            case V_SET: _hint = click + " to furnish this room."; break;
            case V_MOVE: s = "Drag to move this " + HBMenu.PieceName(t[o + HBSchema.U_TYPE]).ToLower(); break;
            case V_STRETCH: s = drag && good ? HBMenu.PieceName(t[o + HBSchema.U_TYPE]) + " " + M(_ops[HBEdit.OpAt(0) + 1 + HBSchema.U_W]) : "Drag to stretch this " + HBMenu.PieceName(t[o + HBSchema.U_TYPE]).ToLower(); break;
            case V_STAIR: _hint = click + ", or drag the way up."; break;
            case V_CLIMB: s = "Drag to move these stairs"; break;
            case V_DEVICE: int d = t[o + HBSchema.R_TYPE]; s = "Drag to move this " + (d == HBSchema.EL_OUTLET ? "outlet" : d == HBSchema.EL_SWITCH ? "switch" : d == HBSchema.EL_LIGHT ? "light" : "panel"); break;
            case V_DELETE: s = DeleteWords(t); break;
            case V_SPOT:
                bool hole = _spot > 0 && t[HBStore.Find(t, _spot) + HBSchema.FL_TYPE] == HBSchema.FLOOR_VOID;
                s = drag ? "Nothing here to move" : hole ? "Hole in the floor" : "Floor";
                if (!drag) _hint = click + (hole ? ": menu." : ": furniture, a wall or a room here.");
                break;
            case V_HOUSE:
                if (slots > 0) s += slot >= HBMenu.SLOTS ? ": before last change" : ": slot " + (slot + 1) + ((slotsFull & (1 << slot)) != 0 ? ", full" : ", empty");
                _hint = vr ? "Pull on its tile." : slots > 0 ? "Click to do it. E: other slot." : "Click to do it. E: others.";
                break;
            default: _hint = _why; break;
        }
        if (Moves()) _hint = drag ? "" : vr ? "Pull: menu." : "Click: menu. X: delete." + (Turnable() ? " T: turn." : "");
        if (_carry)
        {
            if (s.StartsWith("Drag to ")) s = s.Substring(8, 1).ToUpper() + s.Substring(9);
            _hint = vr ? "Pull to put it down. Grip: leave it." : "Click to put it down. Right button: leave it.";
        }
        _line = s;
        _tagDirty = true;
    }

    /// The opening a good plan makes or changes, in _scratch.
    private int OpeningIn() { return MadeIn(HBSchema.K_OPENING); }

    private int MadeIn(int kind)
    {
        int n = HBEdit.Touched(_tryOps, _ids);
        for (int i = 0; i < n; i++) { int o = HBStore.Find(_scratch, _ids[i]); if (o >= 0 && _scratch[o + HBSchema.KIND] == kind) return o; }
        return -1;
    }

    private string OpeningName(int type)
    {
        return type == HBSchema.OP_WINDOW ? "Window" : type == HBSchema.OP_PASSAGE ? "Open doorway" : type == HBSchema.OP_ENTRY ? "Front door" : type == HBSchema.OP_BACKDOOR ? "Back door" : "Door";
    }

    private string DeleteWords(int[] t)
    {
        int o = HBStore.Find(t, _id);
        if (o < 0) return "Delete";
        int k = t[o + HBSchema.KIND], type = t[o + HBSchema.O_TYPE], n = Math.Max(1, _manyCount);
        string s = "Delete " + house.CountOf(k, n, type);
        if (n == 1 && k == HBSchema.K_FURNITURE) s = "Delete " + HBMenu.PieceName(t[o + HBSchema.U_TYPE]).ToLower();
        if (n == 1 && k == HBSchema.K_FLOOR && t[o + HBSchema.FL_TYPE] == HBSchema.FLOOR_VOID) s = "Delete hole";
        if (k != HBSchema.K_WALL) return s;
        int doors = 0, windows = 0, end = HBStore.At(t[HBSchema.COUNT]);
        for (int p = HBSchema.HEADER; p < end; p += HBSchema.STRIDE)
        {
            if (t[p + HBSchema.KIND] != HBSchema.K_OPENING || t[p + HBSchema.O_WALL] != _id) continue;
            if (t[p + HBSchema.O_TYPE] == HBSchema.OP_WINDOW) windows++; else doors++;
        }
        if (doors > 0) s += (windows > 0 ? ", " : " and ") + house.CountOf(HBSchema.K_OPENING, doors, HBSchema.OP_DOOR);
        if (windows > 0) s += " and " + house.CountOf(HBSchema.K_OPENING, windows, HBSchema.OP_WINDOW);
        return s;
    }

    private void ShowTag()
    {
        bool named = Time.time - _namedAt < 1f, saying = _said.Length > 0 && Time.time - _saidAt < 4f;
        if (named != _tagNamed || saying != _tagSaid) { _tagNamed = named; _tagSaid = saying; _tagDirty = true; }
        bool steep = above && !vr && pointer.dir.y < -0.866f; // a desktop camera cannot look straight down
        if (steep != _steep)
        {
            _steep = steep; _tagDirty = true;
            if (steep && _steepTold < 3) { _steepTold++; _steepUntil = Time.time + 4f; }
        }
        bool offers = untouched && Time.time - _metAt < 20f;
        if (offers != _offers) { _offers = offers; _tagDirty = true; }
        if (_steepUntil > 0 && Time.time > _steepUntil) { _steepUntil = 0; _tagDirty = true; }
        if (_tagDirty) Letter(named, saying);
        bool flash = Time.time < _flashUntil;
        if (tagEdge.gameObject.activeSelf != flash) tagEdge.gameObject.SetActive(flash);
        bool aims = !vr && building;
        if (cross.gameObject.activeSelf != aims) cross.gameObject.SetActive(aims);
        if (aims) cross.SetPositionAndRotation(pointer.eye + pointer.dir * 0.6f, pointer.look);
        if (tagText.Length == 0) return;
        if (menuOpen)
        {
            // under the row of tiles, not in front of it
            Transform row = tap.transform;
            float away = (row.position - pointer.eye).magnitude;
            tag.SetPositionAndRotation(row.position - row.up * (0.12f * away), row.rotation);
            tag.localScale = Vector3.one * (away * 0.26f);
            return;
        }
        if (!vr)
        {
            tag.SetPositionAndRotation(pointer.eye + pointer.look * Quaternion.Euler(4.2f, 0, 0) * Vector3.forward * 0.6f, pointer.look);
            tag.localScale = Vector3.one * 0.156f;
            return;
        }
        // the letters keep their size for the eye; far ends are shown nearer, where two eyes agree on them
        Vector3 to = _tip - pointer.eye;
        float d = Mathf.Clamp(to.magnitude, 0.4f, 4f);
        Vector3 at = pointer.eye + to.normalized * d + Vector3.up * (0.05f * d + 0.02f);
        tag.SetPositionAndRotation(at, Quaternion.LookRotation(at - pointer.eye));
        tag.localScale = Vector3.one * (d * 0.26f);
    }

    private bool _offers;

    private void Letter(bool named, bool saying)
    {
        _tagDirty = false;
        string a = "", b = saying ? _said : "";
        string empty = !_offers || stroke || menuOpen ? "" : vr ? "Tile Start empty: an empty plot" : "0: start with an empty plot";
        if (building)
        {
            a = !named ? _line : tool == HBMenu.T_FURNITURE || kind > 0 ? HBMenu.ToolName(tool) + ": " + KindWords() : "Tool: " + HBMenu.ToolName(tool);
            bool hint = menuOpen || verb == V_NONE && !_built || verb == V_HOUSE || verb == V_SPOT || _built || _carry || state == PINNED || Moves() || _hints[tool] < 2;
            if (b.Length == 0) b = _why;
            if (b.Length == 0) b = empty;
            if (b.Length == 0 && !menuOpen && _steep && _steepUntil > 0) b = "Step back to reach what is below you.";
            if (b.Length == 0 && !stroke && !_built && _thing > 0 && (tool == HBMenu.T_CHANGE || tool == HBMenu.T_BUILD || tool == HBMenu.T_HOUSE)) b = flow.Tip(_thing); // what feng shui minds about it
            if (b.Length == 0 && hint) b = _hint;
        }
        else if (house.table == null || house.level == 0) a = _line;
        if (b.Length == 0) b = empty;
        string s = b.Length == 0 ? a : a.Length == 0 ? b : a + "\n" + b;
        if (s == tagText) return;
        tagText = s;
        tag.gameObject.SetActive(s.Length > 0);
        tagLetters.text = s;
        string[] lines = s.Split('\n');
        int most = 0;
        for (int i = 0; i < lines.Length; i++) most = Mathf.Max(most, lines[i].Length);
        tagPlate.localScale = new Vector3(most * 0.052f + 0.08f, lines.Length * 0.12f + 0.03f, 1f);
        tagEdge.localScale = tagPlate.localScale + new Vector3(0.05f, 0.05f, 0);
    }

    // ---------------------------------------------------------------- the house changed under us

    /// Called by HBHouse, possibly in the middle of one of our own calls: so it only takes a note.
    public void HouseChanged() { _dirty = true; }

    private void Recount()
    {
        _dirty = false;
        int[] t = house.table;
        _elev = HBGeom.Elevation(t, house.level);
        _emptyCount = 0; _wallCount = 0; _nearWall = 0; _bareId = 0;
        floors = 0; floorNo = 1;
        _minX = 0; _maxX = 0; _minY = 0; _maxY = 0;
        int end = HBStore.At(t[HBSchema.COUNT]);
        for (int o = HBSchema.HEADER; o < end; o += HBSchema.STRIDE)
        {
            int k = t[o + HBSchema.KIND];
            if (k == HBSchema.K_LEVEL) { floors++; if (t[o + HBSchema.LV_ELEV] < _elev) floorNo++; }
            else if (k == HBSchema.K_WALL)
            {
                int ax = Math.Min(t[o + HBSchema.X0], t[o + HBSchema.X1]), bx = Math.Max(t[o + HBSchema.X0], t[o + HBSchema.X1]), ay = Math.Min(t[o + HBSchema.Y0], t[o + HBSchema.Y1]), by = Math.Max(t[o + HBSchema.Y0], t[o + HBSchema.Y1]);
                bool one = _wallCount == 0;
                _minX = one ? ax : Math.Min(_minX, ax); _maxX = one ? bx : Math.Max(_maxX, bx);
                _minY = one ? ay : Math.Min(_minY, ay); _maxY = one ? by : Math.Max(_maxY, by);
                _wallCount++;
            }
            if (t[o + HBSchema.LEVEL] != house.level || _emptyCount >= _empties.Length) continue;
            if ((k == HBSchema.K_OPENING && t[o + HBSchema.O_TYPE] == HBSchema.OP_PASSAGE) || (k == HBSchema.K_FLOOR && t[o + HBSchema.FL_TYPE] == HBSchema.FLOOR_VOID)) { _empties[_emptyCount] = o; _emptyCount++; }
        }
        if (t[HBSchema.BASELINE] != _houseIs)
        {
            // a new referee renumbers the house too, but it is the same house then, and has been edited
            bool other = _houseIs == UNSET || t[HBSchema.REVISION] <= 1;
            _houseIs = t[HBSchema.BASELINE];
            if (other) Meets();
        }
        Changed();
        Again();
        if (menuOpen) { MenuAgain(); return; }
        if (!stroke || _id == 0) return;
        // somebody changed the very thing this stroke holds
        int g = HBStore.Find(t, _id);
        if (g >= 0 && HBStore.Same(t, g, _was, 0)) return;
        if (Busy()) _swallow = true;
        Let();
        Refuse("Someone else changed that.");
    }

    /// Nothing is held any more, whatever was going on.
    public void Drop()
    {
        if (!_started) return;
        _onTile = -1; _swallow = false; _sameArmed = false;
        CloseMenu("let go");
        if (stroke) { Let(); Log("cancelled"); }
    }

    public override void OnPlayerRespawn(VRCPlayerApi player)
    {
        if (!player.isLocal) return;
        pointer.LetGo("respawn");
        if (!above) return;
        above = false; platform.SetActive(false);
        bar.Refresh();
    }

    // ---------------------------------------------------------------- the log: what the next test in the real client leaves behind

    private float _logNext;
    private int _logLines, _logDropped;

    /// At most eight lines a second, two presses' worth; the rest is counted.
    public void Log(string s)
    {
        if (_logLines >= 8) { _logDropped++; return; }
        _logLines++;
        Debug.Log("HB " + s);
    }

    private void FlushLog()
    {
        if (Time.time < _logNext) return;
        _logNext = Time.time + 1f;
        if (_logDropped > 0) Debug.Log("HB and " + _logDropped + " more lines");
        _logLines = 0; _logDropped = 0;
    }
}
