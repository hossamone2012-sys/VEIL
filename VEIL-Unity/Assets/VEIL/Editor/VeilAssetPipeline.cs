using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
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
        private const string VfxRoot = "Assets/VEIL/Resources/VFX";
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
                    SliceGrid(path, 256, 288, 200, TextureImporterFormat.ASTC_4x4);
                    count++;
                }
            }

            foreach (var kv in EnemyCellW)
            {
                string path = $"{ArtRoot}/Enemies/{kv.Key}.png";
                if (!File.Exists(path)) continue;
                SliceGrid(path, kv.Value * 4, CellHeight(kv.Key) * 4, 200, TextureImporterFormat.ASTC_4x4);
                count++;
            }

            foreach (var path in Directory.GetFiles($"{ArtRoot}/Enemies", "boss_*.png"))
            {
                SliceGrid(path, 512, 512, 200, TextureImporterFormat.ASTC_4x4);
                count++;
            }

            foreach (var path in Directory.GetFiles($"{ArtRoot}/Environments", "tiles_*.png"))
            {
                SliceGrid(path, 64, 64, 64);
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

            var vfxCells = new Dictionary<string, (int, int)>
            {
                { "vfx_hit", (48, 48) }, { "vfx_dust", (32, 32) }, { "vfx_checkpoint", (48, 48) },
                { "vfx_shard", (32, 32) }, { "vfx_gate", (48, 48) }, { "vfx_dash", (48, 48) },
                { "vfx_echo", (48, 48) },
            };
            foreach (var kv in vfxCells)
            {
                string path = $"{VfxRoot}/{kv.Key}.png";
                if (!File.Exists(path)) continue;
                SliceGrid(path, kv.Value.Item1, kv.Value.Item2, 50);
                count++;
            }

            foreach (var path in Directory.GetFiles($"{ArtRoot}/Environments", "deco_*.png"))
            {
                SliceGrid(path, 96, 96, 50);
                count++;
            }

            foreach (var path in Directory.GetFiles($"{ArtRoot}/Environments", "foam_*.png"))
            {
                SliceGrid(path, 64, 16, 32);
                count++;
            }

            foreach (var path in Directory.GetFiles($"{ArtRoot}/Environments", "particle_*.png"))
                ConfigureSingle(path, 100);

            AssetDatabase.Refresh();
            Debug.Log($"VEIL: imported and sliced {count} sprite sheets.");
        }

        [MenuItem("VEIL/Assets/Import Audio Settings", priority = 21)]
        public static void ImportAudioSettings()
        {
            const string audioDir = "Assets/VEIL/Resources/Audio";
            if (!Directory.Exists(audioDir)) return;
            int music = 0, sfx = 0;
            foreach (var path in Directory.GetFiles(audioDir, "*.wav"))
            {
                var importer = (AudioImporter)AssetImporter.GetAtPath(path);
                if (importer == null) continue;
                string file = Path.GetFileName(path);
                bool isLongForm = file.StartsWith("music_") || file.StartsWith("amb_");
                importer.forceToMono = true;
                var settings = importer.defaultSampleSettings;
                settings.loadType = isLongForm ? AudioClipLoadType.Streaming : AudioClipLoadType.CompressedInMemory;
                settings.preloadAudioData = !isLongForm;
                importer.defaultSampleSettings = settings;
                if (isLongForm)
                {
                    var android = importer.GetOverrideSampleSettings("Android");
                    android.compressionFormat = AudioCompressionFormat.Vorbis;
                    android.quality = 0.72f;
                    importer.SetOverrideSampleSettings("Android", android);
                    var standalone = importer.GetOverrideSampleSettings("Standalone");
                    standalone.compressionFormat = AudioCompressionFormat.Vorbis;
                    standalone.quality = 0.8f;
                    importer.SetOverrideSampleSettings("Standalone", standalone);
                    music++;
                }
                else
                {
                    var android = importer.GetOverrideSampleSettings("Android");
                    android.compressionFormat = AudioCompressionFormat.ADPCM;
                    importer.SetOverrideSampleSettings("Android", android);
                    sfx++;
                }
                importer.SaveAndReimport();
            }
            Debug.Log($"VEIL: audio import settings applied — {music} streaming tracks, {sfx} compressed one-shots.");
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

        private static void SliceGrid(string path, int cellW, int cellH, int ppu,
            TextureImporterFormat fmt = TextureImporterFormat.ASTC_6x6)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) return;
            importer.GetSourceTextureWidthAndHeight(out int srcW, out int srcH);
            int cols = Mathf.Max(1, Mathf.RoundToInt((float)srcW / cellW));
            int rows = Mathf.Max(1, Mathf.RoundToInt((float)srcH / cellH));
            cellW = Mathf.Max(1, srcW / cols);
            cellH = Mathf.Max(1, srcH / rows);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureType = TextureImporterType.Sprite;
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
                format = fmt,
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
            importer.SaveAndReimport();
            WriteMetaSlices(path, metas);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var verify = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Count();
            Debug.Log($"VEIL slice {Path.GetFileName(path)}: cols={cols} rows={rows} cell={cellW}x{cellH} rects={metas.Count} spritesAfterImport={verify}");
        }

        private static void WriteMetaSlices(string path, List<SpriteMetaData> metas)
        {
            string metaPath = path + ".meta";
            if (!File.Exists(metaPath)) return;
            string text = File.ReadAllText(metaPath);

            var existing = new Dictionary<string, string[]>();
            var entryRegex = new System.Text.RegularExpressions.Regex(
                @"- serializedVersion: 2\n      name: (\S+)\n(?:.*?\n)*?      weights: \[");
            foreach (System.Text.RegularExpressions.Match m in entryRegex.Matches(text))
                existing[m.Groups[1].Value] = m.Value.Split('\n');

            var sb = new System.Text.StringBuilder();
            sb.Append("    sprites:\n");
            foreach (var meta in metas)
            {
                string id = "";
                string iid = "0";
                if (existing.TryGetValue(meta.name, out var lines))
                {
                    foreach (var line in lines)
                    {
                        var t = line.Trim();
                        if (t.StartsWith("spriteID:")) id = t.Substring(9).Trim();
                        else if (t.StartsWith("internalID:")) iid = t.Substring(11).Trim();
                    }
                }
                if (string.IsNullOrEmpty(id))
                    id = Guid.NewGuid().ToString("N");
                if (iid == "0")
                    iid = UnityEngine.Random.Range(int.MinValue, int.MaxValue).ToString();

                sb.Append("    - serializedVersion: 2\n");
                sb.Append($"      name: {meta.name}\n");
                sb.Append("      rect:\n        serializedVersion: 2\n");
                sb.Append($"        x: {Mathf.RoundToInt(meta.rect.x)}\n");
                sb.Append($"        y: {Mathf.RoundToInt(meta.rect.y)}\n");
                sb.Append($"        width: {Mathf.RoundToInt(meta.rect.width)}\n");
                sb.Append($"        height: {Mathf.RoundToInt(meta.rect.height)}\n");
                sb.Append("      alignment: 0\n");
                sb.Append("      pivot: {x: 0.5, y: 0.5}\n");
                sb.Append("      border: {x: 0, y: 0, z: 0, w: 0}\n");
                sb.Append("      customData: \n      outline: []\n      physicsShape: []\n");
                sb.Append("      tessellationDetail: -1\n      bones: []\n");
                sb.Append($"      spriteID: {id}\n");
                sb.Append($"      internalID: {iid}\n");
                sb.Append("      vertices: []\n      indices: \n      edges: []\n      weights: []\n");
            }

            int start = text.IndexOf("    sprites:");
            if (start < 0) return;
            int end = text.IndexOf("\n    outline: []", start);
            if (end < 0) return;
            text = text.Substring(0, start) + sb.ToString().TrimEnd('\n') + text.Substring(end);
            File.WriteAllText(metaPath, text);
        }

        private static void ConfigureSingle(string path, int ppu)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer == null) return;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureType = TextureImporterType.Sprite;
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
            AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/VEIL/Resources/Audio/{fileName}");
    }
}
