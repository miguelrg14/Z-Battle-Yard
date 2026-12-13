using System.Collections.Generic;
using UnityEngine;

// From https://www.youtube.com/watch?v=qFDCz_QW7WY

/// <summary>
/// Perlin noise camera shakes (shots, sprint, explosions). Each shake is a struct in a reused list, so adding one
/// allocates nothing: before, every shot created a ShakeEvent object, and the overload with raw values created a
/// ScriptableObject that was never destroyed.
/// </summary>
public class ShakeTransform : CameraEffect
{
    public override int Order => 40;

    const int MaxShakes = 32;   // Beyond this, a new shake replaces the oldest one

    struct ShakeEvent
    {
        public ShakeTransformEventData.Target target;
        public float amplitude;
        public float frequency;
        public float duration;
        public AnimationCurve blendOverLifetime;

        public float timeRemaining;
        public Vector3 noiseOffset;

        public bool IsAlive => timeRemaining > 0.0f;

        public ShakeEvent(float amplitude, float frequency, float duration, AnimationCurve blendOverLifetime, ShakeTransformEventData.Target target)
        {
            this.target = target;
            this.amplitude = amplitude;
            this.frequency = frequency;
            this.duration = Mathf.Max(0.0001f, duration);
            this.blendOverLifetime = blendOverLifetime;

            timeRemaining = this.duration;

            float rand = 32.0f;
            noiseOffset = new Vector3(Random.Range(0.0f, rand), Random.Range(0.0f, rand), Random.Range(0.0f, rand));
        }

        /// <summary>Advances the shake and returns its noise for this frame.</summary>
        public Vector3 Update(float deltaTime)
        {
            timeRemaining -= deltaTime;

            float noiseOffsetDelta = deltaTime * frequency;
            noiseOffset.x += noiseOffsetDelta;
            noiseOffset.y += noiseOffsetDelta;
            noiseOffset.z += noiseOffsetDelta;

            Vector3 noise;
            noise.x = Mathf.PerlinNoise(noiseOffset.x, 0.0f);
            noise.y = Mathf.PerlinNoise(noiseOffset.y, 1.0f);
            noise.z = Mathf.PerlinNoise(noiseOffset.z, 2.0f);

            noise -= Vector3.one * 0.5f;
            noise *= amplitude;

            float agePercent = 1.0f - (timeRemaining / duration);
            if (blendOverLifetime != null)
                noise *= blendOverLifetime.Evaluate(agePercent);
            return noise;
        }
    }

    readonly List<ShakeEvent> shakeEvents = new List<ShakeEvent>(MaxShakes);

    public void AddShakeEvent(ShakeTransformEventData data)
    {
        if (data != null)
            AddShakeEvent(data.amplitude, data.frequency, data.duration, data.blendOverLifetime, data.target);
    }

    public void AddShakeEvent(float amplitude, float frequency, float duration, AnimationCurve blendOverLifetime, ShakeTransformEventData.Target target)
    {
        if (shakeEvents.Count >= MaxShakes)
            shakeEvents.RemoveAt(0);
        shakeEvents.Add(new ShakeEvent(amplitude, frequency, duration, blendOverLifetime, target));
    }

    public override CameraOffset Evaluate(float deltaTime)
    {
        Vector3 positionOffset = Vector3.zero;
        Vector3 rotationOffset = Vector3.zero;

        for (int i = shakeEvents.Count - 1; i != -1; i--)
        {
            ShakeEvent se = shakeEvents[i];
            Vector3 noise = se.Update(deltaTime);

            if (se.target == ShakeTransformEventData.Target.Position)
                positionOffset += noise;
            else
                rotationOffset += noise;

            if (se.IsAlive)
                shakeEvents[i] = se;    // A struct: write the advanced copy back
            else
                shakeEvents.RemoveAt(i);
        }
        return new CameraOffset(positionOffset, rotationOffset);
    }
}
