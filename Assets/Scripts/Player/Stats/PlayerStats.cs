using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using ZBattleYard.Core;

public class PlayerStats : CharacterStats
{
    GameObject playerCanvas;
    GameObject audioManager;

    UIManager ui;
    PlayerHUD hud;
    StatsManager statsManager;
    RunState run;   // Perks of this match (Armored Fort, Speed Master)
    int baseMaxHealth;
    float baseMaxStamina;
    MovementController movementController;
    SFXManager sFXManager;

    [Header("Sound Feedback")]
    [SerializeField] AudioLowPassFilter lowPassFilter_GeneralVolume;
    AudioLowPassFilter lowPassFilter_Music;
    float defaultCutoffFrequency_LowPassFilter;
    [SerializeField] AudioSource heartBeat_Sfx;
    float heartBeat_DefaultVolume = 1;

    [SerializeField] AudioSource hurt_AudioSource;
    [SerializeField] AudioClip playerHurt_AudioClip;

    [SerializeField] AudioClip breath_AudioClip;
    [SerializeField] AudioSource staminaBreath_Sfx;
    float staminaBreath_DefaultVolume = 1;

    bool healthRegenerated = true;
    bool staminaRegenerated = true;

    [Header("Health")]
    [SerializeField] float healthRegenStartTime = 5f;
    float healthCountdown = 0f;
    bool healthResetCooldown;
    [SerializeField] int healthRegenPerSecond = 5;
    float regenFraction;    // Regenerated health below 1 point, carried over

    [Header("Stamina")]
    [SerializeField] float staminaRegenStartTime = 2f;
    float staminaCountdown = 0f;
    bool staminaResetCooldown;
    [SerializeField] float staminaRegenPerSecond = 20f;

    void Awake() => GetReferences();
    void Start() => InitVariables();

    void Update()
    {
        UpdateHealth();
        UpdateStamina();
    }

    #region - Logic -

    #region Health

    void UpdateHealth()
    {
        if (healthResetCooldown)
        {
            healthCountdown = healthRegenStartTime;
            healthResetCooldown = false;
        }

        if (health < maxHealth)
            healthRegenerated = false;

        if (!healthRegenerated)
            RegenHealth();

        Hurt_AudioEffect();
    }
    void Hurt_AudioEffect()
    {
        // LowPassFilter - General volume
        float healthPercentage = (float)health / (float)maxHealth;
        lowPassFilter_GeneralVolume.cutoffFrequency = defaultCutoffFrequency_LowPassFilter * healthPercentage; 

        // Heart beat - sfx
        float heartBeatVolume = heartBeat_DefaultVolume - (healthPercentage);
        heartBeat_Sfx.volume = heartBeatVolume;
    }
    public override void CheckHealth()  /// Health
    {
        base.CheckHealth();
        hud.UpdateHealth(health, maxHealth);
    }

    public override void Die()
    {
        base.Die();
        statsManager.UpdateEndgameStats();
        ui.SetActiveHud(false);
    }
    void RegenHealth()      // Player health regen
    {
        healthCountdown -= Time.deltaTime;

        if (healthCountdown <= 0)
        {
            // Regenerates on top of the current health, carrying the fraction to the next frame. It used to rebuild
            // health from a copy taken at the last hit, so a heal, a perk or SetHealthTo in between was undone
            regenFraction += healthRegenPerSecond * Time.deltaTime;
            int whole = (int)regenFraction;
            health += whole;
            regenFraction -= whole;

            if (health >= maxHealth)
            {
                health = maxHealth;
                healthRegenerated = true;
            }
            hud.UpdateHealth(health, maxHealth);
        }
    }

    public override void TakeDamage(int damage)
    {
        base.TakeDamage(damage);
        healthResetCooldown = true;     // Regeneration waits again after every hit
        hurt_AudioSource.PlayOneShot(playerHurt_AudioClip);
    }
    #endregion

    #region Stamina
    void UpdateStamina()
    {
        if(stamina <= 0)    // Stop sprinting if there's no stamina
            movementController.StopSprinting();

        if (movementController.IsSprinting())  
        {
            staminaResetCooldown = true;
            UseStamina(10);
            CheckStamina();
        }
        if (staminaResetCooldown)
        {
            staminaCountdown = staminaRegenStartTime;
            staminaResetCooldown = false;
        }

        if (stamina < maxStamina)
            staminaRegenerated = false;

        if (!staminaRegenerated)
            RegenStamina();

        Stamina_AudioEffect();
    }
    void Stamina_AudioEffect()
    {
        // Stamina breath - sfx
        float staminaPercentage = (float)stamina / (float)maxStamina;
        float staminaBreathVolume = staminaBreath_DefaultVolume - (staminaPercentage);
        staminaBreath_Sfx.volume = staminaBreathVolume;
    }
    public override void CheckStamina()
    {
        /// Stamina
        base.CheckStamina();
        hud.UpdateStamina(stamina, maxStamina);
    }

    void RegenStamina()      // Player stamina regen
    {
        staminaCountdown -= Time.deltaTime;

        if (staminaCountdown <= 0)
        {
            stamina += staminaRegenPerSecond * Time.deltaTime;
            if (stamina >= maxStamina)
            {
                stamina = maxStamina;
                staminaRegenerated = true;
            }
            hud.UpdateStamina(stamina, maxStamina);
        }
    }
    public float GetStamina()   =>  stamina;
    public float GetMaxStamina()  =>  maxStamina;

    #endregion

    #endregion

    /// <summary>
    /// Max health and stamina follow the perks (Armored Fort, Speed Master). The current values keep their proportion,
    /// as the old one-off multiplication did.
    /// </summary>
    void ApplyRunModifiers()
    {
        int newMaxHealth = Mathf.RoundToInt(baseMaxHealth * run.Multiplier(RunStat.MaxHealth));
        if (newMaxHealth != maxHealth && maxHealth > 0)
        {
            health = Mathf.RoundToInt(health * (float)newMaxHealth / maxHealth);
            maxHealth = newMaxHealth;
            CheckHealth();
        }

        float newMaxStamina = baseMaxStamina * run.Multiplier(RunStat.MaxStamina);
        if (!Mathf.Approximately(newMaxStamina, maxStamina) && maxStamina > 0f)
        {
            stamina *= newMaxStamina / maxStamina;
            maxStamina = newMaxStamina;
            CheckStamina();
        }
    }

    void OnDestroy() => run.ModifiersChanged -= ApplyRunModifiers;

    void GetReferences()
    {
        hud = GetComponent<PlayerHUD>();
        ui = GetComponent<UIManager>();
        statsManager = GetComponentInChildren<StatsManager>();
        run = GameSession.FindRun(this);
        run.ModifiersChanged += ApplyRunModifiers;
        baseMaxHealth = maxHealth;
        baseMaxStamina = maxStamina;
        movementController = GetComponentInParent<MovementController>();
        sFXManager = GetComponentInChildren<SFXManager>();
    }
    public override void InitVariables()
    {
        defaultCutoffFrequency_LowPassFilter = lowPassFilter_GeneralVolume.cutoffFrequency;
        isDead = false;
        ResetStats();
    }
}
