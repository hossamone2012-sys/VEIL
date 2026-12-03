using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace VEIL.EditorTools
{
    /// <summary>
    /// Asset pipeline: configures texture importers (sprite slicing grids), builds
    /// animation clips from sliced frames, creates AnimatorControllers and
    /// CharacterProfile assets. Menu: VEIL > Assets
    /// </summary>
    public static class VeilAssetPipeline
    {
        private const string ArtRoot = "Assets/VEIL/Art";
        private const string AnimRoot = "Assets/VEIL/Animations";
        private const string DataRoot = "Assets/VEIL/Data";

        private static readonly Dictionary<string, (int frames, float fps, bool loop)> CharStates =
            new Dictionary<string, (int, float, bool)>
            {
                { "idle", (6, 6f, true) },
                { "walk", (8, 10f, true) },
                { "run", (8, 12f, true) },
                { "jump", (4, 8f, false) },
                { "fall", (4, 8f, true) },
                { "land", (4, 10f, false) },
                { "dash", (4, 14f, false) },
                { "climb", (6, 8f, true) },
                { "attack", (5, 12f, false) },
                { "hurt", (3, 10f, false) },
                { "death", (6, 8f, false) },
                { "ability", (5, 10f, false) },
                { "cine", (2, 4f, true) },
            };

        private static readonly Dictionary<string, int> EnemyCellW = new Dictionary<string, int>
        {
            { "enemy_veil_wisp", 32 },
            { "enemy_hollow_sentinel", 48 },
            { "enemy_drowned_remnant", 48 },
            { "enemy_observatory_keeper", 48 },
            { "enemy_forgotten_citizen", 40 },
            { "enemy_memory_leech", 36 },
            { "enemy_shard_stalker", 52 },
            { "enemy_veilbound_knight", 56 },
        };

        [MenuItem("VEIL/Assets/Import All Sprites", priority = 20)]
        public static void ImportSprites()
        {
            int count = 0;

            foreach (var c in new[] { "hoss", "abdo" })
            {
                foreach (var state in CharStates.Keys)
                {
                    string path = $"{ArtRoot}/Characters/{c}_{state}.png";
                    if (!File.Exists(path)) continue;
                    SliceGrid(path, 64, 72, 50);
                    count++;
                }
            }

            foreach (var kv in EnemyCellW)
            {
                string path = $"{ArtRoot}/Enemies/{kv.Key}.png";
                if (!File.Exists(path)) continue;
                SliceGrid(path, kv.Value, CellHeight(kv.Key), 50);
                count++;
            }

            foreach (var path in Directory.GetFiles($"{ArtRoot}/Enemies", "boss_*.png"))
            {
                SliceGrid(path, 128, 128, 50);
                count++;
            }

            foreach (var path in Directory.GetFiles($"{ArtRoot}/Environments", "tiles_*.png"))
            {
                SliceGrid(path, 16, 16, 16);
                count++;
            }

            foreach (var path in Directory.GetFiles($"{ArtRoot}/Environments", "water_*.png"))
            {
                SliceGrid(path, 64, 32, 32);
                count++;
            }

            foreach (var path in Directory.GetFiles($"{ArtRoot}/Environments", "bg_*.png"))
                ConfigureSingle(path, 24);

            foreach (var path in Directory.GetFiles($"{ArtRoot}/Environments", "prop_*.png"))
                ConfigureSingle(path, 50);

            foreach (var path in Directory.GetFiles($"{ArtRoot}/UI", "*.png"))
                ConfigureSingle(path, Path.GetFileName(path) == "title_keyart.png" ? 32 : 100);

            AssetDatabase.Refresh();
            Debug.Log($"VEIL: imported and sliced {count} sprite sheets.");
        }

        private static int CellHeight(string enemyName)
        {
            switch (enemyName)
            {
                case "enemy_hollow_sentinel":
                case "enemy_drowned_remnant":
                case "enemy_observatory_keeper": return 56;
                case "enemy_forgotten_citizen": return 48;
                case "enemy_memory_leech": return 28;
                case "enemy_shard_stalker": return 40;
                case "enemy_veilbound_knight": return 64;
                default: return 32;
            }
        }

        private static void SliceGrid(string path, int cellW, int cellH, int ppu)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) return;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            int cols = tex != null ? Mathf.Max(1, tex.width / cellW) : 1;
            int rows = tex != null ? Mathf.Max(1, tex.height / cellH) : 1;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMode = (int)SpriteImportMode.Multiple;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spritePixelsPerUnit = ppu;
            settings.alphaIsTransparency = true;
            settings.mipmapEnabled = false;
            settings.filterMode = FilterMode.Bilinear;
            importer.SetTextureSettings(settings);
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android",
                overridden = true,
                maxTextureSize = 2048,
                format = TextureImporterFormat.ASTC_6x6,
                textureCompression = TextureImporterCompression.Compressed,
            });

            var metas = new List<SpriteMetaData>();
            for (int row = 0; row < rows; row++)
            {
                for (int col = 0; col < cols; col++)
                {
                    metas.Add(new SpriteMetaData
                    {
                        name = $"{Path.GetFileNameWithoutExtension(path)}_{row * cols + col}",
                        rect = new Rect(col * cellW, (rows - 1 - row) * cellH, cellW, cellH),
                        alignment = (int)SpriteAlignment.Center,
                        border = Vector4.zero,
                    });
                }
            }
            importer.spritesheet = metas.ToArray();
            importer.SaveAndReimport();
        }

        private static void ConfigureSingle(string path, int ppu)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) return;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spritePixelsPerUnit = ppu;
            settings.alphaIsTransparency = true;
            settings.mipmapEnabled = false;
            settings.filterMode = FilterMode.Bilinear;
            importer.SetTextureSettings(settings);
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android",
                overridden = true,
                maxTextureSize = 2048,
                format = TextureImporterFormat.ASTC_6x6,
                textureCompression = TextureImporterCompression.Compressed,
            });
            importer.SaveAndReimport();
        }

        // ---------- animation ----------

        [MenuItem("VEIL/Assets/Build Animations", priority = 21)]
        public static void BuildAnimations()
        {
            Directory.CreateDirectory($"{AnimRoot}/Characters");
            Directory.CreateDirectory($"{AnimRoot}/Enemies");

            int clips = 0;
            foreach (var c in new[] { "hoss", "abdo" })
            {
                var controller = AnimatorController.CreateAnimatorControllerAtPath($"{AnimRoot}/Characters/{c}.controller");
                var root = controller.layers[0].stateMachine;
                AnimatorState defaultState = null;

                foreach (var kv in CharStates)
                {
                    var clip = BuildSpriteClip(
                        $"{ArtRoot}/Characters/{c}_{kv.Key}.png",
                        $"{AnimRoot}/Characters/{c}_{kv.Key}.anim",
                        kv.Value.fps, kv.Value.loop);
                    if (clip == null) continue;
                    clips++;
                    var state = root.AddState(kv.Key);
                    state.motion = clip;
                    state.speed = 1f;
                    if (kv.Key == "idle") defaultState = state;
                }
                if (defaultState != null) root.defaultState = defaultState;
            }

            clips += BuildSingleSheetAnims($"{ArtRoot}/Enemies", "enemy_*", $"{AnimRoot}/Enemies", 8f, true);
            clips += BuildSingleSheetAnims($"{ArtRoot}/Enemies", "boss_*", $"{AnimRoot}/Enemies", 8f, true);

            AssetDatabase.SaveAssets();
            Debug.Log($"VEIL: built {clips} animation clips and animator controllers.");
        }

        private static int BuildSingleSheetAnims(string folder, string search, string outFolder, float fps, bool loop)
        {
            int count = 0;
            foreach (var path in Directory.GetFiles(folder, search))
            {
                string baseName = Path.GetFileNameWithoutExtension(path);
                var clip = BuildSpriteClip(path, $"{outFolder}/{baseName}.anim", fps, loop);
                if (clip == null) continue;
                count++;

                var controller = AnimatorController.CreateAnimatorControllerAtPath($"{outFolder}/{baseName}.controller");
                var state = controller.layers[0].stateMachine.AddState(baseName);
                state.motion = clip;
                controller.layers[0].stateMachine.defaultState = state;
            }
            return count;
        }

        private static AnimationClip BuildSpriteClip(string sheetPath, string outPath, float fps, bool loop)
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(sheetPath)
                .OfType<Sprite>()
                .OrderBy(s => ParseTrailingIndex(s.name))
                .ToArray();
            if (sprites.Length == 0) return null;

            var clip = new AnimationClip { frameRate = fps };
            var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            var keys = new ObjectReferenceKeyframe[sprites.Length];
            float step = 1f / Mathf.Max(1f, fps);
            for (int i = 0; i < sprites.Length; i++)
                keys[i] = new ObjectReferenceKeyframe { time = i * step, value = sprites[i] };
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            AssetDatabase.CreateAsset(clip, outPath);
            return clip;
        }

        private static int ParseTrailingIndex(string name)
        {
            int underscore = name.LastIndexOf('_');
            return underscore >= 0 && int.TryParse(name.Substring(underscore + 1), out int idx) ? idx : 0;
        }

        // ---------- data assets ----------

        [MenuItem("VEIL/Assets/Create Character Profiles", priority = 22)]
        public static void CreateProfiles()
        {
            Directory.CreateDirectory(DataRoot);
            CreateProfile("HOSS", Player.CharacterKind.HOSS, new Color(0.35f, 0.85f, 1f), new Color(1f, 0.92f, 0.55f));
            CreateProfile("ABDO", Player.CharacterKind.ABDO, new Color(0.75f, 0.55f, 1f), new Color(0.45f, 1f, 0.95f));
            AssetDatabase.SaveAssets();
        }

        private static void CreateProfile(string name, Player.CharacterKind kind, Color silhouette, Color accent)
        {
            string path = $"{DataRoot}/{name}_Profile.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Player.CharacterProfile>(path);
            if (existing != null) return;
            var profile = ScriptableObject.CreateInstance<Player.CharacterProfile>();
            profile.kind = kind;
            profile.displayName = name;
            profile.silhouetteColor = silhouette;
            profile.accentColor = accent;
            AssetDatabase.CreateAsset(profile, path);
        }

        // ---------- helpers ----------

        public static Sprite LoadSprite(string path, int index = 0)
        {
            var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
                .OrderBy(s => ParseTrailingIndex(s.name)).ToArray();
            return sprites.Length > index ? sprites[index] : sprites.FirstOrDefault();
        }

        public static Sprite[] LoadFrames(string path)
        {
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
                .OrderBy(s => ParseTrailingIndex(s.name)).ToArray();
        }

        public static AnimationClip LoadClip(string path) =>
            AssetDatabase.LoadAssetAtPath<AnimationClip>(path);

        public static RuntimeAnimatorController LoadController(string name) =>
            AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{AnimRoot}/Characters/{name}.controller");

        public static RuntimeAnimatorController LoadEnemyController(string baseName) =>
            AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{AnimRoot}/Enemies/{baseName}.controller");

        public static AudioClip LoadAudio(string fileName) =>
            AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/VEIL/Audio/{fileName}");
    }
}
