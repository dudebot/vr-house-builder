using System;
using HouseBuilder;
using UdonSharp;
using UnityEngine;
using VRC.SDK3.Rendering;
using VRC.SDKBase;
using VRC.Udon.Common;

/// Everything that comes from the player's hands: where the beam is, trigger, cancel, wheel, stick and keys.
/// Empty hands, no pickup and no VRChat UI. On a desktop the beam is the screen camera's own centre line, so
/// it is right in third person too; in VR it leaves the hand that last pulled a trigger.
/// What the real client delivers is known only from hearsay (docs/VRCHAT-INPUT.md), so it is written to the log.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class HBPointer : UdonSharpBehaviour
{
    const float NOTCH = 0.1f, NOTCH_TIME = 0.06f, SHORT_GRIP = 0.4f;

    public HBHand hand;
    // From the tracked hand to a beam that leaves it like a pointing finger. Measured by others (docs/VRCHAT-INPUT.md, section 1).
#if UNITY_ANDROID
    public float rightTurn = 45, leftTurn = 45;
    public Vector3 start = new Vector3(0.0079f, 0, 0.02125f);
#else
    public float rightTurn = 40, leftTurn = 40;
    public Vector3 start = new Vector3(0.0185f, 0, 0.0506f);
#endif

    [NonSerialized] public bool vr, right = true, thirdPerson, asleep, gripped;
    [NonSerialized] public Vector3 from, dir = Vector3.forward, eye;
    [NonSerialized] public Quaternion look = Quaternion.identity;
    [NonSerialized] public string source = "";   // what the last input was, for the log

    private bool _down, _mouse, _gripUsed, _stickReady = true, _follow = true;
    private int _pressFrame = -1, _cancelFrame = -1;
    private float _gripAt, _wheel, _wheelAt, _keyAsked = -1, _moveAt = -10, _sideways;

    // ---------------------------------------------------------------- the beam

    /// Reads the pose of this moment. Cheap; call it right before using from and dir.
    public void Aim()
    {
        VRCPlayerApi me = Networking.LocalPlayer;
        if (!Utilities.IsValid(me)) return;
        vr = me.IsUserInVR();
        VRCPlayerApi.TrackingData head = me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head);
        if (!vr)
        {
            VRCCameraSettings cam = VRCCameraSettings.ScreenCamera;
            eye = cam.Position; look = cam.Rotation;
            from = eye; dir = look * Vector3.forward;
            _follow = true;
            thirdPerson = (eye - head.position).sqrMagnitude > 0.25f;
            return;
        }
        thirdPerson = false;
        eye = head.position; look = head.rotation;
        VRCPlayerApi.TrackingData h = me.GetTrackingData(right ? VRCPlayerApi.TrackingDataType.RightHand : VRCPlayerApi.TrackingDataType.LeftHand);
        from = h.position + h.rotation * start * me.GetAvatarEyeHeightAsMeters();
        Vector3 raw = h.rotation * Quaternion.Euler(0, right ? rightTurn : leftTurn, 0) * Vector3.forward;
        // a still hand trembles: small turns are damped, large ones pass at once
        float follow = _follow ? 1f : Mathf.Clamp01(Time.deltaTime * 12f + Vector3.Angle(dir, raw) * 0.35f);
        _follow = false;
        dir = Vector3.Slerp(dir, raw, follow).normalized;
    }

    /// Nobody can say what angle suits every controller (docs/VRCHAT-INPUT.md, section 1), so the player may step it.
    public string NextAngle()
    {
        float a = rightTurn;
        _follow = true;
        if (leftTurn == rightTurn && a >= 60) { rightTurn = 40; leftTurn = -40; return "40, left hand mirrored"; }
        a = leftTurn != rightTurn ? 25 : a < 40 ? 40 : a < 45 ? 45 : 60;
        rightTurn = a; leftTurn = a;
        return a.ToString("F0") + " degrees";
    }

    public void Tick(float seconds, float strength)
    {
        if (vr) Networking.LocalPlayer.PlayHapticEventInHand(right ? VRC_Pickup.PickupHand.Right : VRC_Pickup.PickupHand.Left, seconds, strength, 120f);
    }

    // ---------------------------------------------------------------- trigger and grip

    public override void InputUse(bool value, UdonInputEventArgs args)
    {
        bool r = args.handType == HandType.RIGHT;
        vr = Networking.LocalPlayer.IsUserInVR();
        if (value) _uses++; else _releases++;
        if (!value)
        {
            // a desktop click may come once for each hand; in VR only the hand that pressed can let go
            if (!_down || (vr && r != right)) return;
            _down = false;
            Aim();
#if !UNITY_ANDROID && !UNITY_IOS
            // VRChat's menu takes the button away although the finger is still on it: that is no release (UX, section 2)
            if (!vr && _mouse && Input.GetMouseButton(0)) hand.Cancel();
#endif
            hand.Release();
            return;
        }
        if (_pressFrame == Time.frameCount && (!vr || r == right)) return; // the client may say it twice
        bool other = vr && r != right;
        if (other && _down) return; // the second hand does not disturb a stroke
        _pressFrame = Time.frameCount;
        if (_down) hand.Cancel(); // the last release got lost
        if (other) { right = r; _follow = true; gripped = false; }
        _down = true;
        _mouse = !vr && Input.GetMouseButton(0);
        source = vr ? (r ? "right trigger" : "left trigger") : "mouse";
        hand.Log("uses since last press " + _uses + " down " + _releases + " up"); // section 10, 2: how often a click arrives
        _uses = 0; _releases = 0;
        if (!vr && Input.GetKey(KeyCode.Tab)) { _down = false; return; } // the cursor is free: this click is for VRChat's own buttons
        if (asleep) { Wake("InputUse"); hand.Woken(); return; }
        Aim();
        hand.Press(other);
    }
    private int _uses, _releases;

    public override void InputGrab(bool value, UdonInputEventArgs args)
    {
        // on a desktop the left button is Grab as well as Use
        if (!vr || (args.handType == HandType.RIGHT) != right || value == gripped) return;
        gripped = value;
        if (value) { _gripAt = Time.time; _gripUsed = hand.Cancel(); return; }
        if (!_gripUsed && Time.time - _gripAt < SHORT_GRIP) hand.ShortGrip();
    }

    public override void InputDrop(bool value, UdonInputEventArgs args) { if (value && !vr) DesktopCancel(); }

    private void DesktopCancel()
    {
        if (_cancelFrame == Time.frameCount) return;
        _cancelFrame = Time.frameCount;
        hand.Cancel();
    }

    public override void InputLookHorizontal(float value, UdonInputEventArgs args) { _sideways = Mathf.Abs(value); }

    public override void InputLookVertical(float value, UdonInputEventArgs args)
    {
        if (!vr) return;
        float v = Mathf.Abs(value);
        if (v < 0.3f) { _stickReady = true; return; }
        if (!_stickReady || v < 0.7f || v < _sideways * 1.5f) return;
        _stickReady = false;
        source = "stick";
        WatchBody("stick " + value.ToString("F2"));
        if (gripped) { _gripUsed = true; hand.Do(HBMenu.CMD_KINDSTEP, value > 0 ? 1 : -1); }
        else hand.StepTool(value > 0 ? 1 : -1);
    }

    // ---------------------------------------------------------------- sleeping keys

    // Raw keys reach a world while the player types in chat or has the menu open; VRChat's own input events
    // do not. So the keys sleep after anything that opens those, and only a real input event wakes them.

    public override void InputMoveHorizontal(float value, UdonInputEventArgs args) { Moved(value); }
    public override void InputMoveVertical(float value, UdonInputEventArgs args) { Moved(value); }
    public override void InputJump(bool value, UdonInputEventArgs args) { if (value && asleep) Wake("InputJump"); }

    private void Moved(float value)
    {
        _moveAt = Time.time;
        _keyAsked = -1;
        if (asleep && Mathf.Abs(value) > 0.1f) Wake("InputMove");
    }

    public void Sleep(string why)
    {
        _keyAsked = -1;
        if (vr || asleep) return;
        asleep = true; _keysAsleep = 0; _held = KeyCode.None;
        hand.Cancel();
        hand.Log("keys sleep: " + why);
        hand.SleepChanged();
    }

    private void Wake(string by)
    {
        asleep = false; _keyAsked = -1; _wheel = 0;
        hand.Log("keys wake by " + by + ", " + _keysAsleep + " key frames were seen asleep"); // section 10, 3
        hand.SleepChanged();
    }
    private int _keysAsleep;

    // ---------------------------------------------------------------- wheel and keys

    /// The one way out when an input is cut short: nothing is pressed, gripped or repeated any more.
    public void LetGo(string why)
    {
        if (_down || gripped) hand.Log("let go: " + why);
        _down = false; gripped = false; _gripUsed = false; _held = KeyCode.None; _upSince = -1; _lostSince = -1;
        hand.Drop();
    }
    private float _upSince = -1, _lostSince = -1;

    public override void OnAvatarChanged(VRCPlayerApi player) { if (Utilities.IsValid(player) && player.isLocal) LetGo("another avatar"); }

    // A hand without tracking lies at the origin of things or far from the body.
    private void WatchHand()
    {
        VRCPlayerApi me = Networking.LocalPlayer;
        bool held = _down || gripped; // else something may still be waiting for the hand: a pinned corner, the menu
        if ((!held && !hand.stroke && !hand.menuOpen) || !Utilities.IsValid(me)) { _lostSince = -1; return; }
        Vector3 h = me.GetTrackingData(right ? VRCPlayerApi.TrackingDataType.RightHand : VRCPlayerApi.TrackingDataType.LeftHand).position;
        if (h != Vector3.zero && (h - eye).magnitude < 2.5f * Mathf.Max(0.2f, me.GetAvatarEyeHeightAsMeters())) { _lostSince = -1; return; }
        if (_lostSince < 0) _lostSince = Time.time;
        else if (Time.time - _lostSince > (held ? 0.3f : 1f)) LetGo("the hand is not tracked");
    }

    private void Update()
    {
        if (vr) { WatchHand(); return; }
        // the window lost the focus, and with it the release
        if (!_down || !_mouse || Input.GetMouseButton(0)) _upSince = -1;
        else if (_upSince < 0) _upSince = Time.time;
        else if (Time.time - _upSince > 0.3f) LetGo("the release never came");
        if (_keyAsked >= 0 && Time.time - _keyAsked > 0.25f) Sleep("a walking key and no walking"); // it went into a text
        if (Input.anyKeyDown) Keys();
        if (asleep) return;
        Repeat();
        float w = Input.GetAxis("Mouse ScrollWheel");
        if (w != 0)
        {
            if (w * _wheel < 0 || Time.time - _wheelAt > 1f) _wheel = 0;
            _wheel = Mathf.Clamp(_wheel + w, -NOTCH * 4, NOTCH * 4); // a free-spinning wheel must not go on for seconds
            if (_wheelAt < Time.time - 1f) _wheelAt = Time.time - NOTCH_TIME;
        }
        if (Mathf.Abs(_wheel) < NOTCH * 0.95f || Time.time - _wheelAt < NOTCH_TIME) return;
        int way = _wheel > 0 ? 1 : -1;
        _wheelAt = Time.time;
        _wheel -= way * NOTCH;
        source = "wheel";
        WatchBody("wheel " + w.ToString("F2"));
        if (Shift()) hand.Do(HBMenu.CMD_KINDSTEP, way); else hand.StepTool(way); // inward is the next one, both ways wrap
    }

    // Held, Q and E go on through the kinds.
    private KeyCode _held = KeyCode.None;
    private float _heldNext;

    private void StepKey(KeyCode key) { _held = key; _heldNext = Time.time + 0.35f; hand.Do(HBMenu.CMD_KINDSTEP, key == KeyCode.E ? 1 : -1); }

    private void Repeat()
    {
        if (_held == KeyCode.None) return;
        if (!Input.GetKey(_held)) { _held = KeyCode.None; return; }
        if (Time.time < _heldNext) return;
        _heldNext = Time.time + 0.12f;
        source = "key";
        hand.Do(HBMenu.CMD_KINDSTEP, _held == KeyCode.E ? 1 : -1);
    }

    private bool Shift() { return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift); }

    private void Keys()
    {
        if (asleep) { _keysAsleep++; return; }
        if (hand.house.codeField != null && hand.house.codeField.isFocused) { Sleep("field"); return; }
        if (Input.GetKeyDown(KeyCode.Y)) { Sleep("Y"); return; }
        if (Input.GetKeyDown(KeyCode.Escape)) { Sleep("Esc"); return; }
        if (Input.GetKeyDown(KeyCode.Tab)) { Sleep("Tab"); return; }
        if (Input.GetMouseButtonDown(1)) { DesktopCancel(); return; }
        if (Input.GetMouseButtonDown(0)) return;
        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.D))
        {
            if (Time.time - _moveAt > 0.05f) _keyAsked = Time.time;
            return;
        }
        source = "key";
        for (int i = 0; i < HBMenu.TOOLS; i++)
            if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))) { hand.NumberKey(i, Shift()); return; }
        if (Input.GetKeyDown(KeyCode.Alpha0)) hand.Do(HBMenu.CMD_EMPTY, 0);
        else if (Input.GetKeyDown(KeyCode.Q)) StepKey(KeyCode.Q);
        else if (Input.GetKeyDown(KeyCode.E)) StepKey(KeyCode.E);
        else if (Input.GetKeyDown(KeyCode.X) || Input.GetKeyDown(KeyCode.Delete)) hand.DeleteKey();
        else if (Input.GetKeyDown(KeyCode.T)) hand.TurnKey();
        else if (Input.GetKeyDown(KeyCode.U)) hand.Do(Shift() ? HBMenu.CMD_REDO : HBMenu.CMD_UNDO, 0);
        else if (Input.GetKeyDown(KeyCode.Backspace)) hand.Do(HBMenu.CMD_UNDO, 0);
        else if (Input.GetKeyDown(KeyCode.F)) hand.Do(HBMenu.CMD_ABOVE, 0);
        else if (Input.GetKeyDown(KeyCode.PageUp)) hand.Do(HBMenu.CMD_FLOOR, 1);
        else if (Input.GetKeyDown(KeyCode.PageDown)) hand.Do(HBMenu.CMD_FLOOR, -1);
        else if (Input.GetKeyDown(KeyCode.B)) hand.Do(HBMenu.CMD_AWAY, 0);
        else if (Input.GetKeyDown(KeyCode.G)) hand.Do(HBMenu.CMD_SAME, 0);
        else if (Input.GetKeyDown(KeyCode.K)) hand.Do(HBMenu.CMD_ALLOW, 0);
        else if (Input.GetKeyDown(KeyCode.N)) hand.NoKey();
    }

    // ---------------------------------------------------------------- evidence from the real client

    // Section 10, 1 and 4: after the wheel or the stick, did the camera leave the head, did the body move or turn?
    private string _watched = "";
    private Vector3 _bodyAt;
    private Quaternion _bodyTurn;

    private void WatchBody(string what)
    {
        if (_watched.Length > 0) return; // one at a time
        _watched = what;
        _bodyAt = Networking.LocalPlayer.GetPosition(); _bodyTurn = Networking.LocalPlayer.GetRotation();
        SendCustomEventDelayedSeconds(nameof(_Watched), 0.7f);
    }

    public void _Watched()
    {
        VRCPlayerApi me = Networking.LocalPlayer;
        if (!Utilities.IsValid(me)) return;
        float away = vr ? 0f : (VRCCameraSettings.ScreenCamera.Position - me.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position).magnitude;
        hand.Log(_watched + ": camera " + away.ToString("F2") + " m from the head, moved " + (me.GetPosition() - _bodyAt).magnitude.ToString("F2")
            + " m, turned " + Quaternion.Angle(_bodyTurn, me.GetRotation()).ToString("F0") + " degrees");
        _watched = "";
    }
}
