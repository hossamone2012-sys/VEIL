using System.IO;
using UnityEditor;
using UnityEngine;

namespace VEIL.EditorTools
{
    /// <summary>
    /// Builds all gameplay prefabs (players, 8 enemies, 5 bosses, interactables,
    /// props, water) with sprites, animators and components wired. Menu: VEIL > Prefabs
    /// </summary>
    public static class VeilPrefabFactory
    {
        private const string PrefabDir = "Assets/VEIL/Prefabs";

        [MenuItem("VEIL/Prefabs/Build All Prefabs", priority = 30)]
        public static void BuildAll()
        {
            Directory.CreateDirectory(PrefabDir);
            int count = 0;
            count += BuildPlayer("Hoss", "hoss");
            count += BuildPlayer("Abdo", "abdo");

            count += BuildEnemy("VeilWisp", "enemy_veil_wisp", typeof(Enemies.VeilWisp), new Vector2(0.55f, 0.55f), true, 2);
            count += BuildEnemy("HollowSentinel", "enemy_hollow_sentinel", typeof(Enemies.HollowSentinel), new Vector2(0.7f, 1f), true, 3);
            count += BuildEnemy("DrownedRemnant", "enemy_drowned_remnant", typeof(Enemies.DrownedRemnant), new Vector2(0.65f, 0.95f), false, 3);
            count += BuildEnemy("ForgottenCitizen", "enemy_forgotten_citizen", typeof(Enemies.ForgottenCitizen), new Vector2(0.6f, 0.85f), false, 2);
            count += BuildEnemy("ObservatoryKeeper", "enemy_observatory_keeper", typeof(Enemies.ObservatoryKeeper), new Vector2(0.65f, 1f), false, 4);
            count += BuildEnemy("MemoryLeech", "enemy_memory_leech", typeof(Enemies.MemoryLeech), new Vector2(0.6f, 0.45f), true, 2);
            count += BuildEnemy("ShardStalker", "enemy_shard_stalker", typeof(Enemies.ShardStalker), new Vector2(0.85f, 0.6f), false, 3);
            count += BuildEnemy("VeilboundKnight", "enemy_veilbound_knight", typeof(Enemies.VeilboundKnight), new Vector2(0.8f, 1.15f), false, 6);

            count += BuildBoss("DrownedChoir", typeof(Bosses.DrownedChoir), 30);
            count += BuildBoss("NamelessRegent", typeof(Bosses.NamelessRegent), 34);
            count += BuildBoss("ObservatoryWarden", typeof(Bosses.ObservatoryWarden), 32);
            count += BuildBoss("MemoryTide", typeof(Bosses.MemoryTide), 36);
            count += BuildBoss("HeartOfVeil", typeof(Bosses.HeartOfVeil), 45);

            count += BuildCheckpoint();
            count += BuildShard();
            count += BuildStone();
            count += BuildGate();
            count += BuildDeathZone();
            count += BuildSpike();
            count += BuildMovingPlatform();
            count += BuildWater();

            AssetDatabase.SaveAssets();
            Debug.Log($"VEIL: built {count} prefabs in {PrefabDir}.");
        }

        // ---------- players ----------

        private static int BuildPlayer(string prefabName, string spritePrefix)
        {
            var go = new GameObject(prefabName, typeof(Rigidbody2D), typeof(CapsuleCollider2D),
                typeof(Combat.Health), typeof(Player.VeilPlayer), typeof(Player.PlayerCombat),
                typeof(Player.PlayerDriver), typeof(Abilities.AbilityDriver),
                typeof(Abilities.LightPulseAbility), typeof(Gameplay.InteractSensor),
                typeof(SpriteRenderer), typeof(Animator), typeof(Player.PlayerAnimatorLink));
            go.tag = "Player";
            go.layer = LayerMask.NameToLayer("Player") >= 0 ? LayerMask.NameToLayer("Player") : 0;

            var body = go.GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            var capsule = go.GetComponent<CapsuleCollider2D>();
            capsule.size = new Vector2(0.7f, 1.6f);

            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = VeilAssetPipeline.LoadSprite($"Assets/VEIL/Art/Characters/{spritePrefix}_idle.png");
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var animator = go.GetComponent<Animator>();
            animator.runtimeAnimatorController = VeilAssetPipeline.LoadController(spritePrefix);

            go.GetComponent<Player.PlayerAnimatorLink>().prefix = spritePrefix;
            go.GetComponent<Combat.Health>().SetMaxHealth(5);
            go.GetComponent<Combat.Health>().SetTeam(Combat.Team.Player);

            string path = $"{PrefabDir}/{prefabName}.prefab";
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return 1;
        }

