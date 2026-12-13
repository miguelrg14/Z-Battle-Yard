using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using ZBattleYard.Core;

public class WeaponShooting : MonoBehaviour
{
    #region - Variables -
    [SerializeField] SFXManager sfxManager;
    ImpactEffects impacts;
    Camera cam;
    Inventory inventory;
    EquipmentManager equipmentManager;
    [SerializeField] Animator anim;
    PlayerHUD hud;
    GameControls playerInput;
    CameraRecoil cameraRecoil;  /// Recoil
    PlayerStats stats;
    UIManager uiManager;
    RunState run;   // Perks and power-ups of this match
    StatsManager statsManager;
    Melee melee;

    [SerializeField] LayerMask shootingAvoidLayers; // Layermask to avoid hitting player when shooting

    [Tooltip("When the precise shot misses every zombie, a thin sphere cast of this radius (m) along the same line still counts a zombie it grazes before the shot hits anything else. 0 turns it off.")]
    [SerializeField] [Range(0f, 0.1f)] float hitForgivenessRadius = 0.04f;
    int zombieHitboxLayers;

    float lastShotTime = 0;

    public bool canShoot = true;
    public bool canReload = true;

    // Ammo of each inventory slot, same index as Inventory.weapons. Grows with the inventory (Holster Master).
    AmmoState[] ammo = new AmmoState[0];

    [Header("Camera Shake")]
    [SerializeField] ShakeTransformEventData dataPosition;
    [SerializeField] ShakeTransformEventData dataRotation;
    ShakeTransform shakeHolderTransform;

    [Tooltip("Seconds a muzzle flash plays before it goes back to the pool. (Each shot used to leave its flash in the scene for good.)")]
    [SerializeField] float muzzleFlashLifetime = 0.5f;

    [Header("Bullet Impact")]
    [SerializeField] float impactForce = 30f;

    bool isShooting;

    [SerializeField] AudioClip cantShoot_Clip;
    bool canPlay_EmptyMagSound;

    #endregion

    #region - Awake | Start | Update -

    void Awake()    =>  GetReferences();        
    void Start()    =>  Initialize();
    void Update()
    {
        if (isShooting) Shoot();       
    }

    #endregion

    #region - Logic -

    // Player commands: the same as holding and releasing the fire key, and pressing the reload key
    public void StartShooting()    =>  isShooting = true;
    public void StopShooting()     =>  isShooting = false;
    public void ReloadEquipped()   =>  Reload(equipmentManager.currentlyEquippedWeapon);

