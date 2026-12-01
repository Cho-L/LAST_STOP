using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace LastStop.Tests
{
    // GameDesign 1.2: player and core share one HP pool, reduced only by actual enemy hits, once per hit;
    // HP <= 0 is defeat. Exact numbers (7 damage, 0.8 s interval, reach 0.58 / 0.70) are current values,
    // not director-approved, and are marked Tuning or CurrentBuild.
    public sealed class SharedHealthTests : LastStopPlayModeFixture
    {
        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator T10_OneActualHit_ReducesSharedHealthOnce()
        {
            AssertReach(CoreOnlyPosition, player: false, core: true);
            Game.SpawnInterior(CoreOnlyPosition);
            var samples = new List<float>();

            yield return WaitForSharedHealthDrop(samples);

            Assert.Less(Game.RunState.SharedHealth, 100f);
            Assert.AreEqual(1, HitFrames(samples, 100f).Count, "HP drops once for one hit");
            Assert.AreEqual(1, CueCount(LastStopAudioEvent.CoreDamaged), "one hit cue");
            Assert.AreEqual(0, CueCount(LastStopAudioEvent.PlayerDamaged));
        }

        [UnityTest, Category(TestCategories.Tuning)]
        public IEnumerator T10b_OneHit_DealsSevenDamage()
        {
            Game.SpawnInterior(CoreOnlyPosition);

            yield return Frames(FramesFor(PrototypeProbe.EnemyAttackInterval));

            Assert.AreEqual(100f - PrototypeProbe.SharedHitDamage, Game.RunState.SharedHealth);
        }

        [UnityTest, Category(TestCategories.Tuning)]
        public IEnumerator T11_AttackInterval_IsPointEightSecondsPlusAtMostOneFrame()
        {
            Game.SpawnInterior(CoreOnlyPosition);
            var samples = new List<float>();
            var intervalFrames = FramesFor(PrototypeProbe.EnemyAttackInterval); // 52 frames = 0.8125 s at 1/64 s

            yield return RecordHealth(intervalFrames * 5, samples);

            var hits = HitFrames(samples, 100f);
            Assert.AreEqual(5, hits.Count);
            Assert.AreEqual(100f - 5 * PrototypeProbe.SharedHitDamage, Game.RunState.SharedHealth);
            Assert.AreEqual(intervalFrames, hits[0], "first hit");
            for (var index = 1; index < hits.Count; index++)
            {
                var gapSeconds = (hits[index] - hits[index - 1]) * FrameTime;
                Assert.That(gapSeconds, Is.InRange(PrototypeProbe.EnemyAttackInterval - 1e-4f,
                    PrototypeProbe.EnemyAttackInterval + FrameTime + 1e-4f), $"gap {index}");
                Assert.AreEqual(intervalFrames, hits[index] - hits[index - 1], $"gap {index} in frames");
            }
        }

        [UnityTest, Category(TestCategories.Tuning)]
        public IEnumerator T12_NoDamageBeforeTheIntervalEnds()
        {
            Game.SpawnInterior(CoreOnlyPosition);
            var lastSafeFrame = FramesFor(PrototypeProbe.EnemyAttackInterval) - 1;

            yield return Frames(lastSafeFrame);
            Assert.AreEqual(100f, Game.RunState.SharedHealth, "no damage after 51 frames (0.797 s)");

            yield return Frames(1);
            Assert.AreEqual(100f - PrototypeProbe.SharedHitDamage, Game.RunState.SharedHealth, "hit on the next frame");
        }

        [UnityTest, Category(TestCategories.Tuning)]
        public IEnumerator T13_ChangingTarget_ResetsTheAttackTimer()
        {
            AssertReach(PlayerOnlyPosition, player: true, core: false);
            var enemy = Game.SpawnInterior(CoreOnlyPosition);
            yield return Frames(32); // 0.5 s toward the core
            Assert.AreEqual("Core", enemy.CurrentAttackTarget);

            enemy.Transform.position = PlayerOnlyPosition;
            var samples = new List<float>();
            var intervalFrames = FramesFor(PrototypeProbe.EnemyAttackInterval);
            yield return RecordHealth(intervalFrames, samples);

            Assert.AreEqual("Player", enemy.CurrentAttackTarget);
            Assert.AreEqual(new List<int> { intervalFrames }, HitFrames(samples, 100f),
                "the 0.5 s spent on the core does not carry over to the player");
            Assert.AreEqual(1, CueCount(LastStopAudioEvent.PlayerDamaged));
        }

        [UnityTest, Category(TestCategories.CurrentBuild)]
        public IEnumerator T14_PlayerHasPriorityOverTheCore_CurrentBuildReach()
        {
            // Player priority is an approved rule (InteriorTopDown 4.3), but this fixture depends on the current
            // side-view reach 0.58 / 0.70, replaced by player 0.75 / core edge 0.35 (InteriorTopDown section 8).
            // Rewrite with the new reach in the top-down PR-3; keep the priority assertion.
            // Layout A puts the player 2 wu behind the core, so stand at the core's edge (a reachable spot).
            Game.PlayerLocal = LastStopInteriorLayout.CorePosition + new Vector2(1.2f, 0f);
            AssertReach(PlayerAndCorePosition, player: true, core: true);
            var enemy = Game.SpawnInterior(PlayerAndCorePosition);

            yield return Frames(FramesFor(PrototypeProbe.EnemyAttackInterval));

            Assert.AreEqual("Player", enemy.CurrentAttackTarget);
            Assert.AreEqual(1, CueCount(LastStopAudioEvent.PlayerDamaged));
            Assert.AreEqual(0, CueCount(LastStopAudioEvent.CoreDamaged));
        }

        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator T15_TwoSimultaneousHits_BothCount()
        {
            Game.SpawnInterior(CoreOnlyPosition);
            Game.SpawnInterior(CoreOnlyPosition);
            var samples = new List<float>();

            yield return WaitForSharedHealthDrop(samples);

            // Each hit counts once: two hit cues in one frame, and the HP drop equals the damage
            // reported for both hits together (the exact per-hit value is T10b, Tuning).
            Assert.AreEqual(2, CueCount(LastStopAudioEvent.CoreDamaged), "both hits count");
            Assert.AreEqual(1, HitFrames(samples, 100f).Count, "both hits land in the same frame");
            Assert.AreEqual(100f - Game.RunState.SharedHealth, Game.HitFeedbackDamage, 1e-4f);
        }

        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator T16_SharedHealthNeverDropsBelowZero()
        {
            Game.RunState.SharedHealth = 1f; // less than any hit
            Game.SpawnInterior(CoreOnlyPosition);

            yield return WaitForSharedHealthDrop(null);

            Assert.AreEqual(0f, Game.RunState.SharedHealth);
            Assert.AreEqual(1f, Game.HitFeedbackDamage, "only the remaining 1 HP is reported as damage");
        }

        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator T17_ActualHitToZero_IsDefeat()
        {
            Game.RunState.SharedHealth = 1f; // any hit reaches 0
            Game.SpawnInterior(CoreOnlyPosition);

            yield return WaitForSharedHealthDrop(null);

            Assert.IsTrue(Game.GameOver);
            Assert.IsTrue(Game.RunState.IsGameOver);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(Game.ResultPanelActive);
            Assert.AreEqual(1, CueCount(LastStopAudioEvent.GameOver));
        }

        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator T18_NoFurtherDamageAfterDefeat()
        {
            Game.RunState.SharedHealth = 1f;
            var attacker = Game.SpawnInterior(CoreOnlyPosition);
            var outside = Game.SpawnExterior(Game.ExteriorBus.position + new Vector3(6f, 0f, 0f));
            yield return WaitForSharedHealthDrop(null);
            Assert.IsTrue(Game.GameOver);

            // Give the pool HP again so a hit would be visible, then try every damage path.
            Game.RunState.SharedHealth = 50f;
            attacker.DamageTimer = 1000f; // past any attack interval
            Game.DamageSharedHealth(attacker, false);
            var outsideHealth = outside.Health;
            Game.DamageEnemy(outside, 1f);
            Game.RunState.Experience = 1000f;
            var offered = Game.TryOfferLevelUp();
            yield return Frames(64);

            Assert.AreEqual(50f, Game.RunState.SharedHealth, "shared HP is not reduced after defeat");
            Assert.AreEqual(outsideHealth, outside.Health, "enemies take no damage after defeat");
            Assert.IsFalse(offered, "no level-up after defeat");
            Assert.AreEqual(1, CueCount(LastStopAudioEvent.CoreDamaged));
        }
    }
}