        // ---------- enemies ----------

        private static int BuildEnemy(string prefabName, string sheetName, System.Type brainType,
            Vector2 colliderSize, bool flying, int health)
        {
            var go = new GameObject(prefabName, typeof(Rigidbody2D), typeof(BoxCollider2D),
                typeof(Combat.Health), typeof(Combat.Hitbox), typeof(Combat.Hurtbox),
                brainType, typeof(SpriteRenderer), typeof(Animator), typeof(Enemies.EnemyAnimatorLink));
            go.layer = LayerMask.NameToLayer("Enemy") >= 0 ? LayerMask.NameToLayer("Enemy") : 0;

            var body = go.GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.freezeRotation = true;
            body.gravityScale = flying ? 0f : 1f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            var box = go.GetComponent<BoxCollider2D>();
            box.size = colliderSize;

            go.GetComponent<Combat.Health>().SetMaxHealth(health);
            go.GetComponent<Combat.Health>().SetTeam(Combat.Team.Enemy);

            var hurt = go.GetComponent<Combat.Hurtbox>();
            SetTeam(hurt, Combat.Team.Enemy);

            var hitbox = go.GetComponent<Combat.Hitbox>();
            hitbox.Team = Combat.Team.Enemy;
            hitbox.Deactivate();

            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = VeilAssetPipeline.LoadSprite($"Assets/VEIL/Art/Enemies/{sheetName}.png");

            var animator = go.GetComponent<Animator>();
            animator.runtimeAnimatorController = VeilAssetPipeline.LoadEnemyController(sheetName);
            go.GetComponent<Enemies.EnemyAnimatorLink>().prefix = sheetName;

            string path = $"{PrefabDir}/{prefabName}.prefab";
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return 1;
        }

