using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace LastStop.Tests
{
    /// <summary>
    /// Reflection access to the private state of <see cref="LastStopPrototype"/>.
    /// Every private member name used by the PlayMode rule tests lives here, so a rename
    /// in the game code fails the tests with a clear message instead of a NullReferenceException.
    /// </summary>
    public sealed class PrototypeProbe
    {
        private const BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private const BindingFlags StaticFlags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        private static readonly Type PrototypeType = typeof(LastStopPrototype);
        private static readonly Type EnemyType = PrototypeType.GetNestedType("Enemy", BindingFlags.NonPublic);

        // Current game values. Director-approved: the rapid-fire step and the 50 warning threshold
        // (GameDesign 1.1, 1.5) and the 0.6 s entry stagger until difficulty levels exist (GameDesign 1.4);
        // the rest are current, tunable values
        // and may only be asserted by Tuning or CurrentBuild tests, never by Rule tests.
        // Tuning pins: literal copies on purpose, so a retune of the game value fails the Tuning tests
        // and reaches the director for approval. Do not point these at the game constants.
        public const float SharedHitDamage = 7f;
        public const float EnemyAttackInterval = 0.8f;
        public const float ArmorHealthBonus = 25f;

        // Fixture geometry: follows the game (LastStopInteriorLayout) so placement checks stay valid.
        public const float PlayerReach = LastStopInteriorLayout.EnemyPlayerReach;
        public const float CoreReach = LastStopInteriorLayout.EnemyCoreReach;

        public PrototypeProbe(LastStopPrototype instance)
        {
            Instance = instance;
        }

        public LastStopPrototype Instance { get; }

        // ---- constants ----
        public static int BreachWarningThreshold => (int)Constant("BreachWarningThreshold");
        public static float DemoDurationSeconds => (float)Constant("DemoDurationSeconds");
        public static float ExteriorAttackInterval => (float)Constant("ExteriorAttackInterval");
        public static float RapidFireSpeedStep => (float)Constant("RapidFireSpeedStep");

        // ---- state ----
        public LastStopRunState RunState => Get<LastStopRunState>("runState");
        public bool GameOver { get => Get<bool>("gameOver"); set => Set("gameOver", value); }
        public bool LevelUpOpen => Get<bool>("levelUpOpen");
        public bool BreachWarningActive => Get<bool>("breachWarningActive");
        public int Breaches => Get<int>("breaches");
        public bool ShowingInterior => Get<bool>("showingInterior");
        public float RunElapsedSeconds { get => Get<float>("runElapsedSeconds"); set => Set("runElapsedSeconds", value); }

        // Arrival seam. The current build arrives on a 480 s timer; the approved design is distance-based
        // (BusCapacity.md). Replace these two members in that PR so the Rule tests using them keep working.
        public float ArrivalProgress => RunElapsedSeconds;
        public void ForceArrivalOnNextFrame() => RunElapsedSeconds = DemoDurationSeconds - 0.01f;
        public float ExteriorAttackTimer { get => Get<float>("exteriorAttackTimer"); set => Set("exteriorAttackTimer", value); }
        public float ExteriorSpawnTimer { get => Get<float>("exteriorSpawnTimer"); set => Set("exteriorSpawnTimer", value); }
        public float AttackSpeedMultiplier => Get<float>("exteriorAttackSpeedMultiplier");
        public int PeaShooterLevel => Get<int>("peaShooterLevel");
        public float ExteriorDamage => Get<float>("exteriorDamage");
        public bool BubbleLauncherUnlocked => Get<bool>("bubbleLauncherUnlocked");
        public bool ExteriorPiercingUnlocked => Get<bool>("exteriorPiercingUnlocked");
        public float HitFeedbackDamage => Get<float>("hitFeedbackDamage");
        public bool IsStarted => Get<Transform>("exteriorBus") != null && Get<UnityEngine.UI.Text>("healthLabel") != null;

        public Transform ExteriorBus => Get<Transform>("exteriorBus");
        public Transform InteriorRoot => Get<Transform>("interiorRoot");
        public Transform InteriorPlayer => Get<Transform>("interiorPlayer");
        public Transform InteriorCore => Get<Transform>("interiorCore");
        public IList ExteriorEnemies => Get<IList>("exteriorEnemies");
        public IList InteriorEnemies => Get<IList>("interiorEnemies");

        public string LoadoutText => Get<UnityEngine.UI.Text>("loadoutLabel").text;
        public string ResultTitle => Get<UnityEngine.UI.Text>("resultTitle").text;
        public bool ResultPanelActive => Get<UnityEngine.UI.Image>("resultPanel").gameObject.activeInHierarchy;
        public string LevelUpChoiceLabel(int index) => Get<UnityEngine.UI.Text[]>("levelUpChoiceLabels")[index].text;
        public string LevelUpChoiceDetail(int index) => Get<UnityEngine.UI.Text[]>("levelUpChoiceDetails")[index].text;

        // ---- actions (private game methods) ----
        public void SpawnExteriorEnemyRaw() => Call("SpawnExteriorEnemy");
        public void SpawnInteriorEnemyRaw() => Call("SpawnInteriorEnemy");
        public bool TryOfferLevelUp() => (bool)Call("TryOfferLevelUp");
        public void ChooseLevelUp(int choice) => Call("ChooseLevelUp", choice);
        public void EndGameOver(string reason) => Call("EndGameOver", reason);
        public void Restart() => Call("Restart");
        public void SetView(bool interior) => Call("SetView", interior);
        public void RefreshHud() => Call("RefreshHud");
        public void DamageEnemy(EnemyProbe enemy, float damage) => Call("DamageEnemy", enemy.Raw, damage);
        public void DamageSharedHealth(EnemyProbe enemy, bool playerHit) => Call("DamageSharedHealth", enemy.Raw, playerHit);

        // ---- interior player (top-down) ----
        public Vector2 InteriorFacing { get => Get<Vector2>("interiorFacingDirection"); set => Set("interiorFacingDirection", value); }
        public bool AttackNeedsRelease => Get<bool>("interiorAttackNeedsRelease");
        public Vector2 PlayerLocal { get => InteriorPlayer.localPosition; set => InteriorPlayer.localPosition = value; }

        /// <summary>Runs one interior player step with the given input, bypassing the keyboard.</summary>
        public void StepInteriorPlayer(Vector2 movement, bool attackHeld, float deltaTime) =>
            Call("StepInteriorPlayer", movement, attackHeld, deltaTime);

        public void TransferInside(EnemyProbe enemy)
        {
            var index = ExteriorEnemies.IndexOf(enemy.Raw);
            Assert.GreaterOrEqual(index, 0, "enemy is not in the exterior list");
            Call("TransferEnemyInside", enemy.Raw, index);
        }

        /// <summary>Spawns an exterior enemy through the game's own spawner, then places it at a world position.</summary>
        public EnemyProbe SpawnExterior(Vector3 worldPosition)
        {
            SpawnExteriorEnemyRaw();
            var enemy = new EnemyProbe(ExteriorEnemies[ExteriorEnemies.Count - 1]);
            enemy.Transform.position = worldPosition;
            return enemy;
        }

        /// <summary>Spawns an interior enemy through the game's own spawner (doorway, no stagger), then places it.</summary>
        public EnemyProbe SpawnInterior(Vector3? worldPosition = null, float stagger = 0f)
        {
            SpawnInteriorEnemyRaw();
            var enemy = new EnemyProbe(InteriorEnemies[InteriorEnemies.Count - 1]);
            if (worldPosition.HasValue) enemy.Transform.position = worldPosition.Value;
            enemy.DoorwayStaggerTimer = stagger;
            return enemy;
        }

        // ---- reflection helpers ----
        private static FieldInfo Field(string name)
        {
            var field = PrototypeType.GetField(name, InstanceFlags);
            Assert.IsNotNull(field, $"LastStopPrototype.{name} not found - update PrototypeProbe");
            return field;
        }

        private static object Constant(string name)
        {
            var field = PrototypeType.GetField(name, StaticFlags);
            Assert.IsNotNull(field, $"LastStopPrototype.{name} not found - update PrototypeProbe");
            return field.GetRawConstantValue();
        }

        private T Get<T>(string name) => (T)Field(name).GetValue(Instance);
        private void Set(string name, object value) => Field(name).SetValue(Instance, value);

        private object Call(string name, params object[] args)
        {
            var method = PrototypeType.GetMethod(name, InstanceFlags);
            Assert.IsNotNull(method, $"LastStopPrototype.{name}() not found - update PrototypeProbe");
            try
            {
                return method.Invoke(Instance, args);
            }
            catch (TargetInvocationException exception) when (exception.InnerException != null)
            {
                throw exception.InnerException;
            }
        }

        public static Type EnemyClrType
        {
            get
            {
                Assert.IsNotNull(EnemyType, "LastStopPrototype.Enemy not found - update PrototypeProbe");
                return EnemyType;
            }
        }
    }

    /// <summary>Wraps one private LastStopPrototype.Enemy instance, keeping the raw object for identity checks.</summary>
    public sealed class EnemyProbe
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        public EnemyProbe(object raw)
        {
            Assert.IsNotNull(raw);
            Assert.AreEqual(PrototypeProbe.EnemyClrType, raw.GetType());
            Raw = raw;
        }

        public object Raw { get; }

        public Transform Transform => Get<Transform>("Transform");
        public float Health { get => Get<float>("Health"); set => Set("Health", value); }
        public float DamageTimer { get => Get<float>("DamageTimer"); set => Set("DamageTimer", value); }
        public float DoorwayStaggerTimer { get => Get<float>("DoorwayStaggerTimer"); set => Set("DoorwayStaggerTimer", value); }
        public bool IsInside => Get<bool>("IsInside");
        public string CurrentAttackTarget => Get<object>("CurrentAttackTarget").ToString();

        private FieldInfo Field(string name)
        {
            var field = Raw.GetType().GetField(name, Flags);
            Assert.IsNotNull(field, $"LastStopPrototype.Enemy.{name} not found - update EnemyProbe");
            return field;
        }

        private T Get<T>(string name) => (T)Field(name).GetValue(Raw);
        private void Set(string name, object value) => Field(name).SetValue(Raw, value);
    }

    /// <summary>Reads the static state of LastStopAudio that survives scene reloads.</summary>
    public static class AudioProbe
    {
        private const BindingFlags Flags = BindingFlags.Static | BindingFlags.NonPublic;

        public static bool GameOverPlayed => (bool)Field("gameOverPlayed").GetValue(null);
        public static float[] LastPlayed => (float[])Field("LastPlayed").GetValue(null);

        private static FieldInfo Field(string name)
        {
            var field = typeof(LastStopAudio).GetField(name, Flags);
            Assert.IsNotNull(field, $"LastStopAudio.{name} not found - update AudioProbe");
            return field;
        }
    }
}
