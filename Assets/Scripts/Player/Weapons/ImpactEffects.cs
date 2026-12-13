using UnityEngine;

/// <summary>
/// Plays the effect and the sound of a hit, looked up by the layer of what was hit in a <see cref="SurfaceImpactTable"/>.
/// Effects come from the <see cref="EffectPool"/>. (It used to be WeaponDecals: one field and one if per surface.)
/// </summary>
public class ImpactEffects : MonoBehaviour
{
    [SerializeField] SurfaceImpactTable surfaces;

    SFXManager sfx;

    void Awake() => sfx = SFXManager.For(this);

    /// <summary>A bullet hit: effect at the hit point, facing out of the surface, and the surface's sounds.</summary>
    public void Play(RaycastHit hit)
    {
        SurfaceImpactTable.Surface surface = surfaces.For(hit.collider.gameObject.layer);
        if (surface == null)
            return;

        Transform stickTo = surface.stickToSurface ? hit.transform : null;
        EffectPool.Spawn(surface.impact, hit.point, Quaternion.LookRotation(hit.normal), stickTo, surface.impactLifetime);
        EffectPool.Spawn(surface.exitImpact, hit.point, Quaternion.LookRotation(-hit.normal), stickTo, surface.exitLifetime);

        foreach (AudioClip sound in surface.sounds)
            if (sound != null)
                sfx.PlayAt(sound, hit.point);
    }

    /// <summary>A hit without a contact normal (melee): the surface's effects at <paramref name="position"/>, no sound.</summary>
    public void PlayAt(int layer, Vector3 position, Quaternion rotation)
    {
        SurfaceImpactTable.Surface surface = surfaces.For(layer);
        if (surface == null)
            return;

        EffectPool.Spawn(surface.impact, position, rotation, null, surface.impactLifetime);
        EffectPool.Spawn(surface.exitImpact, position, rotation, null, surface.exitLifetime);
    }
}
