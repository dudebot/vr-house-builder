using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HouseBuilder;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

/// The rig: plays the world in ClientSim as a player would, with canvas clicks off. One part per run, so parts can
/// run side by side in different projects.
///   -executeMethod HBTest.Run -part PART [-player desktop|vr] [-doc FILE] [-shots DIR] [-slack MM]
///   input   the scripted keyboard and wheel really reach an Udon program, and only while switched on
///   new     a player who has read nothing: only looks, clicks, turns the wheel and reads what is under the crosshair
///   owner   a first player's sequence: change tool, build a wall, delete it, take that back
///   modes   the same short job with an odd camera, doubled clicks, something in the hand
///   walk    docs/WALKTHROUGH.md from an empty plot, counted, compared with the sample house, one page of pictures
///   rough   trembling hand, near misses, wrong order, broken-off strokes
///   random  40 random actions a round, each round undone to its start: -rounds N (5 make 200), -seed N, so rounds can run side by side
///   drags   walls taken level, pushed at each other, a delete stroke, same again, copy up on the second press only
///   typing  chat or a menu is open: what is typed must not touch the house (desktop); trigger under a menu (VR)
///   tough   dead zone, one-frame clicks, a stalled frame, odd wheels, outside walls, the stairs on foot
///   stairs  up the example's stairs and down again with ClientSim's own walking, in the middle and near both edges
///   menu    every tile of the menu at a thing, on every kind of target, and every way to close it
///   start   a world nobody has touched: Start empty; started: the same after a first edit
///   lock    Who builds, at the player who may decide (what others are told is tools/netsim's part)
///   short   short drags of stretching things, from far away
///   services  wiring and pipes in one press and one undo; small: hints, held keys, the gliding bar
///   others  the shape the others are told of while a stroke runs (what they see: tools/netsim)
///   waiting  with a corner pinned, the menu open or a question asked, a drag does what it always does; upstairs: stairs and a copied floor in both orders
///   review  the faults an outside review found; the network half is in tools/netsim
///   novice  a beginner with an unsteady hand and a first player's goals: -rounds N, -seed N; reports how many tries each took
///   speed   milliseconds a frame in our Udon programs, idle and while dragging a wall in the full house
public static partial class HBTest
{
    const string Flag = "HouseBuilder.Rig";
    static readonly Stack<IEnumerator> Work = new Stack<IEnumerator>();
    static readonly List<string> Failures = new List<string>(), Errors = new List<string>(), WorldSaid = new List<string>();
    static readonly List<float> SaidAt = new List<float>();
    static int _checks, _frame;
    static double _deadline;
    static HBTestPlayer P;
    static Dictionary<string, string> _controls = new Dictionary<string, string>();

