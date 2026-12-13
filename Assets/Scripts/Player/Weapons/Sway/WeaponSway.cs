using System;
using UnityEngine;
using ZBattleYard.Core;

/// <summary>
/// Procedural weapon motion: mouse sway, tilt and offset, WASD lean and offset, idle breathing, walk bob and shooting knockback.
/// Each effect keeps its own smoothed offset and <see cref="LateUpdate"/> adds them up and writes the transform once, so the
/// effects no longer overwrite each other. Every smoothing step uses the frame time (see <see cref="Smoothing"/>) and the mouse
/// delta is scaled to its 60 fps size, so the motion looks the same at any frame rate.
/// </summary>
public class WeaponSway : MonoBehaviour
{
    /// <summary>Raised on every shot. Every enabled WeaponSway with knockback turned on reacts to it.</summary>
    /// <summary>Raised on every shot with its recoil strength (1 = a first shot standing still).</summary>
    public static event Action<float> Fired;
    public static void NotifyFired(float strength = 1f) => Fired?.Invoke(strength);

    GameControls playerInput;
    PlayerStats stats;
    MovementController movementController;

    [Header("Extra Activation Options     「✔」 ")]
    [Tooltip("Only the local player's weapon runs the procedural motion.")]
    [SerializeField] bool isMine;
    [Space]

    [SerializeField] bool enableMousePosition = true;
    [SerializeField] bool enableMouseSway = true;
    [SerializeField] bool enableMouseTilt = true;
    [SerializeField] bool enableAutomaticBreath = true;
    [SerializeField] bool enableWASDRotation = true;
    [SerializeField] bool enableWASDPosition = true;
    [SerializeField] bool enableWASDWalk = true;
    [SerializeField] bool enableWeaponKnockback = true;

    [Space]

    [Header("Mouse Position  ~~(__^·>  ⟟  ")]
    [SerializeField] float mouseIntensityPosition = 0.03f;
    [SerializeField] float mouseMaxIntensityPosition = 0.05f;
    [Tooltip("Rate per second at which the weapon follows the mouse offset.")]
    [SerializeField] float mouseIntensitySmoothPosition = 4;
    [SerializeField] bool invertMousePositionX = true;
    [SerializeField] bool invertMousePositionY = true;

    [Header("Mouse Sway  ~~(__^·>  ")]
    [SerializeField] float mouseIntensitySway = 0.4f;
    [Tooltip("Rate per second at which the sway rotation follows the mouse.")]
    [SerializeField] float mouseSmoothSway = 4;
    [Tooltip("Maximum sway rotation per axis, in degrees, however fast the mouse moves.")]
    [SerializeField, Min(0f)] float mouseMaxSwayAngle = 5f;
    [SerializeField] bool invertMouseSwayX = false;
    [SerializeField] bool invertMouseSwayY = false;

    [Header("Mouse Tilt  ~~(__^·>  ")]
    [SerializeField] float mouseIntensityTilt = 4;
    [SerializeField] float mouseMaxIntensityTilt = 5;
    [Tooltip("Rate per second at which the tilt follows the mouse.")]
    [SerializeField] float mouseSmoothIntensityTilt = 4;
    [Space]
    // [X == False ==> Heavy gun]  [Y == False ==> Medium gun]  X or Y must be false to work properly
    [SerializeField] bool rotationX = false;
    [SerializeField] bool rotationY = true;
    [SerializeField] bool rotationZ = true;
    [Space]
    [SerializeField] bool invertMouseTiltX = false;
    [SerializeField] bool invertMouseTiltY = false;

    [Space]

    [Header("Automatic Breathe ༄")]
    [SerializeField] Transform weaponParent;
    [Tooltip("Rate per second at which the breathing offset blends in and out.")]
    [SerializeField] float breathForce = 1;
    [SerializeField] float breathAmplitude = 0.025f;
    [SerializeField] float breathSpeed = 1f;

    [Space]

    [Header("WASD Rotation (:̲̅:̲̅:̲̅[̲̅  ]̲̅:̲̅:̲̅:̲̅) ꩜ 🌀 ")]
    [SerializeField] float WASDIntensityRotationX = 10;
    [SerializeField] float WASDIntensityRotationY = 3;
    [Tooltip("Smoothing of the lean. The smooth time is this value times 0.02 s (10 => 0.2 s).")]
    [SerializeField] float WASDSmoothingRotation = 20;
    [SerializeField] bool invertWASDRotationX = true;
    [SerializeField] bool invertWASDRotationY = false;

    [Space]

