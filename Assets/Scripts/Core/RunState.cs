using System;
using System.Collections.Generic;

namespace ZBattleYard.Core
{
    /// <summary>What a perk or a power-up changes. How its value combines depends on the stat, see <see cref="RunState"/>.</summary>
    public enum RunStat
    {
        /// <summary>Multiplier on the damage of every bullet.</summary>
        Damage,
        /// <summary>Extra multiplier on headshot damage, on top of <see cref="Damage"/>.</summary>
        HeadshotDamage,
        /// <summary>Multiplier on the time between shots: below 1 fires faster.</summary>
        FireInterval,
        /// <summary>Multiplier on the reload time: below 1 reloads faster.</summary>
        ReloadTime,
        /// <summary>Multiplier on the movement speed.</summary>
        MoveSpeed,
        /// <summary>Multiplier on the maximum stamina.</summary>
        MaxStamina,
        /// <summary>Multiplier on the maximum health.</summary>
        MaxHealth,
        /// <summary>Multiplier on melee damage.</summary>
        MeleeDamage,
        /// <summary>Weapon slots added (a sum, not a multiplier).</summary>
        ExtraWeaponSlots,
        /// <summary>Multiplier on the points the player earns.</summary>
        ScoreGain,
        /// <summary>Flag: every hit kills.</summary>
        InstaKill,
        /// <summary>Flag: the mystery box costs its sale price.</summary>
        MysteryBoxSale,
    }

    /// <summary>One change to one stat. Serializable, so perks and power-ups list them in their assets.</summary>
    [Serializable]
    public struct StatModifier
    {
        public RunStat stat;
        public float value;

        public StatModifier(RunStat stat, float value)
        {
            this.stat = stat;
            this.value = value;
        }
    }

    /// <summary>
    /// Everything that belongs to one match and must start from zero in the next: money, kills, headshots, points, and the
    /// effects the player has (perks for the whole match, power-ups for a while). It replaces the static flags and counters
    /// that used to keep their values from one match to the next.
    ///
    /// An effect is a source (the perk or power-up asset, any object used as a key) with its modifiers. The game asks for
    /// the combined value of a stat: <see cref="Multiplier"/> multiplies every active value, <see cref="Bonus"/> adds them
    /// and <see cref="Has"/> tells if any effect changes it (for the flags).
    /// </summary>
    public sealed class RunState
    {
        sealed class Effect
        {
            public object source;
            public StatModifier[] modifiers;
            public float expiresAt;     // PositiveInfinity for an effect that lasts the whole match
        }

        readonly List<Effect> effects = new List<Effect>();

        /// <summary>The player's money.</summary>
        public int Money { get; private set; }
        /// <summary>Every point earned in the match, spent or not.</summary>
        public int TotalPoints { get; private set; }
        public int Kills { get; private set; }
        public int Headshots { get; private set; }

        /// <summary>Raised when the money changes.</summary>
        public event Action<int> MoneyChanged;
        /// <summary>Raised when kills, headshots or total points change.</summary>
        public event Action StatsChanged;
        /// <summary>Raised when an effect starts (not when a running one is renewed).</summary>
        public event Action<object> EffectAdded;
        /// <summary>Raised when an effect ends.</summary>
        public event Action<object> EffectRemoved;
        /// <summary>Raised when the combined value of any stat may have changed.</summary>
        public event Action ModifiersChanged;

        #region Money and stats

        public void SetMoney(int amount)
        {
            Money = amount;
            MoneyChanged?.Invoke(Money);
        }

        /// <summary>Adds points to the money and the total, after <see cref="RunStat.ScoreGain"/>. Returns the points given.</summary>
        public int Earn(int points)
        {
            int awarded = (int)Math.Round(points * Multiplier(RunStat.ScoreGain));
            Money += awarded;
            TotalPoints += awarded;
            MoneyChanged?.Invoke(Money);
            StatsChanged?.Invoke();
            return awarded;
        }

        public bool CanAfford(int price) => ScoreRules.CanAfford(Money, price);

        /// <summary>Takes <paramref name="price"/> from the money if the player has it.</summary>
        public bool TrySpend(int price)
        {
            if (!CanAfford(price))
                return false;
            Money -= price;
            MoneyChanged?.Invoke(Money);
            return true;
        }

        public void AddKill()
        {
            Kills++;
            StatsChanged?.Invoke();
        }

        public void AddHeadshot()
        {
            Headshots++;
            StatsChanged?.Invoke();
        }

        #endregion

        #region Effects

        /// <summary>
        /// Starts an effect. With a <paramref name="duration"/> it ends at <paramref name="now"/> + duration; without one it
        /// lasts the whole match. Starting an effect that is already running renews its time and returns false.
        /// </summary>
        public bool AddEffect(object source, IReadOnlyList<StatModifier> modifiers, float now = 0f, float? duration = null)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));

            float expiresAt = duration.HasValue ? now + duration.Value : float.PositiveInfinity;
            Effect running = Find(source);
            if (running != null)
            {
                running.expiresAt = Math.Max(running.expiresAt, expiresAt);
                return false;
            }

            var copy = new StatModifier[modifiers?.Count ?? 0];
            for (int i = 0; i < copy.Length; i++)
                copy[i] = modifiers[i];

            effects.Add(new Effect { source = source, modifiers = copy, expiresAt = expiresAt });
            EffectAdded?.Invoke(source);
            ModifiersChanged?.Invoke();
            return true;
        }

        public bool HasEffect(object source) => Find(source) != null;

        /// <summary>Seconds left of a timed effect: 0 if it is not running, PositiveInfinity if it lasts the whole match.</summary>
        public float TimeLeft(object source, float now)
        {
            Effect effect = Find(source);
            return effect == null ? 0f : Math.Max(0f, effect.expiresAt - now);
        }

        /// <summary>Ends the timed effects whose time is up.</summary>
        public void Tick(float now)
        {
            for (int i = effects.Count - 1; i >= 0; i--)
            {
                if (effects[i].expiresAt > now)
                    continue;
                object source = effects[i].source;
                effects.RemoveAt(i);
                EffectRemoved?.Invoke(source);
                ModifiersChanged?.Invoke();
            }
        }

        /// <summary>Product of every active value of <paramref name="stat"/>; 1 if no effect changes it.</summary>
        public float Multiplier(RunStat stat)
        {
            float result = 1f;
            foreach (Effect effect in effects)
                foreach (StatModifier modifier in effect.modifiers)
                    if (modifier.stat == stat)
                        result *= modifier.value;
            return result;
        }

        /// <summary>Sum of every active value of <paramref name="stat"/>; 0 if no effect changes it.</summary>
        public float Bonus(RunStat stat)
        {
            float result = 0f;
            foreach (Effect effect in effects)
                foreach (StatModifier modifier in effect.modifiers)
                    if (modifier.stat == stat)
                        result += modifier.value;
            return result;
        }

        /// <summary>True if any active effect changes <paramref name="stat"/>: for the flags such as Insta-Kill.</summary>
        public bool Has(RunStat stat)
        {
            foreach (Effect effect in effects)
                foreach (StatModifier modifier in effect.modifiers)
                    if (modifier.stat == stat)
                        return true;
            return false;
        }

        Effect Find(object source)
        {
            foreach (Effect effect in effects)
                if (ReferenceEquals(effect.source, source))
                    return effect;
            return null;
        }

        #endregion
    }
}
