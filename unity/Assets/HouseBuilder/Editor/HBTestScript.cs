using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using HouseBuilder;
using UnityEngine;

/// Plays steps written as text (see docs/WALKTHROUGH.md), counts actions as a player would, and keeps a picture
/// and a caption for each step.
/// An action is one trigger press (a drag counts once), one run of the wheel, one key, one stick flick or one cancel.
/// The headline number is the strict one, where every stroke of a key and every wheel notch counts.
/// Looking and moving are free, and moves are counted on their own.
public class HBTestScript
{
    public class Step { public string Section, Line, Caption, Picture, Problem = ""; public int Actions, Strict, Total; }

    readonly HBTestPlayer _p;
    readonly string _shots;           // folder for pictures, or null for none
    readonly Dictionary<string, string> _controls;
    public readonly List<Step> Steps = new List<Step>();
    public string Problem = "";       // why the run stopped, or empty
    public int Actions, Strict, Moves;
    public string Totals => Strict + " presses, notches and keys; " + Actions + " actions when a run of the wheel or of one key counts once; " + Moves + " moves; " + Sorts;
    readonly Dictionary<string, int> _sorts = new Dictionary<string, int>(); // actions by sort: pulls, drags, keys ...
    public string Sorts => string.Join(", ", _sorts.Select(p => p.Value + " " + p.Key));
    string _section = "";

    public HBTestScript(HBTestPlayer p, string shots, Dictionary<string, string> controls) { _p = p; _shots = shots; _controls = controls; }

    // ---------------------------------------------------------------- reading the document

    /// Lines of all fenced blocks opened with ```KIND or ```KIND NAME.
    public static List<string> Block(string file, string kind, string name = "")
    {
        var lines = new List<string>(); bool fenced = false, wanted = false;
        foreach (string raw in File.ReadAllLines(file))
        {
            string s = raw.Trim();
            if (s.StartsWith("```")) { fenced = !fenced; wanted = fenced && s.Substring(3).Trim() == (kind + " " + name).Trim(); continue; }
            if (wanted && s.Length > 0 && !s.StartsWith("#")) lines.Add(s);
        }
        return lines;
    }

    /// The block ```controls: "delete = look @; key X". @ stands for the spot meant, ; separates steps.
    public static Dictionary<string, string> Controls(string file)
    {
        return Block(file, "controls").Select(l => l.Split(new[] { '#' }, 2)[0].Split(new[] { '=' }, 2)).Where(a => a.Length == 2).ToDictionary(a => a[0].Trim(), a => a[1].Trim());
    }

    // ---------------------------------------------------------------- playing

    static float Num(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }
    static KeyCode KeyOf(string s) { return (KeyCode)Enum.Parse(typeof(KeyCode), s.Length == 1 && char.IsDigit(s[0]) ? "Alpha" + s : s, true); }

    Vector3 Spot(string s)
    {
        float[] n = s.Split(new[] { ' ', '\t', ',' }, StringSplitOptions.RemoveEmptyEntries).Select(Num).ToArray();
        if (n.Length < 2 || n.Length > 3) throw new FormatException("a spot is x y or x y z, not '" + s + "'");
        return _p.Plan(n[0], n[1], n.Length > 2 ? n[2] : 0);
    }
    Vector3[] Path(string s) { return s.Split('>').Select(x => Spot(x.Trim())).ToArray(); }

    /// The part of a line meant for this kind of player, without its comment; empty when it is for the other kind.
    string Mine(string s)
    {
        s = s.Split(new[] { '#' }, 2)[0].Trim();
        if (s.StartsWith("desktop:")) return _p.VR ? "" : s.Substring(8).Trim();
        if (s.StartsWith("vr:")) return _p.VR ? s.Substring(3).Trim() : "";
        return s;
    }

