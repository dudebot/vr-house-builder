// Batch-mode checks for the Worlds project. Lives in Assets/Editor.
// Nothing here signs in to VRChat or uploads anything.
using System;
using System.IO;
using System.Linq;
using UdonSharp;
using UdonSharp.Compiler;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ProjectChecks
{
    // -executeMethod ProjectChecks.Configure
    // The SDK does this itself when the editor is opened by hand, but not in batch mode.
    public static void Configure()
    {
        Run("Configure", () =>
        {
            VRC.Editor.EnvConfig.ConfigurePlayerSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[ProjectChecks] defines: " + PlayerSettings.GetScriptingDefineSymbolsForGroup(EditorUserBuildSettings.selectedBuildTargetGroup));
        });
    }

    // -executeMethod ProjectChecks.CompileUdon
    public static void CompileUdon()
    {
        Run("CompileUdon", () =>
        {
            UdonSharpProgramAsset.UdonSharpCheckAbsent();
            UdonSharpCompilerV1.CompileSync();
            int programs = AssetDatabase.FindAssets("t:UdonSharpProgramAsset").Length;
            if (UdonSharpProgramAsset.AnyUdonSharpScriptHasError())
                throw new Exception("UdonSharp reported errors");
            Debug.Log($"[ProjectChecks] UdonSharp clean, {programs} program assets");
        });
    }

    // -executeMethod ProjectChecks.BuildSceneBundle -buildTarget Android -checkScene Assets/X.unity
    // Builds the scene as an asset bundle for the active target, the same kind of file a world is.
    public static void BuildSceneBundle()
    {
        Run("BuildSceneBundle", () =>
        {
            string scene = Arg("-checkScene") ?? throw new Exception("missing -checkScene");
            BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
            string dir = $"Builds/check-{target}";
            Directory.CreateDirectory(dir);
            var build = new AssetBundleBuild
            {
                assetBundleName = Path.GetFileNameWithoutExtension(scene).ToLowerInvariant() + ".check",
                assetNames = new[] { scene }
            };
            var manifest = BuildPipeline.BuildAssetBundles(dir, new[] { build },
                BuildAssetBundleOptions.ForceRebuildAssetBundle | BuildAssetBundleOptions.StrictMode, target);
            if (manifest == null || manifest.GetAllAssetBundles().Length != 1)
                throw new Exception("bundle build failed");
            long size = new FileInfo(Path.Combine(dir, build.assetBundleName)).Length;
            Debug.Log($"[ProjectChecks] {target} bundle built from {scene}, {size / 1024f / 1024f:F2} MB");
        });
    }

    static void Run(string name, Action body)
    {
        try
        {
            body();
            Debug.Log($"[ProjectChecks] {name} PASS");
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogError($"[ProjectChecks] {name} FAIL: {e}");
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }

    static string Arg(string key)
    {
        string[] a = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(a, key);
        return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
    }
}