        private static void SetTeam(Combat.Hurtbox hurtbox, Combat.Team team)
        {
            var so = new SerializedObject(hurtbox);
            var prop = so.FindProperty("team");
            if (prop != null)
            {
                prop.intValue = (int)team;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // ---------- bosses ----------

        private static int BuildBoss(string prefabName, System.Type bossType, int health)
        {
            var go = new GameObject(prefabName, typeof(Rigidbody2D), typeof(CircleCollider2D),
                typeof(Combat.Health), typeof(Combat.Hurtbox), bossType,
                typeof(SpriteRenderer), typeof(Animator), typeof(Enemies.EnemyAnimatorLink));
            go.layer = LayerMask.NameToLayer("Enemy") >= 0 ? LayerMask.NameToLayer("Enemy") : 0;

            var body = go.GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.freezeRotation = true;
            body.gravityScale = 0f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            go.GetComponent<CircleCollider2D>().radius = 1.5f;
            go.GetComponent<Combat.Health>().SetMaxHealth(health);
            go.GetComponent<Combat.Health>().SetTeam(Combat.Team.Enemy);
            SetTeam(go.GetComponent<Combat.Hurtbox>(), Combat.Team.Enemy);

            var renderer = go.GetComponent<SpriteRenderer>();
            renderer.sprite = VeilAssetPipeline.LoadSprite(
                $"Assets/VEIL/Art/Enemies/boss_{prefabName.ToLower()}.png");

            string sheetName = "boss_" + prefabName.ToLower();
            var animator = go.GetComponent<Animator>();
            animator.runtimeAnimatorController = VeilAssetPipeline.LoadEnemyController(sheetName);
            go.GetComponent<Enemies.EnemyAnimatorLink>().prefix = sheetName;

            string path = $"{PrefabDir}/{prefabName}.prefab";
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return 1;
        }

        // ---------- gameplay objects ----------

        private static int BuildCheckpoint()
        {
            var go = new GameObject("Checkpoint", typeof(BoxCollider2D), typeof(Gameplay.Checkpoint),
                typeof(SpriteRenderer));
            go.GetComponent<BoxCollider2D>().size = new Vector2(2f, 4f);
            go.GetComponent<BoxCollider2D>().isTrigger = true;
            go.GetComponent<SpriteRenderer>().sprite =
                VeilAssetPipeline.LoadSprite("Assets/VEIL/Art/Environments/prop_memory_stone.png");
            return Save(go, "Checkpoint");
        }

        private static int BuildShard()
        {
            var go = new GameObject("EchoShard", typeof(CircleCollider2D), typeof(Gameplay.EchoShard),
                typeof(SpriteRenderer));
            go.GetComponent<CircleCollider2D>().radius = 0.6f;
            go.GetComponent<CircleCollider2D>().isTrigger = true;
            go.GetComponent<SpriteRenderer>().sprite =
                VeilAssetPipeline.LoadSprite("Assets/VEIL/Art/Environments/prop_echo_shard.png");
            return Save(go, "EchoShard");
        }

        private static Material LoadOrCreateMaterial(string materialName, string shaderName,
            System.Action<Material> configure = null)
        {
            const string dir = "Assets/VEIL/Materials";
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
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

        private static int BuildStone()
        {
            var go = new GameObject("MemoryStone", typeof(BoxCollider2D), typeof(Gameplay.MemoryStone),
                typeof(SpriteRenderer));
            go.GetComponent<BoxCollider2D>().size = new Vector2(1.4f, 1.6f);
            go.GetComponent<BoxCollider2D>().isTrigger = true;
            go.GetComponent<SpriteRenderer>().sprite =
                VeilAssetPipeline.LoadSprite("Assets/VEIL/Art/Environments/prop_memory_stone.png");
            var shimmer = LoadOrCreateMaterial("MemoryShimmer", "VEIL/MemoryShimmer", m =>
                m.SetColor("_EchoColor", new Color(0.25f, 0.9f, 0.85f, 1f)));
            if (shimmer != null) go.GetComponent<SpriteRenderer>().sharedMaterial = shimmer;
            return Save(go, "MemoryStone");
        }

        private static int BuildGate()
        {
            var go = new GameObject("SealedGate", typeof(BoxCollider2D), typeof(Gameplay.SealedGate),
                typeof(SpriteRenderer));
            go.GetComponent<BoxCollider2D>().size = new Vector2(1.2f, 8f);
            var so = new SerializedObject(go.GetComponent<Gameplay.SealedGate>());
            var blocker = so.FindProperty("blocker");
            if (blocker != null)
            {
                blocker.objectReferenceValue = go.GetComponent<BoxCollider2D>();
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return Save(go, "SealedGate");
        }

        private static int BuildDeathZone()
        {
            var go = new GameObject("DeathZone", typeof(BoxCollider2D), typeof(Gameplay.DeathZone));
            go.GetComponent<BoxCollider2D>().size = new Vector2(60f, 2f);
            go.GetComponent<BoxCollider2D>().isTrigger = true;
            return Save(go, "DeathZone");
        }

        private static int BuildSpike()
        {
            var go = new GameObject("Spike", typeof(BoxCollider2D), typeof(World.SpikeHazard),
                typeof(SpriteRenderer));
            go.GetComponent<BoxCollider2D>().size = new Vector2(1f, 0.5f);
            go.GetComponent<BoxCollider2D>().offset = new Vector2(0f, -0.25f);
            go.GetComponent<BoxCollider2D>().isTrigger = true;
            go.GetComponent<SpriteRenderer>().sprite =
                VeilAssetPipeline.LoadSprite("Assets/VEIL/Art/Environments/tiles_prologue.png", 24);
            return Save(go, "Spike");
        }

        private static int BuildMovingPlatform()
        {
            var go = new GameObject("MovingPlatform", typeof(BoxCollider2D), typeof(Gameplay.MovingPlatform),
                typeof(SpriteRenderer));
            go.GetComponent<BoxCollider2D>().size = new Vector2(4f, 0.6f);
            go.GetComponent<SpriteRenderer>().sprite =
                VeilAssetPipeline.LoadSprite("Assets/VEIL/Art/Environments/tiles_prologue.png", 8);
            return Save(go, "MovingPlatform");
        }

        private static int BuildWater()
        {
            var go = new GameObject("WaterStrip", typeof(SpriteRenderer), typeof(World.WaterStrip));
            go.GetComponent<SpriteRenderer>().sortingOrder = 4;
            var waterMaterial = LoadOrCreateMaterial("Water_Default", "VEIL/WaterSurface");
            if (waterMaterial != null) go.GetComponent<SpriteRenderer>().sharedMaterial = waterMaterial;
            var strip = go.GetComponent<World.WaterStrip>();
            var so = new SerializedObject(strip);
            var frames = so.FindProperty("frames");
            if (frames != null)
            {
                frames.arraySize = 4;
                for (int i = 0; i < 4; i++)
                    frames.GetArrayElementAtIndex(i).objectReferenceValue =
                        VeilAssetPipeline.LoadSprite($"Assets/VEIL/Art/Environments/water_nave_{i}.png");
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return Save(go, "WaterStrip");
        }

        private static int Save(GameObject go, string name)
        {
            string path = $"{PrefabDir}/{name}.prefab";
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return 1;
        }
    }
}
