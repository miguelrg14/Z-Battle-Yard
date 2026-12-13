using System;
using System.Collections;
using UnityEngine;
using ZBattleYard.Core;
using UnityEngine.AI;

public class ZombieStats : CharacterStats
{
    Animator animator;
    ZombieController zombieController;
    NavMeshAgent agent = null;
    PlayerHUD hud;      // Of this scene: the old static instance could still be the last match's HUD after a restart

    [SerializeField] int damage = 40;
    public float attackSpeed = 0.65f;

    [Tooltip("Seconds the ragdoll stays on the ground before the zombie goes back to the pool (or is destroyed).")]
    [SerializeField] float destroyTimer_AfterDie = 10f;
    [SerializeField] int baseHealth = 100;
    [SerializeField] [Range(0.5f, 2f)] float healthMultiplierPerRound = 1f;

    [Header("Drops")]
    [SerializeField] PowerUp[] powerUps;
    [SerializeField] [Range(0.0f, 100.0f)] int dropPowerUpProbability = 2;

    // Ragdoll: the bone rigidbodies stay kinematic while the zombie is alive (the Animator drives them),
    // and only become physical when it dies. Dynamic bones under an Animator cost physics time for nothing.
    Rigidbody[] ragdollBodies;
    CollisionDetectionMode[] ragdollDetectionModes;

    // Dead bones move to their own layer, which the shot raycast ignores, so a corpse no longer stops the bullets
    // meant for the zombie behind it. Their original layers come back when the zombie is reused.
    public const string DeadBodyLayerName = "DeadBody";
    Collider[] ragdollColliders;
    int[] ragdollColliderLayers;
    int deadBodyLayer = -1;

    /// <summary>Set by the spawner that owns the pool. Without it the zombie is destroyed after dying.</summary>
    Action<ZombieStats> releaseToPool;
    Coroutine despawnRoutine;

    void Awake()
    {
        GetReferences();
        SetRagdoll(false);
    }
    void Start() => InitVariables();

    public void DealDamage(CharacterStats statsToDamage) => statsToDamage.TakeDamage(damage);   // Damaging functionality

    int wave;   // Wave it was spawned in: health grows with it

    public void SetPool(Action<ZombieStats> release) => releaseToPool = release;

    /// <summary>Called by the spawner every time the zombie is taken from the pool, after it is activated at the spawn point.</summary>
    public void OnSpawned(int wave)
    {
        if (despawnRoutine != null)
        {
            StopCoroutine(despawnRoutine);
            despawnRoutine = null;
        }

        this.wave = wave;
        InitVariables();
        SetRagdoll(false);

        animator.enabled = true;
        animator.Rebind();          // Back to the default pose and state after the ragdoll moved the bones

        agent.enabled = true;       // Disabled on death so the corpse is not an obstacle for the other agents
        if (!agent.isOnNavMesh)
            agent.Warp(transform.position);
        if (agent.isOnNavMesh)
        {
            agent.ResetPath();
            agent.isStopped = false;
        }

        zombieController.enabled = true;
        zombieController.ResetForSpawn(wave);
    }

    public override void Die()
    {
        base.Die();
        hud.UpdateScoreKillAmount();
        DropPowerUp();

        animator.enabled = false;   // Ragdoll takes over
        zombieController.enabled = false;
        // A stopped agent still takes part in local avoidance: the others kept steering around an invisible
        // cylinder where the zombie died (not even where the ragdoll ends up) and jammed against each other
        agent.enabled = false;
        SetRagdoll(true);

        despawnRoutine = StartCoroutine(DespawnAfter(destroyTimer_AfterDie));
    }

    IEnumerator DespawnAfter(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        despawnRoutine = null;

        if (releaseToPool != null)
            releaseToPool(this);
        else
            Destroy(gameObject);
    }

    /// <summary>Kill caused by the Nuke power-up. Same rewards as a normal kill.</summary>
    public void NukeDeath()
    {
        if (!IsDead())
            Die();
    }

    void SetRagdoll(bool ragdoll)
    {
        for (int i = 0; i < ragdollBodies.Length; i++)
        {
            Rigidbody body = ragdollBodies[i];
            if (ragdoll)
            {
                body.isKinematic = false;
                body.collisionDetectionMode = ragdollDetectionModes[i];
                body.WakeUp();
            }
            else
            {
                if (!body.isKinematic)
                {
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                }
                // Kinematic bodies only support speculative continuous detection; setting it first avoids a warning
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                body.isKinematic = true;
            }
        }

        SetRagdollLayers(ragdoll);
    }

    void SetRagdollLayers(bool dead)
    {
        if (deadBodyLayer < 0)
            return;     // Layer missing from the project settings: keep the original layers
        for (int i = 0; i < ragdollColliders.Length; i++)
            ragdollColliders[i].gameObject.layer = dead ? deadBodyLayer : ragdollColliderLayers[i];
    }

    void DropPowerUp()
    {
        if (powerUps == null || powerUps.Length == 0)
            return;

        if (ScoreRules.ShouldDropLoot(UnityEngine.Random.Range(0, 100), dropPowerUpProbability))
        {
            PowerUp powerUp = powerUps[UnityEngine.Random.Range(0, powerUps.Length)];
            GameObject powerUpObject = Instantiate(powerUp.prefab, transform.position + Vector3.up, Quaternion.identity);
            powerUpObject.SetActive(true);
        }
    }

    void GetReferences()
    {
        animator = GetComponent<Animator>();
        zombieController = GetComponent<ZombieController>();
        agent = GetComponent<NavMeshAgent>();
        hud = SceneLookup.Find<PlayerHUD>(this);

        ragdollBodies = GetComponentsInChildren<Rigidbody>(true);
        ragdollDetectionModes = new CollisionDetectionMode[ragdollBodies.Length];
        for (int i = 0; i < ragdollBodies.Length; i++)
            ragdollDetectionModes[i] = ragdollBodies[i].collisionDetectionMode;

        ragdollColliders = GetComponentsInChildren<Collider>(true);
        ragdollColliderLayers = new int[ragdollColliders.Length];
        for (int i = 0; i < ragdollColliders.Length; i++)
            ragdollColliderLayers[i] = ragdollColliders[i].gameObject.layer;
        deadBodyLayer = LayerMask.NameToLayer(DeadBodyLayerName);
    }
    public override void InitVariables()
    {
        maxHealth = WaveRules.ZombieHealth(baseHealth, wave, healthMultiplierPerRound);
        SetHealthTo(maxHealth);
        isDead = false;
    }
}
