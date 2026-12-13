using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CollisionDetection : MonoBehaviour
{
    [SerializeField] WeaponDecals weaponDecals;
    PerkManager perkManager;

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

            if (PowerUpManager.instaKillActive) enemyStats.InstantKill();
            else    // Normal damage
            {
                if (PerkManager.strikeActive)   enemyStats.TakeDamage(damage * perkManager.GetGoldenStrikeMultiplier());
                else                            enemyStats.TakeDamage(damage);
            }
            PlayerHUD.instance.UpdateScoreHitAmount();
        }
    }

    void Decals(Collider hit)
    {
        if (hit.transform.gameObject.layer == LayerMask.NameToLayer("EnemyBody"))
        {
            GameObject impactGO = Instantiate(weaponDecals.impactEnemyFrontSplash, new Vector3(hit.transform.position.x, transform.position.y, transform.position.z), hit.transform.rotation); // front blood
            GameObject impactGO2 = Instantiate(weaponDecals.impactEnemyBackSplash, new Vector3(hit.transform.position.x, transform.position.y, transform.position.z), hit.transform.rotation); // Back blood
            Destroy(impactGO, 1f);
            Destroy(impactGO2, 2f);
        }
        if (hit.transform.gameObject.layer == LayerMask.NameToLayer("EnemyHead"))
        {
            GameObject impactGO = Instantiate(weaponDecals.impactEnemyFrontSplash, new Vector3(hit.transform.position.x, transform.position.y, transform.position.z), hit.transform.rotation); // front blood
            GameObject impactGO2 = Instantiate(weaponDecals.impactEnemyBackSplash, new Vector3(hit.transform.position.x, transform.position.y, transform.position.z), hit.transform.rotation); // Back blood
            Destroy(impactGO, 1f);
            Destroy(impactGO2, 2f);
        }
        //// Extras...
    }

    void GetReferences()
    {
        perkManager = GetComponentInParent<PerkManager>();
    }
}

