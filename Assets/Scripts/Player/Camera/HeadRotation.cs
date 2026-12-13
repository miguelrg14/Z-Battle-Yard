using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using ZBattleYard.Core;

public class HeadRotation : MonoBehaviour
{
    MovementController movementController;

    [SerializeField] bool enableWASDRotation = true;      // Uncompatible w "StabilizedHeadBob"

    [Header("WASD Rotation")]
    [SerializeField] float WASDIntensityRotationX = 1;
    [SerializeField] float WASDIntensityRotationY = 1;
    [SerializeField] float WASDSmoothingRotation = 0.2f;
    [SerializeField] bool invertWASDRotationX = true;
    [SerializeField] bool invertWASDRotationY = false;
    Vector3 newCamRotation;
    Vector3 newCamMovementRotation;
    Vector3 newCamMovementRotationVelocity;
    Vector3 targetCamRotation;
    Vector3 targetCamMovementRotationVelocity;

    Vector2 WASDInput; // WASD Input

    Quaternion originRotation;

    void Awake()
    {
        movementController = GetComponentInParent<MovementController>();
    }
    void Start()
    {
        originRotation = transform.localRotation; // Get the rotation of the object before the game starts to make it appear rotated
    }

    void Update() => InputCalculations();

    void LateUpdate()
    {
        /// WASD
        if (enableWASDRotation) UpdateWASDtRotation();
    }

    void InputCalculations()
    {
        WASDInput = movementController.inputWASD;
    }

    /// WASD Input Rotation
    void UpdateWASDtRotation()
    {
        targetCamRotation.z = WASDIntensityRotationX * (invertWASDRotationX ? -WASDInput.x : WASDInput.x);
        targetCamRotation.x = WASDIntensityRotationY * (invertWASDRotationY ? -WASDInput.y : WASDInput.y);

        // The smooth time used to be smoothDeltaTime * WASDSmoothingRotation, which got shorter (snappier) at high frame rates.
        // Dividing by the reference frame rate keeps the 60 fps feel at any frame rate.
        float dt = Time.deltaTime;
        float smoothTime = Mathf.Max(0.001f, WASDSmoothingRotation / Smoothing.ReferenceFrameRate);
        targetCamRotation = Vector3.SmoothDamp(targetCamRotation, Vector3.zero, ref targetCamMovementRotationVelocity, smoothTime, Mathf.Infinity, dt);
        newCamMovementRotation = Vector3.SmoothDamp(newCamMovementRotation, targetCamRotation, ref newCamMovementRotationVelocity, smoothTime, Mathf.Infinity, dt);

        // Apply the final rotation adding up every rotation calculated in the previous code lines
        this.transform.localRotation = Quaternion.Slerp(this.transform.localRotation, Quaternion.Euler(newCamRotation + newCamMovementRotation) * originRotation, Smoothing.DampFactor(WASDSmoothingRotation, dt));
    }
}
