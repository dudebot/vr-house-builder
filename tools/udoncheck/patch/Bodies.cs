using System;using System.IO;using System.Linq;using System.Collections.Generic;using Mono.Cecil;using Mono.Cecil.Cil;
// The compiler and the VM really use Unity's maths types, so those get their true method bodies,
// copied from a full UnityEngine.dll. A stub returning 0 from Mathf.Max once broke the compiler quietly.
static class Bodies{public static int Copy(ModuleDefinition dst,string full){
 var src=ModuleDefinition.ReadModule(full);int n=0;
 var names=new HashSet<string>{"UnityEngine.Mathf","UnityEngine.Vector2","UnityEngine.Vector3","UnityEngine.Vector4","UnityEngine.Color","UnityEngine.Color32","UnityEngine.Vector2Int","UnityEngine.Vector3Int","UnityEngineInternal.MathfInternal"};
 TypeReference Ty(TypeReference t){if(t is ArrayType a)return new ArrayType(Ty(a.ElementType));if(t is ByReferenceType b)return new ByReferenceType(Ty(b.ElementType));if(t.Scope==src||t.Scope.Name==src.Name)return dst.GetType(t.FullName)??throw new NotSupportedException();return t is GenericParameter?throw new NotSupportedException():dst.ImportReference(t);}
 foreach(var name in names){var st=src.GetType(name);var dt=dst.GetType(name);if(st==null||dt==null)continue;
  foreach(var sm in st.Methods.Where(x=>x.HasBody&&!x.Body.HasExceptionHandlers)){var dm=dt.Methods.FirstOrDefault(x=>x.FullName==sm.FullName);if(dm==null)continue;
   try{var ops=new List<Instruction>();var map=new Dictionary<Instruction,Instruction>();var body=new MethodBody(dm){InitLocals=true,MaxStackSize=sm.Body.MaxStackSize};
    foreach(var v in sm.Body.Variables)body.Variables.Add(new VariableDefinition(Ty(v.VariableType)));
    foreach(var i in sm.Body.Instructions){object o=i.Operand;
     if(o is TypeReference t)o=Ty(t);
     else if(o is FieldReference f){if(f.DeclaringType.Scope.Name==src.Name)o=dst.GetType(f.DeclaringType.FullName)?.Fields.FirstOrDefault(x=>x.Name==f.Name)??throw new NotSupportedException();else o=dst.ImportReference(f);}
     else if(o is MethodReference m){if(m is GenericInstanceMethod)throw new NotSupportedException();if(m.DeclaringType.Scope.Name==src.Name)o=dst.GetType(m.DeclaringType.FullName)?.Methods.FirstOrDefault(x=>x.FullName==m.FullName)??throw new NotSupportedException();else o=dst.ImportReference(m);}
     else if(o is VariableDefinition vd)o=body.Variables[vd.Index];else if(o is ParameterDefinition pd)o=pd.Index<0?throw new NotSupportedException():dm.Parameters[pd.Index];
     var c=Instruction.Create(OpCodes.Nop);c.OpCode=i.OpCode;c.Operand=o;map[i]=c;ops.Add(c);}
    foreach(var c in ops){if(c.Operand is Instruction j)c.Operand=map[j];else if(c.Operand is Instruction[] js)c.Operand=js.Select(x=>map[x]).ToArray();body.Instructions.Add(c);}
    dm.IsInternalCall=false;dm.IsIL=true;dm.IsManaged=true;dm.Body=body;n++;}catch(NotSupportedException){}}}
 return n;}}
