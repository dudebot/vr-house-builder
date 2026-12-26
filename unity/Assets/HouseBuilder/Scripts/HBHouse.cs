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
    const int LOG_LINE = 900;         // characters of the house code in one line of the log
    const float PUBLISH_AFTER = 1.5f;

    public HBView view;
    public HBFlowView flow;
    public HBHand hand;
    [TextArea] public string sampleCode;
    public VRCUrlInputField urlField;
    public TMPro.TMP_InputField codeField;

    [UdonSynced] private byte[] _snapshot = new byte[0];
    [NonSerialized] public bool locked;        // only the referee may change the house. The newest word this player has heard:
    private int _lockNo;                       // every change of the lock has a higher number than the last
    [UdonSynced] private bool _lockedSynced;
    [UdonSynced] private int _lockNoSynced;
    [UdonSynced] private bool _fresh;          // nobody has changed the sample house yet: the referee's word
    private bool _touched;                     // ... but this player has seen a change since, and a late snapshot must not say otherwise
    [NonSerialized] public bool untouched;     // both together: starting empty costs nobody anything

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
    private string _routeSaid = "";         // what the pipes lack, while the wiring is drawn
    private int _routeChanges;
    private bool _routeReady, _rolling;      // _rolling: half a wiring is being taken back
    private int _routeBase;                  // the house this press belongs to
    [NonSerialized] public int routed, outdated; // bits: 1 wiring, 2 pipes: drawn by this player's press, and no longer up to date
    private string _log = "";
    private int _wanted, _routeWhat;         // services as in HBSchema.WANTS: to draw for a house that came without its lines; and what this press draws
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
        if (HBCode.Read(sampleCode, table) != HBPack.OK) _Blank();
        HBSync.NewBaseline(table, 0);
        Want();
        _loaded = true;
        _fresh = !_touched;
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
        // an edit in between would split the one step that wiring and pipes are
        if ((_working != 0 && group != _routeGroup) || (_rolling && _run != 0 && Time.time - _waitingSince < 4f)) { Say("Wiring first, a moment."); return -1; }
        // the referee's own edit was worked out on the very table it is checked against
        int[] expect = Networking.IsOwner(gameObject) ? new int[1] : HBEdit.Expect(table, ops);
        if (group == 0 && routed != 0) outdated |= routed;
        return Send(HBEdit.ToBytes(ops), expect[0] > 0 ? HBEdit.ToBytes(expect) : new byte[0], 0, group);
    }

    public int NewGroup(string name) { _groups++; _groupName = name; return _groups; }

    /// What became of an edit: -1 no answer yet, else a HBRules code.
    public int Answer(int tag) { return tag < 0 ? HBRules.BUSY : _answers[(tag >> 2) & (TAGS - 1)]; }

    const int LOCKED = 900; // beside the kernel's codes (HBRules)

    private string OnlyOne() { return "Only " + Networking.GetOwner(gameObject).displayName + " builds here now."; }

    /// Says so and returns true when this player may not change the house. The referee checks again.
    private bool Shut()
    {
        if (!locked || Networking.IsOwner(gameObject)) return false;
        Say(OnlyOne());
        return true;
    }

    /// Who may build: everyone, or only the referee. It outlives the referee: the next one holds it then.
    public void SetLock(bool on)
    {
        if (!Networking.IsOwner(gameObject)) { Say("Only " + Networking.GetOwner(gameObject).displayName + " can change that."); return; }
        if (_taking || !_loaded) { Say("One moment, try again."); return; }
        locked = on; _lockNo++;
        SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(LockNews), locked, _lockNo); // ahead of the snapshot, which may never leave if this player does
        if (on && _offered.Length > 0) CloseOffer(4);
        Say(on ? "Only you build here now." : "Everyone may build.");
        hand.HouseChanged();
        Publish();
    }

    /// The lock as the referee set it; or, just after a referee has left, as any of the others remembers it.
    [NetworkCallable(10)]
    public void LockNews(bool on, int number)
    {
        VRCPlayerApi from = NetworkCalling.CallingPlayer;
        if (!Utilities.IsValid(from) || (!from.IsOwner(gameObject) && !(_taking && Networking.IsOwner(gameObject)))) return;
        TakeLock(on, number);
    }

    private void TakeLock(bool on, int number)
    {
        if (number <= _lockNo) return;
        _lockNo = number;
        if (locked == on) return;
        locked = on;
        hand.HouseChanged();
    }

    // mode: 0 edit, 1 undo, 2 redo
    private int Send(byte[] edit, byte[] expect, int mode, int group)
    {
        if (!_loaded) { Say("The house is still loading."); return -1; }
        if (!(_rolling && mode == 1) && Shut()) return -1;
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
        if (!Utilities.IsValid(from)) { if (locked) return; from = Networking.LocalPlayer; } // a sender who has left is nobody
        int[] result = new int[1];
        byte[] final = null;
        if (_taking) result[0] = HBRules.BUSY;
        else if (locked && !from.isLocal && !TakesBack(from.playerId, edit, tag)) result[0] = LOCKED;
        else if (baseline != table[HBSchema.BASELINE]) result[0] = HBRules.OTHER_HOUSE; // meant for a house that is gone
        else final = HBSync.Accept(table, edit, expect, result, _undoBuffer());
        if (final == null)
        {
            SendCustomNetworkEvent(NetworkEventTarget.All, nameof(Refused), from.playerId, tag, result[0]);
            return;
        }
        Touch();
        if (!locked && (tag & 3) == 0 && Drawn(final)) Drew(from.playerId);
        if (from.isLocal) Remember(final, HBEdit.ToBytes(_lastUndo), tag);
        SendCustomNetworkEvent(NetworkEventTarget.Others, nameof(Applied), table[HBSchema.BASELINE], table[HBSchema.REVISION], final, from.playerId, tag);
        Changed();
        PublishSoon();
    }

    // The lock may fall in the middle of somebody's wiring. The half that was accepted before must be able to go again.
    const int DRAWERS = 8;
    private int[] _drawers = new int[DRAWERS];
    private float[] _drawnAt = new float[DRAWERS];

    private bool TakesBack(int player, byte[] edit, int tag)
    {
        if ((tag & 3) != 1) return false;
        for (int i = 0; i < DRAWERS; i++) if (_drawers[i] == player && Time.time - _drawnAt[i] < 15f) return Drawn(edit);
        return false;
    }

    private void Drew(int player)
    {
        int at = 0; // the player's own place, else the one unused for longest
        for (int i = 0; i < DRAWERS; i++) { if (_drawers[i] == player) { at = i; break; } if (_drawnAt[i] < _drawnAt[at]) at = i; }
        _drawers[at] = player; _drawnAt[at] = Time.time;
    }

    /// Is every record of this edit one that HBServices drew, before or after it?
    private bool Drawn(byte[] edit)
    {
        int[] ops = HBEdit.FromBytes(edit);
        if (ops[0] < 1) return false;
        for (int i = 0; i < ops[0]; i++)
        {
            int p = HBEdit.OpAt(i);
            if (ops[p] == HBEdit.OP_PUT)
            {
                int k = ops[p + 1 + HBSchema.KIND];
                if ((k != HBSchema.K_ELECTRICAL && k != HBSchema.K_PLUMBING && k != HBSchema.K_FURNITURE) || ops[p + 1 + HBSchema.R_AUTO] != 1) return false;
            }
            else if (ops[p] == HBEdit.OP_DELETE)
            {
                int o = HBStore.Find(table, ops[p + 1]);
                if (o < 0) continue;
                int k = table[o + HBSchema.KIND];
                if ((k != HBSchema.K_ELECTRICAL && k != HBSchema.K_PLUMBING && k != HBSchema.K_FURNITURE) || table[o + HBSchema.R_AUTO] != 1) return false;
            }
            else if (ops[p + 1 + HBSchema.F] != table[HBSchema.GRID_KIND] || ops[p + 2 + HBSchema.F] != table[HBSchema.GRID_SIZE] || ops[p + 3 + HBSchema.F] != table[HBSchema.NORTH]) return false; // only what is wanted
        }
        return true;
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
        Touch();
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
        Say(mode == 0 || code == LOCKED ? Reason(code) : (mode == 1 ? "Can't undo: " : "Can't redo: ") + (code == HBRules.STALE ? "someone changed it since." : Reason(code)));
    }

    /// Why something was refused, for a player. Codes no player can cause leave a line in the log: they are bugs.
    public string Reason(int code)
    {
        if (code == LOCKED) return OnlyOne();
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
        _lockedSynced = locked; _lockNoSynced = _lockNo;
        RequestSerialization();
    }

    public override void OnPostSerialization(SerializationResult result)
    {
        if (!result.success) PublishSoon();
    }

    public override void OnDeserialization()
    {
        TakeLock(_lockedSynced, _lockNoSynced);
        if (table == null || _snapshot.Length == 0) return; // before Start; _snapshot is read again later
        int what = HBSync.Snapshot(table, _snapshot, !_loaded);
        if (what == HBSync.APPLIED) { _loaded = true; _lost = false; Changed(); }
        else if (what == HBSync.NEED_SNAPSHOT) AskAgain();
        if (untouched != (_fresh && !_touched)) { untouched = _fresh && !_touched; hand.HouseChanged(); }
    }

    private void Touch() { _touched = true; _fresh = false; }

    /// Nobody may grab the referee's whistle; it only moves when the referee leaves.
    public override bool OnOwnershipRequest(VRCPlayerApi requester, VRCPlayerApi newOwner) { return false; }

    /// The referee left. The new one may have missed the last edits, or not have the house at all yet, so for
    /// a moment everybody else sends what they hold; then it starts a new baseline from the furthest copy.
    public override void OnOwnershipTransferred(VRCPlayerApi player)
    {
        if (!Utilities.IsValid(player) || table == null) return;
        hand.HouseChanged(); // another player is the referee now
        if (!player.isLocal) { if (_loaded) SendCustomEventDelayedSeconds(nameof(_PassOn), 0.5f); return; } // let the new one notice first
        if (_snapshot.Length > 0 && HBSync.Snapshot(table, _snapshot, !_loaded) == HBSync.APPLIED) _loaded = true;
        _taking = true;
        SendCustomEventDelayedSeconds(nameof(_TakeOver), 2f);
    }

    public void _PassOn()
    {
        SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(LockNews), locked, _lockNo);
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
        Touch(); // further along than this copy: somebody did something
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
        Want(); // the last referee may have left before they were drawn
        Changed();
        Publish();
    }

    // ---------------------------------------------------------------- whole houses

    // Replacing the house replaces everyone's work, so only the referee can do it: the player who has been
    // here longest. Anyone else asks, and the referee presses Allow.
    private void SendHouse(byte[] packed)
    {
        if (Networking.IsOwner(gameObject)) { Replace(packed); return; }
        if (Shut()) return;
        if (packed.Length > MAX_EVENT) { Say("That house is too big to hand over. Load it as the first player in the instance."); return; }
        SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(OfferHouse), packed);
        Say("Asked " + Networking.GetOwner(gameObject).displayName + " to allow it.");
    }

    [NetworkCallable(20)] // counted per kilobyte, and a house is several
    public void OfferHouse(byte[] packed)
    {
        VRCPlayerApi from = NetworkCalling.CallingPlayer;
        if (!Networking.IsOwner(gameObject) || !Utilities.IsValid(from) || HBPack.Check(packed) != HBPack.OK) return;
        if (locked) { SendCustomNetworkEvent(NetworkEventTarget.All, nameof(OfferClosed), from.playerId, 4); return; }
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

    /// how: 0 allowed, 1 refused or no answer, 2 somebody else is asking already, 3 no longer untouched, 4 locked
    [NetworkCallable(10)]
    public void OfferClosed(int playerId, int how)
    {
        VRCPlayerApi from = NetworkCalling.CallingPlayer;
        if (Utilities.IsValid(from) && !from.IsOwner(gameObject)) return;
        if (playerId != Networking.LocalPlayer.playerId) return;
        Say(how == 0 ? "Allowed. Here it comes." : how == 1 ? "Not allowed this time." : how == 4 ? OnlyOne() : how == 2 ? "Someone else is asking. Try again soon." : "Someone has started building already.");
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
        Touch();
        table[HBSchema.REVISION] = 1;
        table[HBSchema.BASELINE] = baseline;
        HBSync.NewBaseline(table, baseline);
        Want();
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

    public void _LoadSample() { TakeCode(sampleCode); }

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

    /// The empty plot for a world nobody has built in yet. It asks nobody, so the referee looks again at the very
    /// moment it happens: an edit that came first wins.
    public void StartEmpty() { if (!Shut()) SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(WantEmpty)); }

    [NetworkCallable(5)]
    public void WantEmpty()
    {
        VRCPlayerApi from = NetworkCalling.CallingPlayer;
        if (!Utilities.IsValid(from) || !Networking.IsOwner(gameObject)) return;
        if (locked && !from.isLocal) { SendCustomNetworkEvent(NetworkEventTarget.All, nameof(OfferClosed), from.playerId, 4); return; }
        if (_taking || !_loaded || !_fresh || _touched) { SendCustomNetworkEvent(NetworkEventTarget.All, nameof(OfferClosed), from.playerId, 3); return; }
        Replace(Empty());
    }

    public void _NewPlot() { SendHouse(Empty()); }

    private byte[] Empty()
    {
        int[] keep = table;
        table = HBStore.Create(CAPACITY, HBGrid.SQUARE, 100);
        _Blank();
        byte[] empty = HBPack.Pack(table);
        table = keep;
        return empty;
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
        _run = 0; _rolling = false;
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

    // ---------------------------------------------------------------- pipes and wiring, one press for both

    const int ROUTE_OPS = 40; // more would freeze everybody for a moment while the rules are checked

    /// Routes the pipes and then the wiring of the whole house: a bit each frame, then the differences in batches
    /// that all count as one step.
    public void Route()
    {
        if (!_loaded) { Say("The house is still loading."); return; }
        if (Shut()) return;
        if (_working != 0) { Say("Still drawing the last one."); return; }
        RouteStart(3);
    }

    /// A house code leaves out what HBServices drew and only says that it is wanted. The referee draws it again, once.
    private void Want()
    {
        _wanted = HBCode.Missing(table);
        if (_wanted != 0) SendCustomEventDelayedFrames(nameof(_DrawWanted), 5); // a step of an older press may still be on its way
    }

    public void _DrawWanted()
    {
        int what = _wanted;
        _wanted = 0;
        if (what == 0 || !_loaded || _taking || _working != 0 || !Networking.IsOwner(gameObject)) return;
        // Taken back and asked for again as the first part of the step, so that its undo ends without. The taking back
        // itself is no step of the player's.
        if (Answer(SetWants(HBCode.Wants(table) - what, 0)) == HBRules.OK && _doneCount > 0) _doneCount--;
        RouteStart(what);
        SetWants(table[HBSchema.WANTS] | what, _routeGroup);
    }

    private int SetWants(int bits, int group)
    {
        int[] ops = HBEdit.NewBatch(1);
        HBEdit.AddHeader(ops, table[HBSchema.GRID_KIND], table[HBSchema.GRID_SIZE], table[HBSchema.NORTH], bits);
        return SubmitGroup(ops, group);
    }

    private void RouteStart(int what)
    {
        _routeWhat = what; _routeGood = false;
        if (_serviceMemory == null) { _serviceMemory = HBServices.New(); _serviceOps = HBEdit.NewBatch(ROUTE_OPS); }
        _routeGroup = NewGroup("wiring and pipes"); _routeSaid = ""; _routeChanges = 0; _rolling = false; _routeBase = table[HBSchema.BASELINE];
        Say(what == 3 ? "Drawing pipes and wiring..." : what == 1 ? "Drawing pipes..." : "Drawing wiring...");
        RoutePart((what & 1) != 0 ? HBServices.PLUMBING : HBServices.ELECTRIC);
    }

    private void RoutePart(int what)
    {
        _working = what; _routeReady = false; _routeTag = -1;
        if (_routeTable == null || _routeTable.Length != table.Length) _routeTable = new int[table.Length];
        Array.Copy(table, _routeTable, table.Length);
        HBServices.Begin(_routeTable, _serviceMemory, what, 0);
        SendCustomEventDelayedFrames(nameof(_RouteStep), 1);
    }

    public void _RouteStep()
    {
        if (_working == 0) return;
        if (table[HBSchema.BASELINE] != _routeBase) { _working = 0; Say("The house was just replaced."); return; }
        if (_routeReady) { RouteSend(); return; }
        int r = HBServices.Step(_routeTable, _serviceMemory, 300);
        if (r < 0) { RouteDone(HBServices.Text(r), false); return; }
        if (r == 1) _routeReady = true;
        SendCustomEventDelayedFrames(nameof(_RouteStep), 1);
    }

    /// Half a wiring is worse than none: takes back what was already sent.
    private void RouteBack(string why)
    {
        _working = 0; outdated |= routed;
        Say(why);
        Debug.Log("HB no: " + why);
        if (_doneCount == 0 || _doneGroup[_doneCount - 1] != _routeGroup) return;
        _groupName = "it. " + why; // ends the "Undone" line
        _run = _routeGroup; _rolling = true;
        SendCustomEventDelayedFrames(nameof(_UndoMore), 1);
    }

    private void RouteSend()
    {
        // one batch at a time, each after the answer to the one before
        if (_routeTag >= 0)
        {
            int code = Answer(_routeTag);
            if (code == -1 && Time.time - _openSince < 5f) { SendCustomEventDelayedFrames(nameof(_RouteStep), 2); return; }
            if (code != HBRules.OK) { RouteBack(code == LOCKED ? OnlyOne() : code == -1 ? "No answer from the host. Try again." : "The house changed meanwhile. Press again."); return; }
        }
        int bit = _working == HBServices.PLUMBING ? 1 : 2;
        if ((table[HBSchema.WANTS] & bit) == 0)
        {
            _routeTag = SetWants(table[HBSchema.WANTS] | bit, _routeGroup); // the house has it from now on
            if (_routeTag < 0) { RouteBack("That did not work. Try again."); return; }
            SendCustomEventDelayedFrames(nameof(_RouteStep), 2);
            return;
        }
        _serviceOps[0] = 0;
        if (HBServices.NextBatch(_serviceMemory, _serviceOps) == 0)
        {
            _routeChanges += HBServices.Changes(_serviceMemory);
            Debug.Log("HB done " + HBServices.Summary(_serviceMemory));
            int loose = HBServices.Loose(_serviceMemory);
            RouteDone(loose == 0 ? "" : loose + (_working == HBServices.PLUMBING ? " could not be reached" : " could not be wired"), true);
            return;
        }
        _routeTag = SubmitGroup(_serviceOps, _routeGroup);
        if (_routeTag < 0) { RouteBack("That did not work. Try again."); return; }
        SendCustomEventDelayedFrames(nameof(_RouteStep), 2);
    }

    /// One of the two is finished. A house without anything that needs water still gets its wiring, and the other way round.
    private bool _routeGood;
    private void RouteDone(string said, bool good)
    {
        bool pipes = _working == HBServices.PLUMBING;
        if (good) { routed |= _working; outdated &= ~_working; } else Debug.Log("HB no: " + (pipes ? "pipes: " : "wiring: ") + said);
        if (pipes)
        {
            _routeSaid = said; _routeGood = good;
            if ((_routeWhat & 2) != 0) { RoutePart(HBServices.ELECTRIC); return; }
        }
        bool wires = !pipes && good;
        _working = 0;
        string s = !wires && !_routeGood ? "" : wires && _routeGood ? "Pipes and wiring drawn. " : wires ? "Wiring drawn. " : "Pipes drawn. ";
        if (wires && _routeGood && _routeChanges == 0) s = "Pipes and wiring are up to date. ";
        if (_routeSaid.Length > 0) s += "Pipes: " + _routeSaid + ". ";
        if (!pipes && said.Length > 0) s += "Wiring: " + said + ". ";
        Say(s + "Only a picture for learning.");
        hand.HouseChanged();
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
        _log = HBCode.Write(table, 1);
        _logLine = 1;
        _LogNext();
    }

    public void _LogNext()
    {
        int lines = (_log.Length + LOG_LINE - 1) / LOG_LINE;
        int from = (_logLine - 1) * LOG_LINE;
        Debug.Log("HOUSE " + _logLine + "/" + lines + " " + _log.Substring(from, Mathf.Min(LOG_LINE, _log.Length - from)));
        _logLine++;
        if (_logLine > lines) { _logLine = 0; Say("Written to the VRChat log on this PC."); return; }
        SendCustomEventDelayedFrames(nameof(_LogNext), 2);
    }

    /// Puts the code in the text field, where a desktop player can select and copy it.
    public void _ShowCode()
    {
        codeField.text = HBCode.Write(table, 0);
        Say("Select the code and copy it.");
    }

    public void _LoadCode() { TakeCode(codeField.text); }
    // A download may take long. What was built, or who became the referee, since the press must not be overrun by it.
    private int _urlBase, _urlRevision;
    private bool _urlOwner;
    private bool _fetching;                    // one at a time, or the second would vouch for the first
    private string _late = "", _urlOf = "";    // what came late, and the address it came from
    private float _lateAt;

    public void _LoadUrl()
    {
        if (_fetching) { Say("Still fetching the last one."); return; }
        VRCUrl url = urlField.GetUrl();
        string of = Utilities.IsValid(url) ? url.Get() : "";
        if (_late.Length > 0 && Time.time - _lateAt < 20f && of == _urlOf) { string code = _late; _late = ""; TakeCode(code); return; }
        _late = ""; _urlOf = of; _fetching = true;
        _urlBase = table[HBSchema.BASELINE]; _urlRevision = table[HBSchema.REVISION]; _urlOwner = Networking.IsOwner(gameObject);
        VRCStringDownloader.LoadUrl(url, (IUdonEventReceiver)this);
        Say("Fetching...");
    }

    public override void OnStringLoadSuccess(IVRCStringDownload result)
    {
        _fetching = false;
        if (_urlBase == table[HBSchema.BASELINE] && _urlRevision == table[HBSchema.REVISION] && _urlOwner == Networking.IsOwner(gameObject)) { TakeCode(result.Result); return; }
        _late = result.Result; _lateAt = Time.time;
        Say("The house changed meanwhile. Press Load address again to replace it.");
    }

    public override void OnStringLoadError(IVRCStringDownload result) { _fetching = false; Say("Could not fetch it: " + result.Error); }

    private void TakeCode(string code)
    {
        if (code.Length > 24000) { Say("That is not a house code."); return; }
        int[] t = new int[table.Length];
        int wrong = HBCode.Read(code, t);
        if (wrong != HBPack.OK) { Say(wrong == HBPack.TOO_BIG ? "That house has too many parts for this world." : wrong == HBPack.BAD_VERSION ? "That code is from a newer house builder." : "That is not a complete house code."); return; }
        SendHouse(HBPack.Pack(t));
    }

    // ---------------------------------------------------------------- telling the others

    public void Say(string text) { if (hand != null) hand.Say(text); }

    private void Changed()
    {
        untouched = _fresh && !_touched;
        if (table[HBSchema.BASELINE] != _historyOf)
        {
            // another house, or another referee: ids may mean something else now, so old undo steps are off
            _historyOf = table[HBSchema.BASELINE];
            _doneCount = 0; _undoneCount = 0; _waitingFor = -1; _openEdit = -1; _run = 0;
            routed = 0; outdated = 0; _working = 0; _routeTag = -1; _rolling = false;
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
