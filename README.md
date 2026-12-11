# Neon Dystopia mods

Everything you need to make mods for Neon Dystopia: this guide, a small Unity editor script, and five example mods.

If you just want to see a mod working, copy `Samples/boot-prints` into your `Mods` folder (see below), open the game, turn it on in the **Mods** screen and restart. Footprints in puddles now look like boot treads.

## Where mods go

A mod is a folder with a `mod.json` in it. The game picks mods up from:

- the `Mods` folder next to the game's executable (next to the `.app` on macOS)
- the `Mods` folder in the game's data folder. The **Open folder** button of the Mods screen takes you there. Otherwise:
  - Windows: `%USERPROFILE%\AppData\LocalLow\Western Light Studio\Neon Dystopia`
  - Linux: `~/.config/unity3d/Western Light Studio/Neon Dystopia`
  - macOS: `~/Library/Application Support/Western Light Studio/Neon Dystopia`
- Steam Workshop items you're subscribed to
- mods installed from mod.io, in the game's Mods screen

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

`gameVersion` accepts `*`, `=1.0.0`, `>=0.0.700`, `<1.0.0`, `^1.2.0` and `~1.2.0`. Outside the range, the game won't load the mod. The game's version is the one in its menus; the letter at the end of a beta's (`0.1.47b`) is ignored.

Optional fields:

- `dependencies`: mods that have to be loaded before yours, e.g. `[{ "id": "other-mod", "version": "^1.0.0" }]`
- `loadAfter`: ids of mods that should load before yours if they're installed
- `assemblies`: which DLLs of `Assemblies/` to load. Without it, all of them are.
- `workshopId`: you don't write this one. The game adds it the first time you publish, and uses it so players joining your lobby can download the mod.
- `modioId`: the number of your mod's page on mod.io. You add this one yourself, see [Testing and publishing](#testing-and-publishing).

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

Field names are those of the C# classes. To look them up, open `NeonDystopia.Game.dll` (in `<Game>_Data/Managed`) in a decompiler such as ILSpy. A wrong name shows up as a warning on your mod in the Mods screen. A new weapon or pickup shows up in shops and chests that already sell things of its kind, following its `storeSpawnProbability` and `treasureSpawnProbability`. Set the probability to 0 to keep it out.

`Samples/salvage` creates a weapon, a buff and the pickup that gives it.

### Copying a prefab

An enemy is a prefab with some twenty components on it, so you don't build one from scratch. You copy one of the game's and change what you need:

```json
{
  "create": "prefab",
  "from": "Prefabs/Enemies/Enemy2",
  "path": "Prefabs/Enemies/my-mod.diver",
  "components": {
    "NeonDystopia.Enemies.EnemyHealth": { "health": 16, "maxHealth": 16 },
    "NeonDystopia.Enemies.EnemyMovement": { "speed": 1.5 }
  },
  "renderers": { ".": { "sprite": "bundle:my-mod/diver.png" } },
  "clips": { "E2_wf": "bundle:my-mod/diver_down" }
}
```

- `components` sets fields on the game's scripts, on the prefab or one of its children. Set `health` and `maxHealth` together, or the enemy spawns with the old amount.
- `renderers` changes the `sprite` or `material` of a sprite renderer. The key is the child's name, or `.` for the prefab itself.
- `clips` swaps animation clips by name. The animator stays the game's, so the states and their timing don't change. If you get a name wrong, the warning lists the right ones.

Copies work over the network like the original. The walk clips of the three enemies are `E1_wf`, `E1_wb`, `E1_wl`, `E1_wr` (front, back, left, right), then `E2_` and `E3_`. They animate the `Sprite` of the `SpriteRenderer` on the prefab itself, loop, and last 0.67 s.

Enemies show up once a biome lists them, in its `enemies`. To add yours to the city, `append` it to `Dungeon/Biomes/Biome1`. To make a biome, create a `NeonDystopia.World.BiomeData` from that one and `insert` it into the `biomes` of `Dungeon/Biomes/BiomeCatalog`, in the order they're played. `Samples/flooded-depot` does both.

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

