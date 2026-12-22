using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.CodeAnalysis;
using UdonSharp;
using UdonSharp.Compiler;

static class Program
{
    static string Bin => AppContext.BaseDirectory;

    static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "dump") { Dump(args[1]); return 0; }
        foreach (string dll in Directory.GetFiles(Bin, "*.dll")) { try { Assembly.LoadFrom(dll); } catch { } }
        var files = args.Where(a => a.EndsWith(".cs")).Select(Path.GetFullPath).ToList();
        var ctx = Build(files, out var assets);
        foreach (var d in ctx.Diagnostics) Console.WriteLine($"{d.Severity}: {d.Location?.GetLineSpan()} {d.Message}");
        if (ctx.ErrorCount > 0) return 1;
        foreach (var a in assets) Console.WriteLine($"{Path.GetFileName(a.path)}: uasm {a.uasm.Length} chars");
        if (args.Contains("--compare")) return Compare.Run(assets.First(a => a.path.EndsWith("KernelProbe.cs")), args.Where(a => a.EndsWith(".bin")).ToArray());
        if (args.Contains("--run")) foreach (var a in assets)
        {
            var client = new VRC.Udon.ClientBindings.UdonClientInterface();
            var vm = client.ConstructUdonVM(); vm.LoadProgram(a.program);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            vm.SetProgramCounter(a.program.EntryPoints.GetAddressFromSymbol("Run"));
            uint r = vm.Interpret();
            Console.WriteLine($"Run -> {r} in {sw.Elapsed.TotalMilliseconds:F1} ms");
            foreach (var n in a.program.SymbolTable.GetSymbols().Where(x => !x.StartsWith("__"))) Console.WriteLine($"  {n} = {vm.InspectHeap().GetHeapVariable(a.program.SymbolTable.GetAddressFromSymbol(n))}");
        }
        return 0;
    }

    static CompilationContext Build(List<string> files, out List<UdonSharpProgramAsset> assets)
    {
        var user = LoadUserAssembly(files);
        var opt = new UdonSharpCompileOptions { IsEditorBuild = false, DisableLogging = true };
        var ctx = new CompilationContext(opt);
        var t = typeof(UdonSharpCompilerV1);
        var infoT = t.GetNestedType("ProgramAssetInfo", BindingFlags.NonPublic);
        var dictT = typeof(Dictionary<,>).MakeGenericType(typeof(string), infoT);
        var dict = (System.Collections.IDictionary)Activator.CreateInstance(dictT);
        assets = new List<UdonSharpProgramAsset>();
        foreach (var f in files)
        {
            if (!File.ReadAllText(f).Contains(": UdonSharpBehaviour")) continue;
            var a = (UdonSharpProgramAsset)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(UdonSharpProgramAsset));
            a.path = f; a.scriptClass = user.GetTypes().First(x => x.Name == Path.GetFileNameWithoutExtension(f));
            var info = Activator.CreateInstance(infoT, true);
            infoT.GetField("programAsset").SetValue(info, a); infoT.GetField("scriptClass").SetValue(info, a.scriptClass);
            dict[f] = info; assets.Add(a);
        }
        UseLibrary();
        var sa = new CompilationContext.ScriptAssembly();
        sa.SourceFiles.AddRange(files);
        sa.SourceFiles.AddRange(Directory.GetFiles(Path.Combine(Bin, "../../../../../../.cache/udon/worlds/Integrations/UdonSharp/Runtime/Libraries"), "*.cs", SearchOption.AllDirectories));
        sa.Defines.AddRange(new[] { "UDONSHARP", "COMPILER_UDONSHARP", "UNITY_2022_3_OR_NEWER", "UNITY_ANDROID" });
        // CurrentJob is read for compile options while emitting
        var jobT = t.GetNestedType("CompileJob", BindingFlags.NonPublic);
        var job = Activator.CreateInstance(jobT, true);
        foreach (var m in jobT.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
        {
            if (m.Name == "Context") Set(m, job, ctx);
            if (m.Name == "CompileOptions") Set(m, job, opt);
        }
        var cj = t.GetMember("CurrentJob", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static)[0];
        Set(cj, null, job);
        var compile = t.GetMethods(BindingFlags.NonPublic | BindingFlags.Static).First(m => m.Name == "Compile" && m.GetParameters().Length == 3);
        compile.Invoke(null, new object[] { ctx, dict, new[] { sa } });
        return ctx;
    }

    // Unity has already compiled and loaded the scripts before UdonSharp runs; do the same.
    static Assembly LoadUserAssembly(List<string> files)
    {
        var refs = AppDomain.CurrentDomain.GetAssemblies().Where(x => !x.IsDynamic && x.Location != "").Select(x => MetadataReference.CreateFromFile(x.Location));
        var parse = Microsoft.CodeAnalysis.CSharp.CSharpParseOptions.Default.WithLanguageVersion(Microsoft.CodeAnalysis.CSharp.LanguageVersion.CSharp9).WithPreprocessorSymbols("UDONSHARP", "UNITY_2022_3_OR_NEWER");
        var c = Microsoft.CodeAnalysis.CSharp.CSharpCompilation.Create("Assembly-CSharp", files.Select(f => Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree.ParseText(File.ReadAllText(f), parse, f)), refs, new Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        string dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "udoncheck-" + Guid.NewGuid().ToString("N"))).FullName;
        string dll = Path.Combine(dir, "Assembly-CSharp.dll");
        var r = c.Emit(dll);
        if (!r.Success) { foreach (var d in r.Diagnostics.Where(x => x.Severity == Microsoft.CodeAnalysis.DiagnosticSeverity.Error)) Console.WriteLine(d); Environment.Exit(1); }
        AppDomain.CurrentDomain.ProcessExit += (_, _) => { try { Directory.Delete(dir, true); } catch { } };
        return Assembly.LoadFrom(dll);
    }

    // UdonSharp.Lib holds helpers written in U# themselves; Unity lists it as a U# assembly to compile from source.
    static void UseLibrary()
    {
        const BindingFlags any = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
        var ui = typeof(UdonSharp.Compiler.Udon.CompilerUdonInterface);
        ui.GetMethod("AssemblyCacheInit", any).Invoke(null, null);
        var lib = AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "UdonSharp.Lib");
        var list = ui.GetProperty("UdonSharpAssemblies", any);
        list.SetValue(null, ((System.Collections.Immutable.ImmutableArray<Assembly>)list.GetValue(null)).Add(lib));
        ((HashSet<Assembly>)ui.GetProperty("ExternAssemblySet", any).GetValue(null)).Remove(lib);
        typeof(CompilationContext).GetField("_udonSharpAssemblyNames", any).SetValue(null, new HashSet<string> { "UdonSharp.Lib" });
    }

    static void Set(MemberInfo m, object o, object v)
    {
        if (m is PropertyInfo p) p.SetValue(o, v); else if (m is FieldInfo f) f.SetValue(o, v);
    }

    static void Dump(string name)
    {
        foreach (string dll in Directory.GetFiles(Bin, "VRC*.dll"))
        {
            Type[] ts; try { ts = Assembly.LoadFrom(dll).GetTypes(); } catch (ReflectionTypeLoadException e) { ts = e.Types.Where(x => x != null).ToArray(); } catch { continue; }
            foreach (var t in ts.Where(x => x.Name == name))
            {
                Console.WriteLine($"{Path.GetFileName(dll)} {t.FullName} : {t.BaseType} {string.Join(",", t.GetInterfaces().Select(i => i.Name))}");
                foreach (var m in t.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)) Console.WriteLine("   " + m.MemberType + " " + m);
            }
        }
    }
}
