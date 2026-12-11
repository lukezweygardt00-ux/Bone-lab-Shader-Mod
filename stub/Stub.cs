// Compile-time and test stand-in only. The headset uses the real MelonLoader.dll.
using System;
namespace MelonLoader.Preferences { public abstract class ValueValidator {} }
namespace MelonLoader {
  public abstract class MelonBase {
    public virtual void OnInitializeMelon() {}
    public virtual void OnUpdate() {}
  }
  public abstract class MelonMod : MelonBase {
    public virtual void OnSceneWasInitialized(int buildIndex, string sceneName) {}
  }
  public static class MelonLogger {
    public static readonly System.Collections.Generic.List<string> Lines = new System.Collections.Generic.List<string>();
    public static void Msg(string s) { Lines.Add(s); }
    public static void Warning(string s) { Lines.Add("WARN " + s); }
  }
  public static class MelonPreferences {
    public static MelonPreferences_Category CreateCategory(string id) => new MelonPreferences_Category();
    public static void Save() {}
  }
  public class MelonPreferences_Category {
    public MelonPreferences_Entry<T> CreateEntry<T>(string id, T def, string display = null, string desc = null,
        bool hidden = false, bool dontSave = false, Preferences.ValueValidator validator = null, string oldId = null)
      => new MelonPreferences_Entry<T> { Value = def };
  }
  public class MelonPreferences_Entry<T> { public T Value { get; set; } }
  [AttributeUsage(AttributeTargets.Assembly)] public class MelonInfoAttribute : Attribute {
    public MelonInfoAttribute(Type type, string name, string version, string author, string downloadLink = null) {} }
  [AttributeUsage(AttributeTargets.Assembly)] public class MelonGameAttribute : Attribute {
    public MelonGameAttribute(string developer = null, string name = null) {} }
}
