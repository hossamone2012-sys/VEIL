using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace VEIL.EditorTools
{
    /// <summary>
    /// Builds the full playable campaign: Prologue, Chapters I-VI, Epilogue.
    /// Each region gets its own palette, parallax depth, terrain layout, enemies,
    /// boss arena, URP 2D lighting, ambient audio and HUD. Menu: VEIL > World
    /// </summary>
    public static class VeilWorldBuilder
    {
        private const string ScenesDir = "Assets/VEIL/Scenes";
        private const string ArtEnv = "Assets/VEIL/Art/Environments";

        private class RegionSpec
        {
            public string key, sceneName, title, objective, music, ambience;
            public string[] enemies;
            public string boss;
            public bool water, spikes;
            public float length;
            public Color fog, tint, lightColor;
            public float ambientIntensity;
        }

        private static readonly List<RegionSpec> Regions = new List<RegionSpec>
        {
            new RegionSpec
            {
                key = "prologue", sceneName = "Prologue_LastLight",
                title = "PROLOGUE — LAST LIGHT", objective = "Follow the light through the ruins.",
                music = "music_prologue.wav", ambience = "amb_prologue.wav",
                enemies = new[] { "VeilWisp", "VeilWisp", "ShardStalker", "ShardStalker", "VeilWisp" },
                boss = null, water = false, spikes = true, length = 78f,
                fog = new Color(0.35f, 0.42f, 0.55f, 0.10f),
                tint = new Color(1f, 0.9f, 0.8f), lightColor = new Color(1f, 0.85f, 0.6f),
                ambientIntensity = 1f
            },
            new RegionSpec
            {
                key = "nave", sceneName = "Ch1_DrownedNave",
                title = "CHAPTER I — DROWNED NAVE", objective = "Silence the Drowned Choir.",
                music = "music_nave.wav", ambience = "amb_nave.wav",
                enemies = new[] { "DrownedRemnant", "VeilWisp", "HollowSentinel", "DrownedRemnant", "VeilWisp", "HollowSentinel" },
                boss = "DrownedChoir", water = true, spikes = true, length = 96f,
                fog = new Color(0.1f, 0.3f, 0.5f, 0.18f),
                tint = new Color(0.75f, 0.9f, 1f), lightColor = new Color(0.4f, 0.85f, 1f),
                ambientIntensity = 0.85f
            },
            new RegionSpec
            {
                key = "city", sceneName = "Ch2_CityThatForgot",
                title = "CHAPTER II — CITY THAT FORGOT", objective = "Climb what the city refused to remember.",
                music = "music_city.wav", ambience = "amb_city.wav",
                enemies = new[] { "ForgottenCitizen", "HollowSentinel", "ShardStalker", "ForgottenCitizen", "HollowSentinel" },
                boss = "NamelessRegent", water = false, spikes = true, length = 104f,
                fog = new Color(0.45f, 0.38f, 0.5f, 0.14f),
                tint = new Color(0.95f, 0.85f, 0.9f), lightColor = new Color(0.9f, 0.7f, 1f),
                ambientIntensity = 0.9f
            },
            new RegionSpec
            {
                key = "observatory", sceneName = "Ch3_HollowObservatory",
                title = "CHAPTER III — HOLLOW OBSERVATORY", objective = "Reach the Warden and reclaim the star-maps.",
                music = "music_observatory.wav", ambience = "amb_observatory.wav",
                enemies = new[] { "ObservatoryKeeper", "MemoryLeech", "HollowSentinel", "ObservatoryKeeper", "MemoryLeech" },
                boss = "ObservatoryWarden", water = false, spikes = true, length = 100f,
                fog = new Color(0.2f, 0.2f, 0.45f, 0.16f),
                tint = new Color(0.85f, 0.85f, 1f), lightColor = new Color(0.7f, 0.8f, 1f),
                ambientIntensity = 0.8f
            },
            new RegionSpec
            {
                key = "memorysea", sceneName = "Ch4_MemorySea",
                title = "CHAPTER IV — MEMORY SEA", objective = "Cross the sea that remembers you wrong.",
                music = "music_memorysea.wav", ambience = "amb_memorysea.wav",
                enemies = new[] { "MemoryLeech", "DrownedRemnant", "ObservatoryKeeper", "MemoryLeech", "DrownedRemnant" },
                boss = "MemoryTide", water = true, spikes = false, length = 100f,
                fog = new Color(0.5f, 0.3f, 0.6f, 0.16f),
                tint = new Color(1f, 0.85f, 1f), lightColor = new Color(0.95f, 0.6f, 1f),
                ambientIntensity = 0.85f
            },
            new RegionSpec
            {
                key = "kingdom", sceneName = "Ch5_ShatteredKingdom",
                title = "CHAPTER V — SHATTERED KINGDOM", objective = "Survive the knights who guarded the Veil's chains.",
                music = "music_kingdom.wav", ambience = "amb_kingdom.wav",
                enemies = new[] { "VeilboundKnight", "ShardStalker", "HollowSentinel", "VeilboundKnight", "VeilboundKnight" },
                boss = null, water = false, spikes = true, length = 112f,
                fog = new Color(0.55f, 0.3f, 0.25f, 0.14f),
                tint = new Color(1f, 0.85f, 0.8f), lightColor = new Color(1f, 0.6f, 0.45f),
                ambientIntensity = 0.9f
            },
            new RegionSpec
            {
                key = "heart", sceneName = "Ch6_HeartOfVeil",
                title = "CHAPTER VI — HEART OF THE VEIL", objective = "Enter the living network. Face what remains.",
                music = "music_heart.wav", ambience = "amb_heart.wav",
                enemies = new[] { "VeilboundKnight", "MemoryLeech", "ObservatoryKeeper", "VeilboundKnight", "HollowSentinel" },
                boss = "HeartOfVeil", water = false, spikes = false, length = 108f,
                fog = new Color(0.9f, 0.85f, 0.75f, 0.12f),
                tint = new Color(1f, 1f, 0.95f), lightColor = new Color(1f, 0.95f, 0.8f),
                ambientIntensity = 1.05f
            },
            new RegionSpec
            {
                key = "prologue", sceneName = "Epilogue_WhatRemains",
                title = "EPILOGUE — WHAT REMAINS", objective = "Decide what the Veil should keep.",
                music = "music_heart.wav", ambience = "amb_prologue.wav",
                enemies = new string[0],
                boss = null, water = false, spikes = false, length = 60f,
                fog = new Color(0.7f, 0.75f, 0.85f, 0.08f),
                tint = new Color(1f, 0.98f, 0.92f), lightColor = new Color(1f, 0.97f, 0.9f),
                ambientIntensity = 1.15f
            },
        };

        [MenuItem("VEIL/World/Build Full Campaign", priority = 40)]
        public static void BuildCampaign()
        {
            Directory.CreateDirectory(ScenesDir);
            BuildBootstrap();
            foreach (var spec in Regions) BuildRegion(spec);

            var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene($"{ScenesDir}/Bootstrap.unity", true) };
            foreach (var spec in Regions)
                scenes.Add(new EditorBuildSettingsScene($"{ScenesDir}/{spec.sceneName}.unity", true));
            EditorBuildSettings.scenes = scenes.ToArray();

            AssetDatabase.SaveAssets();
            Debug.Log($"VEIL: campaign built — {Regions.Count + 1} scenes registered in build settings.");
        }

        // ---------- bootstrap ----------

        private static void BuildBootstrap()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var managers = new GameObject("Managers");
            managers.AddComponent<Core.GameManager>();
            managers.AddComponent<Core.SceneFlow>();

            var sfx = new GameObject("SfxRegistry");
            BuildSfxRegistry(sfx);

            var camGo = new GameObject("TitleCamera");
            var cam = camGo.AddComponent<UnityEngine.Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.027f, 0.043f, 0.106f);
            camGo.tag = "MainCamera";

            var keyart = new GameObject("KeyArt", typeof(SpriteRenderer));
            keyart.GetComponent<SpriteRenderer>().sprite =
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/VEIL/Art/UI/title_keyart.png");
            keyart.transform.position = new Vector3(0f, 0f, 5f);

            var canvasGo = CreateCanvas("TitleCanvas");
            CreateLabel(canvasGo.transform, "VEIL", 96, new Color(0.98f, 0.9f, 0.72f), new Vector2(0, 230));
            CreateLabel(canvasGo.transform, "a memory kept is not a life preserved", 22, new Color(0.6f, 0.66f, 0.77f), new Vector2(0, 158));

            var newGame = CreateButton(canvasGo.transform, "NEW GAME", new Vector2(0, 80));
            var continueBtn = CreateButton(canvasGo.transform, "CONTINUE", new Vector2(0, 30));
            var host = CreateButton(canvasGo.transform, "PLAY WITH FRIEND — HOST", new Vector2(0, -20));
            var join = CreateButton(canvasGo.transform, "PLAY WITH FRIEND — JOIN", new Vector2(0, -70));
            var language = CreateButton(canvasGo.transform, "EN / عربي", new Vector2(0, -120));
            var quit = CreateButton(canvasGo.transform, "QUIT", new Vector2(0, -170));

            var titleScreen = canvasGo.AddComponent<UI.TitleScreen>();
            SetPrivateField(titleScreen, "newGameButton", newGame);
            SetPrivateField(titleScreen, "continueButton", continueBtn);
            SetPrivateField(titleScreen, "continueLabel", continueBtn.GetComponentInChildren<Text>());
            SetPrivateField(titleScreen, "hostButton", host);
            SetPrivateField(titleScreen, "joinButton", join);
            SetPrivateField(titleScreen, "languageButton", language);
            SetPrivateField(titleScreen, "quitButton", quit);

            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/Bootstrap.unity");
        }

        private static void BuildSfxRegistry(GameObject go)
        {
            var sfx = go.AddComponent<Audio.VeilSfx>();
            var so = new SerializedObject(sfx);
            var entries = so.FindProperty("entries");
            string[] ids =
            {
                "jump", "doublejump", "land", "dash", "attack", "hit", "hurt", "death", "collect",
                "checkpoint", "ability_light", "ability_echo", "ui", "boss_roar", "footstep", "door", "heal"
            };
            entries.arraySize = ids.Length;
            for (int i = 0; i < ids.Length; i++)
            {
                var entry = entries.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("id").stringValue = ids[i];
                entry.FindPropertyRelative("clip").objectReferenceValue =
                    VeilAssetPipeline.LoadAudio($"sfx_{ids[i]}.wav");
                entry.FindPropertyRelative("volume").floatValue = 0.85f;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- region builder ----------

        private static void BuildRegion(RegionSpec spec)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rng = new System.Random(spec.sceneName.GetHashCode());

            BuildParallax(spec);
            BuildFog(spec);
            BuildTerrain(spec, rng);
            BuildAudio(spec);
            BuildLights(spec);

            float arenaX = spec.length + 8f;

            var player = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VEIL/Prefabs/Hoss.prefab"));
            player.transform.position = new Vector3(0f, 0.5f, 0f);

            BuildCamera(spec, player);
            BuildInteractables(spec, arenaX, rng);
            BuildEnemies(spec, rng, arenaX);
            if (spec.boss != null) BuildBossArena(spec, arenaX);

            BuildHud(spec);

            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/{spec.sceneName}.unity");
        }

        private static void BuildParallax(RegionSpec spec)
        {
            string[] layers = { "sky", "far", "mid", "near" };
            float[] z = { 30f, 24f, 19f, 15f };
            float[] factors = { 0.02f, 0.12f, 0.3f, 0.55f };
            Color[] tints =
            {
                new Color(0.9f, 0.9f, 1f), Color.white, new Color(0.92f, 0.92f, 1f), new Color(0.85f, 0.85f, 0.95f)
            };
            for (int i = 0; i < layers.Length; i++)
            {
                var go = new GameObject($"Parallax_{layers[i]}", typeof(SpriteRenderer), typeof(World.ParallaxLayer));
                var renderer = go.GetComponent<SpriteRenderer>();
                renderer.sprite = VeilAssetPipeline.LoadSprite($"{ArtEnv}/bg_{spec.key}_{layers[i]}.png");
                renderer.sortingOrder = -10 + i;
                renderer.color = tints[i];
                go.transform.position = new Vector3(0f, 3f, z[i]);
                var layer = go.GetComponent<World.ParallaxLayer>();
                layer.parallaxFactor = factors[i];
                layer.verticalFactor = factors[i] * 0.4f;
                go.transform.localScale = Vector3.one * (i == 0 ? 2.2f : 1.6f);
            }
        }

        private static void BuildFog(RegionSpec spec)
        {
            var go = new GameObject("Fog", typeof(SpriteRenderer));
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            renderer.color = spec.fog;
            renderer.sortingOrder = -3;
            go.transform.position = new Vector3(spec.length * 0.5f, 4f, 12f);
            go.transform.localScale = new Vector3(spec.length + 60f, 40f, 1f);
        }

        private static void BuildTerrain(RegionSpec spec, System.Random rng)
        {
            var groundTile = VeilAssetPipeline.LoadSprite($"{ArtEnv}/tiles_{spec.key}.png", 0);
            var platformTile = VeilAssetPipeline.LoadSprite($"{ArtEnv}/tiles_{spec.key}.png", 8);
            var brickTile = VeilAssetPipeline.LoadSprite($"{ArtEnv}/tiles_{spec.key}.png", 16);
            var spikeTile = VeilAssetPipeline.LoadSprite($"{ArtEnv}/tiles_{spec.key}.png", 24);

            var terrain = new GameObject("Terrain");

            // Ground with pits — deterministic region layout.
            float x = -8f;
            while (x < spec.length)
            {
                float width = 10f + (float)rng.NextDouble() * 12f;
                bool pit = spec.length - x > 22f && (float)rng.NextDouble() < 0.22f;
                if (pit)
                {
                    CreateTiledBox(terrain.transform, $"Ground_{x:F0}", new Vector3(x + 3f, -2.5f, 0f),
                        new Vector2(6f, 3f), groundTile, spec.tint);
                    if (spec.water) CreateWater(spec, new Vector3(x + 7f, -1.6f, 0f), 8f);
                    x += 10f;
                }
                else
                {
                    CreateTiledBox(terrain.transform, $"Ground_{x:F0}", new Vector3(x + width * 0.5f, -2.5f, 0f),
                        new Vector2(width, 3f), groundTile, spec.tint);
                    x += width;
                }
            }

            // Floating platforms.
            int platformCount = 5 + (int)(spec.length / 22f);
            for (int i = 0; i < platformCount; i++)
            {
                float px = 8f + i * (spec.length - 16f) / platformCount + (float)rng.NextDouble() * 3f;
                float py = 1.8f + (float)rng.NextDouble() * 3.6f;
                float pw = 3.5f + (float)rng.NextDouble() * 3f;
                CreateTiledBox(terrain.transform, $"Platform_{i}", new Vector3(px, py, 0f),
                    new Vector2(pw, 0.6f), platformTile, spec.tint);
            }

            // Wall-jump shafts (verticality for city/kingdom flavor).
            if (spec.key == "city" || spec.key == "kingdom" || spec.key == "observatory")
            {
                for (int i = 0; i < 3; i++)
                {
                    float wx = 22f + i * (spec.length - 40f) / 3f;
                    CreateTiledBox(terrain.transform, $"WallL_{i}", new Vector3(wx, 3.5f, 0f), new Vector2(1f, 11f), brickTile, spec.tint);
                    CreateTiledBox(terrain.transform, $"WallR_{i}", new Vector3(wx + 4.5f, 3.5f, 0f), new Vector2(1f, 11f), brickTile, spec.tint);
                }
            }

            // Spike hazards.
            if (spec.spikes)
            {
                for (int i = 0; i < 4; i++)
                {
                    float sx = 14f + i * (spec.length - 28f) / 4f + (float)rng.NextDouble() * 4f;
                    var spike = new GameObject($"Spikes_{i}", typeof(SpriteRenderer), typeof(BoxCollider2D),
                        typeof(World.SpikeHazard));
                    spike.transform.SetParent(terrain.transform);
                    spike.transform.position = new Vector3(sx, -1.85f, 0f);
                    var renderer = spike.GetComponent<SpriteRenderer>();
                    renderer.sprite = spikeTile;
                    renderer.color = spec.tint;
                    var box = spike.GetComponent<BoxCollider2D>();
                    box.size = new Vector2(2.5f, 0.5f);
                    box.offset = new Vector2(0f, 0.15f);
                    box.isTrigger = true;
                }
            }

            // Boundary walls.
            CreateTiledBox(terrain.transform, "Wall_Start", new Vector3(-9f, 6f, 0f), new Vector2(2f, 30f), brickTile, spec.tint);
            CreateTiledBox(terrain.transform, "Wall_End", new Vector3(spec.length + 16.5f, 6f, 0f), new Vector2(3f, 40f), brickTile, spec.tint);

            // Kill floor.
            var death = new GameObject("DeathZone", typeof(BoxCollider2D), typeof(Gameplay.DeathZone));
            death.transform.position = new Vector3(spec.length * 0.5f, -9f, 0f);
            death.GetComponent<BoxCollider2D>().size = new Vector2(spec.length + 60f, 3f);
            death.GetComponent<BoxCollider2D>().isTrigger = true;

            // Ambient props.
            string[] props = { "prop_bell", "prop_statue", "prop_banner", "prop_vegetation_1", "prop_vegetation_2", "prop_vegetation_3" };
            for (int i = 0; i < 10; i++)
            {
                var prop = new GameObject($"Prop_{i}", typeof(SpriteRenderer));
                prop.transform.position = new Vector3(4f + i * (spec.length - 8f) / 10f,
                    -0.9f + (float)rng.NextDouble() * 0.4f, 2f - (float)rng.NextDouble() * 1.5f);
                var renderer = prop.GetComponent<SpriteRenderer>();
                renderer.sprite = VeilAssetPipeline.LoadSprite($"{ArtEnv}/{props[rng.Next(props.Length)]}.png");
                renderer.sortingOrder = -1;
                renderer.color = spec.tint;
            }

            // Scattered water strips for flooded regions.
            if (spec.water)
            {
                for (int i = 0; i < 3; i++)
                    CreateWater(spec, new Vector3(20f + i * (spec.length - 30f) / 3f, -1.4f, 0f), 12f);
            }
        }

        private static void CreateTiledBox(Transform parent, string name, Vector3 position, Vector2 size,
            Sprite tile, Color tint)
        {
            var go = new GameObject(name, typeof(BoxCollider2D), typeof(SpriteRenderer));
            go.transform.SetParent(parent);
            go.transform.position = position;
            go.layer = LayerMask.NameToLayer("Ground") >= 0 ? LayerMask.NameToLayer("Ground") : 0;
            go.GetComponent<BoxCollider2D>().size = size;
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = tile;
            renderer.color = tint;
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = size;
            renderer.sortingOrder = 0;
        }

        private static void CreateWater(RegionSpec spec, Vector3 position, float width)
        {
            var go = new GameObject("Water", typeof(SpriteRenderer), typeof(World.WaterStrip));
            go.transform.position = position;
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = new Vector2(width, 1f);
            renderer.sortingOrder = 4;
            var strip = go.GetComponent<World.WaterStrip>();
            var so = new SerializedObject(strip);
            var frames = so.FindProperty("frames");
            frames.arraySize = 4;
            for (int i = 0; i < 4; i++)
                frames.GetArrayElementAtIndex(i).objectReferenceValue =
                    VeilAssetPipeline.LoadSprite($"{ArtEnv}/water_{spec.key}_{i}.png");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildAudio(RegionSpec spec)
        {
            var go = new GameObject("RegionAmbience", typeof(World.RegionAmbience));
            var ambience = go.GetComponent<World.RegionAmbience>();
            var so = new SerializedObject(ambience);
            so.FindProperty("music").objectReferenceValue = VeilAssetPipeline.LoadAudio(spec.music);
            so.FindProperty("ambience").objectReferenceValue = VeilAssetPipeline.LoadAudio(spec.ambience);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildLights(RegionSpec spec)
        {
            var light2dType = System.Type.GetType(
                "UnityEngine.Rendering.Universal.Light2D, Unity.RenderPipelines.Universal.Runtime");
            if (light2dType == null)
            {
                Debug.LogWarning("VEIL: Light2D type not found — scenes built without 2D lights.");
                return;
            }

            var global = new GameObject("GlobalLight2D");
            var globalLight = global.AddComponent(light2dType);
            var so = new SerializedObject(globalLight);
            so.FindProperty("m_LightType").intValue = 4;
            so.FindProperty("m_Intensity").floatValue = spec.ambientIntensity;
            so.FindProperty("m_Color").colorValue = spec.lightColor;
            so.ApplyModifiedPropertiesWithoutUndo();

            var rng = new System.Random(spec.sceneName.GetHashCode() + 7);
            for (int i = 0; i < 5; i++)
            {
                var pointGo = new GameObject($"PointLight_{i}");
                pointGo.transform.position = new Vector3(6f + i * (spec.length - 12f) / 5f,
                    2.5f + (float)rng.NextDouble() * 2f, 1f);
                var point = pointGo.AddComponent(light2dType);
                var pso = new SerializedObject(point);
                pso.FindProperty("m_LightType").intValue = 3;
                pso.FindProperty("m_Intensity").floatValue = 1.4f;
                pso.FindProperty("m_Color").colorValue = spec.lightColor;
                var range = pso.FindProperty("m_ShapeLightParamRadius");
                if (range != null) range.floatValue = 5f + (float)rng.NextDouble() * 3f;
                pso.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void BuildCamera(RegionSpec spec, GameObject player)
        {
            var camGo = new GameObject("GameCamera", typeof(UnityEngine.Camera), typeof(VEIL.Camera.CameraRig2D));
            var cam = camGo.GetComponent<UnityEngine.Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.027f, 0.043f, 0.106f);
            camGo.tag = "MainCamera";
            var rig = camGo.GetComponent<VEIL.Camera.CameraRig2D>();
            rig.Target = player.transform;
            rig.LimitMin = new Vector2(-8f, -6f);
            rig.LimitMax = new Vector2(spec.length + 18f, 16f);
        }

        private static void BuildInteractables(RegionSpec spec, float arenaX, System.Random rng)
        {
            var checkpointPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VEIL/Prefabs/Checkpoint.prefab");
            var shardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VEIL/Prefabs/EchoShard.prefab");
            var stonePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VEIL/Prefabs/MemoryStone.prefab");
            var gatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VEIL/Prefabs/SealedGate.prefab");

            Place(checkpointPrefab, new Vector3(4f, 0f, 0f));
            Place(checkpointPrefab, new Vector3(spec.length * 0.55f, 0f, 0f));
            Place(stonePrefab, new Vector3(1.5f, 0.2f, 0f));
            for (int i = 0; i < 3; i++)
                Place(shardPrefab, new Vector3(10f + i * (spec.length - 20f) / 3f, 2.4f + (float)rng.NextDouble() * 2.5f, 0f));

            if (spec.sceneName != "Epilogue_WhatRemains")
                Place(gatePrefab, new Vector3(arenaX - 4f, 1f, 0f));
        }

        private static void BuildEnemies(RegionSpec spec, System.Random rng, float arenaX)
        {
            for (int i = 0; i < spec.enemies.Length; i++)
            {
                string enemyName = spec.enemies[i];
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/VEIL/Prefabs/{enemyName}.prefab");
                if (prefab == null)
                {
                    Debug.LogWarning($"VEIL: missing prefab for enemy '{enemyName}'.");
                    continue;
                }
                float ex = 9f + i * (arenaX - 18f) / Mathf.Max(1, spec.enemies.Length);
                float ey = spec.key == "nave" || enemyName.Contains("Sentinel") || enemyName.Contains("Leech")
                    ? 2.5f + (float)rng.NextDouble() * 2f
                    : 0.3f;
                Place(prefab, new Vector3(ex, ey, 0f));
            }
        }

        private static void BuildBossArena(RegionSpec spec, float arenaX)
        {
            var bossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/VEIL/Prefabs/{spec.boss}.prefab");
            if (bossPrefab == null)
            {
                Debug.LogWarning($"VEIL: missing boss prefab '{spec.boss}'.");
                return;
            }
            var boss = Place(bossPrefab, new Vector3(arenaX + 4f, 2.5f, 0f));
            boss.name = spec.boss;

            var trigger = new GameObject("BossTrigger", typeof(BoxCollider2D), typeof(Gameplay.BossArenaTrigger));
            trigger.transform.position = new Vector3(arenaX, 2f, 0f);
            var box = trigger.GetComponent<BoxCollider2D>();
            box.size = new Vector2(2f, 14f);
            box.isTrigger = true;

            var arenaFloor = new GameObject("ArenaFloor", typeof(BoxCollider2D), typeof(SpriteRenderer));
            arenaFloor.transform.position = new Vector3(arenaX + 6f, -2.5f, 0f);
            arenaFloor.GetComponent<BoxCollider2D>().size = new Vector2(16f, 3f);
            var renderer = arenaFloor.GetComponent<SpriteRenderer>();
            renderer.sprite = VeilAssetPipeline.LoadSprite($"{ArtEnv}/tiles_{spec.key}.png", 0);
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = new Vector2(16f, 3f);
        }

        private static void BuildHud(RegionSpec spec)
        {
            var canvasGo = CreateCanvas("HudCanvas");

            var health = CreateLabel(canvasGo.transform, "◆◆◆◆◆", 30, new Color(1f, 0.55f, 0.55f), new Vector2(-620, 460), TextAnchor.MiddleLeft, 300);
            var shards = CreateLabel(canvasGo.transform, "0 / 3", 26, new Color(0.5f, 0.95f, 1f), new Vector2(-620, 415), TextAnchor.MiddleLeft, 300);
            var objective = CreateLabel(canvasGo.transform, spec.objective, 22, new Color(0.85f, 0.88f, 1f), new Vector2(0, 460), TextAnchor.MiddleCenter, 800);
            var ability = CreateLabel(canvasGo.transform, "L-SHIFT: LIGHT PULSE", 18, new Color(0.7f, 0.8f, 0.95f), new Vector2(-620, 370), TextAnchor.MiddleLeft, 420);

            var bossBarGo = new GameObject("BossBar", typeof(Image), typeof(Slider));
            bossBarGo.transform.SetParent(canvasGo.transform, false);
            var bossBarRect = bossBarGo.GetComponent<RectTransform>();
            bossBarRect.anchorMin = new Vector2(0.5f, 0.5f);
            bossBarRect.anchorMax = new Vector2(0.5f, 0.5f);
            bossBarRect.anchoredPosition = new Vector2(0, 340);
            bossBarRect.sizeDelta = new Vector2(700, 18);
            bossBarGo.GetComponent<Image>().color = new Color(0.3f, 0.05f, 0.08f, 0.9f);
            var slider = bossBarGo.GetComponent<Slider>();
            bossBarGo.SetActive(false);

            var bossName = CreateLabel(canvasGo.transform, "", 20, new Color(1f, 0.8f, 0.75f), new Vector2(0, 372), TextAnchor.MiddleCenter, 700);

            CreateLabel(canvasGo.transform, spec.title, 44, new Color(0.95f, 0.92f, 0.8f), new Vector2(0, 120), TextAnchor.MiddleCenter, 1400);

            var hud = canvasGo.AddComponent<UI.HudController>();
            SetPrivateField(hud, "healthLabel", health);
            SetPrivateField(hud, "shardsLabel", shards);
            SetPrivateField(hud, "objectiveLabel", objective);
            SetPrivateField(hud, "abilityLabel", ability);
            SetPrivateField(hud, "bossBar", slider);
            SetPrivateField(hud, "bossNameLabel", bossName);
        }

        // ---------- shared UI helpers ----------

        private static GameObject CreateCanvas(string name)
        {
            var canvasGo = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            return canvasGo;
        }

        private static Text CreateLabel(Transform parent, string text, int size, Color color,
            Vector2 pos, TextAnchor anchor = TextAnchor.MiddleCenter, float width = 800)
        {
            var go = new GameObject("Label_" + text, typeof(Text));
            go.transform.SetParent(parent, false);
            var label = go.GetComponent<Text>();
            label.text = text;
            label.color = color;
            label.alignment = anchor;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            var rect = label.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(width, size + 24);
            return label;
        }

        private static Button CreateButton(Transform parent, string text, Vector2 pos)
        {
            var go = new GameObject("Button_" + text, typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0.08f, 0.14f, 0.24f, 0.95f);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(420, 44);

            var labelGo = new GameObject("Text", typeof(Text));
            labelGo.transform.SetParent(go.transform, false);
            var label = labelGo.GetComponent<Text>();
            label.text = text;
            label.color = new Color(0.88f, 0.94f, 1f);
            label.alignment = TextAnchor.MiddleCenter;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 20;
            var lrect = label.rectTransform;
            lrect.anchorMin = Vector2.zero;
            lrect.anchorMax = Vector2.one;
            lrect.offsetMin = Vector2.zero;
            lrect.offsetMax = Vector2.zero;
            return go.GetComponent<Button>();
        }

        private static GameObject Place(GameObject prefab, Vector3 position)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.position = position;
            return instance;
        }

        private static void SetPrivateField(object target, string field, object value)
        {
            var f = target.GetType().GetField(field,
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (f != null) f.SetValue(target, value);
        }
    }
}
