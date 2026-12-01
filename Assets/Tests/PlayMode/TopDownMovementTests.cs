using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace LastStop.Tests
{
    // Top-down PR-2 (Docs/Specs/InteriorTopDown.md 3.2-3.4, 6.6 N1-N6). Approved 2026-11-30: layout A, aim assist C,
    // bat arcs 120 / 120 / 180 degrees with ranges 1.35 / 1.55 / 2.0, first-strike knockback 0.15.
    // Adopted 2026-12-01: body radii and core footprint from the spec, nearest-first sweep, straight-line enemy
    // approach, Space release after a level-up. Input is passed to StepInteriorPlayer; no keyboard is simulated.
    // Enemies are placed and attacked within one frame so the interior simulation does not move them first.
    public sealed class TopDownMovementTests : LastStopPlayModeFixture
    {
        private const float AttackStep = 0.2f; // longer than the 0.18 s attack interval

        private Vector3 World(Vector2 local) => Game.InteriorRoot.TransformPoint(local);
        private Vector2 Local(EnemyProbe enemy) => enemy.Transform.localPosition;
        private Vector2 Start => LastStopInteriorLayout.PlayerStart;

        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator N1_DiagonalMovesAsFastAsStraight_AndFacesEightWays()
        {
            Game.PlayerLocal = Start;
            Game.StepInteriorPlayer(Vector2.right, false, AttackStep);
            var straight = (Game.PlayerLocal - Start).magnitude;

            Game.PlayerLocal = Start;
            Game.StepInteriorPlayer(new Vector2(1f, 1f).normalized, false, AttackStep);
            var diagonal = (Game.PlayerLocal - Start).magnitude;

            Assert.Greater(straight, 0f);
            Assert.AreEqual(straight, diagonal, 1e-4f, "diagonal speed equals straight speed");
            AssertFacing(new Vector2(1f, 1f).normalized, "up-right");

            Game.StepInteriorPlayer(new Vector2(1f, 0.2f).normalized, false, 0f);
            AssertFacing(Vector2.right, "a mostly-right input faces right");
            Game.StepInteriorPlayer(new Vector2(0.6f, 0.8f), false, 0f);
            AssertFacing(new Vector2(1f, 1f).normalized, "53 degrees snaps to up-right");
            Game.StepInteriorPlayer(Vector2.zero, false, 0f);
            AssertFacing(new Vector2(1f, 1f).normalized, "no input keeps the last facing");
            yield return null;
        }

        [UnityTest, Category(TestCategories.Tuning)]
        public IEnumerator N2_PlayerStaysInTheAisle_AndOutOfTheCore()
        {
            // Spec values (InteriorTopDown 2.2): feet x [-8.15, 6.15], y [-1.4, 1.4]; core footprint 0.85 x 0.45 + radius 0.35.
            Game.PlayerLocal = Start;
            Game.StepInteriorPlayer(Vector2.right, false, 3f);
            Assert.AreEqual(6.15f, Game.PlayerLocal.x, 1e-4f);
            Game.StepInteriorPlayer(Vector2.up, false, 3f);
            Assert.AreEqual(1.4f, Game.PlayerLocal.y, 1e-4f);
            Game.StepInteriorPlayer(Vector2.down, false, 3f);
            Assert.AreEqual(-1.4f, Game.PlayerLocal.y, 1e-4f);

            Game.PlayerLocal = Start;
            for (var step = 0; step < 128; step++)
            {
                Game.StepInteriorPlayer(Vector2.left, false, FrameTime);
                var offset = Game.PlayerLocal - LastStopInteriorLayout.CorePosition;
                var inside = Mathf.Pow(offset.x / 1.2f, 2f) + Mathf.Pow(offset.y / 0.8f, 2f);
                Assert.GreaterOrEqual(inside, 1f - 1e-4f, $"step {step}: the player stays out of the core footprint");
            }

            Assert.AreEqual(3.2f, Game.PlayerLocal.x, 1e-3f, "walking straight at the core stops at its edge");

            Game.PlayerLocal = new Vector2(Start.x, 1.2f);
            for (var step = 0; step < 192; step++) Game.StepInteriorPlayer(Vector2.left, false, FrameTime);
            Assert.AreEqual(-8.15f, Game.PlayerLocal.x, 1e-4f, "the player can walk past the core above it");
            Assert.AreEqual(1.2f, Game.PlayerLocal.y, 1e-4f);
            yield return null;
        }

        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator PlayerCannotPassThroughTheCoreOnALongFrame()
        {
            // A 0.3 s hitch frame used to carry the player across the core in one step (review finding).
            var core = LastStopInteriorLayout.CorePosition;
            Game.PlayerLocal = core + new Vector2(-1.25f, 0f);
            Game.StepInteriorPlayer(Vector2.right, false, 0.3f);
            Assert.Less(Game.PlayerLocal.x, core.x, "moving right stops on the near side of the core");

            Game.PlayerLocal = core + new Vector2(0f, -0.85f);
            Game.StepInteriorPlayer(Vector2.up, false, 0.3f);
            Assert.Less(Game.PlayerLocal.y, core.y, "moving up stops below the core");
            yield return null;
        }

        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator N3_FirstStrikeHitsA120DegreeArc_AndKnocksBack()
        {
            Game.PlayerLocal = Start;
            Game.InteriorFacing = Vector2.right;
            var ahead = Game.SpawnInterior(World(Start + new Vector2(1f, 0f)));
            var side = Game.SpawnInterior(World(Start + new Vector2(0f, 1f)));
            var aheadHealth = ahead.Health;
            var sideHealth = side.Health;

            Game.StepInteriorPlayer(Vector2.zero, true, AttackStep);

            Assert.AreEqual(aheadHealth - LastStopInteriorLayout.StrikeDamage, ahead.Health, "0 degrees: hit");
            Assert.AreEqual(sideHealth, side.Health, "90 degrees: outside the 120 degree arc");
            Assert.AreEqual(Start.x + 1f + LastStopInteriorLayout.StrikeOneKnockback, Local(ahead).x, 1e-4f, "first-strike knockback (approved 0.15)");
            AssertFacing(Vector2.right, "no aim assist when the arc has a target");
            yield return null;
        }

        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator N3b_FirstStrikeHitsAt45Degrees()
        {
            Game.PlayerLocal = Start;
            Game.InteriorFacing = Vector2.right;
            var diagonal = Game.SpawnInterior(World(Start + new Vector2(0.7f, 0.7f)));
            var health = diagonal.Health;

            Game.StepInteriorPlayer(Vector2.zero, true, AttackStep);

            Assert.AreEqual(health - LastStopInteriorLayout.StrikeDamage, diagonal.Health);
            AssertFacing(Vector2.right);
            yield return null;
        }

        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator N4_ThirdStrikeHitsTheNearestThreeInA180DegreeArc()
        {
            Game.PlayerLocal = Start;
            Game.InteriorFacing = Vector2.right;
            // All beyond the 1.55 second-strike range and within the 2.0 sweep range, at most 45 degrees off.
            // Spawned farthest first, so taking the first three in list order would pick the wrong ones.
            var farthest = Game.SpawnInterior(World(Start + Polar(1.95f, 45f)));
            var third = Game.SpawnInterior(World(Start + Polar(1.9f, -30f)));
            var second = Game.SpawnInterior(World(Start + Polar(1.8f, 30f)));
            var nearest = Game.SpawnInterior(World(Start + new Vector2(1.7f, 0f)));
            var start = nearest.Health;

            Game.StepInteriorPlayer(Vector2.zero, true, AttackStep); // strike 1: nothing in range
            Game.StepInteriorPlayer(Vector2.zero, true, AttackStep); // strike 2: nothing in range
            Assert.AreEqual(start, nearest.Health, "strikes 1 and 2 do not reach 1.7");
            Game.StepInteriorPlayer(Vector2.zero, true, AttackStep); // strike 3: sweep

            Assert.AreEqual(start - LastStopInteriorLayout.SweepDamage, nearest.Health);
            Assert.AreEqual(start - LastStopInteriorLayout.SweepDamage, second.Health);
            Assert.AreEqual(start - LastStopInteriorLayout.SweepDamage, third.Health);
            Assert.AreEqual(start, farthest.Health, "only the nearest three are hit");
            yield return null;
        }

        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator N5_AimAssistTurnsToAnEnemyOutsideAnEmptyArc()
        {
            Game.PlayerLocal = Start;
            Game.InteriorFacing = Vector2.right;
            var below = Game.SpawnInterior(World(Start + new Vector2(0f, -1f)));
            var health = below.Health;

            Game.StepInteriorPlayer(Vector2.zero, true, AttackStep);

            AssertFacing(Vector2.down, "snapped to the enemy's 8-way direction");
            Assert.AreEqual(health - LastStopInteriorLayout.StrikeDamage, below.Health);
            yield return null;
        }

        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator N6_KnockbackKeepsEnemiesInsideTheAisle()
        {
            var playerAt = new Vector2(-7.5f, 0f);
            Game.PlayerLocal = playerAt;
            Game.InteriorFacing = Vector2.left;
            var enemy = Game.SpawnInterior(World(playerAt + new Vector2(-0.5f, 0f)), stagger: 0.5f); // doorway counter: 1.15

            Game.StepInteriorPlayer(Vector2.zero, true, AttackStep);

            var area = LastStopInteriorLayout.EnemyArea;
            Assert.GreaterOrEqual(Local(enemy).x, area.xMin - 1e-4f, "not pushed through the door wall");
            Assert.That(Local(enemy).y, Is.InRange(area.yMin - 1e-4f, area.yMax + 1e-4f));
            Assert.IsTrue(enemy.IsInside);
            Assert.Contains(enemy.Raw, Game.InteriorEnemies);
            Assert.AreEqual(0, Game.ExteriorEnemies.Count, "knockback never sends an enemy back outside");
            yield return null;
        }

        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator SpaceMustBeReleasedAfterALevelUp()
        {
            Game.PlayerLocal = Start;
            Game.InteriorFacing = Vector2.right;
            var enemy = Game.SpawnInterior(World(Start + new Vector2(1f, 0f)));
            var health = enemy.Health;
            OpenLevelUp();
            Game.ChooseLevelUp(3);
            Assert.IsTrue(Game.AttackNeedsRelease);

            Game.StepInteriorPlayer(Vector2.zero, true, AttackStep);
            Assert.AreEqual(health, enemy.Health, "Space still held from the level-up does not swing");

            Game.StepInteriorPlayer(Vector2.zero, false, 0f);
            Assert.IsFalse(Game.AttackNeedsRelease);
            Game.StepInteriorPlayer(Vector2.zero, true, AttackStep);
            Assert.Less(enemy.Health, health, "after releasing Space, the next press swings");
            yield return null;
        }

        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator SpaceReleaseCountsInTheExteriorView()
        {
            // Codex review on PR #18: releasing Space outside must clear the lock too.
            // Batchmode has no key presses, so Space reads as released on the next frame.
            Assert.IsFalse(Game.ShowingInterior);
            OpenLevelUp();
            Game.ChooseLevelUp(3);
            Assert.IsTrue(Game.AttackNeedsRelease);

            yield return Frames(1);

            Assert.IsFalse(Game.ShowingInterior);
            Assert.IsFalse(Game.AttackNeedsRelease, "the release seen in the exterior view unlocks the next interior swing");
        }

        [UnityTest, Category(TestCategories.Rule)]
        public IEnumerator EnemyOffTheCentreLine_StillReachesAndAttacksTheCore()
        {
            Game.SpawnInterior(World(new Vector2(-6f, 1.3f)));

            // About 8.2 wu to walk; the 12 s limit is the spec's N10 proposal and leaves room for speed tuning.
            yield return WaitForSharedHealthDrop(null, maxSeconds: 12f);

            Assert.AreEqual(1, CueCount(LastStopAudioEvent.CoreDamaged));
        }

        private static Vector2 Polar(float distance, float degrees) =>
            new(distance * Mathf.Cos(degrees * Mathf.Deg2Rad), distance * Mathf.Sin(degrees * Mathf.Deg2Rad));

        private void AssertFacing(Vector2 expected, string message = null)
        {
            var actual = Game.InteriorFacing;
            Assert.AreEqual(expected.x, actual.x, 1e-3f, message);
            Assert.AreEqual(expected.y, actual.y, 1e-3f, message);
        }
    }
}
