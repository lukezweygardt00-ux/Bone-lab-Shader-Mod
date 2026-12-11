using System;
using System.Collections.Generic;
using System.Diagnostics;
using MelonLoader;

[assembly: MelonInfo(typeof(QuestShaders.Mod), "Quest Shaders", "1.0.0", "Luke")]
[assembly: MelonGame("Stress Level Zero", "BONELAB")]

namespace QuestShaders
{
    public class Mod : MelonMod
    {
        MelonPreferences_Entry<bool> enabled;
        MelonPreferences_Entry<int> look, resolution;
        MelonPreferences_Entry<float> strength, glow;

        readonly Stopwatch timer = Stopwatch.StartNew();
        readonly HashSet<string> warned = new HashSet<string>();

        // What we created, and the game's own values so Off can put them back.
        object volumeObject, profile, cameraData, oldPost, oldMask;
        int cameraId;
        object pipeline, oldScale, oldHdr;
        object oldMip, oldAniso, oldLod;

        public override void OnInitializeMelon()
        {
            var c = MelonPreferences.CreateCategory("QuestShaders");
            enabled = c.CreateEntry<bool>("Enabled", false);
            look = c.CreateEntry<int>("Look", (int)Look.Realistic);
            resolution = c.CreateEntry<int>("Resolution", (int)Resolution.High);
            strength = c.CreateEntry<float>("Strength", 1f);
            glow = c.CreateEntry<float>("Glow", 1f);

            // 4K can crash a Quest 2, so never start the game in it.
            if (resolution.Value == (int)Resolution.Ultra_4K) resolution.Value = (int)Resolution.High;

            Try("menu", BuildMenu);
        }

        public override void OnSceneWasInitialized(int buildIndex, string sceneName)
        {
            // A new level has a new camera. Rebuild shortly after it loads.
            cameraId = 0;
            timer.Restart();
        }

        public override void OnUpdate()
        {
            // The game can reset graphics settings, so check again every two seconds.
            if (!enabled.Value || timer.ElapsedMilliseconds < 2000) return;
            Apply();
        }

        void BuildMenu()
        {
            var root = R.GetStatic(R.Type("BoneLib.BoneMenu.Page"), "Root");
            var white = R.New("UnityEngine.Color", 1f, 1f, 1f);
            var page = R.Call(root, "CreatePage", "Quest Shaders", white);

            R.Call(page, "CreateBool", "Shaders", white, enabled.Value, (Action<bool>)(on =>
            {
                enabled.Value = on;
                Save();
                if (on) { cameraId = 0; Apply(); } else Restore();
            }));
            R.Call(page, "CreateEnum", "Look", white, (Enum)(Look)look.Value,
                (Action<Enum>)(v => { look.Value = (int)(Look)v; Changed(); }));
            R.Call(page, "CreateEnum", "Resolution", white, (Enum)(Resolution)resolution.Value,
                (Action<Enum>)(v => { resolution.Value = (int)(Resolution)v; Changed(); }));
            R.Call(page, "CreateFloat", "Strength", white, strength.Value, 0.1f, 0f, 1.5f,
                (Action<float>)(v => { strength.Value = v; Changed(); }));
            R.Call(page, "CreateFloat", "Glow", white, glow.Value, 0.1f, 0f, 3f,
                (Action<float>)(v => { glow.Value = v; Changed(); }));
            R.Call(page, "CreateFunction", "Write Report To Log", white, (Action)Report);
        }

        void Save() => Try("save", MelonPreferences.Save);

        void Changed()
        {
            Save();
            if (!enabled.Value) return;
            cameraId = 0;      // forces the effects to be rebuilt
            Apply();
        }

        void Apply()
        {
            timer.Restart();
            Try("resolution", ApplyPipeline);
            Try("textures", ApplyTextures);
            Try("effects", ApplyEffects);
        }

        // The renderer copies its own render scale to the headset every frame,
        // so the scale has to be set on the renderer and not on XRSettings.
        void ApplyPipeline()
        {
            var type = R.Type("UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset");
            var asset = R.Cast(R.GetStatic(R.Type("UnityEngine.Rendering.GraphicsSettings"), "currentRenderPipeline"), type);

            if (pipeline == null || Id(pipeline) != Id(asset))
            {
                RestorePipeline();
                pipeline = asset;
                oldScale = R.Get(asset, "renderScale");
                oldHdr = R.Get(asset, "supportsHDR");
            }

            var choice = (Resolution)resolution.Value;
            float scale = choice == Resolution.Ultra_4K ? 2.0f
                        : choice == Resolution.High ? Math.Min(2.0f, (float)oldScale * 1.3f)
                        : (float)oldScale;
            R.Set(asset, "renderScale", scale);
            R.Set(asset, "supportsHDR", true);      // lets bright lights glow
        }

        void RestorePipeline()
        {
            if (pipeline == null) return;
            R.Set(pipeline, "renderScale", oldScale);
            R.Set(pipeline, "supportsHDR", oldHdr);
            pipeline = null;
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
            R.SetStatic(q, "lodBias", Math.Max(2f, (float)oldLod));
        }

        static int Id(object unityObject) => (int)R.Call(unityObject, "GetInstanceID");

