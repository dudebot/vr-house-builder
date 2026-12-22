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
    private byte[] _offered = new byte[0];

    // the last edits heard, in case this client has to help a new referee catch up
    const int RECENT = 24;
    private byte[][] _recent;
    private int[] _recentRevision;
    private int _recentAt;

    // this player's own edits: what was done and how to reverse it
    private byte[][] _done, _back, _undone, _redo;
    private int _doneCount, _undoneCount, _seq, _waitingFor = -1, _historyOf = -1;
    private float _waitingSince;
    private byte[] _log = new byte[0];
    private int _logLine;

    private void Start()
    {
        _done = new byte[HISTORY][]; _back = new byte[HISTORY][]; _undone = new byte[HISTORY][]; _redo = new byte[HISTORY][];
        table = HBStore.Create(CAPACITY, HBGrid.SQUARE, 100);
        _kept = new byte[KEPT][]; _recent = new byte[RECENT][]; _recentRevision = new int[RECENT];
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
        if (_loaded || !Networking.IsOwner(gameObject)) return;
        if (_snapshot.Length > 0) OnDeserialization();
        if (_loaded) return;
        if (HBPack.Unpack(HBPack.FromText(sampleCode), table) != HBPack.OK) _Blank();
        HBSync.NewBaseline(table, 0);
        _loaded = true;
        Changed();
        Publish();
    }

    // ---------------------------------------------------------------- edits

    /// Sends a batch to the referee. mode: 0 edit, 1 undo, 2 redo.
    public void Submit(int[] ops)
    {
        if (!_loaded) { Say("The house is still loading."); return; }
        int[] expect = HBEdit.Expect(table, ops);
        Send(HBEdit.ToBytes(ops), expect[0] > 0 ? HBEdit.ToBytes(expect) : new byte[0], 0);
    }

    private void Send(byte[] edit, byte[] expect, int mode)
    {
        if (!_loaded) { Say("The house is still loading."); return; }
        if (edit.Length + expect.Length > MAX_EVENT) { Say("That change is too big to send."); return; }
        _seq = (_seq + 1) & 65535;
        int tag = _seq * 4 + mode;
        if (mode != 0)
        {
            // one undo or redo at a time: the next one depends on the answer
            if (_waitingFor >= 0 && Time.time - _waitingSince < 4f) return;
            _waitingFor = tag; _waitingSince = Time.time;
        }
        SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(RequestEdit), table[HBSchema.BASELINE], edit, expect, tag);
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
        Heard(table[HBSchema.REVISION], final);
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
            Heard(revision, edit);
            if (playerId == Networking.LocalPlayer.playerId) Remember(edit, HBEdit.ToBytes(_lastUndo), tag);
            Changed();
        }
        else if (what == HBSync.NEED_SNAPSHOT) AskAgain();
    }

    [NetworkCallable(30)]
    public void Refused(int playerId, int tag, int code)
    {
        VRCPlayerApi from = NetworkCalling.CallingPlayer;
        if (Utilities.IsValid(from) && !from.IsOwner(gameObject)) return;
        if (playerId != Networking.LocalPlayer.playerId) return;
        int mode = tag & 3;
        if (mode != 0)
        {
            if (tag != _waitingFor) return;
            _waitingFor = -1;
            if (code == HBRules.STALE && mode == 1 && _doneCount > 0) _doneCount--;
            if (code == HBRules.STALE && mode == 2 && _undoneCount > 0) _undoneCount--;
        }
        Say((mode == 1 ? "Cannot undo: " : mode == 2 ? "Cannot redo: " : "Not placed: ") + HBRules.Text(code) + ".");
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

    /// The referee left. The new one may have missed the last edits, so for a second everybody else passes
    /// on what they heard since the last snapshot; then it starts a new baseline from the most complete copy.
    public override void OnOwnershipTransferred(VRCPlayerApi player)
    {
        if (!Utilities.IsValid(player) || table == null) return;
        if (!player.isLocal) { if (_loaded) SendCustomEventDelayedSeconds(nameof(_PassOn), 0.5f); return; } // let the new one notice first
        if (_snapshot.Length > 0 && HBSync.Snapshot(table, _snapshot, !_loaded) == HBSync.APPLIED) _loaded = true;
        if (!_loaded) { SendCustomEventDelayedSeconds(nameof(_FirstHouse), 1.5f); return; }
        _taking = true;
        SendCustomEventDelayedSeconds(nameof(_TakeOver), 1.5f);
    }

    public void _PassOn()
    {
        // the last snapshot too: it may have reached this client and not the new referee
        if (_snapshot.Length > 0 && _snapshot.Length <= MAX_EVENT) SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(ReminderHouse), _snapshot);
        for (int i = 0; i < RECENT; i++)
        {
            int k = (_recentAt + i) % RECENT; // oldest first
            if (_recent[k] == null) continue;
            SendCustomNetworkEvent(NetworkEventTarget.Owner, nameof(Reminder), table[HBSchema.BASELINE], _recentRevision[k], _recent[k]);
        }
    }

    [NetworkCallable(20)]
    public void ReminderHouse(byte[] packed)
    {
        if (_taking && Networking.IsOwner(gameObject)) HBSync.Snapshot(table, packed, false); // only if it is further along
    }

    [NetworkCallable(100)]
    public void Reminder(int baseline, int revision, byte[] edit)
    {
        if (!_taking || !Networking.IsOwner(gameObject)) return;
        HBSync.Receive(table, baseline, revision, edit, _undoBuffer()); // takes only the very next one
    }

    public void _TakeOver()
    {
        _taking = false;
        if (!Networking.IsOwner(gameObject)) return;
        HBSync.NewBaseline(table, _snapshot.Length >= HBPack.HEAD ? HBPack.BaselineOf(_snapshot) : 0);
        _lost = false;
        Changed();
        Publish();
    }

    private void Heard(int revision, byte[] edit)
    {
        _recent[_recentAt] = edit; _recentRevision[_recentAt] = revision;
        _recentAt = (_recentAt + 1) % RECENT;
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
        _offered = packed;
        Say(from.displayName + " wants to load another house. Press Allow to replace this one.");
    }

    public void _Allow()
    {
        if (!Networking.IsOwner(gameObject)) { Say("Only " + Networking.GetOwner(gameObject).displayName + " can allow that."); return; }
        if (_offered.Length == 0) { Say("Nobody is asking."); return; }
        byte[] b = _offered;
        _offered = new byte[0];
        Replace(b);
    }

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

    private void _Blank()
    {
        int[] ops = HBEdit.NewBatch(2);
        int r = HBEdit.Add(ops, HBEdit.OP_PUT, -1, HBSchema.K_LEVEL, 0);
        ops[r + HBSchema.LV_HEIGHT] = 2440; ops[r + HBSchema.LV_DEPTH] = 300;
        r = HBEdit.Add(ops, HBEdit.OP_PUT, 0, HBSchema.K_FLOOR, -1);
        ops[r + HBSchema.X0] = -5000; ops[r + HBSchema.Y0] = -4000; ops[r + HBSchema.X1] = 5000; ops[r + HBSchema.Y1] = 4000;
        HBEdit.Apply(table, ops, HBEdit.NewBatch(2));
    }

    // ---------------------------------------------------------------- undo

    private void Remember(byte[] ops, byte[] reverse, int tag)
    {
        int mode = tag & 3;
        if (tag == _waitingFor) _waitingFor = -1;
        if (mode == 1)
        {
            if (_doneCount > 0) _doneCount--;
            _undoneCount = Push(_undone, _redo, _undoneCount, ops, reverse);
            return;
        }
        if (mode == 2) { if (_undoneCount > 0) _undoneCount--; }
        else _undoneCount = 0;
        _doneCount = Push(_done, _back, _doneCount, ops, reverse);
    }

    private int Push(byte[][] a, byte[][] b, int n, byte[] ops, byte[] reverse)
    {
        if (n == HISTORY)
        {
            for (int i = 1; i < HISTORY; i++) { a[i - 1] = a[i]; b[i - 1] = b[i]; }
            n--;
        }
        a[n] = ops; b[n] = reverse;
        return n + 1;
    }

    public void _Undo()
    {
        if (_doneCount == 0) { Say("Nothing of yours to undo."); return; }
        Send(_back[_doneCount - 1], _done[_doneCount - 1], 1);
    }

    public void _Redo()
    {
        if (_undoneCount == 0) { Say("Nothing to redo."); return; }
        Send(_redo[_undoneCount - 1], _undone[_undoneCount - 1], 2);
    }

    // ---------------------------------------------------------------- saving

    public override void OnPlayerRestored(VRCPlayerApi player) { if (player.isLocal) _restored = true; }

    public void _Save1() { Save("house1"); }
    public void _Save2() { Save("house2"); }
    public void _Save3() { Save("house3"); }
    public void _Load1() { LoadSaved("house1"); }
    public void _Load2() { LoadSaved("house2"); }
    public void _Load3() { LoadSaved("house3"); }

    private void Save(string key)
    {
        if (!_restored || !_loaded) { Say("Saves are not ready yet."); return; }
        PlayerData.SetBytes(key, HBPack.Pack(table));
        Say("Saved. It follows your account to any headset or PC.");
    }

    private void LoadSaved(string key)
    {
        if (!_restored) { Say("Saves are not ready yet."); return; }
        byte[] b;
        if (!PlayerData.TryGetBytes(Networking.LocalPlayer, key, out b) || b == null || b.Length == 0) { Say("Nothing saved there."); return; }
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
            _doneCount = 0; _undoneCount = 0; _waitingFor = -1;
            for (int i = 0; i < RECENT; i++) _recent[i] = null;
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
