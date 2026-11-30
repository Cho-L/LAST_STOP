using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace LastStop.Tests
{
    // Docs/Sprint1/Development.md 3.2: T27. Outside Play Mode, TryPlay only publishes the cue.
    public sealed class LastStopAudioContractTests
    {
        private readonly List<LastStopAudioEvent> received = new();

        [SetUp]
        public void SetUp()
        {
            received.Clear();
            LastStopAudio.CueRequested += OnCue;
        }

        [TearDown]
        public void TearDown()
        {
            LastStopAudio.CueRequested -= OnCue;
        }

        private void OnCue(LastStopAudioEvent cue) => received.Add(cue);

        [Test]
        public void T27_TryPlayInEditMode_PublishesCueOnceWithoutCreatingAudioSource()
        {
            Assert.DoesNotThrow(() => LastStopAudio.TryPlay(LastStopAudioEvent.CoreDamaged));

            CollectionAssert.AreEqual(new[] { LastStopAudioEvent.CoreDamaged }, received);
            Assert.IsNull(GameObject.Find("Last Stop Audio Cues"));
        }
    }
}