    static string Arg(string name, string none) { string[] a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, name); return i >= 0 && i + 1 < a.Length ? a[i + 1] : none; }
    static string Part => Arg("-part", "owner");
    static bool AsVR => Arg("-player", "desktop") == "vr";
    static string Shots => Arg("-shots", "Temp/HBTest");

    /// The worktree this private project is linked to keeps the document.
    static string Doc()
    {
        string given = Arg("-doc", null);
        if (given != null) return File.Exists(given) ? given : null;
        string project = Path.GetFullPath("."), name = Path.GetFileName(project);
        return new[] { "../../wt/" + name + "/docs/WALKTHROUGH.md", "../docs/WALKTHROUGH.md", "../vr-house-builder/docs/WALKTHROUGH.md" }.Select(x => Path.GetFullPath(Path.Combine(project, x))).FirstOrDefault(File.Exists);
    }

    public static void Run()
    {
        if (!HBTestGuard.Ready()) return;
        string doc = Doc(), lacks = null;
        if (Part == "walk") { if (doc == null || HBTestScript.Block(doc, "steps", Arg("-steps", "")).Count == 0) lacks = "steps"; }
        else if (Part != "input" && Part != "new" && Part != "stairs" && (doc == null || HBTestScript.Controls(doc).Count == 0)) lacks = "controls";
        if (lacks != null)
        {
            Debug.LogError("[PlayTest] FAIL not started: part " + Part + " needs a document with a ```" + lacks + " block; " + (doc == null ? "no WALKTHROUGH.md was found, give one with -doc FILE" : "there is none in " + doc));
            if (Application.isBatchMode) EditorApplication.Exit(1);
            return;
        }
        SessionState.SetBool(Flag, true);
        EditorSceneManager.OpenScene("Assets/HouseBuilder/HouseBuilder.unity");
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    static void Hook()
    {
        if (!SessionState.GetBool(Flag, false)) return;
        _deadline = EditorApplication.timeSinceStartup + 600;
        Application.logMessageReceived += (text, stack, type) =>
        {
            // Unity's search for Android phones sometimes throws on its own; nothing of ours is in that stack. Named, not hidden.
            if (type == LogType.Exception && stack.Contains("UnityEditor.Android.TargetScanWorker") && !stack.Contains("HouseBuilder")) Debug.Log("[PlayTest] note: not counted, Unity's Android device scan threw: " + text.Split('\n')[0]);
            else if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) Errors.Add(text.Split('\n')[0]);
            else if (text.StartsWith("HB ")) { WorldSaid.Add(text); SaidAt.Add(Time.unscaledTime); }
        };
        Work.Push(Test());
        EditorApplication.update += Tick;
    }

    // after Awake and before any Start or Update: no program has looked up a function of Input yet
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Early() { if (SessionState.GetBool(Flag, false)) HBTestInput.Install(); }

    static void Tick()
    {
        if (EditorApplication.timeSinceStartup > _deadline) { Check("finished in time", false, "still busy after 600 s"); Finish(); return; }
        if (!EditorApplication.isPlaying || Time.frameCount == _frame) return;
        _frame = Time.frameCount;
        try
        {
            while (Work.Count > 0)
            {
                if (!Work.Peek().MoveNext()) { Work.Pop(); continue; }
                if (Work.Peek().Current is IEnumerator inner) { Work.Push(inner); continue; }
                return;
            }
        }
        catch (Stopped) { Note("part stopped: what follows would have been tested on nothing"); }
        catch (Exception e) { Check("test ran to the end", false, e.ToString()); }
        Finish();
    }

    static void Finish()
    {
        EditorApplication.update -= Tick;
        SessionState.SetBool(Flag, false);
        Work.Clear();
        ReportLog();
        if (P != null && P.Shortcuts > 0) Check("only things a player can do", false, P.Shortcuts + " shortcuts were used, so this run tries the rig and says nothing about the tool");
        foreach (var e in Errors.GroupBy(x => x)) Debug.Log("[PlayTest] console error x" + e.Count() + ": " + e.Key);
        bool ok = Failures.Count == 0 && Errors.Count == 0 && _checks > 0;
        Debug.Log("[PlayTest] " + (ok ? "PASS" : "FAIL") + " part " + Part + " as " + (AsVR ? "VR" : "desktop") + ": " + (_checks - Failures.Count) + " of " + _checks + " checks, " + Errors.Count + " console errors, " + Time.realtimeSinceStartup.ToString("F0") + " s");
        if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1); else EditorApplication.ExitPlaymode();
    }

    static void ReportLog()
    {
        if (WorldSaid.Count == 0) { Debug.Log("[PlayTest] note: the world wrote no \"HB ...\" lines"); return; }
        int most = 0;
        for (int i = 0; i < SaidAt.Count; i++) { int n = 0; for (int j = i; j < SaidAt.Count && SaidAt[j] < SaidAt[i] + 1; j++) n++; most = Math.Max(most, n); }
        Debug.Log("[PlayTest] the world wrote " + WorldSaid.Count + " \"HB ...\" lines, at most " + most + " in one second; longest " + WorldSaid.Max(s => s.Length) + " letters");
        foreach (var g in WorldSaid.GroupBy(s => string.Join(" ", s.Split(' ').Take(2)))) Debug.Log("[PlayTest] log x" + g.Count() + " e.g. " + g.First());
        Directory.CreateDirectory(Shots);
        File.WriteAllLines(Path.Combine(Shots, "world-log-" + Part + ".txt"), WorldSaid);
    }

    static void Check(string what, bool good, string detail = "")
    {
        _checks++;
        if (!good) Failures.Add(what);
        Debug.Log("[PlayTest] " + (good ? "ok   " : "FAIL ") + what + (string.IsNullOrEmpty(detail) ? "" : "  (" + detail + ")"));
    }
    class Stopped : Exception { }
    /// A check that later ones stand on. When it fails the part ends there, so nothing can pass on nothing.
    static void Need(string what, bool good, string detail = "") { Check(what, good, detail); if (!good) throw new Stopped(); }
    static void Note(string s) { Debug.Log("[PlayTest] note: " + s); }

    // ---------------------------------------------------------------- shared pieces

    static IEnumerator Wait(float s) { return HBTestPlayer.Seconds(s); }
    static HBTestScript Script(string shots = null) { return new HBTestScript(P, shots, _controls); }
    static IEnumerator Use(string control, string at = "")
    {
        var s = Script();
        yield return s.Use(control, at);
        if (s.Problem.Length > 0) Need("control '" + control + "' can be used", false, s.Problem);
        yield return Wait(0.25f);
    }

    static IEnumerator Tile(int tool)
    {
        var s = Script();
        yield return s.Play(new[] { "tile CMD_TOOL " + tool });
        if (s.Problem.Length > 0) Need("the tile of tool " + tool + " can be pulled", false, s.Problem);
    }

    static void Picture(string name) { HBTestPlayer.Save(Path.Combine(Shots, name + ".jpg"), P.Seen(), P.Above()); }

    static bool HasWall(int x0, int y0, int x1, int y1)
    {
        int[] t = P.Table;
        return HBTestPlayer.Records(t, HBSchema.K_WALL).Any(o => (t[o + 3] == x0 && t[o + 4] == y0 && t[o + 5] == x1 && t[o + 6] == y1) || (t[o + 3] == x1 && t[o + 4] == y1 && t[o + 5] == x0 && t[o + 6] == y0));
    }
    static string Walls() { int[] t = P.Table; return string.Join(" ", HBTestPlayer.Records(t, HBSchema.K_WALL).Select(o => "[" + t[o + 3] + "," + t[o + 4] + " to " + t[o + 5] + "," + t[o + 6] + "]").Take(12)); }
    static bool Sound() { return HBRules.CheckAll(P.Table); }

    /// Setting the stage, not part of what is tested, so it may go straight to the program.
    static IEnumerator EmptyPlot()
    {
        P.House.SendCustomEvent("_NewPlot");
        yield return HBTestPlayer.Until(Bare, 3);
        yield return Wait(1.2f); // presses are ignored for a second after the house was replaced
        if (!Bare()) Need("the plot can be emptied", false, P.Count(0) + " records");
        yield return P.Stand(P.Plan(6, -3f));
    }
    static bool Bare() { return P.Count(HBSchema.K_LEVEL) == 1 && P.Count(0) <= 2 && P.Count(HBSchema.K_WALL) == 0; } // the old empty plot had a floor

    /// The one wall a test starts from: exactly this one, or the part ends.
    static IEnumerator OneWall()
    {
        yield return EmptyPlot();
        yield return Use("wall", "4 2 > 8 2");
        if (!Only()) Need("the wall this starts from stands", false, Walls());
    }
    static bool Only() { return P.Count(HBSchema.K_WALL) == 1 && HasWall(4000, 2000, 8000, 2000); }

    static IEnumerator TakeTool()
    {
        if (!P.ToolIsPickup) yield break;
        yield return P.Grab(P.Tool.transform.position);
        Check("the tool is in the hand", HBTestPlayer.Var<bool>(P.Hand, "_held"));
    }

    static IEnumerator Test()
    {
        P = new HBTestPlayer();
        yield return P.Enter(AsVR);
        if (P.VR && !P.ToolIsPickup)
        {
            yield return Wait(0.5f);
            Need("VR: a beam is drawn before the first pull", P.BeamShown);
            bool first = true;
            HBTestScript.TileAimed = at =>
            {
                if (!first) return;
                first = false;
                Note("the beam leaves the hand's tracking direction by " + P.BeamAngle().ToString("F1") + " degrees (40 is expected on PC)");
                HBTestPlayer.Save(Path.Combine(Shots, "first-pull.jpg"), P.Beside(at), P.Seen());
            };
        }
        Check("Udon programs are running", P.House.enabled && P.Hand.enabled && P.View.enabled && P.Flow.enabled);
        string doc = Doc();
        if (doc != null) _controls = HBTestScript.Controls(doc);
        Note("controls and steps from " + (doc ?? "nowhere: no document found") + ", " + _controls.Count + " controls");
        Note("this proves what our world does with an input. Whether the VRChat client delivers the wheel, keys or clicks is not tested here");
        switch (Part)
        {
            case "input": yield return HBTestInput.Control(Check); yield return Cup(); break;
            case "new": yield return NewPlayer(); break;
            case "owner": yield return Owner(); break;
            case "modes": yield return Modes(); break;
            case "walk": yield return Walkthrough(doc); break;
            case "rough": yield return Rough(); break;
            case "drags": yield return Drags(); break;
            case "typing": yield return Typing(); break;
            case "tough": yield return Tough(); break;
            case "random": yield return RandomActions(); break;
            case "stairs": yield return Stairs(); break;
            case "speed": yield return Speed(); break;
            case "menu": yield return Menu(); break;
            case "start": yield return StartEmpty(false); break;
            case "started": yield return StartEmpty(true); break;
            case "lock": yield return Lock(); break;
            case "short": yield return ShortDrags(); break;
            case "novice": yield return Novices(); break;
            case "services": yield return Services(); break;
            case "small": yield return Small(); break;
            case "waiting": yield return Waiting(); break;
            case "review": yield return Review(); break;
            case "upstairs": yield return Upstairs(); break;
            case "others": yield return OthersPart(); break;
            default: Check("known part", false, Part); break;
        }
    }

    /// The rig's own cup: it can be held and dropped, so the runs that use it mean something.
    static IEnumerator Cup()
    {
        yield return P.Stand(new Vector3(6, -0.15f, -8));
        bool held = false;
        yield return P.HoldSomething(h => held = h);
        Check("the test player can hold a cup", held);
        yield return P.Drop();
        var cup = GameObject.Find("Cup").GetComponent<VRC.SDK3.Components.VRCPickup>();
        Check("and drop it", !cup.IsHeld);
    }

    // ---------------------------------------------------------------- a player who has read nothing

    static IEnumerator NewPlayer()
    {
        yield return EmptyPlot();
        var told = new List<string>();
        yield return P.Aim(P.Plan(4, 2)); yield return Wait(0.5f);
        if (P.VR) Check("the bar says to point at a tool and pull", P.BarShows("I_PICK")); // building is off until then, so is the text at the beam
        else Check("something is written under the crosshair from the start", P.Tag.Trim().Length > 0, P.Tag.Replace("\n", " / "));
        // the wall is only the stage for this: where it comes from does not matter here
        if (P.VR) yield return Tile(0);
        yield return P.Drag(new[] { P.Plan(4, 2), P.Plan(8, 2) }); yield return Wait(0.4f);
        Need("press, drag and let go makes a wall without choosing anything", Only(), Walls());
        yield return Discover("door", new Vector3(6, 2, 1.2f), 1, () => P.Count(HBSchema.K_OPENING) == 1);
        yield return Discover("delete", new Vector3(7.4f, 2, 1.2f), 5, () => P.Count(HBSchema.K_WALL) == 0);
    }

    /// Turns the wheel one notch at a time (VR: pulls the tile with the word) until the text under the crosshair says the word, then clicks.
    static IEnumerator Discover(string word, Vector3 at, int tile, Func<bool> done)
    {
        Vector3 spot = P.Plan(at.x, at.y, at.z); int presses = 0; string read = "";
        if (P.VR)
        {
            yield return Tile(tile); presses++;
        }
        yield return P.Aim(spot); yield return Wait(0.3f);
        for (int i = 0; i < 14; i++)
        {
            string tag = P.Tag; read += " | " + tag.Replace("\n", " / ");
            if (tag.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0) break;
            if (P.VR) break;
            yield return P.Scroll(1); presses++;
            yield return Wait(0.3f);
        }
        yield return P.Pull(spot); presses++;
        yield return Wait(0.5f);
        Picture("new-" + word);
        Need("someone who reads only the screen finds '" + word + "' and uses it", done(), presses + " presses and notches; read" + read);
    }

    // ---------------------------------------------------------------- a first player's sequence

    static IEnumerator Owner()
    {
        yield return EmptyPlot();
        if (P.ToolIsPickup)
        {
            yield return P.Stand(new Vector3(0, -0.15f, -8));
            yield return TakeTool();
            yield return P.Stand(P.Plan(6, -3));
            // the way there was: bring the board, aim at the button Remove, pull
            yield return P.Pull(P.Eye.transform.position + new Vector3(0, 2.4f, -1));
            var menu = (Transform)typeof(HBHand).GetField("menu").GetValue(P.Tool);
            var button = menu.GetComponentsInChildren<UnityEngine.UI.Button>().First(b => b.name == "Remove");
            int had = HBTestPlayer.Var<int>(P.Hand, "_tool");
            yield return P.Pull(((RectTransform)button.transform).TransformPoint(((RectTransform)button.transform).rect.center));
            Picture("owner-board");
            Check("pulling on 'Remove' on the board changes the tool", HBTestPlayer.Var<int>(P.Hand, "_tool") != had, "still tool " + HBTestPlayer.Var<int>(P.Hand, "_tool"));
            yield return P.Pull(P.Plan(4, 0)); yield return P.Pull(P.Plan(8, 0)); yield return Wait(0.4f);
        }
        else yield return Use("wall", "4 2 > 8 2");
        string at = P.ToolIsPickup ? "6 0 1.2" : "6 2 1.2";
        Need("a wall can be built where it was aimed", P.Count(HBSchema.K_WALL) == 1 && (P.ToolIsPickup ? HasWall(4000, 0, 8000, 0) : Only()), Walls());
        Picture("owner-wall");
        string before = HBTestPlayer.Print(P.Table), wall = Walls();
        if (P.ToolIsPickup) { var s = Script(); yield return s.Play(new[] { "pull " + at }); } else yield return Use("delete", at);
        yield return Wait(0.4f);
        Picture("owner-deleted");
        Need("that wall can be deleted", P.Count(HBSchema.K_WALL) == 0, "was " + wall + ", is " + Walls());
        yield return Use("undo");
        Need("undo brings back the same wall", P.Count(HBSchema.K_WALL) == 1 && HBTestPlayer.Print(P.Table) == before, "was " + wall + ", is " + Walls());
        Need("no opening yet", P.Count(HBSchema.K_OPENING) == 0);
        yield return Use("door", at); yield return Wait(0.3f);
        Need("a door can be put in it", P.Count(HBSchema.K_OPENING) == 1, P.Count(HBSchema.K_OPENING) + " openings");
        Picture("owner-door");
        if (P.ToolIsPickup) yield break;
        // and now the other way round, with Door still chosen
        string both = HBTestPlayer.Print(P.Table);
        if (P.VR) yield return Use("delete", "7.4 2 1.2");
        else { yield return P.Aim(P.Plan(7.4f, 2, 1.2f)); yield return P.Key(KeyCode.X); }
        yield return Wait(0.4f);
        Need("with Door still chosen, X on the wall beside the door deletes both", P.Count(HBSchema.K_WALL) == 0 && P.Count(HBSchema.K_OPENING) == 0, Walls() + "; the player reads: " + P.Tag.Replace("\n", " / "));
        yield return Use("undo"); yield return Wait(0.2f);
        Need("one undo brings both back", HBTestPlayer.Print(P.Table) == both, Walls());
    }

    // ---------------------------------------------------------------- the same job under odd conditions

    static IEnumerator Job(string name)
    {
        yield return EmptyPlot();
        yield return Use("wall", "4 2 > 8 2");
        Need(name + ": one stroke, one wall where it was aimed", Only(), Walls());
        yield return Use("door", "6 2 1.2");
        Need(name + ": one press, one door", P.Count(HBSchema.K_OPENING) == 1, P.Count(HBSchema.K_OPENING) + " openings");
        string before = HBTestPlayer.Print(P.Table);
        // the old tool held a wall at arm's length unless taken at its foot; the new one follows the aim at the height it was taken
        // (UX.md section 4), as long as the beam falls more than 20 degrees: so from nearby
        if (P.ToolIsPickup) yield return MoveWall(7.5f, 2, 0.1f, 1);
        else { yield return P.Stand(P.Plan(7.5f, 0)); yield return Use("move", "7.5 2 0.4 > 7.5 3 0.4"); yield return P.Stand(P.Plan(6, -3)); }
        Need(name + ": the wall is moved by one drag, its door with it", P.Count(HBSchema.K_WALL) == 1 && HasWall(4000, 3000, 8000, 3000) && P.Count(HBSchema.K_OPENING) == 1, Walls());
        yield return Use("undo");
        Need(name + ": one undo puts everything back", HBTestPlayer.Print(P.Table) == before, Walls());
        yield return Use("delete", "7.5 2 1.2");
        Need(name + ": the wall and its door are deleted", P.Count(HBSchema.K_WALL) == 0 && P.Count(HBSchema.K_OPENING) == 0, Walls());
        Check(name + ": the house is sound", Sound());
    }

    /// Takes the wall at x, y by height z and moves the beam until the floor under it is dy further.
    static IEnumerator MoveWall(float x, float y, float z, float dy)
    {
        Vector3 f = Vector3.zero;
        yield return P.FloorBehind(P.Plan(x, y, z), v => f = v);
        Vector3 l = P.View.transform.InverseTransformPoint(f);
        yield return Use("move", N(x) + " " + N(y) + " " + N(z) + " > " + N(l.x) + " " + N(l.z + dy));
    }

    static IEnumerator Modes()
    {
        yield return TakeTool();
        yield return Job("plain");
        P.TwicePerClick = true;
        yield return Job("InputUse twice per click");
        P.TwicePerClick = false;
        if (!P.VR)
        {
            Check("the screen camera is at the head in first person", P.CameraFromHead() < 0.3f, P.CameraFromHead().ToString("F2") + " m apart");
            P.ThirdPerson(true); yield return HBTestPlayer.Frames(3);
            Check("the screen camera stands away in third person", P.CameraFromHead() > 1.5f, P.CameraFromHead().ToString("F2") + " m apart");
            yield return Job("third person");
            Picture("third-person");
            P.ThirdPerson(false); yield return HBTestPlayer.Frames(3);
        }
        if (P.ToolIsPickup) yield break;
        yield return EmptyPlot();
        bool held = false;
        yield return P.HoldSomething(h => held = h);
        Need("something else is in the hand", held);
        yield return Job("holding a cup");
        yield return P.Aim(P.Plan(4, 2));
        yield return Use("build");
        yield return P.Drag(new[] { P.Plan(4, 2), P.Plan(7, 2) }, null, false);
        Need("a stroke is running with the cup in hand", Stroke(), "state " + State);
        yield return P.Drop();
        P.Up(); yield return Wait(0.3f);
        Check("dropping the cup mid-stroke leaves a sound house", Sound());
        yield return Job("after dropping it");
    }

    // ---------------------------------------------------------------- the walkthrough

    static IEnumerator Walkthrough(string doc)
    {
        List<string> steps = doc == null ? new List<string>() : HBTestScript.Block(doc, "steps", Arg("-steps", ""));
        Need("the walkthrough has steps", steps.Count > 0, steps.Count + " lines in " + doc);
        var sample = new int[P.Table.Length];
        bool read = HBPack.Unpack(HBPack.FromText(P.Tool.house.sampleCode), sample) == HBPack.OK;
        Need("the sample house can be read", read);
        // the document may begin where a player does, in the untouched example house
        bool own = steps.Any(l => l.Contains("CMD_EMPTY"));
        if (own) Need("the walk begins in the example house", P.Count(0) > 100, P.Count(0) + " records"); else yield return EmptyPlot();
        if (P.ToolIsPickup) { yield return P.Stand(new Vector3(0, -0.15f, -8)); yield return TakeTool(); yield return P.Stand(P.Plan(6, -3)); }
        bool more_ = Array.IndexOf(Environment.GetCommandLineArgs(), "-sets") >= 0; // the second list: actions 1 to 24, then room sets
        string dir = Path.Combine(Shots, (P.VR ? "vr" : "desktop") + (more_ ? "-sets" : ""));
        if (Directory.Exists(dir)) foreach (string old in Directory.GetFiles(dir, "step-*.jpg")) File.Delete(old); // no picture of an earlier run may stay
        var s = Script(dir); P.Trace = true;
        List<string> more = more_ ? HBTestScript.Block(doc, "steps-continued") : null;
        yield return s.Play(steps, "step", more_ ? own || P.VR ? 25 : 24 : 0); // up to the stairs; VR has one more, to start building
        if (more_ && s.Problem.Length == 0) yield return s.Play(more);
        yield return Wait(0.5f);
        // wires and pipes come in many small edits: wait until nothing has moved for two seconds
        for (int i = 0, had = -1; own && i < 15 && had != P.Count(0); i++) { had = P.Count(0); yield return Wait(2); }
        foreach (string c in s.CountsPerSection()) Debug.Log("[PlayTest] count " + c);
        Debug.Log("[PlayTest] count total: " + s.Totals);
        s.WritePage(Path.Combine(dir, "index.html"), "The example house, click by click", "Built from an empty plot by the test player (" + (P.VR ? "VR" : "desktop") + ") in ClientSim, from the steps in docs/WALKTHROUGH.md." + (s.Problem.Length > 0 ? " It stopped early: " + s.Problem : ""));
        Need("every step worked", s.Problem.Length == 0, s.Problem.Length > 0 ? "step " + s.Steps.Count + " '" + s.Steps.Last().Line + "': " + s.Problem : s.Steps.Count + " steps");
        Check("60 actions or fewer", s.Problem.Length == 0 && s.Actions <= 60, s.Totals + (s.Problem.Length > 0 ? ", and it stopped early" : ""));
        Check("the house is sound", Sound());
        if (more_) { Note("the house with room sets is not compared piece by piece"); yield break; }
        if (!read) yield break;
        var off = HBTestScript.Differences(sample, P.Table, float.Parse(Arg("-slack", "300")));
        foreach (string d in off.Take(40)) Debug.Log("[PlayTest] differs: " + d);
        Check("it is the sample house", off.Count == 0, off.Count + " differences");
        if (!own) yield break;
        // wires and pipes find their own way, so they are weighed, not matched one by one
        foreach (int k in new[] { HBSchema.K_ELECTRICAL, HBSchema.K_PLUMBING })
        {
            float Metres(int[] t) { return HBTestPlayer.Records(t, k).Sum(o => new Vector3(t[o + 6] - t[o + 3], t[o + 7] - t[o + 4], t[o + 8] - t[o + 5]).magnitude) / 1000; }
            float want = Metres(sample), have = Metres(P.Table);
            Check((k == HBSchema.K_ELECTRICAL ? "wires" : "pipes") + " like the sample's, within 5 percent", want > 0 && Mathf.Abs(have - want) < want * 0.05f, have.ToString("F1") + " m in " + P.Count(k) + " pieces, sample " + want.ToString("F1") + " m in " + HBTestPlayer.Records(sample, k).Count());
        }
    }

    // ---------------------------------------------------------------- rough handling

    static float R(float a, float b) { return a + (b - a) * (float)P.Dice.NextDouble(); }
    static string N(float v) { return v.ToString("F2", System.Globalization.CultureInfo.InvariantCulture); }

    static int State => HBTestPlayer.Var<int>(P.Hand, "state", -1);
    /// Is a drag under way? The old tool had no such word for it.
    static bool Stroke() { return P.ToolIsPickup || State == 3 || State == 4; }

    static IEnumerator Rough()
    {
        yield return TakeTool();
        yield return EmptyPlot();

        // a hand that trembles, aiming up to 8 cm beside the grid point meant
        P.Jitter = 0.4f; int right = 0; string wrong = "";
        for (int i = 0; i < 8; i++)
        {
            int x = 1 + i % 4 * 3, y = i < 4 ? 3 : 1; // the far row first, or the near one stands in the way
            yield return P.Stand(P.Plan(x + 1, y - 3));
            Need("trembling hand: both ends of wall " + (i + 1) + " are in view", P.InView(P.Plan(x, y)) && P.InView(P.Plan(x + 2, y)), Walls());
            if (i == 0 || i == 4) { yield return P.Aim(P.Plan(x + 2, y)); Picture("trembling-" + (i == 0 ? "far" : "near") + "-row"); }
            yield return Use("wall", N(x + R(-0.08f, 0.08f)) + " " + N(y + R(-0.08f, 0.08f)) + " > " + N(x + 2 + R(-0.08f, 0.08f)) + " " + N(y + R(-0.08f, 0.08f)));
            if (HasWall(x * 1000, y * 1000, x * 1000 + 2000, y * 1000)) right++; else wrong += " " + x + "," + y;
        }
        P.Jitter = 0;
        Check("with a trembling hand walls land on the grid points meant", right == 8, right + " of 8" + (wrong.Length > 0 ? ", wrong at" + wrong + "; " + Walls() : ""));

        // wrong order. First that each of these does work where it should, or "changes nothing" would mean nothing.
        yield return OneWall();
        yield return Use("door", "6 2 1.2"); Need("door works on a wall", P.Count(HBSchema.K_OPENING) == 1);
        if (!P.VR)
        {
            string had = HBTestPlayer.Print(P.Table);
            yield return Use("delete", "7.5 2 1.2"); yield return Wait(0.3f);
            Check("with the Door tool still chosen, X deletes the wall looked at", P.Count(HBSchema.K_WALL) == 0, "the player reads: " + P.Tag.Replace("\n", " / "));
            if (P.Count(HBSchema.K_WALL) == 0) { yield return Use("undo"); yield return Wait(0.3f); }
            Need("the wall and its door stand", HBTestPlayer.Print(P.Table) == had, Walls());
        }
        yield return Use("build");
        yield return Use("delete", "7.5 2 1.2"); Need("delete works on a wall", P.Count(HBSchema.K_WALL) == 0, Walls());
        yield return Use("undo"); Need("undo works", Only() && P.Count(HBSchema.K_OPENING) == 1, Walls());
        yield return EmptyPlot();
        string start = HBTestPlayer.Print(P.Table);
        yield return Use("undo"); yield return Use("undo");
        Check("undo on a new plot changes nothing", HBTestPlayer.Print(P.Table) == start, Walls());
        yield return Use("delete", "6 1");
        Check("delete where nothing stands changes nothing", HBTestPlayer.Print(P.Table) == start, P.Count(0) + " records");
        yield return Use("door", "6 1"); yield return Wait(0.3f);
        Check("a door without a wall is refused", HBTestPlayer.Print(P.Table) == start, P.Count(0) + " records");
        yield return P.Pull(P.Eye.transform.position + new Vector3(3, 8, 6)); yield return Wait(0.3f);
        Check("a press at the sky changes nothing", HBTestPlayer.Print(P.Table) == start, P.Count(0) + " records");

        // strokes broken off
        foreach (string how in new[] { "teleport", "respawn", "tool", "undo", "cancel" })
        {
            if (how == "tool" && P.VR) continue; // no wheel
            yield return EmptyPlot();
            yield return Use("build"); int tool = Tool;
            yield return P.Drag(new[] { P.Plan(4, 2), P.Plan(7, 2) }, null, false);
            Need("a stroke is running before it is broken off by " + how, Stroke(), "state " + State);
            if (how == "teleport") yield return P.Stand(P.Plan(2, 6));
            else if (how == "respawn") yield return P.Respawn();
            else if (how == "tool") yield return P.Scroll(-2);
            else if (how == "cancel") yield return P.Cancel();
            else if (P.VR) yield return HBTestPlayer.Frames(3); // undo is a tile there, out of reach during a stroke
            else yield return P.Key(KeyCode.U);
            P.Up(); yield return Wait(0.4f);
            Check("stroke broken off by " + how + ": sound house", Sound(), P.Count(0) + " records");
            bool ends = how == "cancel" || how == "respawn" || how == "undo" && !P.VR; // UX.md section 4: undo during a stroke cancels it
            if (ends) Check("a stroke ended by " + how + " builds nothing", P.Count(HBSchema.K_WALL) == 0, Walls());
            if (how == "tool") Check("input for " + how + " during a stroke is ignored, the wall is built", P.Count(HBSchema.K_WALL) == 1 && Tool == tool, P.Count(HBSchema.K_WALL) + " walls, tool " + tool + " then " + Tool);
            yield return EmptyPlot();
            yield return Use("wall", "4 2 > 8 2");
            Check("and the next wall works", Only(), Walls());
        }
    }

    // Rounds of 40, because undo reaches only so far back.
    static IEnumerator RandomActions()
    {
        yield return TakeTool();
        int rounds = int.Parse(Arg("-rounds", "2"), System.Globalization.CultureInfo.InvariantCulture); string start;
        P.Dice = new System.Random(int.Parse(Arg("-seed", "5"), System.Globalization.CultureInfo.InvariantCulture));
        P.Jitter = 0.3f; int acts = 0, sounds = 0, edits = 0;
        string[] kinds = { "wall", "door", "move", "delete", "furniture", "room" };
        kinds = kinds.Where(_controls.ContainsKey).ToArray();
        for (int round = 0; round < rounds && kinds.Length > 0; round++)
        {
            yield return EmptyPlot();
            start = HBTestPlayer.Print(P.Table);
            for (int i = 0; i < 40; i++)
            {
                if (i % 10 == 0) yield return P.Stand(P.Plan(R(1, 11), R(-4, -2)));
                string k = kinds[P.Dice.Next(kinds.Length)], was = HBTestPlayer.Print(P.Table);
                string a = N(R(0, 12)) + " " + N(R(0, 8)), b = N(R(0, 12)) + " " + N(R(0, 8));
                int[] t = P.Table; var walls = HBTestPlayer.Records(t, HBSchema.K_WALL).ToList();
                if ((k == "door" || k == "move" || k == "delete") && walls.Count > 0)
                {
                    int o = walls[P.Dice.Next(walls.Count)]; float f = R(0.2f, 0.8f);
                    float x = Mathf.Lerp(t[o + 3], t[o + 5], f) / 1000, y = Mathf.Lerp(t[o + 4], t[o + 6], f) / 1000;
                    a = N(x) + " " + N(y) + " " + N(R(0.4f, 1.6f)); b = N(x + R(-2, 2)) + " " + N(y + R(-2, 2)) + " 0.6";
                }
                var s = Script(); yield return s.Use(k, k == "door" || k == "delete" || k == "furniture" ? a : a + " > " + b);
                if (s.Problem.Length > 0) { Check("random action could be played", false, k + ": " + s.Problem); yield break; }
                acts++;
                if (HBTestPlayer.Print(P.Table) != was) edits++;
                if (Sound()) sounds++; else Check("house sound after random action " + acts + " " + k + " " + a, false);
            }
            P.Up();
            yield return Wait(0.5f);
            Picture("random-" + round);
            Need("round " + (round + 1) + " left something to undo", HBTestPlayer.Print(P.Table) != start, P.Count(0) + " records");
            for (int i = 0; i < 60 && HBTestPlayer.Print(P.Table) != start; i++) yield return Use("undo");
            Check("round " + (round + 1) + ": undo leads back to the start", HBTestPlayer.Print(P.Table) == start, P.Count(0) + " records left");
        }
        P.Jitter = 0;
        Check("random actions: sound after each", acts == 40 * rounds && sounds == acts && edits * 4 >= acts, sounds + " of " + acts + ", " + edits + " of them changed something");
    }

    // ---------------------------------------------------------------- speed

    static int OtherUnitys() { try { return System.Diagnostics.Process.GetProcessesByName("Unity").Length - 1; } catch { return -1; } }

    /// changed: when given and false afterwards, no time is reported: a press that did nothing costs nothing worth knowing.
    static IEnumerator Measure(string name, HBTestClock[] clocks, IEnumerator during, Func<bool> changed = null)
    {
        int others = OtherUnitys();
        // Every frame of `during` is looked at: this runs in between.
        var sum = new double[clocks.Length + 1]; var worst = new double[clocks.Length + 1]; int frames = 0;
        foreach (var c in clocks) { c.Take(); c.TakeCpu(); }
        var cpu = new double[clocks.Length + 1];
        HBTestClock.TakeAll(); HBTestClock.TakeAllCpu();
        var stack = new Stack<IEnumerator>(); stack.Push(during);
        while (stack.Count > 0)
        {
            if (!stack.Peek().MoveNext()) { stack.Pop(); continue; }
            if (stack.Peek().Current is IEnumerator inner) { stack.Push(inner); continue; }
            yield return null;
            frames++;
            for (int i = 0; i <= clocks.Length; i++) cpu[i] = Math.Max(cpu[i], i < clocks.Length ? clocks[i].TakeCpu() : HBTestClock.TakeAllCpu());
            for (int i = 0; i <= clocks.Length; i++) { double ms = i < clocks.Length ? clocks[i].Take() : HBTestClock.TakeAll(); sum[i] += ms; worst[i] = Math.Max(worst[i], ms); }
        }
        Worst = double.NaN;
        if (changed != null && !changed()) { Note("no time for " + name + ": it changed nothing"); yield break; }
        Note(name + " was measured with " + Math.Max(others, OtherUnitys()) + " other Unity processes on this PC");
        for (int i = 0; i <= clocks.Length; i++) if (i == clocks.Length || worst[i] >= 0.5) Debug.Log("[PlayTest] time " + name + ", " + (i < clocks.Length ? clocks[i].Program : "all together") + ": " + (sum[i] / Math.Max(1, frames)).ToString("F2") + " ms a frame, worst frame " + worst[i].ToString("F1") + " ms" + ", worst by processor time " + cpu[i].ToString("F1") + " ms" + " (" + frames + " frames)");
        Worst = cpu[clocks.Length];
    }
    /// Of the last measurement, all our programs together, by processor time: what Windows gave to other programs is not ours.
    static double Worst;

    static IEnumerator Speed()
    {
        yield return TakeTool();
        P.House.SendCustomEvent("_LoadSample");
        yield return Wait(2);
        yield return HBTestPlayer.Until(() => HBTestPlayer.Var<int>(P.View, "_phase") == 0, 20);
        yield return P.Stand(P.Plan(6, -3)); yield return Wait(6); // the flow has settled
        double wall, own; HBTestClock.Try(out wall, out own);
        Need("clock control: 20 ms of work count as work, 20 ms of sleep do not", own > wall * 0.7 && own < wall * 1.1 && HBTestClock.Slept < 3, "work " + own.ToString("F1") + " of " + wall.ToString("F1") + " ms, sleep " + HBTestClock.Slept.ToString("F1") + " ms");
        Need("the full house stands", P.Count(0) > 100, P.Count(0) + " records");
        var clocks = UnityEngine.Object.FindObjectsOfType<UdonBehaviour>().Where(u => u.programSource != null).Select(u => HBTestClock.Fit(u, u.programSource.name)).ToArray();
        yield return Measure("standing still", clocks, Wait(3));
        yield return Measure("looking around", clocks, LookAround());
        double pointing = Worst;
        int[] t = P.Table;
        int w = HBTestPlayer.Records(t, HBSchema.K_WALL).First(o => t[o + 4] == 0 && t[o + 6] == 0);
        string before = HBTestPlayer.Print(t);
        float x = 0.35f + Mathf.Min(t[w + 3], t[w + 5]) / 1000f;
        string z = " 0.5";
        // three times: one long frame may be this PC's doing, the same one three times is ours
        var drags = new List<double>(); var afters = new List<double>();
        for (int i = 1; i <= 3; i++)
        {
            yield return Measure("dragging the front wall, time " + i, clocks, Use("move", N(x) + " 0" + z + " > " + N(x) + " -0.8" + z + " > " + N(x) + " 0.4" + z + " > " + N(x) + " -0.5" + z));
            drags.Add(Worst);
            yield return Measure("after letting go, time " + i, clocks, Wait(4));
            afters.Add(Worst);
            Need("the wall was really dragged", HBTestPlayer.Print(P.Table) != before);
            if (i == 1) Picture("speed-dragged");
            yield return Use("undo"); yield return Wait(2);
            Need("and put back", HBTestPlayer.Print(P.Table) == before);
        }
        string Three(List<double> v) { return string.Join(", ", v.Select(m => m.ToString("F1"))) + " ms"; }
        Note("worst frame in our programs by processor time, on this PC in the editor: pointing " + pointing.ToString("F1") + " ms; dragging " + Three(drags) + "; after letting go " + Three(afters));
        Check("dragging: the worst frame is under 30 ms at least once in three", drags.Min() < 30, Three(drags));
        Check("after letting go: the worst frame is under 30 ms at least once in three", afters.Min() < 30, Three(afters));
        foreach (string press in new[] { "wiring", "pipes", "services", "copyup" }.Where(_controls.ContainsKey))
        {
            // each from a house that lacks it: the example without wires and pipes, and for copying without its upper floor
            yield return Stripped(press == "copyup");
            yield return P.Stand(P.Plan(6, -3)); yield return Wait(6);
            int kind = press == "wiring" || press == "services" ? HBSchema.K_ELECTRICAL : press == "pipes" ? HBSchema.K_PLUMBING : HBSchema.K_LEVEL;
            int had = P.Count(kind), all = P.Count(0);
            Need(press + ": the house lacks it", had == (press == "copyup" ? 1 : 0), had + " of that kind in " + all + " records");
            yield return Measure(press, clocks, Both(Use(press), Wait(8)), () => P.Count(kind) > had);
            Need(press + " was really done", P.Count(kind) > had, all + " to " + P.Count(0) + " records");
            Check(press + ": no frame of ours over 30 ms on this PC", Worst < 30, "worst " + Worst.ToString("F1") + " ms, " + all + " to " + P.Count(0) + " records");
        }
        Note("a Quest was not measured. Its Udon is several times slower than this PC's; as a guess, not a measurement, take 5 to 10 times. A frame at 72 a second lasts 13.9 ms, for everything");
    }

    /// Setting the stage: the example house without wiring and pipes, or only its ground floor, loaded as a code.
    static IEnumerator Stripped(bool groundOnly)
    {
        var t = new int[P.Table.Length];
        if (HBPack.Unpack(HBPack.FromText(P.Tool.house.sampleCode), t) != HBPack.OK) Need("the sample house can be read", false);
        int low = HBTestPlayer.Records(t, HBSchema.K_LEVEL).Min(o => t[o + HBSchema.LV_ELEV]);
        int ground = t[HBTestPlayer.Records(t, HBSchema.K_LEVEL).First(o => t[o + HBSchema.LV_ELEV] == low)];
        var gone = HBTestPlayer.Records(t, 0).Where(o => t[o + HBSchema.KIND] == HBSchema.K_ELECTRICAL || t[o + HBSchema.KIND] == HBSchema.K_PLUMBING
            || groundOnly && (t[o + HBSchema.KIND] == HBSchema.K_LEVEL ? t[o] != ground : t[o + HBSchema.LEVEL] != ground)).Select(o => t[o]).ToList();
        foreach (int id in gone) HBStore.Delete(t, id);
        int n = t[HBSchema.COUNT];
        if (!HBRules.CheckAll(t)) Need("the stripped house is sound", false);
        byte[] b = HBPack.Pack(t);
        P.Tool.house.codeField.text = HBPack.ToText(b, 0, b.Length);
        P.House.SendCustomEvent("_LoadCode");
        yield return HBTestPlayer.Until(() => P.Count(0) == n, 6);
        Need("the stripped house is loaded", P.Count(0) == n, P.Count(0) + " of " + n + " records");
        yield return HBTestPlayer.Until(() => HBTestPlayer.Var<int>(P.View, "_phase") == 0, 20);
    }

    /// The deepest drop of the last walk while it moved less than 0.2 m sideways: a fall, not a slope.
    static float Fell()
    {
        float most = 0; var w = P.Trail;
        for (int i = 0; i < w.Count; i++) for (int j = i + 1; j < w.Count && new Vector2(w[j].x - w[i].x, w[j].z - w[i].z).magnitude < 0.2f; j++) most = Mathf.Max(most, w[i].y - w[j].y);
        return most;
    }

    static IEnumerator Stairs()
    {
        P.House.SendCustomEvent("_LoadSample"); yield return Wait(2);
        yield return HBTestPlayer.Until(() => HBTestPlayer.Var<int>(P.View, "_phase") == 0, 20);
        int[] t = P.Table; P.Trail.Clear();
        Need("the example has one stair and two floors", P.Count(HBSchema.K_STAIR) == 1 && P.Count(HBSchema.K_LEVEL) == 2);
        int st = HBTestPlayer.Records(t, HBSchema.K_STAIR).First();
        var floors = HBTestPlayer.Records(t, HBSchema.K_LEVEL).OrderBy(o => t[o + HBSchema.LV_ELEV]).ToArray();
        int low = t[floors[0]], high = t[floors[1]]; float rise = (t[floors[1] + HBSchema.LV_ELEV] - t[floors[0] + HBSchema.LV_ELEV]) / 1000f;
        float x = t[st + 3] / 1000f, y = t[st + 4] / 1000f, run = t[st + HBSchema.S_RUN] / 1000f, wide = t[st + HBSchema.S_WIDTH] / 1000f, dir = t[st + HBSchema.S_DIR] * Mathf.Deg2Rad;
        float cx = Mathf.Cos(dir), cy = Mathf.Sin(dir);
        // along the climb from the foot, and to its left; heights are read, not assumed
        Vector3 On(float along, float left) { return P.View.transform.TransformPoint(new Vector3(x + cx * along - cy * left, 0, y + cy * along + cx * left)); }
        float High() { return P.View.transform.InverseTransformPoint(Networking.LocalPlayer.GetPosition()).y; }
        string Floor() { return "level " + (P.Level == low ? 1 : P.Level == high ? 2 : -1) + ", the bar says floor " + HBTestPlayer.Var<int>(P.Hand, "floorNo", -1); }
        bool OnFloor(int id, int no) { return P.Level == id && HBTestPlayer.Var<int>(P.Hand, "floorNo", -1) == no; }
        Note("stair at " + N(x) + "," + N(y) + ", climbs " + t[st + HBSchema.S_DIR] + " degrees, run " + N(run) + ", " + N(wide) + " wide, rise " + N(rise));
        Note(P.BodySize());
        // each lane on its own: a failure in one must not hide the others
        foreach (float left in new[] { 0, wide / 2 - 0.3f, 0.3f - wide / 2 })
        {
            string name = left == 0 ? "in the middle" : left > 0 ? "near the left edge" : "near the right edge";
            yield return P.Stand(On(-0.7f, left)); yield return Wait(1);
            bool ready = Mathf.Abs(High()) < 0.2f && OnFloor(low, 1);
            Check(name + ": stands at the foot, floor 1", ready, "height " + N(High()) + ", " + Floor());
            if (!ready) continue;
            yield return P.Walk(On(run + 0.5f, left));
            float jump = Fell(); bool up = P.LastWalk.Length == 0 && High() > rise - 0.15f;
            Check(name + ": walks up to the upper floor", up, "height " + N(High()) + " of " + N(rise) + (P.LastWalk.Length > 0 ? "; " + P.LastWalk : ""));
            Check(name + ": no fall on the way up", jump < 0.3f, "dropped at most " + N(jump) + " m");
            if (!up) continue;
            yield return Wait(1.2f);
            Check(name + ": stands upstairs without falling", High() > rise - 0.15f, "height " + N(High()));
            Check(name + ": the floor worked on and the bar follow up", OnFloor(high, 2), Floor());
            yield return P.Walk(On(-0.7f, left));
            float drop = Fell(); bool down = P.LastWalk.Length == 0 && Mathf.Abs(High()) < 0.2f;
            if (!down) Picture("stairs-stuck-" + name.Split(' ').Last());
            Check(name + ": walks down again", down, "height " + N(High()) + (P.LastWalk.Length > 0 ? "; " + P.LastWalk : ""));
            Check(name + ": no fall on the way down", drop < 0.5f, "at most " + N(drop) + " m down within 0.2 m of way; the stair itself is about 0.2");
            if (!down) continue;
            yield return Wait(1.2f);
            Check(name + ": the floor worked on and the bar follow down", OnFloor(low, 1), Floor());
        }
        // to find a cause, not to pass: the way down with one thing taken away at a time
        var solid = UnityEngine.Object.FindObjectsOfType<Collider>().Where(c => c.enabled && !c.isTrigger).ToArray();
        Vector3 Local(Vector3 v) { return P.View.transform.InverseTransformPoint(v); }
        Collider[] ramp = solid.Where(c => c.transform.localEulerAngles.z > 5 && c.transform.localEulerAngles.z < 355 && c is BoxCollider).ToArray();
        Collider[] slab = solid.Where(c => { float top = Local(c.bounds.max).y, bottom = Local(c.bounds.min).y; return Mathf.Abs(top - rise) < 0.05f && bottom > rise - 0.5f && c.bounds.size.x * c.bounds.size.z > 1; }).ToArray();
        foreach (string off in new[] { "nothing", "the ramp", "the upper floor's slab" })
        {
            Collider[] gone = off == "the ramp" ? ramp : off == "the upper floor's slab" ? slab : new Collider[0];
            yield return P.Stand(P.View.transform.TransformPoint(new Vector3(x + cx * run * 0.6f, rise * 0.72f, y + cy * run * 0.6f)));
            foreach (var c in gone) c.enabled = false;
            yield return Wait(0.6f);
            yield return P.Walk(On(-0.7f, 0));
            Note("down from the middle of the stair without " + off + " (" + gone.Length + " colliders): " + (P.LastWalk.Length == 0 ? "arrives, height " + N(High()) : P.LastWalk));
            foreach (var c in gone) c.enabled = true;
        }
        Note("this is ClientSim's body. The client's walking and step height may differ");
    }

    static IEnumerator Both(IEnumerator a, IEnumerator b) { yield return a; yield return b; }

    // ---------------------------------------------------------------- strokes in detail

    /// y in mm of the one wall that runs from x 4 m to 8 m, or MinValue.
    static int WallY() { int[] t = P.Table; foreach (int o in HBTestPlayer.Records(t, HBSchema.K_WALL)) if (t[o + 4] == t[o + 6] && Mathf.Abs(t[o + 3] - t[o + 5]) == 4000) return t[o + 4]; return int.MinValue; }

    static IEnumerator Drags()
    {
        if (P.ToolIsPickup) { Check("this part is written for the tool without a pickup", false); yield break; }
        foreach (float way in new[] { 0.3f, -0.3f })
        {
            yield return EmptyPlot();
            yield return Use("wall", "4 4 > 8 4");
            Need("the wall this starts from stands", P.Count(HBSchema.K_WALL) == 1 && WallY() == 4000, Walls());
            yield return P.Stand(P.Plan(6, 1));
            float eye = P.View.transform.InverseTransformPoint(P.Eye.transform.position).y;
            yield return Use("move", "6 4 " + N(eye) + " > 6 4 " + N(eye + way));
            Check(way > 0 ? "a wall taken level, looking up pushes it away" : "a wall taken level, looking down pulls it near", way > 0 ? WallY() > 4000 : WallY() < 4000 && WallY() > 0, "y " + WallY());
        }

        yield return EmptyPlot();
        yield return Use("wall", "2 2 > 4 2"); yield return Use("wall", "5 2 > 7 2"); yield return Use("wall", "8 2 > 10 2");
        Need("three walls stand", P.Count(HBSchema.K_WALL) == 3, Walls());
        string stroke = "3 2 1.2 > 9 2 1.2";
        yield return Script().Play(P.VR ? new[] { "tile CMD_TOOL 5", "drag " + stroke } : new[] { "key Alpha6", "drag " + stroke });
        yield return Wait(0.4f);
        Check("a delete stroke across three walls takes only the one pressed", P.Count(HBSchema.K_WALL) == 2 && !HasWall(2000, 2000, 4000, 2000), Walls());

        foreach (float to in new[] { 4.6f, 4.9f })
        {
            yield return EmptyPlot();
            yield return Use("wall", "4 5 > 8 5"); yield return Use("wall", "4 3 > 8 3"); // the far one first: the near one would stand in front of it
            Need("two walls stand", P.Count(HBSchema.K_WALL) == 2 && HasWall(4000, 3000, 8000, 3000) && HasWall(4000, 5000, 8000, 5000), Walls());
            yield return P.Stand(P.Plan(6, 1));
            yield return Use("move", "6 2.92 0.4 > 6 " + N(to - 0.08f) + " 0.4"); // both ends on the wall's face: what is grabbed there stays under the crosshair
            int n = P.Count(HBSchema.K_WALL);
            Check(to < 4.8f ? "a wall let go 0.4 m before another stays apart from it" : "a wall let go 0.1 m before another becomes one with it", n == (to < 4.8f ? 2 : 1) && !HasWall(4000, 3000, 8000, 3000) && Sound(), Walls());
        }

        // from above, by the top of a wall and from far to the side: press and drag must be measured on the same surface
        yield return EmptyPlot();
        yield return Use("wall", "0 2 > 12 2");
        Need("a long wall stands", P.Count(HBSchema.K_WALL) == 1 && HasWall(0, 2000, 12000, 2000), Walls());
        yield return Use("above"); yield return P.Stand(P.Plan(8.4f, 5));
        Need("the player is above the plot", P.View.transform.InverseTransformPoint(P.Eye.transform.position).y > 6, "eye at " + N(P.View.transform.InverseTransformPoint(P.Eye.transform.position).y) + " m");
        var top = Script(); P.Trace = true;
        yield return top.Play(new[] { "desktop: key Alpha3", "vr: tile CMD_TOOL 2", "drag 1.3 2 2.4 > 3.1 2 2.4" }); yield return Wait(0.4f);
        int[] h = P.Table; var cut = HBTestPlayer.Records(h, HBSchema.K_OPENING).ToList();
        Check("from above, a window dragged 1.8 m along the top of a wall is 1.8 m wide", top.Problem.Length == 0 && cut.Count == 1 && h[cut[0] + HBSchema.O_WIDTH] == 1800, cut.Count + " windows" + (cut.Count > 0 ? ", " + h[cut[0] + HBSchema.O_WIDTH] + " wide" : "") + top.Problem);
        yield return P.Stand(P.Plan(6, -3));
        yield return Use("move", "6 2 2.44 > 6 3 2.44"); P.Trace = false;
        Check("from above, a wall dragged 1 m by its top moves 1 m", P.Count(HBSchema.K_WALL) == 1 && HasWall(0, 3000, 12000, 3000), Walls());
        yield return Use("above");
        if (P.VR) yield break;

        yield return EmptyPlot();
        yield return Use("wall", "2 3 > 10 3");
        yield return Use("furniture", "4 2.5"); yield return Wait(0.3f);
        Need("a piece is placed", P.Count(HBSchema.K_FURNITURE) == 1);
        yield return Script().Play(new[] { "key Alpha1" });
        int[] t = P.Table; int a = HBTestPlayer.Records(t, HBSchema.K_FURNITURE).FirstOrDefault();
        if (a > 0)
        {
            yield return P.Aim(P.Plan(t[a + 3] / 1000f, t[a + 4] / 1000f, t[a + HBSchema.U_H] / 2000f)); yield return P.Key(KeyCode.G); yield return Wait(0.2f);
            yield return P.Pull(P.Plan(8, 2.5f)); yield return Wait(0.4f); t = P.Table;
            var all = HBTestPlayer.Records(t, HBSchema.K_FURNITURE).ToList();
            Check("G on a piece, then a press, gives the same piece again", all.Count == 2 && t[all[0] + HBSchema.U_TYPE] == t[all[1] + HBSchema.U_TYPE] && t[all[0] + HBSchema.U_W] == t[all[1] + HBSchema.U_W], all.Count + " pieces");
        }

        foreach (float pause in new[] { 1f, 0.2f }) // the slow one first: it proves PageUp copies at all
        {
            yield return EmptyPlot();
            yield return Use("room", "2 1 > 8 6");
            Need("a room to copy", P.Count(HBSchema.K_WALL) == 4 && P.Count(HBSchema.K_LEVEL) == 1, Walls());
            yield return P.Key(KeyCode.PageUp); yield return Wait(pause); yield return P.Key(KeyCode.PageUp); yield return Wait(1);
            int n = P.Count(HBSchema.K_LEVEL); string say = n + " floors; " + P.Tag.Replace("\n", " / ");
            if (pause > 0.7f) Need("PageUp again after a second copies the floor up", n == 2 && P.Count(HBSchema.K_WALL) == 8, say); else Check("PageUp twice at once does not", n == 1, say);
            yield return Wait(4.5f);
        }
    }

    // ---------------------------------------------------------------- typing and menus

    static int Tool => HBTestPlayer.Var<int>(P.Hand, "tool", HBTestPlayer.Var<int>(P.Hand, "_tool"));

    static IEnumerator Typing()
    {
        yield return TakeTool();
        yield return OneWall();
        if (P.VR)
        {
            // the trigger still reaches the world with the Quick Menu open: whatever it did, one undo takes it back
            string was = HBTestPlayer.Print(P.Table);
            P.MenuOpens();
            yield return P.Drag(new[] { P.Plan(5, 0.5f), P.Plan(8, 0.5f) }); yield return Wait(0.4f);
            Need("a stroke made under a menu reaches the world", HBTestPlayer.Print(P.Table) != was, Walls());
            yield return Use("undo");
            Need("one undo takes it back", HBTestPlayer.Print(P.Table) == was, Walls());
            yield break;
        }
        // awake, the keys that will be typed do work
        string start = HBTestPlayer.Print(P.Table);
        yield return P.Aim(P.Plan(6, 2, 1.2f)); yield return P.Key(KeyCode.X); yield return Wait(0.4f);
        Need("awake, X deletes the wall looked at", P.Count(HBSchema.K_WALL) == 0, Walls());
        yield return P.Key(KeyCode.U); yield return Wait(0.4f);
        Need("awake, U brings it back", HBTestPlayer.Print(P.Table) == start, Walls());
        int first = Tool;
        yield return P.Key(KeyCode.Alpha3); yield return Wait(0.2f);
        Need("awake, 3 changes the tool", Tool != first, "tool " + first + " then " + Tool);
        yield return Use("build");
        foreach (string way in new[] { "Y", "Tab", "Escape", "unseen" })
        foreach (string wake in new[] { "press", "walk" })
        {
            string name = "opened by " + way + ", woken by " + wake; int tool = Tool;
            Need(name + ": starts with the one wall", HBTestPlayer.Print(P.Table) == start, Walls());
            yield return P.Aim(P.Plan(6, 2, 1.2f));
            if (way != "unseen") yield return P.Key((KeyCode)Enum.Parse(typeof(KeyCode), way));
            P.MenuOpens(); yield return HBTestPlayer.Frames(3);
            // no InputMove, InputJump or InputUse(true) from here on, only raw keys
            yield return P.Type(KeyCode.W, KeyCode.A, KeyCode.S); yield return HBTestPlayer.Frames(10);
            yield return P.Type(KeyCode.X, KeyCode.U, KeyCode.Space, KeyCode.Alpha1, KeyCode.Alpha3, KeyCode.Alpha6, KeyCode.D, KeyCode.Q, KeyCode.E, KeyCode.T, KeyCode.G, KeyCode.N, KeyCode.B, KeyCode.F, KeyCode.PageUp, KeyCode.X, KeyCode.Backspace, KeyCode.Backspace);
            yield return P.Scroll(2);
            yield return P.Type(KeyCode.Return); yield return Wait(0.4f);
            Need(name + ": typing leaves the house alone", HBTestPlayer.Print(P.Table) == start, Walls());
            Check(name + ": typing leaves the tool alone", Tool == tool, "tool " + tool + " then " + Tool);
            if (wake == "press")
            {
                yield return P.Drag(new[] { P.Plan(3, 0), P.Plan(5, 0) }); yield return Wait(0.3f);
                Need(name + ": the stroke that wakes it does not build", HBTestPlayer.Print(P.Table) == start && State < 3, Walls() + ", state " + State);
            }
            else { yield return P.Walk(P.Plan(6.5f, -3)); yield return P.Walk(P.Plan(6, -3)); }
            yield return Use("delete", "6 2 1.2"); yield return Wait(0.2f);
            Need(name + ": keys work again", P.Count(HBSchema.K_WALL) == 0, Walls());
            yield return Use("undo"); yield return Wait(0.2f);
        }
        Check("undo worked to the end", HBTestPlayer.Print(P.Table) == start, Walls());
    }

    // ---------------------------------------------------------------- what the real client may do to us

    static IEnumerator Tough()
    {
        yield return TakeTool();
        foreach (bool tap in new[] { false, true }) // the drag first: it proves the press reaches the wall
        {
            float turn = P.VR ? (tap ? 2.0f : 3.2f) : (tap ? 1.2f : 2.0f);
            yield return OneWall(); yield return P.Stand(P.Plan(6, 0)); yield return Use("build");
            string was = HBTestPlayer.Print(P.Table);
            P.Wobble = turn; yield return P.Pull(P.Plan(6, 2, 0.4f)); P.Wobble = 0; yield return Wait(0.3f);
            Need("the test player really slipped by " + turn + " degrees", Mathf.Abs(P.Slipped - turn) < 0.3f, P.Slipped.ToString("F2"));
            bool same = HBTestPlayer.Print(P.Table) == was;
            Need(tap ? "a click that slips " + turn + " degrees is still a click" : "a slip of " + turn + " degrees is a drag", same == tap, Walls());
        }

        yield return OneWall();
        P.Quick = true; yield return Use("door", "6 2 1.2"); P.Quick = false; yield return Wait(0.3f);
        Check("press and release in one frame is a click", P.Count(HBSchema.K_OPENING) == 1, P.Count(HBSchema.K_OPENING) + " openings");

        yield return EmptyPlot();
        P.Hitch = 300; yield return Use("wall", "4 2 > 8 2"); P.Hitch = 0;
        Check("a frame of 300 ms in the middle of a stroke does no harm", Only(), Walls());

        if (!P.VR)
        {
            yield return Use("build"); int from = Tool;
            yield return P.Roll(0.3f, 5); yield return Wait(0.3f);
            Check("a free-spinning wheel (5 x 0.3 notch) changes the tool once", Tool != from, "tool " + from + " became " + Tool);
            yield return Use("build");
            yield return P.Roll(5, 1); yield return Wait(0.6f);
            Check("5 notches in one frame change the tool", Tool != from, "tool " + from + " became " + Tool);
            yield return Use("build");
        }

        // where the old slab lay: outside walls must be outside walls
        if (_controls.ContainsKey("room"))
        {
            yield return EmptyPlot();
            yield return P.Stand(P.Plan(6, -4));
            yield return Use("room", "0 0 > 12 9");
            int[] t = P.Table; var walls = HBTestPlayer.Records(t, HBSchema.K_WALL).ToList();
            Need("a room from an empty plot: four walls, all of them outside walls", walls.Count == 4 && walls.All(o => t[o + HBSchema.W_ROLE] == HBSchema.ROLE_EXTERIOR), walls.Count + " walls, " + walls.Count(o => t[o + HBSchema.W_ROLE] == HBSchema.ROLE_EXTERIOR) + " outside");
            yield return Use("door", "2 0 1.2"); t = P.Table;
            Check("its first door is a front door", HBTestPlayer.Records(t, HBSchema.K_OPENING).Any(o => t[o + HBSchema.O_TYPE] == HBSchema.OP_ENTRY), P.Count(HBSchema.K_OPENING) + " openings");
        }
        else Note("no control 'room': outside walls were not tested");

        // up the example's stairs with building on
        P.House.SendCustomEvent("_LoadSample"); yield return Wait(2);
        yield return HBTestPlayer.Until(() => HBTestPlayer.Var<int>(P.View, "_phase") == 0, 20);
        int[] h = P.Table; int low = P.Level;
        Need("the example has stairs", P.Count(HBSchema.K_STAIR) > 0);
        int st = HBTestPlayer.Records(h, HBSchema.K_STAIR).First();
        float x = h[st + 3] / 1000f, y = h[st + 4] / 1000f, run = h[st + HBSchema.S_RUN] / 1000f, dir = h[st + HBSchema.S_DIR] * Mathf.Deg2Rad;
        int up = HBTestPlayer.Records(h, HBSchema.K_LEVEL).OrderBy(o => h[o + HBSchema.LV_ELEV]).Last();
        float rise = h[up + HBSchema.LV_ELEV] / 1000f;
        Vector3 foot = P.Plan(x - Mathf.Cos(dir) * 0.6f, y - Mathf.Sin(dir) * 0.6f), top = P.Plan(x + Mathf.Cos(dir) * (run + 0.5f), y + Mathf.Sin(dir) * (run + 0.5f));
        yield return P.Stand(foot); yield return Wait(0.5f);
        yield return P.Walk(top); yield return Wait(1.2f);
        float at = P.View.transform.InverseTransformPoint(Networking.LocalPlayer.GetPosition()).y;
        Picture("up-the-stairs");
        Need("the stairs can be walked up", at > rise - 0.15f, "at " + at.ToString("F2") + " m of " + rise.ToString("F2") + (P.LastWalk.Length > 0 ? ", " + P.LastWalk : ""));
        Check("the floor worked on follows the feet", P.Level == h[up], "still level " + (P.Level == low ? "1" : P.Level.ToString()));
        yield return Wait(1);
        at = P.View.transform.InverseTransformPoint(Networking.LocalPlayer.GetPosition()).y;
        Check("and the player does not fall through", at > rise - 0.15f, "at " + at.ToString("F2") + " m");
    }

    static IEnumerator LookAround()
    {
        for (int i = 0; i < 10; i++) yield return P.Aim(P.Plan(1 + i, i % 3 * 2, i % 2 * 1.2f));
    }
}
