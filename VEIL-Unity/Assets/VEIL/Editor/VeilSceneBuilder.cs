using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace VEIL.EditorTools
{
    /// <summary>
    /// Builds the playable scenes procedurally: Bootstrap (managers + title UI) and
    /// Prologue_LastLight (level, player, enemies, checkpoint, shards, boss arena).
    /// Menu: VEIL > Scenes
    /// </summary>
    public static class VeilSceneBuilder
    {
        private const string ScenesDir = "Assets/VEIL/Scenes";

        [MenuItem("VEIL/Scenes/Build All Playable Scenes", priority = 10)]
        public static void BuildAll()
        {
            Directory.CreateDirectory(ScenesDir);
            BuildBootstrap();
            BuildPrologue();
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene($"{ScenesDir}/Bootstrap.unity", true),
                new EditorBuildSettingsScene($"{ScenesDir}/Prologue_LastLight.unity", true)
            };
            AssetDatabase.SaveAssets();
            Debug.Log("VEIL: scenes built and added to build settings.");
        }

        private static void BuildBootstrap()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var managers = new GameObject("Managers");
            managers.AddComponent<Core.GameManager>();
            managers.AddComponent<Core.SceneFlow>();

            var cameraGo = new GameObject("TitleCamera");
            var cam = cameraGo.AddComponent<UnityEngine.Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.027f, 0.043f, 0.106f);
            cameraGo.tag = "MainCamera";

            var canvasGo = new GameObject("TitleCanvas", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.GetComponent<UnityEngine.UI.CanvasScaler>().uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasGo.GetComponent<UnityEngine.UI.CanvasScaler>().referenceResolution = new Vector2(1920, 1080);

            var title = CreateLabel(canvasGo.transform, "VEIL", 96, new Color(0.615f, 0.909f, 1f), new Vector2(0, 220));
            var subtitle = CreateLabel(canvasGo.transform, "ECHOES OF THE LOST WORLD", 24, new Color(0.57f, 0.66f, 0.77f), new Vector2(0, 150));

            var newGame = CreateButton(canvasGo.transform, "NEW GAME", new Vector2(0, 60));
            var continueBtn = CreateButton(canvasGo.transform, "CONTINUE", new Vector2(0, 0));
            var host = CreateButton(canvasGo.transform, "PLAY WITH FRIEND — HOST", new Vector2(0, -60));
            var join = CreateButton(canvasGo.transform, "PLAY WITH FRIEND — JOIN", new Vector2(0, -120));
            var language = CreateButton(canvasGo.transform, "EN / عربي", new Vector2(0, -180));
            var quit = CreateButton(canvasGo.transform, "QUIT", new Vector2(0, -240));

            var titleScreen = canvasGo.AddComponent<UI.TitleScreen>();
            SetPrivateField(titleScreen, "newGameButton", newGame);
            SetPrivateField(titleScreen, "continueButton", continueBtn);
            SetPrivateField(titleScreen, "hostButton", host);
            SetPrivateField(titleScreen, "joinButton", join);
            SetPrivateField(titleScreen, "languageButton", language);
            SetPrivateField(titleScreen, "quitButton", quit);

            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/Bootstrap.unity");
        }

        private static void BuildPrologue()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Region identity: drowned-shore palette of the Prologue.
            var backdrop = new GameObject("Backdrop");
            var backdropCam = backdrop.AddComponent<UnityEngine.Camera>();
            backdropCam.orthographic = true;
            backdropCam.depth = -10;
            backdropCam.clearFlags = CameraClearFlags.SolidColor;
            backdropCam.backgroundColor = new Color(0.027f, 0.043f, 0.106f);

            // Ground
            CreateBox("Ground_Main", new Vector3(14f, -2f, 0f), new Vector2(40f, 2f), "Ground");
            CreateBox("Ground_Step1", new Vector3(26f, 1.5f, 0f), new Vector2(12f, 1f), "Ground");
            CreateBox("Ground_Step2", new Vector3(38f, 4f, 0f), new Vector2(12f, 1f), "Ground");
            CreateBox("Wall_Left", new Vector3(-6.5f, 6f, 0f), new Vector2(1f, 24f), "Ground");
            CreateBox("Wall_Right", new Vector3(52.5f, 8f, 0f), new Vector2(1f, 30f), "Ground");
            CreateBox("Arena_Floor", new Vector3(60f, -2f, 0f), new Vector2(14f, 2f), "Ground");

            // Player
            var player = CreatePlayer(new Vector3(0f, 0.5f, 0f));
            player.tag = "Player";

            // Camera
            var cameraGo = new GameObject("GameCamera");
            var cam = cameraGo.AddComponent<UnityEngine.Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.027f, 0.043f, 0.106f);
            cameraGo.tag = "MainCamera";
            var rig = cameraGo.AddComponent<VEIL.Camera.CameraRig2D>();
            rig.Target = player.transform;
            rig.LimitMin = new Vector2(-6f, -6f);
            rig.LimitMax = new Vector2(66f, 14f);
            cameraGo.transform.SetParent(player.transform);

            // Enemies
            CreateWisp(new Vector3(12f, 2f, 0f));
            CreateStalker(new Vector3(20f, 0f, 0f));
            CreateWisp(new Vector3(30f, 5f, 0f));
            CreateStalker(new Vector3(40f, 4.6f, 0f));

            // Gameplay objects
            CreateShard(new Vector3(10f, 2.2f, 0f));
            CreateShard(new Vector3(24f, 5.2f, 0f));
            CreateShard(new Vector3(36f, 7.7f, 0f));
            CreateCheckpoint(new Vector3(4f, 0f, 0f));
            CreateMemoryStone(new Vector3(2f, 0.2f, 0f));
            CreateGate(new Vector3(52f, 0f, 0f));
            CreateDeathZone(new Vector3(18f, -6f, 0f), new Vector2(60f, 2f));

            // Boss
            var boss = new GameObject("ObservatoryWarden", typeof(Rigidbody2D), typeof(Combat.Health), typeof(Bosses.ObservatoryWarden));
            boss.transform.position = new Vector3(60f, 2f, 0f);
            var bossBody = boss.GetComponent<Rigidbody2D>();
            bossBody.bodyType = RigidbodyType2D.Kinematic;
            bossBody.gravityScale = 0f;
            boss.GetComponent<Combat.Health>().SetMaxHealth(24);
            var bossHurt = boss.AddComponent<Combat.Hurtbox>();
            boss.AddComponent<CircleCollider2D>().radius = 1.6f;
            boss.GetComponent<CircleCollider2D>().isTrigger = true;

            // Boss trigger: engage when the player enters the arena.
            var trigger = new GameObject("BossTrigger", typeof(BoxCollider2D), typeof(Gameplay.BossArenaTrigger));
            trigger.transform.position = new Vector3(55f, 2f, 0f);
            var box = trigger.GetComponent<BoxCollider2D>();
            box.size = new Vector2(2f, 12f);
            box.isTrigger = true;

            EditorSceneManager.SaveScene(scene, $"{ScenesDir}/Prologue_LastLight.unity");
        }

        // ---------- factories ----------

        private static GameObject CreatePlayer(Vector3 position)
        {
            var go = new GameObject("VeilPlayer", typeof(Rigidbody2D), typeof(CapsuleCollider2D),
                typeof(Combat.Health), typeof(Player.VeilPlayer), typeof(Player.PlayerCombat),
                typeof(Player.PlayerDriver), typeof(Abilities.AbilityDriver),
                typeof(Abilities.LightPulseAbility), typeof(Gameplay.InteractSensor));
            go.transform.position = position;
            var body = go.GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var capsule = go.GetComponent<CapsuleCollider2D>();
            capsule.size = new Vector2(0.7f, 1.6f);

            var visual = new GameObject("Visual", typeof(SpriteRenderer));
            visual.transform.SetParent(go.transform, false);
            visual.transform.localPosition = Vector3.zero;
            var sprite = visual.GetComponent<SpriteRenderer>();
            sprite.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/VEIL/Art/Characters/hoss_fallback.png");
            if (sprite.sprite == null) sprite.sprite = LoadBuiltinSprite();
            go.GetComponent<Combat.Health>().SetMaxHealth(5);
            return go;
        }

        private static Sprite LoadBuiltinSprite()
        {
            // Unity built-in sprite texture (editor-time fallback so the silhouette is visible).
            var tex = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            return tex;
        }

        private static GameObject CreateBox(string name, Vector3 position, Vector2 size, string layer)
        {
            var go = new GameObject(name, typeof(BoxCollider2D));
            go.transform.position = position;
            go.layer = LayerMask.NameToLayer(layer) >= 0 ? LayerMask.NameToLayer(layer) : 0;
            go.GetComponent<BoxCollider2D>().size = size;
            return go;
        }

        private static GameObject CreateWisp(Vector3 position)
        {
            var go = new GameObject("VeilWisp", typeof(Rigidbody2D), typeof(CircleCollider2D),
                typeof(Combat.Health), typeof(Combat.Hitbox), typeof(Enemies.VeilWisp), typeof(Combat.Hurtbox));
            go.transform.position = position;
            var body = go.GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.drag = 1.5f;
            go.GetComponent<CircleCollider2D>().radius = 0.5f;
            go.GetComponent<Combat.Health>().SetMaxHealth(2);
            var pulse = new GameObject("PulseHitbox", typeof(CircleCollider2D));
            pulse.transform.SetParent(go.transform, false);
            pulse.GetComponent<CircleCollider2D>().radius = 1.2f;
            pulse.GetComponent<CircleCollider2D>().isTrigger = true;
            SetPrivateField(go.GetComponent<Enemies.VeilWisp>(), "pulseHitbox", pulse.GetComponent<Combat.Hitbox>());
            return go;
        }

        private static GameObject CreateStalker(Vector3 position)
        {
            var go = new GameObject("ShardStalker", typeof(Rigidbody2D), typeof(CapsuleCollider2D),
                typeof(Combat.Health), typeof(Combat.Hitbox), typeof(Enemies.ShardStalker), typeof(Combat.Hurtbox));
            go.transform.position = position;
            var body = go.GetComponent<Rigidbody2D>();
            body.freezeRotation = true;
            go.GetComponent<CapsuleCollider2D>().size = new Vector2(0.9f, 0.7f);
            go.GetComponent<Combat.Health>().SetMaxHealth(3);
            return go;
        }

        private static GameObject CreateShard(Vector3 position)
        {
            var go = new GameObject("EchoShard_" + position.x, typeof(CircleCollider2D), typeof(Gameplay.EchoShard));
            go.transform.position = position;
            go.GetComponent<CircleCollider2D>().radius = 0.6f;
            go.GetComponent<CircleCollider2D>().isTrigger = true;
            return go;
        }

        private static GameObject CreateCheckpoint(Vector3 position)
        {
            var go = new GameObject("Checkpoint", typeof(BoxCollider2D), typeof(Gameplay.Checkpoint));
            go.transform.position = position;
            go.GetComponent<BoxCollider2D>().size = new Vector2(2f, 4f);
            go.GetComponent<BoxCollider2D>().isTrigger = true;
            return go;
        }

        private static GameObject CreateMemoryStone(Vector3 position)
        {
            var go = new GameObject("MemoryStone", typeof(BoxCollider2D), typeof(Gameplay.MemoryStone));
            go.transform.position = position;
            go.GetComponent<BoxCollider2D>().size = new Vector2(1.4f, 1.6f);
            go.GetComponent<BoxCollider2D>().isTrigger = true;
            return go;
        }

        private static GameObject CreateGate(Vector3 position)
        {
            var go = new GameObject("SealedGate", typeof(BoxCollider2D), typeof(Gameplay.SealedGate));
            go.transform.position = position;
            go.GetComponent<BoxCollider2D>().size = new Vector2(1.2f, 8f);
            SetPrivateField(go.GetComponent<Gameplay.SealedGate>(), "blocker", go.GetComponent<BoxCollider2D>());
            return go;
        }

        private static GameObject CreateDeathZone(Vector3 position, Vector2 size)
        {
            var go = new GameObject("DeathZone", typeof(BoxCollider2D), typeof(Gameplay.DeathZone));
            go.transform.position = position;
            go.GetComponent<BoxCollider2D>().size = size;
            go.GetComponent<BoxCollider2D>().isTrigger = true;
            return go;
        }

        private static UnityEngine.UI.Text CreateLabel(Transform parent, string text, int size, Color color, Vector2 yPos)
        {
            var go = new GameObject("Label_" + text, typeof(UnityEngine.UI.Text));
            go.transform.SetParent(parent, false);
            var label = go.GetComponent<UnityEngine.UI.Text>();
            label.text = text;
            label.color = color;
            label.alignment = TextAnchor.MiddleCenter;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            var rect = label.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = yPos;
            rect.sizeDelta = new Vector2(800, size + 20);
            return label;
        }

        private static UnityEngine.UI.Button CreateButton(Transform parent, string text, Vector2 yPos)
        {
            var go = new GameObject("Button_" + text, typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<UnityEngine.UI.Image>();
            image.color = new Color(0.08f, 0.14f, 0.24f, 0.95f);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = yPos;
            rect.sizeDelta = new Vector2(420, 44);

            var labelGo = new GameObject("Text", typeof(UnityEngine.UI.Text));
            labelGo.transform.SetParent(go.transform, false);
            var label = labelGo.GetComponent<UnityEngine.UI.Text>();
            label.text = text;
            label.color = new Color(0.85f, 0.95f, 1f);
            label.alignment = TextAnchor.MiddleCenter;
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 20;
            var lrect = label.rectTransform;
            lrect.anchorMin = Vector2.zero;
            lrect.anchorMax = Vector2.one;
            lrect.offsetMin = Vector2.zero;
            lrect.offsetMax = Vector2.zero;
            return go.GetComponent<UnityEngine.UI.Button>();
        }

        private static void SetPrivateField(object target, string field, object value)
        {
            var f = target.GetType().GetField(field,
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (f != null) f.SetValue(target, value);
        }
    }
}
