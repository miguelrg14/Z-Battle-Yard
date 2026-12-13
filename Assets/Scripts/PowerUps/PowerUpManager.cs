using UnityEngine;
using ZBattleYard.Core;

/// <summary>
/// Picks up the power-ups the player walks into. The timed ones (Insta-Kill, Double Points, box sale) add their modifiers
/// to the match's <see cref="RunState"/> for their duration, so they end on their own and never outlive the match.
/// The instant ones (Max Ammo, Nuke) act here.
/// </summary>
public class PowerUpManager : MonoBehaviour
{
    WeaponShooting shooting;
    EnemySpawner spawner;
    RunState run;
    PlayerHUD hud;

    void Awake()
    {
        shooting = GetComponent<WeaponShooting>();
        spawner = SceneLookup.Find<EnemySpawner>(this);
        run = GameSession.FindRun(this);
        hud = GetComponent<PlayerHUD>();
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("PowerUp"))
            return;

        PowerUpLogic drop = other.GetComponent<PowerUpLogic>();
        if (drop == null || drop.powerUp == null)
            return;

        Collect(drop.powerUp);
        Destroy(other.gameObject);
    }

    public void Collect(PowerUp powerUp)
    {
        AudioSource.PlayClipAtPoint(powerUp.pickupSound, transform.position);

        if (powerUp.modifiers != null && powerUp.modifiers.Length > 0)
            run.AddEffect(powerUp, powerUp.modifiers, Time.time, powerUp.duration);   // Picking it up again renews the time

        switch (powerUp.powerType)
        {
            case PowerType.maxAmmo: shooting.RefillAllAmmo(); break;   // Restores ammo for every gun of the player
            case PowerType.nuke:    Nuke(); break;
        }
    }

    void Nuke()     // Wipes/Kills every zombie spawned in map instantly
    {
        hud.UpdateScoreNukeAmount();

        // Copy the list: killed enemies can be removed from the spawner's list while we iterate
        foreach (CharacterStats enemy in spawner.enemyList.ToArray())
        {
            // Kills are counted by ZombieStats.Die -> Score.AddKillToScore (the old code counted them twice)
            if (enemy is ZombieStats zombie && zombie != null && !zombie.IsDead())
                zombie.NukeDeath();
        }
    }
}
