using UnityEngine;
using ZBattleYard.Core;

/// <summary>
/// Camera movement that follows the player's input: WASD and mouse offsets, head bob and the sprint FOV.
/// Each part smooths its own offset and they are added up. Before, the WASD, mouse and bob parts all lerped the camera
/// position towards different targets, so they fought each other and the result was a blend of whichever pulled hardest.
/// </summary>
public class HeadMovement : CameraEffect
{
    GameControls playerInput;
    MovementController movementController;

    [Header("Activation                               「✔」 ")]
    [SerializeField] bool enableWASDRotation = true;      // Uncompatible w "StabilizedHeadBob"
    [SerializeField] bool enableWASDPosition = true;
    [SerializeField] bool enableMousePosition = false;     // Not working as properly as expected
    [SerializeField] bool enableHeadBob = true;
    [SerializeField] bool enableHeadBob2 = false; // Uncompatible w "WASDRotation"
    [SerializeField] bool enableFOV = true;
    [SerializeField] bool enableShake = true;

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
    Vector3 wasdRotation;

    [Header("WASD Position")]
    [SerializeField] float WASDIntensityPosX = 0.05f;
    [SerializeField] float WASDIntensityPosZ = 0.05f;
    [SerializeField] float WASDMaxIntensityPosX = 0.1f;
    [SerializeField] float WASDMaxIntensityPosZ = 0.1f;
    [SerializeField] float WASDSmoothIntensityPos = 3f;
    [SerializeField] bool invertWASDPositionX = false;
    [SerializeField] bool invertWASDPositionZ = true;
    Vector3 wasdPosition;

    [Header("Mouse Position")]
    [SerializeField] float mouseIntensityPosition = 0.03f; // 0.015f
    [SerializeField] float mouseMaxIntensityPosition = 0.05f; // 0.03f
    [SerializeField] float mouseIntensitySmoothPosition = 4f;
    [SerializeField] bool invertMousePositionX = true;
    [SerializeField] bool invertMousePositionY = true;
    Vector3 mousePosition;

    [Header("Headbob 1")]
    [SerializeField] float walkingBobFrequency = 5f;
    [SerializeField] float runningBobFrequency = 7.5f;
    [Tooltip("Side to side sway of the head bob, in metres.")]
    [SerializeField] float bobHorizontalDistance = 0.055f;
    [Tooltip("Up and down sway of the head bob, in metres.")]
    [SerializeField] float bobVerticalDistance = 0.045f;
    [Tooltip("How fast the bob fades in when walking starts and out when it stops.")]
    [SerializeField] float bobBlendSpeed = 6f;
    [Tooltip("Speed (m/s) the player must really move at for the bob and the walk FOV. They used to follow the input, so walking into a wall still bobbed.")]
    [SerializeField] float minMovingSpeed = 0.5f;
    [Tooltip("Turns the camera so it keeps looking at a point straight ahead while the bob moves it, like a real head does.")]
    [SerializeField] bool focusOnTarget = true;
    const float FocusDistance = 15f;
    const float BobFrequencySmoothTime = 0.15f;
    float currentBobFrequency;
    float bobFrequencyVelocity;
    float bobPhase;
    Vector3 bobPosition;
    public static bool isWalkingBobbing; // State

    [Header("FOV")]
    [SerializeField] Camera camFOV;
    [SerializeField] float FovIncreaseWalk = 5;
    [SerializeField] float FovIncreaseRun = 10;
    [SerializeField] float smoothInterpolation = 2f;
    int baseFieldOfView;

    [Header("HeadBob 2")]
    [SerializeField, Range(0, 0.1f)] float HBStabilizationAmplitude = 0.0025f;
    [SerializeField, Range(0, 30)] float HBStabilizationFrequency = 10.0f;
    Vector3 stabilizedBobPosition;

    [Header("Shake")]
    [SerializeField] ShakeTransformEventData dataRotationRunning;
    ShakeTransform shakeHolderTransform;
    float nextRunningShakeTime;

    /// Inputs
    Vector2 input;      // Total mouse input calculator
    Vector2 WASDInput; // WASD Input

    public override int Order => 20;

    void Awake()
    {
        shakeHolderTransform = GetComponentInParent<ShakeTransform>();
        movementController = GetComponentInParent<MovementController>();
    }
    void Start()
    {
        playerInput = GameInput.CreateControls(this);
        playerInput.Enable();

        baseFieldOfView = GameSettings.FieldOfView;    // Cached: it used to read PlayerPrefs every frame
        camFOV.fieldOfView = baseFieldOfView;
        currentBobFrequency = walkingBobFrequency;
    }