Set up tiles, layers and sorting layers like the game's: sprites at 24 pixels per unit with point filtering, 24x24 tiles, and `Samples/flooded-depot/ProjectSettings/TagManager.asset` for the layers. Wall tiles that connect to each other use `RuleTile`, from the 2D Tilemap Extras package (9.0.1).

### Using the game's materials

A bundle can't contain the game's shaders, but your prefabs can still use its materials. Make an empty material at the game's path under `Assets/GameMaterials/`, say `Assets/GameMaterials/Materials/VFX/M_NeonTube.mat`, and put it on your renderers. Leave it on any shader, it won't look right in your project. When the game loads your bundle, it turns that material into its own `Materials/VFX/M_NeonTube`.

Some useful ones:

- `Materials/Mat_SpriteLitArtSnap`: characters and enemies, lit, snapped to the pixel grid
- `Materials/VFX/M_SpriteUnlit`: sprites that ignore lighting (LEDs, screens)
- `Materials/VFX/M_NeonTube`: neon tubes
- `Materials/VFX/Decor/M_DecorSteam`, `Materials/VFX/Decor/M_DecorSpark`: decor particles

URP's own sprite materials work without any of this, as long as you use the game's URP version (17.6.0). The materials of the game's cosmetics can't be used.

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

### Supers and skill nodes

A gameplay mod can add its own supers and skill tree nodes, in two steps: a class in your DLL, then a few lines of JSON that put it in a character's tree.

For a super, extend `CustomSuper`:

```csharp
public sealed class Discharge : CustomSuper
{
    public float radius = 4.5f;   // set from JSON

    // Refuse the press and keep the gauge full.
    public override bool CanStart(SuperCast cast) => cast.EnemiesWithin(cast.Position, radius).Count > 0;

    // The super. Runs on the host.
    public override IEnumerator Run(SuperCast cast)
    {
        yield return new WaitForSeconds(0.4f);
        foreach (EnemyHealth enemy in cast.EnemiesWithin(cast.Position, radius))
        {
            cast.Show(0, cast.Position, enemy.transform.position);
            cast.Hit(enemy, 3f);   // 3 times the weapon's max damage
        }
    }

    // What everyone sees. Runs on every player's game, each time you call cast.Show.
    public override void Show(PlayerSuper player, int cue, Vector2 from, Vector2 to) => TempestFx.Arc(from, to);
}
```

The gauge charges with hits and kills. It's emptied when the super starts, and the super ends when `Run` does, or when the player dies.

For a node, extend `SkillNodeMechanic` and override what you need:

| Method | Runs on | When |
|---|---|---|
| `OwnerAttackBonus` | the player's game | an attack starts; return 0.2 for +20% damage, within the game's cap |
| `OwnerDashed` | the player's game | the player dashes |
| `ServerHitLanded` | the host | the player hits an enemy |
| `ServerHitTaken` | the host | an enemy hits the player |

Your object is shared by every player who has the node, so don't keep a player's cooldown or counter in its fields: put it in `use.State`. `use.Rank` is the rank they bought, and `use.Node` has the node's `amount`, `seconds` and `count`.

Then, in `Data/`, create both and patch the tree:

```json
[
  { "create": "MyMod.Discharge", "path": "Characters/Vector/my-mod.discharge", "values": { "radius": 5 } },
  { "create": "MyMod.LiveWire", "path": "Characters/Vector/my-mod.live_wire" },
  {
    "patch": "Characters/Vector/SkillTree",
    "set": {
      "trunk[3].nodes[0]": { "super": "Characters/Vector/my-mod.discharge", "nameKey": "my-mod.discharge.name", "descriptionKey": "my-mod.discharge.desc" },
      "trunk[2].nodes[0]": { "effect": "None", "mechanic": "Characters/Vector/my-mod.live_wire", "nameKey": "my-mod.live_wire.name", "descriptionKey": "my-mod.live_wire.desc" }
    }
  }
]
```

A tree has a `trunk`, `branchA.tiers` and `branchB.tiers`, each a list of tiers counted from the bottom, starting at 0. The characters' folders are `Vector`, `Sherif` (Draid) and `Pirate` (Larmorik). `Samples/overload` is this example, complete.

