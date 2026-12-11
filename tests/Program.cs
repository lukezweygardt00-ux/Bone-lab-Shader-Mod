using System;
using System.Linq;
using System.Threading;
using BoneLib.BoneMenu;
using MelonLoader;
using QuestShaders;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

int failed = 0;
void Check(string what, bool ok) { Console.WriteLine((ok ? "pass " : "FAIL ") + what); if (!ok) failed++; }

var asset = new UniversalRenderPipelineAsset();
GraphicsSettings.currentRenderPipeline = asset;
Camera.main = new Camera();

var mod = new Mod();
mod.OnInitializeMelon();
Check("menu has all six items", Page.Items.Count == 6);

var toggle = (Action<bool>)Page.Items["Shaders"];
toggle(true);
var data = Camera.main.Data;
VolumeProfile Profile() => ((Volume)GameObject.Last.Added).sharedProfile;
Check("High raises render scale", Math.Abs(asset.renderScale - 1.3f) < 0.001f);
Check("HDR on", asset.supportsHDR);
Check("full textures", QualitySettings.masterTextureLimit == 0 && QualitySettings.anisotropicFiltering == AnisotropicFiltering.ForceEnable);
Check("post processing on, layer 0 visible", data.renderPostProcessing && (data.volumeLayerMask.value & 1) == 1);
Check("five effects", Profile().Items.Count == 5);

foreach (Look look in Enum.GetValues(typeof(Look)))
{
    ((Action<Enum>)Page.Items["Look"])(look);
    var color = Profile().Items.OfType<ColorAdjustments>().Single();
    Check("look " + look, Profile().Items.Count == 5 && color.saturation.overrideState && Math.Abs(color.saturation.value) <= 100);
}

var resolution = (Action<Enum>)Page.Items["Resolution"];
resolution(Resolution.Ultra_4K);
Check("4K is 2x", asset.renderScale == 2f);
resolution(Resolution.Normal);
Check("Normal is the original", asset.renderScale == 1f);
resolution(Resolution.High);
resolution(Resolution.High);
Check("High does not stack", Math.Abs(asset.renderScale - 1.3f) < 0.001f);

((Action<float>)Page.Items["Strength"])(1.5f);
((Action<float>)Page.Items["Glow"])(0f);
Check("glow zero", Profile().Items.OfType<Bloom>().Single().intensity.value == 0f);

asset.renderScale = 1f;
Camera.main = new Camera();
mod.OnSceneWasInitialized(1, "next level");
Thread.Sleep(2100);
mod.OnUpdate();
Check("re-applied after level change", Camera.main.Data.renderPostProcessing && Math.Abs(asset.renderScale - 1.3f) < 0.001f);

toggle(false);
Check("off restores resolution and HDR", asset.renderScale == 1f && !asset.supportsHDR);
Check("off restores textures", QualitySettings.masterTextureLimit == 1 && QualitySettings.lodBias == 1f);
Check("off restores camera", !Camera.main.Data.renderPostProcessing && Camera.main.Data.volumeLayerMask.value == 0);

Camera.main = null;
toggle(true);
Check("no camera yet does not crash", true);
toggle(false);

((Action)Page.Items["Write Report To Log"])();
var warnings = MelonLogger.Lines.Where(l => l.StartsWith("WARN")).ToList();
warnings.ForEach(Console.WriteLine);
Check("no warnings", warnings.Count == 0);
return failed == 0 ? 0 : 1;
