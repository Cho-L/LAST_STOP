using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LastStop.Tests
{
    // Docs/Sprint1/Development.md 3.2: T26. Loads the real game scene, as a player would start it.
    public sealed class LastStopBootstrapSmokeTests
    {
        private const string GameScene = "SampleScene";

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Time.timeScale = 1f;
            Time.captureDeltaTime = 0f;
            yield return SceneManager.LoadSceneAsync(GameScene, LoadSceneMode.Single);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            foreach (var prototype in Object.FindObjectsByType<LastStopPrototype>(FindObjectsSortMode.None))
                Object.Destroy(prototype.gameObject);
            Time.timeScale = 1f;
            Time.captureDeltaTime = 0f;
            yield return null;
        }

        [UnityTest]
        public IEnumerator T26_GameScene_BootstrapsExactlyOnePrototype_AndRuns300FramesWithoutErrors()
        {
            yield return null;
            Assert.AreEqual(1, Object.FindObjectsByType<LastStopPrototype>(FindObjectsSortMode.None).Length,
                "bootstrap should create exactly one prototype after the scene loads");

            for (var frame = 0; frame < 300; frame++) yield return null;

            // Any Debug.LogError or exception during these frames fails the test through the
            // Test Framework's default LogAssert handling. Plain logs (LAST_STOP_QA events) are allowed.
            Assert.AreEqual(1, Object.FindObjectsByType<LastStopPrototype>(FindObjectsSortMode.None).Length);
        }
    }
}
