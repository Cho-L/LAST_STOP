using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace LastStop.Tests
{
    // GameDesign 1.5 (director-approved 2026-11-30): the rapid-fire card "콩알 연발포" raises fire rate
    // instead of damage; each pick adds +50% of the base rate (1.0 -> 1.5 -> 2.0).
    public sealed class RapidFireTests : LastStopPlayModeFixture
    {
        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator T28a_EachPickAddsHalfTheBaseFireRate_AndKeepsDamage()
        {
            Assert.AreEqual(0.5f, PrototypeProbe.RapidFireSpeedStep);
            var baseDamage = Game.ExteriorDamage;
            OpenLevelUp();
            Assert.AreEqual("콩알 연발포", Game.LevelUpChoiceLabel(0));
            Assert.AreEqual("외부 자동 공격 속도 +50%", Game.LevelUpChoiceDetail(0));

            Game.ChooseLevelUp(1);
            yield return Frames(1);
            Assert.AreEqual(1.5f, Game.AttackSpeedMultiplier);
            Assert.AreEqual(2, Game.PeaShooterLevel);
            Assert.AreEqual(baseDamage, Game.ExteriorDamage, "damage is unchanged");
            StringAssert.Contains("콩알포 Lv 2", Game.LoadoutText);

            OpenLevelUp();
            Game.ChooseLevelUp(1);
            yield return Frames(1);
            Assert.AreEqual(2f, Game.AttackSpeedMultiplier);
            Assert.AreEqual(3, Game.PeaShooterLevel);
            Assert.AreEqual(baseDamage, Game.ExteriorDamage);
            StringAssert.Contains("콩알포 Lv 3", Game.LoadoutText);
        }

        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator T28b_FireInterval_ShortensWithEachPick()
        {
            var target = Game.SpawnExterior(Game.ExteriorBus.position + new Vector3(19f, 0f, 0f));
            target.Health = 1000f;

            foreach (var expectedMultiplier in new[] { 1f, 1.5f, 2f })
            {
                if (expectedMultiplier > 1f)
                {
                    OpenLevelUp();
                    Game.ChooseLevelUp(1);
                }

                Assert.AreEqual(expectedMultiplier, Game.AttackSpeedMultiplier);
                var interval = PrototypeProbe.ExteriorAttackInterval / expectedMultiplier;
                var expectedFrames = FramesFor(interval); // 36, 24, 18 frames at 1/64 s
                var shots = new List<int>();
                Game.ExteriorAttackTimer = 0f;
                var previousTimer = 0f;
                var previousHealth = target.Health;
                for (var frame = 1; frame <= expectedFrames * 3; frame++)
                {
                    yield return null;
                    if (Game.ExteriorAttackTimer < previousTimer) shots.Add(frame);
                    previousTimer = Game.ExteriorAttackTimer;
                    var lost = previousHealth - target.Health;
                    if (lost != 0f && lost != Game.ExteriorDamage)
                        Assert.Fail($"each projectile deals {Game.ExteriorDamage}, but the target lost {lost}");
                    previousHealth = target.Health;
                }

                Assert.AreEqual(3, shots.Count, $"multiplier {expectedMultiplier}: three shots");
                for (var index = 0; index < shots.Count; index++)
                {
                    var gap = shots[index] - (index == 0 ? 0 : shots[index - 1]);
                    Assert.That(gap * FrameTime, Is.InRange(interval - 1e-4f, interval + FrameTime + 1e-4f),
                        $"multiplier {expectedMultiplier}: gap {index}");
                    Assert.AreEqual(expectedFrames, gap, $"multiplier {expectedMultiplier}: gap {index} in frames");
                }
            }

            Assert.Less(target.Health, 1000f, "projectiles reached the target");
            Assert.IsFalse(target.IsInside, "the far target never reached the bus");
        }

        [UnityTest, Category(TestCategories.CurrentBuild)]
        public IEnumerator T28c_WithBubbleLauncher_CardOneOffersPiercing_AndKeepsFireRate()
        {
            OpenLevelUp();
            Game.ChooseLevelUp(2);
            Assert.IsTrue(Game.BubbleLauncherUnlocked);

            OpenLevelUp();
            Assert.AreEqual("관통 탄환", Game.LevelUpChoiceLabel(0));
            Game.ChooseLevelUp(1);
            yield return Frames(1);

            Assert.IsTrue(Game.ExteriorPiercingUnlocked);
            Assert.AreEqual(1f, Game.AttackSpeedMultiplier);
            Assert.AreEqual(1, Game.PeaShooterLevel);

            OpenLevelUp();
            Assert.AreEqual("콩알 연발포", Game.LevelUpChoiceLabel(0), "after piercing, card 1 is rapid-fire again");
        }
    }
}
