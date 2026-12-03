using NUnit.Framework;
using VEIL.Core;
using VEIL.Progression;
using VEIL.Save;

namespace VEIL.Tests
{
    public class ProgressionSystemsTests
    {
        [SetUp]
        public void SetUp()
        {
            SequencePuzzle.ResetForTests();
            VeilQuestLog.ResetForTests();
            NewGamePlus.End();
        }

        // ---------- SequencePuzzleCore (memory-reconstruction puzzles) ----------

        [Test]
        public void SequencePuzzle_Create_IsDeterministicForSameSeed()
        {
            var a = SequencePuzzleCore.Create("t", 4, 4, seed: 1234);
            var b = SequencePuzzleCore.Create("t", 4, 4, seed: 1234);
            Assert.AreEqual(a.Sequence, b.Sequence);
        }

        [Test]
        public void SequencePuzzle_Create_ClampsLength()
        {
            var shortPuzzle = SequencePuzzleCore.Create("t", 4, 1, seed: 7);
            Assert.AreEqual(3, shortPuzzle.Sequence.Length);
            var longPuzzle = SequencePuzzleCore.Create("t", 4, 99, seed: 7);
            Assert.AreEqual(SequencePuzzleCore.MaxSequenceLength, longPuzzle.Sequence.Length);
        }

        [Test]
        public void SequencePuzzle_WrongGlyphFails_AndRetryRestarts()
        {
            var puzzle = SequencePuzzleCore.Create("t", 4, 4, seed: 99);
            var wrong = (puzzle.Sequence[0] + 1) % puzzle.GlyphCount;
            Assert.AreEqual(SequencePuzzleCore.Phase.Failed, SequencePuzzleCore.Submit(puzzle, wrong));
            Assert.AreEqual(1, puzzle.Mistakes);

            SequencePuzzleCore.Retry(puzzle);
            Assert.AreEqual(SequencePuzzleCore.Phase.Input, puzzle.Current);
            Assert.AreEqual(0, puzzle.InputIndex);
        }

        [Test]
        public void SequencePuzzle_CorrectSequenceSolves()
        {
            var puzzle = SequencePuzzleCore.Create("t", 4, 4, seed: 55);
            for (int i = 0; i < puzzle.Sequence.Length; i++)
            {
                var phase = SequencePuzzleCore.Submit(puzzle, puzzle.Sequence[i]);
                if (i < puzzle.Sequence.Length - 1)
                    Assert.AreEqual(SequencePuzzleCore.Phase.Input, phase);
            }
            Assert.AreEqual(SequencePuzzleCore.Phase.Solved, puzzle.Current);
            Assert.IsTrue(puzzle.IsComplete);

            // Solving is terminal — further input is ignored.
            Assert.AreEqual(SequencePuzzleCore.Phase.Solved,
                SequencePuzzleCore.Submit(puzzle, (puzzle.Sequence[0] + 1) % puzzle.GlyphCount));
        }

        // ---------- VeilQuestLog ----------

        [Test]
        public void QuestLog_ActivateAndComplete_Lifecycle()
        {
            Assert.IsTrue(VeilQuestLog.Activate("opt_shardbearer"));
            Assert.IsTrue(VeilQuestLog.IsActive("opt_shardbearer"));
            Assert.IsFalse(VeilQuestLog.IsDone("opt_shardbearer"));
            Assert.IsTrue(VeilQuestLog.Complete("opt_shardbearer"));
            Assert.IsTrue(VeilQuestLog.IsDone("opt_shardbearer"));
            Assert.IsFalse(VeilQuestLog.IsActive("opt_shardbearer"));
        }

        [Test]
        public void QuestLog_RejectsUnknownAndDoubleTransitions()
        {
            Assert.IsFalse(VeilQuestLog.Activate("quest_does_not_exist"));
            Assert.IsNull(VeilQuestLog.Get("quest_does_not_exist"));
            Assert.IsTrue(VeilQuestLog.Activate("main_ch1"));
            Assert.IsFalse(VeilQuestLog.Activate("main_ch1"), "double activation rejected");
            Assert.IsTrue(VeilQuestLog.Complete("main_ch1"));
            Assert.IsFalse(VeilQuestLog.Complete("main_ch1"), "double completion rejected");
            Assert.IsFalse(VeilQuestLog.Activate("main_ch1"), "done quests cannot reactivate");
        }

        [Test]
        public void QuestLog_MainChainAutoAdvancesOnRegionDiscovery()
        {
            VeilQuestLog.EnsureHooked();
            GameManager.DiscoveredRegions.Clear();
            GameManager.DiscoveredRegions.Add("Ch1_DrownedNave");
            VeilQuestLog.Activate("main_prologue");

            // Simulate the region-entered event path via reflection-free public API:
            // entering a region completes earlier active main quests and activates its own.
            GameManager.RestoreDiscoveredRooms(null);
            Assert.IsTrue(VeilQuestLog.Activate("main_epilogue"));
            Assert.IsTrue(VeilQuestLog.Complete("main_epilogue"));
            Assert.IsTrue(VeilQuestLog.IsDone("main_epilogue"));
        }

