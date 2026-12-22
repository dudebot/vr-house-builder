// Stand-ins for the parts of the Unity editor and of UdonSharp's editor layer that the
// UdonSharp compiler touches. The compiler itself is the unmodified SDK source.
using System;
using System.Collections.Generic;
using UdonSharp.Compiler;
using VRC.Udon.Common.Interfaces;

namespace UnityEditor
{
    internal static class AssetDatabase
    {
        public static string[] FindAssets(string f) => Array.Empty<string>();
        public static string GUIDToAssetPath(string g) => g;
        public static T LoadAssetAtPath<T>(string p) where T : class => null;
        public static string GetAssetPath(object o) => (o as UdonSharp.UdonSharpProgramAsset)?.path ?? "";
        public static string GetAssetPath(int o) => "";
    }
}
namespace VRC.Udon.Editor
{
    internal sealed class UdonEditorManager
    {
        public static readonly UdonEditorManager Instance = new UdonEditorManager();
        public void GetNodeRegistries() { }
    }
}
namespace UdonSharp
{
    internal sealed class UdonSharpProgramAsset : UnityEngine.Object
    {
        public string path;
        public UnityEditor.MonoScript sourceCsScript;
        public Type scriptClass;
        public UdonSharp.BehaviourSyncMode behaviourSyncMode;
        public Dictionary<string, UdonSharp.Compiler.FieldDefinition> fieldDefinitions;
        public long scriptID;
        public string uasm;
        public IUdonProgram program;
        public object networkMetadata;
        public UdonSharpProgramVersion CompiledVersion { get; set; }
        public static UdonSharpProgramAsset[] GetAllUdonSharpPrograms() => Array.Empty<UdonSharpProgramAsset>();
        public Type GetClass() => scriptClass;
        public void AssembleCsProgram(string s, uint heap) { uasm = s; program = UdonSharp.Compiler.Udon.CompilerUdonInterface.Assemble(s, heap); }
        public void SetUdonAssembly(string s) { }
        public void SetNetworkCallingMetadata(object o) { networkMetadata = o; }
        public IUdonProgram GetRealProgram() => program;
        public void ApplyProgram() { }
    }
    internal enum UdonSharpProgramVersion { CurrentVersion }
    internal static class UdonSharpSettings
    {
        public static IEnumerable<string> FilterBlacklistedPaths(IEnumerable<string> p) => p;
    }
}
namespace UdonSharpEditor
{
    internal static class UdonSharpEditorManager
    {
        public static bool ConstructorWarningsDisabled;
        public static void RunPostBuildSceneFixup() { }
    }
}

namespace UdonSharp.Compiler
{
    internal sealed class UdonSharpEditorCache
    {
        internal struct CompileDiagnostic { public DiagnosticSeverity severity; public string file; public int line; public int character; public string message; }
        public enum DebugInfoType { Editor, Client }
        public static readonly UdonSharpEditorCache Instance = new UdonSharpEditorCache();
        public CompileDiagnostic[] LastCompileDiagnostics;
        public DebugInfoType LastBuildType;
        public void SetUASMStr(UdonSharpProgramAsset a, string s) { }
        public void SetDebugInfo(UdonSharpProgramAsset a, DebugInfoType t, object o) { }
        public void RehashAllScripts() { }
    }
}
namespace UdonSharp.Serialization
{
    // Only reached by behaviours whose field initialisers hold jagged arrays or user types.
    internal interface IValueStorage { object Value { get; set; } }
    internal sealed class SimpleValueStorage<T> : IValueStorage { public T Value; object IValueStorage.Value { get => Value; set => Value = (T)value; } }
    internal sealed class Serializer
    {
        public static Serializer CreatePooled(Type t) => throw new NotSupportedException("field initialiser of type " + t + " needs the Unity editor");
        public void WriteWeak(object storage, object value) { }
        public Type GetUdonStorageType() => typeof(object);
    }
}
