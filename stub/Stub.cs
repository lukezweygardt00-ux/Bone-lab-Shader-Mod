// Compile-time stand-in only. The real MelonLoader.dll on the headset is used at runtime.
using System;
namespace MelonLoader {
  public abstract class MelonBase {
    public virtual void OnInitializeMelon() {}
    public virtual void OnUpdate() {}
  }
  public abstract class MelonMod : MelonBase {
    public virtual void OnSceneWasInitialized(int buildIndex, string sceneName) {}
  }
  public static class MelonLogger { public static void Msg(string s) {} public static void Warning(string s) {} }
  [AttributeUsage(AttributeTargets.Assembly)] public class MelonInfoAttribute : Attribute {
    public MelonInfoAttribute(Type type, string name, string version, string author, string downloadLink = null) {} }
  [AttributeUsage(AttributeTargets.Assembly)] public class MelonGameAttribute : Attribute {
    public MelonGameAttribute(string developer = null, string name = null) {} }
}
