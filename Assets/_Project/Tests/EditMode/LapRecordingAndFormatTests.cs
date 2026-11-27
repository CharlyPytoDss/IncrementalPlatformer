using Game.Core;
using Game.Loop;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    public class LapRecordingAndFormatTests
    {
        [Test]
        public void Recording_InterpolatesPosition_AndKeepsFlags()
        {
            var r = new LapRecording(0.1f);
            r.AddSample(new Vector2(0, 0), false, 0);
            r.AddSample(new Vector2(1, 2), true, 3);
            r.AddSample(new Vector2(2, 4), true, 1);

            Assert.AreEqual(0.2f, r.Duration, 1e-5);

            r.Evaluate(0.05f, out var pos, out _, out _);
            Assert.AreEqual(0.5f, pos.x, 1e-4);
            Assert.AreEqual(1f, pos.y, 1e-4);

            r.Evaluate(0.1f, out pos, out bool left, out byte state);
            Assert.AreEqual(1f, pos.x, 1e-4);
            Assert.IsTrue(left);
            Assert.AreEqual(3, state);

            r.Evaluate(5f, out pos, out _, out _); // borné à la fin
            Assert.AreEqual(2f, pos.x, 1e-4);
        }

        [Test]
        public void Recording_WithOneSample_IsNotValid()
        {
            var r = new LapRecording(0.02f);
            r.AddSample(Vector2.zero, false, 0);
            Assert.IsFalse(r.IsValid);
            Assert.AreEqual(0f, r.Duration);
        }

        [TestCase(0, "0")]
        [TestCase(7.5, "7.5")]
        [TestCase(42, "42")]
        [TestCase(999, "999")]
        [TestCase(1000, "1K")]
        [TestCase(1530, "1.53K")]
        [TestCase(999999, "1M")]
        [TestCase(2_500_000, "2.5M")]
        [TestCase(123_000_000_000, "123B")]
        public void Format_UsesSuffixes(double value, string expected)
        {
            Assert.AreEqual(expected, NumberFormat.Format(value));
        }

        [TestCase(-1f, "--:--.--")]
        [TestCase(0f, "0:00.00")]
        [TestCase(5.256f, "0:05.26")]
        [TestCase(75.5f, "1:15.50")]
        public void FormatTime(float seconds, string expected)
        {
            Assert.AreEqual(expected, NumberFormat.FormatTime(seconds));
        }
    }
}
