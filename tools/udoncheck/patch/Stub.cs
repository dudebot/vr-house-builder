using System;using System.IO;using System.Linq;using System.Collections.Generic;using Mono.Cecil;
// Writes empty stand-in assemblies for Unity packages the SDK mentions but this project never uses.
static class Stub{public static void Make(string[] dirs,string dst,string[] names){
 var asm=names.ToDictionary(n=>n,n=>AssemblyDefinition.CreateAssembly(new AssemblyNameDefinition(n,new Version(1,0,0,0)),n,ModuleKind.Dll));
 var core=ModuleDefinition.ReadModule(Path.Combine(dst,"UnityEngine.CoreModule.dll"));var mb=core.GetType("UnityEngine.MonoBehaviour");
 var made=new Dictionary<string,TypeDefinition>();var vt=new HashSet<string>();
 var mods=dirs.SelectMany(d=>Directory.GetFiles(d,"*.dll")).Select(f=>{try{return ModuleDefinition.ReadModule(f);}catch{return null;}}).Where(m=>m!=null).ToList();
 void See(TypeReference t){if(t==null)return;if(t is GenericInstanceType g){foreach(var x in g.GenericArguments)See(x);if(g.IsValueType)vt.Add(g.ElementType.FullName);See(g.ElementType);return;}if(t is TypeSpecification s){See(s.ElementType);return;}if(t.IsValueType)vt.Add(t.FullName);}
 foreach(var m in mods)foreach(var t in m.GetTypes()){foreach(var f in t.Fields)See(f.FieldType);foreach(var x in t.Methods){See(x.ReturnType);foreach(var p in x.Parameters)See(p.ParameterType);if(x.HasBody){foreach(var v in x.Body.Variables)See(v.VariableType);}}}
 foreach(var m in mods)foreach(var r in m.GetMemberReferences()){See(r.DeclaringType);if(r is MethodReference q){See(q.ReturnType);foreach(var p in q.Parameters)See(p.ParameterType);}}
 TypeDefinition Def(TypeReference r){if(made.TryGetValue(r.FullName,out var d))return d;var scope=r;while(scope.DeclaringType!=null)scope=scope.DeclaringType;if(!asm.TryGetValue(scope.Scope.Name.Replace(".dll",""),out var a))return null;
  bool v=vt.Contains(r.FullName);bool attr=r.Name.EndsWith("Attribute");var mm=a.MainModule;bool iface=r.Name.Length>1&&r.Name[0]=='I'&&char.IsUpper(r.Name[1])&&!v;
  var bt=iface?null:v?mm.ImportReference(typeof(ValueType)):attr?mm.ImportReference(typeof(Attribute)):r.Name.Contains("Cinemachine")||r.Name.StartsWith("NavMesh")||r.Name.StartsWith("PostProcess")?mm.ImportReference(mb):mm.TypeSystem.Object;
  d=new TypeDefinition(r.DeclaringType==null?r.Namespace:"",r.Name,(r.DeclaringType==null?TypeAttributes.Public:TypeAttributes.NestedPublic)|(iface?TypeAttributes.Interface|TypeAttributes.Abstract:TypeAttributes.Class|(v?TypeAttributes.Sealed|TypeAttributes.SequentialLayout:0)),bt);
  foreach(var gp in r.GenericParameters)d.GenericParameters.Add(new GenericParameter(gp.Name,d));
  if(r.GenericParameters.Count==0&&r.Name.Contains('`'))for(int i=0;i<int.Parse(r.Name.Split('`')[1]);i++)d.GenericParameters.Add(new GenericParameter("T"+i,d));
  made[r.FullName]=d;if(r.DeclaringType!=null)Def(r.DeclaringType)?.NestedTypes.Add(d);else mm.Types.Add(d);return d;}
 foreach(var m in mods)foreach(var r in m.GetTypeReferences())Def(r);
 foreach(var a in asm)a.Value.Write(Path.Combine(dst,a.Key+".dll"));Console.WriteLine($"stub assemblies: {asm.Count}, types: {made.Count}");}}
