using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace LastStop.Tests
{
    // GameDesign 1.1 / 1.2: 50 interior enemies is a warning threshold, not game over, and enemy
    // count alone never reduces shared HP.
    public sealed class BreachWarningTests : LastStopPlayModeFixture
    {
        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator T07_EnemyCountAloneDoesNoDamage()
        {
            // Held at the doorway so only their presence is tested, independent of layout and walk speed.
            for (var count = 0; count < 10; count++) Game.SpawnInterior(stagger: 1e6f);

            yield return Frames(FramesFor(3f));

            Assert.AreEqual(100f, Game.RunState.SharedHealth);
            Assert.AreEqual(0, CueCount(LastStopAudioEvent.CoreDamaged) + CueCount(LastStopAudioEvent.PlayerDamaged));
            Assert.AreEqual(10, Game.Breaches);
        }

        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator T08_FiftyInside_IsAWarningNotGameOver()
        {
            for (var count = 0; count < 50; count++) Game.SpawnInterior();

            yield return Frames(30);

            Assert.IsTrue(Game.BreachWarningActive);
            Assert.IsFalse(Game.GameOver);
            Assert.AreEqual(100f, Game.RunState.SharedHealth);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual(1, CueCount(LastStopAudioEvent.BreachWarningOn), "the warning cue fires once");
        }

        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator T09_WarningThresholdIsExactlyFifty_AndClearsBelowIt()
        {
            Assert.AreEqual(50, PrototypeProbe.BreachWarningThreshold);
            for (var count = 0; count < 49; count++) Game.SpawnInterior(stagger: 1e6f);
            yield return Frames(1);
            Assert.IsFalse(Game.BreachWarningActive, "49 inside: no warning");

            var fiftieth = Game.SpawnInterior(stagger: 1e6f);
            yield return Frames(1);
            Assert.IsTrue(Game.BreachWarningActive, "50 inside: warning");
            Assert.AreEqual(1, CueCount(LastStopAudioEvent.BreachWarningOn));

            Object.Destroy(fiftieth.Transform.gameObject);
            yield return Frames(2);
            Assert.AreEqual(49, Game.Breaches);
            Assert.IsFalse(Game.BreachWarningActive, "back to 49: warning clears");

            Game.SpawnInterior(stagger: 1e6f);
            yield return Frames(1);
            Assert.IsTrue(Game.BreachWarningActive, "50 again: warning is on again");
            Assert.IsFalse(Game.GameOver);
        }
    }
}
