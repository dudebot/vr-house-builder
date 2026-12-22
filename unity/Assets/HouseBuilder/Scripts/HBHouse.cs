using System;
using HouseBuilder;
using UdonSharp;
using UnityEngine;
using VRC.SDK3.Persistence;
using VRC.SDK3.StringLoading;
using VRC.SDK3.Components;
using VRC.SDK3.UdonNetworkCalling;
using VRC.SDKBase;
using VRC.Udon.Common;
using VRC.Udon.Common.Interfaces;

/// The shared house: who may change it, how it reaches everyone, undo, saving, and getting it out.
///
/// The owner of this object is the referee. Everyone sends small edits to the owner, who checks and
/// numbers them and tells everyone. A packed snapshot follows for late joiners and anyone who missed one.
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class HBHouse : UdonSharpBehaviour
{
    public const int CAPACITY = 1000;
    const int MAX_EVENT = 15000;      // a network event carries at most 16 KB
    const int HISTORY = 60;
    const int LOG_BYTES = 675;        // 900 characters a line in the log
    const float PUBLISH_AFTER = 1.5f;

    public HBView view;
    public HBFlowView flow;
    public HBHand hand;
    [TextArea] public string sampleCode;
    public VRCUrlInputField urlField;
    public TMPro.TMP_InputField codeField;

    [UdonSynced] private byte[] _snapshot = new byte[0];

    [NonSerialized] public int[] table;
    [NonSerialized] public int level;  // the level this player works on
    private bool _loaded, _lost, _publishing, _restored, _taking;
    private float _askedAt = -10;

    // houses that were replaced, newest last, so a mistake can be taken back
    const int KEPT = 4;
    private byte[][] _kept;
    private int _keptCount;
    // a house another player would like to load, waiting for the referee's yes
    const float OFFER_TIME = 20f;
    private byte[] _offered = new byte[0];
    private int _offeredBy;
    private float _offeredAt;
    [NonSerialized] public string offer = "";  // who asks, in words, or ""

    // this player's own edits: what was done and how to reverse it
    private byte[][] _done, _back, _undone, _redo;
    private int _doneCount, _undoneCount, _seq, _waitingFor = -1, _openEdit = -1, _historyOf = -1;
    private float _waitingSince, _openSince;
    // Several batches can be one step for the player: they carry the same group number, 0 is none.
    const int TAGS = 64;
    private int[] _doneGroup, _undoneGroup, _tagGroup, _answers; // the last two by the low bits of the sequence number
    private int _groups, _run;               // group an undo or redo is working through
    private string _groupName = "";
    private int _working;                    // HBServices.ELECTRIC or PLUMBING while that is being routed
    private int[] _serviceMemory, _serviceOps;
    private int[] _routeTable;               // the house as it was at the press: others may go on building
    private int _routeGroup, _routeTag = -1;
    private bool _routeReady;
    [NonSerialized] public int routed, outdated; // bits: 1 wiring, 2 pipes: drawn by this player's press, and no longer up to date
    private byte[] _log = new byte[0];
    private int _logLine;

    private void Start()
    {
        _done = new byte[HISTORY][]; _back = new byte[HISTORY][]; _undone = new byte[HISTORY][]; _redo = new byte[HISTORY][];
        table = HBStore.Create(CAPACITY, HBGrid.SQUARE, 100);
        _kept = new byte[KEPT][];
        _doneGroup = new int[HISTORY]; _undoneGroup = new int[HISTORY]; _tagGroup = new int[TAGS]; _answers = new int[TAGS];
        if (Networking.IsOwner(gameObject)) SendCustomEventDelayedSeconds(nameof(_FirstHouse), 1f);
        else
        {
            if (_snapshot.Length > 0) OnDeserialization(); // it can arrive before Start
            SendCustomEventDelayedSeconds(nameof(_CheckLoaded), 5f);
        }
    }

    /// A house that never came: ask for it until it does.
    public void _CheckLoaded()
    {
        if (_loaded) return;
        if (_snapshot.Length > 0) OnDeserialization();
        if (!_loaded) { AskAgain(); SendCustomEventDelayedSeconds(nameof(_CheckLoaded), 5f); }
    }

    /// The first player in the instance starts from the sample house.
    public void _FirstHouse()
    {
        if (_loaded || _taking || !Networking.IsOwner(gameObject)) return;
        if (_snapshot.Length > 0) OnDeserialization();
        if (_loaded) return;
        if (HBPack.Unpack(HBPack.FromText(sampleCode), table) != HBPack.OK) _Blank();
        HBSync.NewBaseline(table, 0);
        _loaded = true;
        Changed();
        Publish();
    }

    // ---------------------------------------------------------------- edits

    /// Sends a batch to the referee. Returns a tag to ask Answer with, or -1 when nothing was sent.
    public int Submit(int[] ops) { return SubmitGroup(ops, 0); }

    /// Batches with the same group number (from NewGroup) are undone and redone together.
    public int SubmitGroup(int[] ops, int group)
    {
        if (!_loaded) { Say("The house is still loading."); return -1; }
        // the referee's own edit was worked out on the very table it is checked against
        int[] expect = Networking.IsOwner(gameObject) ? new int[1] : HBEdit.Expect(table, ops);
        if (group == 0 && routed != 0) outdated |= routed;
        return Send(HBEdit.ToBytes(ops), expect[0] > 0 ? HBEdit.ToBytes(expect) : new byte[0], 0, group);
    }

    public int NewGroup(string name) { _groups++; _groupName = name; return _groups; }

    /// What became of an edit: -1 no answer yet, else a HBRules code.
    public int Answer(int tag) { return tag < 0 ? HBRules.BUSY : _answers[(tag >> 2) & (TAGS - 1)]; }

    // mode: 0 edit, 1 undo, 2 redo
    private int Send(byte[] edit, byte[] expect, int mode, int group)
    {
        if (!_loaded) { Say("The house is still loading."); return -1; }
        if (edit.Length + expect.Length > MAX_EVENT) { Say("Too much at once. Delete parts first."); return -1; }
        if (mode != 0)
        {
            // one undo or redo at a time: the next one depends on the answer
            if (_waitingFor >= 0 && Time.time - _waitingSince < 4f) return -1;
            // and none while an edit is on its way, or the answers would be booked on the wrong step
            if (_openEdit >= 0 && Time.time - _openSince < 4f) { Say("One moment, your last edit is still on its way."); return -1; }
        }
        _seq = (_seq + 1) & 65535;
        int tag = _seq * 4 + mode;
        _tagGroup[_seq & (TAGS - 1)] = group; _answers[_seq & (TAGS - 1)] = -1;
        if (mode != 0) { _waitingFor = tag; _waitingSince = Time.time; }
        else { _openEdit = tag; _openSince = Time.time; }
        SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(RequestEdit), table[HBSchema.BASELINE], edit, expect, tag);
        return tag;
    }

    [NetworkCallable(30)]
    public void RequestEdit(int baseline, byte[] edit, byte[] expect, int tag)
    {
        if (!Networking.IsOwner(gameObject) || !_loaded) return;
        VRCPlayerApi from = NetworkCalling.CallingPlayer;
        if (!Utilities.IsValid(from)) from = Networking.LocalPlayer;
        int[] result = new int[1];
        byte[] final = null;
        if (_taking) result[0] = HBRules.BUSY;
        else if (baseline != table[HBSchema.BASELINE]) result[0] = HBRules.OTHER_HOUSE; // meant for a house that is gone
        else final = HBSync.Accept(table, edit, expect, result, _undoBuffer());
        if (final == null)
        {
            SendCustomNetworkEvent(NetworkEventTarget.All, nameof(Refused), from.playerId, tag, result[0]);
            return;
        }
        if (from.isLocal) Remember(final, HBEdit.ToBytes(_lastUndo), tag);
        SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(Applied), table[HBSchema.BASELINE], table[HBSchema.REVISION], final, from.playerId, tag);
        Changed();
        PublishSoon();
    }

    private int[] _lastUndo;
    private int[] _undoBuffer()
    {
        if (_lastUndo == null) _lastUndo = HBEdit.NewBatch(HBEdit.MAX_OPS);
        return _lastUndo;
    }

    [NetworkCallable(100)]
    public void Applied(int baseline, int revision, byte[] edit, int playerId, int tag)
    {
        VRCPlayerApi from = NetworkCalling.CallingPlayer;
        if (!Utilities.IsValid(from) || !from.IsOwner(gameObject) || Networking.IsOwner(gameObject)) return; // only the referee's word counts
        if (!_loaded) return;
        int what = HBSync.Receive(table, baseline, revision, edit, _undoBuffer());
        if (what == HBSync.APPLIED)
        {
            if (playerId == Networking.LocalPlayer.playerId) Remember(edit, HBEdit.ToBytes(_lastUndo), tag);
            Changed();
        }
        else if (what == HBSync.NEED_SNAPSHOT) AskAgain();
        else if (playerId == Networking.LocalPlayer.playerId && baseline == table[HBSchema.BASELINE])
        {
            // a snapshot was faster and has it already: done, though how to reverse it is not known
            _answers[(tag >> 2) & (TAGS - 1)] = HBRules.OK;
            if (tag == _openEdit) _openEdit = -1;
            if (tag == _waitingFor) _waitingFor = -1;
        }
    }

    [NetworkCallable(30)]
    public void Refused(int playerId, int tag, int code)
    {
        VRCPlayerApi from = NetworkCalling.CallingPlayer;
        if (Utilities.IsValid(from) && !from.IsOwner(gameObject)) return;
        if (playerId != Networking.LocalPlayer.playerId) return;
        int mode = tag & 3, slot = (tag >> 2) & (TAGS - 1);
        _answers[slot] = code;
        if (tag == _openEdit) _openEdit = -1;
        if (mode != 0)
        {
            if (tag != _waitingFor) return;
            _waitingFor = -1;
            if (code == HBRules.STALE)
            {
                // that step can never be taken back any more; drop it, so the next press reaches the one before
                if (mode == 1 && _doneCount > 0) _doneCount--;
                if (mode == 2 && _undoneCount > 0) _undoneCount--;
                if (_run != 0) SendCustomEventDelayedFrames(mode == 1 ? nameof(_UndoMore) : nameof(_RedoMore), 1);
            }
            else _run = 0;
        }
        Say(mode == 0 ? Reason(code) : (mode == 1 ? "Can't undo: " : "Can't redo: ") + (code == HBRules.STALE ? "someone changed it since." : Reason(code)));
    }

    /// Why something was refused, for a player. Codes no player can cause leave a line in the log: they are bugs.
    public string Reason(int code)
    {
        if (code == HBRules.UNKNOWN_KIND || code == HBRules.NO_LEVEL || code == HBRules.BAD_TYPE || code == HBRules.BAD_SIZE || code == HBRules.BAD_EDIT) Debug.Log("HB bug: refused with code " + code);
        return HBRules.Text(code);
    }

    private void AskAgain()
    {
        _lost = true;
        if (Time.time - _askedAt < 3f) return;
        _askedAt = Time.time;
        SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(NeedSnapshot));
        SendCustomEventDelayedSeconds(nameof(_StillLost), 3.5f);
    }

    public void _StillLost() { if (_lost && !Networking.IsOwner(gameObject)) AskAgain(); }

    [NetworkCallable(5)]
    public void NeedSnapshot() { if (Networking.IsOwner(gameObject)) PublishSoon(); }

    // ---------------------------------------------------------------- snapshots

    private void PublishSoon()
    {
        if (_publishing) return;
        _publishing = true;
        SendCustomEventDelayedSeconds(nameof(_PublishNow), PUBLISH_AFTER);
    }

    public void _PublishNow()
    {
        _publishing = false;
        if (Networking.IsOwner(gameObject) && _loaded) Publish();
    }

    private void Publish()
    {
        _snapshot = HBPack.Pack(table);
        RequestSerialization();
    }

    public override void OnPostSerialization(SerializationResult result)
    {
        if (!result.success) PublishSoon();
    }

    public override void OnDeserialization()
    {
        if (table == null || _snapshot.Length == 0) return; // before Start; _snapshot is read again later
        int what = HBSync.Snapshot(table, _snapshot, !_loaded);
        if (what == HBSync.APPLIED) { _loaded = true; _lost = false; Changed(); }
        else if (what == HBSync.NEED_SNAPSHOT) AskAgain();
    }

    /// Nobody may grab the referee's whistle; it only moves when the referee leaves.
    public override bool OnOwnershipRequest(VRCPlayerApi requester, VRCPlayerApi newOwner) { return false; }

    /// The referee left. The new one may have missed the last edits, or not have the house at all yet, so for
    /// a moment everybody else sends what they hold; then it starts a new baseline from the furthest copy.
    public override void OnOwnershipTransferred(VRCPlayerApi player)
    {
        if (!Utilities.IsValid(player) || table == null) return;
        if (!player.isLocal) { if (_loaded) SendCustomEventDelayedSeconds(nameof(_PassOn), 0.5f); return; } // let the new one notice first
        if (_snapshot.Length > 0 && HBSync.Snapshot(table, _snapshot, !_loaded) == HBSync.APPLIED) _loaded = true;
        _taking = true;
        SendCustomEventDelayedSeconds(nameof(_TakeOver), 2f);
    }

    public void _PassOn()
    {
        byte[] b = HBPack.Pack(table);
        if (b.Length <= MAX_EVENT) SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(Reminder), b);
    }

    [NetworkCallable(20)]
    public void Reminder(byte[] packed)
    {
        if (!_taking || !Networking.IsOwner(gameObject)) return;
        byte[] before = _loaded ? HBPack.Pack(table) : new byte[0];
        if (HBSync.Snapshot(table, packed, !_loaded) != HBSync.APPLIED) return; // no further along than this copy
        if (!HBRules.CheckAll(table)) { if (before.Length > 0) HBPack.Unpack(before, table); return; }
        // Another baseline means another house. Nobody here can prove who is right, so keep both.
        if (before.Length > 0 && HBPack.BaselineOf(before) != table[HBSchema.BASELINE]) Keep(before);
        _loaded = true;
    }

    public void _TakeOver()
    {
        _taking = false;
        if (!Networking.IsOwner(gameObject)) return;
        if (!_loaded) { _FirstHouse(); return; }
        HBSync.NewBaseline(table, _snapshot.Length >= HBPack.HEAD ? HBPack.BaselineOf(_snapshot) : 0);
        _lost = false;
        Changed();
        Publish();
    }

    // ---------------------------------------------------------------- whole houses

    // Replacing the house replaces everyone's work, so only the referee can do it: the player who has been
    // here longest. Anyone else asks, and the referee presses Allow.
    private void SendHouse(byte[] packed)
    {
        if (Networking.IsOwner(gameObject)) { Replace(packed); return; }
        if (packed.Length > MAX_EVENT) { Say("That house is too big to hand over. Load it as the first player in the instance."); return; }
        SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(OfferHouse), packed);
        Say("Asked " + Networking.GetOwner(gameObject).displayName + " to allow it.");
    }

    [NetworkCallable(20)] // counted per kilobyte, and a house is several
    public void OfferHouse(byte[] packed)
    {
        VRCPlayerApi from = NetworkCalling.CallingPlayer;
        if (!Networking.IsOwner(gameObject) || !Utilities.IsValid(from) || HBPack.Check(packed) != HBPack.OK) return;
        if (_offered.Length > 0 && _offeredBy != from.playerId) { SendCustomNetworkEvent(NetworkEventTarget.All, nameof(OfferClosed), from.playerId, 2); return; }
        _offered = packed; _offeredBy = from.playerId; _offeredAt = Time.time;
        offer = from.displayName + " wants to load another house.";
        Say(offer);
        SendCustomEventDelayedSeconds(nameof(_OfferTimeout), OFFER_TIME + 0.1f);
    }

    public void _OfferTimeout() { if (_offered.Length > 0 && Time.time - _offeredAt >= OFFER_TIME) CloseOffer(1); }

    private byte[] CloseOffer(int how)
    {
        byte[] b = _offered;
        _offered = new byte[0]; offer = "";
        SendCustomNetworkEvent(NetworkEventTarget.All, nameof(OfferClosed), _offeredBy, how);
        return b;
    }

    /// how: 0 allowed, 1 refused or no answer, 2 somebody else is asking already
    [NetworkCallable(10)]
    public void OfferClosed(int playerId, int how)
    {
        VRCPlayerApi from = NetworkCalling.CallingPlayer;
        if (Utilities.IsValid(from) && !from.IsOwner(gameObject)) return;
        if (playerId != Networking.LocalPlayer.playerId) return;
        Say(how == 0 ? "Allowed. Here it comes." : how == 1 ? "Not allowed this time." : "Someone else is asking. Try again soon.");
    }

    public void _Allow()
    {
        if (_offered.Length == 0) { Say("Nobody is asking."); return; }
        if (!Networking.IsOwner(gameObject) || _taking) { Say("One moment, try again."); return; }
        Replace(CloseOffer(0));
    }

    public void _Refuse() { if (_offered.Length > 0) CloseOffer(1); }

    private void Replace(byte[] packed)
    {
        if (_taking) { Say("One moment, please try again."); return; }
        byte[] before = _loaded ? HBPack.Pack(table) : new byte[0];
        int baseline = table[HBSchema.BASELINE];
        int code = HBPack.Unpack(packed, table);
        if (code == HBPack.OK && !HBRules.CheckAll(table)) code = HBPack.BAD_RECORD;
        if (code != HBPack.OK)
        {
            if (before.Length > 0) HBPack.Unpack(before, table);
            Say(code == HBPack.TOO_BIG ? "That house has too many parts for this world." : "That house is damaged.");
            return;
        }
        if (before.Length > 0) Keep(before);
        table[HBSchema.REVISION] = 1;
        table[HBSchema.BASELINE] = baseline;
        HBSync.NewBaseline(table, baseline);
        _loaded = true;
        Changed();
        Publish();
    }

    private void Keep(byte[] b)
    {
        if (_keptCount == KEPT) { for (int i = 1; i < KEPT; i++) _kept[i - 1] = _kept[i]; _keptCount--; }
        _kept[_keptCount] = b;
        _keptCount++;
    }

    public void _LoadSample() { SendHouse(HBPack.FromText(sampleCode)); }

    /// Steps back through the houses that were replaced. Only the referee has them.
    public void _BringBack()
    {
        if (!Networking.IsOwner(gameObject)) { Say("Only " + Networking.GetOwner(gameObject).displayName + " can bring it back."); return; }
        if (_keptCount == 0) { Say("Nothing to bring back."); return; }
        _keptCount--;
        byte[] b = _kept[_keptCount];
        int left = _keptCount;
        Replace(b);
        _keptCount = left; // do not queue the one we are stepping back from, or this would go in circles
    }

    public void _NewPlot()
    {
        int[] keep = table;
        table = HBStore.Create(CAPACITY, HBGrid.SQUARE, 100);
        _Blank();
        byte[] empty = HBPack.Pack(table);
        table = keep;
        SendHouse(empty);
    }

    /// One level and nothing on it. A slab here would make every outer wall look like an inner one.
    private void _Blank()
    {
        int[] ops = HBEdit.NewBatch(2);
        int r = HBEdit.Add(ops, HBEdit.OP_PUT, -1, HBSchema.K_LEVEL, 0);
        ops[r + HBSchema.LV_HEIGHT] = 2440; ops[r + HBSchema.LV_DEPTH] = 300;
        HBEdit.Apply(table, ops, HBEdit.NewBatch(2));
    }

    // ---------------------------------------------------------------- undo

    private void Remember(byte[] ops, byte[] reverse, int tag)
    {
        int mode = tag & 3, slot = (tag >> 2) & (TAGS - 1), group = _tagGroup[slot];
        _answers[slot] = HBRules.OK;
        if (tag == _waitingFor) _waitingFor = -1;
        if (tag == _openEdit) _openEdit = -1;
        if (mode == 1)
        {
            if (_doneCount > 0) _doneCount--;
            _undoneCount = Push(_undone, _redo, _undoneGroup, _undoneCount, ops, reverse, group);
            _run = 0;
            if (group == 0) Say("Undone: " + Describe(reverse, ops) + ".");
            else if (_doneCount > 0 && _doneGroup[_doneCount - 1] == group) { _run = group; SendCustomEventDelayedFrames(nameof(_UndoMore), 1); }
            else Say("Undone: " + _groupName + ".");
            return;
        }
        if (mode == 2)
        {
            if (_undoneCount > 0) _undoneCount--;
            _run = 0;
            if (group == 0) Say("Done again: " + Describe(ops, reverse) + ".");
            else if (_undoneCount > 0 && _undoneGroup[_undoneCount - 1] == group) { _run = group; SendCustomEventDelayedFrames(nameof(_RedoMore), 1); }
            else Say("Done again: " + _groupName + ".");
        }
        else _undoneCount = 0;
        _doneCount = Push(_done, _back, _doneGroup, _doneCount, ops, reverse, group);
    }

    private int Push(byte[][] a, byte[][] b, int[] g, int n, byte[] ops, byte[] reverse, int group)
    {
        if (n == HISTORY)
        {
            for (int i = 1; i < HISTORY; i++) { a[i - 1] = a[i]; b[i - 1] = b[i]; g[i - 1] = g[i]; }
            n--;
        }
        a[n] = ops; b[n] = reverse; g[n] = group;
        return n + 1;
    }

    public void _Undo()
    {
        if (_working != 0) { Say("One moment, still drawing."); return; }
        if (_run != 0 && Time.time - _waitingSince < 4f) return;
        _run = 0;
        if (_doneCount == 0) { Say("Nothing of yours to undo."); return; }
        Send(_back[_doneCount - 1], _done[_doneCount - 1], 1, _doneGroup[_doneCount - 1]);
    }

    public void _Redo()
    {
        if (_working != 0) { Say("One moment, still drawing."); return; }
        if (_run != 0 && Time.time - _waitingSince < 4f) return;
        _run = 0;
        if (_undoneCount == 0) { Say("Nothing to redo."); return; }
        Send(_redo[_undoneCount - 1], _undone[_undoneCount - 1], 2, _undoneGroup[_undoneCount - 1]);
    }

    /// The rest of a group: goes on by itself until the step on top belongs to something else.
    public void _UndoMore()
    {
        int n = _doneCount - 1;
        if (_run == 0) return;
        if (n < 0 || _doneGroup[n] != _run) { _run = 0; return; }
        Send(_back[n], _done[n], 1, _run);
    }

    public void _RedoMore()
    {
        int n = _undoneCount - 1;
        if (_run == 0) return;
        if (n < 0 || _undoneGroup[n] != _run) { _run = 0; return; }
        Send(_redo[n], _undone[n], 2, _run);
    }

    /// "3 windows deleted", from a batch and its reverse. Only the most telling kind of record is named.
    private string Describe(byte[] edit, byte[] reverse)
    {
        int[] ops = HBEdit.FromBytes(edit), was = HBEdit.FromBytes(reverse);
        int n = ops[0], best = 99, count = 0, kind = 0, what = 0, field = 0;
        if (was[0] != n) return "the last change";
        for (int i = 0; i < n; i++)
        {
            int p = HBEdit.OpAt(i), u = HBEdit.OpAt(n - 1 - i);
            if (ops[p] == HBEdit.OP_GRID) continue;
            bool gone = ops[p] == HBEdit.OP_DELETE;
            int k = gone ? was[u + 1 + HBSchema.KIND] : ops[p + 1 + HBSchema.KIND];
            int w = gone ? 2 : was[u] == HBEdit.OP_DELETE ? 0 : 1; // 0 new, 1 changed, 2 deleted
            int rank = (k == HBSchema.K_LEVEL ? 0 : k == HBSchema.K_STAIR ? 1 : k == HBSchema.K_WALL ? 2 : k == HBSchema.K_OPENING ? 3 : k == HBSchema.K_FURNITURE ? 4 : k == HBSchema.K_FLOOR ? 5 : 6) + (w == 1 ? 10 : 0);
            if (rank < best) { best = rank; count = 0; kind = k; what = w; field = gone ? was[u + 1 + HBSchema.O_TYPE] : ops[p + 1 + HBSchema.O_TYPE]; }
            if (rank == best) count++;
        }
        if (kind == 0) return "the last change";
        return CountOf(kind, count, field) + (what == 0 ? " added" : what == 1 ? " changed" : " deleted");
    }

    /// "2 windows", "wall". type only matters for openings.
    public string CountOf(int kind, int n, int type)
    {
        string s = "pipe";
        if (kind == HBSchema.K_LEVEL) s = "storey";
        else if (kind == HBSchema.K_WALL) s = "wall";
        else if (kind == HBSchema.K_OPENING) s = type == HBSchema.OP_WINDOW ? "window" : type == HBSchema.OP_PASSAGE ? "doorway" : "door";
        else if (kind == HBSchema.K_FLOOR) return n == 1 ? "floor" : n + " pieces of floor";
        else if (kind == HBSchema.K_STAIR) return n == 1 ? "stairs" : n + " stairs";
        else if (kind == HBSchema.K_FURNITURE) return n == 1 ? "furniture" : n + " pieces of furniture";
        else if (kind == HBSchema.K_ELECTRICAL) s = "wiring part";
        return n == 1 ? s : n + " " + s + "s";
    }

    // ---------------------------------------------------------------- wiring and pipes, one press each

    const int ROUTE_OPS = 40; // more would freeze everybody for a moment while the rules are checked

    /// Routes the whole house: a bit each frame, then the difference in batches that count as one step.
    public void Route(int what)
    {
        if (!_loaded) { Say("The house is still loading."); return; }
        if (_working != 0) { Say("Still drawing the last one."); return; }
        if (_serviceMemory == null) { _serviceMemory = HBServices.New(); _serviceOps = HBEdit.NewBatch(ROUTE_OPS); }
        _working = what; _routeReady = false; _routeTag = -1;
        if (_routeTable == null || _routeTable.Length != table.Length) _routeTable = new int[table.Length];
        Array.Copy(table, _routeTable, table.Length);
        _routeGroup = NewGroup(what == HBServices.ELECTRIC ? "wiring" : "pipes");
        HBServices.Begin(_routeTable, _serviceMemory, what, 0);
        Say(what == HBServices.ELECTRIC ? "Drawing the wiring..." : "Drawing the pipes...");
        SendCustomEventDelayedFrames(nameof(_RouteStep), 1);
    }

    public void _RouteStep()
    {
        if (_working == 0) return;
        if (_routeReady) { RouteSend(); return; }
        int r = HBServices.Step(_routeTable, _serviceMemory, 300);
        if (r < 0) { _working = 0; Say(HBServices.Text(r)); Debug.Log("HB no: " + HBServices.Text(r)); return; }
        if (r == 1) _routeReady = true;
        SendCustomEventDelayedFrames(nameof(_RouteStep), 1);
    }

    /// Half a wiring is worse than none: takes back what was already sent.
    private void RouteBack(string why)
    {
        _working = 0;
        Say(why);
        Debug.Log("HB no: " + why);
        if (_doneCount == 0 || _doneGroup[_doneCount - 1] != _routeGroup) return;
        _groupName = "it. " + why; // ends the "Undone" line
        _run = _routeGroup;
        SendCustomEventDelayedFrames(nameof(_UndoMore), 1);
    }

    private void RouteSend()
    {
        // one batch at a time, each after the answer to the one before
        if (_routeTag >= 0)
        {
            int code = Answer(_routeTag);
            if (code == -1 && Time.time - _openSince < 5f) { SendCustomEventDelayedFrames(nameof(_RouteStep), 2); return; }
            if (code != HBRules.OK) { RouteBack(code == -1 ? "No answer from the host. Try again." : "The house changed meanwhile. Press again."); return; }
        }
        _serviceOps[0] = 0;
        if (HBServices.NextBatch(_serviceMemory, _serviceOps) == 0)
        {
            routed |= _working; outdated &= ~_working;
            _working = 0;
            Say(HBServices.Summary(_serviceMemory));
            Debug.Log("HB done " + _groupName + ": " + HBServices.Summary(_serviceMemory));
            hand.HouseChanged();
            return;
        }
        _routeTag = SubmitGroup(_serviceOps, _routeGroup);
        if (_routeTag < 0) { RouteBack("That did not work. Try again."); return; }
        SendCustomEventDelayedFrames(nameof(_RouteStep), 2);
    }

    // ---------------------------------------------------------------- saving

    public override void OnPlayerRestored(VRCPlayerApi player) { if (player.isLocal) _restored = true; }

    const int SLOTS = 3;
    private string Slot(int i) { return "house" + (i + 1); }

    /// bit n: slot n holds a house
    public int SlotsFull()
    {
        int bits = 0;
        byte[] b;
        for (int i = 0; _restored && i < SLOTS; i++)
            if (PlayerData.TryGetBytes(Networking.LocalPlayer, Slot(i), out b) && b != null && b.Length > 0) bits |= 1 << i;
        return bits;
    }

    public void Save(int slot)
    {
        if (!_restored || !_loaded) { Say("Saves are not ready yet."); return; }
        PlayerData.SetBytes(Slot(slot), HBPack.Pack(table));
        Say("Saved. It follows your account to any headset or PC.");
    }

    public void LoadSaved(int slot)
    {
        if (!_restored) { Say("Saves are not ready yet."); return; }
        byte[] b;
        if (!PlayerData.TryGetBytes(Networking.LocalPlayer, Slot(slot), out b) || b == null || b.Length == 0) { Say("Nothing saved there."); return; }
        SendHouse(b);
    }