    [Header("WASD Position (:̲̅:̲̅:̲̅[̲̅  ]̲̅:̲̅:̲̅:̲̅)  ⟟  ")]
    [SerializeField] float WASDIntensityPosX = 0.05f;
    [SerializeField] float WASDIntensityPosZ = 0.1f;
    [SerializeField] float WASDMaxIntensityPosX = 0.1f;
    [SerializeField] float WASDMaxIntensityPosZ = 0.2f;
    [Tooltip("Smoothing of the movement offset (legacy scale: the rate per second is this value times 1.2).")]
    [SerializeField] float WASDSmoothIntensityPos = 3;
    [SerializeField] bool invertWASDPositionX = false;
    [SerializeField] bool invertWASDPositionZ = true;

    [Header("WASD Walking Movement (:̲̅:̲̅:̲̅[̲̅  ]̲̅:̲̅:̲̅:̲̅) 𓂽 ")]
    [SerializeField, Range(0, 10000f)] float HBStabilizationAmplitudeX = 0.15f;
    [SerializeField, Range(0, 30)] float HBStabilizationFrequencyX = 10.0f;
    [SerializeField, Range(0, 10000f)] float HBStabilizationAmplitudeY = 0.15f;
    [SerializeField, Range(0, 30)] float HBStabilizationFrequencyY = 10.0f;
    [SerializeField, Range(1, 2)] float sprintingFreqScale = 1.5f;
    [Tooltip("Rate per second at which the walk bob fades in when moving and out when stopping.")]
    [SerializeField] float walkBlendSpeed = 8f;

    [Header("Shooting Knockback    ▄︻═デ┻┳── - - - - -")]
    [Tooltip("Offset added on every shot, in metres (local space). Z negative pushes the weapon towards the camera.")]
    [SerializeField] Vector3 knockbackKick = new Vector3(0f, 0.01f, -0.15f);
    [Tooltip("Upward muzzle rotation added on every shot, in degrees.")]
    [SerializeField] float knockbackPitch = 4f;
    [Tooltip("Random sideways rotation added on every shot, in degrees (+/-).")]
    [SerializeField] float knockbackRandomYaw = 1f;
    [Tooltip("Limits so that automatic fire does not pile the kicks up forever. A single kick longer than the distance limit is cut to it.")]
    [SerializeField, Min(0f)] float maxKnockbackDistance = 0.15f;
    [SerializeField, Min(0f)] float maxKnockbackPitch = 12f;
    [SerializeField, Min(0f)] float maxKnockbackYaw = 3f;
    [Tooltip("Rate per second at which the weapon reaches the kick (higher = snappier).")]
    [SerializeField] float knockbackSnappiness = 25f;
    [Tooltip("Rate per second at which the kick fades back to rest.")]
    [SerializeField] float knockbackReturnSpeed = 10f;

    [Header("Safety Clamps")]
    [Tooltip("Largest look input used by the sway effects (mouse scaled to 60 fps + stick). Stops flicks and frame spikes from throwing the weapon.")]
    [SerializeField, Min(0f)] float maxLookInput = 25f;
    [Tooltip("Largest distance the weapon can move away from its rest position with every effect added up, in metres.")]
    [SerializeField, Min(0f)] float maxTotalOffset = 0.25f;
    [Tooltip("Largest angle the weapon can turn away from its rest rotation with every effect added up, in degrees.")]
    [SerializeField, Min(0f)] float maxTotalAngle = 20f;

    const float TwoPi = Mathf.PI * 2f;

    // Rest pose
    Vector3 initialPosition;
    Quaternion originRotation;
    Vector3 weaponParentOrigin;

    // Input of this frame
    Vector2 lookInput;   // Mouse (scaled to its 60 fps size) + gamepad stick
    Vector2 moveInput;

    // Smoothed state of every effect
    Vector3 mouseOffset;
    Vector3 wasdOffset;
    Quaternion swayRotation = Quaternion.identity;
    Quaternion tiltRotation = Quaternion.identity;
    Vector3 wasdLeanEuler;
    Vector3 wasdLeanVelocity;
    float walkWeight;
    float walkPhaseX;
    float walkPhaseY;
    float breathPhase;
    Vector3 breathOffset;

    // Knockback: the target jumps on every shot and fades back; the current value chases the target
    Vector3 knockbackTargetOffset, knockbackOffset;
    Vector3 knockbackTargetEuler, knockbackEuler;

    void Awake()
    {
        stats = GetComponentInParent<PlayerStats>();
        movementController = GetComponentInParent<MovementController>();
    }

    void OnEnable() => Fired += OnFired;
    void OnDisable() => Fired -= OnFired;

    void Start()
    {
        playerInput = GameInput.CreateControls(this);
        if (!playerInput.asset.enabled) playerInput.Enable();

        initialPosition = transform.localPosition;
        originRotation = transform.localRotation;
        if (weaponParent != null)
            weaponParentOrigin = weaponParent.localPosition;
    }

