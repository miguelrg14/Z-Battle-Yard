using System;

namespace ZBattleYard.Core
{
    /// <summary>Frame-rate independent smoothing helpers for procedural camera and weapon motion.</summary>
    public static class Smoothing
    {
        /// <summary>Frame rate the per-frame values (mouse deltas, legacy smoothing values) were tuned at.</summary>
        public const float ReferenceFrameRate = 60f;

        /// <summary>
        /// Fraction of the remaining distance to cover this frame when easing towards a target at <paramref name="rate"/> per second.
        /// Use it as the t of Lerp/Slerp instead of <c>rate * deltaTime</c>: two half frames move exactly as far as one whole
        /// frame, so the motion looks the same at any frame rate, and the result never passes 1 (no overshoot on frame spikes).
        /// </summary>
        public static float DampFactor(float rate, float deltaTime)
        {
            if (rate <= 0f || deltaTime <= 0f)
                return 0f;
            return 1f - (float)Math.Exp(-rate * deltaTime);
        }

        /// <summary>
        /// Converts a per-frame delta (such as the mouse delta of the Look action) into the size it would have at
        /// <see cref="ReferenceFrameRate"/>. At high frame rates every frame's delta is smaller; this undoes that.
        /// </summary>
        public static float PerFrameToReference(float deltaThisFrame, float deltaTime)
        {
            if (deltaTime <= 0f)
                return 0f;
            return deltaThisFrame / (deltaTime * ReferenceFrameRate);
        }

        /// <summary>
        /// Converts a smoothing value that was applied as <c>value * Time.fixedDeltaTime</c> once per rendered frame
        /// into a rate per second, keeping the feel it had at <see cref="ReferenceFrameRate"/>.
        /// </summary>
        public static float LegacyFixedStepRate(float value, float fixedDeltaTime = 0.02f) =>
            value * fixedDeltaTime * ReferenceFrameRate;
    }
}
