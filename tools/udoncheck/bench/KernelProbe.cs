using UdonSharp;
using HouseBuilder;

/// Runs the kernel on the Udon VM so tools/udoncheck can compare it with plain .NET and time it.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class KernelProbe : UdonSharpBehaviour
{
    public byte[] packed;
    public int[] table;
    public int level, budget, code, count, phase;
    public int[] ops;
    public int[] undo;
    public byte[] bytes;
    public string text;
    public int[] m; // all arrays are filled in by the checker
    public int[] cls;
    public int[] list;
    public int[] boxes;
    public int[] members;
    public int[] info;
    public double[] f, right, up, fix, pull, phi, speed;
    public int wall;

    public void DoUnpack() { code = HBPack.Unpack(packed, table); }
    public void DoPack() { bytes = HBPack.Pack(table); }
    public void DoText() { text = HBPack.ToText(packed, 0, packed.Length); bytes = HBPack.FromText(text); }
    public void DoApply() { code = HBEdit.Apply(table, ops, undo); }
    public void DoOpsBytes() { bytes = HBEdit.ToBytes(ops); ops = HBEdit.FromBytes(bytes); }
    public void DoAudit() { count = HBRules.Audit(table, list); }
    public void DoBoxes() { count = HBGeom.LevelBoxes(table, 0, boxes); }
    public void DoWallBoxes() { count = HBGeom.RecordBoxes(table, HBStore.Find(table, wall), boxes, 0); }
    public void DoFrame() { count = HBFrame.FrameWall(table, HBStore.Find(table, wall), members, info); }
    public void DoRush() { count = HBAdvice.RushLines(table, level, list); }
    public void DoCommand() { code = HBAdvice.Commanding(table, HBStore.Find(table, wall)); }
    public void DoBegin() { HBFlow.Begin(table, level, m, phi); }
    public void DoStep() { phase = HBFlow.Step(table, m, f, cls, right, up, fix, pull, phi, speed, list, budget); }
    public void DoSnap() { int[] p = new int[2]; HBGrid.SnapEnd(1, 500, 0, 0, 1700.0, 2900.0, p); code = p[0]; count = p[1]; }
    public void DoAccept() { int[] r = new int[1]; bytes = HBSync.Accept(table, packed, null, r); code = r[0]; }
}