#if VRC_ENABLE_PLAYER_PERSISTENCE // the SDK defines this only after its first successful load, so a fresh project must compile without it
    public override void OnPlayerDataStorageExceeded(VRCPlayerApi player) { if (player.isLocal) Say("Your saves are full; this one was not kept."); }
#endif

    // ---------------------------------------------------------------- in and out as text

    /// PC only: the lines land in the VRChat log, and `hb unpack output_log.txt house.json` reads them.
    public void _WriteLog()
    {
        if (_logLine > 0) return;
        _log = HBPack.Pack(table);
        _logLine = 1;
        _LogNext();
    }

    public void _LogNext()
    {
        int lines = (_log.Length + LOG_BYTES - 1) / LOG_BYTES;
        int from = (_logLine - 1) * LOG_BYTES;
        Debug.Log("HOUSE " + _logLine + "/" + lines + " " + HBPack.ToText(_log, from, Mathf.Min(LOG_BYTES, _log.Length - from)));
        _logLine++;
        if (_logLine > lines) { _logLine = 0; Say("Written to the VRChat log on this PC."); return; }
        SendCustomEventDelayedFrames(nameof(_LogNext), 2);
    }

    /// Puts the code in the text field, where a desktop player can select and copy it.
    public void _ShowCode()
    {
        byte[] b = HBPack.Pack(table);
        codeField.text = HBPack.ToText(b, 0, b.Length);
        Say("Select the code and copy it.");
    }

    public void _LoadCode() { TakeCode(codeField.text); }
    public void _LoadUrl() { VRCStringDownloader.LoadUrl(urlField.GetUrl(), (IUdonEventReceiver)this); Say("Fetching..."); }
    public override void OnStringLoadSuccess(IVRCStringDownload result) { TakeCode(result.Result); }
    public override void OnStringLoadError(IVRCStringDownload result) { Say("Could not fetch it: " + result.Error); }

    private void TakeCode(string code)
    {
        if (code.Length > 24000) { Say("That is not a house code."); return; }
        byte[] b = HBPack.FromText(code);
        if (HBPack.Check(b) != HBPack.OK) { Say("That is not a complete house code."); return; }
        SendHouse(b);
    }

    // ---------------------------------------------------------------- telling the others

    public void Say(string text) { if (hand != null) hand.Say(text); }

    private void Changed()
    {
        if (table[HBSchema.BASELINE] != _historyOf)
        {
            // another house, or another referee: ids may mean something else now, so old undo steps are off
            _historyOf = table[HBSchema.BASELINE];
            _doneCount = 0; _undoneCount = 0; _waitingFor = -1; _openEdit = -1; _run = 0;
            routed = 0; outdated = 0;
        }
        int o = HBStore.Find(table, level);
        if (o < 0 || table[o + HBSchema.KIND] != HBSchema.K_LEVEL) level = HBGeom.LowestLevel(table);
        view.Show(table);
        flow.Show(table, level);
        hand.HouseChanged();
    }

    public void SetLevel(int id)
    {
        level = id;
        view.Show(table);
        flow.Show(table, level);
        hand.HouseChanged();
    }
}
