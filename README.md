# Neon Dystopia mods

Everything you need to make mods for Neon Dystopia: this guide, a small Unity editor script, and three example mods.

If you just want to see a mod working, copy `Samples/boot-prints` into your `Mods` folder (see below), open the game, turn it on in the **Mods** screen and restart. Footprints in puddles now look like boot treads.

## Where mods go

A mod is a folder with a `mod.json` in it. The game picks mods up from:

- the `Mods` folder next to the game's executable (next to the `.app` on macOS)
- the `Mods` folder in the game's data folder. The **Open folder** button of the Mods screen takes you there. Otherwise:
  - Windows: `%USERPROFILE%\AppData\LocalLow\Western Light Studio\Neon Dystopia`
  - Linux: `~/.config/unity3d/Western Light Studio/Neon Dystopia`
  - macOS: `~/Library/Application Support/Western Light Studio/Neon Dystopia`
- Steam Workshop items you're subscribed to

Mods are loaded once, at startup. Turning one on or off takes a restart.

Inside the folder, use whichever of these you need:

```
my-mod/
  mod.json
  preview.png               thumbnail for the Workshop
  Resources/                files that replace game assets
  Localization/en.json      text (fr, en, it, de, es, zh, ja)
  Data/                     new content and changes to existing content (JSON)
  Bundles/                  asset bundles, built with the editor script
  Assemblies/               C# DLLs
```

## mod.json

```json
{
  "id": "my-mod",
  "name": "My Mod",
  "version": "1.0.0",
  "authors": ["You"],
  "description": "What it does.",
  "gameVersion": ">=0.0.700",
  "scope": "gameplay"
}
```

The `id` is 2 to 48 characters (lowercase letters, digits, `_`, `-`). Pick it carefully, because you can't change it after publishing: saves and lobbies refer to it, and everything your mod adds is named after it.

