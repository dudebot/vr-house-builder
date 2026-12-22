namespace HouseBuilder;

public record Member(int Panel, int Role, int X, int Z, int Len, bool Lying, int Face, int Depth, int Opening, int Plies)
{
    int Wide => Lying && Role == HBFrame.R_HEADER ? Face : Depth;
    /// The board to buy, and what to do to it when no board has that width.
    public string Lumber => "2x" + Wide switch { <= 89 => "4", <= 140 => "6", <= 184 => "8", <= 235 => "10", _ => "12" };
    public string Rip => Wide is 89 or 140 or 184 or 235 or 286 ? "" : $"rip to {Wide} mm";
    public string Role_ => HBFrame.RoleName(Role);
}
public class Panel { public string Name; public int Wall, Index, From, To, Height, Depth; public List<Member> Members = new(); public int Length => To - From; }
public class FramedWall { public int Id, Offset, Level, Problem; public string Name; public List<Panel> Panels = new(); }

/// The kernel's member list as objects, with panel names such as L1-W03-B.
public static class Framing
{
    /// Level records from the ground up. L1 is the lowest in every file, whatever order they were drawn in.
    public static List<int> Levels(int[] t) => Enumerable.Range(0, HBStore.Count(t)).Select(HBStore.At).Where(o => t[o + HBSchema.KIND] == HBSchema.K_LEVEL).OrderBy(o => t[o + HBSchema.LV_ELEV]).ToList();

    public static List<FramedWall> All(int[] t)
    {
        var res = new List<FramedWall>(); var m = new int[HBFrame.MSTRIDE * 1000]; var info = new int[HBFrame.INFO];
        int lv = 0;
        foreach (int l in Levels(t))
        {
            lv++; int w = 0;
            for (int j = 0; j < HBStore.Count(t); j++)
            {
                int o = HBStore.At(j); if (t[o + HBSchema.KIND] != HBSchema.K_WALL || t[o + HBSchema.LEVEL] != t[l]) continue;
                w++;
                int n = HBFrame.FrameWall(t, o, m, info);
                if (n * HBFrame.MSTRIDE >= m.Length) throw new FormatException($"wall {t[o]} has too many members");
                var f = new FramedWall { Id = t[o], Offset = o, Level = t[l], Problem = info[HBFrame.I_PROBLEM], Name = $"L{lv}-W{w:D2}" };
                for (int k = 0; k < info[HBFrame.I_PANELS]; k++) f.Panels.Add(new Panel { Name = $"{f.Name}-{(char)('A' + k)}", Wall = t[o], Index = k, From = info[HBFrame.I_SEAMS + k], To = info[HBFrame.I_SEAMS + k + 1], Height = t[o + HBSchema.W_HEIGHT], Depth = info[HBFrame.I_DEPTH] });
                for (int q = 0; q < n; q++) { int p = q * HBFrame.MSTRIDE; f.Panels[m[p]].Members.Add(new Member(m[p], m[p + 1], m[p + 2], m[p + 3], m[p + 4], m[p + 5] == 1, m[p + 6], m[p + 7], m[p + 8], m[p + 9])); }
                res.Add(f);
            }
        }
        return res;
    }
    public static string ProblemText(int p)
    {
        var s = new List<string>();
        if ((p & HBFrame.P_HEADROOM) != 0) s.Add("no room for the usual header over an opening");
        if ((p & HBFrame.P_ANGLE) != 0) s.Add("meets another wall at an angle: bevel on site");
        if ((p & HBFrame.P_CROWDED) != 0) s.Add("opening too close to a panel end for king and jack studs");
        if ((p & HBFrame.P_LONG) != 0) s.Add("panel longer than the transport limit");
        if ((p & HBFrame.P_SHIM) != 0) s.Add("thin gap between header and top plate: shim it");
        return string.Join("; ", s);
    }
    /// 12'-3 1/2" to the nearest sixteenth.
    public static string Feet(double mm)
    {
        int s = (int)Math.Round(Math.Abs(mm) / 25.4 * 16), ft = s / 192, r = s % 192, inch = r / 16, fr = r % 16;
        int d = 16; while (fr > 0 && fr % 2 == 0) { fr /= 2; d /= 2; }
        return (mm < 0 ? "-" : "") + (ft > 0 ? ft + "'-" : "") + inch + (fr > 0 ? $" {fr}/{d}" : "") + "\"";
    }
}
