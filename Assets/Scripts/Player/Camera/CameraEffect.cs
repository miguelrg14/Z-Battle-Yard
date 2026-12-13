using UnityEngine;

/// <summary>An offset an effect adds to the camera: a local position and local euler angles.</summary>
public struct CameraOffset
{
    public Vector3 position;
    public Vector3 euler;

    public CameraOffset(Vector3 position, Vector3 euler)
    {
        this.position = position;
        this.euler = euler;
    }
}

/// <summary>
/// A procedural camera effect (lean, bob, recoil, shake...). It never writes a transform: it only returns its offset,
/// and the <see cref="CameraRig"/> adds every effect up in <see cref="Order"/> and writes the camera once a frame.
/// Before, each effect wrote its own transform (or, worse, the same one), so the result depended on which ran last.
/// </summary>
public abstract class CameraEffect : MonoBehaviour
{
    /// <summary>Lower runs first. Rotations are applied in this order.</summary>
    public virtual int Order => 0;

    protected virtual void OnEnable() => CameraRig.Register(this);
    protected virtual void OnDisable() => CameraRig.Unregister(this);

    /// <summary>Called by the rig once per frame, in LateUpdate.</summary>
    public abstract CameraOffset Evaluate(float deltaTime);
}