`scope` is `gameplay` (the default) or `client`. More on that in [Multiplayer](#multiplayer).

`gameVersion` accepts `*`, `=1.0.0`, `>=0.0.700`, `<1.0.0`, `^1.2.0` and `~1.2.0`. Outside the range, the game won't load the mod.

Optional fields:

- `dependencies`: mods that have to be loaded before yours, e.g. `[{ "id": "other-mod", "version": "^1.0.0" }]`
- `loadAfter`: ids of mods that should load before yours if they're installed
- `assemblies`: which DLLs of `Assemblies/` to load. Without it, all of them are.
- `workshopId`: you don't write this one. The game adds it the first time you publish, and uses it so players joining your lobby can download the mod.

## Replacing art, sound and text files

Put a file in `Resources/` at the same path as the game asset you want to replace, keeping your own file extension. `Resources/Art/Environment/footprint_l.png` replaces the sprite `Art/Environment/footprint_l`, which is what `boot-prints` does.

PNG and JPG files become sprites, OGG and WAV become audio clips, and `.txt`, `.json` and `.bytes` become text assets.

Your sprite takes the place of the original at the same size on screen, with the same pivot and slicing. So you can draw at a higher resolution if you like. If you need different settings, add a `<file>.png.json` next to the image:

```json
{ "pixelsPerUnit": 24, "pivot": [0.5, 0], "filter": "point",
  "slices": [{ "name": "idle_0", "x": 0, "y": 0, "width": 32, "height": 32, "pivot": [0.5, 0] }] }
```

Size limits: 16 MiB and 4096 px per side for images, 64 MiB for audio, 4 MiB for text.

## Text

`Localization/en.json` has the same shape as the game's language files and is merged over them. You can override the game's lines or add your own:

```json
{ "my-mod": { "rifle": { "name": "Rail Rifle", "desc": "Goes through walls." } } }
```

Content refers to a line by its key, like `"displayName": { "key": "my-mod.rifle.name" }`. To add a whole new language, include `"language": { "<code>": "<name of the language>" }` in the file.

## New content and balance changes

JSON files in `Data/` (subfolders are fine) each hold one entry or a list of them. They're read in path order.

### Creating something

```json
{
  "create": "NeonDystopia.Players.WeaponObject",
  "from": "Combat/Weapons/PlasmaGun",
  "path": "Combat/Weapons/my-mod.rail_rifle",
  "values": {
    "contentId": "my-mod.rail_rifle",
    "displayName": { "key": "my-mod.rifle.name" },
    "minDamage": 14,
    "maxDamage": 22
  }
}
```

`create` is the full type name: one of the game's content types, or a type from your own DLL. `path` is where the new asset lives, and its last part has to start with your mod id and a dot.

`from` is optional but you'll usually want it: the new asset starts as a copy of an existing one, so it keeps the prefabs, sprites and other references you can't write in JSON. Then `values` only lists what changes.

Any id you add (`contentId`, `buffId`, the `id` of a character, skin, room or lore archive) also starts with `my-mod.`, and has to be new.

Field names are the ones Unity saves, so open the game's `.asset` files if you're unsure. A new weapon or pickup shows up in shops and chests that already sell things of its kind, following its `storeSpawnProbability` and `treasureSpawnProbability`. Set the probability to 0 to keep it out.

`Samples/salvage` creates a weapon, a buff and the pickup that gives it.

### Changing the game's content

```json
{
  "patch": "Combat/Weapons/PlasmaGun",
  "set": { "minDamage": 7, "treasureSpawnProbability": { "probability": 0.4 } }
}
```

`set` only touches the fields you name, objects included. Lists have `append`, `insert` and `remove`:

```json
"append": { "someList": [ ... ] },
"insert": { "someList": { "index": 0, "items": [ ... ] } },
"remove": { "someList": [ ... ] }
```

Paths can go into nested fields (`rules[0].source.items`) but not into another asset. To change the weapon a character starts with, patch that weapon, not `defaultWeapon.damage`. For a component on a prefab, add `"component": "<full type name>"`.

### Pointing at assets

Wherever a field expects an asset, give a string:

- `Combat/Weapons/PlasmaGun` (or `base:Combat/Weapons/PlasmaGun`): a game asset, or one another mod added at that path
- `mod:Textures/rifle.png`: a file in your mod
- `bundle:<bundle>/<asset>`: something from one of your bundles

### What you can't do

The game's skins and overlays can't be changed or copied, since they're sold. You can add your own skins, and everyone gets those for free.

Client mods can't have a `Data/` folder.

## Prefabs, animations and other Unity assets

For anything that needs Unity itself, you build an asset bundle:

1. Make a project with **Unity 6000.6.4f1**. It has to be that exact version, or the game won't load your bundles.
2. Put `Editor/NeonModKit.cs` in the project's `Assets/Editor/`.
3. If your prefabs use the game's scripts, copy the `NeonDystopia.*.dll` files from `<Game>_Data/Managed` into `Assets/GameAssemblies/`.
4. Create a `Mod/` folder next to `Assets/` with your `mod.json` and the rest of the mod.
5. Put Unity assets in `Assets/ModContent/`. Anything in `Assets/ModContent/Resources/` replaces or adds the game asset at that path.
6. **Neon Dystopia > Build bundles** builds for Windows, Linux and macOS, into `Mod/Bundles/`. You need each platform's build support module. Unity has to switch the project to each platform in turn, so a build takes a while. The script puts your platform back at the end. Players on a platform you didn't build for still get the mod, just without the bundle, and the Mods screen warns them.

For materials, use URP 2D's sprite materials (same URP version as the game) or your own. The game's own shaders can't be used from a bundle for now.

## Code

A DLL in `Assemblies/` can do pretty much anything. The game calls every class that implements `INeonMod`:

```csharp
public class MyMod : INeonMod
{
    public void OnLoaded(ModContext context)
    {
        context.RegisterChatCommand(new MyCommand());
        new Harmony(context.HarmonyId).PatchAll(typeof(MyMod).Assembly);
    }
}
```

`ModContext` has:

- `RegisterAsset(path, assets)`: add or replace assets at a game path
- `RegisterChatCommand(command)`: a new chat command. Using it marks the run as assisted, which turns achievements off for that run.
- `AddNetworkPrefab(prefab)`: a prefab the host can spawn (gameplay mods only)
- `AllModsLoaded`: an event raised once every mod is in
- `Log`, `LogWarning`, `LogError`

Harmony patches are for gameplay mods only. Use the `0Harmony.dll` (2.3.3) that comes with the game, under `context.HarmonyId`. Don't call `UnpatchAll()` without an id: that would remove every other mod's patches too.

The game won't load native plugins, DLLs named `NeonDystopia*` or `Assembly-CSharp`, or a DLL whose name is already taken.

Code runs with the same rights as the game, so players are asked before a mod with code or bundles runs for the first time, and again each time its files change.

`Samples/more-tips` is a complete code mod. Compile it with its `build.sh`, which uses the C# compiler that comes with Unity (the variables it needs are at the top of the script). We've only run it on Linux. On other systems, a .NET Standard 2.1 class library that references the game's `Managed` DLLs and `0Harmony.dll` does the same job.

## Multiplayer

**Gameplay** mods have to match for everyone in a lobby: same id, same version, same files. The lobby lists them. When someone joins without one of them, the game offers to download it from the Workshop, checks it against the host's copy, and restarts into a profile just for that lobby. Their usual mod list is left alone.

**Client** mods (art, sound, translations) can differ from one player to the next and don't count for lobbies. They can't have `Data/`, network prefabs or patches, and their code is only supposed to register sprites, textures, audio, fonts and text.

With a gameplay mod, or any mod with code, progression goes to a separate save (`progression.modded.json`) and achievements are off. Client mods without code keep the normal save and achievements.

## Testing and publishing

- **Neon Dystopia > Install in the game** copies your `Mod/` folder into the game's `Mods/` folder.
- Launch the game with `-modsdev` to skip the permission prompt for your local mods.
- `-nomods` starts the game without any mod. If the game closes while it's loading mods, the next launch skips them too.
- To publish, open the Mods screen in the Steam version of the game and press **Publish** on your mod. The item stays hidden until you accept the Workshop agreement on its page.

## Samples

- `boot-prints` (client): two replaced sprites, nothing else.
- `salvage` (gameplay): a weapon and a stim pickup created with `from`, a damage patch on the Plasma Gun, English and French text.
- `more-tips` (gameplay, with code): a `/tip` chat command and a Harmony patch that puts a tip back on the death screen, with text read through `L.Get`. It's a gameplay mod only because patching the game's code requires it.

## License

Everything in this repository is under [MIT No Attribution](LICENSE): copy the kit and the samples into your own mods, change them, publish them, no credit needed.

That covers this repository only. Neon Dystopia itself, its art, sound, data and name are not part of it, and neither are the game's DLLs: `build.sh` references the ones from your own install.
