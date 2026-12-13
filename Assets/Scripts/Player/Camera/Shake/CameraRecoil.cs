using UnityEngine;
using ZBattleYard.Core;

/// <summary>Kicks the camera up and sideways on every shot, then brings it back.</summary>
public class CameraRecoil : CameraEffect
{
    [Header("Hipfire recoil")]
    [SerializeField] float recoilX = -2;
    [SerializeField] float recoilY = 2;
    [SerializeField] float recoilZ = 0.35f;

    [Header("ADS recoil")]
    [SerializeField] float aimRecoilX = -1.5f;
    [SerializeField] float aimRecoilY = 1;
    [SerializeField] float aimRecoilZ = 0.3f;

    [Header("Settings")]
    [SerializeField] float snappiness = 6;
    [SerializeField] float returnSpeed = 2;

    bool isAiming;
    Vector3 currentRotation;
    Vector3 targetRotation;

    public override int Order => 30;

    public override CameraOffset Evaluate(float dt)
    {
        // Frame-rate independent: the old code used fixedDeltaTime inside Update, so the recoil snapped faster at high frame rates
        targetRotation = Vector3.Lerp(targetRotation, Vector3.zero, Smoothing.DampFactor(returnSpeed, dt));
        currentRotation = Vector3.Slerp(currentRotation, targetRotation, Smoothing.DampFactor(Smoothing.LegacyFixedStepRate(snappiness), dt)); // "Slerp()" works better with rotations, that's why I use it instead of "Lerp()"

        return new CameraOffset(Vector3.zero, currentRotation);
    }

    public void RecoilFire() // Recoil calculations with randomness
    {
        if(isAiming) 
            targetRotation += new Vector3(aimRecoilX, Random.Range(-aimRecoilY, aimRecoilY), Random.Range(-aimRecoilZ, aimRecoilZ)); // Recoil While aiming
        else 
            targetRotation += new Vector3 (recoilX, Random.Range(-recoilY, recoilY), Random.Range(-recoilZ, recoilZ)); // Normal Recoil
    }
}
