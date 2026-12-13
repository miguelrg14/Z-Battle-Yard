using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Reuses short-lived effects (muzzle flashes, bullet impacts, blood, explosions) instead of instantiating and
/// destroying one per shot. Each prefab gets its own pool of up to <see cref="MaxPerPrefab"/> copies; when all of
/// them are in use, the oldest one is taken back. The pool lives in the loaded game scene, so a new match starts empty.
/// </summary>
public static class EffectPool
{
    public const int MaxPerPrefab = 32;

    static readonly Dictionary<GameObject, List<PooledEffect>> pools = new Dictionary<GameObject, List<PooledEffect>>();
    static Transform root;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        pools.Clear();
        root = null;
    }

    /// <summary>
    /// Plays <paramref name="prefab"/> at a point. With a <paramref name="parent"/> it follows that object (a decal on a
    /// moving surface); with <paramref name="scaleWithParent"/> it is also scaled like a child of it, as Instantiate(prefab, parent) does. It goes back to the pool after <paramref name="lifetime"/> seconds, or the time of the prefab's
    /// DestroyTimer when it is 0 or less.
    /// </summary>
    public static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null, float lifetime = 0f, bool scaleWithParent = false)
    {
        if (prefab == null)
            return null;

        if (root == null)
        {
            // The scene that held the pool was unloaded: its copies are gone
            pools.Clear();
            root = new GameObject("Effect Pool").transform;
        }

        if (!pools.TryGetValue(prefab, out List<PooledEffect> pool))
        {
            pool = new List<PooledEffect>(MaxPerPrefab);
            pools.Add(prefab, pool);
        }

        PooledEffect effect = Take(pool);
        if (effect == null)
        {
            GameObject copy = Object.Instantiate(prefab, position, rotation, root);
            effect = copy.AddComponent<PooledEffect>();
            effect.Init(root);
            pool.Add(effect);
        }

        effect.Play(position, rotation, parent, lifetime, scaleWithParent);
        return effect.gameObject;
    }

    /// <summary>Number of copies of <paramref name="prefab"/> the pool holds, in use or not.</summary>
    public static int CountOf(GameObject prefab) =>
        prefab != null && pools.TryGetValue(prefab, out List<PooledEffect> pool) ? pool.Count : 0;

    // A free copy, else the oldest one in use when the pool is full, else null (the caller makes a new copy)
    static PooledEffect Take(List<PooledEffect> pool)
    {
        PooledEffect oldest = null;
        for (int i = pool.Count - 1; i >= 0; i--)
        {
            PooledEffect effect = pool[i];
            if (effect == null)
            {
                pool.RemoveAt(i);     // Destroyed with the object it was stuck to
                continue;
            }
            if (!effect.InUse)
                return effect;
            if (oldest == null || effect.StartedAt < oldest.StartedAt)
                oldest = effect;
        }
        return pool.Count >= MaxPerPrefab ? oldest : null;
    }
}
