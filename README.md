# BONELAB Quest Shader Mod 1.0.0

Visual styles for standalone BONELAB on Quest 2, using the game's built-in post-processing.
**Not yet tested on a headset.**

## Install
1. Patch BONELAB with LemonLoader and run the game once.
2. Install BoneLib.
3. **Actions** tab > newest "Build mod" run > download **QuestShaders** and unzip.
4. Put `QuestShaders.dll` in the same `Mods` folder as BoneLib (replace the old one).
5. In game: BoneMenu > Quest Shaders > turn **Shaders** on.

## Menu
| Item | What it does |
|---|---|
| Shaders | On / off. Off restores the game's settings |
| Look | Realistic, Cinematic, Vivid, GoldenHour, ColdNight, Horror, BlackAndWhite |
| Resolution | Normal, High (1.3x), Ultra_4K (2x, likely very laggy; resets to High on restart) |
| Strength | How strong the color style is |
| Glow | How much bright lights bloom |
| Write Report To Log | Records the current state for troubleshooting |

## Limits
No new lighting, reflections or textures. If the Quest build left out some effects, they will not show.

## Development
`dotnet run --project tests` checks the mod's logic against simplified fake game types.
