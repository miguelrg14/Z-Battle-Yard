using UnityEngine;

/// <summary>Destroys the object after <see cref="Lifetime"/> seconds. A copy owned by the EffectPool goes back to the pool instead.</summary>
public class DestroyTimer : MonoBehaviour
{
    [SerializeField] private float Timer = 3.0f;

    public float Lifetime => Timer;

    void Start()
    {
        if (!TryGetComponent(out PooledEffect _))
            Destroy(gameObject, Timer);
    }
}
