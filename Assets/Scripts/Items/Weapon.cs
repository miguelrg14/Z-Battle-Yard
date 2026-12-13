using UnityEngine;
using ZBattleYard.Core;

[CreateAssetMenu(fileName ="new Weapon", menuName = "Items/Weapon")]
public class Weapon : Item
{
    public GameObject prefab;
    public GameObject muzzleFlashParticles;
    public int damage;
    public int magazineSize;
    public int storedAmmo;
    public float reloadTime;
    public float fireRate;
    public float range;
    public WeaponType weaponType;
    public int weaponPrice;
    public int ammoPrice;
    public AudioClip shotSound;
    public AudioClip reloadSound;
    public AudioClip wepAppearingSound;
    public AudioClip wepSaveSound;

    [Header("Recoil (degrees per shot)")]
    [Tooltip("Upward kick of the first shot.")]
    public float recoilVertical = 2f;
    [Tooltip("Random sideways kick, up to this much either way.")]
    public float recoilHorizontal = 2f;
    [Tooltip("Random roll, up to this much either way.")]
    public float recoilRoll = 0.35f;
    [Tooltip("Sideways sway that repeats burst after burst: the weapon's pattern.")]
    public float recoilHorizontalPattern = 0f;
    [Tooltip("Extra upward kick each consecutive shot adds, as a fraction of the first one.")]
    public float recoilGrowthPerShot = 0.1f;
    [Tooltip("Consecutive shots after which the kick stops growing.")]
    public int recoilMaxGrowthShots = 6;
    [Tooltip("Seconds without firing after which the next shot starts a new burst. Never shorter than the fire rate.")]
    public float recoilResetTime = 0.25f;

    public RecoilProfile RecoilProfile => new RecoilProfile
    {
        vertical = recoilVertical,
        horizontal = recoilHorizontal,
        roll = recoilRoll,
        horizontalPattern = recoilHorizontalPattern,
        growthPerShot = recoilGrowthPerShot,
        maxGrowthShots = recoilMaxGrowthShots,
    };
}

public enum WeaponType { Melee, Pistol, AR, Shotgun, Sniper}

public enum WeaponStyle { Primary, Secondary, Tertiary}