using NUnit.Framework;
using UnityEngine;
using VEIL.Combat;

namespace VEIL.Tests
{
    public class CombatLogicTests
    {
        [Test]
        public void DamageInfo_Scale_KeepsMinimumOne()
        {
            var info = new DamageInfo(1, Vector2.zero, Vector2.zero, Team.Enemy);
            Assert.AreEqual(1, info.Scaled(0.1f).Amount);
            Assert.AreEqual(5, new DamageInfo(4, Vector2.zero, Vector2.zero, Team.Enemy).Scaled(1.25f).Amount);
        }

        [Test]
        public void DamageInfo_CarriesKnockback()
        {
            var kb = new Vector2(6f, 3f);
            var info = new DamageInfo(2, kb, Vector2.zero, Team.Enemy);
            Assert.AreEqual(kb, info.Knockback);
            Assert.AreEqual(Team.Enemy, info.SourceTeam);
        }
    }
}