    /// until: stop after this many actions, or 0 to play all.
    public IEnumerator Play(IEnumerable<string> lines, string picture = "step", int until = 0)
    {
        foreach (string line in lines)
        {
            string s = Mine(line);
            if (s.Length == 0) continue;
            string[] half = line.Split(new[] { '#' }, 2);
            if (s.StartsWith("section")) { _section = s.Substring(7).Trim(); continue; }
            var step = new Step { Section = _section, Line = s, Caption = half.Length > 1 ? half[1].Trim() : "" };
            int before = Actions, strict = Strict;
            Texture2D seen = null;
            yield return Do(s, _shots == null ? (Action)null : () => { if (seen == null) seen = _p.Seen(); });
            step.Actions = Actions - before; step.Strict = Strict - strict; step.Total = Strict; step.Problem = Problem;
            if (_shots != null && (step.Actions > 0 || step.Caption.Length > 0 || Problem.Length > 0))
            {
                yield return HBTestPlayer.Seconds(0.3f);
                step.Picture = picture + "-" + (Steps.Count + 1).ToString("000") + ".jpg";
                HBTestPlayer.Save(System.IO.Path.Combine(_shots, step.Picture), seen == null ? _p.Seen() : seen, _p.Above());
            }
            Steps.Add(step);
            if (Problem.Length > 0 || until > 0 && Actions >= until) yield break;
        }
    }

    /// One control by name, aimed at a spot such as "2 0 1".
    public IEnumerator Use(string control, string at = "")
    {
        if (!_controls.TryGetValue(control, out string all)) { Problem = "no control called '" + control + "' is described"; yield break; }
        foreach (string part in all.Split(';'))
        {
            string s = Mine(part);
            if (s.Length == 0) continue;
            yield return Do(s.Replace("@", at), null);
            if (Problem.Length > 0) yield break;
        }
    }

    static string SortOf(string verb, string rest)
    {
        if (verb == "key" || verb == "keys") rest = rest.Split(' ')[0];
        if (verb == "key" || verb == "keys") return rest == "Q" || rest == "E" ? "kind changes" : rest.StartsWith("Alpha") || rest.Length == 1 && char.IsDigit(rest[0]) ? "tool keys" : "other keys";
        return verb == "pull" || verb == "pulls" ? "presses" : verb == "drag" ? "drags" : verb == "scroll" || verb == "roll" ? "wheel runs" : verb;
    }

    /// before: runs while the trigger is still down, when the ghost shows what is coming.
    IEnumerator Do(string s, Action before)
    {
        string[] w = s.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
        string rest = w.Length > 1 ? w[1].Trim() : "";
        IEnumerator act = null; int had = Actions; _p.OffAim = "";
        try { act = Act(w[0], rest, before); }
        catch (Exception e) { Problem = "cannot read '" + s + "': " + e.Message; }
        if (act == null) { if (Problem.Length == 0) Problem = "unknown step '" + s + "'"; yield break; }
        if (w[0] != "keys" && w[0] != "scroll") Strict += Actions - had;
        if (Actions > had && w[0] != "do") { string sort = SortOf(w[0], rest); _sorts.TryGetValue(sort, out int n); _sorts[sort] = n + Actions - had; }
        yield return act;
        if (_p.OffAim.Length > 0 && Problem.Length == 0) Problem = _p.OffAim;
        yield return HBTestPlayer.Seconds(0.12f);
    }

    IEnumerator Act(string verb, string rest, Action before)
    {
        if (_p.VR && (verb == "key" || verb == "keys" || verb == "scroll" || verb == "roll" || verb == "hold" || verb == "letgo"))
        {
            Problem = "'" + verb + " " + rest + "' in VR: a VR player has no keyboard and no wheel; the document needs a vr: line here";
            return HBTestPlayer.Frames(1);
        }
        switch (verb)
        {
            case "stand": { Vector3 to = Spot(rest); Moves++; return _p.Stand(to); }
            case "walk": { Vector3 to = Spot(rest); Moves++; return Walk(rest, to); }
            case "look": return _p.Aim(Spot(rest));
            case "pull": { Vector3 at = Spot(rest); Actions++; return PullShown(at, before); }
            case "pulls": { Vector3[] all = Path(rest); Actions += all.Length; return Each(all); } // a press at each spot
            case "drag":
            {
                Vector3[] path = Path(rest);
                if (path.Length < 2) throw new FormatException("a drag needs two spots with > between them");
                Actions++;
                return _p.Drag(path, before);
            }
            case "scroll": { int n = int.Parse(rest); Actions++; Strict += Math.Abs(n); return _p.Scroll(n); }
            case "roll": { string[] a = rest.Split(' '); Actions++; return _p.Roll(Num(a[0]), int.Parse(a[1])); } // each step, how many
            case "key": { KeyCode k = KeyOf(rest); Actions++; return _p.Key(k); }
            case "keys": { string[] a = rest.Split(' '); KeyCode k = KeyOf(a[0]); int n = int.Parse(a[1]); Actions++; Strict += n; return Again(k, n); }
            case "hold": HBTestInput.On.Press(KeyOf(rest)); return HBTestPlayer.Frames(3);
            case "letgo": HBTestInput.On.Release(KeyOf(rest)); return HBTestPlayer.Frames(3);
            case "tile": { string[] a = rest.Split(' '); Actions++; return PullTile(a[0], a.Length > 1 ? int.Parse(a[1]) : 0); }
            case "stick": Actions++; return _p.Flick(rest);
            case "cancel": Actions++; return _p.Cancel();
            case "wait": return HBTestPlayer.Seconds(Num(rest));
            case "expect": return Expect(rest);
            case "do": { string[] a = rest.Split(new[] { ' ' }, 2); return Use(a[0], a.Length > 1 ? a[1] : ""); }
            case "event": { string[] a = rest.Split(' '); Actions++; return _p.Event(a[0] == "house" ? _p.House : _p.Hand, a[1]); }
        }
        return null;
    }

