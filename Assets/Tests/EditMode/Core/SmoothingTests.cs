using NUnit.Framework;
using ZBattleYard.Core;

namespace ZBattleYard.Tests.Core
{
    public class SmoothingTests
    {
        [Test]
        public void DampFactor_TwoHalfFrames_MoveAsFarAsOneFrame()
        {
            const float rate = 8f;
            float oneFrame = Smoothing.DampFactor(rate, 1f / 30f);
            float half = Smoothing.DampFactor(rate, 1f / 60f);
            float twoHalfFrames = 1f - (1f - half) * (1f - half);

            Assert.AreEqual(oneFrame, twoHalfFrames, 1e-5f);
        }

        [Test]
        public void DampFactor_NeverPassesOne_OnLongFrames()
        {
            Assert.LessOrEqual(Smoothing.DampFactor(20f, 5f), 1f);
        }

        [TestCase(0f, 0.016f)]
        [TestCase(-3f, 0.016f)]
        [TestCase(5f, 0f)]
        public void DampFactor_WithoutRateOrTime_DoesNotMove(float rate, float deltaTime)
        {
            Assert.AreEqual(0f, Smoothing.DampFactor(rate, deltaTime));
        }

        [Test]
        public void PerFrameToReference_GivesTheSameValueAtAnyFrameRate()
        {
            // The same mouse speed gives half the delta per frame at 120 fps as at 60 fps
            float at60 = Smoothing.PerFrameToReference(10f, 1f / 60f);
            float at120 = Smoothing.PerFrameToReference(5f, 1f / 120f);

            Assert.AreEqual(10f, at60, 1e-4f);
            Assert.AreEqual(at60, at120, 1e-4f);
        }

        [Test]
        public void PerFrameToReference_WhenPaused_ReturnsZero()
        {
            Assert.AreEqual(0f, Smoothing.PerFrameToReference(10f, 0f));
        }

        [Test]
        public void LegacyFixedStepRate_KeepsTheFeelAtTheReferenceFrameRate()
        {
            // 10 * fixedDeltaTime (0.02) per frame at 60 fps is 12 per second
            Assert.AreEqual(12f, Smoothing.LegacyFixedStepRate(10f), 1e-4f);
        }
    }
}
