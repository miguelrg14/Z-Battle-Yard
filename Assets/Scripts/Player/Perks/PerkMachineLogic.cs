using UnityEngine;
using ZBattleYard.Core;

/// <summary>A perk machine: sells its perk once.</summary>
public class PerkMachineLogic : MonoBehaviour, IInteractable
{
    [SerializeField] Perk perk;
    [SerializeField] string alreadyOwnedText = "Already got it!";

    public Perk GetPerkInfo() => perk;

    public bool TryGetPrompt(PlayerInteractor player, out InteractionPrompt prompt)
    {
        prompt = player.Perks.Has(perk)
            ? InteractionPrompt.WithText("", alreadyOwnedText, showKey: false)
            : InteractionPrompt.WithPrice(perk.name, perk.price);
        return true;
    }

    public void Interact(PlayerInteractor player)
    {
        if (player.Perks.Has(perk) || !player.Score.CanAfford(perk.price) || !player.Perks.Acquire(perk))
            return;

        if (player.Sfx != null) player.Sfx.PlaySound(perk.pickupSound);
        player.Score.Spend(perk.price);
    }
}