        void ApplyEffects()
        {
            var camera = R.GetStatic(R.Type("UnityEngine.Camera"), "main");
            if (camera == null) return;                  // still loading, try again later
            if (cameraId == Id(camera))
            {
                R.Set(cameraData, "renderPostProcessing", true);
                return;
            }

            RemoveEffects();

            var dataType = R.Type("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData");
            cameraData = R.Cast(R.Call(camera, "GetComponent", R.Il2CppType(dataType)), dataType);
            oldPost = R.Get(cameraData, "renderPostProcessing");
            oldMask = R.Get(cameraData, "volumeLayerMask");
            R.Set(cameraData, "renderPostProcessing", true);

            // Make sure the camera looks at layer 0, where our effects live.
            var mask = R.Get(cameraData, "volumeLayerMask");
            R.Set(mask, "value", (int)R.Get(mask, "value") | 1);
            R.Set(cameraData, "volumeLayerMask", mask);

            var unityObject = R.Type("UnityEngine.Object");
            volumeObject = R.New("UnityEngine.GameObject", "QuestShadersVolume");
            R.CallStatic(unityObject, "DontDestroyOnLoad", volumeObject);

            var volumeType = R.Type("UnityEngine.Rendering.Volume");
            var volume = R.Cast(R.Call(volumeObject, "AddComponent", R.Il2CppType(volumeType)), volumeType);
            R.Set(volume, "isGlobal", true);
            R.Set(volume, "priority", 1000f);

            var profileType = R.Type("UnityEngine.Rendering.VolumeProfile");
            profile = R.Cast(R.CallStatic(R.Type("UnityEngine.ScriptableObject"), "CreateInstance",
                R.Il2CppType(profileType)), profileType);
            R.Set(profile, "hideFlags", 32);             // keep through level cleanup

            AddEffects();
            R.Set(volume, "sharedProfile", profile);
            cameraId = Id(camera);
            MelonLogger.Msg("[Quest Shaders] Look applied: " + (Look)look.Value);
        }

        void AddEffects()
        {
            var r = Recipe.For((Look)look.Value);
            float s = Math.Max(0f, strength.Value);

            // Each effect is separate, so one missing from the game does not stop the others.
            Try("tonemapping", () =>
            {
                var c = Add("Tonemapping");
                Param(c, "mode", s > 0 ? r.Tonemap : 0);
            });
            Try("color", () =>
            {
                var c = Add("ColorAdjustments");
                Param(c, "postExposure", r.Exposure * s);
                Param(c, "contrast", Clamp(r.Contrast * s));
                Param(c, "saturation", Clamp(r.Saturation * s));
                Param(c, "colorFilter", R.New("UnityEngine.Color",
                    Mix(r.Red, s), Mix(r.Green, s), Mix(r.Blue, s)));
            });
            Try("white balance", () =>
            {
                var c = Add("WhiteBalance");
                Param(c, "temperature", Clamp(r.Temperature * s));
                Param(c, "tint", Clamp(r.Tint * s));
            });
            Try("bloom", () =>
            {
                var c = Add("Bloom");
                Param(c, "threshold", 0.9f);
                Param(c, "intensity", r.Bloom * Math.Max(0f, glow.Value));
                Param(c, "scatter", 0.65f);
            });
            Try("vignette", () =>
            {
                var c = Add("Vignette");
                Param(c, "intensity", Math.Min(0.6f, r.Vignette * s));
            });
        }

        static float Clamp(float v) => Math.Max(-100f, Math.Min(100f, v));
        static float Mix(float v, float s) => Math.Max(0f, Math.Min(1f, 1f + (v - 1f) * s));

        object Add(string name)
        {
            var type = R.Type("UnityEngine.Rendering.Universal." + name);
            return R.Cast(R.Call(profile, "Add", R.Il2CppType(type), false), type);
        }

        static void Param(object component, string name, object value)
        {
            var p = R.Get(component, name);
            R.Set(p, "overrideState", true);
            R.Set(p, "value", value);
        }

        void RemoveEffects()
        {
            // The old camera may already be gone after a level change.
            var unityObject = volumeObject != null || profile != null ? R.Type("UnityEngine.Object") : null;
            if (volumeObject != null) Quietly(() => R.CallStatic(unityObject, "Destroy", volumeObject));
            if (profile != null) Quietly(() => R.CallStatic(unityObject, "Destroy", profile));
            if (cameraData != null && oldPost != null) Quietly(() => R.Set(cameraData, "renderPostProcessing", oldPost));
            if (cameraData != null && oldMask != null) Quietly(() => R.Set(cameraData, "volumeLayerMask", oldMask));
            volumeObject = profile = cameraData = oldPost = oldMask = null;
            cameraId = 0;
        }

        void Restore()
        {
            Try("effects off", RemoveEffects);
            Try("resolution off", RestorePipeline);
            Try("textures off", () =>
            {
                if (oldMip == null) return;
                var q = R.Type("UnityEngine.QualitySettings");
                R.SetStatic(q, MipProperty(q), oldMip);
                R.SetStatic(q, "anisotropicFiltering", oldAniso);
                R.SetStatic(q, "lodBias", oldLod);
                oldMip = null;
            });
        }

        void Report()
        {
            MelonLogger.Msg("[Quest Shaders] shaders=" + enabled.Value + " look=" + (Look)look.Value +
                " resolution=" + (Resolution)resolution.Value + " effectsBuilt=" + (cameraId != 0) +
                " renderScale=" + (pipeline == null ? "unchanged" : R.Get(pipeline, "renderScale").ToString()) +
                " problems=" + (warned.Count == 0 ? "none" : string.Join(" | ", warned)));
        }

        static void Quietly(Action a)
        {
            try { a(); } catch (Exception) { /* object was destroyed with its level */ }
        }

        void Try(string what, Action a)
        {
            try { a(); }
            catch (Exception e)
            {
                var message = what + " failed: " + (e.InnerException ?? e).Message;
                if (warned.Add(message)) MelonLogger.Warning("[Quest Shaders] " + message);   // once each
            }
        }
    }
}
