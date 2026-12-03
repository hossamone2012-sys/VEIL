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
            CreateLabel(canvasGo.transform, "Created by HOSSAM KHALIL - (c) 2026 HOSSAM KHALIL. All rights reserved.", 16,
                new Color(0.5f, 0.55f, 0.65f), new Vector2(0, -390), TextAnchor.MiddleCenter, 1200);

            var newGame = CreateButton(canvasGo.transform, "NEW GAME", new Vector2(0, 80));
            var continueBtn = CreateButton(canvasGo.transform, "CONTINUE", new Vector2(0, 30));
            var ngPlus = CreateButton(canvasGo.transform, "NEW GAME+", new Vector2(330, 30));
            ngPlus.GetComponent<RectTransform>().sizeDelta = new Vector2(280, 44);
            var character = CreateButton(canvasGo.transform, "CHARACTER: HOSS - LIGHT-BEARER", new Vector2(330, 80));
            character.GetComponent<RectTransform>().sizeDelta = new Vector2(580, 44);
            character.gameObject.AddComponent<UI.CharacterSelectButton>();
            var host = CreateButton(canvasGo.transform, "PLAY WITH FRIEND — HOST", new Vector2(0, -20));
            var join = CreateButton(canvasGo.transform, "PLAY WITH FRIEND — JOIN", new Vector2(0, -70));
            var language = CreateButton(canvasGo.transform, "EN / عربي", new Vector2(0, -120));
            var quit = CreateButton(canvasGo.transform, "QUIT", new Vector2(0, -170));

            var titleScreen = canvasGo.AddComponent<UI.TitleScreen>();
            SetPrivateField(titleScreen, "newGameButton", newGame);
            SetPrivateField(titleScreen, "continueButton", continueBtn);
            SetPrivateField(titleScreen, "continueLabel", continueBtn.GetComponentInChildren<Text>());
            SetPrivateField(titleScreen, "ngPlusButton", ngPlus);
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
            BuildPostFx(spec);

            float arenaX = spec.length + 8f;

            var player = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VEIL/Prefabs/Hoss.prefab"));
            player.transform.position = new Vector3(0f, 0.5f, 0f);
            player.AddComponent<Gameplay.PlayerSpawn>().abdoPrefab =
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VEIL/Prefabs/Abdo.prefab");

            BuildCamera(spec, player);
            BuildInteractables(spec, arenaX, rng);
            BuildSecrets(spec, rng);
            BuildEnemies(spec, rng, arenaX);
            if (spec.boss != null) BuildBossArena(spec, arenaX);

            BuildDialogue(spec);
            BuildHud(spec);
            BuildPauseAndMap(spec);
            BuildTouchOverlay();
            if (spec.sceneName == "Prologue_LastLight") BuildIntroCinematic(player);

            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/{spec.sceneName}.unity");
        }

        private static void BuildParallax(RegionSpec spec)
        {
            string[] layers = { "ultra", "sky", "far", "mid", "near" };
            float[] z = { 34f, 30f, 24f, 19f, 15f };
            float[] factors = { 0.008f, 0.02f, 0.12f, 0.3f, 0.55f };
            Color[] tints =
            {
                new Color(0.75f, 0.78f, 0.95f), new Color(0.9f, 0.9f, 1f), Color.white,
                new Color(0.92f, 0.92f, 1f), new Color(0.85f, 0.85f, 0.95f)
            };
            for (int i = 0; i < layers.Length; i++)
            {
                var go = new GameObject($"Parallax_{layers[i]}", typeof(SpriteRenderer), typeof(World.ParallaxLayer));
                var renderer = go.GetComponent<SpriteRenderer>();
                renderer.sprite = VeilAssetPipeline.LoadSprite($"{ArtEnv}/bg_{spec.key}_{layers[i]}.png");
                renderer.sortingOrder = -12 + i;
                renderer.color = tints[i];
                go.transform.position = new Vector3(0f, 3f, z[i]);
                var layer = go.GetComponent<World.ParallaxLayer>();
                layer.parallaxFactor = factors[i];
                layer.verticalFactor = factors[i] * 0.4f;
                go.transform.localScale = Vector3.one * (i <= 1 ? 2.4f : 1.6f);
            }

            // Foreground silhouette band drifting in front of gameplay.
            var fore = new GameObject("Parallax_fore", typeof(SpriteRenderer), typeof(World.ParallaxLayer));
            var foreRenderer = fore.GetComponent<SpriteRenderer>();
            foreRenderer.sprite = VeilAssetPipeline.LoadSprite($"{ArtEnv}/bg_{spec.key}_fore.png");
            foreRenderer.sortingOrder = 10;
            var foreColor = Color.Lerp(spec.tint, Color.black, 0.72f);
            foreColor.a = 0.82f;
            foreRenderer.color = foreColor;
            fore.transform.position = new Vector3(0f, 1.5f, -2f);
            var foreLayer = fore.GetComponent<World.ParallaxLayer>();
            foreLayer.parallaxFactor = 0.85f;
            foreLayer.verticalFactor = 0.1f;
            fore.transform.localScale = Vector3.one * 2.2f;
        }

        private static void BuildFog(RegionSpec spec)
        {
            var go = new GameObject("Fog", typeof(SpriteRenderer));
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            renderer.color = spec.fog;
            renderer.sortingOrder = -3;
            var fogMaterial = LoadOrCreateMaterial($"Fog_{spec.key}", "VEIL/FogDrift",
                m => m.SetColor("_FogColor", spec.fog));
            if (fogMaterial != null) renderer.sharedMaterial = fogMaterial;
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

            // Terrain decoration pass: rocks, broken arches, hanging roots, rubble.
            var decoSheet = VeilAssetPipeline.LoadSprite($"{ArtEnv}/deco_{spec.key}.png", 0);
            var decoArch = VeilAssetPipeline.LoadSprite($"{ArtEnv}/deco_{spec.key}.png", 1);
            var decoRoots = VeilAssetPipeline.LoadSprite($"{ArtEnv}/deco_{spec.key}.png", 2);
            var decoRubble = VeilAssetPipeline.LoadSprite($"{ArtEnv}/deco_{spec.key}.png", 3);
            Sprite[] decoSet = { decoSheet, decoArch, decoRoots, decoRubble };
            int decoCount = 8 + (int)(spec.length / 18f);
            for (int i = 0; i < decoCount; i++)
            {
                var piece = new GameObject($"Deco_{i}", typeof(SpriteRenderer));
                piece.transform.SetParent(terrain.transform);
                float dx = 2f + i * (spec.length - 4f) / decoCount + (float)rng.NextDouble() * 2f;
                int kind = rng.Next(decoSet.Length);
                float dy = kind == 2 ? 3.2f + (float)rng.NextDouble() * 1.5f : -0.85f + (float)rng.NextDouble() * 0.3f;
                piece.transform.position = new Vector3(dx, dy, 1.2f - (float)rng.NextDouble() * 0.7f);
                var decoRenderer = piece.GetComponent<SpriteRenderer>();
                decoRenderer.sprite = decoSet[kind];
                decoRenderer.sortingOrder = kind == 2 ? -2 : -1;
                decoRenderer.color = Color.Lerp(spec.tint, Color.white, 0.12f);
                float s = kind == 1 ? 1.4f + (float)rng.NextDouble() * 0.6f : 0.9f + (float)rng.NextDouble() * 0.9f;
                piece.transform.localScale = Vector3.one * s;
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
            var obstacle = go.AddComponent<Light2D.LightObstacleSprite>();
            obstacle.GameSpriteRenderer = renderer;
            obstacle.Color = new Color(1f, 1f, 1f, 0.95f);
        }

        private static Material LoadOrCreateMaterial(string materialName, string shaderName,
            System.Action<Material> configure = null)
        {
            const string dir = "Assets/VEIL/Materials";
            if (!System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
            var path = $"{dir}/{materialName}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var shader = Shader.Find(shaderName);
                if (shader == null)
                {
                    Debug.LogWarning($"VEIL: shader '{shaderName}' not found — '{materialName}' keeps default material.");
                    return null;
                }
                material = new Material(shader);
                configure?.Invoke(material);
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        private static void CreateWater(RegionSpec spec, Vector3 position, float width)
        {
            var go = new GameObject("Water", typeof(SpriteRenderer), typeof(World.WaterStrip));
            go.transform.position = position;
            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = new Vector2(width, 1f);
            renderer.sortingOrder = 4;
            var waterMaterial = LoadOrCreateMaterial($"Water_{spec.key}", "VEIL/WaterSurface", m =>
            {
                var shallow = Color.Lerp(spec.lightColor, new Color(0.5f, 0.9f, 0.9f, 0.75f), 0.55f);
                shallow.a = 0.75f;
                var deep = new Color(spec.tint.r * 0.4f, spec.tint.g * 0.5f, spec.tint.b * 0.7f, 0.95f);
                m.SetColor("_ShallowColor", shallow);
                m.SetColor("_DeepColor", deep);
            });
            if (waterMaterial != null) renderer.sharedMaterial = waterMaterial;
            var strip = go.GetComponent<World.WaterStrip>();
            var so = new SerializedObject(strip);
            var frames = so.FindProperty("frames");
            frames.arraySize = 4;
            for (int i = 0; i < 4; i++)
                frames.GetArrayElementAtIndex(i).objectReferenceValue =
                    VeilAssetPipeline.LoadSprite($"{ArtEnv}/water_{spec.key}_{i}.png");
            so.ApplyModifiedPropertiesWithoutUndo();

            // Animated shoreline foam where a foam sheet exists (flooded regions).
            var foamSprite = VeilAssetPipeline.LoadSprite($"{ArtEnv}/foam_{spec.key}_0.png");
            if (foamSprite != null)
            {
                var foam = new GameObject("Foam", typeof(SpriteRenderer), typeof(World.WaterStrip));
                foam.transform.SetParent(go.transform);
                foam.transform.localPosition = new Vector3(0f, 0.45f, 0f);
                var foamRenderer = foam.GetComponent<SpriteRenderer>();
                foamRenderer.drawMode = SpriteDrawMode.Tiled;
                foamRenderer.size = new Vector2(width, 0.25f);
                foamRenderer.sortingOrder = 5;
                foamRenderer.color = Color.Lerp(spec.lightColor, Color.white, 0.4f);
                var foamStrip = foam.GetComponent<World.WaterStrip>();
                var foamSo = new SerializedObject(foamStrip);
                var foamFrames = foamSo.FindProperty("frames");
                foamFrames.arraySize = 4;
                for (int i = 0; i < 4; i++)
                    foamFrames.GetArrayElementAtIndex(i).objectReferenceValue =
                        VeilAssetPipeline.LoadSprite($"{ArtEnv}/foam_{spec.key}_{i}.png");
                foamSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void BuildAudio(RegionSpec spec)
        {
            var go = new GameObject("RegionAmbience", typeof(World.RegionAmbience));
            var ambience = go.GetComponent<World.RegionAmbience>();
            var so = new SerializedObject(ambience);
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

            // GPU dynamic lighting (Light2D package, MIT): colored transmission,
            // ambient bounce and sprite-driven occlusion layered over URP 2D lights.
            var systemGo = new GameObject("LightingSystem", typeof(Light2D.LightingSystem));
            var system = systemGo.GetComponent<Light2D.LightingSystem>();
            system.LightPixelSize = 0.06f;
            system.EnableAmbientLight = true;
            system.AmbientColoredBounce = 0.35f;
            system.LightBrightness = 1.6f;
            system.MaxLightTexturePixels = 8L * 1024L * 1024L;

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

                // Matching dynamic light: colored glow with soft shadow casting.
                var glowGo = new GameObject($"DynamicGlow_{i}");
                glowGo.transform.position = pointGo.transform.position;
                var glow = glowGo.AddComponent<Light2D.LightSprite>();
                glow.Type = Light2D.LightSprite.LightType.Point;
                glow.Radius = 6f + (float)rng.NextDouble() * 2.5f;
                glow.Intensity = 1.15f;
                glow.Falloff = 0.55f;
                glow.Color = Color.Lerp(spec.lightColor, new Color(1f, 0.72f, 0.35f), 0.35f);
                glow.Shadows = Light2D.LightSprite.ShadowQuality.Balanced;

                var shaftGo = new GameObject($"LightShaft_{i}", typeof(SpriteRenderer));
                shaftGo.transform.position = new Vector3(pointGo.transform.position.x,
                    pointGo.transform.position.y - 2.5f, 2f);
                shaftGo.transform.localScale = new Vector3(2.2f, 6f, 1f);
                var shaftRenderer = shaftGo.GetComponent<SpriteRenderer>();
                shaftRenderer.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                shaftRenderer.color = new Color(1f, 1f, 1f, 0.5f);
                shaftRenderer.sortingOrder = 2;
                var shaftMaterial = LoadOrCreateMaterial("LightShaft", "VEIL/LightShaft", m =>
                {
                    m.SetColor("_ShaftColor",
                        Color.Lerp(new Color(1f, 0.78f, 0.42f, 0.35f), spec.lightColor, 0.35f));
                });
                if (shaftMaterial != null) shaftRenderer.sharedMaterial = shaftMaterial;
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
            EnableCameraPostFx(cam);
            var rig = camGo.GetComponent<VEIL.Camera.CameraRig2D>();
            rig.Target = player.transform;
            rig.LimitMin = new Vector2(-8f, -6f);
            rig.LimitMax = new Vector2(spec.length + 18f, 16f);
        }

        private static void EnableCameraPostFx(UnityEngine.Camera camera)
        {
            var dataType = System.Type.GetType(
                "UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime");
            if (dataType == null) return;
            var data = camera.GetComponent(dataType);
            if (data == null) data = camera.gameObject.AddComponent(dataType);
            dataType.GetProperty("renderPostProcessing")?.SetValue(data, true);
        }

        private static void SetVolumeFloat(object settings, string property, float value)
        {
            var prop = settings.GetType().GetProperty(property);
            if (prop == null) return;
            var param = System.Activator.CreateInstance(prop.PropertyType);
            prop.PropertyType.GetProperty("value")?.SetValue(param, value);
            var state = prop.PropertyType.GetField("overrideState");
            if (state != null) state.SetValue(param, true);
            else prop.PropertyType.GetProperty("overrideState")?.SetValue(param, true);
            prop.SetValue(settings, param);
        }

        private static void AddPostFxComponent(object profile, System.Type effectType, System.Action<object> configure)
        {
            var component = System.Activator.CreateInstance(effectType);
            component.GetType().GetProperty("active")?.SetValue(component, true);
            component.GetType().GetProperty("name")?.SetValue(component, effectType.Name);
            component.GetType().GetField("name")?.SetValue(component, effectType.Name);
            configure?.Invoke(component);
            if (profile.GetType().GetField("components")?.GetValue(profile) is System.Collections.IList list)
                list.Add(component);
        }

        private static void BuildPostFx(RegionSpec spec)
        {
            var volumeType = System.Type.GetType(
                "UnityEngine.Rendering.Volume, Unity.RenderPipelines.Core.Runtime");
            var profileType = System.Type.GetType(
                "UnityEngine.Rendering.VolumeProfile, Unity.RenderPipelines.Core.Runtime");
            var bloomType = System.Type.GetType(
                "UnityEngine.Rendering.Universal.Bloom, Unity.RenderPipelines.Universal.Runtime");
            if (volumeType == null || profileType == null || bloomType == null)
            {
                Debug.LogWarning("VEIL: URP post-processing types not found — scene built without post FX.");
                return;
            }

            var profile = ScriptableObject.CreateInstance(profileType);
            AddPostFxComponent(profile, bloomType, p =>
            {
                SetVolumeFloat(p, "intensity", 0.55f);
                SetVolumeFloat(p, "threshold", 0.9f);
                SetVolumeFloat(p, "scatter", 0.6f);
                SetVolumeFloat(p, "clamp", 6f);
            });

            var vignetteType = System.Type.GetType(
                "UnityEngine.Rendering.Universal.Vignette, Unity.RenderPipelines.Universal.Runtime");
            if (vignetteType != null)
                AddPostFxComponent(profile, vignetteType, p =>
                {
                    SetVolumeFloat(p, "intensity", 0.32f);
                    SetVolumeFloat(p, "smoothness", 0.5f);
                });

            var colorType = System.Type.GetType(
                "UnityEngine.Rendering.Universal.ColorAdjustments, Unity.RenderPipelines.Universal.Runtime");
            if (colorType != null)
                AddPostFxComponent(profile, colorType, p =>
                {
                    SetVolumeFloat(p, "postExposure", 0.1f);
                    SetVolumeFloat(p, "contrast", 12f);
                    SetVolumeFloat(p, "saturation", -5f);
                });

            const string dir = "Assets/VEIL/Materials";
            if (!System.IO.Directory.Exists(dir)) System.IO.Directory.CreateDirectory(dir);
            AssetDatabase.CreateAsset(profile, $"{dir}/PostFx_{spec.key}.asset");

            var go = new GameObject("GlobalPostFx", volumeType);
            var volumeComponent = go.GetComponent(volumeType);
            volumeType.GetProperty("isGlobal")?.SetValue(volumeComponent, true);
            volumeType.GetProperty("sharedProfile")?.SetValue(volumeComponent, profile);
        }

        /// <summary>
        /// Metroidvania secret layer: a hidden sky vault (step-chain entry, shard +
        /// lore stone) and a warded alcove behind an Echo-Shard gate, per region.
        /// Deterministic per scene so rebuilds are stable.
        /// </summary>
        private static void BuildSecrets(RegionSpec spec, System.Random rng)
        {
            if (spec.sceneName == "Epilogue_WhatRemains") return;

            var shardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VEIL/Prefabs/EchoShard.prefab");
            var stonePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VEIL/Prefabs/MemoryStone.prefab");
            var gatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VEIL/Prefabs/SealedGate.prefab");
            var groundTile = VeilAssetPipeline.LoadSprite($"{ArtEnv}/tiles_{spec.key}.png", 0);
            var platformTile = VeilAssetPipeline.LoadSprite($"{ArtEnv}/tiles_{spec.key}.png", 8);
            var brickTile = VeilAssetPipeline.LoadSprite($"{ArtEnv}/tiles_{spec.key}.png", 16);

            float vaultX = 14f + (float)rng.NextDouble() * (spec.length * 0.3f);
            const float vaultY = 6.5f;
            CreateTiledBox(null, "Secret_Vault_Floor", new Vector3(vaultX, vaultY, 0f), new Vector2(9f, 0.7f), brickTile, spec.tint);
            CreateTiledBox(null, "Secret_Vault_Roof", new Vector3(vaultX - 2.5f, vaultY + 3.2f, 0f), new Vector2(4f, 0.7f), brickTile, spec.tint);
            CreateTiledBox(null, "Secret_Vault_BackWall", new Vector3(vaultX - 4.5f, vaultY + 1.6f, 0f), new Vector2(0.7f, 2.5f), brickTile, spec.tint);
            CreateTiledBox(null, "Secret_Vault_FrontWall", new Vector3(vaultX + 4.5f, vaultY + 0.65f, 0f), new Vector2(0.7f, 0.8f), brickTile, spec.tint);
            for (int i = 0; i < 3; i++)
                CreateTiledBox(null, $"Secret_Step_{i}", new Vector3(vaultX + 6f + i * 2f, 1.6f + i * 1.9f, 0f),
                    new Vector2(2.2f, 0.5f), platformTile, spec.tint);
            if (shardPrefab != null) Place(shardPrefab, new Vector3(vaultX + 0.5f, vaultY + 1.3f, 0f));
            if (stonePrefab != null) Place(stonePrefab, new Vector3(vaultX - 2.5f, vaultY + 0.8f, 0f));

            float alcoveX = spec.length * 0.8f;
            CreateTiledBox(null, "Secret_Alcove_Floor", new Vector3(alcoveX + 3f, -2.5f, 0f), new Vector2(8f, 3f), groundTile, spec.tint);
            CreateTiledBox(null, "Secret_Alcove_Ceiling", new Vector3(alcoveX + 3.5f, 4.6f, 0f), new Vector2(7f, 0.7f), brickTile, spec.tint);
            CreateTiledBox(null, "Secret_Alcove_EndWall", new Vector3(alcoveX + 7f, 1.8f, 0f), new Vector2(0.7f, 5f), brickTile, spec.tint);
            if (gatePrefab != null)
            {
                var gate = Place(gatePrefab, new Vector3(alcoveX, 1f, 0f));
                var gateSo = new SerializedObject(gate.GetComponent<Gameplay.SealedGate>());
                gateSo.FindProperty("shardsRequired").intValue = 2;
                gateSo.ApplyModifiedPropertiesWithoutUndo();
            }
            if (shardPrefab != null) Place(shardPrefab, new Vector3(alcoveX + 3f, 1.4f, 0f));
            if (stonePrefab != null) Place(stonePrefab, new Vector3(alcoveX + 5.5f, 0.4f, 0f));

            if (spec.sceneName == "Ch2_CityThatForgot" || spec.sceneName == "Ch4_MemorySea")
                BuildMemoryPuzzle(spec, alcoveX, rng);
        }

        /// <summary>
        /// Memory-reconstruction chamber (Chapter II and IV): the Veil shows a
        /// glyph sequence when the player enters; the glyph stones around the
        /// chamber must be touched in the remembered order. Solving opens the
        /// sealed gate guarding a bonus shard.
        /// </summary>
        private static void BuildMemoryPuzzle(RegionSpec spec, float alcoveX, System.Random rng)
        {
            float chamberX = alcoveX - 6f;
            if (chamberX < 6f) chamberX = 6f;

            var puzzleGo = new GameObject("MemoryPuzzle");
            puzzleGo.transform.position = new Vector3(chamberX, 0.4f, 0f);
            var puzzle = puzzleGo.AddComponent<Progression.SequencePuzzle>();
            var pso = new SerializedObject(puzzle);
            pso.FindProperty("puzzleId").stringValue = spec.sceneName + "_memory";
            pso.FindProperty("glyphCount").intValue = 4;
            pso.FindProperty("sequenceLength").intValue = 4;
            pso.FindProperty("seed").intValue = spec.sceneName.GetHashCode();
            pso.ApplyModifiedPropertiesWithoutUndo();

            var gatePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VEIL/Prefabs/SealedGate.prefab");
            var shardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/VEIL/Prefabs/EchoShard.prefab");
            Gameplay.SealedGate linkedGate = null;
            if (gatePrefab != null)
            {
                var gate = Place(gatePrefab, new Vector3(chamberX + 4f, 1f, 0f));
                linkedGate = gate.GetComponent<Gameplay.SealedGate>();
                var gso = new SerializedObject(linkedGate);
                gso.FindProperty("shardsRequired").intValue = 0;
                gso.ApplyModifiedPropertiesWithoutUndo();
            }
            if (linkedGate != null)
            {
                var pso2 = new SerializedObject(puzzle);
                pso2.FindProperty("linkedGate").objectReferenceValue = linkedGate;
                pso2.ApplyModifiedPropertiesWithoutUndo();
            }
            if (shardPrefab != null) Place(shardPrefab, new Vector3(chamberX + 6f, 1.4f, 0f));

            var stoneFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            for (int g = 0; g < 4; g++)
            {
                float sx = chamberX - 2f + g * 1.6f;
                var stoneGo = new GameObject($"GlyphStone_{g}", typeof(BoxCollider2D), typeof(SpriteRenderer));
                stoneGo.transform.position = new Vector3(sx, -1.2f, 0f);
                var renderer = stoneGo.GetComponent<SpriteRenderer>();
                var stoneTile = VeilAssetPipeline.LoadSprite($"{ArtEnv}/tiles_{spec.key}.png", 8);
                if (stoneTile != null) renderer.sprite = stoneTile;
                renderer.color = new Color(0.55f, 0.85f, 1f, 0.9f);
                stoneGo.GetComponent<BoxCollider2D>().isTrigger = true;
                stoneGo.GetComponent<BoxCollider2D>().size = new Vector2(1.2f, 1.8f);
                var stone = stoneGo.AddComponent<Progression.MemoryGlyphStone>();
                var sso = new SerializedObject(stone);
                sso.FindProperty("glyphIndex").intValue = g;
                sso.ApplyModifiedPropertiesWithoutUndo();
                if (stoneFont != null)
                {
                    var labelGo = new GameObject("GlyphLabel", typeof(TextMesh));
                    labelGo.transform.SetParent(stoneGo.transform, false);
                    labelGo.transform.localPosition = new Vector3(0f, 1.4f, 0f);
                    var tm = labelGo.GetComponent<TextMesh>();
                    tm.text = new[] { "\u25b3", "\u25cb", "\u25a1", "\u25c7" }[g];
                    tm.font = stoneFont;
                    tm.fontSize = 24;
                    tm.characterSize = 0.35f;
                    tm.color = new Color(0.7f, 0.95f, 1f, 0.85f);
                    tm.anchor = TextAnchor.LowerCenter;
                    labelGo.GetComponent<MeshRenderer>().sortingOrder = 8;
                }
            }
        }

        private static int CountDialogueLines(string sceneName)
        {
            const string path = "Assets/VEIL/Data/Resources/dialogue.json";
            if (!System.IO.File.Exists(path)) return 4;
            var text = System.IO.File.ReadAllText(path);
            int regionStart = text.IndexOf('"' + sceneName + '"', System.StringComparison.Ordinal);
            if (regionStart < 0) return 4;
            int next = text.IndexOf("\n  \"", regionStart + 1, System.StringComparison.Ordinal);
            if (next < 0) next = text.Length;
            var segment = text.Substring(regionStart, next - regionStart);
            int count = 0, idx = -1;
            while ((idx = segment.IndexOf("\"en\":", idx + 1, System.StringComparison.Ordinal)) >= 0) count++;
            return count;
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
            var energy = CreateLabel(canvasGo.transform, "\u2500\u2500\u2500\u2500\u2500\u2500\u2500\u2500", 20, new Color(0.65f, 0.85f, 1f), new Vector2(-620, 335), TextAnchor.MiddleLeft, 300);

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
            SetPrivateField(hud, "energyLabel", energy);
            SetPrivateField(hud, "bossBar", slider);
            SetPrivateField(hud, "bossNameLabel", bossName);
        }

        // ---------- story / overlays ----------

        private static void BuildDialogue(RegionSpec spec)
        {
            var canvasGo = CreateCanvas("DialogueCanvas");

            var panel = new GameObject("Panel", typeof(Image));
            panel.transform.SetParent(canvasGo.transform, false);
            panel.GetComponent<Image>().color = new Color(0.03f, 0.05f, 0.1f, 0.92f);
            var panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0f);
            panelRect.anchorMax = new Vector2(0.5f, 0f);
            panelRect.anchoredPosition = new Vector2(0f, 130f);
            panelRect.sizeDelta = new Vector2(1500, 220);

            var speaker = new GameObject("Speaker", typeof(Text));
            speaker.transform.SetParent(panel.transform, false);
            var speakerText = speaker.GetComponent<Text>();
            speakerText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            speakerText.fontSize = 26;
            speakerText.color = new Color(0.98f, 0.9f, 0.72f);
            speakerText.alignment = TextAnchor.UpperLeft;
            var speakerRect = speakerText.rectTransform;
            speakerRect.anchorMin = new Vector2(0f, 1f);
            speakerRect.anchorMax = new Vector2(1f, 1f);
            speakerRect.pivot = new Vector2(0.5f, 1f);
            speakerRect.anchoredPosition = new Vector2(0f, -12f);
            speakerRect.sizeDelta = new Vector2(-60, 34);

            var body = new GameObject("Body", typeof(Text));
            body.transform.SetParent(panel.transform, false);
            var bodyText = body.GetComponent<Text>();
            bodyText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            bodyText.fontSize = 24;
            bodyText.color = new Color(0.85f, 0.9f, 1f);
            bodyText.alignment = TextAnchor.UpperLeft;
            var bodyRect = bodyText.rectTransform;
            bodyRect.anchorMin = new Vector2(0f, 0f);
            bodyRect.anchorMax = new Vector2(1f, 1f);
            bodyRect.offsetMin = new Vector2(30, 14);
            bodyRect.offsetMax = new Vector2(-30, -48);

            var dialogue = panel.AddComponent<UI.DialogueUI>();
            var so = new SerializedObject(dialogue);
            so.FindProperty("speakerLabel").objectReferenceValue = speakerText;
            so.FindProperty("bodyLabel").objectReferenceValue = bodyText;
            so.ApplyModifiedPropertiesWithoutUndo();

            int lines = CountDialogueLines(spec.sceneName);
            int pairs = Mathf.Max(1, lines / 2);
            for (int i = 0; i < pairs; i++)
            {
                var trigger = new GameObject($"Story_{i}", typeof(BoxCollider2D), typeof(Gameplay.DialogueTrigger));
                trigger.transform.position = new Vector3(spec.length * ((i + 1f) / (pairs + 1f)), 2f, 0f);
                var box = trigger.GetComponent<BoxCollider2D>();
                box.size = new Vector2(3f, 10f);
                box.isTrigger = true;
                var dt = trigger.GetComponent<Gameplay.DialogueTrigger>();
                var dtSo = new SerializedObject(dt);
                dtSo.FindProperty("regionId").stringValue = spec.sceneName;
                dtSo.FindProperty("firstLine").intValue = i * 2;
                dtSo.FindProperty("lineCount").intValue = Mathf.Min(2, lines - i * 2);
                dtSo.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void BuildPauseAndMap(RegionSpec spec)
        {
            var canvasGo = CreateCanvas("PauseCanvas");
            canvasGo.SetActive(false);

            var backdrop = new GameObject("Backdrop", typeof(Image));
            backdrop.transform.SetParent(canvasGo.transform, false);
            backdrop.GetComponent<Image>().color = new Color(0.02f, 0.03f, 0.07f, 0.88f);
            var backdropRect = backdrop.GetComponent<RectTransform>();
            backdropRect.anchorMin = Vector2.zero;
            backdropRect.anchorMax = Vector2.one;
            backdropRect.offsetMin = Vector2.zero;
            backdropRect.offsetMax = Vector2.zero;

            CreateLabel(canvasGo.transform, "PAUSED", 56, new Color(0.95f, 0.92f, 0.8f), new Vector2(0, 220));

            var mapPanel = new GameObject("MapPanel", typeof(Image));
            mapPanel.transform.SetParent(canvasGo.transform, false);
            mapPanel.GetComponent<Image>().color = new Color(0.04f, 0.07f, 0.13f, 0.95f);
            var mapRect = mapPanel.GetComponent<RectTransform>();
            mapRect.anchoredPosition = new Vector2(640, 0);
            mapRect.sizeDelta = new Vector2(560, 700);
            var mapList = CreateLabel(mapPanel.transform, "", 24, new Color(0.8f, 0.88f, 1f), new Vector2(0, -20), TextAnchor.UpperLeft, 520);
            var mapScreen = mapPanel.AddComponent<UI.MapScreen>();
            var mapSo = new SerializedObject(mapScreen);
            mapSo.FindProperty("listLabel").objectReferenceValue = mapList;
            mapSo.ApplyModifiedPropertiesWithoutUndo();
            mapPanel.SetActive(false);

            var resume = CreateButton(canvasGo.transform, "RESUME", new Vector2(0, 110));
            var respawn = CreateButton(canvasGo.transform, "BACK TO CHECKPOINT", new Vector2(0, 55));
            var map = CreateButton(canvasGo.transform, "MAP", new Vector2(0, 0));
            var settings = CreateButton(canvasGo.transform, "SETTINGS", new Vector2(0, -55));
            var title = CreateButton(canvasGo.transform, "TITLE SCREEN", new Vector2(0, -110));
            var quit = CreateButton(canvasGo.transform, "QUIT GAME", new Vector2(0, -165));

            var pause = canvasGo.AddComponent<UI.PauseMenu>();
            SetPrivateField(pause, "resumeButton", resume);
            SetPrivateField(pause, "respawnButton", respawn);
            SetPrivateField(pause, "titleButton", title);
            SetPrivateField(pause, "quitButton", quit);

            map.onClick.AddListener(() =>
            {
                bool show = !mapPanel.activeSelf;
                mapPanel.SetActive(show);
                if (show) mapScreen.Refresh();
            });

            BuildSettingsPanel(canvasGo.transform, settings);
        }

        private static void BuildSettingsPanel(Transform canvasParent, Button settingsButton)
        {
            var panelGo = new GameObject("SettingsPanel", typeof(Image));
            panelGo.transform.SetParent(canvasParent, false);
            panelGo.GetComponent<Image>().color = new Color(0.03f, 0.05f, 0.1f, 0.97f);
            var panelRect = panelGo.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = new Vector2(-640, 0);
            panelRect.sizeDelta = new Vector2(760, 640);

            var title = CreateLabel(panelGo.transform, "SETTINGS", 34, new Color(0.95f, 0.92f, 0.8f), new Vector2(0, 260),
                TextAnchor.MiddleCenter, 500);

            string[] rowKeys = { "settings.master", "settings.music", "settings.sfx" };
            float[] rowY = { 185f, 125f, 65f };
            var rowLabels = new Text[rowKeys.Length];
            var master = CreateSlider(panelGo.transform, new Vector2(90, rowY[0]));
            var music = CreateSlider(panelGo.transform, new Vector2(90, rowY[1]));
            var sfx = CreateSlider(panelGo.transform, new Vector2(90, rowY[2]));
            for (int i = 0; i < rowKeys.Length; i++)
                rowLabels[i] = CreateLabel(panelGo.transform, rowKeys[i], 22, new Color(0.8f, 0.88f, 1f),
                    new Vector2(-215, rowY[i]), TextAnchor.MiddleRight, 320);

            var qualityBtn = CreateButton(panelGo.transform, "GRAPHICS: HIGH", new Vector2(0, -5));
            var fullscreenBtn = CreateButton(panelGo.transform, "FULLSCREEN", new Vector2(0, -60));
            var shakeBtn = CreateButton(panelGo.transform, "CAMERA SHAKE", new Vector2(0, -115));
            var backBtn = CreateButton(panelGo.transform, "BACK", new Vector2(0, -185));

            var qualityValue = CreateLabel(qualityBtn.transform, "HIGH", 18, new Color(0.55f, 0.85f, 1f),
                new Vector2(0, 0), TextAnchor.MiddleCenter, 300);
            var fullscreenValue = CreateLabel(fullscreenBtn.transform, "ON", 18, new Color(0.55f, 0.85f, 1f),
                new Vector2(150, 0), TextAnchor.MiddleCenter, 100);
            var shakeValue = CreateLabel(shakeBtn.transform, "ON", 18, new Color(0.55f, 0.85f, 1f),
                new Vector2(150, 0), TextAnchor.MiddleCenter, 100);

            var panel = panelGo.AddComponent<UI.SettingsPanel>();
            var so = new SerializedObject(panel);
            so.FindProperty("titleLabel").objectReferenceValue = title;
            so.FindProperty("rowLabels").FindPropertyRelative("Array").FindPropertyRelative("size")
                .intValue = rowLabels.Length;
            for (int i = 0; i < rowLabels.Length; i++)
                so.FindProperty("rowLabels").GetArrayElementAtIndex(i).objectReferenceValue = rowLabels[i];
            so.FindProperty("qualityValue").objectReferenceValue = qualityValue;
            so.FindProperty("fullscreenValue").objectReferenceValue = fullscreenValue;
            so.FindProperty("shakeValue").objectReferenceValue = shakeValue;
            so.FindProperty("masterSlider").objectReferenceValue = master;
            so.FindProperty("musicSlider").objectReferenceValue = music;
            so.FindProperty("sfxSlider").objectReferenceValue = sfx;
            so.FindProperty("qualityButton").objectReferenceValue = qualityBtn;
            so.FindProperty("fullscreenButton").objectReferenceValue = fullscreenBtn;
            so.FindProperty("shakeButton").objectReferenceValue = shakeBtn;
            so.FindProperty("backButton").objectReferenceValue = backBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            panelGo.SetActive(false);
            settingsButton.onClick.AddListener(() =>
            {
                bool show = !panelGo.activeSelf;
                if (show) panel.Show();
                else panel.Hide();
            });
        }

        private static Slider CreateSlider(Transform parent, Vector2 pos, float width = 380)
        {
            var root = new GameObject("Slider", typeof(Slider));
            root.transform.SetParent(parent, false);
            var rootRect = (RectTransform)root.transform;
            rootRect.anchorMin = new Vector2(0.5f, 0.5f);
            rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            rootRect.anchoredPosition = pos;
            rootRect.sizeDelta = new Vector2(width, 30);

            var bg = new GameObject("Background", typeof(Image));
            bg.transform.SetParent(root.transform, false);
            bg.GetComponent<Image>().color = new Color(0.05f, 0.09f, 0.16f, 0.95f);
            var bgRect = (RectTransform)bg.transform;
            bgRect.anchorMin = new Vector2(0f, 0.35f);
            bgRect.anchorMax = new Vector2(1f, 0.65f);
            bgRect.offsetMin = Vector2.zero;
            bgRect.offsetMax = Vector2.zero;

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(root.transform, false);
            var fillAreaRect = (RectTransform)fillArea.transform;
            fillAreaRect.anchorMin = new Vector2(0f, 0.35f);
            fillAreaRect.anchorMax = new Vector2(1f, 0.65f);
            fillAreaRect.offsetMin = new Vector2(4f, 0f);
            fillAreaRect.offsetMax = new Vector2(-4f, 0f);

            var fill = new GameObject("Fill", typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            fill.GetComponent<Image>().color = new Color(0.55f, 0.85f, 1f, 0.9f);
            var fillRect = (RectTransform)fill.transform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = new Vector2(0.7f, 1f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleArea.transform.SetParent(root.transform, false);
            var handleAreaRect = (RectTransform)handleArea.transform;
            handleAreaRect.anchorMin = new Vector2(0f, 0f);
            handleAreaRect.anchorMax = new Vector2(1f, 1f);
            handleAreaRect.offsetMin = new Vector2(10f, 0f);
            handleAreaRect.offsetMax = new Vector2(-10f, 0f);

            var handle = new GameObject("Handle", typeof(Image));
            handle.transform.SetParent(handleArea.transform, false);
            handle.GetComponent<Image>().color = new Color(0.9f, 0.95f, 1f);
            var handleRect = (RectTransform)handle.transform;
            handleRect.anchorMin = new Vector2(0.7f, 0f);
            handleRect.anchorMax = new Vector2(0.7f, 1f);
            handleRect.sizeDelta = new Vector2(16, 30);

            var slider = root.GetComponent<Slider>();
            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 1f;
            return slider;
        }

        private static void BuildTouchOverlay()
        {
            var canvasGo = CreateCanvas("TouchCanvas");
            var touch = canvasGo.AddComponent<UI.TouchControls>();

            var joystick = new GameObject("Joystick", typeof(Image));
            joystick.transform.SetParent(canvasGo.transform, false);
            joystick.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);
            var joystickRect = joystick.GetComponent<RectTransform>();
            joystickRect.anchorMin = new Vector2(0f, 0f);
            joystickRect.anchorMax = new Vector2(0f, 0f);
            joystickRect.pivot = new Vector2(0.5f, 0.5f);
            joystickRect.anchoredPosition = new Vector2(230, 200);
            joystickRect.sizeDelta = new Vector2(220, 220);

            var knob = new GameObject("Knob", typeof(Image));
            knob.transform.SetParent(joystick.transform, false);
            knob.GetComponent<Image>().color = new Color(0.7f, 0.9f, 1f, 0.35f);
            var knobRect = knob.GetComponent<RectTransform>();
            knobRect.sizeDelta = new Vector2(90, 90);

            var joyEvent = joystick.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            var dragEntry = new UnityEngine.EventSystems.EventTrigger.Entry
                { eventID = UnityEngine.EventSystems.EventTriggerType.Drag };
            dragEntry.callback.AddListener(data => touch.OnJoystickDrag(data));
            joyEvent.triggers.Add(dragEntry);
            var endEntry = new UnityEngine.EventSystems.EventTrigger.Entry
                { eventID = UnityEngine.EventSystems.EventTriggerType.EndDrag };
            endEntry.callback.AddListener(data => touch.OnJoystickRelease(data));
            joyEvent.triggers.Add(endEntry);

            string[] actions = { "jump", "attack", "dash", "ability", "interact" };
            Vector2[] positions =
            {
                new Vector2(-190, 250), new Vector2(-300, 150), new Vector2(-90, 150),
                new Vector2(-190, 60), new Vector2(-360, 260)
            };
            for (int i = 0; i < actions.Length; i++)
            {
                var btn = CreateTouchButton(canvasGo.transform, actions[i].ToUpperInvariant(), positions[i]);
                string action = actions[i];
                var pressEntry = new UnityEngine.EventSystems.EventTrigger.Entry
                    { eventID = UnityEngine.EventSystems.EventTriggerType.PointerDown };
                pressEntry.callback.AddListener(_ => touch.OnButtonPress(action));
                var releaseEntry = new UnityEngine.EventSystems.EventTrigger.Entry
                    { eventID = UnityEngine.EventSystems.EventTriggerType.PointerUp };
                releaseEntry.callback.AddListener(_ => touch.OnButtonRelease(action));
                btn.triggers.Add(pressEntry);
                btn.triggers.Add(releaseEntry);
            }

            var so = new SerializedObject(touch);
            so.FindProperty("joystickRoot").objectReferenceValue = joystickRect;
            so.FindProperty("joystickKnob").objectReferenceValue = knobRect;
            so.ApplyModifiedPropertiesWithoutUndo();

            canvasGo.SetActive(false);
        }

        private static UnityEngine.EventSystems.EventTrigger CreateTouchButton(Transform parent,
            string text, Vector2 pos)
        {
            var go = new GameObject("Touch_" + text, typeof(Image), typeof(UnityEngine.EventSystems.EventTrigger));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = new Color(0.1f, 0.2f, 0.3f, 0.5f);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(150, 150);

            var labelGo = new GameObject("Text", typeof(Text));
            labelGo.transform.SetParent(go.transform, false);
            var label = labelGo.GetComponent<Text>();
            label.text = text;
            label.color = new Color(0.85f, 0.95f, 1f, 0.8f);
            label.alignment = TextAnchor.MiddleCenter;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 20;
            var lrect = label.rectTransform;
            lrect.anchorMin = Vector2.zero;
            lrect.anchorMax = Vector2.one;
            lrect.offsetMin = Vector2.zero;
            lrect.offsetMax = Vector2.zero;
            return go.GetComponent<UnityEngine.EventSystems.EventTrigger>();
        }

        private static void BuildIntroCinematic(GameObject player)
        {
            var canvasGo = CreateCanvas("CinematicCanvas");
            var group = canvasGo.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            var backdrop = new GameObject("Backdrop", typeof(Image));
            backdrop.transform.SetParent(canvasGo.transform, false);
            backdrop.GetComponent<Image>().color = new Color(0.01f, 0.02f, 0.05f, 1f);
            var backdropRect = backdrop.GetComponent<RectTransform>();
            backdropRect.anchorMin = Vector2.zero;
            backdropRect.anchorMax = Vector2.one;
            backdropRect.offsetMin = Vector2.zero;
            backdropRect.offsetMax = Vector2.zero;
            backdrop.transform.SetSiblingIndex(0);

            CreateLabel(canvasGo.transform, "", 40, new Color(0.9f, 0.93f, 1f), Vector2.zero, TextAnchor.MiddleCenter, 1400);
            var card = canvasGo.GetComponentInChildren<Text>();

            var cinematic = canvasGo.AddComponent<Core.IntroCinematic>();
            var so = new SerializedObject(cinematic);
            so.FindProperty("cardLabel").objectReferenceValue = card;
            so.FindProperty("canvasGroup").objectReferenceValue = group;
            var targets = so.FindProperty("controlTargets");
            targets.arraySize = 2;
            targets.GetArrayElementAtIndex(0).objectReferenceValue = player.GetComponent<Player.PlayerDriver>();
            targets.GetArrayElementAtIndex(1).objectReferenceValue = player.GetComponent<Player.PlayerCombat>();
            so.ApplyModifiedPropertiesWithoutUndo();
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