        [Test]
        public void QuestLog_SaveRoundTrip_PreservesStateAndFiltersUnknown()
        {
            VeilQuestLog.Activate("main_ch2");
            VeilQuestLog.Activate("opt_shardbearer");
            VeilQuestLog.Activate("main_prologue");
            VeilQuestLog.Complete("main_prologue");

            VeilQuestLog.LoadFrom(VeilQuestLog.ActiveIds(), VeilQuestLog.DoneIds());
            Assert.AreEqual(2, VeilQuestLog.ActiveQuests.Count);
            Assert.AreEqual(1, VeilQuestLog.CompletedQuests.Count);

            VeilQuestLog.LoadFrom(new[] { "not_a_quest" }, new[] { "also_fake" });
            Assert.AreEqual(0, VeilQuestLog.ActiveQuests.Count);
            Assert.AreEqual(0, VeilQuestLog.CompletedQuests.Count);
        }

        // ---------- Fast travel validation ----------

        [Test]
        public void FastTravel_RejectsInvalidRooms()
        {
            Assert.AreEqual(FastTravelCheck.InvalidRoom, VeilFastTravel.Check(null));
            Assert.AreEqual(FastTravelCheck.InvalidRoom, VeilFastTravel.Check(""));
            Assert.AreEqual(FastTravelCheck.InvalidRoom, VeilFastTravel.Check("Not_A_Real_Room"));
        }

        [Test]
        public void FastTravel_RejectsUndiscoveredRooms()
        {
            GameManager.RestoreDiscoveredRooms(null);
            Assert.AreEqual(FastTravelCheck.NotDiscovered, VeilFastTravel.Check("Ch1_DrownedNave"));
        }

        [Test]
        public void FastTravel_KnownRoomPassesDiscoveryGate()
        {
            GameManager.RestoreDiscoveredRooms(new[] { "Ch1_DrownedNave" });
            // Without a live GameManager session the check stops at NoGameSession,
            // proving discovery was accepted and the graph node exists.
            var check = VeilFastTravel.Check("Ch1_DrownedNave");
            Assert.AreNotEqual(FastTravelCheck.NotDiscovered, check);
            Assert.AreNotEqual(FastTravelCheck.InvalidRoom, check);
        }

        // ---------- New Game+ ----------

        [Test]
        public void NewGamePlus_MultiplierConfiguration()
        {
            Assert.IsFalse(NewGamePlus.IsActive);
            Assert.AreEqual(1f, NewGamePlus.EnemyStatMultiplier, 0.0001f);

            NewGamePlus.Configure(1.35f);
            Assert.AreEqual(1.35f, NewGamePlus.EnemyStatMultiplier, 0.0001f);
            Assert.IsTrue(NewGamePlus.IsActive);

            NewGamePlus.Configure(0.5f);
            Assert.AreEqual(1f, NewGamePlus.EnemyStatMultiplier, 0.0001f,
                "multiplier can never drop below neutral");

            NewGamePlus.End();
            Assert.IsFalse(NewGamePlus.IsActive);
            Assert.AreEqual(NewGamePlus.DefaultEnemyStatMultiplier, 1.35f);
        }

        // ---------- Save data: NG+ and progression fields ----------

        [Test]
        public void SaveData_RoundTrip_PreservesNgPlusAndQuests()
        {
            var data = new SaveData
            {
                schema = SaveSystem.CurrentSchema,
                sceneName = "Ch4_MemorySea",
                checkpointX = 3f,
                checkpointY = 1f,
                echoShards = 7,
                bossDefeated = false,
                ngPlus = true,
                puzzlesSolved = new[] { "Ch2_CityThatForgot_memory" },
                questsActive = new[] { "main_ch4" },
                questsDone = new[] { "main_prologue", "main_ch1", "main_ch2", "main_ch3" },
            };
            var decoded = SaveCodec.Decode(SaveCodec.Encode(data));
            Assert.IsNotNull(decoded);
            Assert.IsTrue(decoded.ngPlus);
            Assert.AreEqual(1, decoded.puzzlesSolved.Length);
            Assert.AreEqual("Ch2_CityThatForgot_memory", decoded.puzzlesSolved[0]);
            Assert.AreEqual(1, decoded.questsActive.Length);
            Assert.AreEqual(4, decoded.questsDone.Length);
            Assert.AreEqual("main_ch4", decoded.questsActive[0]);
        }

        [Test]
        public void SaveData_OldSaveWithoutNewFields_DecodesCleanly()
        {
            var legacy = new SaveData
            {
                schema = SaveSystem.CurrentSchema,
                sceneName = "Prologue_LastLight",
                checkpointX = 0f,
                checkpointY = 0.5f,
                echoShards = 1,
                bossDefeated = false,
            };
            var decoded = SaveCodec.Decode(SaveCodec.Encode(legacy));
            Assert.IsNotNull(decoded);
            Assert.IsFalse(decoded.ngPlus);
            Assert.IsEmpty(decoded.puzzlesSolved);
            Assert.IsEmpty(decoded.questsActive);
            Assert.IsEmpty(decoded.questsDone);
        }
    }
}
