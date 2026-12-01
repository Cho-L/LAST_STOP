using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LastStop.Tests
{
    /// <summary>
    /// Base fixture for the PlayMode rule baseline tests (Docs/Sprint1/Development.md 3.2).
    /// Loads the real game scene, then removes every source of randomness: the three starting
    /// enemies, timed spawns, the mid-run wave and the bus auto-fire. Frame time is fixed at
    /// 1/64 s, which floats represent exactly, so frame counts are deterministic.
    /// Tests never simulate keyboard input; private game methods are called through PrototypeProbe.
    /// </summary>
    public abstract class LastStopPlayModeFixture
    {
        protected const string GameScene = "SampleScene";
        protected const float FrameTime = 1f / 64f;

        // Large enough that no timer reaches its threshold during a test, small enough that a
        // 1/64 s step still changes the float (at -1e9 the step would be lost to rounding).
        protected const float DisabledTimer = -10000f;

        protected PrototypeProbe Game { get; private set; }
        protected readonly List<LastStopAudioEvent> Cues = new();

        [UnitySetUp]
        public IEnumerator SetUpGame()
        {
            Time.timeScale = 1f;
            Time.captureDeltaTime = FrameTime;
            Cues.Clear();
            yield return SceneManager.LoadSceneAsync(GameScene, LoadSceneMode.Single);
            yield return WaitForStartedPrototype(null);
            Neutralize();
            LastStopAudio.CueRequested += RecordCue;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDownGame()
        {
            LastStopAudio.CueRequested -= RecordCue;
            ResetGlobalTime();
            // Projectiles live under the world roots, not the prototype; remove them so none land after the test.
            foreach (var projectile in UnityEngine.Object.FindObjectsByType<LastStopProjectileVisual>(FindObjectsSortMode.None))
                UnityEngine.Object.DestroyImmediate(projectile.gameObject);
            foreach (var prototype in UnityEngine.Object.FindObjectsByType<LastStopPrototype>(FindObjectsSortMode.None))
                UnityEngine.Object.Destroy(prototype.gameObject);
            yield return null;
        }

        // Runs even when a UnitySetUp threw, so time settings never leak into later fixtures.
        [OneTimeTearDown]
        public void ResetGlobalTimeAfterFixture() => ResetGlobalTime();

        private static void ResetGlobalTime()
        {
            Time.timeScale = 1f;
            Time.captureDeltaTime = 0f;
        }

        private void RecordCue(LastStopAudioEvent cue) => Cues.Add(cue);

        protected int CueCount(LastStopAudioEvent cue) => Cues.Count(recorded => recorded == cue);

        /// <summary>Waits until a prototype other than <paramref name="previous"/> exists and its Start() has run.</summary>
        protected IEnumerator WaitForStartedPrototype(LastStopPrototype previous)
        {
            for (var frame = 0; frame < 30; frame++)
            {
                var prototypes = UnityEngine.Object.FindObjectsByType<LastStopPrototype>(FindObjectsSortMode.None);
                var candidate = prototypes.FirstOrDefault(prototype => prototype != previous);
                if (candidate != null)
                {
                    var probe = new PrototypeProbe(candidate);
                    if (probe.IsStarted)
                    {
                        Game = probe;
                        yield break;
                    }
                }

                yield return null;
            }

            Assert.Fail("LastStopPrototype did not start within 30 frames");
        }

        private void Neutralize()
        {
            foreach (var list in new[] { Game.ExteriorEnemies, Game.InteriorEnemies })
            {
                foreach (var raw in list)
                {
                    var enemy = new EnemyProbe(raw);
                    if (enemy.Transform != null) UnityEngine.Object.DestroyImmediate(enemy.Transform.gameObject);
                }

                list.Clear();
            }

            foreach (var projectile in UnityEngine.Object.FindObjectsByType<LastStopProjectileVisual>(FindObjectsSortMode.None))
                UnityEngine.Object.DestroyImmediate(projectile.gameObject);

            Game.ExteriorSpawnTimer = DisabledTimer;
            Game.ExteriorAttackTimer = DisabledTimer;
            // The mid-run wave only fires between 150 s and 330 s of run time, which no test reaches.
            Assert.AreEqual(0f, Game.RunState.Experience, "a fresh run should start with no experience");
            Assert.AreEqual(100f, Game.RunState.SharedHealth);
            Assert.IsFalse(Game.ShowingInterior, "a fresh run should start in the exterior view");
        }

        /// <summary>Advances <paramref name="frames"/> frames; each yield lets every Update run once.</summary>
        protected static IEnumerator Frames(int frames)
        {
            for (var frame = 0; frame < frames; frame++) yield return null;
        }

        /// <summary>Advances frames and records the shared HP after each one (index 0 = after the first frame).</summary>
        protected IEnumerator RecordHealth(int frames, List<float> samples)
        {
            for (var frame = 0; frame < frames; frame++)
            {
                yield return null;
                samples.Add(Game.RunState.SharedHealth);
            }
        }

        /// <summary>
        /// For Rule tests: advances frames until shared HP drops, independent of the (tunable) attack
        /// interval. Fails after <paramref name="maxSeconds"/>. Records HP after each frame.
        /// </summary>
        protected IEnumerator WaitForSharedHealthDrop(List<float> samples, float maxSeconds = 10f)
        {
            var start = Game.RunState.SharedHealth;
            var maxFrames = FramesFor(maxSeconds);
            for (var frame = 0; frame < maxFrames; frame++)
            {
                yield return null;
                samples?.Add(Game.RunState.SharedHealth);
                if (Game.RunState.SharedHealth < start) yield break;
            }

            Assert.Fail($"shared HP did not drop within {maxSeconds} s");
        }

        /// <summary>Fills experience to exactly the requirement and opens the level-up through the game's own check.</summary>
        protected void OpenLevelUp()
        {
            Game.RunState.Experience = Game.RunState.ExperienceToNextLevel;
            Assert.IsTrue(Game.TryOfferLevelUp(), "level-up should open");
            Assert.IsTrue(Game.LevelUpOpen);
        }

        // Interior positions relative to the core and the player (world space; the interior sits at x = +100).
        protected Vector3 CoreOnlyPosition => Game.InteriorCore.position + new Vector3(-0.3f, 0f, 0f);
        protected Vector3 PlayerOnlyPosition => Game.InteriorPlayer.position + new Vector3(-0.3f, 0f, 0f);
        protected Vector3 PlayerAndCorePosition => Game.InteriorPlayer.position + new Vector3(-0.5f, 0.05f, 0f);

        protected void AssertReach(Vector3 position, bool player, bool core)
        {
            Assert.AreEqual(player, Vector2.Distance(position, Game.InteriorPlayer.position) <= PrototypeProbe.PlayerReach,
                "fixture position: player reach");
            Assert.AreEqual(core, Vector2.Distance(position, Game.InteriorCore.position) <= PrototypeProbe.CoreReach,
                "fixture position: core reach");
        }

        /// <summary>Frames after which shared HP dropped, 1-based.</summary>
        protected static List<int> HitFrames(IReadOnlyList<float> samples, float startHealth)
        {
            var frames = new List<int>();
            var previous = startHealth;
            for (var index = 0; index < samples.Count; index++)
            {
                if (samples[index] < previous) frames.Add(index + 1);
                previous = samples[index];
            }

            return frames;
        }

        protected static int FramesFor(float seconds) => Mathf.CeilToInt(seconds / FrameTime - 1e-4f);
    }
}
