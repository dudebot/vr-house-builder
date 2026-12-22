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
    public int[] job, found;
    public double[] tmp;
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
    public void DoAdviceBegin() { HBAdvice.Begin(level, job); }
    public void DoAdvice() { code = HBAdvice.Step(table, m, f, pull, job, tmp, found) ? 1 : 0; }
    public void DoPaintRuns() { HBAdvice.PaintRuns(job, found, m, cls, right, up, speed); }
    public void DoBegin() { HBFlow.Begin(table, level, m, phi); }
    public void DoStep() { phase = HBFlow.Step(table, m, f, cls, right, up, fix, pull, phi, speed, list, budget); }
    public void DoSnap() { int[] p = new int[2]; HBGrid.SnapEnd(1, 500, 0, 0, 1700.0, 2900.0, p); code = p[0]; count = p[1]; }
    public void DoTools()
    {
        int[] xy = new int[2]; double[] s = new double[1];
        HBTools.SnapPoint(table, level, budget, count, 300, xy); list[0] = xy[0]; list[1] = xy[1];
        HBTools.SnapWallEnd(table, level, xy[0], xy[1], budget + 1234, count - 777, 300, xy); list[2] = xy[0]; list[3] = xy[1];
        int w = HBTools.NearestWall(table, level, budget, count, 3000, s);
        list[4] = w; if (w < 0) return;
        list[5] = HBTools.FitOpening(table, w, s[0], 813);
        ops = HBEdit.NewBatch(40); HBTools.MoveWall(table, ops, table[w], 100, -100);
        list[6] = HBTools.EmptyAt(table, level, budget, count);
        int[] st = HBEdit.NewBatch(4); HBTools.AddStair(table, st, level, xy[0], xy[1], budget % 4 * 90); for (int i = 0; i < 27; i++) list[10 + i] = st[i];
        code = ops[0] > 0 ? HBEdit.Apply(table, ops, undo) : -1;
    }
    public void DoAccept() { int[] r = new int[1]; bytes = HBSync.Accept(table, packed, null, r, undo); code = r[0]; }
}
