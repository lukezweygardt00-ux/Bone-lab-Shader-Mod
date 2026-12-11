using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace QuestShaders
{
    // Reflection helpers, so no game DLLs are needed to build.
    static class R
    {
        const BindingFlags Statics = BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy;
        const BindingFlags Instance = BindingFlags.Public | BindingFlags.Instance;

        // Game libraries that may not be loaded yet when we first need them.
        static readonly string[] Libraries = {
            "UnityEngine.CoreModule", "Unity.RenderPipelines.Core.Runtime",
            "Unity.RenderPipelines.Universal.Runtime", "Il2CppInterop.Runtime", "BoneLib" };

        static readonly Dictionary<string, Type> Cache = new Dictionary<string, Type>();

        public static Type Type(string name)
        {
            if (Cache.TryGetValue(name, out var found)) return found;
            found = Search(name);
            if (found == null)
            {
                foreach (var library in Libraries)
                {
                    try { Assembly.Load(library); } catch (Exception) { /* not part of this game */ }
                }
                found = Search(name);
            }
            return Cache[name] = found ?? throw new Exception("type not found: " + name);
        }

        static Type Search(string name) =>
            AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name, false)).FirstOrDefault(t => t != null);

        static PropertyInfo Prop(Type t, string n, BindingFlags f)
        {
            // Walk up the types so redeclared properties are not ambiguous.
            for (var c = t; c != null; c = c.BaseType)
            {
                var p = c.GetProperty(n, f | BindingFlags.DeclaredOnly);
                if (p != null) return p;
            }
            throw new Exception("property not found: " + t.Name + "." + n);
        }

        static object Fit(object v, Type t) => v != null && t.IsEnum && !t.IsInstanceOfType(v) ? Enum.ToObject(t, v) : v;

        public static object Get(object o, string n) => Prop(o.GetType(), n, Instance).GetValue(o);
        public static object GetStatic(Type t, string n) => Prop(t, n, Statics).GetValue(null);
        public static void Set(object o, string n, object v)
        {
            var p = Prop(o.GetType(), n, Instance);
            p.SetValue(o, Fit(v, p.PropertyType));
        }
        public static void SetStatic(Type t, string n, object v)
        {
            var p = Prop(t, n, Statics);
            p.SetValue(null, Fit(v, p.PropertyType));
        }

        static object Invoke(Type t, object target, string name, BindingFlags f, object[] args)
        {
            foreach (var m in t.GetMethods(f).Where(m => m.Name == name && !m.IsGenericMethodDefinition))
            {
                var ps = m.GetParameters();
                if (ps.Length < args.Length) continue;
                if (!args.Select((a, i) => a == null || ps[i].ParameterType.IsInstanceOfType(a)).All(x => x)) continue;
                if (!ps.Skip(args.Length).All(p => p.HasDefaultValue)) continue;
                return m.Invoke(target, args.Concat(ps.Skip(args.Length).Select(p => p.DefaultValue)).ToArray());
            }
            throw new Exception("method not found: " + t.Name + "." + name);
        }

        public static object Call(object o, string n, params object[] a) => Invoke(o.GetType(), o, n, Instance, a);
        public static object CallStatic(Type t, string n, params object[] a) => Invoke(t, null, n, Statics, a);

        public static object New(string type, params object[] args)
        {
            var c = Type(type).GetConstructors().First(k => k.GetParameters().Length == args.Length &&
                k.GetParameters().Select((p, i) => p.ParameterType.IsInstanceOfType(args[i])).All(x => x));
            return c.Invoke(args);
        }

        public static object Il2CppType(Type t)
        {
            var m = Type("Il2CppInterop.Runtime.Il2CppType").GetMethods(Statics).First(x =>
                x.Name == "From" && x.GetParameters().Length > 0 && x.GetParameters()[0].ParameterType == typeof(Type));
            var args = m.GetParameters().Length == 1 ? new object[] { t } : new object[] { t, true };
            return m.Invoke(null, args);
        }

        public static object Cast(object o, Type t)
        {
            if (o == null) throw new Exception("missing object: " + t.Name);
            var m = o.GetType().GetMethods().First(x => x.Name == "TryCast" && x.IsGenericMethodDefinition);
            return m.MakeGenericMethod(t).Invoke(o, null) ?? throw new Exception("cast failed: " + t.Name);
        }
    }
}