    public override CameraOffset Evaluate(float dt)
    {
        if (playerInput == null)
            return default;     // Before Start

        ReadInput(dt);

        Vector3 position = Vector3.zero;
        Vector3 euler = Vector3.zero;

        /// WASD
        if (enableWASDRotation) euler += UpdateWASDRotation(dt);
        if (enableWASDPosition) position += UpdateWASDPosition(dt);

        /// Mouse
        if (enableMousePosition) position += UpdateMousePosition(dt);

        /// Extra
        if (enableHeadBob)  position += UpdateBobbing(dt);
        if (enableHeadBob2) position += UpdateStabilizedBobbing(dt);
        if ((enableHeadBob || enableHeadBob2) && focusOnTarget)
            euler += FocusCompensation(position);

        if (enableFOV) DynamicFOV(dt);
        else           camFOV.fieldOfView = baseFieldOfView;

        if (enableShake) MovementShake();

        return new CameraOffset(position, euler);
    }

    #region - Logic -
    bool IsMoving() => movementController.PlanarSpeed > minMovingSpeed;

    void ReadInput(float dt)
    {
        /// New input system way!
        Vector2 mouseDelta = playerInput.OnFoot.Look.ReadValue<Vector2>();  // Mouse (a per-frame delta: scale it to its 60 fps size)
        Vector2 mouseInput = new Vector2(Smoothing.PerFrameToReference(mouseDelta.x, dt), Smoothing.PerFrameToReference(mouseDelta.y, dt));
        Vector2 padInput = playerInput.OnFootGamePad.Look.ReadValue<Vector2>(); // Gamepad
        input = mouseInput + padInput; // As Keyboard and Gamepad won't be used at the same time by the same player, I just add them together in the same variable!

        WASDInput = movementController.inputWASD;
    }

    /// WASD
    #region WASD

    /// WASD Input Position
    Vector3 UpdateWASDPosition(float dt)
    {
        ///// Calculate target Position ==> [To change movement direction change "amount" sign!]
        float moveX = Mathf.Clamp((invertWASDPositionX ? -WASDInput.x : WASDInput.x) * WASDIntensityPosX, -WASDMaxIntensityPosX, WASDMaxIntensityPosX);
        float movez = Mathf.Clamp((invertWASDPositionZ ? -WASDInput.y : WASDInput.y) * WASDIntensityPosZ, -WASDMaxIntensityPosZ, WASDMaxIntensityPosZ);

        wasdPosition = Vector3.Lerp(wasdPosition, new Vector3(moveX, 0, movez), Smoothing.DampFactor(WASDSmoothIntensityPos, dt));
        return wasdPosition;
    }
    /// WASD Input Rotation
    Vector3 UpdateWASDRotation(float dt)
    {
        targetCamRotation.z = WASDIntensityRotationX * (invertWASDRotationX ? -WASDInput.x : WASDInput.x);
        targetCamRotation.x = WASDIntensityRotationY * (invertWASDRotationY ? -WASDInput.y : WASDInput.y);

        // Smooth time scaled to the reference frame rate (it used to shrink at high frame rates)
        float smoothTime = Mathf.Max(0.001f, WASDSmoothingRotation / Smoothing.ReferenceFrameRate);
        targetCamRotation = Vector3.SmoothDamp(targetCamRotation, Vector3.zero, ref targetCamMovementRotationVelocity, smoothTime, Mathf.Infinity, dt);
        newCamMovementRotation = Vector3.SmoothDamp(newCamMovementRotation, targetCamRotation, ref newCamMovementRotationVelocity, smoothTime, Mathf.Infinity, dt);

        wasdRotation = Vector3.Lerp(wasdRotation, newCamMovementRotation, Smoothing.DampFactor(WASDSmoothingRotation, dt));
        return wasdRotation;
    }

    #endregion

    /// MOUSE
    #region Mouse

    /// Move camera position with the look input
    Vector3 UpdateMousePosition(float dt)
    {
        ///// Calculate target Position ==> [To change movement direction change "amount" sign!]
        float moveX = Mathf.Clamp((invertMousePositionX ? -input.x : input.x) * mouseIntensityPosition, -mouseMaxIntensityPosition, mouseMaxIntensityPosition);
        float moveY = Mathf.Clamp((invertMousePositionY ? -input.y : input.y) * mouseIntensityPosition, -mouseMaxIntensityPosition, mouseMaxIntensityPosition);

        mousePosition = Vector3.Lerp(mousePosition, new Vector3(moveX, moveY, 0), Smoothing.DampFactor(mouseIntensitySmoothPosition, dt));
        return mousePosition;
    }