    void LateUpdate()
    {
        if (!isMine || playerInput == null || (stats != null && stats.IsDead()))
            return;

        float dt = Time.deltaTime;
        if (dt <= 0f)
            return; // Paused (timeScale 0): keep the current pose

        ReadInput(dt);

        if (enableMousePosition) UpdateMousePosition(dt);
        if (enableMouseSway)     UpdateMouseSway(dt);
        if (enableMouseTilt)     UpdateMouseTilt(dt);
        if (enableWASDRotation)  UpdateWASDRotation(dt);
        if (enableWASDPosition)  UpdateWASDPosition(dt);
        if (enableWASDWalk)      UpdateWalk(dt);
        if (enableAutomaticBreath) UpdateBreath(dt);
        UpdateKnockback(dt);

        // Every effect is clamped on its own; these last clamps keep the sum safe whatever the inspector values are
        Vector3 walkOffset = enableWASDWalk ? WalkOffset() * walkWeight : Vector3.zero;
        Vector3 totalOffset = Vector3.ClampMagnitude(mouseOffset + wasdOffset + walkOffset + knockbackOffset, maxTotalOffset);
        transform.localPosition = initialPosition + totalOffset;

        Quaternion swing = Quaternion.Euler(wasdLeanEuler + knockbackEuler) * tiltRotation * originRotation * swayRotation * Quaternion.Inverse(originRotation);
        swing = Quaternion.RotateTowards(Quaternion.identity, swing, maxTotalAngle);
        transform.localRotation = swing * originRotation;

        if (weaponParent != null)
            weaponParent.localPosition = weaponParentOrigin + breathOffset;
    }

    void ReadInput(float dt)
    {
        Vector2 mouseDelta = playerInput.OnFoot.Look.ReadValue<Vector2>();
        Vector2 mouse = new Vector2(Smoothing.PerFrameToReference(mouseDelta.x, dt), Smoothing.PerFrameToReference(mouseDelta.y, dt));
        Vector2 pad = playerInput.OnFootGamePad.Look.ReadValue<Vector2>(); // A stick is already a rate, not a per-frame delta
        lookInput = Vector2.ClampMagnitude(mouse + pad, maxLookInput);

        moveInput = movementController != null ? movementController.inputWASD : Vector2.zero;
    }

    #region Mouse

    void UpdateMousePosition(float dt)
    {
        float moveX = Mathf.Clamp((invertMousePositionX ? -lookInput.x : lookInput.x) * mouseIntensityPosition, -mouseMaxIntensityPosition, mouseMaxIntensityPosition);
        float moveY = Mathf.Clamp((invertMousePositionY ? -lookInput.y : lookInput.y) * mouseIntensityPosition, -mouseMaxIntensityPosition, mouseMaxIntensityPosition);

        mouseOffset = Vector3.Lerp(mouseOffset, new Vector3(moveX, moveY, 0f), Smoothing.DampFactor(mouseIntensitySmoothPosition, dt));
    }

    void UpdateMouseSway(float dt)
    {
        float yawAngle = Mathf.Clamp(mouseIntensitySway * (invertMouseSwayX ? -lookInput.x : lookInput.x), -mouseMaxSwayAngle, mouseMaxSwayAngle);
        float pitchAngle = Mathf.Clamp(-mouseIntensitySway * (invertMouseSwayY ? -lookInput.y : lookInput.y), -mouseMaxSwayAngle, mouseMaxSwayAngle);
        Quaternion yaw = Quaternion.AngleAxis(yawAngle, Vector3.up);
        Quaternion pitch = Quaternion.AngleAxis(pitchAngle, Vector3.right);

        swayRotation = Quaternion.Slerp(swayRotation, yaw * pitch, Smoothing.DampFactor(mouseSmoothSway, dt));
    }

    void UpdateMouseTilt(float dt)
    {
        float tiltX = Mathf.Clamp((invertMouseTiltX ? -lookInput.x : lookInput.x) * mouseIntensityTilt, -mouseMaxIntensityTilt, mouseMaxIntensityTilt);
        float tiltY = Mathf.Clamp((invertMouseTiltY ? -lookInput.y : lookInput.y) * mouseIntensityTilt, -mouseMaxIntensityTilt, mouseMaxIntensityTilt);

        Quaternion target = Quaternion.Euler(
            rotationX ? -tiltX : 0f,
            rotationY ? tiltY : 0f,
            rotationZ ? tiltY : 0f);

        tiltRotation = Quaternion.Slerp(tiltRotation, target, Smoothing.DampFactor(mouseSmoothIntensityTilt, dt));
    }

    #endregion

    #region WASD

    void UpdateWASDRotation(float dt)
    {
        Vector3 target = new Vector3(
            WASDIntensityRotationY * (invertWASDRotationY ? -moveInput.y : moveInput.y),
            0f,
            WASDIntensityRotationX * (invertWASDRotationX ? -moveInput.x : moveInput.x));

        float smoothTime = Mathf.Max(0.001f, WASDSmoothingRotation * 0.02f);
        wasdLeanEuler = Vector3.SmoothDamp(wasdLeanEuler, target, ref wasdLeanVelocity, smoothTime, Mathf.Infinity, dt);
    }

