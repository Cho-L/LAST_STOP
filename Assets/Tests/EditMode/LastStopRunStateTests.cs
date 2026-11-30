using NUnit.Framework;

namespace LastStop.Tests
{
    // Docs/Sprint1/Development.md 3.2: T01, T02. GameDesign 1.2: shared HP <= 0 is defeat.
    public sealed class LastStopRunStateTests
    {
        [Test]
        public void T01_NewRun_StartsAtFullSharedHealth()
        {
            var state = new LastStopRunState();

            Assert.AreEqual(LastStopContentCatalog.YellowBus.MaxHealth, state.SharedHealth);
            Assert.AreEqual(LastStopContentCatalog.YellowBus.MaxHealth, state.SharedMaxHealth);
            Assert.AreEqual(100f, state.SharedMaxHealth);
            Assert.AreEqual(1, state.Level);
            Assert.AreEqual(0f, state.Experience);
            Assert.AreEqual(10f, state.ExperienceToNextLevel);
            Assert.IsFalse(state.IsGameOver);
        }

        [TestCase(0f, true)]
        [TestCase(-1f, true)]
        [TestCase(0.01f, false)]
        public void T02_IsGameOver_WhenSharedHealthAtOrBelowZero(float health, bool expected)
        {
            var state = new LastStopRunState { SharedHealth = health };

            Assert.AreEqual(expected, state.IsGameOver);
        }
    }
}