    #endregion

    /// EXTRA

    #region HeadBob

    /*
    =============
    UpdateBobbing -- Head Bobbing

    A figure eight: side to side at the step frequency, up and down at twice it.
    The phase is accumulated, so changing between walking and running frequency does not make the camera jump,
    and the offset fades in and out with the movement instead of snapping to zero.
    =============
    */
    Vector3 UpdateBobbing(float dt)
    {
        isWalkingBobbing = IsMoving() && movementController.IsGrounded();   // No bob in the air or against a wall

        // The old code passed currentBobFrequency as its own SmoothDamp velocity, which made the frequency jump around,
        // and used the frame time as the smooth time. It now eases with a fixed smooth time and its own velocity.
        float targetFrequency = MovementController.isSprinting ? runningBobFrequency : walkingBobFrequency;
        currentBobFrequency = Mathf.SmoothDamp(currentBobFrequency, targetFrequency, ref bobFrequencyVelocity, BobFrequencySmoothTime, Mathf.Infinity, dt);

        Vector3 target = Vector3.zero;
        if (isWalkingBobbing)
        {
            bobPhase += dt * currentBobFrequency;
            target = new Vector3(Mathf.Sin(bobPhase) * bobHorizontalDistance, Mathf.Sin(bobPhase * 2f) * bobVerticalDistance, 0f);
        }
        else
            bobPhase = 0f;

        bobPosition = Vector3.Lerp(bobPosition, target, Smoothing.DampFactor(bobBlendSpeed, dt));
        return bobPosition;
    }

    /// <summary>
    /// The rotation that keeps the camera aimed at a point <see cref="FocusDistance"/> metres straight ahead after moving by
    /// <paramref name="position"/>. It replaces a Transform.LookAt that overwrote the whole camera rotation, recoil roll included.
    /// </summary>
    static Vector3 FocusCompensation(Vector3 position)
    {
        float pitch = Mathf.Atan2(position.y, FocusDistance) * Mathf.Rad2Deg;   // Moved up: look down
        float yaw = -Mathf.Atan2(position.x, FocusDistance) * Mathf.Rad2Deg;    // Moved right: look left
        return new Vector3(pitch, yaw, 0f);
    }

    #endregion

    #region FOV

    void DynamicFOV(float dt)
    {
        // The old code lerped from the base FOV every frame, so it never got near the target (and the result changed with the frame rate).
        // It now eases from the current FOV towards the target.
        float targetFov = baseFieldOfView;
        if (IsMoving())
            targetFov += MovementController.isSprinting ? FovIncreaseRun : FovIncreaseWalk;

        camFOV.fieldOfView = Mathf.Lerp(camFOV.fieldOfView, targetFov, Smoothing.DampFactor(smoothInterpolation, dt));
    }

    #endregion

    #region HeadBob 2 - Stabilization

    Vector3 UpdateStabilizedBobbing(float dt)
    {
        Vector3 target = Vector3.zero;
        if (IsMoving() && movementController.IsGrounded())    // Camera HeadBob Movement
            target.y = Mathf.Sin(Time.time * HBStabilizationFrequency) * HBStabilizationAmplitude;

        stabilizedBobPosition = Vector3.Lerp(stabilizedBobPosition, target, Smoothing.DampFactor(bobBlendSpeed, dt));
        return stabilizedBobPosition;
    }

    #endregion

    #region Moving Shake (Walking&running)

    void MovementShake()
    {
        // It used to add a new shake event every frame while sprinting: they overlapped, so the shake grew with the frame rate.
        // Now a new one starts when half of the previous one has played.
        if (!MovementController.isSprinting || !IsMoving() || dataRotationRunning == null || Time.time < nextRunningShakeTime)
            return;
        shakeHolderTransform.AddShakeEvent(dataRotationRunning); // Shake camera rotation
        nextRunningShakeTime = Time.time + dataRotationRunning.duration * 0.5f;
    }

    #endregion

    #endregion

    protected override void OnEnable()
    {
        base.OnEnable();
        GameSettings.FieldOfViewChanged += OnFieldOfViewChanged;
    }

    void OnFieldOfViewChanged(int fieldOfView) => baseFieldOfView = fieldOfView;

    protected override void OnDisable()
    {
        base.OnDisable();
        GameSettings.FieldOfViewChanged -= OnFieldOfViewChanged;
        if (playerInput != null)
            playerInput.Disable();
    }
}
