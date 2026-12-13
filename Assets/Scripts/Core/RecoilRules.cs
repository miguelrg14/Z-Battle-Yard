using System;

namespace ZBattleYard.Core
{
    /// <summary>How a weapon kicks: per shot values in degrees, and how sustained fire makes it climb.</summary>
    public struct RecoilProfile
    {
        /// <summary>Upward kick of the first shot.</summary>
        public float vertical;
        /// <summary>Random sideways kick, up to this much either way.</summary>
        public float horizontal;
        /// <summary>Random roll, up to this much either way.</summary>
        public float roll;
        /// <summary>Sideways sway that repeats shot after shot, so each weapon has a recognisable pattern to control.</summary>
        public float horizontalPattern;
        /// <summary>Extra upward kick each consecutive shot adds, as a fraction of <see cref="vertical"/>.</summary>
        public float growthPerShot;
        /// <summary>Consecutive shots after which the kick stops growing.</summary>
        public int maxGrowthShots;
    }

    /// <summary>The kick of one shot, in degrees. Negative pitch turns the view up.</summary>
    public struct RecoilKick
    {
        public float pitch;
        public float yaw;
        public float roll;
        /// <summary>How strong this shot is next to a first shot standing still (growth times context).</summary>
        public float strength;
    }

    /// <summary>
    /// Reactive recoil: the kick of a shot depends on the weapon, on how many shots came right before it and on what the
    /// player is doing (stance, moving, sprinting, in the air). Engine-free, so it runs in the .NET tests.
    /// </summary>
    public static class RecoilRules
    {
        /// <summary>How fast the sideways pattern repeats, in radians per shot.</summary>
        public const float PatternStep = 1.1f;

        /// <summary>
        /// Index of the next shot in a burst: 0 for the first shot, or when more than <paramref name="resetTime"/> seconds
        /// passed since the previous one, otherwise one more than <paramref name="previousIndex"/>.
        /// </summary>
        public static int NextShotIndex(int previousIndex, float timeSinceLastShot, float resetTime)
        {
            if (previousIndex < 0 || timeSinceLastShot > resetTime)
                return 0;
            return previousIndex + 1;
        }

        /// <summary>Multiplier for what the player is doing. Sprinting replaces moving; being in the air stacks on top.</summary>
        public static float ContextMultiplier(float stanceMultiplier, bool moving, bool sprinting, bool airborne,
                                              float movingMultiplier, float sprintingMultiplier, float airborneMultiplier)
        {
            float multiplier = Math.Max(0f, stanceMultiplier);
            if (sprinting)
                multiplier *= sprintingMultiplier;
            else if (moving)
                multiplier *= movingMultiplier;
            if (airborne)
                multiplier *= airborneMultiplier;
            return multiplier;
        }

        /// <summary>Growth of the upward kick at <paramref name="shotIndex"/>: 1 for the first shot, capped after the max shots.</summary>
        public static float Growth(RecoilProfile profile, int shotIndex)
        {
            int shots = Math.Min(Math.Max(shotIndex, 0), Math.Max(profile.maxGrowthShots, 0));
            return 1f + Math.Max(profile.growthPerShot, 0f) * shots;
        }

        /// <summary>
        /// The kick of a shot. <paramref name="randomYaw"/> and <paramref name="randomRoll"/> are random values in [0, 1],
        /// passed in so the result is reproducible.
        /// </summary>
        public static RecoilKick Kick(RecoilProfile profile, int shotIndex, float context, float randomYaw, float randomRoll)
        {
            float growth = Growth(profile, shotIndex);
            float patternYaw = (float)Math.Sin(Math.Max(shotIndex, 0) * PatternStep) * profile.horizontalPattern;
            float jitterYaw = (Clamp01(randomYaw) * 2f - 1f) * profile.horizontal;

            return new RecoilKick
            {
                pitch = -profile.vertical * growth * context,
                yaw = (patternYaw + jitterYaw) * context,
                roll = (Clamp01(randomRoll) * 2f - 1f) * profile.roll * context,
                strength = growth * context,
            };
        }

        static float Clamp01(float value) => value < 0f ? 0f : (value > 1f ? 1f : value);
    }
}
