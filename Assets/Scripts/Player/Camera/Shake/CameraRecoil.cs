using UnityEngine;
using ZBattleYard.Core;

/// <summary>
/// Reactive recoil: kicks the camera on every shot, then brings it back. How hard depends on the weapon (its recoil
/// profile), on how many shots came right before (sustained fire climbs following the weapon's pattern) and on what the
/// player is doing: crouching or lying down steadies it, moving, sprinting or jumping makes it wilder.
/// </summary>
public class CameraRecoil : CameraEffect
{
    [Header("Recoil without a weapon profile")]
    [SerializeField] float recoilX = -2;
    [SerializeField] float recoilY = 2;
    [SerializeField] float recoilZ = 0.35f;

    [Header("Settings")]
    [SerializeField] float snappiness = 6;
    [SerializeField] float returnSpeed = 2;

    [Header("Context (multipliers on the weapon's kick)")]
    [SerializeField] float standingMultiplier = 1f;
    [SerializeField] float crouchingMultiplier = 0.75f;
    [SerializeField] float proneMultiplier = 0.5f;
    [SerializeField] float movingMultiplier = 1.25f;
    [SerializeField] float sprintingMultiplier = 1.6f;
    [SerializeField] float airborneMultiplier = 1.8f;
    [Tooltip("Speed (m/s) above which the player counts as moving.")]
    [SerializeField] float movingSpeed = 0.5f;

    MovementController movementController;
    StanceController stanceController;

    Vector3 currentRotation;
    Vector3 targetRotation;

    int shotIndex = -1;
    float lastShotTime = float.NegativeInfinity;

    public override int Order => 30;

    void Awake()
    {
        movementController = GetComponentInParent<MovementController>();
        stanceController = GetComponentInParent<StanceController>();
    }

    public override CameraOffset Evaluate(float dt)
    {
        // Frame-rate independent: the old code used fixedDeltaTime inside Update, so the recoil snapped faster at high frame rates
        targetRotation = Vector3.Lerp(targetRotation, Vector3.zero, Smoothing.DampFactor(returnSpeed, dt));
        currentRotation = Vector3.Slerp(currentRotation, targetRotation, Smoothing.DampFactor(Smoothing.LegacyFixedStepRate(snappiness), dt)); // "Slerp()" works better with rotations, that's why I use it instead of "Lerp()"

        return new CameraOffset(Vector3.zero, currentRotation);
    }

    /// <summary>Recoil of a shot with no weapon profile: the values set on this component.</summary>
    public float RecoilFire() => RecoilFire(new RecoilProfile
    {
        vertical = -recoilX,
        horizontal = recoilY,
        roll = recoilZ,
        maxGrowthShots = 0,
    }, 0.25f);

    /// <summary>Recoil of a shot of <paramref name="weapon"/>. Returns how strong it was (1 = a first shot standing still).</summary>
    public float RecoilFire(Weapon weapon)
    {
        if (weapon == null)
            return RecoilFire();
        // A burst never resets between two shots at the weapon's own fire rate
        return RecoilFire(weapon.RecoilProfile, Mathf.Max(weapon.recoilResetTime, weapon.fireRate * 1.5f));
    }

    float RecoilFire(RecoilProfile profile, float resetTime)
    {
        shotIndex = RecoilRules.NextShotIndex(shotIndex, Time.time - lastShotTime, resetTime);
        lastShotTime = Time.time;

        RecoilKick kick = RecoilRules.Kick(profile, shotIndex, ContextMultiplier(), Random.value, Random.value);
        targetRotation += new Vector3(kick.pitch, kick.yaw, kick.roll);
        return kick.strength;
    }

    float ContextMultiplier()
    {
        if (movementController == null)
            return 1f;

        float stance = standingMultiplier;
        if (stanceController != null)
        {
            if (stanceController.playerStance == PlayerStance.crouch)       stance = crouchingMultiplier;
            else if (stanceController.playerStance == PlayerStance.prone)   stance = proneMultiplier;
        }

        bool moving = movementController.PlanarSpeed > movingSpeed;
        return RecoilRules.ContextMultiplier(stance, moving, moving && movementController.IsSprinting(), !movementController.IsGrounded(),
                                             movingMultiplier, sprintingMultiplier, airborneMultiplier);
    }
}
