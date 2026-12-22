using System.Collections.Generic;
using System.IO;
using System.Linq;
using UdonSharp;
using UnityEditor;
using UnityEngine;

/// A fresh project has no program assets for our scripts, and then a compile check passes without having
/// looked at them. Every test starts here: one compiled Udon program for each file in Scripts/, or no run.
public static class HBTestGuard
{
    const string Scripts = "Assets/HouseBuilder/Scripts";

    public static List<string> Problems()
    {
        var wrong = new List<string>();
        AssetDatabase.Refresh();
        UdonSharp.Compiler.UdonSharpCompilerV1.CompileSync();
        if (UdonSharpProgramAsset.AnyUdonSharpScriptHasError()) wrong.Add("UdonSharp reports compile errors");
        var programs = UdonSharpProgramAsset.GetAllUdonSharpPrograms().Where(p => p != null && p.sourceCsScript != null).ToArray();
        string[] files = Directory.GetFiles(Scripts, "*.cs").Select(p => p.Replace('\\', '/')).ToArray();
        if (files.Length == 0) wrong.Add("no scripts found in " + Scripts);
        foreach (string file in files)
        {
            var p = programs.FirstOrDefault(x => AssetDatabase.GetAssetPath(x.sourceCsScript) == file);
            if (p == null) wrong.Add(file + " has no Udon program asset: run HouseBuilderScene.MakePrograms -quit first");
            else if (p.GetRealProgram() == null) wrong.Add(file + " has a program asset but no compiled program");
        }
        if (wrong.Count == 0) Debug.Log("[PlayTest] ok   " + files.Length + " scripts, each with a compiled Udon program (" + programs.Length + " program assets in the project)");
        return wrong;
    }

    /// True when the test may start. In batch mode Unity ends here with code 1 when it may not.
    public static bool Ready()
    {
        var wrong = Problems();
        foreach (string w in wrong) Debug.LogError("[PlayTest] FAIL " + w);
        if (wrong.Count == 0) return true;
        if (Application.isBatchMode) EditorApplication.Exit(1);
        return false;
    }

    /// -executeMethod HBTestGuard.Check
    public static void Check() { if (Ready() && Application.isBatchMode) EditorApplication.Exit(0); }
}
