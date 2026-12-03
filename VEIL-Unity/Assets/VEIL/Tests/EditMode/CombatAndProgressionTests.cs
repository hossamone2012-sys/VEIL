using NUnit.Framework;
using UnityEngine;
using VEIL.Combat;
using VEIL.Core;
using VEIL.Player;
using VEIL.Save;

namespace VEIL.Tests
{
    public class CombatAndProgressionTests
    {
        // ---------- DamageInfo / damage types ----------

        [Test]
        public void DamageInfo_DefaultTypeIsPhysical()
        {
            var info = new DamageInfo(2, Vector2.zero, Vector2.zero, Team.Player);
            Assert.AreEqual(DamageType.Physical, info.Type);
        }

        [Test]
        public void DamageInfo_WithTypePreservesAllFields()
        {
            var info = new DamageInfo(3, new Vector2(4, 2), new Vector2(1, 1), Team.Enemy, 42, DamageType.Echo);
            var retyped = info.WithType(DamageType.Light);
            Assert.AreEqual(DamageType.Light, retyped.Type);
            Assert.AreEqual(3, retyped.Amount);
            Assert.AreEqual(42, retyped.SourceId);
            Assert.AreEqual(Team.Enemy, retyped.SourceTeam);
        }

        [Test]
        public void DamageInfo_ScaledNeverDropsBelowOne()
        {
            var info = new DamageInfo(1, Vector2.zero, Vector2.zero, Team.Player);
            Assert.AreEqual(1, info.Scaled(0.1f).Amount);
            Assert.AreEqual(3, info.Scaled(2.9f).Amount);
        }

        // ---------- Health type multipliers ----------

        [Test]
        public void Health_TypeMultiplierChangesEffectiveDamage()
        {
            var go = new GameObject("HealthProbe");
            var health = go.AddComponent<Health>();
            health.SetMaxHealth(10);
            health.RestoreFull();
            health.SetTeam(Team.Neutral);
            health.SetTypeMultiplier(DamageType.Echo, 2f);

            var attacker = new DamageInfo(1, Vector2.zero, Vector2.zero, Team.Player, 0, DamageType.Echo);
            health.ApplyDamage(attacker);
            Assert.AreEqual(8, health.Current);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void Health_CustomModifierRunsBeforeTypeMultiplier()
        {
            var go = new GameObject("HealthProbe2");
            var health = go.AddComponent<Health>();
            health.SetMaxHealth(10);
            health.RestoreFull();
            health.SetTeam(Team.Neutral);
            health.SetDamageModifier(info => info.Scaled(2f));
            health.SetTypeMultiplier(DamageType.Light, 2f);

            var info = new DamageInfo(1, Vector2.zero, Vector2.zero, Team.Player, 0, DamageType.Light);
            health.ApplyDamage(info);
            Assert.AreEqual(6, health.Current);
            Object.DestroyImmediate(go);
        }

        // ---------- PlayerEnergy ----------

        [Test]
        public void Energy_TrySpendRejectsWhenShort()
        {
            var go = new GameObject("EnergyProbe");
            var energy = go.AddComponent<PlayerEnergy>();
            energy.Regen(4f); // EditMode does not run Awake; fill the pool first
            Assert.AreEqual(energy.Max, energy.Current, 0.001f);
            Assert.IsTrue(energy.TrySpend(50f));
            Assert.IsFalse(energy.TrySpend(60f));
            Assert.GreaterOrEqual(energy.Current, 0f);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void Energy_RegenNeverExceedsMax()
        {
            var go = new GameObject("EnergyProbe2");
            var energy = go.AddComponent<PlayerEnergy>();
            energy.Regen(3600f);
            Assert.AreEqual(energy.Max, energy.Current, 0.001f);
            Object.DestroyImmediate(go);
        }

        // ---------- VeilJournal ----------

        [Test]
        public void Journal_RecordDeduplicatesByIdAndText()
        {
            VeilJournal.Clear();
            Assert.IsTrue(VeilJournal.Record("k1", "text one"));
            Assert.IsFalse(VeilJournal.Record("k1", "text one"));
            Assert.AreEqual(1, VeilJournal.All.Count);
            Assert.IsTrue(VeilJournal.Record("k2", "text two"));
            Assert.AreEqual(2, VeilJournal.All.Count);
        }

        [Test]
        public void Journal_SaveAndRestoreRoundTrip()
        {
            VeilJournal.Clear();
            VeilJournal.Record("a", "alpha");
            VeilJournal.Record("b", "beta");
            var saved = VeilJournal.ToSaveArray();

            VeilJournal.Clear();
            Assert.AreEqual(0, VeilJournal.All.Count);
            VeilJournal.LoadFrom(saved);
            Assert.AreEqual(2, VeilJournal.All.Count);
            Assert.IsTrue(VeilJournal.All[0].EndsWith("alpha"));
        }

        [Test]
        public void Journal_RejectsEmptyEntries()
        {
            VeilJournal.Clear();
            Assert.IsFalse(VeilJournal.Record(null, "text"));
            Assert.IsFalse(VeilJournal.Record("id", null));
            Assert.IsFalse(VeilJournal.Record("", "text"));
            Assert.AreEqual(0, VeilJournal.All.Count);
        }

        // ---------- Save slots ----------

        [Test]
        public void SaveSlots_SlotZeroKeepsLegacyFileName()
        {
            Assert.AreEqual("veil_save.json", SaveSystem.SlotFileName(0));
            Assert.AreEqual("veil_save_slot1.json", SaveSystem.SlotFileName(1));
            Assert.AreEqual("veil_save_slot2.json", SaveSystem.SlotFileName(2));
        }

        [Test]
        public void SaveSlots_SummaryOfEmptySlotReportsNoSave()
        {
            var summary = SaveSystem.ReadSlotSummary(2);
            Assert.IsFalse(summary.HasSave);
            Assert.AreEqual(2, summary.Slot);
        }

        [Test]
        public void SaveSlots_RoundTripThroughSlotFile()
        {
            var system = SaveSystem.CreateForSlot(2);
            var data = new SaveData
            {
                schema = SaveSystem.CurrentSchema,
                sceneName = "Ch1_DrownedNave",
                checkpointX = 3f,
                checkpointY = 4f,
                echoShards = 2,
                savedAtUnix = 123456L,
            };
            Assert.IsTrue(system.Save(data));
            var summary = SaveSystem.ReadSlotSummary(2);
            Assert.IsTrue(summary.HasSave);
            Assert.AreEqual("Ch1_DrownedNave", summary.SceneName);
            Assert.AreEqual(2, summary.EchoShards);
            system.Delete();
            Assert.IsFalse(SaveSystem.ReadSlotSummary(2).HasSave);
        }
    }
}
