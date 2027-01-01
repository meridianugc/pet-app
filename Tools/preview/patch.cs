using System; using System.Collections.Generic; using System.IO; using System.Linq; using Mono.Cecil; using Mono.Cecil.Cil;
/// Rewrites Unity's own dlls so they run without the engine: every call into the engine returns nothing, and the ones Shim.cs
/// has an answer for go there. patch.exe <unity dlls> <shim.dll> <game.dll> <out folder>
class Patch
{
    static HashSet<string> done = new HashSet<string>();
    static void Main(string[] a)
    {
        var res = new DefaultAssemblyResolver(); res.AddSearchDirectory(a[0]); res.AddSearchDirectory(Path.GetDirectoryName(a[1])); res.AddSearchDirectory(a[4]); foreach (var d in new[] { "4.5/Facades", "4.5", "net_4_x-linux", "net_4_x-linux/Facades" }) if (Directory.Exists(a[6] + "/" + d)) res.AddSearchDirectory(a[6] + "/" + d); var rp = new ReaderParameters { AssemblyResolver = res };
        var shim = ModuleDefinition.ReadModule(a[1], rp); var hooks = new Dictionary<string, List<MethodDefinition>>();
        foreach (var t in shim.Types) { var at = t.CustomAttributes.FirstOrDefault(x => x.AttributeType.Name == "ForAttribute"); if (at == null) continue; hooks[(string)at.ConstructorArguments[0].Value] = t.Methods.Where(m => m.IsStatic && m.IsPublic && !m.IsConstructor).ToList(); }
        var miss = shim.GetType("Shim").Methods.First(m => m.Name == "Miss");
        var files = Directory.GetFiles(a[0], "UnityEngine*.dll").Where(f => new FileInfo(f).Length > 0).Concat(new[] { a[2], a[5] }).ToList();
        foreach (var f in files)
        {
            var mod = ModuleDefinition.ReadModule(f, rp); foreach (var t in mod.GetTypes()) Fix(mod, t, hooks, miss);
            foreach (var t in mod.GetTypes()) if (hooks.TryGetValue(t.FullName, out var hs)) foreach (var h in hs) Hook(mod, t, h);
            mod.Write(Path.Combine(a[3], Path.GetFileName(f)));
        }
        foreach (var kv in hooks) foreach (var h in kv.Value) if (!done.Contains(h.FullName)) Console.WriteLine("no such method: " + kv.Key + " " + h.Name + "(" + string.Join(",", h.Parameters.Select(p => p.ParameterType.Name)) + ")");
    }
    static void Fix(ModuleDefinition mod, TypeDefinition t, object hooks, MethodDefinition miss)
    {
        foreach (var m in t.Methods)
        {
            bool marshal = t.FullName.EndsWith("MarshalledUnityObject") && m.ReturnType.FullName == "System.IntPtr";
            if (!marshal && (m.HasBody || m.IsAbstract || (m.IsRuntime && t.BaseType != null && t.BaseType.Name == "MulticastDelegate"))) continue;
            m.IsInternalCall = false; if (m.IsPInvokeImpl) { m.PInvokeInfo = null; m.IsPInvokeImpl = false; } m.IsRuntime = false; m.ImplAttributes = MethodImplAttributes.IL; m.Body = new MethodBody(m) { InitLocals = true }; var il = m.Body.GetILProcessor();
            if (marshal) { il.Emit(OpCodes.Ldc_I4_1); il.Emit(OpCodes.Conv_I); il.Emit(OpCodes.Ret); continue; }
            il.Emit(OpCodes.Ldstr, t.FullName + "." + m.Name); il.Emit(OpCodes.Call, mod.ImportReference(miss));
            if (m.ReturnType.FullName != "System.Void") { var rt = m.ReturnType; if (rt is RequiredModifierType rq) rt = rq.ElementType; m.Body.Variables.Add(new VariableDefinition(rt)); il.Emit(OpCodes.Ldloc_0); }
            il.Emit(OpCodes.Ret);
        }
    }
    static string N(TypeReference t) => t is GenericInstanceType g ? g.ElementType.Name + "<" + string.Join(",", g.GenericArguments.Select(N)) + ">" : t is ByReferenceType b ? N(b.ElementType) + "&" : t is ArrayType r ? N(r.ElementType) + "[]" : t is RequiredModifierType q ? N(q.ElementType) : t.Name;
    static void Hook(ModuleDefinition mod, TypeDefinition t, MethodDefinition h)
    {
        bool gen = h.CustomAttributes.Any(x => x.AttributeType.Name == "GenAttribute"); var hp = h.Parameters.Select(p => N(p.ParameterType)).ToList(); bool found = false;
        foreach (var m in t.Methods.Where(m => m.Name == h.Name || h.Name == "ctor" && m.Name == ".ctor"))
        {
            if (gen != (m.GenericParameters.Count == 1)) continue; var want = new List<string>(); if (!m.IsStatic) want.Add("*"); if (gen) want.Add("Type"); want.AddRange(m.Parameters.Select(p => gen && (p.ParameterType.ContainsGenericParameter) ? "Object" : N(p.ParameterType)));
            if (want.Count != hp.Count) continue; bool same = true; for (int i = 0; i < want.Count; i++) if (want[i] != "*" && want[i] != hp[i] && (gen || want[i] != hp[i] + "&")) same = false; if (!same) continue;
            m.IsInternalCall = false; if (m.IsPInvokeImpl) { m.PInvokeInfo = null; m.IsPInvokeImpl = false; } m.IsRuntime = false; m.ImplAttributes = MethodImplAttributes.IL; m.Body = new MethodBody(m) { InitLocals = true }; var il = m.Body.GetILProcessor(); found = true;
            if (h.Name == "ctor") { il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Call, mod.ImportReference(t.BaseType.Resolve().Methods.First(x => x.IsConstructor && !x.IsStatic && x.Parameters.Count == 0))); }
            int arg = 0; if (!m.IsStatic) il.Emit(OpCodes.Ldarg, m.Body.ThisParameter); if (gen) { il.Emit(OpCodes.Ldtoken, m.GenericParameters[0]); il.Emit(OpCodes.Call, mod.ImportReference(typeof(Type).GetMethod("GetTypeFromHandle"))); }
            ParameterDefinition outp = null; foreach (var p in m.Parameters) { arg++; if (gen && p.ParameterType is ByReferenceType) { outp = p; il.Emit(OpCodes.Ldnull); continue; } il.Emit(OpCodes.Ldarg, p); if (!gen && p.ParameterType is ByReferenceType br && hp[want.Count - m.Parameters.Count + arg - 1] == N(br.ElementType)) il.Emit(OpCodes.Ldobj, br.ElementType); if (gen && p.ParameterType is GenericParameter) il.Emit(OpCodes.Box, p.ParameterType); }
            il.Emit(OpCodes.Call, mod.ImportReference(h));
            if (outp != null) { var v = new VariableDefinition(mod.TypeSystem.Object); m.Body.Variables.Add(v); il.Emit(OpCodes.Stloc, v); il.Emit(OpCodes.Ldarg, outp); il.Emit(OpCodes.Ldloc, v); il.Emit(OpCodes.Unbox_Any, m.GenericParameters[0]); il.Emit(OpCodes.Stobj, m.GenericParameters[0]); il.Emit(OpCodes.Ldloc, v); il.Emit(OpCodes.Ldnull); il.Emit(OpCodes.Cgt_Un); }
            else if (gen && m.ReturnType.FullName != "System.Void") il.Emit(OpCodes.Unbox_Any, m.ReturnType);
            il.Emit(OpCodes.Ret);
        }
        if (found) done.Add(h.FullName);
    }
}
