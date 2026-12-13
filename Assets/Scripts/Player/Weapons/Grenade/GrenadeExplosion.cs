using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ZBattleYard.Core;

public class GrenadeExplosion : MonoBehaviour
{
    RunState run;   // Insta-Kill of this match
    SFXManager sfx;

    [Header("Grenade")]
    public float grenadeDelay = 3f;
    private float grenadeCountdown;
    bool hasExploded = false;
    public GameObject explosionEffect;
    [Tooltip("Seconds before the explosion effect goes back to the pool (its longest particle system is 5.5 s).")]
    [SerializeField] float explosionEffectLifetime = 6f;
    public float explosionRadius = 5f;
    public float explosionForce = 700f;
    public int grenadeCount;
    public int damage = 50;
    [SerializeField] LayerMask shootingAvoidLayers; // Layermask to avoid hitting player when shooting

    [Header("Sound")]
    [SerializeField] AudioClip explosionSound;
    [SerializeField][Range(1, 4)] float volumeMultiplier = 1f;

    void Awake() => Initialize();
    void Update() => CalculateGrenade();

    void CalculateGrenade()
    {
        grenadeCountdown -= Time.deltaTime;

        if (grenadeCountdown <= 0f && !hasExploded) // (!hasExploded) == (hasExploded == false)
        {
            Explode();
            hasExploded = true;
        }
    }
    void Explode()
    {
        EffectPool.Spawn(explosionEffect, transform.position, transform.rotation, null, explosionEffectLifetime);

        /// For destructible objects
        Collider[] collidersToDestroy = Physics.OverlapSphere(transform.position, explosionRadius); // Get all the nearby objects

        foreach (Collider nearbyObject in collidersToDestroy) // Loop through each of the objects
        {
            Destructible dest = nearbyObject.GetComponent<Destructible>();
            if(dest != null)
            {
                dest.Destroy();
            }
        }
        /// Second pass after the destructibles broke, so their pieces get pushed too
        Collider[] collidersToMove = Physics.OverlapSphere(transform.position, explosionRadius); // Get all the nearby objects
        HashSet<CharacterStats> damaged = new HashSet<CharacterStats>(); // A zombie has one collider per ragdoll bone: damage it only once

        foreach(Collider nearbyObject in collidersToMove)
        {
            Rigidbody rb = nearbyObject.GetComponent<Rigidbody>(); // Search for rigidbodies
            Damage(nearbyObject, damaged); // Apply damage to nearby objects
            if (rb != null) // If object has a rigidbody
            {
                rb.AddExplosionForce(explosionForce, transform.position, explosionRadius); // Add a force to the object to pull it away from the grenade
            }
        }
        Destroy(gameObject);
        if (sfx != null) sfx.PlayAt(explosionSound, transform.position, volumeMultiplier);
    }
    void Damage(Collider hit, HashSet<CharacterStats> damaged)
    {
        // Damage
        if (hit.transform.gameObject.layer == LayerMask.NameToLayer("EnemyBody") || hit.transform.gameObject.layer == LayerMask.NameToLayer("EnemyHead"))
        {
            ZombieStats enemyStats = hit.transform.GetComponentInParent<ZombieStats>();

            if (enemyStats == null || enemyStats.IsDead() || !damaged.Add(enemyStats))
                return;

            if (run.Has(RunStat.InstaKill))
            {
                enemyStats.InstantKill();   // PowerUp
                return;
            }

            enemyStats.TakeDamage(damage);
        }
        if (hit.transform.gameObject.layer == LayerMask.NameToLayer("Player"))
        {
            PlayerStats stats = hit.transform.GetComponent<PlayerStats>();
            if (stats == null || stats.IsDead() || !damaged.Add(stats))
                return;

            stats.TakeDamage(damage);
        }
    }

    void Initialize()
    {
        grenadeCountdown = grenadeDelay;
        run = GameSession.FindRun(this);     // Once per grenade
        sfx = SFXManager.For(this);
        shootingAvoidLayers = ~shootingAvoidLayers; // Layermask (to avoid "Player" layermask)
    }
}
