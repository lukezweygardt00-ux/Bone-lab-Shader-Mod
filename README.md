# BONELAB Quest Shader Mod

A MelonLoader (LemonLoader) code mod for standalone BONELAB on Quest 2.
**Untested on a headset.**

## Install
1. Patch BONELAB with LemonLoader and run the game once.
2. Install BoneLib.
3. Download the build: **Actions** tab, newest "Build mod" run, **QuestShaders** under Artifacts. Unzip it.
4. Put `QuestShaders.dll` in the same `Mods` folder as BoneLib.
5. In game: BoneMenu > Quest Shaders.

## Settings
- **Realistic Shaders**: filmic color, bloom, contrast, vignette, full-size textures, longer detail distance. Off restores the originals.
- **Resolution**: Normal, High (1.3x, default), FourK (2x render scale, likely very laggy on Quest 2).

It does not add PC lighting or higher resolution textures.

## Problems
Check the newest MelonLoader log for lines containing `[Quest Shaders]`.
