using System;
using UnityEngine;

/// <summary>
/// What a hit looks and sounds like on each surface. The surface is the layer of the collider that was hit.
/// Add a surface here instead of a new branch in code.
/// </summary>
[CreateAssetMenu(fileName = "SurfaceImpacts", menuName = "Z-Battle-Yard/Surface Impacts")]
public class SurfaceImpactTable : ScriptableObject
{
    [Serializable]
    public class Surface
    {
        public string name;
        [Tooltip("Layers that use this surface. The first surface that lists a layer wins.")]
        public LayerMask layers;

        [Tooltip("Played at the hit point, facing out of the surface.")]
        public GameObject impact;
        [Tooltip("Seconds before it goes back to the pool. 0: the prefab's DestroyTimer.")]
        public float impactLifetime;

        [Tooltip("Optional. Played at the same point facing into the surface, such as blood out of the back of a zombie.")]
        public GameObject exitImpact;
        public float exitLifetime;

        [Tooltip("The impact follows the object hit (a bullet hole on a wall). Off for characters, whose bones move.")]
        public bool stickToSurface = true;

        [Tooltip("All of them play on each hit.")]
        public AudioClip[] sounds = new AudioClip[0];
    }

    [SerializeField] Surface[] surfaces = new Surface[0];

    Surface[] byLayer;

    /// <summary>The surface of <paramref name="layer"/>, or null when no surface lists it.</summary>
    public Surface For(int layer)
    {
        if (byLayer == null)
            BuildLookup();
        return layer >= 0 && layer < byLayer.Length ? byLayer[layer] : null;
    }

    void BuildLookup()
    {
        byLayer = new Surface[32];
        foreach (Surface surface in surfaces)
            for (int layer = 0; layer < 32; layer++)
                if (byLayer[layer] == null && (surface.layers.value & (1 << layer)) != 0)
                    byLayer[layer] = surface;
    }

    void OnEnable() => byLayer = null;
    void OnValidate() => byLayer = null;
}