    public static Action<Vector3> TileAimed; // runs with the beam on the tile, before the pull

    /// The bar's own word for where the tile stands is the only guide. When the pull then does something else, that is a fault and stops the run.
    IEnumerator PullTile(string what, int arg)
    {
        Vector3 at = _p.Tile(what, arg);
        if (at == Vector3.zero) { Problem = "the bar shows no tile " + what + " " + arg; yield break; }
        for (int i = 0; i < 4; i++) // the bar may still be gliding to its new place
        {
            yield return _p.Aim(at);
            Vector3 now = _p.Tile(what, arg);
            if (now == Vector3.zero || Vector3.Distance(now, at) < 0.01f) break;
            at = now; yield return HBTestPlayer.Seconds(0.3f);
        }
        if (TileAimed != null) TileAimed(at);
        yield return _p.Pull(at);
        int tool = HBTestPlayer.Var<int>(_p.Hand, "tool");
        if (what == "CMD_TOOL" && tool != arg) Problem = "pulled on the tile of tool " + arg + ", got tool " + tool;
    }

    IEnumerator Again(KeyCode k, int n) { for (int i = 0; i < n; i++) yield return _p.Key(k); }

    IEnumerator Each(Vector3[] spots) { foreach (Vector3 v in spots) yield return _p.Pull(v); }

    IEnumerator PullShown(Vector3 at, Action before)
    {
        yield return _p.Aim(at);
        if (before != null) before();
        yield return _p.Pull(at);
    }

    IEnumerator Walk(string rest, Vector3 to)
    {
        yield return _p.Walk(to);
        if (_p.LastWalk.Length > 0) Problem = "walk " + rest + ": " + _p.LastWalk;
    }

    static readonly Dictionary<string, int> Kinds = new Dictionary<string, int> { { "records", 0 }, { "levels", HBSchema.K_LEVEL }, { "walls", HBSchema.K_WALL }, { "openings", HBSchema.K_OPENING }, { "floors", HBSchema.K_FLOOR }, { "stairs", HBSchema.K_STAIR }, { "furniture", HBSchema.K_FURNITURE }, { "electrical", HBSchema.K_ELECTRICAL }, { "plumbing", HBSchema.K_PLUMBING } };

    IEnumerator Expect(string rest)
    {
        string[] a = rest.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        int want = int.Parse(a[1]);
        Func<int> have;
        if (a[0] == "level") have = () => 1 + HBTestPlayer.Records(_p.Table, HBSchema.K_LEVEL).Count(o => _p.Table[o + HBSchema.LV_ELEV] < _p.Table[HBStore.Find(_p.Table, _p.Level) + HBSchema.LV_ELEV]);
        else { int k = Kinds[a[0]]; have = () => _p.Count(k); }
        return Expected(a[0], want, have);
    }

    IEnumerator Expected(string what, int want, Func<int> have)
    {
        yield return HBTestPlayer.Until(() => have() == want, 1.5f);
        if (have() != want) Problem = "expected " + want + " " + what + ", found " + have();
    }

    // ---------------------------------------------------------------- the result

    public IEnumerable<string> CountsPerSection()
    {
        return Steps.GroupBy(s => s.Section).Select(g => (g.Key.Length > 0 ? g.Key : "(no section)") + ": " + g.Sum(s => s.Strict) + " presses, notches and keys; " + g.Sum(s => s.Actions) + " actions");
    }

