using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ZBattleYard.Core;

/// <summary>A door or a blocked path the player buys to open. Opening it activates its spawners and opens connected walls.</summary>
public class WallBuy : MonoBehaviour, IInteractable
{
    [SerializeField] new string name = "Wall";
    [SerializeField] int price;

    [Header("Spawners to activate after buying wall!")]
    [SerializeField] Transform[] spawners;

    [Header("Walls connected to this one that must be opened at the same time")]
    [SerializeField] Transform[] connectedWalls;

    public string GetWallName() => name;
    public int GetWallPrice() => price;

    public bool TryGetPrompt(PlayerInteractor player, out InteractionPrompt prompt)
    {
        prompt = InteractionPrompt.WithPrice(name, price);
        return true;
    }

    public void Interact(PlayerInteractor player)
    {
        if (!player.Score.Spend(price))
            return;
        gameObject.SetActive(false);
        player.Spawner.UpdateActiveEnemySpawns();
    }
    void ActivateSpawners()
    {
        foreach (Transform spawn in spawners)
        {
            if (spawn == null)
                return;

            spawn.gameObject.SetActive(true);
        }
    }
    void OpenConnectedWalls()
    {
        foreach (Transform wall in connectedWalls)
        {
            if (wall == null)
                return;

            wall.gameObject.SetActive(false);        
        }
    }
    void OnDisable()
    {
        ActivateSpawners();
        OpenConnectedWalls();
    }
}
