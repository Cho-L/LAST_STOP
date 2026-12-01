using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace LastStop.Tests
{
    // GameDesign 1.2 / 1.3: arrival ends the run without touching HP; R restarts after defeat or arrival.
    // Restart() is called by reflection; the R key itself is not simulated (decided 2026-12-01).
    public sealed class RunEndRestartTests : LastStopPlayModeFixture
    {
        [UnityTest, Category(TestCategories.CurrentBuild)]
        public IEnumerator T23_CurrentBuild_ArrivalAfter480sElapsed()
        {
            // Current build: arrival is a 480 s timer. The approved design makes it distance-based
            // (eight minutes at full speed). Rewrite this test with BusCapacity.md.
            Assert.AreEqual(480f, PrototypeProbe.DemoDurationSeconds);
            Game.RunElapsedSeconds = PrototypeProbe.DemoDurationSeconds - 0.01f;

            yield return Frames(1);

            Assert.IsTrue(Game.GameOver, "the run has ended");
            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual("다음 정류장 도착!", Game.ResultTitle);
        }

        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator E5_Arrival_IsNotDefeat_AndDoesNotChangeHealth()
        {
            Game.RunState.SharedHealth = 64f;
            Game.ForceArrivalOnNextFrame();

            yield return Frames(1);

            Assert.IsTrue(Game.GameOver, "the run has ended");
            Assert.IsFalse(Game.RunState.IsGameOver, "arrival is not defeat");
            Assert.AreEqual(64f, Game.RunState.SharedHealth, "arrival does not change HP");
            Assert.AreEqual(0, CueCount(LastStopAudioEvent.GameOver));
        }

        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator T24_RestartAfterDefeat_StartsAFreshRun()
        {
            Game.RunState.SharedHealth = 50f;
            Game.RunState.Level = 3;
            for (var count = 0; count < 5; count++) Game.SpawnInterior(stagger: 1e6f);
            Game.EndGameOver("test");
            Assert.AreEqual(0f, Time.timeScale);

            yield return RestartAndAssertFreshRun();
        }

        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator E3_RestartAfterArrival_StartsAFreshRun()
        {
            Game.ForceArrivalOnNextFrame();
            yield return Frames(1);
            Assert.IsTrue(Game.GameOver);
            Assert.IsFalse(Game.RunState.IsGameOver);

            yield return RestartAndAssertFreshRun();
        }

        [UnityTest, Category(TestCategories.CurrentBuild)]
        public IEnumerator T25_CurrentBuild_RestartDetails_AudioRearmAndStartingState()
        {
            OpenLevelUp();
            Game.ChooseLevelUp(1);
            Assert.AreEqual(2, Game.PeaShooterLevel);
            Game.EndGameOver("test");
            Assert.IsTrue(AudioProbe.GameOverPlayed, "the game-over cue was played");

            yield return RestartAndAssertFreshRun();

            Assert.IsFalse(AudioProbe.GameOverPlayed, "the game-over cue is re-armed");
            Assert.IsTrue(AudioProbe.LastPlayed.All(time => time == -100f), "cue cooldowns are reset");
            Assert.AreEqual(1, Game.PeaShooterLevel, "upgrades are cleared");
            Assert.IsFalse(Game.ShowingInterior, "a new run starts in the exterior view");
            Assert.AreEqual(3, Game.ExteriorEnemies.Count, "a new run starts with three exterior enemies");
        }

        private IEnumerator RestartAndAssertFreshRun()
        {
            var previous = Game.Instance;
            Game.Restart();
            yield return WaitForStartedPrototype(previous);

            Assert.AreEqual(1, Object.FindObjectsByType<LastStopPrototype>(FindObjectsSortMode.None).Length);
            Assert.AreNotSame(previous, Game.Instance);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(Game.GameOver);
            Assert.IsFalse(Game.LevelUpOpen);
            Assert.AreEqual(Game.RunState.SharedMaxHealth, Game.RunState.SharedHealth, "shared HP is full");
            Assert.AreEqual(LastStopContentCatalog.YellowBus.MaxHealth, Game.RunState.SharedMaxHealth);
            Assert.AreEqual(1, Game.RunState.Level);
            Assert.AreEqual(0f, Game.RunState.Experience);
            Assert.AreEqual(0, Game.InteriorEnemies.Count);
            Assert.AreEqual(LastStopInteriorLayout.PlayerStart, Game.PlayerLocal, "the player starts at the layout start again");
            Assert.AreEqual(LastStopInteriorLayout.CorePosition, (Vector2)Game.InteriorCore.localPosition);
            Assert.IsFalse(Game.AttackNeedsRelease, "no attack lock carries over into a new run");
        }
    }
}