    void Shoot() // Checking if can shot
    {
        if (!stats.IsDead() && !uiManager.GameIsPaused())
        {
            CheckCanShoot(equipmentManager.currentlyEquippedWeapon);

            if (canShoot && canReload) // "canReload" will be false while reloading...
            {
                Weapon currentWeapon = inventory.GetItem(equipmentManager.currentlyEquippedWeapon);
                float fireRate = currentWeapon.fireRate;

                fireRate *= run.Multiplier(RunStat.FireInterval);   // Bullet Legion perk: shorter time between shots
                if (Time.time > lastShotTime + fireRate)
                {
                    lastShotTime = Time.time;
                    RaycastShot(currentWeapon);    // Actual shot logic (damage, decals...)
                    UseAmmo(equipmentManager.GetCurrentlyEquippedWeapon());
                }
            }
            else
            {
                if (canPlay_EmptyMagSound)
                    StartCoroutine(EmptyBulletsSound());
            }
        }
    }
    IEnumerator EmptyBulletsSound()
    {
        canPlay_EmptyMagSound = false;
        sfxManager.PlaySound(cantShoot_Clip);
        yield return new WaitForSeconds(1);
        canPlay_EmptyMagSound = true;
    }
    void RaycastShot(Weapon currentWeapon) // Shot
    {
        Ray ray = cam.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2));
        RaycastHit hit;
        GunSFXManager.PlayGunSound(currentWeapon.shotSound);
        // One reactive kick for the camera and the weapon model, so both move as one
        float recoilStrength = cameraRecoil.RecoilFire(currentWeapon);
        WeaponSway.NotifyFired(recoilStrength);

        // Auto sync transforms is off: without this the bone hitboxes are where the last physics step left them
        // (up to a fixed step behind the animation the player is aiming at), not where the zombie is drawn
        Physics.SyncTransforms();
        bool hitSomething = Physics.Raycast(ray, out hit, currentWeapon.range, shootingAvoidLayers);
        if (TryForgivingHit(ray, hitSomething ? hit.distance : currentWeapon.range, hitSomething ? hit : default, out RaycastHit forgivenHit))
        {
            hit = forgivenHit;
            hitSomething = true;
        }

        if (hitSomething)
        {
            ShowVisualFeedback(hit);
            DealDamage(hit, currentWeapon);
            ApplyRigidbodyForces(hit);
            statsManager.UpdateTabbingStats();
        }
        if (currentWeapon.weaponType != WeaponType.Melee)
        {
            Transform muzzle = equipmentManager.currentWeaponMuzzleFlash;
            EffectPool.Spawn(currentWeapon.muzzleFlashParticles, muzzle.position, muzzle.rotation, muzzle, muzzleFlashLifetime, scaleWithParent: true);
        }
    }

    // The precise ray decides when it touches a zombie. When it does not, a thin sphere cast against zombie hitboxes only
    // (living ones: corpses are on DeadBody) gives a near miss to the zombie, as long as it is in front of what the ray hit.
    bool TryForgivingHit(Ray ray, float maxDistance, RaycastHit preciseHit, out RaycastHit forgivenHit)
    {
        forgivenHit = default;
        if (hitForgivenessRadius <= 0f)
            return false;
        if (preciseHit.collider != null && ((1 << preciseHit.collider.gameObject.layer) & zombieHitboxLayers) != 0)
            return false;   // Already a clean hit on a zombie

        return Physics.SphereCast(ray, hitForgivenessRadius, out forgivenHit, maxDistance, zombieHitboxLayers, QueryTriggerInteraction.Ignore);
    }

    void ShowVisualFeedback(RaycastHit hit)
    {
        impacts.Play(hit);
        shakeHolderTransform.AddShakeEvent(dataPosition);
        shakeHolderTransform.AddShakeEvent(dataRotation);
    }
    void ApplyRigidbodyForces(RaycastHit hit)
    {
        if (hit.rigidbody != null)      hit.rigidbody.AddForce(-hit.normal * impactForce);  // Impact Force knockback
    }

    void DealDamage(RaycastHit hit, Weapon currentWeapon)
    {
        if (hit.transform.gameObject.layer == LayerMask.NameToLayer("EnemyHead"))
        {
            CharacterStats enemyStats = hit.transform.GetComponentInParent<CharacterStats>();
            if (enemyStats.IsDead())
                return;
            
            PlayerHUD.instance.UpdateScoreHeadHitAmount();

            if (run.Has(RunStat.InstaKill))             // Insta-Kill power-up
            {
                enemyStats.InstantKill();
                return;
            }

            // Headshots deal double damage, more with Head Blower; Bullet Legion multiplies every bullet
            float damage = currentWeapon.damage * 2f * run.Multiplier(RunStat.HeadshotDamage) * run.Multiplier(RunStat.Damage);
            enemyStats.TakeDamage(Mathf.RoundToInt(damage));
            return;
        }
        if (hit.transform.gameObject.layer == LayerMask.NameToLayer("EnemyBody"))
        {
            CharacterStats enemyStats = hit.transform.GetComponentInParent<CharacterStats>();
            if (enemyStats.IsDead())
                return;

            PlayerHUD.instance.UpdateScoreHitAmount();

            if (run.Has(RunStat.InstaKill))             // Insta-Kill power-up
            {
                enemyStats.InstantKill();
                return;
            }

            enemyStats.TakeDamage(Mathf.RoundToInt(currentWeapon.damage * run.Multiplier(RunStat.Damage)));
        }
    }

    public void CheckCanShoot(int slot)
    {
        if (Ammo(slot).Magazine > 0)
            canShoot = true;
        else
        {
            canShoot = false;
            canReload = true;
        }
    }

    // Slots past the end (the inventory just grew) have no ammo yet
    AmmoState Ammo(int slot) => slot >= 0 && slot < ammo.Length ? ammo[slot] : default;

    void SetAmmo(int slot, AmmoState value)
    {
        if (slot < 0)
            return;
        if (slot >= ammo.Length)
            System.Array.Resize(ref ammo, Mathf.Max(slot + 1, inventory.weapons.Length));
        ammo[slot] = value;
    }

    public int ReturnCurrentAmmo(int slot) => Ammo(slot).Magazine;
    public int ReturnStorageAmmo(int slot) => Ammo(slot).Reserve;
    public int ReturnCurrentAmmoStats() => ReturnCurrentAmmo(equipmentManager.GetCurrentlyEquippedWeapon());
    public int ReturnCurrentAmmoStorageStats() => ReturnStorageAmmo(equipmentManager.GetCurrentlyEquippedWeapon());

    /// <summary>True when the magazine and the reserve given are both full for the weapon in <paramref name="slot"/>, or the slot is empty.</summary>
    public bool WeaponHasMaxAmmo(int slot) => WeaponHasMaxAmmo(slot, Ammo(slot).Magazine, Ammo(slot).Reserve);
    public bool WeaponHasMaxAmmo(int slot, int magazineAmmo, int storageAmmo)
    {
        Weapon weapon = inventory.weapons[slot];
        return weapon == null || MagazineMath.IsFull(new AmmoState(magazineAmmo, storageAmmo), weapon.magazineSize, weapon.storedAmmo);
    }

    void UseAmmo(int slot)
    {
        SetAmmo(slot, MagazineMath.Fire(Ammo(slot)));
        ShowAmmo(slot);
        CheckCanShoot(slot);
        canReload = true;
    }

    void ShowAmmo(int slot) => hud.UpdateWeaponAmmoUI(Ammo(slot).Magazine, Ammo(slot).Reserve);

    void Reload(int slot)
    {
        Weapon weapon = inventory.weapons[slot];
        bool hasAmmoToLoad = weapon != null && MagazineMath.CanReload(Ammo(slot), weapon.magazineSize);

        if (!stats.IsDead() && !uiManager.GameIsPaused() && canReload && hasAmmoToLoad && melee.GetCanMelee())
            StartCoroutine(PlayReloadAnimation(slot));
    }
    // Flying Hand perk: below 1 reloads faster. It used to replace the animation length with a fixed 0.5 s.
    float CalculateReloadAnimationSpeed() => anim.GetCurrentAnimatorStateInfo(0).length * run.Multiplier(RunStat.ReloadTime);
    public IEnumerator PlayReloadAnimation(int slot)
    {
        float animationSpeed = CalculateReloadAnimationSpeed(); // Anim speed depending on if player has perk or not

        anim.SetBool("Reloading", true);    // Reload gun
        canReload = false;  // Weapon is reloading, so it can't reload again until it finishes
        canShoot = false;

        yield return new WaitForSeconds(animationSpeed);

        anim.SetBool("Reloading", false);   // Put weapon back to functionality
        sfxManager.PlaySound(inventory.weapons[slot].reloadSound);

        yield return new WaitForSeconds(animationSpeed);    // Let the weapon return to its idle pose

        ReloadLogic(slot);
        canReload = true;
        canShoot = true;
    }
    void ReloadLogic(int slot)
    {
        Weapon weapon = inventory.weapons[slot];
        AmmoState reloaded = MagazineMath.Reload(Ammo(slot), weapon.magazineSize);
        SetAmmo(slot, reloaded);
        ShowAmmo(slot);
    }

    void PlayShootAnimations()
    {
        equipmentManager.currentWeaponAnim.SetTrigger("shoot");
    }

    public void RefillAllAmmo() // Used mainly for maxAmmo PowerUp!
    {
        // Fill all guns, whatever the number of slots
        for (int slot = 0; slot < inventory.weapons.Length; slot++)
            if (inventory.GetItem(slot) != null)
                InitAmmo(slot, inventory.GetItem(slot));

        ShowAmmo(equipmentManager.currentlyEquippedWeapon);   // Show the new bullet count
    }

    #endregion

    #region - Reference && Initialize -

    void GetReferences()
    {
        cam = GetComponentInChildren<Camera>();
        inventory = GetComponent<Inventory>();
        equipmentManager = GetComponent<EquipmentManager>();
        hud = GetComponent<PlayerHUD>();
        impacts = GetComponentInChildren<ImpactEffects>();
        cameraRecoil = GetComponentInChildren<CameraRecoil>();
        shakeHolderTransform = GetComponentInChildren<ShakeTransform>();
        stats = GetComponent<PlayerStats>();
        uiManager = GetComponentInChildren<UIManager>();
        run = GameSession.FindRun(this);
        statsManager = GetComponentInChildren<StatsManager>();
        melee = GetComponentInChildren<Melee>();
    }
    void Initialize()
    {
        playerInput = GameInput.CreateControls(this); // Initialize Player input to use new input system
        if (!playerInput.asset.enabled) playerInput.Enable(); // Enable input system!

        playerInput.Weapon.Fire1Pressed.performed += e => StartShooting();     // Shoot
        playerInput.Weapon.Fire1Pressed.canceled += e => StopShooting();     // Shoot
        playerInput.Weapon.Reload.performed += e => ReloadEquipped();   // Reload Weapon
        canShoot = true;
        canReload = true;
        shootingAvoidLayers = ~shootingAvoidLayers; // Layermask (to avoid "Player" layermask)
        shootingAvoidLayers &= ~LayerMask.GetMask(ZombieStats.DeadBodyLayerName);   // Bullets go through corpses to the zombie behind
        zombieHitboxLayers = LayerMask.GetMask("EnemyBody", "EnemyHead");
        canPlay_EmptyMagSound = true;
    }
    void OnDisable()
    {
        playerInput.Disable();
    }

    public void InitAmmo(int slot, Weapon weapon) => SetAmmo(slot, new AmmoState(weapon.magazineSize, weapon.storedAmmo));

    #endregion

}