### Patches and DLLs

Harmony patches are for gameplay mods only. Use the `0Harmony.dll` (2.3.3) that comes with the game, under `context.HarmonyId`. Don't call `UnpatchAll()` without an id: that would remove every other mod's patches too.

The game won't load native plugins, DLLs named `NeonDystopia*` or `Assembly-CSharp`, or a DLL whose name is already taken.

Code runs with the same rights as the game, so players are asked before a mod with code or bundles runs for the first time, and again each time its files change.

`Samples/more-tips` is a complete code mod. Compile it with its `build.sh`, which uses the C# compiler that comes with Unity (the variables it needs are at the top of the script). We've only run it on Linux. On other systems, a .NET Standard 2.1 class library that references the game's `Managed` DLLs and `0Harmony.dll` does the same job.

If you build your mod on a machine without the game, each game version's own assemblies are attached to a [release](https://github.com/western-light/neon-dystopia-mods/releases) of this repository, with PurrNet and Harmony. Unity's assemblies aren't in there: take them from your editor and your project's packages.

## Multiplayer

**Gameplay** mods have to match for everyone in a lobby: same id, same version, same files. The lobby lists them. When someone joins without one of them, the game offers to download it from the Workshop or mod.io, checks it against the host's copy, and restarts into a profile just for that lobby. Their usual mod list is left alone.

**Client** mods (art, sound, translations) can differ from one player to the next and don't count for lobbies. They can't have `Data/`, network prefabs or patches, and their code is only supposed to register sprites, textures, audio, fonts and text.

With a gameplay mod, or any mod with code, progression goes to a separate save (`progression.modded.json`) and achievements are off. Client mods without code keep the normal save and achievements.

## Testing and publishing

- **Neon Dystopia > Install in the game** copies your `Mod/` folder into the game's `Mods/` folder.
- Launch the game with `-modsdev` to skip the permission prompt for your local mods.
- `-nomods` starts the game without any mod. If the game closes while it's loading mods, the next launch skips them too.
- To publish, open the Mods screen in the Steam version of the game and press **Publish** on your mod. The item stays hidden until you accept the Workshop agreement on its page.
- To publish on mod.io, which is where players without Steam get their mods, zip the mod's folder and upload it on the game's mod.io page. The zip has to hold one mod. Tag it like the Workshop does: `Client` or `Gameplay`, plus `Contains code` and `Asset bundles` if they apply.

To let Steam and Epic players join each other with your mod, publish the same files in both places, `mod.json` included:

1. Publish on the Workshop from the game, which writes `workshopId` in your `mod.json`.
2. Create the page on mod.io, and add its number as `"modioId": "123456"`.
3. Update the Workshop item, and upload that same folder to mod.io.

## Samples

- `boot-prints` (client): two replaced sprites, nothing else.
- `salvage` (gameplay): a weapon and a stim pickup created with `from`, a damage patch on the Plasma Gun, English and French text.
- `flooded-depot` (gameplay, with a bundle): a short biome at the start of a run, with its own floor, walls and a wall pump, and an enemy copied from the game with new animations. It's a whole Unity project laid out as described above, and the mod itself is the `Mod/` folder. Only the Linux bundles are in the repository: on Windows or macOS, open the project with Unity 6000.6.4f1, add `NeonModKit.cs` to `Assets/Editor/` and build them.
- `more-tips` (gameplay, with code): a `/tip` chat command and a Harmony patch that puts a tip back on the death screen, with text read through `L.Get`. It's a gameplay mod only because patching the game's code requires it.
- `overload` (gameplay, with code): a super and a skill node for Vector, with their JSON and text. Needs game version 0.1.48. Compile it with its `build.sh`.

## License

Everything in this repository is under [MIT No Attribution](LICENSE): copy the kit and the samples into your own mods, change them, publish them, no credit needed.

That covers this repository only. Neon Dystopia itself, its art, sound, data and name are not part of it, and neither are the game's DLLs: `build.sh` references the ones from your own install.
