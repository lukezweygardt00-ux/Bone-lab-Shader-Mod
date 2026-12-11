using System;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using MelonLoader;

[assembly: MelonInfo(typeof(QuestShaders.Mod), "Quest Shaders", "0.1.0", "Luke")]
[assembly: MelonGame("Stress Level Zero", "BONELAB")]

namespace QuestShaders
{
    public enum Resolution { Normal, High, FourK }

    public class Mod : MelonMod
    {
        bool shaders;
        Resolution resolution = Resolution.High;
        object volumeObject, cameraData, oldPost;
        float? oldScale;
        object oldMip, oldAniso, oldLod;
        readonly Stopwatch sinceLoad = new Stopwatch();

        public override void OnInitializeMelon()
        {
            Try("menu", BuildMenu);
        }

        public override void OnSceneWasInitialized(int buildIndex, string sceneName)
        {
            sinceLoad.Restart();
        }

        public override void OnUpdate()
        {
            // Wait for the new level's camera before re-applying.
            if (!sinceLoad.IsRunning || sinceLoad.ElapsedMilliseconds < 3000) return;
            sinceLoad.Reset();
            if (shaders) Apply();
        }

        void BuildMenu()
        {
            var pageType = R.Type("BoneLib.BoneMenu.Page");
            var root = R.GetStatic(pageType, "Root");
            var white = R.New("UnityEngine.Color", 1f, 1f, 1f);
            var page = R.Menu(root, "CreatePage", "Quest Shaders", white);
            R.Menu(page, "CreateBool", "Realistic Shaders", white, false, (Action<bool>)(on =>
            {
                shaders = on;
                if (on) Apply(); else Restore();
            }));
            R.Menu(page, "CreateEnum", "Resolution", white, (Enum)resolution, (Action<Enum>)(v =>
            {
                resolution = (Resolution)v;
                if (shaders) Try("resolution", ApplyResolution);
            }));
        }

        void Apply()
        {
            Try("resolution", ApplyResolution);
            Try("textures", ApplyTextures);
            Try("effects", ApplyEffects);
        }

        void ApplyResolution()
        {
            var xr = R.Type("UnityEngine.XR.XRSettings");
            if (oldScale == null) oldScale = (float)R.GetStatic(xr, "eyeTextureResolutionScale");
            float scale = resolution == Resolution.FourK ? 2.0f
                        : resolution == Resolution.High ? 1.3f
                        : oldScale.Value;
            R.SetStatic(xr, "eyeTextureResolutionScale", scale);
            MelonLogger.Msg("Eye resolution scale: " + scale);
        }

        static string MipProperty(Type q) =>
            q.GetProperty("globalTextureMipmapLimit") != null ? "globalTextureMipmapLimit" : "masterTextureLimit";

        void ApplyTextures()
        {
            var q = R.Type("UnityEngine.QualitySettings");
            var mip = MipProperty(q);
            if (oldMip == null)
            {
                oldMip = R.GetStatic(q, mip);
                oldAniso = R.GetStatic(q, "anisotropicFiltering");
                oldLod = R.GetStatic(q, "lodBias");
            }
            R.SetStatic(q, mip, 0);                       // full-size textures
            R.SetStatic(q, "anisotropicFiltering", 2);    // force on
            R.SetStatic(q, "lodBias", 2f);                // detail stays further away
        }

        void ApplyEffects()
        {
            RemoveEffects();

            var camera = R.GetStatic(R.Type("UnityEngine.Camera"), "main");
            if (camera == null) throw new Exception("no main camera yet");
            var dataType = R.Type("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData");
            var data = R.Call(camera, "GetComponent", R.Il2CppType(dataType));
            if (data == null) throw new Exception("camera has no URP data");
            cameraData = R.Cast(data, dataType);
            oldPost = R.Get(cameraData, "renderPostProcessing");
            R.Set(cameraData, "renderPostProcessing", true);

            var go = R.New("UnityEngine.GameObject", "QuestShadersVolume");
            volumeObject = go;
            var volumeType = R.Type("UnityEngine.Rendering.Volume");
            var volume = R.Cast(R.Call(go, "AddComponent", R.Il2CppType(volumeType)), volumeType);
            R.Set(volume, "isGlobal", true);
            R.Set(volume, "priority", 1000f);

            var profileType = R.Type("UnityEngine.Rendering.VolumeProfile");
            var so = R.Type("UnityEngine.ScriptableObject");
            var profile = R.Cast(R.CallStatic(so, "CreateInstance", R.Il2CppType(profileType)), profileType);

            var tone = Add(profile, "Tonemapping");
            Param(tone, "mode", 2);                 // ACES filmic
            var color = Add(profile, "ColorAdjustments");
            Param(color, "postExposure", 0.15f);
            Param(color, "contrast", 18f);
            Param(color, "saturation", 8f);
            var bloom = Add(profile, "Bloom");
            Param(bloom, "threshold", 1.0f);
            Param(bloom, "intensity", 0.6f);
            Param(bloom, "scatter", 0.6f);
            var vignette = Add(profile, "Vignette");
            Param(vignette, "intensity", 0.18f);

            R.Set(volume, "sharedProfile", profile);
        }

