using NUnit.Framework;
using ZBattleYard.Core;

namespace ZBattleYard.Tests.Core
{
    public class RunStateTests
    {
        static readonly object BulletLegion = new object();
        static readonly object HeadBlower = new object();
        static readonly object DoublePoints = new object();
        static readonly object InstaKill = new object();

        static readonly StatModifier[] BulletLegionModifiers =
            { new StatModifier(RunStat.Damage, 2f), new StatModifier(RunStat.FireInterval, 0.8f) };

        [Test]
        public void NewRun_HasNothing()
        {
            var run = new RunState();
            Assert.AreEqual(0, run.Money);
            Assert.AreEqual(0, run.Kills);
            Assert.AreEqual(1f, run.Multiplier(RunStat.Damage));
            Assert.AreEqual(0f, run.Bonus(RunStat.ExtraWeaponSlots));
            Assert.IsFalse(run.Has(RunStat.InstaKill));
        }

        [Test]
        public void Perk_LastsTheWholeRun_AndCombinesItsModifiers()
        {
            var run = new RunState();
            Assert.IsTrue(run.AddEffect(BulletLegion, BulletLegionModifiers));
            run.AddEffect(HeadBlower, new[] { new StatModifier(RunStat.Damage, 1.5f) });
            run.Tick(10000f);

            Assert.IsTrue(run.HasEffect(BulletLegion));
            Assert.AreEqual(3f, run.Multiplier(RunStat.Damage), 1e-5f, "Multipliers of different effects multiply");
            Assert.AreEqual(0.8f, run.Multiplier(RunStat.FireInterval), 1e-5f);
            Assert.AreEqual(float.PositiveInfinity, run.TimeLeft(BulletLegion, 10000f));
        }

        [Test]
        public void Bonus_AddsUp()
        {
            var run = new RunState();
            run.AddEffect(BulletLegion, new[] { new StatModifier(RunStat.ExtraWeaponSlots, 1f) });
            run.AddEffect(HeadBlower, new[] { new StatModifier(RunStat.ExtraWeaponSlots, 1f) });
            Assert.AreEqual(2f, run.Bonus(RunStat.ExtraWeaponSlots));
        }

        [Test]
        public void PowerUp_EndsWhenItsTimeIsUp()
        {
            var run = new RunState();
            object removed = null;
            run.EffectRemoved += source => removed = source;

            run.AddEffect(InstaKill, new[] { new StatModifier(RunStat.InstaKill, 1f) }, now: 5f, duration: 30f);
            run.Tick(34.9f);
            Assert.IsTrue(run.Has(RunStat.InstaKill));
            Assert.AreEqual(0.1f, run.TimeLeft(InstaKill, 34.9f), 1e-4f);

            run.Tick(35f);
            Assert.IsFalse(run.Has(RunStat.InstaKill));
            Assert.AreSame(InstaKill, removed);
            Assert.AreEqual(0f, run.TimeLeft(InstaKill, 35f));
        }

        [Test]
        public void PowerUp_PickedUpAgain_RenewsItsTime_WithoutStacking()
        {
            var run = new RunState();
            int added = 0;
            run.EffectAdded += _ => added++;

            run.AddEffect(DoublePoints, new[] { new StatModifier(RunStat.ScoreGain, 2f) }, now: 0f, duration: 30f);
            Assert.IsFalse(run.AddEffect(DoublePoints, new[] { new StatModifier(RunStat.ScoreGain, 2f) }, now: 20f, duration: 30f));

            Assert.AreEqual(1, added);
            Assert.AreEqual(2f, run.Multiplier(RunStat.ScoreGain), "The same power-up twice must not give x4");
            run.Tick(40f);
            Assert.IsTrue(run.HasEffect(DoublePoints), "The second pickup renews the time");
        }

        [Test]
        public void Earn_AppliesScoreGain_AndCountsTowardsTheTotal()
        {
            var run = new RunState();
            run.Earn(10);
            run.AddEffect(DoublePoints, new[] { new StatModifier(RunStat.ScoreGain, 2f) }, now: 0f, duration: 30f);
            Assert.AreEqual(20, run.Earn(10));

            Assert.AreEqual(30, run.Money);
            Assert.AreEqual(30, run.TotalPoints);
        }

        [Test]
        public void TrySpend_OnlyWithEnoughMoney_AndKeepsTheTotal()
        {
            var run = new RunState();
            run.Earn(100);
            int changes = 0;
            run.MoneyChanged += _ => changes++;

            Assert.IsFalse(run.TrySpend(101));
            Assert.IsTrue(run.TrySpend(60));
            Assert.AreEqual(40, run.Money);
            Assert.AreEqual(100, run.TotalPoints, "Spending does not take points from the total");
            Assert.AreEqual(1, changes);
        }

        [Test]
        public void Kills_And_Headshots_AreCounted()
        {
            var run = new RunState();
            int changes = 0;
            run.StatsChanged += () => changes++;
            run.AddKill();
            run.AddKill();
            run.AddHeadshot();
            Assert.AreEqual(2, run.Kills);
            Assert.AreEqual(1, run.Headshots);
            Assert.AreEqual(3, changes);
        }
    }
}
