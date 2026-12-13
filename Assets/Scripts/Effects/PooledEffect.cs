using UnityEngine;

/// <summary>
/// A copy of an effect prefab owned by <see cref="EffectPool"/>. Added at runtime: prefabs do not need it.
/// Particle systems and VFX graphs restart when the object is activated again, so playing it again is a re-activation.
/// </summary>
public class PooledEffect : MonoBehaviour
{
    const float FallbackLifetime = 2f;

    Transform home;
    Vector3 prefabScale;
    float defaultLifetime;
    float releaseAt;

    public bool InUse => gameObject.activeSelf;
    public float StartedAt { get; private set; }

    internal void Init(Transform poolRoot)
    {
        home = poolRoot;
        prefabScale = transform.localScale;
        defaultLifetime = TryGetComponent(out DestroyTimer timer) ? timer.Lifetime : FallbackLifetime;
    }

    internal void Play(Vector3 position, Quaternion rotation, Transform parent, float lifetime, bool scaleWithParent)
    {
        if (InUse)
            gameObject.SetActive(false);    // Taken back while playing: restart it

        if (parent != null && scaleWithParent)
        {
            transform.SetParent(parent, false);
            transform.localScale = prefabScale;
            transform.SetPositionAndRotation(position, rotation);
        }
        else
        {
            transform.SetParent(home, false);
            transform.localScale = prefabScale;
            transform.SetPositionAndRotation(position, rotation);
            if (parent != null)
                transform.SetParent(parent, true);  // Keeps its size on a scaled object
        }

        StartedAt = Time.time;
        releaseAt = StartedAt + (lifetime > 0f ? lifetime : defaultLifetime);
        gameObject.SetActive(true);
    }

    void Update()
    {
        if (Time.time >= releaseAt)
            Release();
    }

    void Release()
    {
        gameObject.SetActive(false);
        transform.SetParent(home, false);
    }
}
