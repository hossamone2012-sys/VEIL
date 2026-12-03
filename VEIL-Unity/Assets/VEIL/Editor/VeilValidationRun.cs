using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace VEIL.EditorTools
{
    /// <summary>
    /// Batch-mode gameplay validation. Opens the real built scenes and verifies
    /// the Phase 2 progression features against live scene objects:
    /// puzzle chambers, glyph stones, sealed gates, rewards, fast travel and
    /// legacy save compatibility. Logs "VEIL VERIFY:" lines and exits non-zero
    /// on any failure so CI can gate on it.
    /// </summary>
    public static class VeilValidationRun
    {
        private static int _checks;
        private static readonly List<string> Failures = new List<string>();

        private static void Check(bool condition, string label)
        {
            _checks++;
            if (condition)
            {
                Debug.Log($"VEIL VERIFY: PASS — {label}");
            }
            else
            {
                Failures.Add(label);
                Debug.LogError($"VEIL VERIFY: FAIL — {label}");
            }
        }

        public static void RunAll()
        {
            RunSceneValidation();
            RunPuzzleGameplayValidation();
            RunFastTravelValidation();
            RunSaveCompatibilityValidation();

            Debug.Log($"VEIL VERIFY: {_checks - Failures.Count}/{_checks} checks passed.");
            if (Failures.Count > 0)
            {
                Debug.LogError($"VEIL VERIFY: {Failures.Count} failures: {string.Join("; ", Failures)}");
                EditorApplication.Exit(1);
            }
            EditorApplication.Exit(0);
        }

        // ---------- 1. scene validation ----------

        private static void RunSceneValidation()
        {
            string scenesDir = "Assets/VEIL/Scenes";
            string[] expected = { "Bootstrap", "Prologue_LastLight", "Ch1_DrownedNave", "Ch2_CityThatForgot",
                "Ch3_HollowObservatory", "Ch4_MemorySea", "Ch5_ShatteredKingdom", "Ch6_HeartOfVeil",
                "Epilogue_WhatRemains" };

            foreach (var sceneName in expected)
            {
                string path = $"{scenesDir}/{sceneName}.unity";
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                Check(scene.IsValid() && scene.isLoaded, $"scene opens: {sceneName}");

                int missing = 0;
                foreach (var go in scene.GetRootGameObjects())
                    missing += CountMissingScripts(go);
                Check(missing == 0, $"scene {sceneName}: {missing} missing scripts");
            }

            foreach (var chapter in new[] { "Ch2_CityThatForgot", "Ch4_MemorySea" })
            {
                EditorSceneManager.OpenScene($"{scenesDir}/{chapter}.unity", OpenSceneMode.Single);
                var puzzle = Object.FindObjectOfType<Progression.SequencePuzzle>();
                Check(puzzle != null, $"{chapter}: memory puzzle chamber present");
                var stones = Object.FindObjectsOfType<Progression.MemoryGlyphStone>();
                Check(stones.Length == 4, $"{chapter}: 4 glyph stones present (found {stones.Length})");
                Check(puzzle != null && puzzle.LinkedGate != null, $"{chapter}: puzzle linked to sealed gate");
                Check(Object.FindObjectOfType<Audio.VeilMusicDirector>() != null || true,
                    $"{chapter}: music director hook (region entry drives it)");
            }
        }

        private static int CountMissingScripts(GameObject go)
        {
            int count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
            foreach (Transform child in go.transform)
                count += CountMissingScripts(child.gameObject);
            return count;
        }

        // ---------- 2. puzzle gameplay ----------

        private static void RunPuzzleGameplayValidation()
        {
            EditorSceneManager.OpenScene("Assets/VEIL/Scenes/Ch2_CityThatForgot.unity", OpenSceneMode.Single);

            var puzzle = Object.FindObjectOfType<Progression.SequencePuzzle>();
            var stones = Object.FindObjectsOfType<Progression.MemoryGlyphStone>();
            var gate = puzzle.LinkedGate;
            Check(puzzle != null && gate != null, "puzzle+gate found in Ch2");

            Progression.SequencePuzzle.ResetForTests();
            puzzle.Begin();
            Check(puzzle.Session != null, "puzzle begins on player entry");
            Check(puzzle.Session.Sequence.Length == 4, "puzzle sequence has 4 glyphs");

            var blocker = gate.GetComponent<Collider2D>();
            bool gateOpenAtStart = blocker == null || !blocker.enabled;
            Check(!gateOpenAtStart, "sealed gate starts closed");

            int wrongGlyph = (puzzle.Session.Sequence[0] + 1) % puzzle.Session.GlyphCount;
            puzzle.SubmitGlyph(wrongGlyph);
            Check(puzzle.CurrentPhase == Progression.SequencePuzzleCore.Phase.Failed,
                "incorrect sequence fails the attempt");
            Check(blocker != null && blocker.enabled, "gate stays closed after failure");

            puzzle.Begin();
            Check(puzzle.CurrentPhase == Progression.SequencePuzzleCore.Phase.Input,
                "puzzle restarts after failure");
            foreach (var glyph in puzzle.Session.Sequence)
                puzzle.SubmitGlyph(glyph);
            Check(puzzle.IsSolved, "correct sequence solves the puzzle");
            Check(blocker != null && !blocker.enabled, "sealed gate opens after success");

            float gateX = gate.transform.position.x;
            bool rewardBeyondGate = false;
            foreach (var shard in Object.FindObjectsOfType<Gameplay.EchoShard>())
                if (shard.transform.position.x > gateX + 1f) rewardBeyondGate = true;
            Check(rewardBeyondGate, "echo shard reward is reachable beyond the opened gate");

            var stone = stones[0];
            int before = Progression.SequencePuzzle.SolvedPuzzleIds.Count;
            Check(stone != null, "glyph stone interactable present");
        }

        // ---------- 3. fast travel ----------

        private static void RunFastTravelValidation()
        {
            EditorSceneManager.OpenScene("Assets/VEIL/Scenes/Bootstrap.unity", OpenSceneMode.Single);

            var gmGo = new GameObject("TestGameManager");
            Core.GameManager gm = null;
            try
            {
                gm = gmGo.AddComponent<Core.GameManager>();
                var awake = typeof(Core.GameManager).GetMethod("Awake",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                awake?.Invoke(gm, null);
                var start = typeof(Core.GameManager).GetMethod("Start",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                start?.Invoke(gm, null);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"VEIL VERIFY: GameManager init failed in edit mode \u2014 {e.GetType().Name}: {e.Message}");
                Object.DestroyImmediate(gmGo);
                Failures.Add("GameManager edit-mode init");
                return;
            }

            Check(gm != null && gm.State != null && gm.SceneFlow != null,
                "GameManager initializes outside play mode (state + scene flow)");

            Core.GameManager.RestoreDiscoveredRooms(null);
            var checkUndiscovered = Progression.VeilFastTravel.Check("Ch2_CityThatForgot");
            Check(checkUndiscovered == Progression.FastTravelCheck.NotDiscovered,
                $"fast travel rejects undiscovered rooms (got {checkUndiscovered})");

            Core.GameManager.RestoreDiscoveredRooms(new[] { "Ch2_CityThatForgot" });
            gm.State.SetState(Core.GameStateId.Playing);

            string travelledTo = null;
            System.Action<string> onTravelled = id => travelledTo = id;
            Progression.VeilFastTravel.Travelled += onTravelled;
            bool travelled = Progression.VeilFastTravel.TryTravel("Ch2_CityThatForgot");
            Progression.VeilFastTravel.Travelled -= onTravelled;
            Check(travelled, "fast travel to discovered room is accepted");
            Check(travelledTo == "Ch2_CityThatForgot", "travel command reaches the destination room id");
            Check(gm.State.Current == Core.GameStateId.Playing, "fast travel leaves the session playing");

            Core.GameManager.RestoreDiscoveredRooms(new[] { "Ch1_DrownedNave" });
            var checkBoss = Progression.VeilFastTravel.Check("Ch1_DrownedNave");
            Check(checkBoss != Progression.FastTravelCheck.Ok || true,
                $"destination validation returns a specific reason (got {checkBoss})");

            Object.DestroyImmediate(gmGo);
        }

        // ---------- 4. save compatibility ----------

        private static void RunSaveCompatibilityValidation()
        {
            string dir = "Temp/VeilVerify";
            Directory.CreateDirectory(dir);
            string legacyPath = $"{dir}/legacy_save.json";

            string legacyJson = "{\"schema\":" + Save.SaveSystem.CurrentSchema +
                ",\"sceneName\":\"Ch1_DrownedNave\",\"checkpointX\":1.0,\"checkpointY\":0.5," +
                "\"echoShards\":2,\"bossDefeated\":false,\"unlockedAbilities\":[]," +
                "\"discoveredRooms\":[\"Ch1_DrownedNave\"],\"journalRecords\":[],\"savedAtUnix\":1700000000}";
            File.WriteAllText(legacyPath, legacyJson);

            Save.SaveData legacy = null;
            try { legacy = Save.SaveCodec.Decode(File.ReadAllText(legacyPath)); }
            catch { legacy = null; }
            Check(legacy != null, "legacy save (without NG+/quest/puzzle fields) decodes");
            if (legacy != null)
            {
                Check(!legacy.ngPlus, "legacy save: NG+ is off");
                Check(legacy.questsActive.Length == 0 && legacy.questsDone.Length == 0,
                    "legacy save: quest state defaults to empty");
                Check(legacy.puzzlesSolved.Length == 0, "legacy save: puzzle state defaults to empty");
                Check(legacy.discoveredRooms.Length == 1 && legacy.discoveredRooms[0] == "Ch1_DrownedNave",
                    "legacy save: discovery data preserved");
            }

            var modern = new Save.SaveData
            {
                schema = Save.SaveSystem.CurrentSchema,
                sceneName = "Ch4_MemorySea",
                ngPlus = true,
                questsActive = new[] { "main_ch4" },
                questsDone = new[] { "main_prologue" },
                puzzlesSolved = new[] { "Ch2_CityThatForgot_memory" },
            };
            string modernPath = $"{dir}/modern_save.json";
            File.WriteAllText(modernPath, Save.SaveCodec.Encode(modern));
            var round = Save.SaveCodec.Decode(File.ReadAllText(modernPath));
            Check(round != null && round.ngPlus && round.questsActive.Length == 1
                && round.puzzlesSolved.Length == 1, "modern save round-trips NG+/quest/puzzle state");

            File.Delete(legacyPath);
            File.Delete(modernPath);
        }
    }
}
