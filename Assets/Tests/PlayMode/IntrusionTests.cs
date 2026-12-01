using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace LastStop.Tests
{
    // GameDesign 1.1 (one-for-one intrusion while capacity remains, no sealing) and 1.4 (projectiles stop
    // tracking an enemy once it enters). The current build has no capacity limit yet; these tests stay
    // below 60 interior enemies so they still hold once capacity 60 is implemented.
    public sealed class IntrusionTests : LastStopPlayModeFixture
    {
        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator T03_T04_TouchingEnemyEntersOneForOne_AsSameEnemyWithHealthKept()
        {
            var bus = Game.ExteriorBus.position;
            var control = Game.SpawnExterior(bus + new Vector3(-8f, 3f, 0f));
            var target = Game.SpawnExterior(bus + new Vector3(1f, 0f, 0f));
            target.Health = 2f;

            yield return Frames(1);

            Assert.AreEqual(1, Game.ExteriorEnemies.Count, "exterior count drops by exactly one");
            Assert.AreEqual(1, Game.InteriorEnemies.Count, "interior count rises by exactly one");
            Assert.IsTrue(ReferenceEquals(control.Raw, Game.ExteriorEnemies[0]), "the other exterior enemy stays outside");
            Assert.IsTrue(ReferenceEquals(target.Raw, Game.InteriorEnemies[0]), "the same enemy instance moves inside");
            Assert.IsTrue(target.IsInside);
            Assert.AreEqual(2f, target.Health, "health is kept on entry");
            Assert.AreSame(Game.InteriorRoot, target.Transform.parent);
            Assert.AreEqual(100f, Game.RunState.SharedHealth, "entering does not damage shared HP");
        }

        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator T05_SeveralEnemiesTouchingInOneFrame_EachEnterOneForOne()
        {
            var bus = Game.ExteriorBus.position;
            var control = Game.SpawnExterior(bus + new Vector3(8f, 3f, 0f));
            Game.SpawnExterior(bus);
            Game.SpawnExterior(bus + new Vector3(0.5f, 0.2f, 0f));
            Game.SpawnExterior(bus + new Vector3(-0.5f, -0.2f, 0f));

            yield return Frames(1);

            Assert.AreEqual(1, Game.ExteriorEnemies.Count);
            Assert.AreEqual(3, Game.InteriorEnemies.Count);
            Assert.IsTrue(ReferenceEquals(control.Raw, Game.ExteriorEnemies[0]));
        }

        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator E2_IntrusionContinuesPastTheFiftyEnemyWarning()
        {
            for (var count = 0; count < 50; count++)
                Game.SpawnInterior(stagger: 1e6f); // frozen at the doorway, still counted
            var entering = Game.SpawnExterior(Game.ExteriorBus.position);

            yield return Frames(1);

            Assert.AreEqual(51, Game.InteriorEnemies.Count, "no sealing: the 51st enemy still enters");
            Assert.IsTrue(entering.IsInside);
            Assert.IsTrue(Game.BreachWarningActive);
            Assert.IsFalse(Game.GameOver, "50+ inside is a warning, not game over");
            Assert.AreEqual(100f, Game.RunState.SharedHealth);
        }

        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator T06_ProjectileStopsTrackingAnEnemyThatEntersTheBus()
        {
            var enemy = Game.SpawnExterior(Game.ExteriorBus.position + new Vector3(6f, 0f, 0f));
            enemy.Health = 3f;
            Game.ExteriorAttackTimer = PrototypeProbe.ExteriorAttackInterval; // fires on the next frame

            yield return Frames(1);
            Game.ExteriorAttackTimer = DisabledTimer;
            Assert.AreEqual(1, Projectiles(), "the bus fired one projectile at the enemy");

            Game.TransferInside(enemy);
            for (var frame = 0; frame < 3 && Projectiles() > 0; frame++) yield return null;
            Assert.AreEqual(0, Projectiles(), "the projectile is removed once its target is inside");

            yield return Frames(40);
            Assert.AreEqual(3f, enemy.Health, "the removed projectile never damages the enemy");
        }

        private static int Projectiles() =>
            Object.FindObjectsByType<LastStopProjectileVisual>(FindObjectsSortMode.None).Count(projectile => projectile != null);
    }
}
