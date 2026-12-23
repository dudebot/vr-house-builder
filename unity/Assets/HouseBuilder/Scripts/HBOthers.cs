using HouseBuilder;
using TMPro;
using UdonSharp;
using UnityEngine;
using VRC.SDK3.UdonNetworkCalling;
using VRC.SDKBase;
using VRC.Udon.Common.Interfaces;

/// What the others are drawing right now: a faint outline with their name, for as long as their stroke moves and one
/// second more. It is only a picture. It has no colliders, changes nothing and asks nothing of the referee.
/// Manual sync without any synced field: a behaviour that syncs nothing at all gets no network events.
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class HBOthers : UdonSharpBehaviour
{
    public const int RECT = 1, SEGMENT = 2, BOX = 3; // corners x0 y0 x1 y1; ends x0 y0 x1 y1; centre x y, width, depth and turn
    const float EVERY = 0.2f, STAYS = 1f;
    const int ROUND = 1048576;    // the sequence begins again here
    const float NEAR = 25f;       // metres: names further away are not written

    public HBHouse house;
    public LineRenderer[] lines;
    public TextMeshPro[] names;

    // mine, on its way out
    private int _kind, _level, _a, _b, _c, _d, _turn, _seq;
    private bool _news;
    private float _next;
    // theirs, one place for each player who draws
    private int[] _who, _last;
    private float[] _until;
    private bool _any;

    private void Start() { Ready(); }

    private void Ready()
    {
        if (_who != null) return;
        _who = new int[lines.Length]; _last = new int[lines.Length]; _until = new float[lines.Length];
        for (int i = 0; i < lines.Length; i++) Hide(i);
    }

    /// The stroke's preview as it is now. Only the newest goes out, five times a second at most.
    public void Mine(int kind, int level, int a, int b, int c, int d, int turn)
    {
        if (kind == _kind && level == _level && a == _a && b == _b && c == _c && d == _d && turn == _turn) return;
        _kind = kind; _level = level; _a = a; _b = b; _c = c; _d = d; _turn = turn;
        _news = true;
    }

    /// The stroke is over; what came of it arrives as an edit.
    public void Stop() { _news = false; _kind = 0; }

    private void Update()
    {
        if (_any) Fade();
        if (!_news || Time.time < _next) return;
        if (VRCPlayerApi.GetPlayerCount() < 2) { _news = false; return; }
        // a busy network has better things to carry: this one is left out, the next look is fresher anyway
        _next = Time.time + EVERY;
        if (Networking.IsClogged || NetworkCalling.GetQueuedEvents((IUdonEventReceiver)this, nameof(Stroke)) > 0) return;
        _news = false;
        _seq = (_seq + 1) % ROUND;
        SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(Stroke), _kind, _level, _a, _b, _c, _d, _turn, _seq);
    }

    [NetworkCallable(10)]
    public void Stroke(int kind, int level, int a, int b, int c, int d, int turn, int seq)
    {
        VRCPlayerApi from = NetworkCalling.CallingPlayer; // never a name out of the message
        if (!Utilities.IsValid(from) || from.isLocal || house.table == null) return;
        if (kind < RECT || kind > BOX || Wild(a) || Wild(b) || seq < 0 || seq >= ROUND) return;
        if (kind == BOX ? c < 1 || d < 1 || c > HBRules.LIMIT || d > HBRules.LIMIT : Wild(c) || Wild(d) || (a == c && b == d)) return;
        turn = (turn % 360 + 360) % 360;
        int[] t = house.table;
        int o = HBStore.Find(t, level);
        if (o < 0 || t[o + HBSchema.KIND] != HBSchema.K_LEVEL) return;
        Ready();
        int i = Place(from.playerId);
        if (i < 0) return;
        if (_who[i] == from.playerId && Time.time < _until[i])
        {
            int ahead = (seq - _last[i] + ROUND) % ROUND;
            if (ahead == 0 || ahead > ROUND / 2) return; // an older one came late
        }
        if (_who[i] != from.playerId) { _who[i] = from.playerId; names[i].text = from.displayName; }
        if (_until[i] <= 0) _faceNext = 0; // new here: the name turns to the player in the next frame
        _last[i] = seq; _until[i] = Time.time + STAYS; _any = true;
        Draw(i, kind, t[o + HBSchema.LV_ELEV], a, b, c, d, turn);
    }

    private bool Wild(int mm) { return mm > HBRules.LIMIT || mm < -HBRules.LIMIT; }

    /// The player's own place, else a free one. -1 when more draw at once than there are lines.
    private int Place(int player)
    {
        int free = -1;
        for (int i = 0; i < _who.Length; i++)
        {
            if (_who[i] == player) return i;
            if (free < 0 && Time.time >= _until[i]) free = i;
        }
        return free;
    }

    private void Draw(int i, int kind, int elev, int a, int b, int c, int d, int turn)
    {
        LineRenderer l = lines[i];
        float x = a * 0.001f, y = b * 0.001f, u = c * 0.001f, v = d * 0.001f, z = elev * 0.001f + 0.06f;
        l.positionCount = kind == SEGMENT ? 2 : 4;
        l.loop = kind != SEGMENT;
        l.startWidth = kind == SEGMENT ? 0.12f : 0.05f; l.endWidth = l.startWidth;
        Vector3 middle;
        if (kind == SEGMENT)
        {
            l.SetPosition(0, new Vector3(x, z, y)); l.SetPosition(1, new Vector3(u, z, v));
            middle = new Vector3((x + u) * 0.5f, z, (y + v) * 0.5f);
        }
        else if (kind == RECT)
        {
            l.SetPosition(0, new Vector3(x, z, y)); l.SetPosition(1, new Vector3(u, z, y)); l.SetPosition(2, new Vector3(u, z, v)); l.SetPosition(3, new Vector3(x, z, v));
            middle = new Vector3((x + u) * 0.5f, z, (y + v) * 0.5f);
        }
        else
        {
            // turn is where the front looks: the depth lies along it, the width across
            float r = turn * Mathf.Deg2Rad, fx = Mathf.Cos(r) * v * 0.5f, fy = Mathf.Sin(r) * v * 0.5f, wx = -Mathf.Sin(r) * u * 0.5f, wy = Mathf.Cos(r) * u * 0.5f;
            l.SetPosition(0, new Vector3(x + fx + wx, z, y + fy + wy)); l.SetPosition(1, new Vector3(x + fx - wx, z, y + fy - wy));
            l.SetPosition(2, new Vector3(x - fx - wx, z, y - fy - wy)); l.SetPosition(3, new Vector3(x - fx + wx, z, y - fy + wy));
            middle = new Vector3(x, z, y);
        }
        l.enabled = true;
        names[i].gameObject.transform.localPosition = middle + Vector3.up * 1.2f;
    }

    private void Hide(int i) { _until[i] = 0; lines[i].enabled = false; names[i].gameObject.SetActive(false); }

    private void Fade()
    {
        _any = false;
        bool turnNow = Time.time >= _faceNext;
        Vector3 eye = new Vector3(0, 0, 0);
        if (turnNow) { _faceNext = Time.time + EVERY; eye = Networking.LocalPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position; }
        for (int i = 0; i < _until.Length; i++)
        {
            if (_until[i] <= 0) continue;
            if (Time.time >= _until[i]) { Hide(i); continue; }
            _any = true;
            if (turnNow) Face(i, eye);
        }
    }
    private float _faceNext;

    /// The name looks at this player, and only when it is near enough to be read.
    private void Face(int i, Vector3 eye)
    {
        Transform n = names[i].gameObject.transform;
        Vector3 to = n.position - eye;
        float far = to.sqrMagnitude;
        bool near = far < NEAR * NEAR && far > 0.01f;
        names[i].gameObject.SetActive(near);
        if (near) n.rotation = Quaternion.LookRotation(to);
    }

    public override void OnPlayerLeft(VRCPlayerApi player)
    {
        if (_who == null || !Utilities.IsValid(player)) return;
        for (int i = 0; i < _who.Length; i++) if (_who[i] == player.playerId) { _who[i] = 0; Hide(i); }
    }
}
