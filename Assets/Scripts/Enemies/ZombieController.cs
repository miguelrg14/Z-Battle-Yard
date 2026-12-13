using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ZBattleYard.Core;
using UnityEngine.AI;

public class ZombieController : MonoBehaviour
{
    NavMeshAgent agent = null;
    Animator anim = null;
    ZombieStats stats = null;
    Transform target;
    CharacterStats targetStats;
    ZombieSoundManager zombieSoundManager = null;

    [SerializeField] float rotationSmooth = 4;
    [SerializeField] float baseSpeed;
    [SerializeField] float speedMultiplierPerRound = 1f;
    [SerializeField] float maxSpeed = 5f;
    [SerializeField] float speedVisualizer;

    [Header("Pathfinding")]
    [Tooltip("Seconds between path updates while the target moves")]
    [SerializeField] float repathInterval = 0.2f;
    [Tooltip("Metres the target must move before the path is updated")]
    [SerializeField] float repathDistance = 0.5f;
    bool hasPath;
    float lastRepathTime;
    Vector3 pathTarget;     // Where the current path leads

    static readonly int SpeedParam = Animator.StringToHash("Speed");
    static readonly int AttackTrigger = Animator.StringToHash("attack");

    bool canAttack;
    float timeBetweenAttacks = 1;
    float attackTimer;

    void Awake() => GetReferences();
    void Start() => Initialize();
    void Update()
    {
        CanAttackTimer();
        MoveToTarget();
    }

    #region - Logic -

    void CanAttackTimer()
    {
        if (attackTimer >= timeBetweenAttacks)
        {
            canAttack = true;
        }

        else
        {
            canAttack = false;
            attackTimer += Time.deltaTime;
        }
    }
    void MoveToTarget()
    {
        if (target == null || !agent.isOnNavMesh)
            return;

        Vector3 targetPosition = target.position;
        if (ChaseRules.ShouldRepath(hasPath, Time.time, lastRepathTime, repathInterval, (targetPosition - pathTarget).sqrMagnitude, repathDistance))
        {
            agent.SetDestination(targetPosition);
            pathTarget = targetPosition;
            lastRepathTime = Time.time;
            hasPath = true;
        }
        anim.SetFloat(SpeedParam, 1f, 0.3f, Time.deltaTime);
        RotateToTarget();

        float distanceToTarget = Vector3.Distance(targetPosition, transform.position);
        if(distanceToTarget <= agent.stoppingDistance + 0.2f) // Stop zombie when near player ==> Attack
        {
            anim.SetFloat(SpeedParam, 0f);

            if (canAttack && targetStats != null && !targetStats.IsDead())
                AttackTarget(targetStats);
        }
    }

    void RotateToTarget() // Rotate only around the Y axis
    {
        Vector3 direction = target.position - transform.position;
        direction.y = 0; // Ignore the height difference so the zombie stays upright
        if (direction.sqrMagnitude < 0.0001f)
            return;

        Quaternion rotation = Quaternion.LookRotation(direction, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, rotation, Time.deltaTime * rotationSmooth);
    }

    void AttackTarget(CharacterStats statsToDamage)
    {
        anim.SetTrigger(AttackTrigger);
        stats.DealDamage(statsToDamage);
        attackTimer = 0;
        zombieSoundManager.PlayAttackEffect();
    }

    #endregion

    void GetReferences()
    {
        agent = GetComponent<NavMeshAgent>();
        anim = GetComponent<Animator>();
        stats = GetComponent<ZombieStats>();
        zombieSoundManager = GetComponent<ZombieSoundManager>();
    }
    int wave;   // Wave it was spawned in: speed grows with it

    /// <summary>Called when the zombie comes out of the pool: speed for the current wave, fresh attack timer and animator state.</summary>
    public void ResetForSpawn(int wave)
    {
        this.wave = wave;
        Initialize();
        anim.ResetTrigger(AttackTrigger);
        anim.SetFloat(SpeedParam, 0f);
    }

    void Initialize()
    {
        target = PlayerTarget.instance;
        if (target != null)
            targetStats = target.GetComponent<CharacterStats>();

        agent.speed = WaveRules.ZombieSpeed(baseSpeed, wave, speedMultiplierPerRound, maxSpeed);

        speedVisualizer = agent.speed;
        attackTimer = 0;
        hasPath = false;    // A zombie out of the pool asks for a path at once
    }
}
