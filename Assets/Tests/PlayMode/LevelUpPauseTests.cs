using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace LastStop.Tests
{
    // GameDesign 1.3: level-up pauses the whole game, including arrival progress. 1.1: the exterior
    // simulation continues while the interior is shown.
    public sealed class LevelUpPauseTests : LastStopPlayModeFixture
    {
        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator T19_LevelUpFreezesRunTimeTimersEnemiesAndHealth()
        {
            var attacker = Game.SpawnInterior(CoreOnlyPosition);
            var outside = Game.SpawnExterior(Game.ExteriorBus.position + new Vector3(6f, 0f, 0f));
            yield return Frames(29);
            // Fire one shot so a projectile is in flight when the level-up opens. Projectiles are not
            // stopped by the prototype's Update early-return, only by time itself.
            Game.ExteriorAttackTimer = PrototypeProbe.ExteriorAttackInterval;
            yield return Frames(1);
            Game.ExteriorAttackTimer = DisabledTimer;
            var projectile = Object.FindFirstObjectByType<LastStopProjectileVisual>();
            Assert.IsNotNull(projectile, "a projectile is in flight");

            OpenLevelUp();
            var progress = Game.ArrivalProgress;
            var spawnTimer = Game.ExteriorSpawnTimer;
            var fireTimer = Game.ExteriorAttackTimer;
            var attackTimer = attacker.DamageTimer;
            var health = Game.RunState.SharedHealth;
            var attackerPosition = attacker.Transform.position;
            var outsidePosition = outside.Transform.position;
            var outsideHealth = outside.Health;
            var projectilePosition = projectile.transform.position;

            yield return Frames(64);

            Assert.IsTrue(Game.LevelUpOpen);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual(progress, Game.ArrivalProgress, "arrival progress is frozen");
            Assert.IsTrue(projectile != null, "the projectile is still waiting, not resolved");
            Assert.AreEqual(projectilePosition, projectile.transform.position, "the projectile is frozen");
            Assert.AreEqual(outsideHealth, outside.Health, "the projectile does not land during the pause");
            Assert.AreEqual(spawnTimer, Game.ExteriorSpawnTimer, "spawn timer is frozen");
            Assert.AreEqual(fireTimer, Game.ExteriorAttackTimer, "bus fire timer is frozen");
            Assert.AreEqual(attackTimer, attacker.DamageTimer, "enemy attack timer is frozen");
            Assert.AreEqual(health, Game.RunState.SharedHealth);
            Assert.AreEqual(attackerPosition, attacker.Transform.position);
            Assert.AreEqual(outsidePosition, outside.Transform.position);
        }

        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator T20_EnemiesTakeNoDamageDuringLevelUp()
        {
            var outside = Game.SpawnExterior(Game.ExteriorBus.position + new Vector3(6f, 0f, 0f));
            var health = outside.Health;
            OpenLevelUp();

            Game.DamageEnemy(outside, 1f);
            yield return Frames(1);

            Assert.AreEqual(health, outside.Health);
        }

        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator T21_PickingACard_ResumesTheGame()
        {
            OpenLevelUp();
            var progress = Game.ArrivalProgress;

            Game.ChooseLevelUp(3);
            yield return Frames(1);

            Assert.IsFalse(Game.LevelUpOpen);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.Greater(Game.ArrivalProgress, progress, "arrival progress runs again");
        }

        [UnityTest, Category(TestCategories.Tuning)]
        public IEnumerator T21b_ArmorCard_AddsTwentyFiveCurrentAndMaxHealth()
        {
            OpenLevelUp();

            Game.ChooseLevelUp(3);
            yield return Frames(1);

            Assert.AreEqual(100f + PrototypeProbe.ArmorHealthBonus, Game.RunState.SharedHealth);
            Assert.AreEqual(100f + PrototypeProbe.ArmorHealthBonus, Game.RunState.SharedMaxHealth);
        }

        [UnityTest, Category(TestCategories.Tuning)]
        public IEnumerator T22_BackToBackLevelUps_StayPausedUntilTheLastPick()
        {
            Game.RunState.Experience = 24f; // 10 for level 2, then 14 for level 3
            Assert.IsTrue(Game.TryOfferLevelUp());
            Assert.AreEqual(2, Game.RunState.Level);
            Assert.AreEqual(14f, Game.RunState.ExperienceToNextLevel);

            Game.ChooseLevelUp(3);
            Assert.IsTrue(Game.LevelUpOpen, "the second level-up opens at once");
            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual(3, Game.RunState.Level);
            Assert.AreEqual(0f, Game.RunState.Experience);
            Assert.AreEqual(19f, Game.RunState.ExperienceToNextLevel);

            Game.ChooseLevelUp(3);
            yield return Frames(1);
            Assert.IsFalse(Game.LevelUpOpen);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(150f, Game.RunState.SharedHealth);
            Assert.AreEqual(150f, Game.RunState.SharedMaxHealth);
        }

        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator E1_ExteriorAndInteriorBothKeepRunning_WhileTheInteriorIsShown()
        {
            var outside = Game.SpawnExterior(Game.ExteriorBus.position + new Vector3(6f, 0f, 0f));
            Game.SpawnInterior(CoreOnlyPosition);
            var startX = outside.Transform.position.x;
            var progress = Game.ArrivalProgress;

            Game.SetView(true);
            Assert.IsTrue(Game.ShowingInterior);
            yield return Frames(FramesFor(PrototypeProbe.EnemyAttackInterval));

            Assert.Less(outside.Transform.position.x, startX, "exterior enemies keep moving");
            Assert.Greater(Game.ArrivalProgress, progress, "arrival progress keeps running");
            Assert.Less(Game.RunState.SharedHealth, 100f, "interior enemies keep attacking");
            Assert.AreEqual(1, CueCount(LastStopAudioEvent.CoreDamaged));

            Game.SetView(false);
            var health = Game.RunState.SharedHealth;
            yield return Frames(FramesFor(PrototypeProbe.EnemyAttackInterval));
            Assert.Less(Game.RunState.SharedHealth, health, "interior attacks continue while the exterior is shown");
        }
    }
}
