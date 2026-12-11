// Simplified fake game types. They check the mod's own logic, not how BONELAB behaves.
using System;
using System.Collections.Generic;

namespace Il2CppInterop.Runtime {
  public static class Il2CppType { public static Il2CppSystem.Type From(System.Type t, bool throwOnFail = true) => new Il2CppSystem.Type { Managed = t }; }
}
namespace Il2CppSystem { public class Type { public System.Type Managed; } }

namespace UnityEngine {
  public class Object {
    static int next = 1; readonly int id = next++;
    public static readonly List<Object> Destroyed = new List<Object>();
    public int GetInstanceID() => id;
    public HideFlags hideFlags { get; set; }
    public static void Destroy(Object o) => Destroyed.Add(o);
    public static void DontDestroyOnLoad(Object o) {}
    public T TryCast<T>() where T : class => this as T;
  }
  public enum HideFlags { None = 0, DontUnloadUnusedAsset = 32 }
  public struct Color { public float r, g, b; public Color(float r, float g, float b) { this.r = r; this.g = g; this.b = b; } }
  public struct LayerMask { public int value { get; set; } }
  public class Component : Object {}
  public class Camera : Component {
    public static Camera main { get; set; }
    public UnityEngine.Rendering.Universal.UniversalAdditionalCameraData Data = new UnityEngine.Rendering.Universal.UniversalAdditionalCameraData();
    public Component GetComponent(Il2CppSystem.Type t) => Data;
  }
  public class GameObject : Object {
    public static GameObject Last;
    public Component Added;
    public GameObject(string name) { Last = this; }
    public Component AddComponent(Il2CppSystem.Type t) => Added = (Component)Activator.CreateInstance(t.Managed);
  }
  public class ScriptableObject : Object {
    public static ScriptableObject CreateInstance(Il2CppSystem.Type t) => (ScriptableObject)Activator.CreateInstance(t.Managed);
  }
  public enum AnisotropicFiltering { Disable, Enable, ForceEnable }
  public static class QualitySettings {
    public static int masterTextureLimit { get; set; } = 1;
    public static AnisotropicFiltering anisotropicFiltering { get; set; } = AnisotropicFiltering.Enable;
    public static float lodBias { get; set; } = 1f;
  }
}
namespace UnityEngine.Rendering {
  public static class GraphicsSettings { public static UnityEngine.Object currentRenderPipeline { get; set; } }
  public class VolumeParameter<T> { public bool overrideState { get; set; } public T value { get; set; } }
  public class VolumeComponent : UnityEngine.ScriptableObject {}
  public class Volume : UnityEngine.Component { public bool isGlobal { get; set; } public float priority { get; set; } public VolumeProfile sharedProfile { get; set; } }
  public class VolumeProfile : UnityEngine.ScriptableObject {
    public List<VolumeComponent> Items = new List<VolumeComponent>();
    public VolumeComponent Add(Il2CppSystem.Type t, bool overrides = false) { var c = (VolumeComponent)Activator.CreateInstance(t.Managed); Items.Add(c); return c; }
  }
}
namespace UnityEngine.Rendering.Universal {
  public class UniversalRenderPipelineAsset : UnityEngine.Object { public float renderScale { get; set; } = 1f; public bool supportsHDR { get; set; } }
  public class UniversalAdditionalCameraData : UnityEngine.Component { public bool renderPostProcessing { get; set; } public UnityEngine.LayerMask volumeLayerMask { get; set; } }
  public enum TonemappingMode { None, Neutral, ACES }
  public class Tonemapping : VolumeComponent { public VolumeParameter<TonemappingMode> mode { get; } = new VolumeParameter<TonemappingMode>(); }
  public class ColorAdjustments : VolumeComponent {
    public VolumeParameter<float> postExposure { get; } = new VolumeParameter<float>();
    public VolumeParameter<float> contrast { get; } = new VolumeParameter<float>();
    public VolumeParameter<float> saturation { get; } = new VolumeParameter<float>();
    public VolumeParameter<UnityEngine.Color> colorFilter { get; } = new VolumeParameter<UnityEngine.Color>();
  }
  public class WhiteBalance : VolumeComponent { public VolumeParameter<float> temperature { get; } = new VolumeParameter<float>(); public VolumeParameter<float> tint { get; } = new VolumeParameter<float>(); }
  public class Bloom : VolumeComponent { public VolumeParameter<float> threshold { get; } = new VolumeParameter<float>(); public VolumeParameter<float> intensity { get; } = new VolumeParameter<float>(); public VolumeParameter<float> scatter { get; } = new VolumeParameter<float>(); }
  public class Vignette : VolumeComponent { public VolumeParameter<float> intensity { get; } = new VolumeParameter<float>(); }
}
// Same method signatures as BoneLib's BoneMenu.Page.
namespace BoneLib.BoneMenu {
  using UnityEngine;
  public class Page {
    public static Page Root { get; } = new Page();
    public static readonly Dictionary<string, Delegate> Items = new Dictionary<string, Delegate>();
    public Page CreatePage() => this;
    public Page CreatePage(string name, Color color, int maxElements = 0, bool createLink = true) => this;
    public object CreateFunction(string name, Color color, Action callback) => Items[name] = callback;
    public object CreateFloat(string name, Color color, float startingValue, float increment, float minValue, float maxValue, Action<float> callback) => Items[name] = callback;
    public object CreateBool(string name, Color color, bool startingValue, Action<bool> callback) => Items[name] = callback;
    public object CreateEnum(string name, Color color, Enum value, Action<Enum> callback) => Items[name] = callback;
  }
}
