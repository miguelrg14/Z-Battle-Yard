using UnityEngine;
using ZBattleYard.Core;

/// <summary>Leans the camera with the WASD input (roll when strafing, pitch when walking forward or back).</summary>
public class HeadRotation : CameraEffect
{
    MovementController movementController;

    [SerializeField] bool enableWASDRotation = true;      // Uncompatible w "StabilizedHeadBob"

    [Header("WASD Rotation")]
    [SerializeField] float WASDIntensityRotationX = 1;
    [SerializeField] float WASDIntensityRotationY = 1;
    [SerializeField] float WASDSmoothingRotation = 0.2f;
    [SerializeField] bool invertWASDRotationX = true;
    [SerializeField] bool invertWASDRotationY = false;
    Vector3 newCamMovementRotation;
    Vector3 newCamMovementRotationVelocity;
    Vector3 targetCamRotation;
    Vector3 targetCamMovementRotationVelocity;
    Vector3 currentLean;

    public override int Order => 10;

    void Awake()
    {
        movementController = GetComponentInParent<MovementController>();
    }

    public override CameraOffset Evaluate(float dt)
    {
        if (!enableWASDRotation)
            return default;

        /// WASD Input Rotation
        Vector2 WASDInput = movementController.inputWASD;
        targetCamRotation.z = WASDIntensityRotationX * (invertWASDRotationX ? -WASDInput.x : WASDInput.x);
        targetCamRotation.x = WASDIntensityRotationY * (invertWASDRotationY ? -WASDInput.y : WASDInput.y);

        // The smooth time used to be smoothDeltaTime * WASDSmoothingRotation, which got shorter (snappier) at high frame rates.
        // Dividing by the reference frame rate keeps the 60 fps feel at any frame rate.
        float smoothTime = Mathf.Max(0.001f, WASDSmoothingRotation / Smoothing.ReferenceFrameRate);
        targetCamRotation = Vector3.SmoothDamp(targetCamRotation, Vector3.zero, ref targetCamMovementRotationVelocity, smoothTime, Mathf.Infinity, dt);
        newCamMovementRotation = Vector3.SmoothDamp(newCamMovementRotation, targetCamRotation, ref newCamMovementRotationVelocity, smoothTime, Mathf.Infinity, dt);

        currentLean = Vector3.Lerp(currentLean, newCamMovementRotation, Smoothing.DampFactor(WASDSmoothingRotation, dt));
        return new CameraOffset(Vector3.zero, currentLean);
    }
}