        static object Add(object profile, string name)
        {
            var type = R.Type("UnityEngine.Rendering.Universal." + name);
            return R.Cast(R.Call(profile, "Add", R.Il2CppType(type), true), type);
        }

        static void Param(object component, string name, object value)
        {
            var p = R.Get(component, name);
            R.Set(p, "overrideState", true);
            R.Set(p, "value", value);
        }

        void RemoveEffects()
        {
            // Either object may already be gone after a level change.
            if (volumeObject != null)
                Try("remove volume", () => R.CallStatic(R.Type("UnityEngine.Object"), "Destroy", volumeObject));
            if (cameraData != null && oldPost != null)
                Try("restore camera", () => R.Set(cameraData, "renderPostProcessing", oldPost));
            volumeObject = cameraData = oldPost = null;
        }

        void Restore()
        {
            Try("effects off", RemoveEffects);
            Try("resolution off", () =>
            {
                if (oldScale != null)
                    R.SetStatic(R.Type("UnityEngine.XR.XRSettings"), "eyeTextureResolutionScale", oldScale.Value);
            });
            Try("textures off", () =>
            {
                if (oldMip == null) return;
                var q = R.Type("UnityEngine.QualitySettings");
                R.SetStatic(q, MipProperty(q), oldMip);
                R.SetStatic(q, "anisotropicFiltering", oldAniso);
                R.SetStatic(q, "lodBias", oldLod);
            });
        }

        static void Try(string what, Action a)
        {
            try { a(); }
            catch (Exception e) { MelonLogger.Warning("[Quest Shaders] " + what + " failed: " + (e.InnerException ?? e).Message); }
        }
    }

    // Small reflection helpers, so no game DLLs are needed to build.
    static class R
    {
        const BindingFlags Statics = BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy;

        public static Type Type(string name) =>
            AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name, false)).FirstOrDefault(t => t != null)
            ?? throw new Exception("type not found: " + name);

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

        public static object Get(object o, string n) => Prop(o.GetType(), n, BindingFlags.Public | BindingFlags.Instance).GetValue(o);
        public static object GetStatic(Type t, string n) => Prop(t, n, Statics).GetValue(null);
        public static void Set(object o, string n, object v)
        {
            var p = Prop(o.GetType(), n, BindingFlags.Public | BindingFlags.Instance);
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

        public static object Call(object o, string n, params object[] a) =>
            Invoke(o.GetType(), o, n, BindingFlags.Public | BindingFlags.Instance, a);
        public static object CallStatic(Type t, string n, params object[] a) => Invoke(t, null, n, Statics, a);
        public static object Menu(object page, string n, params object[] a) => Call(page, n, a);

        public static object New(string type, params object[] args)
        {
            var t = Type(type);
            var c = t.GetConstructors().First(k => k.GetParameters().Length == args.Length &&
                k.GetParameters().Select((p, i) => p.ParameterType.IsInstanceOfType(args[i])).All(x => x));
            return c.Invoke(args);
        }

        public static object Il2CppType(Type t)
        {
            var m = Type("Il2CppInterop.Runtime.Il2CppType").GetMethods(Statics)
                .First(x => x.Name == "From" && x.GetParameters()[0].ParameterType == typeof(Type));
            var args = m.GetParameters().Length == 1 ? new object[] { t } : new object[] { t, true };
            return m.Invoke(null, args);
        }

        public static object Cast(object o, Type t)
        {
            var m = o.GetType().GetMethods().First(x => x.Name == "TryCast" && x.IsGenericMethodDefinition);
            return m.MakeGenericMethod(t).Invoke(o, null) ?? throw new Exception("cast failed: " + t.Name);
        }
    }
}
