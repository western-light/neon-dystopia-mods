// Goes in Assets/Editor of your mod project. See the README for the project layout.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace NeonDystopiaModKit
{
    public static class NeonModKit
    {
        // mod.json, Data/, Localization/... live in Mod/, next to Assets/.
        const string ModFolder = "Mod";
        // Everything in here goes into the bundle. ModContent/Resources/ mirrors the game's Resources paths.
        const string ContentFolder = "Assets/ModContent";
        const string ResourcesFolder = ContentFolder + "/Resources/";
        // Stand-ins for the game's materials, at the game's path: Assets/GameMaterials/Materials/Foo.mat becomes the
        // game's Materials/Foo when the bundle loads. Their own shader and settings don't matter.
        const string GameMaterialsFolder = "Assets/GameMaterials/";

        // The game looks for Bundles/<BuildTarget name>/.
        static readonly BuildTarget[] Platforms =
        {
            BuildTarget.StandaloneWindows64,
            BuildTarget.StandaloneLinux64,
            BuildTarget.StandaloneOSX,
        };

#pragma warning disable 0649 // filled by JsonUtility
        [Serializable]
        class Manifest
        {
            public string id;
            public string version;
            public string scope;
        }
#pragma warning restore 0649

        static string ModRoot => Path.Combine(Path.GetDirectoryName(Application.dataPath), ModFolder);

        [MenuItem("Neon Dystopia/Check mod.json")]
        static void CheckManifest()
        {
            if (LoadManifest() != null) Debug.Log("mod.json is fine.");
        }

        [MenuItem("Neon Dystopia/Build bundles")]
        static void BuildBundles()
        {
            var manifest = LoadManifest();
            if (manifest == null) return;

            var assets = CollectAssets();
            if (assets.Count == 0)
            {
                Debug.LogWarning($"Nothing to build: {ContentFolder} is missing or empty.");
                return;
            }
            var materials = UsedGameMaterials(assets);
            var everything = new List<string>(assets);
            everything.AddRange(materials);
            var bundle = new AssetBundleBuild { assetBundleName = manifest.id, assetNames = everything.ToArray() };

            // Building for another platform switches the whole project to it. Start with the active one, and switch
            // back once done.
            BuildTarget active = EditorUserBuildSettings.activeBuildTarget;
            var platforms = new List<BuildTarget>(Platforms);
            if (platforms.Remove(active)) platforms.Insert(0, active);

            try
            {
                foreach (var platform in platforms)
                    BuildFor(platform, bundle, manifest.id, assets, materials);
            }
            finally
            {
                if (EditorUserBuildSettings.activeBuildTarget != active)
                    EditorUserBuildSettings.SwitchActiveBuildTarget(BuildPipeline.GetBuildTargetGroup(active), active);
            }
        }

        static void BuildFor(BuildTarget platform, AssetBundleBuild bundle, string id, List<string> assets,
            List<string> materials)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, platform))
            {
                Debug.LogWarning($"Skipping {platform}: its build support module isn't installed.");
                return;
            }

            // Start from an empty folder so a renamed or removed bundle doesn't stay behind.
            string output = Path.Combine(ModRoot, "Bundles", platform.ToString());
            if (Directory.Exists(output)) Directory.Delete(output, true);
            Directory.CreateDirectory(output);

            var result = BuildPipeline.BuildAssetBundles(new BuildAssetBundlesParameters
            {
                outputPath = output,
                bundleDefinitions = new[] { bundle },
                options = BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode,
                targetPlatform = platform,
            });
            if (result == null)
            {
                Debug.LogError($"{platform}: the build failed, the errors above say why.");
                return;
            }

            File.WriteAllText(Path.Combine(output, id + ".paths.json"), GamePaths(assets, ResourcesFolder));
            if (materials.Count > 0)
                File.WriteAllText(Path.Combine(output, id + ".materials.json"), GamePaths(materials, GameMaterialsFolder));
            Debug.Log($"{platform}: built '{id}' with {assets.Count} assets.");
        }

        static List<string> CollectAssets()
        {
            var assets = new List<string>();
            if (!AssetDatabase.IsValidFolder(ContentFolder)) return assets;

            foreach (string guid in AssetDatabase.FindAssets("", new[] { ContentFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetDatabase.IsValidFolder(path)) continue;
                // Scripts never go in a bundle (they come from the game or your DLL), and a scene can't share a
                // bundle with other assets.
                string extension = Path.GetExtension(path);
                if (extension == ".cs") continue;
                if (extension == ".unity")
                {
                    Debug.LogWarning($"Skipping {path}: scenes aren't supported.");
                    continue;
                }
                assets.Add(path);
            }
            return assets;
        }

        // The game can only find a stand-in by name, so the ones our assets use have to be listed in the bundle.
        static List<string> UsedGameMaterials(List<string> assets)
        {
            var materials = new List<string>();
            foreach (string path in AssetDatabase.GetDependencies(assets.ToArray(), true))
                if (path.StartsWith(GameMaterialsFolder, StringComparison.Ordinal) && path.EndsWith(".mat", StringComparison.Ordinal))
                    materials.Add(path);
            return materials;
        }

        // Unity lower-cases asset names inside a bundle, so we write down the real game path of each one.
        static string GamePaths(List<string> assets, string folder)
        {
            var lines = new List<string>();
            foreach (string asset in assets)
            {
                if (!asset.StartsWith(folder, StringComparison.Ordinal)) continue;
                string gamePath = asset.Substring(folder.Length);
                gamePath = gamePath.Substring(0, gamePath.Length - Path.GetExtension(gamePath).Length);
                lines.Add($"  \"{Escape(gamePath)}\": \"{Escape(asset.ToLowerInvariant())}\"");
            }
            return "{\n" + string.Join(",\n", lines) + "\n}\n";
        }

        static string Escape(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"");

        [MenuItem("Neon Dystopia/Install in the game")]
        static void Install()
        {
            var manifest = LoadManifest();
            if (manifest == null) return;

            string target = Path.Combine(GameDataFolder(), "Mods", manifest.id);
            if (Directory.Exists(target)) Directory.Delete(target, true);
            CopyFolder(ModRoot, target);
            Debug.Log($"Installed in {target}. Launch the game with -modsdev, turn the mod on in the Mods screen and restart.");
        }

        // Logs what's wrong and returns null if the mod can't be built or installed.
        static Manifest LoadManifest()
        {
            string file = Path.Combine(ModRoot, "mod.json");
            if (!File.Exists(file))
            {
                Debug.LogError($"No mod.json in {ModRoot}.");
                return null;
            }

            Manifest manifest;
            try
            {
                manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(file));
            }
            catch (Exception e) // the exception type for bad JSON isn't documented
            {
                Debug.LogError("mod.json isn't valid JSON: " + e.Message);
                return null;
            }
            if (manifest == null)
            {
                Debug.LogError("mod.json is empty.");
                return null;
            }

            bool ok = true;
            if (manifest.id == null || !Regex.IsMatch(manifest.id, "^[a-z0-9][a-z0-9_-]{1,47}$"))
            {
                Debug.LogError("The id has to be 2 to 48 characters: lowercase letters, digits, '_' or '-'.");
                ok = false;
            }
            if (string.IsNullOrEmpty(manifest.version))
            {
                Debug.LogError("mod.json has no version (something like 1.0.0).");
                ok = false;
            }
            if (!string.IsNullOrEmpty(manifest.scope) && manifest.scope != "gameplay" && manifest.scope != "client")
            {
                Debug.LogError("scope is either \"gameplay\" or \"client\".");
                ok = false;
            }
            if (manifest.scope == "client" && Directory.Exists(Path.Combine(ModRoot, "Data")))
            {
                Debug.LogError("Client mods can't have a Data/ folder. Switch the scope to gameplay or remove it.");
                ok = false;
            }
            return ok ? manifest : null;
        }

        // Where the game keeps its saves and the Mods/ folder (Application.persistentDataPath of the game).
        static string GameDataFolder()
        {
            const string company = "Western Light Studio";
            const string game = "Neon Dystopia";
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

            if (Application.platform == RuntimePlatform.WindowsEditor)
                return Path.Combine(home, "AppData", "LocalLow", company, game);
            if (Application.platform == RuntimePlatform.OSXEditor)
                return Path.Combine(home, "Library", "Application Support", company, game);

            string config = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
            if (string.IsNullOrEmpty(config)) config = Path.Combine(home, ".config");
            return Path.Combine(config, "unity3d", company, game);
        }

        static void CopyFolder(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (string file in Directory.GetFiles(from))
                File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
            foreach (string dir in Directory.GetDirectories(from))
                CopyFolder(dir, Path.Combine(to, Path.GetFileName(dir)));
        }
    }
}
