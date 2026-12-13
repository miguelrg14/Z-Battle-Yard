using NUnit.Framework;
using ZBattleYard.Core;

namespace ZBattleYard.Tests.Core
{
    public class RecoilRulesTests
    {
        static RecoilProfile Rifle() => new RecoilProfile
        {
            vertical = 2f,
            horizontal = 1f,
            roll = 0.5f,
            horizontalPattern = 0.8f,
            growthPerShot = 0.1f,
            maxGrowthShots = 5,
        };

        [Test]
        public void NextShotIndex_StartsAtZero_AndCountsABurst()
        {
            Assert.AreEqual(0, RecoilRules.NextShotIndex(-1, 0f, 0.3f));
            Assert.AreEqual(1, RecoilRules.NextShotIndex(0, 0.1f, 0.3f));
            Assert.AreEqual(4, RecoilRules.NextShotIndex(3, 0.1f, 0.3f));
        }

        [Test]
        public void NextShotIndex_ResetsAfterAPause()
        {
            Assert.AreEqual(0, RecoilRules.NextShotIndex(7, 0.5f, 0.3f));
        }

        [Test]
        public void Growth_ClimbsWithEachShot_UpToTheCap()
        {
            RecoilProfile rifle = Rifle();
            Assert.AreEqual(1f, RecoilRules.Growth(rifle, 0), 1e-5f);
            Assert.AreEqual(1.3f, RecoilRules.Growth(rifle, 3), 1e-5f);
            Assert.AreEqual(1.5f, RecoilRules.Growth(rifle, 5), 1e-5f);
            Assert.AreEqual(1.5f, RecoilRules.Growth(rifle, 50), 1e-5f);
        }

        [Test]
        public void Kick_FirstShotStandingStill_IsTheWeaponsKick()
        {
            RecoilKick kick = RecoilRules.Kick(Rifle(), 0, 1f, 0.5f, 0.5f);

            Assert.AreEqual(-2f, kick.pitch, 1e-5f, "Negative pitch turns the view up");
            Assert.AreEqual(0f, kick.yaw, 1e-5f, "Centred random and the first pattern step give no sideways kick");
            Assert.AreEqual(0f, kick.roll, 1e-5f);
            Assert.AreEqual(1f, kick.strength, 1e-5f);
        }

        [Test]
        public void Kick_ScalesWithContext()
        {
            RecoilKick still = RecoilRules.Kick(Rifle(), 2, 1f, 1f, 1f);
            RecoilKick moving = RecoilRules.Kick(Rifle(), 2, 1.5f, 1f, 1f);

            Assert.AreEqual(still.pitch * 1.5f, moving.pitch, 1e-5f);
            Assert.AreEqual(still.yaw * 1.5f, moving.yaw, 1e-5f);
            Assert.AreEqual(still.roll * 1.5f, moving.roll, 1e-5f);
            Assert.AreEqual(still.strength * 1.5f, moving.strength, 1e-5f);
        }

        [Test]
        public void Kick_PatternRepeats_ForTheSameShot()
        {
            RecoilKick first = RecoilRules.Kick(Rifle(), 3, 1f, 0.5f, 0.5f);
            RecoilKick again = RecoilRules.Kick(Rifle(), 3, 1f, 0.5f, 0.5f);
            Assert.AreEqual(first.yaw, again.yaw, 1e-6f);
            Assert.AreNotEqual(0f, first.yaw, "The pattern must move the shot sideways");
        }

        [Test]
        public void ContextMultiplier_SprintReplacesMoving_AndAirStacks()
        {
            Assert.AreEqual(0.5f, RecoilRules.ContextMultiplier(0.5f, false, false, false, 1.25f, 1.6f, 1.8f), 1e-5f);
            Assert.AreEqual(1.25f, RecoilRules.ContextMultiplier(1f, true, false, false, 1.25f, 1.6f, 1.8f), 1e-5f);
            Assert.AreEqual(1.6f, RecoilRules.ContextMultiplier(1f, true, true, false, 1.25f, 1.6f, 1.8f), 1e-5f);
            Assert.AreEqual(1.6f * 1.8f, RecoilRules.ContextMultiplier(1f, true, true, true, 1.25f, 1.6f, 1.8f), 1e-5f);
        }
    }
}
