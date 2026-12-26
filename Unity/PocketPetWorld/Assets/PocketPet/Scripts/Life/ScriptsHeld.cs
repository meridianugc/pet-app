using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using UnityEngine;

namespace PocketPet
{
    /// For the "memwhat" tour: follows everything the scripts hold on to from the field that holds it, and adds up the
    /// sizes, so a list kept for no reason shows by name. Takes several seconds; never runs on the phone.
    public static class ScriptsHeld
    {
        class ByRef : IEqualityComparer<object>
        {
            bool IEqualityComparer<object>.Equals(object a, object b) => ReferenceEquals(a, b);
            int IEqualityComparer<object>.GetHashCode(object o) => RuntimeHelpers.GetHashCode(o);
        }

        static readonly HashSet<object> seen = new HashSet<object>(new ByRef());
        static readonly Dictionary<Type, FieldInfo[]> fields = new Dictionary<Type, FieldInfo[]>();
        static readonly Dictionary<Type, int> sizes = new Dictionary<Type, int>();
        static readonly Dictionary<Type, bool> plain = new Dictionary<Type, bool>();

        /// The biggest holders first.
        public static string Take(int lines = 45)
        {
            seen.Clear(); var held = new List<(string who, long bytes, int things)>(); long all = 0;
            var game = typeof(ScriptsHeld).Assembly;
            void Root(string who, object o)
            {
                if (o == null) return;
                long b = Walk(o, out int n); all += b;
                if (b > 200000) held.Add((who, b, n));
            }
            foreach (var a in new[] { game, typeof(UnityEngine.UI.Text).Assembly })
                foreach (var t in a.GetTypes())
                {
                    if (t.ContainsGenericParameters || t == typeof(ScriptsHeld)) continue;
                    foreach (var f in t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    {
                        if (f.IsLiteral || f.FieldType.IsPointer || Plain(f.FieldType) && !f.FieldType.IsArray) continue;
                        try { var o = f.GetValue(null); if (o is UnityEngine.Object) continue; Root(t.Name + "." + f.Name, o); } catch (Exception) { }
                    }
                }
            // Scripts on things: added up by kind and field.
            var kinds = new Dictionary<string, (long b, int n)>();
            foreach (var m in Resources.FindObjectsOfTypeAll<MonoBehaviour>())
                foreach (var f in Of(m.GetType()))
                {
                    object o; try { o = f.GetValue(m); } catch (Exception) { continue; }
                    if (o == null || o is UnityEngine.Object) continue;
                    long b = Walk(o, out int n); all += b; string who = m.GetType().Name + "." + f.Name;
                    kinds.TryGetValue(who, out var had); kinds[who] = (had.b + b, had.n + n);
                }
            foreach (var k in kinds) if (k.Value.b > 200000) held.Add((k.Key, k.Value.b, k.Value.n));
            held.Sort((a, b) => b.bytes.CompareTo(a.bytes));
            var text = new StringBuilder("SCRIPTS HOLD " + (all >> 20) + " MB in " + seen.Count + " things\n");
            for (int i = 0; i < held.Count && i < lines; i++) text.AppendLine($"  {held[i].bytes / 1048576f:0.0} MB in {held[i].things} things: {held[i].who}");
            seen.Clear(); return text.ToString();
        }

        static readonly Stack<object> todo = new Stack<object>();

        static long Walk(object from, out int things)
        {
            long sum = 0; things = 0; todo.Push(from);
            while (todo.Count > 0)
            {
                var o = todo.Pop(); if (o == null || o is Type || o is MemberInfo || o is Pointer) continue;
                var t = o.GetType();
                if (!t.IsValueType && !seen.Add(o)) continue;
                things++;
                if (o is string s) { sum += 22 + s.Length * 2; continue; }
                if (o is Array a)
                {
                    var e = t.GetElementType(); sum += 32 + a.LongLength * (e.IsValueType ? Size(e) : 8);
                    if (e.IsPointer || Plain(e)) continue;
                    foreach (var x in a) if (x != null && !(x is UnityEngine.Object)) todo.Push(x);
                    continue;
                }
                if (!t.IsValueType) sum += 16;
                foreach (var f in Of(t))
                {
                    if (!t.IsValueType) sum += f.FieldType.IsValueType ? Size(f.FieldType) : 8;
                    if (f.FieldType.IsPointer || Plain(f.FieldType)) continue;
                    object x; try { x = f.GetValue(o); } catch (Exception) { continue; }
                    if (x != null && !(x is UnityEngine.Object)) todo.Push(x);
                }
            }
            return sum;
        }

        static FieldInfo[] Of(Type t)
        {
            if (fields.TryGetValue(t, out var l)) return l;
            var all = new List<FieldInfo>();
            for (var b = t; b != null && b != typeof(object) && b != typeof(MonoBehaviour); b = b.BaseType)
                all.AddRange(b.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly));
            return fields[t] = all.ToArray();
        }

        /// Holds nothing else: numbers, and structs of numbers.
        static bool Plain(Type t)
        {
            if (t.IsPrimitive || t.IsEnum || t.IsPointer) return true;
            if (!t.IsValueType) return false;
            if (plain.TryGetValue(t, out bool p)) return p;
            plain[t] = true; p = true;
            foreach (var f in Of(t)) if (!Plain(f.FieldType)) { p = false; break; }
            return plain[t] = p;
        }

        static int Size(Type t)
        {
            if (!t.IsValueType || t.IsPointer) return 8;
            if (sizes.TryGetValue(t, out int n)) return n;
            if (t.IsEnum) n = Size(Enum.GetUnderlyingType(t));
            else if (t.IsPrimitive) n = t == typeof(bool) || t == typeof(byte) || t == typeof(sbyte) ? 1 : t == typeof(short) || t == typeof(ushort) || t == typeof(char) ? 2 : t == typeof(int) || t == typeof(uint) || t == typeof(float) ? 4 : 8;
            else { n = 0; int widest = 1; foreach (var f in Of(t)) { int k = Size(f.FieldType), w = Mathf.Min(k, 8); widest = Mathf.Max(widest, w <= 4 ? w : f.FieldType.IsPrimitive || !f.FieldType.IsValueType ? 8 : 4); n += k; } n = Mathf.Max(1, (n + widest - 1) / widest * widest); }
            return sizes[t] = n;
        }
    }
}