    static string Safe(string s) { return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;"); }

    static string InWords(string line)
    {
        string[] w = line.Split(new[] { ' ' }, 2); string r = w.Length > 1 ? w[1] : "";
        switch (w[0])
        {
            case "drag": return "Press, drag, let go.";
            case "pull": return "One press.";
            case "scroll": return "Wheel, " + Regex.Replace(r, "^-", "") + (r.StartsWith("-") ? " towards you." : " away from you.");
            case "key": return "Key " + r.Replace("Alpha", "") + ".";
            case "keys": return "Key " + r.Split(' ')[0] + ", " + r.Split(' ')[1] + " times.";
            case "stick": return "Right stick " + r + ".";
            case "stand": case "walk": return "Go there.";
            case "cancel": return "Cancel.";
        }
        return "";
    }

    public void WritePage(string file, string title, string intro)
    {
        var b = new StringBuilder("<!doctype html><html lang=en><meta charset=utf-8><meta name=viewport content='width=device-width'><title>" + Safe(title) + "</title><style>body{font:17px/1.45 system-ui,sans-serif;max-width:1100px;margin:2rem auto;padding:0 1rem;color:#1c2730;background:#fff}h2{margin-top:3rem;border-bottom:1px solid #cfd8dc}figure{margin:1.8rem 0}img{width:100%;border-radius:6px;background:#dde}figcaption{margin-bottom:.4rem}b.n{display:inline-block;min-width:2.2em}small{color:#5a6a74}.bad{color:#a02010}</style>\n");
        b.Append("<h1>" + Safe(title) + "</h1><p>" + Safe(intro) + "</p><p>Left: what the player sees, just before letting go. Right: the plot from above, just after.</p><ul>");
        foreach (string s in CountsPerSection()) b.Append("<li>" + Safe(s) + "</li>");
        b.Append("</ul><p><strong>" + Strict + " presses, wheel notches and keys</strong> (a drag is one press). Counting a run of the wheel or of one key once: " + Actions + " actions. " + Moves + " moves to another spot are not counted. In detail: " + Safe(Sorts) + ".</p>\n");
        string section = null; int n = 0;
        foreach (Step s in Steps)
        {
            if (s.Section != section) { section = s.Section; if (section.Length > 0) b.Append("<h2>" + Safe(section) + "</h2>\n"); }
            if (s.Picture == null) continue;
            b.Append("<figure><figcaption><b class=n>" + (++n) + ".</b> <strong>" + Safe(InWords(s.Line)) + "</strong> " + Safe(s.Caption) + " <small>" + Safe(s.Line) + (s.Actions > 0 ? ", press " + s.Total : "") + "</small>" + (s.Problem.Length > 0 ? " <span class=bad>" + Safe(s.Problem) + "</span>" : "") + "</figcaption><img loading=lazy src='" + s.Picture + "' alt=''></figure>\n");
        }
        b.Append("</html>");
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(file));
        File.WriteAllText(file, b.ToString());
    }

    // ---------------------------------------------------------------- comparing two houses

    struct Bar { public int Level, X0, Y0, X1, Y1; public double Length => Math.Sqrt(Math.Pow(X1 - X0, 2) + Math.Pow(Y1 - Y0, 2)); }
    class Thing { public int Kind, Level, Type, Wide, Deep, Turn; public double X, Y; public string Say; }

    static int Storey(int[] t, int id) { int e = t[HBStore.Find(t, id) + HBSchema.LV_ELEV]; return HBTestPlayer.Records(t, HBSchema.K_LEVEL).Count(o => t[o + HBSchema.LV_ELEV] < e); }
    static List<Bar> Walls(int[] t) { return HBTestPlayer.Records(t, HBSchema.K_WALL).Select(o => new Bar { Level = Storey(t, t[o + HBSchema.LEVEL]), X0 = t[o + 3], Y0 = t[o + 4], X1 = t[o + 5], Y1 = t[o + 6] }).ToList(); }

    static bool LiesOn(Bar w, int level, double ux, double uy, double x, double y)
    {
        if (w.Level != level) return false;
        double l = w.Length, vx = (w.X1 - w.X0) / l, vy = (w.Y1 - w.Y0) / l, s = (x - w.X0) * vx + (y - w.Y0) * vy;
        return Math.Abs(ux * vy - uy * vx) < 0.05 && s > -60 && s < l + 60 && Math.Abs((x - w.X0) * vy - (y - w.Y0) * vx) < 60;
    }

