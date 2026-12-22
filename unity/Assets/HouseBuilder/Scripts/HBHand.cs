using System;
using HouseBuilder;
using TMPro;
using UdonSharp;
using UnityEngine;
using VRC.SDK3.Components;
using VRC.SDKBase;
using VRC.Udon.Common;

/// The building tool: a pickup you hold like a torch. It is not synced, so every player has their own.
/// Grip picks it up, the trigger acts, right stick up or down turns furniture. Point it at the ceiling
/// and pull the trigger to call the menu to you. The same on a Quest, a PC headset and a desktop.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class HBHand : UdonSharpBehaviour
{
    const int T_WALL = 0, T_OPENING = 1, T_FURNITURE = 2, T_FLOOR = 3, T_RUN = 4, T_MOVE = 5, T_REMOVE = 6;
    const int REACH = 250; // mm a new point is pulled towards an existing wall end
    const float RANGE = 14f;

    public HBHouse house;
    public HBView view;
    public HBFlowView flow;
    public Transform tip;          // points along its z axis
    public LineRenderer beam;
    public Transform menu, headFollower, ghostRoot;
    public GameObject marker;
    public Transform[] ghosts;     // unit cubes
    public Renderer[] ghostRenderers;
    public Material ghostGood, ghostBad;
    public TextMeshProUGUI toolText, sayText;
    public LayerMask houseLayers;

    private int _tool, _option, _facing;
    private bool _held, _drawing, _dragging, _stickReady = true;
    private int[] _from, _at, _xy, _ops, _undo, _scratch, _boxes;
    private int _lastX = int.MinValue, _lastY, _lastZ, _ghostCount;
    private bool _haveOps, _ghostOk;
    private int _dragWall, _dragSteps;
    private double _dragX, _dragY, _normX, _normY;
    private float _dragReach;      // metres from the tool to the grabbed spot, or 0 when the wall follows the floor under the beam
    private int _hoverId;
    private double[] _along;
    private string _why = "";

    private void Start()
    {
        _from = new int[3]; _at = new int[3]; _xy = new int[2]; _along = new double[1];
        _ops = HBEdit.NewBatch(HBEdit.MAX_OPS); _undo = HBEdit.NewBatch(HBEdit.MAX_OPS);
        _boxes = new int[HBGeom.BSTRIDE * 40];
        Label();
        HideGhost();
    }

    public override void OnPickup() { _held = true; beam.enabled = true; }
    public override void OnDrop() { _held = false; beam.enabled = false; Cancel(); }

    public override void OnPickupUseDown()
    {
        if (tip.forward.y > 0.85f) { _CallMenu(); return; }
        if (OnMenu()) return; // the board takes the press, not whatever is behind it
        Press();
    }

    public override void OnPickupUseUp() { if (_dragging) EndDrag(); }

    public override void InputLookVertical(float value, UdonInputEventArgs args)
    {
        if (!_held || !Networking.LocalPlayer.IsUserInVR()) return;
        if (Mathf.Abs(value) < 0.3f) _stickReady = true;
        else if (_stickReady && Mathf.Abs(value) > 0.7f) { _stickReady = false; Turn(value > 0 ? 1 : -1); }
    }

    public void _Turn() { Turn(1); }

    private void Turn(int way)
    {
        int step = house.table[HBSchema.GRID_KIND] == HBGrid.HEX ? 30 : 90;
        _facing = (_facing + way * step + 360) % 360;
        _lastX = int.MinValue;
    }

    public void _CallMenu()
    {
        VRCPlayerApi.TrackingData h = Networking.LocalPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        Vector3 ahead = h.rotation * Vector3.forward;
        ahead.y = 0;
        ahead = ahead.normalized;
        menu.position = h.position + ahead * 0.9f + Vector3.down * 0.15f;
        menu.rotation = Quaternion.LookRotation(ahead);
    }

    // ---------------------------------------------------------------- menu buttons

    public void _ToolWall() { Pick(T_WALL); }
    public void _ToolOpening() { Pick(T_OPENING); }
    public void _ToolFurniture() { Pick(T_FURNITURE); }
    public void _ToolFloor() { Pick(T_FLOOR); }
    public void _ToolRun() { Pick(T_RUN); }
    public void _ToolMove() { Pick(T_MOVE); }
    public void _ToolRemove() { Pick(T_REMOVE); }
    public void _NextOption() { _option = (_option + 1) % Options(); Cancel(); Label(); }
    public void _PrevOption() { _option = (_option + Options() - 1) % Options(); Cancel(); Label(); }
    public void _Stop() { Cancel(); }
    public void _ToggleFlow() { flow.SetOn(!flow.on); }
    public void _ToggleXray() { view.SetXray(!view.xray); }
    public void _ToggleStuds() { view.SetStuds(!view.studs); if (!view.studs) view.HideStuds(); }

    public void _ToggleGrid()
    {
        // square 100, square 500, hex 500
        int kind = house.table[HBSchema.GRID_KIND], size = house.table[HBSchema.GRID_SIZE];
        _ops[0] = 0;
        int r = HBEdit.Add(_ops, HBEdit.OP_GRID, 0, 0, 0);
        ops3(r, kind == HBGrid.HEX ? HBGrid.SQUARE : size == 100 ? HBGrid.SQUARE : HBGrid.HEX, kind == HBGrid.HEX ? 100 : 500);
        house.Submit(_ops);
        _ops[0] = 0;
    }

    private void ops3(int r, int a, int b) { _ops[r + HBSchema.F] = a; _ops[r + HBSchema.F + 1] = b; }

    public void _LevelUp()
    {
        int up = HBGeom.LevelAbove(house.table, house.level);
        if (up >= 0) { GoTo(house.table[up]); return; }
        int o = HBStore.Find(house.table, house.level);
        if (o < 0) return;
        _ops[0] = 0;
        int r = HBEdit.Add(_ops, HBEdit.OP_PUT, 0, HBSchema.K_LEVEL, 0);
        _ops[r + HBSchema.LV_ELEV] = house.table[o + HBSchema.LV_ELEV] + house.table[o + HBSchema.LV_HEIGHT] + 300;
        _ops[r + HBSchema.LV_HEIGHT] = house.table[o + HBSchema.LV_HEIGHT]; _ops[r + HBSchema.LV_DEPTH] = 300;
        house.Submit(_ops);
        _ops[0] = 0;
        Say("New level added. Press again to go up.");
    }

    public void _LevelDown()
    {
        int down = HBGeom.LevelBelow(house.table, house.level);
        if (down >= 0) GoTo(house.table[down]); else Say("This is the lowest level.");
    }

    private void GoTo(int id)
    {
        house.SetLevel(id);
        VRCPlayerApi me = Networking.LocalPlayer;
        Vector3 at = me.GetPosition();
        // to that level's own height: a player may be working on one level while standing on another
        at.y = view.transform.TransformPoint(Vector3.up * (HBGeom.Elevation(house.table, id) * 0.001f)).y + 0.05f;
        me.TeleportTo(at, me.GetRotation());
    }

    private void Pick(int tool) { _tool = tool; _option = 0; Cancel(); Label(); }

    private int Options()
    {
        if (_tool == T_WALL) return 2;
        if (_tool == T_FLOOR) return 3;
        if (_tool == T_OPENING) return HBSchema.EnumCount(HBSchema.K_OPENING, HBSchema.O_TYPE);
        if (_tool == T_FURNITURE) return HBSchema.EnumCount(HBSchema.K_FURNITURE, HBSchema.U_TYPE);
        if (_tool == T_RUN) return 8;
        return 1;
    }

    private void Label()
    {
        string s = "";
        if (_tool == T_WALL) s = (_option == 0 ? "Interior wall" : "Exterior wall") + "\nPull the trigger at the start, then at each corner.";
        else if (_tool == T_OPENING) s = "Opening: " + HBSchema.EnumNames(HBSchema.K_OPENING, HBSchema.O_TYPE).Split(',')[_option] + "\nPoint at a wall.";
        else if (_tool == T_FURNITURE) s = "Furniture: " + HBSchema.EnumNames(HBSchema.K_FURNITURE, HBSchema.U_TYPE).Split(',')[_option] + "\nRight stick up or down turns it.";
        else if (_tool == T_FLOOR) s = _option == 2 ? "Stair\nPlaced by its lowest step. Right stick up or down turns it." : (_option == 0 ? "Floor" : "Hole in the floor") + "\nTwo opposite corners.";
        else if (_tool == T_RUN) s = "Run: " + "cable,cold water,hot water,drain,vent,outlet,switch,light".Split(',')[_option] + "\nPoint at walls and floors.";
        else if (_tool == T_MOVE) s = "Move a wall\nHold the trigger on a wall and drag.";
        else s = "Remove\nPoint and pull the trigger.";
        toolText.text = s;
    }

    public void Say(string text)
    {
        sayText.text = text;
        SendCustomEventDelayedSeconds(nameof(_Unsay), 6f);
        _saidAt = Time.time;
    }
    private float _saidAt;
    public void _Unsay() { if (Time.time - _saidAt > 5.5f) sayText.text = ""; }

    public void HouseChanged() { _lastX = int.MinValue; }

    private void Cancel()
    {
        _drawing = false;
        if (_dragging) { _dragging = false; view.Show(house.table); flow.Show(house.table, house.level); }
        HideGhost();
        _lastX = int.MinValue;
    }

    // ---------------------------------------------------------------- pointing

    public override void PostLateUpdate()
    {
        VRCPlayerApi me = Networking.LocalPlayer;
        if (!Utilities.IsValid(me)) return;
        headFollower.position = me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
        if (!_held || house.table == null || house.level == 0) return;
        if (_dragging) { Drag(); return; }
        Aim();
    }

    private RaycastHit _hit;

    /// Is this press meant for the menu? A hand points with the tool, a desktop player with the eye.
    private bool OnMenu()
    {
        if (Cast() && _hit.transform == menu) return true;
        VRCPlayerApi me = Networking.LocalPlayer;
        if (me.IsUserInVR()) return false;
        VRCPlayerApi.TrackingData h = me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        RaycastHit seen;
        return Physics.Raycast(h.position, h.rotation * Vector3.forward, out seen, RANGE, houseLayers, QueryTriggerInteraction.Collide) && seen.transform == menu;
    }

    private bool Cast()
    {
        bool hit = Physics.Raycast(tip.position, tip.forward, out _hit, RANGE, houseLayers, QueryTriggerInteraction.Collide);
        beam.SetPosition(0, tip.position);
        beam.SetPosition(1, hit ? _hit.point : tip.position + tip.forward * RANGE);
        return hit;
    }

    /// Where the beam meets the floor plane of this level, in plan mm. False when it points away.
    private bool OnFloor(double[] p)
    {
        Vector3 o = view.transform.InverseTransformPoint(tip.position), d = view.transform.InverseTransformDirection(tip.forward);
        float z = HBGeom.Elevation(house.table, house.level) * 0.001f;
        if (Mathf.Abs(d.y) < 0.02f) return false;
        float s = (z - o.y) / d.y;
        if (s < 0 || s > RANGE * 1.5f) return false;
        p[0] = (o.x + d.x * s) * 1000.0; p[1] = (o.z + d.z * s) * 1000.0;
        return true;
    }

    private float FloorDistance()
    {
        Vector3 o = view.transform.InverseTransformPoint(tip.position), d = view.transform.InverseTransformDirection(tip.forward);
        return (HBGeom.Elevation(house.table, house.level) * 0.001f - o.y) / d.y;
    }

    private void Aim()
    {
        bool hit = Cast();
        if (hit && _hit.transform == menu)
        {
            _haveOps = false; _hoverId = 0; _lastX = int.MinValue;
            if (_ghostCount > 0 || marker.activeSelf) HideGhost();
            return;
        }
        int id = hit ? view.IdOf(_hit.transform) : 0;
        if (id > 0) { int o = HBStore.Find(house.table, id); if (o < 0 || house.table[o + HBSchema.LEVEL] != house.level) id = 0; }
        if (_tool == T_MOVE || _tool == T_REMOVE)
        {
            if (_tool == T_REMOVE)
            {
                // a doorway without a door and a hole in the floor have nothing to hit: look at the floor there
                double[] f = new double[2];
                if (OnFloor(f) && (!hit || _hit.distance > FloorDistance() - 0.05f)) { int empty = HBTools.EmptyAt(house.table, house.level, f[0], f[1]); if (empty > 0) id = empty; }
            }
            if (id > 0 && _tool == T_MOVE && house.table[HBStore.Find(house.table, id) + HBSchema.KIND] != HBSchema.K_WALL) id = 0;
            if (id == _hoverId && _lastX != int.MinValue) return;
            _hoverId = id; _lastX = 0;
            _ghostCount = 0;
            if (id > 0) _ghostCount = Outline(house.table, HBStore.Find(house.table, id), 0);
            DrawGhost(_tool == T_MOVE);
            return;
        }
        double[] p = new double[2];
        Vector3 local = hit ? view.transform.InverseTransformPoint(_hit.point) * 1000f : Vector3.zero;
        bool onWall = id > 0 && (_tool == T_OPENING || _tool == T_RUN);
        if (onWall) { p[0] = local.x; p[1] = local.z; }
        else if (!OnFloor(p)) { _haveOps = false; HideGhost(); _lastX = int.MinValue; return; }
        int z = onWall ? HBGrid.Round((local.y - HBGeom.Elevation(house.table, house.level) * 0.001f * 1000f) / 50f) * 50 : 0;
        Propose(p[0], p[1], z);
    }

    /// Works out what the trigger would do here. Does the slow part only when the snapped point changed.
    private void Propose(double x, double y, int z)
    {
        int[] t = house.table;
        int lv = house.level;
        if (_tool == T_WALL && _drawing) HBTools.SnapWallEnd(t, lv, _from[0], _from[1], x, y, REACH, _xy);
        else if (_tool == T_WALL || _tool == T_FLOOR) HBTools.SnapPoint(t, lv, x, y, REACH, _xy);
        else HBGrid.Snap(HBGrid.SQUARE, 50, x, y, _xy);
        if (_xy[0] == _lastX && _xy[1] == _lastY && z == _lastZ) return;
        _lastX = _xy[0]; _lastY = _xy[1]; _lastZ = z;
        _at[0] = _xy[0]; _at[1] = _xy[1]; _at[2] = z;
        _ops[0] = 0; _haveOps = false; _why = "";
        int o = HBStore.Find(t, lv);
        int r;
        if (_tool == T_WALL)
        {
            if (_drawing && (_at[0] != _from[0] || _at[1] != _from[1]))
                HBEdit.AddWall(_ops, 0, lv, _from[0], _from[1], _at[0], _at[1], t[o + HBSchema.LV_HEIGHT], _option == 1 ? 170 : 115, _option);
        }
        else if (_tool == T_OPENING)
        {
            int w = HBTools.NearestWall(t, lv, x, y, 500, _along);
            if (w >= 0)
            {
                int wide = HBTools.OpeningSize(_option, 0), fit = HBTools.FitOpening(t, w, _along[0], wide);
                if (fit < 0) _why = "There is no room for it here.";
                else HBEdit.AddOpening(_ops, 0, lv, t[w], fit, wide, HBTools.OpeningSize(_option, 1), HBTools.OpeningSize(_option, 2), _option);
            }
        }
        else if (_tool == T_FURNITURE)
        {
            r = HBEdit.Add(_ops, HBEdit.OP_PUT, 0, HBSchema.K_FURNITURE, lv);
            _ops[r + HBSchema.X0] = _at[0]; _ops[r + HBSchema.Y0] = _at[1]; _ops[r + HBSchema.U_ROT] = _facing; _ops[r + HBSchema.U_TYPE] = _option;
            _ops[r + HBSchema.U_W] = HBSchema.FurnitureSize(_option, 0); _ops[r + HBSchema.U_D] = HBSchema.FurnitureSize(_option, 1); _ops[r + HBSchema.U_H] = HBSchema.FurnitureSize(_option, 2);
        }
        else if (_tool == T_FLOOR)
        {
            if (_option == 2) HBTools.AddStair(t, _ops, lv, _at[0], _at[1], _facing);
            else if (_drawing)
            {
                r = HBEdit.Add(_ops, HBEdit.OP_PUT, 0, HBSchema.K_FLOOR, lv);
                _ops[r + HBSchema.X0] = Mathf.Min(_from[0], _at[0]); _ops[r + HBSchema.Y0] = Mathf.Min(_from[1], _at[1]);
                _ops[r + HBSchema.X1] = Mathf.Max(_from[0], _at[0]); _ops[r + HBSchema.Y1] = Mathf.Max(_from[1], _at[1]); _ops[r + HBSchema.FL_TYPE] = _option;
            }
        }
        else if (_tool == T_RUN)
        {
            bool device = _option > 4;
            if (device || _drawing)
            {
                if (device) _at[2] = _option == 5 ? 400 : _option == 6 ? 1150 : t[o + HBSchema.LV_HEIGHT] - 30;
                r = HBEdit.Add(_ops, HBEdit.OP_PUT, 0, device || _option == 0 ? HBSchema.K_ELECTRICAL : HBSchema.K_PLUMBING, lv);
                _ops[r + HBSchema.X0] = device ? _at[0] : _from[0]; _ops[r + HBSchema.Y0] = device ? _at[1] : _from[1]; _ops[r + HBSchema.R_Z0] = device ? _at[2] : _from[2];
                _ops[r + HBSchema.R_X1] = _at[0]; _ops[r + HBSchema.R_Y1] = _at[1]; _ops[r + HBSchema.R_Z1] = _at[2];
                _ops[r + HBSchema.R_TYPE] = device ? _option - 4 : _option == 0 ? HBSchema.EL_CABLE : _option - 1;
                _ops[r + HBSchema.R_SIZE] = device || _option == 0 ? 1 : _option < 3 ? 16 : 50;
            }
        }
        _haveOps = _ops[0] > 0;
        Preview();
    }

    // Tries the batch on a copy, so what the ghost promises is what the referee will say.
    private void Preview()
    {
        _ghostCount = 0;
        _ghostOk = true;
        if (_haveOps)
        {
            CopyTable();
            int[] ops = new int[_ops.Length];
            Array.Copy(_ops, ops, _ops.Length);
            int code = HBEdit.Apply(_scratch, ops, _undo);
            _ghostOk = code == HBRules.OK;
            if (_ghostOk) _ghostCount = Outline(_scratch, HBStore.Find(_scratch, ops[2]), 0);
            else _why = HBRules.Text(code);
        }
        marker.SetActive(!_haveOps || !_ghostOk);
        marker.transform.localPosition = new Vector3(_at[0] * 0.001f, (HBGeom.Elevation(house.table, house.level) + _at[2]) * 0.001f, _at[1] * 0.001f);
        DrawGhost(_ghostOk);
    }

    private void CopyTable()
    {
        if (_scratch == null) _scratch = new int[house.table.Length];
        Array.Copy(house.table, _scratch, _scratch.Length);
    }

    private int Outline(int[] t, int o, int n)
    {
        if (o < 0) return 0;
        return t[o + HBSchema.KIND] == HBSchema.K_OPENING ? HBTools.OpeningOutline(t, o, _boxes, n) : HBGeom.RecordBoxes(t, o, _boxes, n);
    }

    private void DrawGhost(bool good)
    {
        for (int i = 0; i < ghosts.Length; i++)
        {
            bool use = i < _ghostCount;
            ghosts[i].gameObject.SetActive(use);
            if (!use) continue;
            _boxes[i * HBGeom.BSTRIDE] = HBGeom.BAR; // rods are close enough to bars for a ghost unless they climb
            view.Fit(ghosts[i], _boxes, i * HBGeom.BSTRIDE, 0.02f);
            ghostRenderers[i].sharedMaterial = good ? ghostGood : ghostBad;
        }
    }

    private void HideGhost()
    {
        _ghostCount = 0;
        for (int i = 0; i < ghosts.Length; i++) ghosts[i].gameObject.SetActive(false);
        marker.SetActive(false);
    }

    // ---------------------------------------------------------------- trigger

    private void Press()
    {
        if (house.table == null || house.level == 0) return;
        if (_tool == T_REMOVE)
        {
            if (_hoverId == 0) return;
            _ops[0] = 0;
            if (!HBEdit.AddDelete(_ops, house.table, _hoverId)) { Say("Too much hangs on it."); return; }
            house.Submit(_ops);
            _hoverId = 0; _lastX = int.MinValue;
            HideGhost();
            return;
        }
        if (_tool == T_MOVE) { StartDrag(); return; }
        if (_lastX == int.MinValue) return;
        if (_haveOps)
        {
            if (!_ghostOk) { Say("Not placed: " + _why + "."); return; }
            house.Submit(_ops);
            bool chain = _tool == T_WALL ? !MeetsWall() : _tool == T_RUN && _option <= 4;
            _drawing = chain;
            if (chain) Array.Copy(_at, _from, 3);
            _haveOps = false;
        }
        else if (_why.Length > 0) { Say(_why); return; }
        else if (_tool == T_WALL || _tool == T_FLOOR || _tool == T_RUN) { _drawing = true; Array.Copy(_at, _from, 3); }
        _lastX = int.MinValue;
    }

    /// A wall that ends on another wall's end closes the room; the next pull starts a new one.
    private bool MeetsWall()
    {
        int[] t = house.table;
        int end = HBStore.At(t[HBSchema.COUNT]);
        for (int w = HBSchema.HEADER; w < end; w += HBSchema.STRIDE)
            if (t[w + HBSchema.KIND] == HBSchema.K_WALL && t[w + HBSchema.LEVEL] == house.level && ((t[w + HBSchema.X0] == _at[0] && t[w + HBSchema.Y0] == _at[1]) || (t[w + HBSchema.X1] == _at[0] && t[w + HBSchema.Y1] == _at[1]))
                && !((t[w + HBSchema.X0] == _from[0] && t[w + HBSchema.Y0] == _from[1]) || (t[w + HBSchema.X1] == _from[0] && t[w + HBSchema.Y1] == _from[1]))) return true;
        return false;
    }

    // ---------------------------------------------------------------- dragging a wall, flow following

    private void StartDrag()
    {
        double[] p = new double[2];
        int o = _hoverId > 0 ? HBStore.Find(house.table, _hoverId) : -1;
        if (o < 0 || !Cast()) return;
        double len = HBStore.WallLength(house.table, o);
        _normX = -(house.table[o + HBSchema.Y1] - house.table[o + HBSchema.Y0]) / len;
        _normY = (house.table[o + HBSchema.X1] - house.table[o + HBSchema.X0]) / len;
        // Near its foot a wall can follow the spot of floor under the beam. Higher up that spot is far behind the
        // wall, or nowhere when the tool points level, so there the wall is held at arm's length like a stick.
        Vector3 at = view.transform.InverseTransformPoint(_hit.point) * 1000f;
        bool foot = OnFloor(p) && Math.Abs((p[0] - at.x) * _normX + (p[1] - at.z) * _normY) < 1000;
        _dragReach = foot ? 0 : _hit.distance;
        if (!DragPoint(p)) return;
        _dragWall = _hoverId; _dragX = p[0]; _dragY = p[1]; _dragSteps = 0; _dragging = true;
    }

    private bool DragPoint(double[] p)
    {
        if (_dragReach == 0) return OnFloor(p);
        Vector3 q = view.transform.InverseTransformPoint(tip.position + tip.forward * _dragReach);
        p[0] = q.x * 1000.0; p[1] = q.z * 1000.0;
        return true;
    }

    private int DragDistance()
    {
        int step = Mathf.Min(house.table[HBSchema.GRID_SIZE], 500);
        return _dragSteps * step;
    }

    private void Drag()
    {
        Cast();
        double[] p = new double[2];
        if (!DragPoint(p)) return;
        int step = Mathf.Min(house.table[HBSchema.GRID_SIZE], 500);
        int n = HBGrid.Round(((p[0] - _dragX) * _normX + (p[1] - _dragY) * _normY) / step);
        if (n == _dragSteps) return;
        int was = _dragSteps;
        _dragSteps = n;
        CopyTable();
        _ops[0] = 0;
        int d = DragDistance();
        if (!HBTools.MoveWall(_scratch, _ops, _dragWall, HBGrid.Round(_normX * d), HBGrid.Round(_normY * d))) { _dragSteps = was; Say("Too much hangs on that wall."); return; }
        if (_ops[0] > 0 && HBEdit.Apply(_scratch, _ops, _undo) != HBRules.OK) { _dragSteps = was; return; }
        view.Show(_scratch);
        flow.Show(_scratch, house.level);
        HideGhost();
    }

    private void EndDrag()
    {
        _dragging = false;
        int d = DragDistance();
        _ops[0] = 0;
        HBTools.MoveWall(house.table, _ops, _dragWall, HBGrid.Round(_normX * d), HBGrid.Round(_normY * d));
        if (_ops[0] > 0) house.Submit(_ops);
        else { view.Show(house.table); flow.Show(house.table, house.level); }
        _lastX = int.MinValue;
    }
}
