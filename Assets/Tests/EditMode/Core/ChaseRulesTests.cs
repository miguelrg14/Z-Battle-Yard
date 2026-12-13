using NUnit.Framework;
using ZBattleYard.Core;

namespace ZBattleYard.Tests.Core
{
    public class ChaseRulesTests
    {
        const float Interval = 0.2f;
        const float MinDistance = 0.5f;

        [Test]
        public void FirstPath_IsAlwaysAskedFor() =>
            Assert.IsTrue(ChaseRules.ShouldRepath(false, 0f, 0f, Interval, 0f, MinDistance));

        [Test]
        public void BeforeTheInterval_NoNewPath_EvenIfTheTargetMovedFar() =>
            Assert.IsFalse(ChaseRules.ShouldRepath(true, 1.1f, 1f, Interval, 100f, MinDistance));

        [Test]
        public void AfterTheInterval_TargetStill_NoNewPath() =>
            Assert.IsFalse(ChaseRules.ShouldRepath(true, 2f, 1f, Interval, 0.1f * 0.1f, MinDistance));

        [Test]
        public void AfterTheInterval_TargetMoved_NewPath() =>
            Assert.IsTrue(ChaseRules.ShouldRepath(true, 2f, 1f, Interval, 1f, MinDistance));

        [Test]
        public void TargetMovedExactlyTheMinimum_NoNewPath() =>
            Assert.IsFalse(ChaseRules.ShouldRepath(true, 2f, 1f, Interval, MinDistance * MinDistance, MinDistance));
    }
}