    /// Millimetres of a that lie on some wall of b, no more than 60 mm beside it: walls may be cut up differently.
    static double Covered(Bar a, List<Bar> b)
    {
        double len = a.Length, ux = (a.X1 - a.X0) / len, uy = (a.Y1 - a.Y0) / len; int n = Math.Max(1, (int)(len / 50)), hit = 0;
        for (int i = 0; i < n; i++) { double at = (i + 0.5) * len / n; if (b.Any(w => LiesOn(w, a.Level, ux, uy, a.X0 + ux * at, a.Y0 + uy * at))) hit++; }
        return hit * len / n;
    }

    static List<Thing> Things(int[] t)
    {
        var all = new List<Thing>();
        foreach (int o in HBTestPlayer.Records(t, 0))
        {
            int kind = t[o + HBSchema.KIND];
            if (kind != HBSchema.K_OPENING && kind != HBSchema.K_FURNITURE && kind != HBSchema.K_STAIR) continue;
            var g = new Thing { Kind = kind, Level = Storey(t, t[o + HBSchema.LEVEL]), X = t[o + 3], Y = t[o + 4], Say = "stair" };
            if (kind == HBSchema.K_OPENING)
            {
                int w = HBStore.Find(t, t[o + HBSchema.O_WALL]); double f = (t[o + HBSchema.O_OFFSET] + t[o + HBSchema.O_WIDTH] / 2.0) / HBStore.WallLength(t, w);
                g.X = t[w + 3] + (t[w + 5] - t[w + 3]) * f; g.Y = t[w + 4] + (t[w + 6] - t[w + 4]) * f; g.Type = t[o + HBSchema.O_TYPE];
                g.Wide = t[o + HBSchema.O_WIDTH]; g.Deep = t[o + HBSchema.O_HEIGHT];
                g.Say = HBSchema.EnumNames(kind, HBSchema.O_TYPE).Split(',')[g.Type] + " " + t[o + HBSchema.O_WIDTH] + " wide";
            }
            else if (kind == HBSchema.K_FURNITURE) { g.Type = t[o + HBSchema.U_TYPE]; g.Wide = t[o + HBSchema.U_W]; g.Deep = t[o + HBSchema.U_D]; g.Turn = t[o + HBSchema.U_ROT]; g.Say = HBSchema.EnumNames(kind, HBSchema.U_TYPE).Split(',')[g.Type]; }
            all.Add(g);
        }
        return all;
    }

    static double Apart(Thing a, Thing b) { return Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2)); }

    /// What the built house lacks or has too much, in words. Empty when it is the same house within `slack` mm.
    public static List<string> Differences(int[] want, int[] have, double slack)
    {
        var said = new List<string>();
        List<Bar> a = Walls(want), b = Walls(have);
        void Compare(string word, List<Bar> of, List<Bar> on)
        {
            foreach (Bar w in of) { double gone = w.Length - Covered(w, on); if (gone > 200) said.Add(word + " " + gone.ToString("F0") + " mm of wall " + w.X0 + "," + w.Y0 + " to " + w.X1 + "," + w.Y1 + " on storey " + (w.Level + 1)); }
        }
        Compare("missing", a, b); Compare("extra", b, a);
        List<Thing> left = Things(have);
        foreach (Thing t in Things(want))
        {
            Thing near = left.Where(h => h.Kind == t.Kind && h.Level == t.Level && h.Type == t.Type).OrderBy(h => Apart(h, t)).FirstOrDefault();
            if (near != null && Apart(near, t) <= slack)
            {
                left.Remove(near);
                if (Math.Abs(near.Wide - t.Wide) > 60 || Math.Abs(near.Deep - t.Deep) > 60 || near.Turn != t.Turn)
                    said.Add(t.Say + " at " + t.X.ToString("F0") + "," + t.Y.ToString("F0") + " on storey " + (t.Level + 1) + " is " + near.Wide + " x " + near.Deep + " turned " + near.Turn + ", should be " + t.Wide + " x " + t.Deep + " turned " + t.Turn);
            }
            else said.Add("missing " + t.Say + " at " + t.X.ToString("F0") + "," + t.Y.ToString("F0") + " on storey " + (t.Level + 1) + (near != null ? " (nearest: " + near.X.ToString("F0") + "," + near.Y.ToString("F0") + ")" : ""));
        }
        foreach (Thing h in left) said.Add("extra " + h.Say + " at " + h.X.ToString("F0") + "," + h.Y.ToString("F0") + " on storey " + (h.Level + 1));
        return said;
    }
}
