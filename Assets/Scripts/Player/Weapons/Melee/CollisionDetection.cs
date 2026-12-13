using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ZBattleYard.Core;

public class CollisionDetection : MonoBehaviour
{
    [SerializeField] ImpactEffects impacts;
    RunState run;   // Perks and power-ups of this match
    PlayerHUD hud;

    [SerializeField] int damage = 10;
    [SerializeField] float impactForce = 30f;
    [SerializeField] float batRadius = 1f;

    // A zombie has one collider per ragdoll bone, so one swing used to hit (and score) it several times
    readonly HashSet<CharacterStats> hitThisSwing = new HashSet<CharacterStats>();

    void Awake()    => GetReferences();
    void OnEnable() => hitThisSwing.Clear();    // Melee activates the weapon for every swing

    void OnTriggerEnter(Collider hit)
    {
        Damage(hit);    // First, so a zombie killed by this hit is already a ragdoll when the force below is applied

        Collider[] collidersToMove = Physics.OverlapSphere(transform.position, batRadius); // Get all the nearby objects
        foreach (Collider nearbyObject in collidersToMove)
        {
            Rigidbody rb = nearbyObject.GetComponent<Rigidbody>(); // Search for rigidbodies
            if (rb != null) // If object has a rigidbody
                rb.AddExplosionForce(impactForce, transform.position, batRadius); // Add a force to the object to pull it away from the grenade
        }
        Decals(hit); // Particles through colliders
    }

    void Damage(Collider hit)
    {
        if (hit.transform.gameObject.layer == LayerMask.NameToLayer("EnemyBody") || hit.transform.gameObject.layer == LayerMask.NameToLayer("EnemyHead"))
        {
            CharacterStats enemyStats = hit.transform.GetComponentInParent<CharacterStats>();
            if (enemyStats == null || enemyStats.IsDead() || !hitThisSwing.Add(enemyStats))
                return;

            if (run.Has(RunStat.InstaKill))   enemyStats.InstantKill();
            else                            enemyStats.TakeDamage(Mathf.RoundToInt(damage * run.Multiplier(RunStat.MeleeDamage)));   // Golden Strike perk
            hud.UpdateScoreHitAmount();
        }
    }

    void Decals(Collider hit)    // Blood on zombies only: the bat leaves no mark on walls
    {
        int layer = hit.gameObject.layer;
        if (layer == LayerMask.NameToLayer("EnemyBody") || layer == LayerMask.NameToLayer("EnemyHead"))
            impacts.PlayAt(layer, new Vector3(hit.transform.position.x, transform.position.y, transform.position.z), hit.transform.rotation);
    }

    void GetReferences()
    {
        run = GameSession.FindRun(this);
        hud = SceneLookup.Find<PlayerHUD>(this);
    }
}

