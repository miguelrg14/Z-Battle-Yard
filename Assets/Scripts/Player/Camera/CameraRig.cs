using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The only writer of the camera's local transform. It adds up the offsets of every <see cref="CameraEffect"/> above the
/// camera (lean, bob, recoil, shake) in a fixed order and writes the result once, after the look rotation is applied.
/// It is added to the main camera by the first effect that registers, so the scene does not need to reference it.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(1000)]   // After the scripts that move or rotate the player and the camera holder
public class CameraRig : MonoBehaviour
{
    [Header("Safety Clamps")]
    [Tooltip("Most the effects together can move the camera, in metres. Several shakes at once (grenade, shots, sprint) used to add up with no limit.")]
    [SerializeField] float maxTotalOffset = 0.3f;
    [Tooltip("Most the effects together can turn the camera, in degrees.")]
    [SerializeField] float maxTotalAngle = 15f;

    readonly List<CameraEffect> effects = new List<CameraEffect>();
    bool sorted;
    Vector3 basePosition;
    Quaternion baseRotation;

    void Awake()
    {
        basePosition = transform.localPosition;
        baseRotation = transform.localRotation;
    }

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f)
            return;     // Paused

        if (!sorted)
        {
            effects.Sort((a, b) => a.Order.CompareTo(b.Order));
            sorted = true;
        }

        Vector3 position = Vector3.zero;
        Quaternion rotation = Quaternion.identity;
        foreach (CameraEffect effect in effects)
        {
            CameraOffset offset = effect.Evaluate(dt);
            position += offset.position;
            rotation *= Quaternion.Euler(offset.euler);
        }

        position = Vector3.ClampMagnitude(position, maxTotalOffset);
        rotation = Quaternion.RotateTowards(Quaternion.identity, rotation, maxTotalAngle);

        transform.localPosition = basePosition + position;
        transform.localRotation = baseRotation * rotation;
    }

    public static void Register(CameraEffect effect)
    {
        CameraRig rig = FindRig(effect, true);
        if (rig == null || rig.effects.Contains(effect))
            return;
        rig.effects.Add(effect);
        rig.sorted = false;
    }

    public static void Unregister(CameraEffect effect)
    {
        CameraRig rig = FindRig(effect, false);   // Never creates one: this also runs while the scene unloads
        if (rig != null)
            rig.effects.Remove(effect);
    }

    /// <summary>The rig of the main camera below the effect (it sits on the camera's parents), created on first use.</summary>
    static CameraRig FindRig(CameraEffect effect, bool create)
    {
        Camera camera = null;
        foreach (Camera candidate in effect.GetComponentsInChildren<Camera>(true))
        {
            if (candidate.CompareTag("MainCamera"))
            {
                camera = candidate;
                break;
            }
            if (camera == null)
                camera = candidate;
        }
        if (camera == null)
            return null;

        CameraRig rig = camera.GetComponent<CameraRig>();
        if (rig == null && create)
            rig = camera.gameObject.AddComponent<CameraRig>();
        return rig;
    }
}
