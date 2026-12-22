using System;using System.IO;using System.Linq;using Mono.Cecil;using Mono.Cecil.Cil;
// Unity's reference assemblies declare native methods. Outside Unity there is no native side, and
// .NET refuses to load such types, so each native method becomes "return default". Bodies the reference
// assemblies stripped to "throw null" get the same; struct constructors store their arguments.
static class P{static int Main(string[] a){if(a[0]=="stub"){Stub.Make(a[2].Split(','),a[1],a.Skip(3).ToArray());return 0;}string src=a[0],dst=a[1];Directory.CreateDirectory(dst);int n=0,empty=0;
 foreach(var f in Directory.GetFiles(src,"*.dll")){var r=new DefaultAssemblyResolver();r.AddSearchDirectory(src);
  var m=ModuleDefinition.ReadModule(f,new ReaderParameters{AssemblyResolver=r});
  foreach(var t in m.GetTypes()){
  if(t.FullName is "UnityEngine.MonoBehaviour" or "UnityEngine.Behaviour" or "UnityEngine.Component" or "UnityEngine.Object")foreach(var fd in t.Fields)if(!fd.IsStatic)fd.IsPrivate=true; // widened too; UdonSharp would try to copy them
  foreach(var x in t.Methods){
   if(x.IsVirtual&&!x.Name.Contains("Dispose")&&t.Name.StartsWith("DownloadHandler"))x.IsFamily=true; // the reference build widened these; the SDK overrides them as protected
   if(x.IsAbstract||x.IsRuntime)continue;
   bool native=x.IsInternalCall||x.IsPInvokeImpl||(x.HasBody&&(x.Body.Instructions.Count==0||(x.Body.Instructions.Count==2&&x.Body.Instructions[0].OpCode==OpCodes.Ldnull&&x.Body.Instructions[1].OpCode==OpCodes.Throw)));
   if(!native){if(x.HasBody&&x.Body.Instructions.Count<=1)empty++;continue;}
   x.IsInternalCall=false;x.PInvokeInfo=null;x.IsPInvokeImpl=false;x.IsIL=true;x.IsManaged=true;n++;
   var b=new MethodBody(x);x.Body=b;var il=b.GetILProcessor();
   foreach(var p in x.Parameters.Where(p=>p.ParameterType.IsByReference)){il.Emit(OpCodes.Ldarg,p);il.Emit(OpCodes.Initobj,((ByReferenceType)p.ParameterType).ElementType);}
   if(x.IsConstructor&&!x.IsStatic&&t.IsValueType)foreach(var p in x.Parameters){var fd=t.Fields.FirstOrDefault(q=>!q.IsStatic&&q.Name.TrimStart('m','_').ToLower()==p.Name.ToLower()&&q.FieldType.FullName==p.ParameterType.FullName);if(fd!=null){il.Emit(OpCodes.Ldarg_0);il.Emit(OpCodes.Ldarg,p);il.Emit(OpCodes.Stfld,fd);}}
   if(x.IsConstructor&&!x.IsStatic&&!t.IsValueType&&t.BaseType!=null){var bc=t.BaseType.Resolve()?.Methods.FirstOrDefault(q=>q.IsConstructor&&!q.IsStatic&&q.Parameters.Count==0);if(bc!=null){il.Emit(OpCodes.Ldarg_0);il.Emit(OpCodes.Call,m.ImportReference(bc));}}
   if(x.ReturnType.FullName!="System.Void"){if(x.ReturnType.IsByReference||x.ReturnType.IsPointer){il.Emit(OpCodes.Ldc_I4_0);il.Emit(OpCodes.Conv_U);}else{var v=new VariableDefinition(x.ReturnType);b.Variables.Add(v);b.InitLocals=true;il.Emit(OpCodes.Ldloca,v);il.Emit(OpCodes.Initobj,x.ReturnType);il.Emit(OpCodes.Ldloc,v);}}
   il.Emit(OpCodes.Ret);}}
  if(Path.GetFileName(f)=="UnityEngine.CoreModule.dll"&&a.Length>2)Console.WriteLine("real maths bodies: "+Bodies.Copy(m,a[2]));
  m.Write(Path.Combine(dst,Path.GetFileName(f)));
}
 Console.WriteLine($"native methods stubbed: {n}, tiny bodies: {empty}");return 0;}}