    void UpdateWASDPosition(float dt)
    {
        float moveX = Mathf.Clamp((invertWASDPositionX ? -moveInput.x : moveInput.x) * WASDIntensityPosX, -WASDMaxIntensityPosX, WASDMaxIntensityPosX);
        float moveZ = Mathf.Clamp((invertWASDPositionZ ? -moveInput.y : moveInput.y) * WASDIntensityPosZ, -WASDMaxIntensityPosZ, WASDMaxIntensityPosZ);

        float rate = Smoothing.LegacyFixedStepRate(WASDSmoothIntensityPos);
        wasdOffset = Vector3.Lerp(wasdOffset, new Vector3(moveX, 0f, moveZ), Smoothing.DampFactor(rate, dt));
    }

    void UpdateWalk(float dt)
    {
        bool moving = moveInput.sqrMagnitude > 0.0001f;
        bool grounded = movementController == null || movementController.IsGrounded();
        float targetWeight = moving && grounded ? 1f : 0f;
        walkWeight = Mathf.Lerp(walkWeight, targetWeight, Smoothing.DampFactor(walkBlendSpeed, dt));

        // Advance the phases (instead of using Time.time) so a frequency change when sprinting does not make the bob jump
        float scale = movementController.IsSprinting() ? sprintingFreqScale : 1f;
        walkPhaseX = Mathf.Repeat(walkPhaseX + HBStabilizationFrequencyX * scale * dt, TwoPi);
        walkPhaseY = Mathf.Repeat(walkPhaseY + HBStabilizationFrequencyY * 0.5f * scale * dt, TwoPi);
    }

    /// <summary>
    /// Walk bob offset. The old code added a velocity each frame (cos/sin * amplitude * deltaTime);
    /// this is the same curve integrated, so the bob keeps its size but no longer drifts with the frame rate.
    /// </summary>
    Vector3 WalkOffset()
    {
        float halfFreqY = Mathf.Max(0.001f, HBStabilizationFrequencyY * 0.5f);
        float freqX = Mathf.Max(0.001f, HBStabilizationFrequencyX);
        return new Vector3(
            Mathf.Sin(walkPhaseY) * HBStabilizationAmplitudeY * 2f / halfFreqY,
            -Mathf.Cos(walkPhaseX) * HBStabilizationAmplitudeX / freqX,
            0f);
    }

    #endregion

    #region Breath

    void UpdateBreath(float dt)
    {
        breathPhase = Mathf.Repeat(breathPhase + breathSpeed * dt, TwoPi);
        bool idle = moveInput.sqrMagnitude <= 0.0001f;

        Vector3 target = idle
            ? new Vector3(Mathf.Cos(breathPhase) * breathAmplitude, Mathf.Sin(breathPhase * 2f) * breathAmplitude, 0f)
            : Vector3.zero;

        breathOffset = Vector3.Lerp(breathOffset, target, Smoothing.DampFactor(breathForce, dt));
    }

    #endregion

    #region Shooting Knockback

    void OnFired(float strength)
    {
        if (!isMine || !enableWeaponKnockback || !isActiveAndEnabled)
            return;

        // Scaled by the same reactive recoil as the camera: stance, movement and sustained fire
        strength = Mathf.Max(0f, strength);
        knockbackTargetOffset = Vector3.ClampMagnitude(knockbackTargetOffset + knockbackKick * strength, maxKnockbackDistance);
        knockbackTargetEuler.x = Mathf.Max(knockbackTargetEuler.x - knockbackPitch * strength, -maxKnockbackPitch); // Negative X = muzzle up
        knockbackTargetEuler.y = Mathf.Clamp(knockbackTargetEuler.y + UnityEngine.Random.Range(-knockbackRandomYaw, knockbackRandomYaw) * strength, -maxKnockbackYaw, maxKnockbackYaw);
    }

    void UpdateKnockback(float dt)
    {
        float returnT = Smoothing.DampFactor(knockbackReturnSpeed, dt);
        float snapT = Smoothing.DampFactor(knockbackSnappiness, dt);

        knockbackTargetOffset = Vector3.Lerp(knockbackTargetOffset, Vector3.zero, returnT);
        knockbackTargetEuler = Vector3.Lerp(knockbackTargetEuler, Vector3.zero, returnT);
        knockbackOffset = Vector3.Lerp(knockbackOffset, knockbackTargetOffset, snapT);
        knockbackEuler = Vector3.Lerp(knockbackEuler, knockbackTargetEuler, snapT);
    }

    #endregion
}
